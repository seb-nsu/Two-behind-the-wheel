using System;
using System.Numerics;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>Phase 3, Aufgabe 3.10: Boss Riesen-Strandkorb-Krabbe und Evolutions-Kiste (GDD 7.1, 10.3).</summary>
public sealed partial class CombatWorld
{
    public const float Boss1Hp = 2500f;
    public const float Boss2Hp = 4000f;
    public const float BossPushSpeed = 9f;

    /// <summary>Schub der Krabbe auf das Fahrzeug in diesem Tick (m/s). Das Spiel addiert ihn zur Fahrzeuggeschwindigkeit.</summary>
    public Vector2 VehiclePush { get; private set; }
    public int BossesSpawned { get; private set; }
    public int BossesDefeated { get; private set; }
    public int CratesPicked { get; private set; }
    public bool BossAlive
    {
        get { foreach (ref readonly var e in Enemies.Items) if (e.Boss) return true; return false; }
    }

    /// <summary>Evolutions-Kiste eingesammelt: Das Spiel startet eine Kartenwahl mit Evolutions-Abkürzungen.</summary>
    public event Action? CratePicked;
    public event Action<int>? BossDefeated;

    /// <summary>Boss Nummer <paramref name="number"/> (1 = Minute 7 Zwischenboss, 2 = Minute 14 Abschlussboss) erscheint vor dem Fahrzeug.</summary>
    public void SpawnBoss(int number, in VehicleSnapshot v)
    {
        // Ab Minute 14 kommt der Abschlussboss des Bioms (08.12.2026), vorher die Krabbe.
        if (number >= 2 && FinalBosses && SpawnFinalBoss(FinalBossFor(Biome), v)) return;
        // Minute 7: Zwischenboss des Bioms (19.12.2026), am Strand die Krabbe.
        if (number == 1 && MidBosses && SpawnMidBoss(MidBossFor(Biome), v)) return;
        var p = v.Pos + v.Forward * 40f;
        p = Vector2.Clamp(p, new Vector2(-ArenaHalfExtent + 10f), new Vector2(ArenaHalfExtent - 10f));
        Vector2 to = v.Pos - p;
        float heading = MathF.Atan2(-to.X, -to.Y);
        if (Enemies.SpawnBoss(p, number >= 2 ? Boss2Hp : Boss1Hp, heading)) BossesSpawned++;
    }

    /// <summary>Greifhaken am Boss oder an der Strandkrabbe: dreht sie auf den Rücken, kurz überall verwundbar (GDD 10.1, 10.3).</summary>
    public bool FlipBoss(int index)
    {
        ref var e = ref Enemies[index];
        if (e.Boss && !e.CrabBoss) return HookBoss(index);
        if ((!e.Boss && !e.Has(EnemyTraits.FrontArmor)) || e.FlipTimer > 0f) return false;
        e.FlipTimer = EnemyField.BossFlipSeconds;
        return true;
    }

    /// <summary>Zweiter Boss = Abschlussboss des Bioms (aus: zweimal Krabbe wie bis 07.12.2026).</summary>
    public bool FinalBosses { get; set; } = true;

    private void OnBossDied(EnemyDeath d)
    {
        // Fällt nur einer der Fischhändler, ist der Kampf nicht vorbei (der andere belebt ihn wieder).
        if (d.Type == EnemyArchetype.Fishmonger && FishmongerFell(d)) return;
        if (d.Type != EnemyArchetype.CrabBoss) OnFinalBossDied(d);
        BossesDefeated++;
        Report.BossesDefeated++;
        for (int k = 0; k < 6; k++)
        {
            float a = k * MathF.Tau / 6f;
            Drops.Spawn(d.Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 3f, DropKind.XpGold);
        }
        Drops.Spawn(d.Pos + new Vector2(0f, 4f), DropKind.Fuel);
        Drops.Spawn(d.Pos + new Vector2(0f, -4f), DropKind.RepairKit);
        // Nur der 1. Boss gibt die Evolutions-Kiste (GDD 7.1).
        if (BossesDefeated == 1) Drops.Spawn(d.Pos, DropKind.EvolutionCrate);
        Blasts.Add(new BlastEvent(d.Pos, 6f, BlastKind.Explosion));
        BossDefeated?.Invoke(BossesDefeated);
    }
}
