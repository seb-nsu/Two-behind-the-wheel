using System;
using System.Collections.Generic;
using System.Numerics;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Duel;

/// <summary>
/// Duell online (Protokoll 27, 10.12.2026; 2:2 seit Protokoll 28): Der Host rechnet die <see cref="DuelSimulation"/>, der Gast schickt seine
/// Steuerung als <see cref="PlayerInputPacket"/> (gleicher Weg und Puffer wie im Koop) und zeigt eine Kopie an, die er
/// aus dem Snapshot füllt. Ereignisse (Treffer, Wrack, Lieferzone …) gehen verlässlich hinterher, damit Einblendungen
/// und Töne beim Gast nicht verloren gehen.
/// </summary>
public sealed partial class DuelSimulation
{
    // Duell-Tasten im neutralen Paket (freie Bits oberhalb der Koop-Tasten).
    private const InputButtons FireBit = (InputButtons)(1 << 7);
    private const InputButtons OilBit = (InputButtons)(1 << 8);
    private const InputButtons BellBit = (InputButtons)(1 << 9);
    /// <summary>2:2 online: Am Gast-Rechner schießt der Computer, also wechselt die Sorte von selbst (wie lokal).</summary>
    private const InputButtons AutoFlavorBit = (InputButtons)(1 << 10);
    private const byte TwoVsTwoFlag = 0x80;

    /// <summary>Zusatzwert im Welcome: Wagen des Gasts (Bits 0–6) und 2:2 (Bit 7, seit Protokoll 28).</summary>
    public static byte NetArg(DuelFormat format, VehicleKind guestCar) =>
        (byte)(((byte)guestCar & 0x7F) | (format == DuelFormat.TwoVsTwo ? TwoVsTwoFlag : 0));

    public static (DuelFormat Format, VehicleKind GuestCar) ParseNetArg(byte arg) =>
        ((arg & TwoVsTwoFlag) != 0 ? DuelFormat.TwoVsTwo : DuelFormat.OneVsOne, (VehicleKind)(arg & 0x7F));

    /// <summary>Wünscht der Gast automatischen Sortenwechsel für seinen Wagen (2:2 ohne zweites Gerät)?</summary>
    public static bool WantsAutoFlavor(in PlayerInputPacket p) => p.Has(AutoFlavorBit);

    /// <summary>Steuerung eines Duell-Wagens als Netzpaket: Lenken, Gas, Bremse, Ziel und alle Tasten.</summary>
    public static PlayerInputPacket Pack(in DuelControls c, uint tick, bool autoFlavor = false)
    {
        var b = autoFlavor ? AutoFlavorBit : InputButtons.None;
        if (c.Drive.Drift) b |= InputButtons.Drift;
        if (c.Drive.Horn) b |= InputButtons.Horn;
        if (c.Hook) b |= InputButtons.Hook;
        if (c.Flavor) b |= InputButtons.Flavor;
        if (c.Special) b |= InputButtons.Special;
        if (c.Fire) b |= FireBit;
        if (c.Oil) b |= OilBit;
        if (c.Bell) b |= BellBit;
        return new PlayerInputPacket
        {
            Tick = tick,
            StickLeft = new Vector2(c.Drive.Steer, 0f),
            Primary = c.Drive.Throttle,
            Secondary = c.Drive.Brake,
            AimWorldXZ = c.Aim,
            Buttons = b,
        };
    }

    public static DuelControls Unpack(in PlayerInputPacket p) => new(
        new DriverControls(p.StickLeft.X, p.Primary, p.Secondary, p.Has(InputButtons.Drift), p.Has(InputButtons.Horn)),
        p.AimWorldXZ, p.Has(FireBit), p.Has(InputButtons.Hook), p.Has(OilBit), p.Has(BellBit), p.Has(InputButtons.Flavor),
        p.Has(InputButtons.Special));

    /// <summary>Anzeige-Zustand für den Gast. Etwa 0,5–1,5 KB je nach Zahl der Zwerge.</summary>
    public void WriteState(ByteWriter w)
    {
        w.Float(Time);
        w.Byte((byte)Phase);
        w.Byte((byte)(Winner + 1));
        w.Byte((byte)((EndedByWreck ? 1 : 0) | (ZoneOpen ? 2 : 0) | (ZoneBlocked ? 4 : 0)));
        w.UShort((ushort)Math.Min(TotalKills, ushort.MaxValue));
        w.Pos(ZonePos);
        w.Half(ZoneTimeLeft);
        w.Half(ZoneProgress[0]);
        w.Half(ZoneProgress[1]);
        foreach (var c in Cars) WriteCar(w, c);

        w.Byte((byte)Math.Min(_gnomes.Count, 255));
        for (int i = 0; i < Math.Min(_gnomes.Count, 255); i++)
        {
            var g = _gnomes[i];
            w.Pos(g.Pos);
            w.Byte((byte)((int)g.Cap | (g.LureTeam >= 0 ? 0x80 : 0)));
        }
        w.Byte((byte)_customers.Count);
        foreach (var c in _customers) { w.Pos(c.Pos); w.Byte((byte)c.Wants); w.Half(c.Patience); }
        w.Byte((byte)_canisters.Count);
        foreach (var k in _canisters) w.Pos(k);
        w.Byte((byte)Math.Min(_shots.Count, 255));
        for (int i = 0; i < Math.Min(_shots.Count, 255); i++) { var s = _shots[i]; w.Pos(s.Pos); w.Byte((byte)(s.Team | ((int)s.Flavor << 1))); }
        w.Byte((byte)_slicks.Count);
        foreach (var s in _slicks) { w.Pos(s.Pos); w.Half(s.Life); w.Byte((byte)s.Team); }
        w.Byte((byte)_specialShots.Count);
        foreach (var s in _specialShots) { w.Pos(s.Pos); w.Half(s.Vel.X); w.Half(s.Vel.Y); w.Byte((byte)s.Kind); w.Byte((byte)s.Team); }
        w.Byte((byte)_marks.Count);
        foreach (var m in _marks) { w.Pos(m.Pos); w.Half(m.Life); w.Byte((byte)m.Kind); w.Byte((byte)m.Team); }
    }

    /// <summary>Gast: Zustand aus dem Snapshot übernehmen (die Kopie rechnet selbst nicht).</summary>
    public void ReadState(ref ByteReader r)
    {
        Time = r.Float();
        Phase = (DuelPhase)r.Byte();
        Winner = r.Byte() - 1;
        int flags = r.Byte();
        EndedByWreck = (flags & 1) != 0;
        ZoneOpen = (flags & 2) != 0;
        ZoneBlocked = (flags & 4) != 0;
        TotalKills = r.UShort();
        ZonePos = r.Pos();
        ZoneTimeLeft = r.Half();
        ZoneProgress[0] = r.Half();
        ZoneProgress[1] = r.Half();
        foreach (var c in Cars) ReadCar(ref r, c);

        _gnomes.Clear();
        for (int i = 0, n = r.Byte(); i < n; i++)
        {
            var pos = r.Pos();
            int b = r.Byte();
            _gnomes.Add(new DuelGnome { Pos = pos, Cap = (IceFlavor)(b & 0x7F), LureTeam = (b & 0x80) != 0 ? 0 : -1, Hp = GnomeHp });
        }
        _customers.Clear();
        for (int i = 0, n = r.Byte(); i < n; i++)
        {
            var pos = r.Pos();
            var wants = (IceFlavor)r.Byte();
            _customers.Add(new DuelCustomer { Pos = pos, Wants = wants, Patience = r.Half() });
        }
        _canisters.Clear();
        for (int i = 0, n = r.Byte(); i < n; i++) _canisters.Add(r.Pos());
        _shots.Clear();
        for (int i = 0, n = r.Byte(); i < n; i++)
        {
            var pos = r.Pos();
            int b = r.Byte();
            _shots.Add(new DuelShot { Pos = pos, Team = b & 1, Flavor = (IceFlavor)(b >> 1), Life = ShotLife });
        }
        _slicks.Clear();
        for (int i = 0, n = r.Byte(); i < n; i++)
        {
            var pos = r.Pos();
            float life = r.Half();
            _slicks.Add(new DuelSlick { Pos = pos, Life = life, Team = r.Byte() });
        }
        _specialShots.Clear();
        for (int i = 0, n = r.Byte(); i < n; i++)
        {
            var pos = r.Pos();
            var vel = new Vector2(r.Half(), r.Half());
            var kind = (VehicleSpecialWeapon)r.Byte();
            _specialShots.Add(new DuelSpecialShot { Pos = pos, Vel = vel, Kind = kind, Team = r.Byte(), Life = 1f });
        }
        _marks.Clear();
        for (int i = 0, n = r.Byte(); i < n; i++)
        {
            var pos = r.Pos();
            float life = r.Half();
            var kind = (VehicleSpecialWeapon)r.Byte();
            _marks.Add(new DuelSpecialMark { Pos = pos, Life = life, Kind = kind, Team = r.Byte() });
        }
    }

    private static void WriteCar(ByteWriter w, DuelCar c)
    {
        w.Pos(c.Position);
        w.Float(c.Heading);
        w.Half(c.Model.Velocity.X);
        w.Half(c.Model.Velocity.Y);
        w.Half(c.Hp);
        w.Half(c.Fuel);
        w.UShort((ushort)Math.Clamp(c.Score, 0, ushort.MaxValue));
        w.Byte((byte)c.Flavor);
        w.Half(c.SlipTime);
        w.Half(c.OilCooldown);
        w.Half(c.BellCooldown);
        w.Half(c.HookCooldown);
        w.Half(c.SpecialCharge);
        w.Half(c.SlowTime);
        w.Half(c.SlowFactor);
        w.UShort((ushort)Math.Min(c.Kills, ushort.MaxValue));
        w.Byte((byte)Math.Min(c.Served, 255));
        w.Byte((byte)Math.Min(c.Delivered, 255));
        w.UShort((ushort)Math.Min(c.ShotHits, ushort.MaxValue));
        w.UShort((ushort)Math.Min(c.RamHits, ushort.MaxValue));
        w.Byte((byte)Math.Min(c.Steals, 255));
        w.Byte((byte)Math.Min(c.OilDrops, 255));
        w.Byte((byte)Math.Min(c.Bells, 255));
        w.Byte((byte)Math.Min(c.Specials, 255));
        w.Float(c.DamageDealt);
    }

    private static void ReadCar(ref ByteReader r, DuelCar c)
    {
        c.Position = r.Pos();
        c.Model.Heading = r.Float();
        c.Model.Velocity = new Vector2(r.Half(), r.Half());
        c.Hp = r.Half();
        c.Fuel = r.Half();
        c.Score = r.UShort();
        c.Flavor = (IceFlavor)r.Byte();
        c.SlipTime = r.Half();
        c.OilCooldown = r.Half();
        c.BellCooldown = r.Half();
        c.HookCooldown = r.Half();
        c.SpecialCharge = r.Half();
        c.SlowTime = r.Half();
        c.SlowFactor = r.Half();
        c.Kills = r.UShort();
        c.Served = r.Byte();
        c.Delivered = r.Byte();
        c.ShotHits = r.UShort();
        c.RamHits = r.UShort();
        c.Steals = r.Byte();
        c.OilDrops = r.Byte();
        c.Bells = r.Byte();
        c.Specials = r.Byte();
        c.DamageDealt = r.Float();
        // Kein Punkte-Nachladen beim Gast: die Ladung kommt fertig vom Host.
        c.ScoreSeen = c.Score;
    }

    /// <summary>Gast zwischen zwei Snapshots (30 Hz): Wagen mit ihrem Tempo weiterschieben, damit das Bild flüssig läuft.</summary>
    public void ExtrapolateCars(float dt)
    {
        if (Phase != DuelPhase.Running) return;
        foreach (var c in Cars)
            if (!c.Wrecked) c.Position += c.Model.Velocity * dt;
    }

    /// <summary>Ereignisse eines Host-Ticks (verlässlich): Art, Team, Zusatzwert, Punkte, Ort.</summary>
    public static void WriteEvents(ByteWriter w, IReadOnlyList<DuelEvent> events)
    {
        w.Byte((byte)Math.Min(events.Count, 255));
        for (int i = 0; i < Math.Min(events.Count, 255); i++)
        {
            var e = events[i];
            w.Byte((byte)e.Kind);
            w.Byte((byte)(e.Team + 1));
            w.Short((short)Math.Clamp(e.Other, short.MinValue, short.MaxValue));
            w.Short((short)Math.Clamp(e.Points, short.MinValue, short.MaxValue));
            w.Pos(e.Pos);
        }
    }

    public static void ReadEvents(ref ByteReader r, List<DuelEvent> into)
    {
        for (int i = 0, n = r.Byte(); i < n; i++)
        {
            var kind = (DuelEventKind)r.Byte();
            int team = r.Byte() - 1;
            int other = r.Short();
            int points = r.Short();
            into.Add(new DuelEvent(kind, team, other, points, r.Pos()));
        }
    }
}
