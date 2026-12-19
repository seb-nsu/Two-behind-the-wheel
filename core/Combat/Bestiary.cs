using System;
using System.Collections.Generic;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>Ein Eintrag im Einsatz-Briefing: welcher Gegner, ab welcher Sekunde und ob er ein Boss ist.</summary>
public readonly record struct BestiaryEntry(EnemyArchetype Type, float From, bool Boss = false);

/// <summary>
/// Gegner-Codex (Testrunde 07.12.2026): welche Gegner in welchem Biom auftauchen, in der Reihenfolge ihres ersten
/// Auftritts. Das Einsatz-Briefing vor dem Run und der Codex der Firmenzentrale lesen daraus; die Daten kommen aus
/// den Spawn-Plänen, damit Briefing und Spiel nie auseinanderlaufen.
/// </summary>
public static class Bestiary
{
    /// <summary>Reihenfolge im Codex: die Masse zuerst, dann Sondergegner, zuletzt Bosse.</summary>
    public static readonly EnemyArchetype[] CodexOrder =
    {
        EnemyArchetype.Gnome, EnemyArchetype.Elite, EnemyArchetype.Bucket, EnemyArchetype.Gull, EnemyArchetype.Kamikaze,
        EnemyArchetype.Crab, EnemyArchetype.Spitter, EnemyArchetype.Mole, EnemyArchetype.Lifeguard, EnemyArchetype.Jelly,
        EnemyArchetype.Octopus, EnemyArchetype.Inspector, EnemyArchetype.CrabBoss,
        EnemyArchetype.Raccoon, EnemyArchetype.Mower, EnemyArchetype.Fishmonger, EnemyArchetype.Ghost,
        EnemyArchetype.GullKing, EnemyArchetype.GrillKing, EnemyArchetype.GnomeKing, EnemyArchetype.Kraken, EnemyArchetype.MagmaMascot,
        EnemyArchetype.Customer,
    };

    /// <summary>Erste Boss-Minute (Boss 1 bei 7:00, Boss 2 bei 14:00).</summary>
    public const float FirstBossAt = 7f * 60f;
    /// <summary>Abschlussboss des Bioms (Minute 14).</summary>
    public const float FinalBossAt = 14f * 60f;

    /// <summary>Gegner eines Bioms in Auftrittsreihenfolge: Zwerge, Sondergegner laut Spawn-Plan, Inspektor, Boss.</summary>
    public static IReadOnlyList<BestiaryEntry> ForBiome(BiomeId biome)
    {
        var list = new List<BestiaryEntry>
        {
            new(EnemyArchetype.Gnome, 0f),
            // Jeder 40. Spawn ist ein zäher Zwerg, also gleich in der ersten Minute.
            new(EnemyArchetype.Elite, 30f),
        };
        var plan = CombatWorld.SpawnPlanFor(biome);
        var sorted = new List<(EnemyArchetype Type, float From)>();
        foreach (var p in plan) sorted.Add((p.Type, p.From));
        sorted.Sort((a, b) => a.From != b.From ? a.From.CompareTo(b.From) : Array.IndexOf(CodexOrder, a.Type).CompareTo(Array.IndexOf(CodexOrder, b.Type)));
        foreach (var (type, from) in sorted)
        {
            if (list.Exists(e => e.Type == type)) continue;
            list.Add(new BestiaryEntry(type, from));
        }
        // Der Inspektor kommt nur nach einem verpassten Lieferstopp; im Briefing steht er deshalb ohne Zeit.
        list.Add(new BestiaryEntry(EnemyArchetype.Inspector, -1f));
        list.Add(new BestiaryEntry(CombatWorld.MidBossFor(biome), FirstBossAt, Boss: true));
        list.Add(new BestiaryEntry(CombatWorld.FinalBossFor(biome), FinalBossAt, Boss: true));
        // Finalboss „Der Kunde“ (10.12.2026): erscheint im Vulkan an der Schlussbestellung, frühestens ab Minute 14.
        if (CombatWorld.HasCustomerBoss(biome)) list.Add(new BestiaryEntry(EnemyArchetype.Customer, FinalBossAt, Boss: true));
        return list;
    }

    /// <summary>In welchen Biomen ein Gegner vorkommt (für den Codex).</summary>
    public static IReadOnlyList<BiomeId> BiomesOf(EnemyArchetype type)
    {
        var list = new List<BiomeId>();
        foreach (var b in Biomes.Playable)
            if (ForBiome(b).Exists(type)) list.Add(b);
        return list;
    }

    /// <summary>Gegner, die in diesem Biom neu sind, weil das Profil sie noch nicht gesehen hat.</summary>
    public static int NewCount(BiomeId biome, Func<EnemyArchetype, bool> seen)
    {
        int n = 0;
        foreach (var e in ForBiome(biome)) if (!seen(e.Type)) n++;
        return n;
    }

    private static bool Exists(this IReadOnlyList<BestiaryEntry> list, EnemyArchetype type)
    {
        foreach (var e in list) if (e.Type == type) return true;
        return false;
    }
}
