using System;
using System.Numerics;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>
/// Zombiemeister (GDD 12.1): führt die Käufe des Meisters aus (Trupps, Fallen, Boss) und drosselt den normalen
/// Gegnerstrom. Die Fallen sind eigene Bodenflächen: Ölfleck (<see cref="HazardKind.Slick"/>) nimmt die Haftung,
/// die Gartenschlauch-Sperre (<see cref="HazardKind.Hose"/>) halbiert das Tempo.
/// </summary>
public sealed partial class CombatWorld
{
    public const float MasterOilRadius = 4.5f;
    public const float MasterOilLife = 30f;
    public const float HoseRadius = 2.2f;
    public const int HoseSegments = 6;
    public const float HoseLife = 20f;
    public const float HoseSpeedFactor = 0.5f;
    public const float SlickGripFactor = 0.3f;

    /// <summary>Anteil des normalen Gegnerstroms (1 = normal, Zombiemeister: <see cref="ZombieMaster.AmbientSpawnFactor"/>).</summary>
    public float AmbientSpawnFactor { get; set; } = 1f;

    /// <summary>Anpeitschen: so viel schneller laufen die Gegner und so lange hält es an.</summary>
    public const float FrenzySpeedFactor = 1.4f;
    public const float FrenzySeconds = 6f;

    /// <summary>Restzeit des Anpeitschens (0 = aus).</summary>
    public float FrenzyTime { get; private set; }

    private void TickFrenzy(float dt)
    {
        FrenzyTime = MathF.Max(0f, FrenzyTime - dt);
        Enemies.SpeedBoost = FrenzyTime > 0f ? FrenzySpeedFactor : 1f;
    }

    /// <summary>Gegner und Fallen, die der Meister bisher gesetzt hat.</summary>
    public int MasterSpawned { get; private set; }

    /// <summary>Tempo-Faktor aus Fallen des Meisters (Gartenschlauch-Sperre).</summary>
    public float TrapSpeedFactor(Vector2 pos) => (Hazards.Contains(pos, HazardKind.Hose) ? HoseSpeedFactor : 1f)
        * (Hazards.Contains(pos, HazardKind.Roadworks) ? RoadworksSpeedFactor : 1f) * BossSpeedFactor(pos);

    /// <summary>Haftung aus Fallen des Meisters (Ölfleck).</summary>
    public float TrapGripFactor(Vector2 pos) => (Hazards.Contains(pos, HazardKind.Slick) ? SlickGripFactor : 1f) * BossGripFactor(pos);

    /// <summary>Welchen Boss der Meister als Nächstes bekommt (erster Kauf Zwischenboss, zweiter Abschlussboss des Bioms).</summary>
    public static EnemyArchetype MasterBossFor(BiomeId biome, int bossesBought) =>
        bossesBought == 0 ? MidBossFor(biome) : FinalBossFor(biome);

    /// <summary>Kauf des Meisters ausführen. Gibt die Zahl der Gegner zurück (Fallen zählen 0).</summary>
    public int ExecuteMasterOrder(in MasterPurchase p, in VehicleSnapshot v)
    {
        var pos = ClampToArena(p.Pos, 4f);
        int n = 0;
        switch (p.Order)
        {
            case MasterOrder.Squad: n = Ring(pos, EnemyArchetype.Gnome, 6, 1.4f, p.Cap); break;
            case MasterOrder.Buckets: n = Ring(pos, EnemyArchetype.Bucket, 4, 1.6f, p.Cap); break;
            case MasterOrder.Gulls: n = Ring(pos, EnemyArchetype.Gull, 3, 1.6f, IceFlavor.None); break;
            case MasterOrder.Kamikaze: n = Ring(pos, EnemyArchetype.Kamikaze, 3, 1.6f, IceFlavor.None); break;
            case MasterOrder.Crabs: n = Ring(pos, EnemyArchetype.Crab, 2, 2.2f, IceFlavor.None); break;
            case MasterOrder.Elite: n = Ring(pos, EnemyArchetype.Elite, 2, 1.8f, p.Cap); break;
            case MasterOrder.Inspector: n = Enemies.SpawnInspector(pos) ? 1 : 0; break;
            case MasterOrder.Frenzy: FrenzyTime = FrenzySeconds; break;
            case MasterOrder.Oil:
                Hazards.Spawn(pos, HazardKind.Slick, MasterOilRadius, MasterOilLife);
                break;
            case MasterOrder.Hose:
                var across = p.Across.LengthSquared() > 1e-4f ? Vector2.Normalize(p.Across) : Vector2.UnitX;
                for (int k = 0; k < HoseSegments; k++)
                {
                    float t = k - (HoseSegments - 1) * 0.5f;
                    Hazards.Spawn(ClampToArena(pos + across * t * HoseRadius * 1.5f, 2f), HazardKind.Hose, HoseRadius, HoseLife);
                }
                break;
            case MasterOrder.Boss:
                // Der zweite gekaufte Boss ist der Abschlussboss des Bioms.
                if (BossesSpawned >= 1 && FinalBosses && SpawnFinalBoss(FinalBossFor(Biome), v, pos)) { n = 1; break; }
                // Der erste ist der Zwischenboss des Bioms (am Strand die Krabbe).
                if (BossesSpawned == 0 && MidBosses && SpawnMidBoss(MidBossFor(Biome), v, pos)) { n = 1; break; }
                Vector2 to = v.Pos - pos;
                float heading = MathF.Atan2(-to.X, -to.Y);
                if (Enemies.SpawnBoss(pos, BossesSpawned >= 1 ? Boss2Hp : MasterCrabHp, heading))
                {
                    BossesSpawned++;
                    n = 1;
                }
                break;
        }
        MasterSpawned += n;
        return n;
    }

    private int Ring(Vector2 center, EnemyArchetype type, int count, float spacing, IceFlavor cap)
    {
        if (!EnemyArchetypes.Has(type, EnemyTraits.Cap)) cap = IceFlavor.None;
        int n = 0;
        for (int k = 0; k < count; k++)
        {
            float a = k * MathF.Tau / count;
            var q = k == 0 ? center : center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * spacing;
            if (Enemies.Spawn(ClampToArena(q, 2f), type, cap)) n++;
        }
        return n;
    }

    private Vector2 ClampToArena(Vector2 p, float margin) =>
        Vector2.Clamp(p, new Vector2(-ArenaHalfExtent + margin), new Vector2(ArenaHalfExtent - margin));
}
