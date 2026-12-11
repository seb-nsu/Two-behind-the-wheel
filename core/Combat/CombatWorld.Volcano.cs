using System;
using System.Numerics;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>
/// Vulkan-Freizeitpark (Biom 5, GDD 10.2): Lava, Feuer-Rammbock und eigener Gegnermix.
/// <list type="bullet">
/// <item>Lava-Bäche: der Wagen verliert <see cref="LavaDamagePerSecond"/> HP je Sekunde (nicht im Sprung, nicht auf
/// den Achterbahn-Dämmen) und die Stoßstange fängt für <see cref="LavaIgniteSeconds"/> Feuer. Gegner am Boden verbrennen
/// darin (<see cref="LavaEnemyDps"/>), Bosse und Fliegendes nicht: wer den Pulk durch die Lava zieht, räumt auf.</item>
/// <item>Magma-Fässer: drüberfahren macht die Stoßstange <see cref="MagmaRamSeconds"/> zum Feuer-Rammbock.</item>
/// <item>Feuer-Rammbock: Rammen macht <see cref="FireRamFactor"/>-fachen Schaden, schmilzt Panzer und zündet Feuer unter
/// dem Gegner, das Nachbarn mitnimmt.</item>
/// </list>
/// </summary>
public sealed partial class CombatWorld
{
    public const float LavaDamagePerSecond = 10f;
    public const float LavaIgniteSeconds = 3f;
    public const float LavaEnemyDps = 18f;
    public const float MagmaRamSeconds = 8f;
    public const float FireRamFactor = 1.75f;
    public const float FireRamFlameRadius = 1.6f;
    public const float FireRamFlameLife = 2f;
    public const float VolcanoCrowd = 1.1f;

    /// <summary>Restzeit des Feuer-Rammbocks (Sekunden).</summary>
    public float FireRamTimer { get; set; }
    /// <summary>Sekunden in der Lava in diesem Run (Auswertung, Tests).</summary>
    public float LavaSeconds { get; private set; }
    /// <summary>Gegner, die in der Lava verbrannt sind.</summary>
    public int LavaKills { get; private set; }
    public int FireRamHits { get; private set; }

    /// <summary>
    /// Gegnermix im Vulkan-Freizeitpark (Finale): Böller-Zwerge früh und oft (Feuerwerk), Eimer-Zwerge mit Löscheimer,
    /// Spucker auf den Dämmen, Möwen, Maulwürfe in der Asche, spät Rettungsschwimmer als Bademeister vom Wellenbad;
    /// keine Krabben, Quallen und Kraken (kein Wasser). 10 % mehr Gegner gleichzeitig.
    /// </summary>
    public static readonly (EnemyArchetype Type, float From, int Every, int Group, int Max, float Gap)[] VolcanoSpawnPlan =
    {
        (EnemyArchetype.Kamikaze, 75f, 17, 2, 5, 8f),
        (EnemyArchetype.Bucket, 60f, 11, 1, 12, 1f),
        (EnemyArchetype.Gull, 90f, 23, 3, 6, 10f),
        (EnemyArchetype.Spitter, 120f, 19, 1, 6, 8f),
        (EnemyArchetype.Mole, 120f, 29, 1, 4, 10f),
        (EnemyArchetype.Lifeguard, 180f, 31, 1, 3, 12f),
    };

    /// <summary>Magma-Fass überfahren: Feuer-Rammbock.</summary>
    public void MagmaBarrel(Vector2 pos)
    {
        FireRamTimer = Math.Max(FireRamTimer, MagmaRamSeconds);
        Blasts.Add(new BlastEvent(pos, 3f, BlastKind.Explosion));
    }

    private void TickVolcano(in VehicleSnapshot v, float dt)
    {
        if (FireRamTimer > 0f) FireRamTimer = Math.Max(0f, FireRamTimer - dt);
        if (Biome != BiomeId.Volcano) return;
        if (!v.Airborne && VolcanoLayout.InLava(v.Pos))
        {
            LavaSeconds += dt;
            FireRamTimer = Math.Max(FireRamTimer, LavaIgniteSeconds);
            if (!v.Invulnerable && !GodMode && InvulnerableTime <= 0f) TakeHit(LavaDamagePerSecond * dt, Run.HarmSource.Lava);
        }
        for (int i = 0; i < Enemies.Count; i++)
        {
            ref var e = ref Enemies[i];
            if (e.Hp <= 0f || e.Boss || e.Aloft || !VolcanoLayout.InLava(e.Pos)) continue;
            Enemies.Damage(i, LavaEnemyDps * dt, DamageSource.Prop);
            if (e.Hp <= 0f) LavaKills++;
        }
    }

    /// <summary>Rammen mit brennender Stoßstange: mehr Schaden, Panzer schmilzt kurz, Feuer unter dem Gegner.</summary>
    private float FireRam(int i, float dmg)
    {
        ref var e = ref Enemies[i];
        e.CorrodeTimer = Math.Max(e.CorrodeTimer, 1f);
        if (RamHitsThisTick < 4) Hazards.Spawn(e.Pos, HazardKind.Fire, FireRamFlameRadius, FireRamFlameLife);
        FireRamHits++;
        return dmg * FireRamFactor;
    }
}
