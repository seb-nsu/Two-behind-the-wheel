using System;
using System.Numerics;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>
/// Kleingartenkolonie (Biom 3, GDD 10.2): Gartenzwerg-Massen und was die Gartensachen im Kampf auslösen.
/// <list type="bullet">
/// <item>Gartenzwerg-Statuen zerspringen beim Überfahren in Splitter, die Gegner rundum treffen.</item>
/// <item>Düngersäcke platzen zur ätzenden Wolke: Sandeimer fallen ab, Krabben- und Boss-Panzer schützen nicht mehr.</item>
/// <item>Rasensprenger und Hydranten sprühen eine Fontäne, die Möwen vom Himmel holt.</item>
/// </list>
/// </summary>
public sealed partial class CombatWorld
{
    public const float GnomeShrapnelRadius = 4.5f;
    public const float GnomeShrapnelDamage = 30f;
    public const float AcidRadius = 5f;
    public const float AcidLife = 7f;
    public const float SprinklerRadius = 5.5f;
    public const float SprinklerLife = 9f;
    public const float HydrantRadius = 8f;
    public const float HydrantLife = 14f;
    /// <summary>Im Kleingarten kommen mehr Zwerge auf einmal (GDD 10.2: Gartenzwerg-Massen).</summary>
    public const float GardenCrowd = 1.15f;

    /// <summary>Wie viel voller als normal die Arena eines Bioms wird.</summary>
    public static float CrowdFactor(BiomeId biome) => biome switch { BiomeId.Garden => GardenCrowd, BiomeId.Volcano => VolcanoCrowd, _ => 1f };

    /// <summary>
    /// Gegnermix im Kleingarten: die Masse sind Gartenzwerge (15 % mehr als anderswo), Eimer-Zwerge mit Gießkannen-Eimer
    /// früh und oft (Dünger schmilzt den Eimer), Maulwürfe im Rasen häufig, Möwen öfter als am Campingplatz (dafür gibt es
    /// Rasensprenger). Keine Krabben, Rettungsschwimmer und Quallen; Kraken selten aus dem Teich.
    /// </summary>
    public static readonly (EnemyArchetype Type, float From, int Every, int Group, int Max, float Gap)[] GardenSpawnPlan =
    {
        (EnemyArchetype.Bucket, 45f, 8, 1, 20, 1f),
        (EnemyArchetype.Mole, 90f, 17, 1, 6, 6f),
        (EnemyArchetype.Gull, 100f, 29, 3, 6, 12f),
        (EnemyArchetype.Kamikaze, 120f, 37, 2, 4, 14f),
        (EnemyArchetype.Spitter, 180f, 41, 1, 3, 12f),
        (EnemyArchetype.Octopus, 240f, 61, 1, 2, 20f),
    };

    /// <summary>Gartenzwerg-Statue überfahren: Splitter treffen alles rundum.</summary>
    public int GnomeShrapnel(Vector2 pos)
    {
        Blasts.Add(new BlastEvent(pos, GnomeShrapnelRadius, BlastKind.Shatter));
        return Explode(pos, GnomeShrapnelRadius, GnomeShrapnelDamage, 12f, DamageSource.Prop);
    }

    /// <summary>Düngersack geplatzt: ätzende Wolke.</summary>
    public void AcidCloud(Vector2 pos, float radius = AcidRadius) => Hazards.Spawn(pos, HazardKind.Acid, radius, AcidLife);

    /// <summary>Rasensprenger (klein) oder Hydrant (groß) umgefahren: Fontäne.</summary>
    public void Spray(Vector2 pos, bool hydrant) =>
        Hazards.Spawn(pos, HazardKind.Spray, hydrant ? HydrantRadius : SprinklerRadius, hydrant ? HydrantLife : SprinklerLife);
}
