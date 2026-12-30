using System;
using System.Collections.Generic;
using System.Numerics;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>Zustand des Fahrzeugs, den der Kampf pro Tick braucht. Vektoren sind (X, Z).</summary>
public readonly record struct VehicleSnapshot(
    Vector2 Pos, float Heading, Vector2 Velocity, float RamWidth, bool Drifting, bool Invulnerable, bool Airborne, float Throttle, bool Turbo = false)
{
    public Vector2 Forward => new(-MathF.Sin(Heading), -MathF.Cos(Heading));
    public Vector2 Right => new(MathF.Cos(Heading), -MathF.Sin(Heading));
}

/// <summary>
/// Kampf-Simulation einer Runde ohne Godot (Woche 2, Aufgaben 1.7, 1.8, 1.10): Gegner-Spawn, drei Prototyp-Waffen,
/// Rammen, Kontaktschaden, Drops und Ressourcen. Deterministisch bei gleichem Seed und gleichen Eingaben,
/// damit der Host sie später für beide Spieler rechnen kann.
/// </summary>
public sealed partial class CombatWorld
{
    // Softeis-Werfer (Dach, zielbar, Hauptwaffe): verlangsamt und schadet.
    public const float SoftServeInterval = 0.15f;
    public const float SoftServeSpeed = 28f;
    public const float SoftServeDamage = 10f;
    // Waffelrad (Seiten, automatisch): zwei kreisende Waffeln.
    public const float WheelOrbitRadius = 3.6f;
    public const float WheelSpin = 4.2f;
    public const float WheelHitRadius = 0.9f;
    public const float WheelDamage = 9f;
    // Streuselkanone (Heck, automatisch): Fächer nach hinten.
    public const float SprinkleInterval = 1.0f;
    public const int SprinkleCount = 7;
    public const float SprinkleDamage = 5f;

    public const float VehicleRadius = 1.9f;
    /// <summary>Rammschaden = Tempo × Faktor − Abzug. Bei Normaltempo (16 m/s) knapp unter 20 HP: nur Drift oder Turbo erledigt Kleingegner mit einem Stoß.</summary>
    public const float RamDamagePerSpeed = 1.5f;
    public const float RamDamageOffset = 6f;
    public const float RamCooldown = 0.5f;
    public const int MaxEnemiesTarget = 300;
    /// <summary>Gegner-Ziel = Basis + Sekunden × Anstieg. 06.12.2026: von 25 + 1,2/s gesenkt (Balancing nach Testlauf).</summary>
    public const int SpawnBase = 20;
    /// <summary>Höchstens so viele Gegner im normalen Spiel (der Stresstest nutzt <see cref="MaxEnemiesTarget"/>).</summary>
    public const int NormalEnemyCap = 240;
    public const float SpawnPerSecond = 0.6f;
    /// <summary>Anteil des Kontaktschadens, den ein gerammter Gegner zurückgibt, wenn er den Stoß überlebt (06.12.2026: 50 %).</summary>
    public const float RamRetaliation = 0.5f;

    private readonly List<int> _query = new(128);
    private readonly List<EnemyDeath> _deaths = new(64);
    private float _softCooldown;
    private Action<int, Projectile>? _serve;
    private bool _wasDrifting;
    private float _sprinkleCooldown;
    private int _spawned;

    public CombatWorld(uint seed = 2026)
    {
        Rng = new DeterministicRandom(seed);
        Seed = seed;
        _eventRng = new DeterministicRandom(seed ^ 0xE7E47u);
    }

    /// <summary>Seed der Runde (für Pläne, die eigene Zufallsfolgen brauchen, ohne <see cref="Rng"/> zu verschieben).</summary>
    public uint Seed { get; }

    public EnemyField Enemies { get; } = new();
    public ProjectilePool Projectiles { get; } = new();
    public DropField Drops { get; } = new();
    public RunResources Resources { get; } = new();
    /// <summary>Kartenwerte der Runde (GDD 7.3). Der Kampf liest Schaden, Feuerrate, Verbrauch usw. von hier.</summary>
    public RunStats Stats { get; } = new();
    /// <summary>Unverwundbar (Sonderkarte Heilige Handgranate), läuft im Tick ab.</summary>
    public float InvulnerableTime { get; set; }
    public int Crits { get; private set; }
    private float _xpRemainder;
    public DeterministicRandom Rng { get; }
    public FiringArc Arc { get; set; } = FiringArc.IceCreamTruck;

    public float Time { get; private set; }
    public float WheelAngle { get; private set; }
    public bool SpawningEnabled { get; set; } = true;
    /// <summary>Stresstest (Aufgabe 1.11): sofort und dauerhaft 300 Gegner.</summary>
    public bool StressTest { get; set; }
    public float ArenaHalfExtent { get; set; } = 160f;
    /// <summary>Kein Schaden am Fahrzeug (Benchmark).</summary>
    public bool GodMode { get; set; }

    public int RamHitsThisTick { get; private set; }
    /// <summary>Endstatistik (Playtest 1.19).</summary>
    public ZweiAmSteuer.Core.Run.RunReport Report { get; } = new();
    public int TotalRamHits { get; private set; }
    public int SoftServeShots { get; private set; }

    /// <summary>Gast: Zähler für Töne (Schuss, Rammen) aus dem Snapshot, nur die unteren 8 Bit.</summary>
    public void SetReplicaCounters(int shots, int rams)
    {
        SoftServeShots = shots;
        TotalRamHits = rams;
    }
    public int ShotsBlockedByArc { get; private set; }
    public float LastSoftServeMultiplier { get; private set; } = 1f;

    public int TargetEnemyCount => StressTest
        ? MaxEnemiesTarget
        : Math.Min(EnemyField.Capacity - 10, (int)(Math.Min(NormalEnemyCap * Rush, SpawnBase + (int)(Time * SpawnPerSecond)) * Stats[StatId.EnemySpawnRate] * CrowdFactor(Biome) * AmbientSpawnFactor * (CrabAlive ? CrabStageCrowd : 1f) * (RoutTimer > 0f ? RoutSpawnFactor : 1f)));

    /// <summary>
    /// Bühne für die Krabbe in Minute 7 (zweites ChatGPT-Gutachten 18.12.2026, Punkt 14): Solange sie lebt, kommen nur so
    /// viele normale Gegner wie sonst zur Hälfte nach. Bots scheiterten gehäuft genau dort, weil das Gedränge um Minute 6
    /// seine Obergrenze erreicht und der Boss den Wagen dann hineinschiebt.
    /// </summary>
    public const float CrabStageCrowd = 0.5f;

    /// <summary>Lebt gerade die Riesen-Strandkorb-Krabbe (nicht ein Abschlussboss)?</summary>
    public bool CrabAlive
    {
        get { foreach (ref readonly var e in Enemies.Items) if (e.CrabBoss) return true; return false; }
    }

    /// <summary>Final-Sprint: hebt die Obergrenze der Gegner an (1 = normal). Nur Host/lokal, der Gast sieht die Folgen.</summary>
    public float Rush { get; set; } = 1f;
    /// <summary>Gegner-Obergrenze, solange der Kunde der Schlusslieferung wartet (300 = gemessene 60-FPS-Grenze, 1.11).</summary>
    public const float FinalRush = 1.25f;

    public int WheelCount => Math.Clamp((int)MathF.Round(Stats[StatId.WheelCount]), 0, 6);
    public bool SprinkleMounted => Stats[StatId.SprinkleMounted] >= 0.5f;

    public Vector2 WheelPosition(Vector2 vehiclePos, int k)
    {
        int n = Math.Max(1, WheelCount);
        float a = WheelAngle + k * MathF.Tau / n;
        return vehiclePos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * WheelOrbitRadius;
    }

    /// <summary>Gast: Winkel der Waffelräder vom Host übernehmen und zwischen Snapshots weiterdrehen.</summary>
    public void SetReplicaWheelAngle(float angle) => WheelAngle = angle;

    /// <summary>Ab diesem Tempo drehen die Waffelräder voll.</summary>
    public const float WheelFullSpeed = 7f;
    public const float WheelIdleFactor = 0.15f;

    public static float WheelDriveFactor(float speed) => Math.Clamp(speed / WheelFullSpeed, WheelIdleFactor, 1f);

    public void AdvanceReplicaWheel(float dt) => WheelAngle += WheelSpin * dt;

    public void ScatterFuelCanisters(int count)
    {
        for (int i = 0; i < count; i++)
            Drops.Spawn(new Vector2(Rng.Range(-ArenaHalfExtent, ArenaHalfExtent), Rng.Range(-ArenaHalfExtent, ArenaHalfExtent)), DropKind.Fuel);
    }

    public void Tick(in VehicleSnapshot v, Vector2 aimWorldXZ, bool fire, float dt, bool special = false, bool flavor = false)
    {
        Time += dt;
        if (RoutTimer > 0f) RoutTimer = MathF.Max(0f, RoutTimer - dt);
        _vehicle = v;
        RamHitsThisTick = 0;
        VehiclePush = Vector2.Zero;
        _specialPressed = special;
        if (InvulnerableTime > 0f) InvulnerableTime = Math.Max(0f, InvulnerableTime - dt);
        Resources.SetMaxHp(Stats[StatId.MaxHp]);
        if (SpawningEnabled) SpawnToTarget(v.Pos);

        TickChime(v, dt);
        TickBosses(v, dt);
        TickFrenzy(dt);
        Enemies.Move(v.Pos, dt, v.Velocity);
        TickBossesLate(dt);
        TickSeaCreatures(v, dt);
        Enemies.RebuildGrid();

        TickOrders(v, aimWorldXZ, flavor, dt);
        TickShiftEvents(v, dt);
        FireWeapons(v, aimWorldXZ, fire, dt);
        Projectiles.Update(Enemies, dt, 1f, ProjectilePool.SoftServeSlowSeconds * Stats[StatId.SoftServeSlowTime],
            Stats[StatId.BrainFreeze] >= 0.5f ? BrainFreezeSeconds : 0f, ShotsServe ? Customers : null, _serve ??= Serve, CapsMatter, SlipGift, ServeKind);
        TickArsenal(v, aimWorldXZ, dt);
        TickEnemyAttacks(v, dt);
        TickVolcano(v, dt);
        TickMower(v, dt); // vor dem Rammen: Gemähtes fliegt nicht erst weg
        TickDelivery(v);
        TickOven(dt);
        TickFires(dt);
        Ram(v);
        TickCans(v);
        BodyContact(v);

        _deaths.Clear();
        Enemies.RemoveDead(_deaths);
        foreach (var d in _deaths) OnEnemyDied(d);

        Drops.Update(v.Pos, dt, Pickup, DropField.MagnetRadius * Stats[StatId.PickupRadius]);
        Resources.ConsumeFuel(v.Throttle, dt, Stats[StatId.FuelConsumption]);
    }

    /// <summary>
    /// Im Hof (Onboarding): nur der Softeis-Werfer mit Überhitzung und Sortenwahl, ohne Gegner, Uhr, Sprit und
    /// Automatik-Waffen. Vorher stand im Hof der ganze Kampf still, und ein Klick tat scheinbar nichts. Seit 11.12.2026
    /// wartet im Hof der erste Kunde (<see cref="SpawnPracticeCustomer"/>); ihn zu bedienen bringt nichts außer
    /// <see cref="PracticeServed"/>, damit die Runde mit leerer Statistik beginnt.
    /// </summary>
    public void PracticeTick(in VehicleSnapshot v, Vector2 aimWorldXZ, bool fire, float dt, bool flavorButton = false)
    {
        PracticeFlavor(v, aimWorldXZ, flavorButton, dt);
        FireWeapons(v, aimWorldXZ, fire, dt);
        _practicing = true;
        try
        {
            Projectiles.Update(Enemies, dt, 1f, ProjectilePool.SoftServeSlowSeconds * Stats[StatId.SoftServeSlowTime], 0f, ShotsServe ? Customers : null, _serve ??= Serve, CapsMatter, SlipGift, ServeKind);
        }
        finally { _practicing = false; }
        Customers.Update(dt);
    }

    private bool _practicing;

    /// <summary>Der Hof-Kunde hat bekommen, was er wollte.</summary>
    public event Action? PracticeServed;

    /// <summary>Hat der Wagen eine Hof-Bestellung? Nur wo der Hauptschuss eine Sorte trägt (Eis, Tonne, Gabe).</summary>
    public bool HasPracticeOrder => ShotsServe && !IsPizza && !IsFireEngine;

    /// <summary>Sorte des Hof-Kunden: nicht die Start-Sorte, damit man einmal wechselt (solo wechselt die Automatik).</summary>
    public IceFlavor PracticeWants => IceFlavors.Next(IceFlavor.Strawberry);

    /// <summary>Den Kunden für die erste Bestellung im Hof hinstellen (vorher Kunden leeren).</summary>
    public void SpawnPracticeCustomer(Vector2 pos, float patience)
    {
        Customers.Clear();
        Customers.Spawn(pos, PracticeWants, patience / MathF.Max(0.01f, Customers.PatienceScale));
    }

    /// <summary>Sortenwahl im Hof: von Hand im Kreis, solo die Automatik (nur auf Kunden, im Hof gibt es keine Mützen).</summary>
    private void PracticeFlavor(in VehicleSnapshot v, Vector2 aim, bool flavorButton, float dt)
    {
        bool pressed = flavorButton && !_flavorWasDown;
        _flavorWasDown = flavorButton;
        // Feuerwehr: im Hof schon die Düsen ausprobieren (keine Bestellung, aber derselbe Werfer).
        if (pressed && IsFireEngine) CycleNozzle();
        if (!HasPracticeOrder) return;
        if (pressed)
        {
            Flavor = IceFlavors.Next(Flavor);
            if (AutoFlavor) ManualFlavorTimer = ManualFlavorHold;
            return;
        }
        if (!AutoFlavor) return;
        if (ManualFlavorTimer > 0f) { ManualFlavorTimer = MathF.Max(0f, ManualFlavorTimer - dt); return; }
        var want = AutoFlavorFor(v.Pos, aim, customersOnly: true);
        if (want != IceFlavor.None) Flavor = want;
    }

    private void SpawnToTarget(Vector2 center)
    {
        int missing = TargetEnemyCount - Enemies.Count;
        int budget = Math.Min(missing, StressTest ? 40 : 6);
        for (int i = 0; i < budget; i++)
        {
            float a = Rng.Range(0f, MathF.Tau);
            float r = Rng.Range(26f, 38f);
            var p = center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r;
            p = Vector2.Clamp(p, new Vector2(-ArenaHalfExtent), new Vector2(ArenaHalfExtent));
            SpawnPlanned(p);
        }
    }

    /// <summary>Bedient der Hauptschuss Kunden? Beim Traktor nicht: Kleingärtner bekommen Mulch aus dem Korb.</summary>
    private bool ShotsServe => !IsTractor && !IsDrivingSchool;
    /// <summary>Welche Geschosse Kunden bedienen: Pizza-Roller die Lieferpizza, Feuerwehr der Wasserstrahl, sonst Softeis.</summary>
    private ProjectileKind ServeKind => IsPizza ? ProjectileKind.Pizza : IsFireEngine ? ProjectileKind.Water : ProjectileKind.SoftServe;
    /// <summary>Limousine: Reis lässt ausrutschen.</summary>
    private IceFlavor SlipGift => IsLimo ? RiceGift : IceFlavor.None;

    private void FireWeapons(in VehicleSnapshot v, Vector2 aim, bool fire, float dt)
    {
        // Softeis-Werfer
        _softCooldown -= dt;
        if (IsFireEngine) RefillWater(dt);
        bool canFire = UpdateHeat(fire, dt);
        if (fire && canFire && _softCooldown <= 0f)
        {
            Vector2 dir = aim - v.Pos;
            if (dir.LengthSquared() > 0.01f)
            {
                dir = Vector2.Normalize(dir);
                float rel = FiringArc.Wrap(MathF.Atan2(-dir.X, -dir.Y) - v.Heading);
                if (Arc.Allows(rel))
                {
                    LastSoftServeMultiplier = Arc.DamageMultiplier(rel);
                    float damage = SoftServeDamage * LastSoftServeMultiplier * Stats[StatId.SoftServeDamage]
                        * (HotStreak > 0f ? PerfectReloadDamage : 1f);
                    if (Rng.NextFloat() < Stats[StatId.CritChance])
                    {
                        damage *= Stats[StatId.CritDamage] + (v.Drifting ? Stats[StatId.DriftCritDamage] : 0f);
                        Crits++;
                    }
                    // Feuerwehr: der Strahl hängt an Düse und Wasserdruck (Stoß ohne genug Druck: nichts).
                    bool shot = true;
                    if (IsFireEngine) shot = FireWater(v, dir, damage);
                    else
                    {
                        Projectiles.Fire(new Projectile
                        {
                            Pos = v.Pos + dir * 1.5f,
                            Vel = dir * SoftServeSpeed + v.Velocity * 0.5f,
                            Life = 0.8f * ShotRangeFactor,
                            Damage = damage,
                            Radius = 0.35f,
                            Kind = ProjectileKind.SoftServe,
                            Flavor = Flavor,
                        });
                    }
                    if (shot)
                    {
                        AddShotHeat();
                        SoftServeShots++;
                    }
                }
                else
                {
                    ShotsBlockedByArc++;
                }
                _softCooldown = SoftServeInterval / Math.Max(0.1f, Stats[StatId.SoftServeFireRate]);
            }
        }

        // Waffelrad
        // Die Waffelräder hängen am Antrieb: im Stand drehen sie kaum (Bot-Test 03.12.: Stehenbleiben war die beste Taktik).
        float wheelDrive = WheelDriveFactor(v.Velocity.Length());
        WheelAngle += WheelSpin * wheelDrive * dt;
        float wheelDamage = WheelDamage * Stats[StatId.WheelDamage] * wheelDrive;
        for (int k = 0; k < WheelCount; k++)
        {
            Vector2 wp = WheelPosition(v.Pos, k);
            Enemies.QueryRadius(wp, WheelHitRadius, _query);
            foreach (int i in _query)
            {
                ref var e = ref Enemies[i];
                if (e.WheelCooldown > 0f || e.Aloft) continue;
                Enemies.DamageFrom(i, wheelDamage, DamageSource.Wheel, wp);
                e.WheelCooldown = 0.4f;
                Vector2 away = e.Pos - v.Pos;
                if (away.LengthSquared() > 1e-4f && !e.Immune(EnemyImmunity.Knockback)) e.Knock += Vector2.Normalize(away) * 4f;
            }
        }

        // Streuselkanone
        // Streuselkanone hängt am Drift (Entscheidung 04.12.2026): sprüht nur, solange der Fahrer driftet,
        // die erste Salve sofort beim Einlenken.
        if (v.Drifting && !_wasDrifting) _sprinkleCooldown = 0f;
        _wasDrifting = v.Drifting;
        _sprinkleCooldown -= dt;
        if (SprinkleMounted && v.Drifting && _sprinkleCooldown <= 0f)
        {
            _sprinkleCooldown = SprinkleInterval / Math.Max(0.1f, Stats[StatId.SprinkleFireRate]);
            float back = v.Heading + MathF.PI;
            int count = Math.Max(2, (int)MathF.Round(Stats[StatId.SprinkleCount]));
            float fuelCost = Stats[StatId.SprinkleFuelCost];
            if (fuelCost > 0f && Stats[StatId.FuelConsumption] > 0f) Resources.AddFuel(-fuelCost);
            for (int k = 0; k < count; k++)
            {
                float a = back + (k / (float)(count - 1) - 0.5f) * 1.2f;
                var dir = new Vector2(-MathF.Sin(a), -MathF.Cos(a));
                Projectiles.Fire(new Projectile
                {
                    Pos = v.Pos + dir * 2.2f,
                    Vel = dir * 15f,
                    Life = 0.55f,
                    Damage = SprinkleDamage * Stats[StatId.SprinkleDamage],
                    Radius = 0.3f,
                    Kind = ProjectileKind.Sprinkle,
                });
            }
        }
    }

    private void Ram(in VehicleSnapshot v)
    {
        float speed = v.Velocity.Length();
        if (speed < 4f || v.Airborne) return;
        Vector2 fwd = v.Forward, right = v.Right;
        Enemies.QueryRadius(v.Pos + fwd * 1.2f, 2.5f + v.RamWidth * 0.5f, _query);
        foreach (int i in _query)
        {
            ref var e = ref Enemies[i];
            if (e.Hp <= 0f) continue; // schon gemäht
            if (e.Has(EnemyTraits.Flying) && !e.Grounded) continue; // Möwen sind nicht rammbar (GDD 10.1), außer am Fisch-Köder
            if (e.Has(EnemyTraits.Flat) || e.Clinging) continue; // Qualle: der Wagen rollt drüber (BodyContact); Krake sitzt schon am Wagen
            Vector2 d = e.Pos - v.Pos;
            float f = Vector2.Dot(d, fwd);
            float l = Vector2.Dot(d, right);
            if (f < -1f || f > 3.4f || MathF.Abs(l) > v.RamWidth * 0.5f + e.Radius) continue;
            if (e.RamCooldown > 0f) continue;
            e.RamCooldown = RamCooldown;
            Enemies.KnockOffArmor(i); // der Sandeimer fliegt beim ersten Stoß
            float dmg = MathF.Max(0f, speed * RamDamagePerSpeed - RamDamageOffset) * (v.Drifting ? 1.25f : 1f) * Stats[StatId.RamDamage];
            if (FireRamTimer > 0f) dmg = FireRam(i, dmg);
            if (e.FrozenTimer > 0f) dmg = Shatter(i, dmg);
            Enemies.DamageFrom(i, dmg, DamageSource.Ram, v.Pos);
            FreezeOnRam(ref e);
            // Wer den Stoß überlebt, wehrt sich: Rammen ist nicht gratis.
            if (e.Hp > 0f && e.ContactCooldown <= 0f && !v.Invulnerable && !GodMode && InvulnerableTime <= 0f)
            {
                e.ContactCooldown = 1f;
                TakeHit(ContactDamage(e) * RamRetaliation * Stats[StatId.CollisionDamageTaken] * DriftHarm(v), e.Boss ? Run.HarmSource.Boss : Run.HarmSource.RamBack);
            }
            float side = l >= 0f ? 1f : -1f;
            if (!e.Immune(EnemyImmunity.Knockback)) e.Knock = (fwd * 0.7f + right * side * (v.Drifting ? 1.3f : 0.5f)) * speed * 0.9f;
            RamHitsThisTick++;
            TotalRamHits++;
        }
    }

    private void TakeHit(float amount, Run.HarmSource source)
    {
        float before = Resources.Hp;
        Resources.TakeDamage(amount);
        Report.DamageTaken += before - Resources.Hp;
        Report.AddHarm(source, before - Resources.Hp);
    }

    private static float ContactDamage(in Enemy e) =>
        e.Type == EnemyArchetype.Lifeguard && e.State == EnemyState.Attack ? LifeguardChargeDamage : e.Def.ContactDamage;

    private void BodyContact(in VehicleSnapshot v)
    {
        Enemies.QueryRadius(v.Pos, VehicleRadius, _query);
        foreach (int i in _query)
        {
            ref var e = ref Enemies[i];
            if (e.Aloft || e.Hp <= 0f || e.Clinging) continue; // Möwe hoch in der Luft; Krake am Wagen saugt in TickSeaCreatures
            Vector2 d = e.Pos - v.Pos;
            float len = d.Length();
            if (e.Has(EnemyTraits.Flat))
            {
                // Quallen-Pfütze: platzt unter dem Wagen. Wer gerade springt, fliegt drüber.
                if (!v.Airborne && len < VehicleRadius + e.Radius * 0.5f) BurstJelly(ref e, v);
                continue;
            }
            if (e.Has(EnemyTraits.Clings) && TryCling(ref e, v, len > 1e-3f ? d : v.Forward)) continue;
            float min = VehicleRadius + e.Radius;
            bool charging = e.Type == EnemyArchetype.Lifeguard && e.State == EnemyState.Attack;
            if (len > 1e-3f && len < min)
            {
                if (e.Boss && e.FlipTimer <= 0f) VehiclePush -= d / len * BossPushSpeed; // Bosse schieben das Fahrzeug (GDD 10.3)
                else if (charging) VehiclePush += e.Forward * LifeguardPushSpeed; // der Sprint stößt den Wagen weg
                else e.Pos += d / len * (min - len); // aus dem Fahrzeug schieben
            }
            if (e.Has(EnemyTraits.Explodes) && !v.Airborne)
            {
                // Böller-Zwerg zündet bei Berührung; den Schaden macht die Explosion.
                e.Hp = 0f;
                e.LastHit = DamageSource.Other;
                continue;
            }
            if (e.ContactCooldown > 0f) continue;
            float damage = ContactDamage(e);
            e.ContactCooldown = 1f;
            if (charging) EnemyField.EndCharge(ref e);
            if (e.Has(EnemyTraits.Flying) && !e.Boss) { e.State = EnemyState.Idle; e.AttackTimer = 3.5f + e.Id % 5 * 0.4f; } // Möwe steigt nach dem Treffer wieder auf
            if (!v.Invulnerable && !GodMode && InvulnerableTime <= 0f)
                TakeHit(damage * Stats[StatId.CollisionDamageTaken] * DriftHarm(v), e.Boss ? Run.HarmSource.Boss : Run.HarmSource.Crowd);
        }
    }

    /// <summary>Flächenschaden mit Rückstoß (Fass, Stoßstangen-Bombe, Druckwelle, geschleuderter Gegner).</summary>
    public int Explode(Vector2 center, float radius, float damage, float knockback, DamageSource source = DamageSource.Explosion)
    {
        Enemies.QueryRadius(center, radius, _query);
        foreach (int i in _query)
        {
            ref var e = ref Enemies[i];
            Enemies.DamageFrom(i, damage, source, center);
            Vector2 d = e.Pos - center;
            float len = d.Length();
            if (!e.Immune(EnemyImmunity.Knockback)) e.Knock += (len > 1e-3f ? d / len : Vector2.UnitX) * knockback;
        }
        return _query.Count;
    }

    /// <summary>Nächster lebender Gegner im Radius um einen Punkt, -1 wenn keiner.</summary>
    public int NearestEnemy(Vector2 point, float radius)
    {
        Enemies.QueryRadius(point, radius, _query);
        int best = -1;
        float bestD = float.MaxValue;
        foreach (int i in _query)
        {
            float d = Vector2.DistanceSquared(Enemies[i].Pos, point);
            if (d < bestD) { bestD = d; best = i; }
        }
        return best;
    }

    /// <summary>Für Aufrufer außerhalb von <see cref="Tick"/> (Greifhaken, Explosionen): Tote einsammeln und Drops verteilen.</summary>
    public void FlushDeaths()
    {
        _deaths.Clear();
        Enemies.RemoveDead(_deaths);
        foreach (var d in _deaths) OnEnemyDied(d);
    }

    /// <summary>Heilige Handgranate: alle Gegner im Radius werden zu XP-Eis am Stiel (normale Drops).</summary>
    public int ConvertEnemiesToXp(Vector2 center, float radius)
    {
        int n = 0;
        for (int i = 0; i < Enemies.Count; i++)
        {
            ref var e = ref Enemies[i];
            if (e.Immune(EnemyImmunity.Convert) || e.Hidden || Vector2.DistanceSquared(e.Pos, center) > radius * radius) continue;
            e.Hp = 0f;
            e.LastHit = DamageSource.Special;
            n++;
        }
        FlushDeaths();
        return n;
    }

    /// <summary>Ordnungsamt-Inspektor (ignorierter Lieferstopp) erscheint hinter dem Fahrzeug.</summary>
    public void SpawnInspector(in VehicleSnapshot v)
    {
        var p = v.Pos - v.Forward * 30f;
        p = Vector2.Clamp(p, new Vector2(-ArenaHalfExtent), new Vector2(ArenaHalfExtent));
        Enemies.SpawnInspector(p);
    }

    public void OnEnemyDied(EnemyDeath d)
    {
        Resources.Kills++;
        Report.AddKill(d.Source);
        OnSeaCreatureDied(d);
        if (d.Source == DamageSource.Ram) OnRamKill();
        MaybeChainBlast(d);
        ChargeIceBallFromKill(d);
        FeedBand(d);
        FeedBasket(d);
        OnLimoKill(d);
        if (d.Boss) { OnBossDied(d); return; }
        if (EnemyArchetypes.Has(d.Type, EnemyTraits.Explodes)) KamikazeBlast(d.Pos);
        if (d.Elite)
        {
            Drops.Spawn(d.Pos, DropKind.XpGold);
            Drops.Spawn(d.Pos + new Vector2(0.8f, 0f), DropKind.Fuel);
            TryDropRepairKit(d.Pos + new Vector2(-0.8f, 0f), tough: true);
            return;
        }
        float roll = Rng.NextFloat();
        Drops.Spawn(d.Pos, roll < 0.02f ? DropKind.XpGold : roll < 0.12f ? DropKind.XpGreen : DropKind.XpBlue);
        // Gummiband-Schutz (GDD 8.1): unter 15 % Tank dreifache Chance auf Reserve-Kanister.
        float reserveChance = Resources.IsLowFuel ? 0.03f : 0.01f;
        if (Rng.NextFloat() < reserveChance) Drops.Spawn(d.Pos + new Vector2(0f, 0.8f), DropKind.ReserveFuel);
        TryDropRepairKit(d.Pos + new Vector2(0.8f, 0f), EnemyArchetypes.Get(d.Type).Tough);
    }

    /// <summary>
    /// Werkzeugkasten nur mit Abstand: Ohne Pause zwischen zwei Kästen würde die hohe Kill-Rate (Bots: 6–12 pro Sekunde)
    /// den Wagen praktisch unzerstörbar machen. Bei wenig HP ist die Pause kürzer.
    /// </summary>
    private void TryDropRepairKit(Vector2 pos, bool tough)
    {
        if (Time - _lastRepairKitAt < RepairKitGap) return;
        if (Rng.NextFloat() >= RepairKitChance(tough)) return;
        Drops.Spawn(pos, DropKind.RepairKit);
        _lastRepairKitAt = Time;
    }

    /// <summary>Werkzeugkasten repariert so viel der Höchst-HP (Testrunde 07.12.2026: Heil-Items unter den Extras).</summary>
    public const float RepairKitFraction = 0.2f;
    /// <summary>
    /// Der Werkzeugkasten heilt einen festen Betrag (20 % von 100 HP), nicht 20 % der Höchst-HP (Stabilitätsrunde
    /// 10.12.2026): Bei Bruchteilen heilte der Müllwagen mit +50 HP und 0,7 Kontaktschaden doppelt so wirksam und
    /// hielt im Bot-Duo 10,5 statt 5,8 min durch.
    /// </summary>
    public const float RepairKitBaseHp = 100f;
    /// <summary>Unter diesem HP-Anteil fallen Werkzeugkästen viermal so oft (Gummiband wie beim Reserve-Kanister).</summary>
    public const float RepairKitLowHp = 0.35f;
    public int RepairKitsPicked { get; private set; }
    /// <summary>Mindestabstand zwischen zwei Werkzeugkästen aus Kills (Bosse ausgenommen); bei wenig HP die Hälfte.</summary>
    public const float RepairKitGapSeconds = 60f;
    private float _lastRepairKitAt = -1000f;
    private float RepairKitGap => Resources.Hp < Resources.MaxHp * RepairKitLowHp ? RepairKitGapSeconds * 0.5f : RepairKitGapSeconds;

    /// <summary>Chance auf einen Werkzeugkasten: selten bei der Masse, öfter bei zähen Gegnern, viel öfter bei wenig HP.</summary>
    public float RepairKitChance(bool tough)
    {
        float chance = tough ? 0.15f : 0.003f;
        if (Resources.Hp < Resources.MaxHp * RepairKitLowHp) chance *= 4f;
        return Math.Min(chance, 0.6f);
    }

    private void Pickup(DropKind kind)
    {
        switch (kind)
        {
            case DropKind.Fuel: Resources.AddFuel(0.30f); break;
            case DropKind.ReserveFuel: Resources.AddFuel(0.10f); break;
            case DropKind.RepairKit: Resources.Repair(RepairKitFraction * RepairKitBaseHp / Resources.MaxHp); RepairKitsPicked++; RepairKitForEvents(); break;
            case DropKind.EvolutionCrate: CratesPicked++; CratePicked?.Invoke(); break;
            default:
                // XP-Faktor aus Karten (Lockvogel-Bimmel): Bruchteile sammeln, damit +50 % auch bei 1-XP-Würfeln wirkt.
                _xpRemainder += DropField.XpValue(kind) * Stats[StatId.XpGain];
                int whole = (int)_xpRemainder;
                _xpRemainder -= whole;
                if (whole > 0) Resources.AddXp(whole);
                break;
        }
    }
}
