using System;
using System.Collections.Generic;
using System.Numerics;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Duel;

/// <summary>1:1 (jeder steuert seinen Wagen solo) oder 2:2 (je Wagen Fahrer und Schütze).</summary>
public enum DuelFormat : byte { OneVsOne, TwoVsTwo }

public enum DuelPhase : byte { Countdown, Running, Finished }

/// <summary>
/// Steuerung eines Duell-Wagens in einem Tick. Tasten werden gehalten übergeben, die Simulation erkennt das Drücken.
/// <see cref="Aim"/> ist der Zielpunkt in der Welt (X, Z). <see cref="Oil"/> legt die Ölspur, <see cref="Bell"/> läutet
/// die Lockvogel-Bimmel, <see cref="Hook"/> wirft den Greifhaken (Kanister holen oder beim Gegner klauen).
/// </summary>
public readonly record struct DuelControls(DriverControls Drive, Vector2 Aim, bool Fire, bool Hook, bool Oil, bool Bell, bool Flavor, bool Special = false);

/// <summary>Was im Duell passiert, für Töne, Banner und Tests.</summary>
public enum DuelEventKind : byte
{
    CountdownTick, Go, Kill, Served, Stolen, CustomerLost, ShotHit, RamHit, OilDropped, OilSlip, BellRung, Lured,
    CanisterTaken, CanisterStolen, ZoneOpened, ZoneBlocked, Delivered, ZoneClosed, Wrecked, TimeUp, FinalMinute,
    /// <summary>Sonderwaffe abgefeuert (Other = <see cref="VehicleSpecialWeapon"/>) bzw. hat den Gegner erwischt.</summary>
    SpecialFired, SpecialHit,
}

public readonly record struct DuelEvent(DuelEventKind Kind, int Team, int Other = -1, int Points = 0, Vector2 Pos = default);

/// <summary>Ein Wagen im Duell. Ändern darf ihn nur <see cref="DuelSimulation"/>.</summary>
public sealed class DuelCar
{
    internal DuelCar(int team, VehicleKind kind)
    {
        Team = team;
        Kind = kind;
        Model = new ArcadeDriveModel(Vehicles.Tuning(kind)) { SuppressEvents = true };
        Arc = Vehicles.Arc(kind);
        MaxHp = DuelSimulation.CarHp + Vehicles.HpBonus(kind) + DuelSimulation.DuelHpAdjust(kind);
        Hp = MaxHp;
    }

    public int Team { get; }
    public VehicleKind Kind { get; }
    public ArcadeDriveModel Model { get; }
    public FiringArc Arc { get; }
    public Vector2 Position { get; internal set; }
    public float Heading => Model.Heading;
    public Vector2 Forward => Model.Forward;
    public float MaxHp { get; }
    public float Hp { get; internal set; }
    /// <summary>Tank 0..1. Setzbar für Aufstellungen und Tests.</summary>
    public float Fuel { get; set; } = 1f;
    public bool Wrecked => Hp <= 0f;
    public int Score { get; internal set; }
    public IceFlavor Flavor { get; internal set; } = IceFlavor.Strawberry;
    /// <summary>Sorte wechselt von selbst (1:1 und Computer-Wagen, wie die Solo-Doppelsteuerung).</summary>
    public bool AutoFlavor { get; set; }
    public float SlipTime { get; internal set; }
    public float OilCooldown { get; internal set; }
    public float BellCooldown { get; internal set; }
    public float HookCooldown { get; internal set; }
    /// <summary>Sonderwaffe 0..1, lädt über die eigenen Punkte (DuelSimulation.Special.cs). Setzbar für Tests.</summary>
    public float SpecialCharge { get; set; } = DuelSimulation.SpecialStartCharge;
    public bool SpecialReady => SpecialCharge >= 1f;
    public VehicleSpecialWeapon Special => Vehicles.Special(Kind);
    /// <summary>Gebremst durch Eiskugel, Brautstrauß-Gedränge oder Leitkegel.</summary>
    public float SlowTime { get; internal set; }
    public float SlowFactor { get; internal set; } = 1f;
    internal int ScoreSeen;
    internal float ShotCooldown;
    internal float RamCooldown;
    internal float ManualFlavorTime;
    internal DuelControls Prev;

    // Statistik
    public int Kills { get; internal set; }
    public int Served { get; internal set; }
    public int Delivered { get; internal set; }
    public int ShotHits { get; internal set; }
    public int RamHits { get; internal set; }
    public int Steals { get; internal set; }
    public int OilDrops { get; internal set; }
    public int Bells { get; internal set; }
    public int Specials { get; internal set; }
    public float DamageDealt { get; internal set; }
}

public struct DuelGnome
{
    public Vector2 Pos;
    public float Hp;
    public IceFlavor Cap;
    /// <summary>Gelockt: läuft diesem Team-Wagen nach, solange <see cref="LureTime"/> läuft (−1 = nächster Wagen).</summary>
    public int LureTeam;
    public float LureTime;
    public float ContactCooldown;
    public Vector2 Knock;
}

public struct DuelCustomer
{
    public Vector2 Pos;
    public IceFlavor Wants;
    public float Patience;
}

public struct DuelShot
{
    public Vector2 Pos;
    public Vector2 Vel;
    public float Life;
    public int Team;
    public IceFlavor Flavor;
}

public struct DuelSlick
{
    public Vector2 Pos;
    public float Life;
    public int Team;
}

/// <summary>
/// Duell und Wettkampf (GDD 12.1, gebaut 07.12.2026): zwei Wagen auf einem Strandparkplatz, je ein Team. Wer den anderen
/// Wagen zum Wrack fährt, gewinnt sofort; sonst gewinnt bei Zeitablauf, wer mehr Punkte hat. Punkte gibt es für Zwerge,
/// bediente Kunden, Lieferstopps, Treffer am Gegner und geklaute Kanister. Sabotage: Kunden wegschnappen, Ölspur legen,
/// Lockvogel-Bimmel (Zwerge laufen dem Gegner nach), Greifhaken klaut Sprit, Lieferzone blockieren (stehen beide drin,
/// zählt keiner). Enginefrei und deterministisch: Tests und Bots fahren es ohne Godot, später kann der Host es rechnen.
/// </summary>
public sealed partial class DuelSimulation
{
    public const float ArenaHalf = 62f;
    public const float CarRadius = 2.1f;
    public const float CarHp = 260f;

    /// <summary>
    /// Ausgleich nur fürs Duell (10.12.2026, Bot-Abgleich aller Paarungen): Schussfeld und Wendigkeit wiegen Wagen gegen
    /// Wagen schwerer als gegen die Horde. Rundum-Schützen (Traktor) und schnelle Seitenschützen (Pizza-Roller) gewannen
    /// ohne Ausgleich 70–90 %, die Limousine mit Schussfeld nur nach hinten 15 %. Mit Ausgleich liegen alle
    /// sieben Wagen mit Sonderwaffen bei 41–56 % Siegen (24 Duelle je Paarung, CarHp 260).
    /// Nach dem Koop-Ausgleich der Limousine, des Pizza-Rollers und der Feuerwehr (10.12.2026: mehr Panzer, Rammbügel, breiteres
    /// Schussfeld, Müllwagen mit Ramm-Front) hier nachgezogen: 44–55 % Siege.
    /// </summary>
    public static float DuelHpAdjust(VehicleKind k) => k switch
    {
        VehicleKind.GarbageTruck => 50f,
        VehicleKind.LawnTractor => -90f,
        VehicleKind.WeddingLimo => -15f,
        VehicleKind.PizzaScooter => -130f,
        VehicleKind.FireEngine => -85f,
        VehicleKind.DrivingSchool => -20f,
        _ => 0f,
    };
    public const float MatchLength = 4f * 60f;
    public const float CountdownLength = 3f;

    // Schießen
    public const float ShotInterval = 0.16f;
    public const float ShotSpeed = 30f;
    public const float ShotLife = 0.75f;
    public const float ShotDamageGnome = 10f;
    /// <summary>Gegen den anderen Wagen schwächer: sonst entschiede nur das Dauerfeuer.</summary>
    public const float ShotDamageCar = 0.15f;

    // Rammen
    public const float RamMinSpeed = 5f;
    public const float RamDamagePerSpeed = 0.5f;
    public const float RamCooldown = 0.8f;

    // Zwerge
    public const int MaxGnomes = 140;
    public const float GnomeHp = 20f;
    public const float GnomeSpeed = 4.2f;
    public const float GnomeRadius = 0.55f;
    public const float GnomeContactDamage = 0.8f;
    public const int GnomeBase = 18;
    public const float GnomePerSecond = 0.18f;
    public const int GnomeCap = 70;

    // Kunden, Sprit, Lieferzone
    public const int MaxCustomers = 4;
    public const float CustomerEvery = 5f;
    public const float CustomerPatience = 28f;
    public const int MaxCanisters = 5;
    public const float CanisterEvery = 9f;
    public const float CanisterFuel = 0.3f;
    /// <summary>Volle Fahrt leert den Tank in gut zwei Minuten.</summary>
    public const float FuelPerSecond = 1f / 130f;
    public const float EmptySpeedFactor = 0.5f;
    public const float ZoneEvery = 40f;
    public const float ZoneRadius = 8f;
    public const float ZoneHold = 6f;
    public const float ZoneLife = 30f;

    // Sabotage
    public const float OilCooldownTime = 10f;
    public const float OilRadius = 3.6f;
    public const float OilLife = 14f;
    public const float OilSlipTime = 1.4f;
    public const float SlipGrip = 0.25f;
    public const float BellCooldownTime = 18f;
    public const float BellRadius = 24f;
    public const float LureTime = 8f;
    public const float HookCooldownTime = 7f;
    public const float HookRange = 16f;
    public const float HookAimTolerance = 6f;
    public const float StealFuel = 0.2f;
    public const float ManualFlavorHold = 4f;

    // Punkte
    public const int PointsKill = 1;
    public const int PointsServed = 10;
    public const int PointsDelivered = 40;
    /// <summary>Treffer am Gegner zählen über den Schaden: ein Punkt je so viel HP (Schuss wie Rammen).</summary>
    public const float DamagePerPoint = 2f;
    public const int PointsRamHit = 3;
    public const int PointsSteal = 5;

    private readonly DeterministicRandom _rng;
    private readonly List<DuelGnome> _gnomes = new();
    private readonly List<DuelCustomer> _customers = new();
    private readonly List<Vector2> _canisters = new();
    private readonly List<DuelShot> _shots = new();
    private readonly List<DuelSlick> _slicks = new();
    private float _customerTimer = 1.5f;
    private float _canisterTimer;
    private float _zoneTimer = ZoneEvery * 0.5f;
    private float _spawnTimer;
    private int _lastCountdown = -1;
    private bool _finalMinuteSaid;

    public DuelSimulation(DuelFormat format, VehicleKind teamA, VehicleKind teamB, uint seed = 2026)
    {
        Format = format;
        _rng = new DeterministicRandom(seed);
        Cars = new[] { new DuelCar(0, teamA), new DuelCar(1, teamB) };
        Cars[0].Position = new Vector2(-ArenaHalf * 0.6f, 0f);
        Cars[0].Model.Heading = -MathF.PI / 2f; // schaut nach +X
        Cars[1].Position = new Vector2(ArenaHalf * 0.6f, 0f);
        Cars[1].Model.Heading = MathF.PI / 2f;
        // Sitzbänke aus Strandkörben: feste Hindernisse, symmetrisch für Fairness.
        Obstacles = new[]
        {
            new Vector2(0f, 0f), new Vector2(-22f, 24f), new Vector2(22f, -24f), new Vector2(-22f, -24f), new Vector2(22f, 24f),
            new Vector2(0f, 40f), new Vector2(0f, -40f),
        };
        for (int i = 0; i < 3; i++) SpawnCanister();
    }

    public DuelFormat Format { get; }
    public DuelPhase Phase { get; private set; } = DuelPhase.Countdown;
    public float Time { get; private set; }
    public float CountdownLeft => Math.Max(0f, CountdownLength - Time);
    public float TimeLeft => Math.Max(0f, CountdownLength + MatchLength - Time);
    public DuelCar[] Cars { get; }
    public Vector2[] Obstacles { get; }
    public const float ObstacleRadius = 2.6f;
    public IReadOnlyList<DuelGnome> Gnomes => _gnomes;
    public IReadOnlyList<DuelCustomer> Customers => _customers;
    public IReadOnlyList<Vector2> Canisters => _canisters;
    public IReadOnlyList<DuelShot> Shots => _shots;
    public IReadOnlyList<DuelSlick> Slicks => _slicks;

    public bool ZoneOpen { get; private set; }
    public Vector2 ZonePos { get; private set; }
    public float ZoneTimeLeft { get; private set; }
    /// <summary>Fortschritt je Team in der offenen Zone (Sekunden).</summary>
    public float[] ZoneProgress { get; } = new float[2];
    public bool ZoneBlocked { get; private set; }

    /// <summary>Sieger-Team (0 oder 1), −1 bei Gleichstand oder solange es läuft.</summary>
    public int Winner { get; private set; } = -1;
    /// <summary>Ende durch Wrack (sonst Zeitablauf).</summary>
    public bool EndedByWreck { get; private set; }
    public int TotalKills { get; private set; }

    public event Action<DuelEvent>? Event;

    /// <summary>Wagen an eine Stelle stellen (Aufstellung, Tests), Tempo null.</summary>
    public void Place(int car, Vector2 pos, float heading)
    {
        var c = Cars[car];
        c.Position = pos;
        c.Model.Heading = heading;
        c.Model.Velocity = Vector2.Zero;
    }

    private void Raise(DuelEventKind k, int team, int other = -1, int points = 0, Vector2 pos = default) =>
        Event?.Invoke(new DuelEvent(k, team, other, points, pos));

    public void Step(ReadOnlySpan<DuelControls> controls, float dt)
    {
        if (Phase == DuelPhase.Finished || dt <= 0f) return;
        Time += dt;
        if (Phase == DuelPhase.Countdown)
        {
            int left = (int)MathF.Ceiling(CountdownLeft);
            if (left != _lastCountdown && left > 0) Raise(DuelEventKind.CountdownTick, -1, left);
            _lastCountdown = left;
            if (Time < CountdownLength) return;
            Phase = DuelPhase.Running;
            Raise(DuelEventKind.Go, -1);
        }

        for (int i = 0; i < Cars.Length; i++) DriveCar(Cars[i], controls[i], dt);
        CarCollisions();
        for (int i = 0; i < Cars.Length; i++) CarActions(Cars[i], controls[i], dt);
        TickSpecials(dt);
        SpawnGnomes(dt);
        MoveGnomes(dt);
        MoveShots(dt);
        TickCustomers(dt);
        TickCanisters(dt);
        TickZone(dt);
        TickSlicks(dt);
        for (int i = 0; i < Cars.Length; i++) TickSpecialCharge(Cars[i], dt);
        for (int i = 0; i < Cars.Length; i++) Cars[i].Prev = controls[i];

        if (!_finalMinuteSaid && TimeLeft <= 60f)
        {
            _finalMinuteSaid = true;
            Raise(DuelEventKind.FinalMinute, -1);
        }
        CheckEnd();
    }

    // ---------- Fahren ----------

    private void DriveCar(DuelCar c, in DuelControls ctl, float dt)
    {
        if (c.Wrecked) { c.Model.Velocity *= MathF.Exp(-3f * dt); c.Position += c.Model.Velocity * dt; return; }
        c.SlipTime = Math.Max(0f, c.SlipTime - dt);
        foreach (var s in _slicks)
        {
            if (s.Team == c.Team || Vector2.DistanceSquared(s.Pos, c.Position) > OilRadius * OilRadius) continue;
            if (c.SlipTime <= 0f) Raise(DuelEventKind.OilSlip, c.Team, s.Team, 0, c.Position);
            c.SlipTime = OilSlipTime;
        }
        c.Model.ExternalGripMultiplier = c.SlipTime > 0f ? SlipGrip : 1f;
        c.Model.ExternalSpeedMultiplier = (c.Fuel <= 0f ? EmptySpeedFactor : 1f) * (c.SlowTime > 0f ? c.SlowFactor : 1f);
        c.Model.DriftTurboEnabled = c.Fuel > 0f;
        c.Model.Step(ctl.Drive, dt);
        c.Position += c.Model.Velocity * dt;
        c.Fuel = Math.Max(0f, c.Fuel - FuelPerSecond * Vehicles.Fuel(c.Kind) * Math.Clamp(MathF.Abs(ctl.Drive.Throttle), 0.25f, 1f) * dt);

        // Bande und Strandkörbe
        float lim = ArenaHalf - CarRadius;
        var p = c.Position;
        if (MathF.Abs(p.X) > lim) { p.X = Math.Clamp(p.X, -lim, lim); c.Model.Velocity = new Vector2(-c.Model.Velocity.X * 0.3f, c.Model.Velocity.Y); }
        if (MathF.Abs(p.Y) > lim) { p.Y = Math.Clamp(p.Y, -lim, lim); c.Model.Velocity = new Vector2(c.Model.Velocity.X, -c.Model.Velocity.Y * 0.3f); }
        foreach (var o in Obstacles)
        {
            var d = p - o;
            float min = CarRadius + ObstacleRadius;
            float len = d.Length();
            if (len >= min || len < 1e-3f) continue;
            var n = d / len;
            p = o + n * min;
            float into = Vector2.Dot(c.Model.Velocity, n);
            if (into < 0f) c.Model.Velocity -= n * into * 1.3f;
        }
        c.Position = p;
    }

    private void CarCollisions()
    {
        var a = Cars[0];
        var b = Cars[1];
        var d = b.Position - a.Position;
        float len = d.Length();
        float min = CarRadius * 2f;
        if (len >= min || len < 1e-3f) return;
        var n = d / len;
        float push = (min - len) * 0.5f;
        a.Position -= n * push;
        b.Position += n * push;
        float va = Vector2.Dot(a.Model.Velocity, n);   // a fährt auf b zu, wenn positiv
        float vb = -Vector2.Dot(b.Model.Velocity, n);  // b fährt auf a zu, wenn positiv
        float closing = va + vb;
        if (closing > 0f)
        {
            // Impuls tauschen (gleich schwer), etwas Rückprall.
            a.Model.Velocity -= n * closing * 0.6f;
            b.Model.Velocity += n * closing * 0.6f;
        }
        Ram(a, b, va);
        Ram(b, a, vb);
    }

    private void Ram(DuelCar from, DuelCar to, float speedInto)
    {
        if (speedInto < RamMinSpeed || from.RamCooldown > 0f || from.Wrecked || to.Wrecked || Phase != DuelPhase.Running) return;
        from.RamCooldown = RamCooldown;
        float dmg = speedInto * RamDamagePerSpeed * (from.Model.IsDrifting || from.Model.IsTurbo ? 1.3f : 1f)
                    * Vehicles.RamDamage(from.Kind) * Vehicles.CollisionTaken(to.Kind);
        Damage(to, dmg, from);
        from.RamHits++;
        from.Score += PointsRamHit;
        Raise(DuelEventKind.RamHit, from.Team, to.Team, PointsRamHit, to.Position);
    }

    private void Damage(DuelCar to, float dmg, DuelCar? from)
    {
        if (to.Wrecked) return;
        to.Hp = Math.Max(0f, to.Hp - dmg);
        if (from != null)
        {
            // Punkte für Treffer am Gegner: über den Schaden, damit Dauerfeuer nicht jeden Treffer einzeln zählt.
            float before = from.DamageDealt;
            from.DamageDealt += dmg;
            from.Score += (int)(from.DamageDealt / DamagePerPoint) - (int)(before / DamagePerPoint);
        }
        if (to.Wrecked) Raise(DuelEventKind.Wrecked, to.Team, from?.Team ?? -1, 0, to.Position);
    }

    // ---------- Schütze und Sabotage ----------

    private void CarActions(DuelCar c, in DuelControls ctl, float dt)
    {
        c.ShotCooldown -= dt;
        c.RamCooldown = Math.Max(0f, c.RamCooldown - dt);
        c.OilCooldown = Math.Max(0f, c.OilCooldown - dt);
        c.BellCooldown = Math.Max(0f, c.BellCooldown - dt);
        c.HookCooldown = Math.Max(0f, c.HookCooldown - dt);
        c.ManualFlavorTime = Math.Max(0f, c.ManualFlavorTime - dt);
        if (c.Wrecked || Phase != DuelPhase.Running) return;

        if (ctl.Flavor && !c.Prev.Flavor)
        {
            c.Flavor = IceFlavors.Next(c.Flavor);
            c.ManualFlavorTime = ManualFlavorHold;
        }
        if (c.AutoFlavor && c.ManualFlavorTime <= 0f) c.Flavor = AutoFlavorFor(c, ctl.Aim);

        if (ctl.Fire && c.ShotCooldown <= 0f)
        {
            var dir = ctl.Aim - c.Position;
            if (dir.LengthSquared() > 0.25f)
            {
                dir = Vector2.Normalize(dir);
                float rel = FiringArc.Wrap(ArcadeDriveModel.AngleOf(dir) - c.Heading);
                if (c.Arc.Allows(rel))
                {
                    _shots.Add(new DuelShot
                    {
                        Pos = c.Position + dir * (CarRadius + 0.4f),
                        Vel = dir * ShotSpeed + c.Model.Velocity * 0.5f,
                        Life = ShotLife * Vehicles.ShotRange(c.Kind),
                        Team = c.Team,
                        Flavor = c.Flavor,
                    });
                }
                c.ShotCooldown = ShotInterval;
            }
        }

        if (ctl.Special && !c.Prev.Special && c.SpecialReady) FireSpecial(c, ctl.Aim);

        if (ctl.Oil && !c.Prev.Oil && c.OilCooldown <= 0f)
        {
            c.OilCooldown = OilCooldownTime;
            c.OilDrops++;
            var at = c.Position - c.Forward * (CarRadius + OilRadius * 0.6f);
            _slicks.Add(new DuelSlick { Pos = at, Life = OilLife, Team = c.Team });
            Raise(DuelEventKind.OilDropped, c.Team, -1, 0, at);
        }

        if (ctl.Bell && !c.Prev.Bell && c.BellCooldown <= 0f)
        {
            c.BellCooldown = BellCooldownTime;
            c.Bells++;
            int other = 1 - c.Team;
            int lured = 0;
            for (int i = 0; i < _gnomes.Count; i++)
            {
                var g = _gnomes[i];
                if (Vector2.DistanceSquared(g.Pos, c.Position) > BellRadius * BellRadius) continue;
                g.LureTeam = other;
                g.LureTime = LureTime;
                _gnomes[i] = g;
                lured++;
            }
            Raise(DuelEventKind.BellRung, c.Team, other, lured, c.Position);
            if (lured > 0) Raise(DuelEventKind.Lured, other, c.Team, lured, c.Position);
        }

        if (ctl.Hook && !c.Prev.Hook && c.HookCooldown <= 0f) ThrowHook(c, ctl.Aim);
    }

    private void ThrowHook(DuelCar c, Vector2 aim)
    {
        var foe = Cars[1 - c.Team];
        bool aimAtFoe = Vector2.Distance(aim, foe.Position) < HookAimTolerance + CarRadius;
        if (!foe.Wrecked && aimAtFoe && Vector2.Distance(foe.Position, c.Position) <= HookRange)
        {
            c.HookCooldown = HookCooldownTime;
            float take = Math.Min(StealFuel, foe.Fuel);
            foe.Fuel -= take;
            c.Fuel = Math.Min(1f, c.Fuel + take);
            c.Steals++;
            c.Score += PointsSteal;
            Raise(DuelEventKind.CanisterStolen, c.Team, foe.Team, PointsSteal, foe.Position);
            return;
        }
        // Sonst: nächster Kanister nahe am Zielpunkt in Reichweite.
        int best = -1;
        float bestD = float.MaxValue;
        for (int i = 0; i < _canisters.Count; i++)
        {
            float toCar = Vector2.Distance(_canisters[i], c.Position);
            float toAim = Vector2.Distance(_canisters[i], aim);
            if (toCar > HookRange || toAim > HookAimTolerance || toAim >= bestD) continue;
            best = i;
            bestD = toAim;
        }
        if (best < 0) return;
        c.HookCooldown = HookCooldownTime * 0.5f;
        var pos = _canisters[best];
        _canisters.RemoveAt(best);
        c.Fuel = Math.Min(1f, c.Fuel + CanisterFuel);
        Raise(DuelEventKind.CanisterTaken, c.Team, -1, 0, pos);
    }

    /// <summary>Automatische Sorte wie solo: wartender Kunde nahe der Schusslinie, sonst die Mütze des nächsten Zwergs dort.</summary>
    private IceFlavor AutoFlavorFor(DuelCar c, Vector2 aim)
    {
        var dir = aim - c.Position;
        if (dir.LengthSquared() < 0.25f) return c.Flavor;
        dir = Vector2.Normalize(dir);
        float best = float.MaxValue;
        IceFlavor pick = c.Flavor;
        foreach (var k in _customers)
        {
            var to = k.Pos - c.Position;
            float along = Vector2.Dot(to, dir);
            if (along < 0f || along > ShotSpeed * ShotLife) continue;
            float off = MathF.Abs(Vector2.Dot(to, new Vector2(-dir.Y, dir.X)));
            if (off < 3f && along < best) { best = along; pick = k.Wants; }
        }
        if (best < float.MaxValue) return pick;
        foreach (var g in _gnomes)
        {
            if (g.Cap == IceFlavor.None) continue;
            var to = g.Pos - c.Position;
            float along = Vector2.Dot(to, dir);
            if (along < 0f || along > ShotSpeed * ShotLife) continue;
            float off = MathF.Abs(Vector2.Dot(to, new Vector2(-dir.Y, dir.X)));
            if (off < 2f && along < best) { best = along; pick = g.Cap; }
        }
        return pick;
    }

    // ---------- Zwerge ----------

    public int GnomeTarget => Math.Min(GnomeCap, GnomeBase + (int)(Math.Max(0f, Time - CountdownLength) * GnomePerSecond));

    private void SpawnGnomes(float dt)
    {
        _spawnTimer -= dt;
        if (_spawnTimer > 0f || _gnomes.Count >= GnomeTarget || _gnomes.Count >= MaxGnomes) return;
        _spawnTimer = 0.25f;
        // Trupp am Rand, möglichst weit weg von beiden Wagen.
        Vector2 best = default;
        float bestD = -1f;
        for (int t = 0; t < 4; t++)
        {
            float a = _rng.Range(0f, MathF.Tau);
            var p = new Vector2(MathF.Cos(a), MathF.Sin(a)) * (ArenaHalf - 3f);
            p = Vector2.Clamp(p, new Vector2(-ArenaHalf + 3f), new Vector2(ArenaHalf - 3f));
            float d = MathF.Min(Vector2.Distance(p, Cars[0].Position), Vector2.Distance(p, Cars[1].Position));
            if (d > bestD) { bestD = d; best = p; }
        }
        var cap = _rng.NextFloat() < 0.25f ? IceFlavor.None : IceFlavors.FromIndex((int)_rng.Range(0f, IceFlavors.Count));
        for (int k = 0; k < 3 && _gnomes.Count < MaxGnomes; k++)
            _gnomes.Add(new DuelGnome { Pos = best + new Vector2(k * 1.2f - 1.2f, (k % 2) * 1.1f), Hp = GnomeHp, Cap = cap, LureTeam = -1 });
    }

    private void MoveGnomes(float dt)
    {
        for (int i = _gnomes.Count - 1; i >= 0; i--)
        {
            var g = _gnomes[i];
            g.ContactCooldown = Math.Max(0f, g.ContactCooldown - dt);
            if (g.LureTime > 0f) { g.LureTime -= dt; if (g.LureTime <= 0f) g.LureTeam = -1; }
            DuelCar target = g.LureTeam >= 0 && !Cars[g.LureTeam].Wrecked ? Cars[g.LureTeam] : NearestCar(g.Pos);
            var to = target.Position - g.Pos;
            float len = to.Length();
            float speed = GnomeSpeed * (g.LureTeam >= 0 ? 1.35f : 1f);
            if (len > 0.01f) g.Pos += to / len * speed * dt;
            g.Pos += g.Knock * dt;
            g.Knock *= MathF.Exp(-6f * dt);
            _gnomes[i] = g;

            // Wagen berühren: Rammen tötet ab Tempo, sonst Kontaktschaden.
            foreach (var c in Cars)
            {
                if (c.Wrecked) continue;
                float min = CarRadius + GnomeRadius;
                var d = g.Pos - c.Position;
                if (d.LengthSquared() > min * min) continue;
                if (c.Model.Speed >= RamMinSpeed && Phase == DuelPhase.Running)
                {
                    KillGnome(i, c);
                    break;
                }
                if (g.ContactCooldown <= 0f && Phase == DuelPhase.Running)
                {
                    g.ContactCooldown = 1.5f;
                    g.Knock = (d.LengthSquared() > 1e-4f ? Vector2.Normalize(d) : Vector2.UnitX) * 7f; // prallt ab, statt sich festzubeißen
                    Damage(c, GnomeContactDamage * Vehicles.CollisionTaken(c.Kind), null);
                }
                float dl = d.Length();
                g.Pos = c.Position + (dl > 1e-3f ? d / dl : Vector2.UnitX) * min;
                _gnomes[i] = g;
            }
        }
    }

    private DuelCar NearestCar(Vector2 p)
    {
        var a = Cars[0];
        var b = Cars[1];
        if (a.Wrecked) return b;
        if (b.Wrecked) return a;
        return Vector2.DistanceSquared(p, a.Position) <= Vector2.DistanceSquared(p, b.Position) ? a : b;
    }

    private void KillGnome(int index, DuelCar by)
    {
        var pos = _gnomes[index].Pos;
        _gnomes.RemoveAt(index);
        by.Kills++;
        by.Score += PointsKill;
        TotalKills++;
        Raise(DuelEventKind.Kill, by.Team, -1, PointsKill, pos);
        // Gelegentlich ein Kanister als Beute.
        if (_rng.NextFloat() < 0.04f && _canisters.Count < MaxCanisters) _canisters.Add(pos);
    }

    // ---------- Schüsse ----------

    private void MoveShots(float dt)
    {
        for (int i = _shots.Count - 1; i >= 0; i--)
        {
            var s = _shots[i];
            s.Pos += s.Vel * dt;
            s.Life -= dt;
            if (s.Life <= 0f || MathF.Abs(s.Pos.X) > ArenaHalf || MathF.Abs(s.Pos.Y) > ArenaHalf) { _shots.RemoveAt(i); continue; }
            _shots[i] = s;
            if (HitShot(s)) _shots.RemoveAt(i);
        }
    }

    private bool HitShot(in DuelShot s)
    {
        var shooter = Cars[s.Team];
        // Kunde: passende Sorte bedient ihn, falsche prallt ab.
        for (int k = 0; k < _customers.Count; k++)
        {
            var cu = _customers[k];
            if (Vector2.DistanceSquared(cu.Pos, s.Pos) > 1.1f * 1.1f) continue;
            if (cu.Wants != s.Flavor) return true;
            _customers.RemoveAt(k);
            shooter.Served++;
            shooter.Score += PointsServed;
            Raise(DuelEventKind.Served, s.Team, -1, PointsServed, cu.Pos);
            return true;
        }
        // Gegnerischer Wagen
        var foe = Cars[1 - s.Team];
        if (!foe.Wrecked && Vector2.DistanceSquared(foe.Position, s.Pos) < CarRadius * CarRadius)
        {
            Damage(foe, ShotDamageCar * Vehicles.ShotDamage(shooter.Kind) * Vehicles.CollisionTaken(foe.Kind), shooter);
            shooter.ShotHits++;
            Raise(DuelEventKind.ShotHit, s.Team, foe.Team, 0, s.Pos);
            return true;
        }
        // Zwerge
        for (int i = 0; i < _gnomes.Count; i++)
        {
            var g = _gnomes[i];
            float r = GnomeRadius + 0.35f;
            if (Vector2.DistanceSquared(g.Pos, s.Pos) > r * r) continue;
            g.Hp -= ShotDamageGnome * IceFlavors.Multiplier(s.Flavor, g.Cap, strict: false);
            g.Knock += Vector2.Normalize(s.Vel) * 3f;
            _gnomes[i] = g;
            if (g.Hp <= 0f) KillGnome(i, shooter);
            return true;
        }
        return false;
    }

    // ---------- Kunden, Kanister, Lieferzone, Öl ----------

    private void TickCustomers(float dt)
    {
        for (int i = _customers.Count - 1; i >= 0; i--)
        {
            var c = _customers[i];
            c.Patience -= dt;
            if (c.Patience <= 0f) { _customers.RemoveAt(i); Raise(DuelEventKind.CustomerLost, -1, -1, 0, c.Pos); continue; }
            _customers[i] = c;
        }
        _customerTimer -= dt;
        if (_customerTimer > 0f || _customers.Count >= MaxCustomers) return;
        _customerTimer = CustomerEvery;
        // Fair: in der Mitte zwischen beiden Wagen, seitlich gestreut.
        var mid = (Cars[0].Position + Cars[1].Position) * 0.5f;
        var p = mid + new Vector2(_rng.Range(-28f, 28f), _rng.Range(-28f, 28f));
        _customers.Add(new DuelCustomer { Pos = FreeSpot(p), Wants = IceFlavors.FromIndex((int)_rng.Range(0f, IceFlavors.Count)), Patience = CustomerPatience });
    }

    private void TickCanisters(float dt)
    {
        _canisterTimer -= dt;
        if (_canisterTimer <= 0f)
        {
            _canisterTimer = CanisterEvery;
            if (_canisters.Count < MaxCanisters) SpawnCanister();
        }
        for (int i = _canisters.Count - 1; i >= 0; i--)
        {
            foreach (var c in Cars)
            {
                if (c.Wrecked || Vector2.DistanceSquared(c.Position, _canisters[i]) > (CarRadius + 0.8f) * (CarRadius + 0.8f)) continue;
                c.Fuel = Math.Min(1f, c.Fuel + CanisterFuel);
                Raise(DuelEventKind.CanisterTaken, c.Team, -1, 0, _canisters[i]);
                _canisters.RemoveAt(i);
                break;
            }
        }
    }

    private void SpawnCanister() =>
        _canisters.Add(FreeSpot(new Vector2(_rng.Range(-ArenaHalf + 8f, ArenaHalf - 8f), _rng.Range(-ArenaHalf + 8f, ArenaHalf - 8f))));

    private void TickZone(float dt)
    {
        if (!ZoneOpen)
        {
            _zoneTimer -= dt;
            if (_zoneTimer > 0f) return;
            ZoneOpen = true;
            ZoneTimeLeft = ZoneLife;
            ZoneProgress[0] = ZoneProgress[1] = 0f;
            // Gleich weit von beiden Wagen: auf der Mittelsenkrechten, zufällig verschoben.
            var a = Cars[0].Position;
            var b = Cars[1].Position;
            var mid = (a + b) * 0.5f;
            var ab = b - a;
            var perp = ab.LengthSquared() > 1f ? Vector2.Normalize(new Vector2(-ab.Y, ab.X)) : Vector2.UnitY;
            ZonePos = FreeSpot(mid + perp * _rng.Range(-30f, 30f));
            Raise(DuelEventKind.ZoneOpened, -1, -1, 0, ZonePos);
            return;
        }
        ZoneTimeLeft -= dt;
        bool inA = !Cars[0].Wrecked && Vector2.Distance(Cars[0].Position, ZonePos) <= ZoneRadius;
        bool inB = !Cars[1].Wrecked && Vector2.Distance(Cars[1].Position, ZonePos) <= ZoneRadius;
        bool blocked = inA && inB;
        if (blocked && !ZoneBlocked) Raise(DuelEventKind.ZoneBlocked, -1, -1, 0, ZonePos);
        ZoneBlocked = blocked;
        if (!blocked)
        {
            if (inA) ZoneProgress[0] += dt;
            if (inB) ZoneProgress[1] += dt;
        }
        for (int t = 0; t < 2; t++)
        {
            if (ZoneProgress[t] < ZoneHold) continue;
            var c = Cars[t];
            c.Delivered++;
            c.Score += PointsDelivered;
            c.Hp = Math.Min(c.MaxHp, c.Hp + c.MaxHp * 0.15f);
            Raise(DuelEventKind.Delivered, t, -1, PointsDelivered, ZonePos);
            CloseZone();
            return;
        }
        if (ZoneTimeLeft <= 0f)
        {
            Raise(DuelEventKind.ZoneClosed, -1, -1, 0, ZonePos);
            CloseZone();
        }
    }

    private void CloseZone()
    {
        ZoneOpen = false;
        ZoneBlocked = false;
        _zoneTimer = ZoneEvery;
    }

    private void TickSlicks(float dt)
    {
        for (int i = _slicks.Count - 1; i >= 0; i--)
        {
            var s = _slicks[i];
            s.Life -= dt;
            if (s.Life <= 0f) _slicks.RemoveAt(i);
            else _slicks[i] = s;
        }
    }

    /// <summary>Punkt in die Arena klemmen und aus den Strandkörben schieben.</summary>
    private Vector2 FreeSpot(Vector2 p)
    {
        p = Vector2.Clamp(p, new Vector2(-ArenaHalf + 6f), new Vector2(ArenaHalf - 6f));
        foreach (var o in Obstacles)
        {
            var d = p - o;
            float min = ObstacleRadius + 3f;
            if (d.LengthSquared() >= min * min) continue;
            p = o + (d.LengthSquared() > 1e-4f ? Vector2.Normalize(d) : Vector2.UnitX) * min;
        }
        return p;
    }

    private void CheckEnd()
    {
        bool aDown = Cars[0].Wrecked, bDown = Cars[1].Wrecked;
        if (aDown || bDown)
        {
            Phase = DuelPhase.Finished;
            EndedByWreck = true;
            Winner = aDown && bDown ? -1 : aDown ? 1 : 0;
            return;
        }
        if (TimeLeft > 0f) return;
        Phase = DuelPhase.Finished;
        Winner = Cars[0].Score == Cars[1].Score ? -1 : Cars[0].Score > Cars[1].Score ? 0 : 1;
        Raise(DuelEventKind.TimeUp, Winner);
    }
}
