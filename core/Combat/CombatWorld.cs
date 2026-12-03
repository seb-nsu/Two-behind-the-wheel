using System;
using System.Collections.Generic;
using System.Numerics;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>Zustand des Fahrzeugs, den der Kampf pro Tick braucht. Vektoren sind (X, Z).</summary>
public readonly record struct VehicleSnapshot(
    Vector2 Pos, float Heading, Vector2 Velocity, float RamWidth, bool Drifting, bool Invulnerable, bool Airborne, float Throttle)
{
    public Vector2 Forward => new(-MathF.Sin(Heading), -MathF.Cos(Heading));
    public Vector2 Right => new(MathF.Cos(Heading), -MathF.Sin(Heading));
}

/// <summary>
/// Kampf-Simulation einer Runde ohne Godot (Woche 2, Aufgaben 1.7, 1.8, 1.10): Gegner-Spawn, drei Prototyp-Waffen,
/// Rammen, Kontaktschaden, Drops und Ressourcen. Deterministisch bei gleichem Seed und gleichen Eingaben,
/// damit der Host sie später für beide Spieler rechnen kann.
/// </summary>
public sealed class CombatWorld
{
    // Softeis-Werfer (Dach, zielbar, Hauptwaffe): verlangsamt und schadet.
    public const float SoftServeInterval = 0.15f;
    public const float SoftServeSpeed = 28f;
    public const float SoftServeDamage = 7f;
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
    public const int MaxEnemiesTarget = 300;

    private readonly List<int> _query = new(128);
    private readonly List<EnemyDeath> _deaths = new(64);
    private float _softCooldown;
    private float _sprinkleCooldown;
    private int _spawned;

    public CombatWorld(uint seed = 2026)
    {
        Rng = new DeterministicRandom(seed);
    }

    public EnemyField Enemies { get; } = new();
    public ProjectilePool Projectiles { get; } = new();
    public DropField Drops { get; } = new();
    public RunResources Resources { get; } = new();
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
    public int TotalRamHits { get; private set; }
    public int ShotsBlockedByArc { get; private set; }
    public float LastSoftServeMultiplier { get; private set; } = 1f;

    public int TargetEnemyCount => StressTest ? MaxEnemiesTarget : Math.Min(MaxEnemiesTarget, 25 + (int)(Time * 1.2f));

    public Vector2 WheelPosition(Vector2 vehiclePos, int k)
    {
        float a = WheelAngle + k * MathF.PI;
        return vehiclePos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * WheelOrbitRadius;
    }

    public void ScatterFuelCanisters(int count)
    {
        for (int i = 0; i < count; i++)
            Drops.Spawn(new Vector2(Rng.Range(-ArenaHalfExtent, ArenaHalfExtent), Rng.Range(-ArenaHalfExtent, ArenaHalfExtent)), DropKind.Fuel);
    }

    public void Tick(in VehicleSnapshot v, Vector2 aimWorldXZ, bool fire, float dt)
    {
        Time += dt;
        RamHitsThisTick = 0;
        if (SpawningEnabled) SpawnToTarget(v.Pos);

        Enemies.Move(v.Pos, dt);
        Enemies.RebuildGrid();

        FireWeapons(v, aimWorldXZ, fire, dt);
        Projectiles.Update(Enemies, dt);
        Ram(v);
        BodyContact(v);

        _deaths.Clear();
        Enemies.RemoveDead(_deaths);
        foreach (var d in _deaths) OnEnemyDied(d);

        Drops.Update(v.Pos, dt, Pickup);
        Resources.ConsumeFuel(v.Throttle, dt);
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
            _spawned++;
            Enemies.Spawn(p, elite: _spawned % 40 == 0);
        }
    }

    private void FireWeapons(in VehicleSnapshot v, Vector2 aim, bool fire, float dt)
    {
        // Softeis-Werfer
        _softCooldown -= dt;
        if (fire && _softCooldown <= 0f)
        {
            Vector2 dir = aim - v.Pos;
            if (dir.LengthSquared() > 0.01f)
            {
                dir = Vector2.Normalize(dir);
                float rel = FiringArc.Wrap(MathF.Atan2(-dir.X, -dir.Y) - v.Heading);
                if (Arc.Allows(rel))
                {
                    LastSoftServeMultiplier = Arc.DamageMultiplier(rel);
                    Projectiles.Fire(new Projectile
                    {
                        Pos = v.Pos + dir * 1.5f,
                        Vel = dir * SoftServeSpeed + v.Velocity * 0.5f,
                        Life = 0.8f,
                        Damage = SoftServeDamage * LastSoftServeMultiplier,
                        Radius = 0.35f,
                        Kind = ProjectileKind.SoftServe,
                    });
                }
                else
                {
                    ShotsBlockedByArc++;
                }
                _softCooldown = SoftServeInterval;
            }
        }

        // Waffelrad
        WheelAngle += WheelSpin * dt;
        for (int k = 0; k < 2; k++)
        {
            Vector2 wp = WheelPosition(v.Pos, k);
            Enemies.QueryRadius(wp, WheelHitRadius, _query);
            foreach (int i in _query)
            {
                ref var e = ref Enemies[i];
                if (e.WheelCooldown > 0f) continue;
                Enemies.Damage(i, WheelDamage);
                e.WheelCooldown = 0.4f;
                Vector2 away = e.Pos - v.Pos;
                if (away.LengthSquared() > 1e-4f) e.Knock += Vector2.Normalize(away) * 4f;
            }
        }

        // Streuselkanone
        _sprinkleCooldown -= dt;
        if (_sprinkleCooldown <= 0f)
        {
            _sprinkleCooldown = SprinkleInterval;
            float back = v.Heading + MathF.PI;
            for (int k = 0; k < SprinkleCount; k++)
            {
                float a = back + (k / (float)(SprinkleCount - 1) - 0.5f) * 1.2f;
                var dir = new Vector2(-MathF.Sin(a), -MathF.Cos(a));
                Projectiles.Fire(new Projectile
                {
                    Pos = v.Pos + dir * 2.2f,
                    Vel = dir * 15f,
                    Life = 0.55f,
                    Damage = SprinkleDamage,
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
            Vector2 d = e.Pos - v.Pos;
            float f = Vector2.Dot(d, fwd);
            float l = Vector2.Dot(d, right);
            if (f < -1f || f > 3.4f || MathF.Abs(l) > v.RamWidth * 0.5f + e.Radius) continue;
            float dmg = (6f + speed * 1.6f) * (v.Drifting ? 1.25f : 1f);
            Enemies.Damage(i, dmg);
            float side = l >= 0f ? 1f : -1f;
            e.Knock = (fwd * 0.7f + right * side * (v.Drifting ? 1.3f : 0.5f)) * speed * 0.9f;
            RamHitsThisTick++;
            TotalRamHits++;
        }
    }

    private void BodyContact(in VehicleSnapshot v)
    {
        Enemies.QueryRadius(v.Pos, VehicleRadius, _query);
        foreach (int i in _query)
        {
            ref var e = ref Enemies[i];
            Vector2 d = e.Pos - v.Pos;
            float len = d.Length();
            float min = VehicleRadius + e.Radius;
            if (len > 1e-3f && len < min) e.Pos += d / len * (min - len); // aus dem Fahrzeug schieben
            if (e.ContactCooldown > 0f || e.Hp <= 0f) continue;
            e.ContactCooldown = 1f;
            if (!v.Invulnerable && !GodMode) Resources.TakeDamage(e.Elite ? 10f : 3f);
        }
    }

    /// <summary>Flächenschaden mit Rückstoß (Fass, Stoßstangen-Bombe, Druckwelle, geschleuderter Gegner).</summary>
    public int Explode(Vector2 center, float radius, float damage, float knockback)
    {
        Enemies.QueryRadius(center, radius, _query);
        foreach (int i in _query)
        {
            ref var e = ref Enemies[i];
            Enemies.Damage(i, damage);
            Vector2 d = e.Pos - center;
            float len = d.Length();
            e.Knock += (len > 1e-3f ? d / len : Vector2.UnitX) * knockback;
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

    public void OnEnemyDied(EnemyDeath d)
    {
        Resources.Kills++;
        if (d.Elite)
        {
            Drops.Spawn(d.Pos, DropKind.XpGold);
            Drops.Spawn(d.Pos + new Vector2(0.8f, 0f), DropKind.Fuel);
            return;
        }
        float roll = Rng.NextFloat();
        Drops.Spawn(d.Pos, roll < 0.02f ? DropKind.XpGold : roll < 0.12f ? DropKind.XpGreen : DropKind.XpBlue);
        // Gummiband-Schutz (GDD 8.1): unter 15 % Tank dreifache Chance auf Reserve-Kanister.
        float reserveChance = Resources.IsLowFuel ? 0.03f : 0.01f;
        if (Rng.NextFloat() < reserveChance) Drops.Spawn(d.Pos + new Vector2(0f, 0.8f), DropKind.ReserveFuel);
    }

    private void Pickup(DropKind kind)
    {
        switch (kind)
        {
            case DropKind.Fuel: Resources.AddFuel(0.30f); break;
            case DropKind.ReserveFuel: Resources.AddFuel(0.10f); break;
            default: Resources.AddXp(DropField.XpValue(kind)); break;
        }
    }
}
