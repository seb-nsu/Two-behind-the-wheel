using System;
using System.Numerics;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>
/// Seebrücke und Hafen (Biom 4, GDD 10.2): eigener Gegnermix und was die Hafensachen im Kampf auslösen.
/// <list type="bullet">
/// <item>Fischfässer platzen zum Köder: Möwen aus 22 m fliegen hin, landen und können überfahren werden.</item>
/// <item>Container vom Ladekran: der Schütze wirft sie mit dem Greifhaken, Bosse nehmen vollen Zusatzschaden (kein Panzer).</item>
/// </list>
/// Hafenpoller sind Greifhaken-Anker (schwer), der Sturz ins Wasser steht in <c>WaterRescue</c>.
/// </summary>
public sealed partial class CombatWorld
{
    public const float BaitRadius = 3.5f;
    public const float BaitLife = 10f;
    public const float ContainerRadius = 5f;
    public const float ContainerDamage = 90f;
    /// <summary>Zusatzschaden eines Containers an Bossen und Elite (am Panzer vorbei).</summary>
    public const float ContainerBossDamage = 300f;

    /// <summary>
    /// Gegnermix im Hafen: Möwen-Schwärme früh und oft (Fisch!), Strandkrabben und Klammer-Kraken aus dem Becken,
    /// Quallen-Pfützen an der Kaikante, Eimer-Zwerge, wenige Böller-Zwerge und Spucker. Keine Maulwürfe (Beton) und keine
    /// Rettungsschwimmer.
    /// </summary>
    public static readonly (EnemyArchetype Type, float From, int Every, int Group, int Max, float Gap)[] HarbourSpawnPlan =
    {
        (EnemyArchetype.Bucket, 60f, 11, 1, 14, 1f),
        (EnemyArchetype.Gull, 60f, 17, 3, 9, 8f),
        (EnemyArchetype.Crab, 120f, 23, 1, 5, 8f),
        (EnemyArchetype.Octopus, 120f, 29, 1, 4, 10f),
        (EnemyArchetype.Jelly, 150f, 31, 2, 4, 10f),
        (EnemyArchetype.Kamikaze, 180f, 43, 2, 3, 16f),
        (EnemyArchetype.Spitter, 210f, 37, 1, 3, 12f),
    };

    /// <summary>Fischfass geplatzt: Köder.</summary>
    public void FishBait(Vector2 pos) => Hazards.Spawn(pos, HazardKind.FishBait, BaitRadius, BaitLife);

    /// <summary>Container schlägt auf: Flächenschaden, Bosse und Elite zusätzlich ohne Panzer.</summary>
    public int ContainerImpact(Vector2 pos, float radius = ContainerRadius)
    {
        int n = Explode(pos, radius, ContainerDamage, 22f, DamageSource.Hook);
        Enemies.QueryRadius(pos, radius, _query);
        foreach (int i in _query)
            if (Enemies[i].Boss || Enemies[i].Elite) Enemies.Damage(i, ContainerBossDamage, DamageSource.Hook);
        Blasts.Add(new BlastEvent(pos, radius, BlastKind.Explosion));
        return n;
    }
}
