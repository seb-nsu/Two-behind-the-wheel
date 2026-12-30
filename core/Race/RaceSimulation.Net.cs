using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Race;

/// <summary>Einstellung eines Online-Rennens, reist im Welcome (Wagen des Hosts im Wagen-Byte, der Rest im Zusatzwert).</summary>
/// <param name="GuestCar">Wagen des Gasts (nur bei zwei Wagen).</param>
/// <param name="SameCar">Beide in einem Wagen: Host fährt, Gast ist der Schütze.</param>
public readonly record struct RaceNetSetup(RaceTrackId Track, RaceVehicleId GuestCar, bool Cup, bool SameCar)
{
    public byte ToByte() => (byte)((int)Track & 7 | ((int)GuestCar & 7) << 3 | (Cup ? 0x40 : 0) | (SameCar ? 0x80 : 0));

    public static RaceNetSetup Parse(byte b)
    {
        var track = (RaceTrackId)(b & 7);
        var car = (RaceVehicleId)(b >> 3 & 7);
        return new RaceNetSetup(RaceTracks.IsPlayable(track) ? track : RaceTrackId.Promenade,
            Enum.IsDefined(car) ? car : RaceVehicleId.IceCream, (b & 0x40) != 0, (b & 0x80) != 0);
    }
}

/// <summary>
/// Rennen online (Protokoll 36, 30.12.2026). Der Host rechnet das ganze Rennen, der Gast schickt seine Steuerung im
/// neutralen Paket (Weg und Puffer wie im Koop) und füllt eine Kopie aus dem Snapshot. Seinen eigenen Wagen rechnet er
/// voraus (<see cref="PredictOwn"/>), sonst fühlte sich das Lenken nach jeder Verzögerung an. Bewegliche Streckendinge
/// hängen nur an der Rennzeit und reisen deshalb nicht mit. Ereignisse gehen verlässlich hinterher.
/// </summary>
public sealed partial class RaceSimulation
{
    private const InputButtons ItemBit = InputButtons.Hook;
    private const InputButtons FireBit = InputButtons.Flavor;

    private bool _silent;
    private ushort _lastNetId;

    public static PlayerInputPacket Pack(in RaceControls c, uint tick)
    {
        var b = InputButtons.None;
        if (c.Drive.Drift) b |= InputButtons.Drift;
        if (c.UseItem) b |= ItemBit;
        if (c.FireSpecial) b |= InputButtons.Special;
        if (c.Perk) b |= InputButtons.Horn;
        if (c.Fire) b |= FireBit;
        return new PlayerInputPacket
        {
            Tick = tick, StickLeft = new Vector2(c.Drive.Steer, 0f), Primary = c.Drive.Throttle, Secondary = c.Drive.Brake,
            AimWorldXZ = c.Aim, Buttons = b,
        };
    }

    public static RaceControls Unpack(in PlayerInputPacket p) => new(
        new DriverControls(p.StickLeft.X, p.Primary, p.Secondary, p.Has(InputButtons.Drift), p.Has(InputButtons.Horn)),
        p.AimWorldXZ, p.Has(ItemBit), p.Has(InputButtons.Special), p.Has(InputButtons.Horn), p.Has(FireBit));

    /// <summary>Ganzer Zustand für den Gast, rund 0,6–1 KB.</summary>
    public void WriteState(ByteWriter w)
    {
        w.Float(Time);
        w.Byte((byte)Phase);
        w.Half(MathF.Max(0f, _countdown));
        foreach (var r in _racers) WriteRacer(w, r);

        for (int i = 0; i < _objects.Count; i += 8)
        {
            int bits = 0;
            for (int k = 0; k < 8 && i + k < _objects.Count; k++) if (_objects[i + k].Active) bits |= 1 << k;
            w.Byte((byte)bits);
        }

        int n = Math.Min(_projectiles.Count, 255);
        w.Byte((byte)n);
        for (int i = 0; i < n; i++)
        {
            var p = _projectiles[i];
            if (p.NetId == 0) p.NetId = NextNetId();
            w.UShort(p.NetId);
            w.Byte((byte)p.Kind);
            w.Byte((byte)p.Owner);
            w.Pos(p.Position);
            w.Half(p.Velocity.X);
            w.Half(p.Velocity.Y);
            w.Half(p.Base);
            w.Half(p.Flight);
            w.Half(p.FlightTotal);
        }
        n = Math.Min(_traps.Count, 255);
        w.Byte((byte)n);
        for (int i = 0; i < n; i++)
        {
            var t = _traps[i];
            if (t.NetId == 0) t.NetId = NextNetId();
            w.UShort(t.NetId);
            w.Byte((byte)t.Kind);
            w.Byte((byte)t.Owner);
            w.Pos(t.Position);
            w.Half(t.Height);
        }
        n = Math.Min(_shots.Count, 255);
        w.Byte((byte)n);
        for (int i = 0; i < n; i++)
        {
            var s = _shots[i];
            w.Byte(s.Owner);
            w.Pos(s.Position);
            w.Half(s.Velocity.X);
            w.Half(s.Velocity.Y);
            w.Half(s.Height);
        }
    }

    private ushort NextNetId()
    {
        unchecked { _lastNetId++; }
        return _lastNetId == 0 ? _lastNetId = 1 : _lastNetId;
    }

    /// <summary>Gast: Zustand übernehmen. Würfe und Fallen behalten ihr Objekt, damit die Anzeige sie wiedererkennt.</summary>
    public void ReadState(ref ByteReader r)
    {
        Time = r.Float();
        Phase = (RacePhase)r.Byte();
        _countdown = r.Half();
        foreach (var c in _racers) ReadRacer(ref r, c);
        _order.Clear();
        _order.AddRange(_racers.OrderBy(x => x.Place));

        for (int i = 0; i < _objects.Count; i += 8)
        {
            int bits = r.Byte();
            for (int k = 0; k < 8 && i + k < _objects.Count; k++) _objects[i + k].Cooldown = (bits & 1 << k) != 0 ? 0f : 1f;
        }

        var oldShots = _projectiles.ToDictionary(p => p.NetId);
        _projectiles.Clear();
        for (int i = 0, n = r.Byte(); i < n; i++)
        {
            ushort id = r.UShort();
            var kind = (ProjectileKind)r.Byte();
            int owner = r.Byte();
            var pos = r.Pos();
            var vel = new Vector2(r.Half(), r.Half());
            float ground = r.Half(), flight = r.Half(), total = r.Half();
            if (!oldShots.TryGetValue(id, out var p) || p.Kind != kind)
                p = new RaceProjectile { NetId = id, Kind = kind, Owner = owner, FlightTotal = total, Started = true, Life = 1f };
            p.Position = pos;
            p.Velocity = vel;
            p.Base = ground;
            p.Flight = flight;
            _projectiles.Add(p);
        }
        var oldTraps = _traps.ToDictionary(t => t.NetId);
        _traps.Clear();
        for (int i = 0, n = r.Byte(); i < n; i++)
        {
            ushort id = r.UShort();
            var kind = (TrapKind)r.Byte();
            int owner = r.Byte();
            var pos = r.Pos();
            float height = r.Half();
            if (!oldTraps.TryGetValue(id, out var t) || t.Kind != kind)
                t = new RaceTrap { NetId = id, Kind = kind, Owner = owner, Position = pos, Radius = kind == TrapKind.Cream ? CreamRadius : GnomeCrewRadius, Life = 1f, Height = height };
            _traps.Add(t);
        }
        _shots.Clear();
        for (int i = 0, n = r.Byte(); i < n; i++)
        {
            byte owner = r.Byte();
            var pos = r.Pos();
            var vel = new Vector2(r.Half(), r.Half());
            _shots.Add(new RaceShot { Owner = owner, Position = pos, Velocity = vel, Height = r.Half(), Life = ShotLife });
        }
        foreach (var o in _objects) PoseObject(o);
    }

    private static void WriteRacer(ByteWriter w, Racer c)
    {
        var m = c.Model.Capture();
        w.Pos(c.Position);
        w.Float(m.Heading);
        w.Half(m.Velocity.X);
        w.Half(m.Velocity.Y);
        w.Half(m.DriftTime);
        w.Half(m.TurboTimeLeft);
        w.UShort((ushort)((m.Drifting ? 1 : 0) | (c.Airborne ? 2 : 0) | (c.Trick ? 4 : 0) | (c.Finished ? 8 : 0)
            | (c.PassedFirstThird ? 16 : 0) | (c.PassedSecondThird ? 32 : 0) | (c.PrevDrift ? 64 : 0) | (c.WasDrifting ? 128 : 0)
            | (c.PrevPerk ? 256 : 0)));
        w.Half(c.Height);
        w.Half(c.Ground);
        w.Half(c.VerticalSpeed);
        w.Half(c.AirTime);
        w.Float(c.S);
        w.Half(c.Lateral);
        w.Short((short)c.Hint);
        w.Byte((byte)(c.Shortcut + 1));
        w.Byte((byte)Math.Clamp(c.Lap, 0, 255));
        w.Float(c.Progress);
        w.Byte((byte)c.Place);
        w.Float(c.FinishTime);
        w.Float(c.LapStartTime);
        w.Float(c.BestLap);
        w.Byte((byte)c.Surface);
        w.Half(c.SpeedFactor);
        w.Byte((byte)c.Item);
        w.Byte((byte)c.ItemCharges);
        w.Half(c.ItemRoll);
        w.Half(c.SpecialCharge);
        w.Half(c.PerkMeter);
        w.Half(c.SpinTime);
        w.Half(c.FreezeTime);
        w.Half(c.StopTime);
        w.Half(c.BlindTime);
        w.Half(c.SlowTime);
        w.Half(c.SlowFactor);
        w.Half(c.ShieldTime);
        w.Half(c.VisualSpin);
        w.Byte((byte)Math.Clamp(c.Ammo, 0, 255));
        w.Half(c.ReloadTime);
        w.Half(c.Wobble);
        w.UShort((ushort)Math.Min(c.ShotHits, ushort.MaxValue));
    }

    private static void ReadRacer(ref ByteReader r, Racer c)
    {
        c.Position = r.Pos();
        float heading = r.Float();
        var vel = new Vector2(r.Half(), r.Half());
        float drift = r.Half(), turbo = r.Half();
        int f = r.UShort();
        c.Model.Restore(new ArcadeDriveModel.State(heading, vel, (f & 1) != 0, drift, turbo, 0f, 1f));
        c.Airborne = (f & 2) != 0;
        c.Trick = (f & 4) != 0;
        c.Finished = (f & 8) != 0;
        c.PassedFirstThird = (f & 16) != 0;
        c.PassedSecondThird = (f & 32) != 0;
        c.PrevDrift = (f & 64) != 0;
        c.WasDrifting = (f & 128) != 0;
        c.PrevPerk = (f & 256) != 0;
        c.Height = r.Half();
        c.Ground = r.Half();
        c.VerticalSpeed = r.Half();
        c.AirTime = r.Half();
        c.S = r.Float();
        c.Lateral = r.Half();
        c.Hint = r.Short();
        c.Shortcut = r.Byte() - 1;
        c.Lap = r.Byte();
        c.Progress = r.Float();
        c.Place = r.Byte();
        c.FinishTime = r.Float();
        c.LapStartTime = r.Float();
        c.BestLap = r.Float();
        c.Surface = (TrackSurface)r.Byte();
        c.SpeedFactor = r.Half();
        c.Item = (RaceItem)r.Byte();
        c.ItemCharges = r.Byte();
        c.ItemRoll = r.Half();
        c.SpecialCharge = r.Half();
        c.PerkMeter = r.Half();
        c.SpinTime = r.Half();
        c.FreezeTime = r.Half();
        c.StopTime = r.Half();
        c.BlindTime = r.Half();
        c.SlowTime = r.Half();
        c.SlowFactor = r.Half();
        c.ShieldTime = r.Half();
        c.VisualSpin = r.Half();
        c.Ammo = r.Byte();
        c.ReloadTime = r.Half();
        c.Wobble = r.Half();
        c.ShotHits = r.UShort();
    }

    /// <summary>
    /// Gast: den eigenen Wagen einen Tick weiterrechnen (Fahren, Bande, Höhe), ohne Ereignisse und ohne Karten, Waffen
    /// oder Heimvorteil auszulösen. Der nächste Snapshot setzt ihn auf den Host-Stand zurück, dann rechnet der Gast seine
    /// noch unbestätigten Eingaben neu.
    /// </summary>
    public void PredictOwn(int racer, in RaceControls c, float dt)
    {
        if (Phase != RacePhase.Running) return;
        _silent = true;
        try { StepRacer(_racers[racer], new RaceControls(c.Drive, default, false, false, false), dt); }
        finally { _silent = false; }
    }

    /// <summary>Gast zwischen zwei Snapshots: alles außer dem eigenen Wagen (<paramref name="own"/>, −1 = keiner) weiterschieben.</summary>
    public void Extrapolate(int own, float dt)
    {
        if (Phase == RacePhase.Countdown) { _countdown = MathF.Max(0f, _countdown - dt); return; }
        if (Phase != RacePhase.Running) return;
        Time += dt;
        foreach (var r in _racers)
        {
            if (r.Index == own) continue;
            r.Position += r.Model.Velocity * dt;
            if (r.SpinTime > 0f) r.VisualSpin += 13f * dt;
            if (r.Airborne)
            {
                r.VerticalSpeed -= Gravity * dt;
                r.Height = MathF.Max(r.Ground, r.Height + r.VerticalSpeed * dt);
            }
            else r.Height += r.VerticalSpeed * dt;
        }
        foreach (var p in _projectiles)
        {
            if (p.IsLob) p.Flight = MathF.Min(p.FlightTotal, p.Flight + dt);
            else p.Position += p.Velocity * dt;
        }
        for (int i = 0; i < _shots.Count; i++)
        {
            var s = _shots[i];
            s.Position += s.Velocity * dt;
            _shots[i] = s;
        }
        foreach (var o in _objects) PoseObject(o);
    }

    public static void WriteEvents(ByteWriter w, IReadOnlyList<RaceEvent> events)
    {
        int n = Math.Min(events.Count, 255);
        w.Byte((byte)n);
        for (int i = 0; i < n; i++)
        {
            var e = events[i];
            w.Byte((byte)e.Kind);
            w.Byte((byte)(e.Racer + 1));
            w.Byte((byte)(e.Other + 1));
            w.Byte((byte)e.Item);
            w.Byte((byte)e.Hit);
            w.Pos(e.Position);
        }
    }

    public static void ReadEvents(ref ByteReader r, List<RaceEvent> into)
    {
        for (int i = 0, n = r.Byte(); i < n; i++)
        {
            var kind = (RaceEventKind)r.Byte();
            int racer = r.Byte() - 1, other = r.Byte() - 1;
            var item = (RaceItem)r.Byte();
            var hit = (RaceHit)r.Byte();
            into.Add(new RaceEvent(kind, racer, other, item, r.Pos(), hit));
        }
    }
}
