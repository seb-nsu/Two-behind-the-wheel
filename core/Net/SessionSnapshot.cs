using System;
using System.Collections.Generic;
using System.Numerics;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Run;

namespace ZweiAmSteuer.Core.Net;

/// <summary>Alles, was der Gast pro Snapshot vom Host übernimmt (außer Fahrzeug, das liefert <see cref="VehicleNetState"/>).</summary>
public sealed class SessionParts
{
    public required SeatAssignment Seats { get; init; }
    public required CombatWorld Combat { get; init; }
    public required RunDirector Director { get; init; }
    public required CardDraft Draft { get; init; }
    public required SpecialSlot Special { get; init; }
    public required CardPool Pool { get; init; }
    /// <summary>Chefin und Blame-Tracker (optional, damit ältere Tests ohne auskommen).</summary>
    public ChefRadio Chef { get; init; } = new();
    /// <summary>Trinkgeld-Kette und Tagesaufträge (seit Version 16, optional wie die Chefin).</summary>
    public ShiftScore Shift { get; init; } = new();
}

/// <summary>
/// Snapshot Host → Gast (30 Hz, GDD 15.2). Der Host ist autoritativ; der Gast zeigt nur an (außer dem Fahrzeug,
/// wenn er selbst fährt, siehe <see cref="PredictionCorrector"/>). Positionen auf 1 cm quantisiert, Drops nur im
/// Umkreis des Fahrzeugs. Typisch 2–4 KB pro Snapshot.
/// </summary>
public static class SessionSnapshot
{
    /// <summary>Drops weiter weg sind nicht im Bild und gehen nicht mit.</summary>
    public const float DropCullRadius = 70f;

    public static void Write(ByteWriter w, uint hostTick, uint ackGuestTick, int hostRepeats, in VehicleNetState vehicle, SessionParts s)
    {
        w.Clear();
        w.Byte((byte)NetMessage.Snapshot);
        w.UInt(hostTick);
        w.UInt(ackGuestTick);
        w.Byte((byte)Math.Min(hostRepeats, 255));
        vehicle.Write(w);
        w.Byte((byte)s.Seats.DriverPeer);
        w.Byte((byte)s.Seats.GunnerPeer);

        var r = s.Combat.Resources;
        w.Half(r.Hp);
        w.Half(r.MaxHp);
        w.Half(r.Fuel);
        w.UShort((ushort)Math.Min(r.Xp, ushort.MaxValue));
        w.Byte((byte)Math.Min(r.Level, 255));
        w.UShort((ushort)Math.Min(r.Kills, ushort.MaxValue));
        w.Half(s.Combat.InvulnerableTime);

        s.Director.Write(w);
        s.Draft.Write(w);
        s.Special.Write(w);
        w.Byte((byte)s.Pool.Count);
        for (int i = 0; i < s.Pool.Count; i++) w.Byte((byte)s.Pool.TakenCount(i));

        s.Combat.Report.Write(w);
        s.Chef.Write(w);
        s.Shift.Write(w);
        WriteCombat(w, s.Combat, new Vector2(vehicle.Position.X, vehicle.Position.Z));
    }

    private static void WriteCombat(ByteWriter w, CombatWorld c, Vector2 center)
    {
        w.Half(c.WheelAngle);
        w.Byte((byte)(c.MortarCharge * 255f));
        w.Byte((byte)(c.SpecialCharge * 255f));
        w.Byte((byte)(c.Heat * 255f));
        w.Byte((byte)((c.Overheated ? 1 : 0) | (c.Jammed ? 2 : 0) | (c.HotStreak > 0f ? 4 : 0) | (c.CreamSplat > 0f ? 8 : 0) | (c.SlipTimer > 0f ? 16 : 0) | (c.FireRamTimer > 0f ? 32 : 0)));
        w.Byte((byte)c.Flavor);
        w.Byte((byte)c.SoftServeShots);
        w.Byte((byte)c.TotalRamHits);
        // Bimmel (Protokoll 19): Zähler, Pause in Vierteln einer Sekunde, Bit 7 = Melodie läuft.
        w.Byte(c.ChimeSeq);
        w.Byte((byte)(Math.Min(127, (int)MathF.Ceiling(c.ChimeCooldownLeft * 4f)) | (c.ChimeTime > 0f ? 128 : 0)));
        // Förderband des Müllwagens (Protokoll 18): Anzahl, Teile, richtig/falsch sortiert.
        var band = c.Band;
        w.Byte((byte)band.Length);
        foreach (var b in band) w.Byte((byte)b);
        w.UShort((ushort)Math.Min(c.Sorted, ushort.MaxValue));
        w.UShort((ushort)Math.Min(c.WrongSorts, ushort.MaxValue));
        // Grasfangkorb des Traktors (Protokoll 20).
        w.Byte((byte)(c.Basket * 255f));
        // Pizza-Ofen des Rollers und Wasserdruck der Feuerwehr (Protokoll 22).
        w.Byte((byte)c.OvenCount);
        w.Byte((byte)(c.OvenHeat * 255f));
        w.Byte((byte)(c.WaterPressure * 255f));
        // Düse der Feuerwehr (Bit 0–1) und Traktor presst gerade einen Heuballen (Bit 4), Protokoll 33.
        w.Byte((byte)((byte)c.Nozzle | (c.BalePressing ? 16 : 0)));
        // Fahrschulwagen (Protokoll 23): Ansage (Schild, Phase), Restzeit in Zehntelsekunden, Leitkegel (Bit 0: fliegt).
        w.Byte((byte)((byte)c.Sign | (byte)c.SignPhase << 4));
        w.Byte((byte)Math.Clamp(c.SignTimeLeft * 10f, 0f, 255f));
        var cones = c.Cones;
        w.Byte((byte)Math.Min(cones.Length, 255));
        for (int i = 0; i < cones.Length && i < 255; i++)
        {
            w.Pos(cones[i].Pos);
            w.Byte((byte)(cones[i].Flying ? 1 : 0));
        }
        var customers = c.Customers.Items;
        w.Byte((byte)customers.Length);
        foreach (ref readonly var k in customers)
        {
            w.Pos(k.Pos);
            w.Byte((byte)((byte)k.Wants | (byte)k.State << 4 | (k.Heard ? 64 : 0) | (k.Vip ? 128 : 0)));
            w.Byte((byte)Math.Clamp(k.Patience / Math.Max(1f, k.MaxPatience) * 255f, 0f, 255f));
            w.Byte(k.Id);
            if (k.Vip) w.Byte(k.Courses); // Protokoll 32: VIP-Kunde mit offenen Gängen
        }
        // Schichtereignis (Protokoll 32): laufendes, Restzeit in Sekunden, Zähler und Art des zuletzt beendeten.
        w.Byte((byte)c.ActiveEvent);
        w.Byte((byte)Math.Clamp(MathF.Ceiling(c.EventTimeLeft), 0f, 255f));
        w.Byte(c.EventEndSeq);
        w.Byte((byte)((byte)c.LastEndedEvent | (c.LastEventSucceeded ? 128 : 0)));
        var enemies = c.Enemies.Items;
        w.UShort((ushort)enemies.Length);
        foreach (ref readonly var e in enemies)
        {
            w.UShort(e.Id);
            w.Pos(e.Pos);
            // Bit 0–1 Angriffszustand, 6 Sandeimer (C-08, Protokoll 11).
            w.Byte((byte)((byte)e.State & 3 | (e.SlowTimer > 0f ? 4 : 0) | (e.HitFlash > 0f ? 8 : 0)
                | (e.FrozenTimer > 0f ? 16 : 0) | (e.StunTimer > 0f ? 32 : 0) | (e.Armor > 0f ? 64 : 0) | (e.FlipTimer > 0f ? 128 : 0)));
            w.Byte((byte)Math.Clamp(e.Hp / Math.Max(1f, e.MaxHp) * 255f, 0f, 255f));
            // Typ im oberen, Mützenfarbe im unteren Halbbyte (C-07, Protokoll 10).
            // Typ ab 15 (Abschlussbosse, Protokoll 22): 15 im Halbbyte, der echte Typ im nächsten Byte.
            bool wide = (byte)e.Type >= 15;
            w.Byte((byte)((wide ? 15 : (byte)e.Type) << 4 | (byte)e.Cap & 0x0F));
            if (wide) w.Byte((byte)e.Type);
            if (e.HasHeading) w.Half(e.Heading);
            if (e.Boss) w.UShort((ushort)Math.Min(e.MaxHp, ushort.MaxValue));
            if (e.Boss && !e.CrabBoss)
            {
                w.Byte((byte)((byte)e.Move & 0x7F | (e.Enraged ? 0x80 : 0)));
                w.Byte((byte)Math.Clamp(e.Gauge * 255f, 0f, 255f));
            }
        }

        var shots = c.Projectiles.Items;
        w.UShort((ushort)shots.Length);
        foreach (ref readonly var p in shots)
        {
            w.Pos(p.Pos);
            w.Half(p.Vel.X);
            w.Half(p.Vel.Y);
            w.Byte((byte)((byte)p.Kind | (byte)p.Flavor << 4));
        }

        var drops = c.Drops.Items;
        int countPos = w.Length;
        w.UShort(0);
        int n = 0;
        float r2 = DropCullRadius * DropCullRadius;
        foreach (ref readonly var d in drops)
        {
            if (Vector2.DistanceSquared(d.Pos, center) > r2) continue;
            w.Pos(d.Pos);
            w.Byte((byte)d.Kind);
            n++;
        }
        w.PatchUShort(countPos, (ushort)n);

        countPos = w.Length;
        w.UShort(0);
        n = 0;
        foreach (ref readonly var h in c.Hazards.Items)
        {
            if (Vector2.DistanceSquared(h.Pos, center) > r2) continue;
            w.Pos(h.Pos);
            w.Byte((byte)Math.Clamp(h.Radius * 20f, 0f, 255f));
            w.Byte((byte)((byte)h.Kind | (h.Life < 0.5f ? 0x80 : 0)));
            n++;
        }
        w.PatchUShort(countPos, (ushort)n);
    }

    public readonly record struct Header(uint HostTick, uint AckGuestTick, int HostRepeats);

    /// <summary>Gast: Snapshot einlesen und in die Anzeige-Objekte übernehmen.</summary>
    public static Header Read(ReadOnlySpan<byte> message, out VehicleNetState vehicle, SessionParts s, CombatReplica replica) =>
        Read(message, out vehicle, s, replica, out _);

    /// <param name="extraOffset">Ab hier stehen Zusatzdaten, die das Spiel selbst angehängt hat (z. B. Greifhaken-Anzeige).</param>
    public static Header Read(ReadOnlySpan<byte> message, out VehicleNetState vehicle, SessionParts s, CombatReplica replica, out int extraOffset)
    {
        var r = new ByteReader(message);
        if ((NetMessage)r.Byte() != NetMessage.Snapshot) throw new FormatException("Kein Snapshot");
        var header = new Header(r.UInt(), r.UInt(), r.Byte());
        vehicle = VehicleNetState.Read(ref r);
        int driver = r.Byte(), gunner = r.Byte();
        if (driver != s.Seats.DriverPeer || gunner != s.Seats.GunnerPeer) s.Seats.Set(driver, gunner);

        float hp = r.Half(), maxHp = r.Half(), fuel = r.Half();
        int xp = r.UShort(), level = r.Byte(), kills = r.UShort();
        s.Combat.Resources.LoadReplica(hp, maxHp, fuel, xp, level, kills);
        s.Combat.InvulnerableTime = r.Half();

        s.Director.Read(ref r);
        s.Draft.Read(ref r);
        s.Special.Read(ref r);
        int cards = r.Byte();
        for (int i = 0; i < cards; i++)
        {
            int taken = r.Byte();
            if (i >= s.Pool.Count) continue;
            // Werte-Karten auch beim Gast anwenden, damit z. B. die Zahl der Waffelräder stimmt.
            while (s.Pool.TakenCount(i) < taken) s.Pool.Take(i, s.Combat.Stats);
        }

        s.Combat.Report.Read(ref r);
        s.Chef.Read(ref r);
        s.Shift.Read(ref r);
        replica.Apply(ref r, s.Combat, header.HostTick);
        extraOffset = message.Length - r.Remaining;
        return header;
    }
}

/// <summary>
/// Gast-Seite der Kampf-Anzeige: übernimmt Gegner, Projektile und Drops aus Snapshots und glättet zwischen zwei
/// Snapshots (Gegner per Interpolation über ihre <see cref="Enemy.Id"/>, Projektile per Fortschreiben).
/// </summary>
public sealed class CombatReplica
{
    private readonly Enemy[] _enemies = new Enemy[EnemyField.Capacity];
    private readonly Vector2[] _target = new Vector2[EnemyField.Capacity];
    private readonly Vector2[] _from = new Vector2[EnemyField.Capacity];
    private readonly Projectile[] _shots = new Projectile[ProjectilePool.Capacity];
    private readonly Drop[] _drops = new Drop[DropField.Capacity];
    private readonly Hazard[] _hazards = new Hazard[HazardField.Capacity];
    private readonly Customer[] _customers = new Customer[CustomerField.Capacity];
    private readonly Dictionary<ushort, Vector2> _previous = new(EnemyField.Capacity);
    private float _sinceSnapshot;

    /// <summary>Host-Tick, den der Gast gerade sieht (geht als ViewTick zurück, für den Rewind).</summary>
    public uint ViewTick { get; private set; }
    private uint _snapshotTick;

    /// <summary>Wohin Gegner <paramref name="i"/> laut letztem Snapshot gehört (die Anzeige gleitet noch dorthin).</summary>
    public Vector2 TargetOf(int i) => _target[i];

    public void Apply(ref ByteReader r, CombatWorld w, uint hostTick)
    {
        w.SetReplicaWheelAngle(r.Half());
        w.SetReplicaMortar(r.Byte() / 255f);
        w.SetReplicaSpecial(r.Byte() / 255f);
        float heat = r.Byte() / 255f;
        byte hf = r.Byte();
        w.SetReplicaHeat(heat, (hf & 1) != 0, (hf & 2) != 0, (hf & 4) != 0);
        w.SetReplicaCreamSplat((hf & 8) != 0);
        w.SetReplicaSlip((hf & 16) != 0);
        w.FireRamTimer = (hf & 32) != 0 ? 1f : 0f; // Feuer-Rammbock nur für die Anzeige (Vulkan-Freizeitpark)
        w.Flavor = (IceFlavor)r.Byte();
        w.SetReplicaCounters(r.Byte(), r.Byte());
        byte chimeSeq = r.Byte();
        byte chime = r.Byte();
        w.SetReplicaChime(chimeSeq, (chime & 127) / 4f, (chime & 128) != 0);
        int bandCount = Math.Min((int)r.Byte(), CombatWorld.BandCapacity);
        Span<IceFlavor> band = stackalloc IceFlavor[CombatWorld.BandCapacity];
        for (int i = 0; i < bandCount; i++) band[i] = (IceFlavor)r.Byte();
        int sorted = r.UShort();
        w.SetReplicaBand(band[..bandCount], sorted, r.UShort());
        float basket = r.Byte() / 255f;
        int oven = r.Byte();
        w.SetReplicaOven(oven, r.Byte() / 255f);
        float pressure = r.Byte() / 255f;
        byte tools = r.Byte();
        w.SetReplicaBasket(basket, (tools & 16) != 0);
        w.SetReplicaPressure(pressure, (WaterNozzle)(tools & 3));
        byte sign = r.Byte();
        w.SetReplicaSign((DrivingSign)(sign & 0x0F), (SignPhase)(sign >> 4 & 3), r.Byte() / 10f);
        int coneCount = r.Byte();
        Span<Cone> cones = stackalloc Cone[coneCount];
        for (int i = 0; i < coneCount; i++)
        {
            var pos = r.Pos();
            // Fliegende Kegel nur als Markierung (Richtung egal, die Optik interpoliert die Lage).
            cones[i] = new Cone { Pos = pos, Vel = (r.Byte() & 1) != 0 ? Vector2.UnitX : Vector2.Zero, Life = 1f, Hp = 1f };
        }
        w.SetReplicaCones(cones);
        int customers = r.Byte();
        for (int i = 0; i < customers; i++)
        {
            var pos = r.Pos();
            byte kb = r.Byte();
            float patience = r.Byte() / 255f * CustomerField.Patience;
            byte id = r.Byte();
            byte courses = (kb & 128) != 0 ? r.Byte() : (byte)0;
            if (i < _customers.Length)
                _customers[i] = new Customer { Pos = pos, Wants = (IceFlavor)(kb & 0x0F), State = (CustomerState)(kb >> 4 & 3), Heard = (kb & 64) != 0, Patience = patience, MaxPatience = CustomerField.Patience, Id = id, Courses = courses };
        }
        w.Customers.LoadReplica(_customers.AsSpan(0, Math.Min(customers, _customers.Length)));
        var activeEvent = (ShiftEvent)r.Byte();
        float eventLeft = r.Byte();
        byte endSeq = r.Byte();
        byte ended = r.Byte();
        w.SetReplicaShiftEvent(activeEvent, eventLeft, endSeq, (ShiftEvent)(ended & 0x7F), (ended & 128) != 0);

        // Bisherige Anzeige-Positionen merken, damit neue Ziele weich angefahren werden.
        _previous.Clear();
        foreach (ref readonly var e in w.Enemies.Items) _previous[e.Id] = e.Pos;

        int n = r.UShort();
        for (int i = 0; i < n; i++)
        {
            ushort id = r.UShort();
            var pos = r.Pos();
            byte flags = r.Byte();
            float hpFrac = r.Byte() / 255f;
            byte tc = r.Byte();
            var cap = (IceFlavor)(tc & 0x0F);
            var type = (EnemyArchetype)(tc >> 4);
            if ((int)type == 15) type = (EnemyArchetype)r.Byte();
            if ((int)type >= EnemyArchetypes.All.Length) type = EnemyArchetype.Gnome;
            var def = EnemyArchetypes.Get(type);
            bool boss = def.IsBoss;
            float heading = 0f;
            float maxHp = def.Hp;
            if (def.Movement is EnemyMovement.SlowTurn or EnemyMovement.Charge or EnemyMovement.Swoop or EnemyMovement.Boss) heading = r.Half(); // wie Enemy.HasHeading
            if (boss) maxHp = r.UShort();
            var move = BossMove.None;
            bool enraged = false;
            float gauge = 0f;
            if (boss && type != EnemyArchetype.CrabBoss)
            {
                byte mb = r.Byte();
                move = (BossMove)(mb & 0x7F);
                enraged = (mb & 0x80) != 0;
                gauge = r.Byte() / 255f;
            }
            if (i >= _enemies.Length) continue;
            _enemies[i] = new Enemy
            {
                Id = id,
                Pos = pos,
                Type = type,
                SlowTimer = (flags & 4) != 0 ? 0.1f : 0f,
                HitFlash = (flags & 8) != 0 ? 0.1f : 0f, // wie beim Host (EnemyField: 0,1 s), sonst blitzt es beim Gast schwächer
                FrozenTimer = (flags & 16) != 0 ? 0.1f : 0f,
                StunTimer = (flags & 32) != 0 ? 0.1f : 0f,
                Heading = heading,
                FlipTimer = (flags & 128) != 0 ? 0.1f : 0f,
                State = (EnemyState)(flags & 3),
                Armor = (flags & 64) != 0 ? 1f : 0f,
                MaxHp = maxHp,
                Cap = cap,
                Move = move,
                Enraged = enraged,
                Gauge = gauge,
                Hp = Math.Max(0.01f, hpFrac * maxHp),
                Radius = def.Radius,
            };
            _target[i] = pos;
            _from[i] = _previous.TryGetValue(id, out var prev) && Vector2.DistanceSquared(prev, pos) < 25f ? prev : pos;
        }
        n = Math.Min(n, _enemies.Length);
        for (int i = 0; i < n; i++) _enemies[i].Pos = _from[i];
        w.Enemies.LoadReplica(_enemies.AsSpan(0, n));

        int shots = r.UShort();
        for (int i = 0; i < shots; i++)
        {
            var pos = r.Pos();
            var vel = new Vector2(r.Half(), r.Half());
            byte kb = r.Byte();
            if (i < _shots.Length) _shots[i] = new Projectile { Pos = pos, Vel = vel, Kind = (ProjectileKind)(kb & 0x0F), Flavor = (IceFlavor)(kb >> 4), Life = 1f };
        }
        w.Projectiles.LoadReplica(_shots.AsSpan(0, Math.Min(shots, _shots.Length)));

        int drops = r.UShort();
        for (int i = 0; i < drops; i++)
        {
            var pos = r.Pos();
            var kind = (DropKind)r.Byte();
            if (i < _drops.Length) _drops[i] = new Drop { Pos = pos, Kind = kind };
        }
        w.Drops.LoadReplica(_drops.AsSpan(0, Math.Min(drops, _drops.Length)));

        int hazards = r.UShort();
        for (int i = 0; i < hazards; i++)
        {
            var pos = r.Pos();
            float radius = r.Byte() / 20f;
            byte kb = r.Byte();
            if (i < _hazards.Length)
                _hazards[i] = new Hazard { Pos = pos, Radius = radius, Kind = (HazardKind)(kb & 0x7F), Life = (kb & 0x80) != 0 ? 0.3f : 1f };
        }
        w.Hazards.LoadReplica(_hazards.AsSpan(0, Math.Min(hazards, _hazards.Length)));

        _snapshotTick = hostTick;
        _sinceSnapshot = 0f;
        ViewTick = hostTick;
    }

    /// <summary>Pro Gast-Tick: Gegner zwischen alter und neuer Position gleiten lassen, Projektile fortschreiben.</summary>
    public void Advance(CombatWorld w, float dt)
    {
        _sinceSnapshot += dt;
        float interval = Protocol.SnapshotEveryTicks / 60f;
        float a = Math.Clamp(_sinceSnapshot / interval, 0f, 1f);
        int n = w.Enemies.Count;
        for (int i = 0; i < n; i++) w.Enemies[i].Pos = Vector2.Lerp(_from[i], _target[i], a);
        ViewTick = _snapshotTick + (uint)(a * Protocol.SnapshotEveryTicks) - Protocol.SnapshotEveryTicks;
        w.Projectiles.AdvanceReplica(dt);
        w.AdvanceReplicaWheel(dt);
    }
}
