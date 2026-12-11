using System;
using System.Collections.Generic;
using System.Numerics;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>
/// Paket C-08: neue Gegnertypen (Möwe, Strandkrabbe, Sonnencreme-Spucker, Böller-Zwerg, Eimer-Zwerg, Rettungsschwimmer, Maulwurf;
/// seit 07.12.2026 Quallen-Pfütze und Klammer-Krake, siehe CombatWorld.SeaCreatures.cs).
/// Hier stehen der Spawn-Plan, die Fernangriffe und die Explosionen; die Bewegung steht in <see cref="EnemyField"/>.
/// </summary>
public sealed partial class CombatWorld
{
    // Sonnencreme-Spucker
    public const float SpitInterval = 3.2f;
    public const float SpitSpeed = 13f;
    public const float SpitLife = 2.2f;
    public const float SpitDamage = 4f;
    /// <summary>So lange klebt Creme auf der Scheibe und nimmt dem Schützen die Sicht.</summary>
    public const float CreamSplatSeconds = 2.5f;
    // Böller-Zwerg
    public const float KamikazeBlastRadius = 3.5f;
    public const float KamikazeBlastDamage = 30f;
    public const float KamikazeVehicleDamage = 4f;
    // Rettungsschwimmer
    public const float LifeguardChargeDamage = 14f;
    public const float LifeguardPushSpeed = 12f;

    /// <summary>
    /// Ab welcher Sekunde ein Typ im normalen Spawn auftaucht, wie oft (jeder n-te Spawn), in welcher Gruppe
    /// wie viele höchstens gleichzeitig leben und wie viele Sekunden mindestens zwischen zwei Gruppen liegen.
    /// Obergrenze und Pause halten Sondergegner selten (Serious Sam: wenige Spezialisten in einer großen Masse);
    /// sonst sammeln sich Möwen und Krabben an, und bei schnellem Mob-Umsatz kämen Böller-Zwerge im Sekundentakt.
    /// </summary>
    public static readonly (EnemyArchetype Type, float From, int Every, int Group, int Max, float Gap)[] SpawnPlan =
    {
        (EnemyArchetype.Bucket, 60f, 9, 1, 16, 1f),
        (EnemyArchetype.Gull, 90f, 31, 3, 6, 12f),
        (EnemyArchetype.Jelly, 120f, 23, 2, 6, 8f),
        (EnemyArchetype.Kamikaze, 150f, 41, 2, 4, 15f),
        (EnemyArchetype.Crab, 150f, 27, 1, 4, 8f),
        (EnemyArchetype.Mole, 180f, 37, 1, 3, 12f),
        (EnemyArchetype.Spitter, 210f, 33, 1, 3, 10f),
        (EnemyArchetype.Octopus, 240f, 39, 1, 3, 12f),
        (EnemyArchetype.Lifeguard, 270f, 53, 1, 2, 20f),
    };

    private readonly float[] _lastTypeSpawn = new float[16];

    private readonly List<int> _blastQuery = new(64);
    private VehicleSnapshot _vehicle;

    /// <summary>Creme auf der Scheibe (Sekunden). Das HUD zeigt Flecken über dem Bild des Schützen.</summary>
    public float CreamSplat { get; private set; }
    public int CreamHits { get; private set; }
    public int KamikazeBlasts { get; private set; }

    /// <summary>Gast: Creme-Flecken aus dem Snapshot.</summary>
    public void SetReplicaCreamSplat(bool on) => CreamSplat = on ? Math.Max(CreamSplat, 0.2f) : 0f;

    /// <summary>Welcher Typ den <paramref name="spawnNumber"/>-ten Spawn bekommt (deterministisch, ohne Zufall).</summary>
    public static EnemyArchetype PlannedType(int spawnNumber, float time, out int group) => PlannedType(spawnNumber, time, out group, out _);

    private static EnemyArchetype PlannedType(int spawnNumber, float time, out int group, out int max) =>
        PlannedType(spawnNumber, time, out group, out max, out _);

    private static EnemyArchetype PlannedType(int spawnNumber, float time, out int group, out int max, out float gap) =>
        PlannedType(spawnNumber, time, SpawnPlan, out group, out max, out gap);

    private static EnemyArchetype PlannedType(int spawnNumber, float time,
        (EnemyArchetype Type, float From, int Every, int Group, int Max, float Gap)[] plan, out int group, out int max, out float gap)
    {
        group = 1;
        max = int.MaxValue;
        gap = 0f;
        if (spawnNumber % 40 == 0) return EnemyArchetype.Elite;
        // Später freigeschaltete Typen zuerst prüfen, damit die seltenen nicht von den häufigen verdeckt werden.
        for (int k = plan.Length - 1; k >= 0; k--)
        {
            var p = plan[k];
            if (time >= p.From && spawnNumber % p.Every == 0)
            {
                group = p.Group;
                max = p.Max;
                gap = p.Gap;
                return p.Type;
            }
        }
        return EnemyArchetype.Gnome;
    }

    private void SpawnPlanned(Vector2 p)
    {
        _spawned++;
        var type = PlannedType(_spawned, Time, SpawnPlanFor(Biome), out int group, out int max, out float gap);
        if (max < int.MaxValue)
        {
            int alive = 0;
            foreach (ref readonly var e in Enemies.Items) if (e.Type == type) alive++;
            float last = _lastTypeSpawn[(int)type];
            if (alive + group > max || (last > 0f && Time - last < gap)) { type = EnemyArchetype.Gnome; group = 1; }
            else _lastTypeSpawn[(int)type] = Time;
        }
        var cap = NextCap();
        if (!EnemyArchetypes.Has(type, EnemyTraits.Cap)) cap = IceFlavor.None;
        Enemies.Spawn(p, type, cap);
        // Möwen kommen als Schwarm, Böller-Zwerge als Trupp (Serious Sam: man hört sie, bevor man sie sieht).
        for (int k = 1; k < group; k++)
        {
            float a = k * MathF.Tau / group;
            var q = p + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 1.6f;
            Enemies.Spawn(Vector2.Clamp(q, new Vector2(-ArenaHalfExtent), new Vector2(ArenaHalfExtent)), type, cap);
        }
    }

    /// <summary>Fernangriffe: Spucker zielen mit Vorhalt auf das Fahrzeug.</summary>
    private void TickEnemyAttacks(in VehicleSnapshot v, float dt)
    {
        if (CreamSplat > 0f) CreamSplat = Math.Max(0f, CreamSplat - dt);
        for (int i = 0; i < Enemies.Count; i++)
        {
            ref var e = ref Enemies[i];
            if (e.Def.Movement != EnemyMovement.Ranged || e.AttackTimer > 0f || e.FrozenTimer > 0f || e.StunTimer > 0f) continue;
            Vector2 to = v.Pos - e.Pos;
            float dist = to.Length();
            if (e.State != EnemyState.WindUp)
            {
                // Erst ansagen (aufblähen), dann spucken: im nächsten Durchlauf nach SpitWarnSeconds.
                if (dist > EnemyField.SpitterMaxRange + 3f || dist < 1f) continue;
                e.State = EnemyState.WindUp;
                e.AttackTimer = EnemyField.SpitWarnSeconds;
                continue;
            }
            e.State = EnemyState.Idle;
            if (dist < 1f) { e.AttackTimer = SpitInterval; continue; }
            // Vorhalt: wer geradeaus fährt, wird getroffen; wer lenkt, weicht aus.
            Vector2 aim = v.Pos + v.Velocity * (dist / SpitSpeed) - e.Pos;
            Vector2 dir = aim.LengthSquared() > 1e-4f ? Vector2.Normalize(aim) : to / dist;
            Projectiles.Fire(new Projectile
            {
                Pos = e.Pos + dir * (e.Radius + 0.3f),
                Vel = dir * SpitSpeed,
                Life = SpitLife,
                Damage = SpitDamage,
                Radius = 0.45f,
                Kind = ProjectileKind.Cream,
            });
            e.AttackTimer = SpitInterval;
        }

        int hits = Projectiles.HitVehicle(v.Pos, VehicleRadius, passThrough: v.Airborne);
        if (hits == 0) return;
        CreamHits += hits;
        if (v.Invulnerable || GodMode || InvulnerableTime > 0f) return;
        TakeHit(SpitDamage * hits * Stats[StatId.CollisionDamageTaken], Run.HarmSource.Spit);
        CreamSplat = CreamSplatSeconds;
    }

    /// <summary>Böller-Zwerg geht hoch: trifft Gegner im Umkreis und das Fahrzeug, wenn es zu nah ist.</summary>
    private void KamikazeBlast(Vector2 pos)
    {
        KamikazeBlasts++;
        Enemies.RebuildGrid(); // nach RemoveDead stimmen die Indizes im Gitter nicht mehr
        Enemies.QueryRadius(pos, KamikazeBlastRadius, _blastQuery);
        foreach (int i in _blastQuery)
        {
            ref var e = ref Enemies[i];
            Enemies.DamageFrom(i, KamikazeBlastDamage, DamageSource.Explosion, pos);
            Vector2 d = e.Pos - pos;
            float len = d.Length();
            if (!e.Immune(EnemyImmunity.Knockback)) e.Knock += (len > 1e-3f ? d / len : Vector2.UnitX) * 8f;
        }
        Blasts.Add(new BlastEvent(pos, KamikazeBlastRadius, BlastKind.Explosion));
        float reach = KamikazeBlastRadius + VehicleRadius;
        if (Vector2.DistanceSquared(_vehicle.Pos, pos) > reach * reach) return;
        if (_vehicle.Invulnerable || _vehicle.Airborne || GodMode || InvulnerableTime > 0f) return;
        TakeHit(KamikazeVehicleDamage * Stats[StatId.CollisionDamageTaken], Run.HarmSource.Blast);
    }
}
