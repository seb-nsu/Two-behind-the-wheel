using System;
using System.Numerics;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>
/// Campingplatz (Biom 2, GDD 10.2, Paket C-38): eigener Gegnermix und was die Props im Kampf auslösen.
/// Dixi-Klos hinterlassen eine Stinkwolke, die Gegner betäubt; Propangas-Flaschen zünden sich gegenseitig (die
/// Kettenreaktion steuert die Arena, weil sie die Flaschen kennt).
/// </summary>
public sealed partial class CombatWorld
{
    public const float StinkRadius = 5.5f;
    public const float StinkLife = 8f;

    /// <summary>Biom der Runde: bestimmt den Gegnermix. Strand ist der Standard (Tests, Simulation).</summary>
    public BiomeId Biome { get; set; } = BiomeId.Beach;

    /// <summary>
    /// Gegnermix am Campingplatz: Böller-Zwerge (Silvester-Reste, passt zu den Gasflaschen) früher und öfter,
    /// Maulwürfe im Rasen und Eimer-Zwerge als Grillkohle-Träger häufiger, Möwen seltener. Strandkrabben und
    /// Rettungsschwimmer gibt es hier nicht; der Spucker bleibt als seltener Fernkämpfer. Klammer-Kraken kommen aus dem
    /// Badesee und öfter als am Strand (in den engen Stellplatz-Gassen fehlt der Platz zum Abdriften), Quallen-Pfützen
    /// dagegen selten: sie sind das Strand-Merkmal.
    /// </summary>
    public static readonly (EnemyArchetype Type, float From, int Every, int Group, int Max, float Gap)[] CampingSpawnPlan =
    {
        (EnemyArchetype.Bucket, 45f, 7, 1, 20, 1f),
        (EnemyArchetype.Kamikaze, 75f, 29, 3, 6, 10f),
        (EnemyArchetype.Mole, 105f, 19, 1, 5, 7f),
        (EnemyArchetype.Octopus, 150f, 31, 1, 3, 10f),
        (EnemyArchetype.Gull, 180f, 61, 2, 4, 20f),
        (EnemyArchetype.Jelly, 210f, 53, 2, 4, 15f),
        (EnemyArchetype.Spitter, 240f, 47, 1, 2, 14f),
    };

    public static (EnemyArchetype Type, float From, int Every, int Group, int Max, float Gap)[] SpawnPlanFor(BiomeId biome) => biome switch
    {
        BiomeId.Camping => CampingSpawnPlan,
        BiomeId.Garden => GardenSpawnPlan,
        BiomeId.Harbour => HarbourSpawnPlan,
        BiomeId.Volcano => VolcanoSpawnPlan,
        _ => SpawnPlan,
    };

    /// <summary>Wie <see cref="PlannedType(int, float, out int)"/>, aber mit dem Plan eines Bioms.</summary>
    public static EnemyArchetype PlannedType(int spawnNumber, float time, BiomeId biome, out int group) =>
        PlannedType(spawnNumber, time, SpawnPlanFor(biome), out group, out _, out _);

    /// <summary>Dixi-Klo umgefahren: Stinkwolke, in der Gegner betäubt stehen bleiben.</summary>
    public void StinkCloud(Vector2 pos) => Hazards.Spawn(pos, HazardKind.Stink, StinkRadius, StinkLife);
}
