using System.Linq;
using System.Numerics;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.World;
using Xunit;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Seebrücke und Hafen (Biom 4, 07.12.2026): Layout, Sturz ins Wasser, Fischköder, Container, Gegnermix.</summary>
public class HarbourTests
{
    private const float Dt = 1f / 60f;
    private static readonly VehicleSnapshot Far = new(new Vector2(-150f, -150f), 0f, Vector2.Zero, 2.2f, false, false, false, 1f);

    [Fact]
    public void Hafen_ist_Biom_vier_und_oeffnet_nach_fuenfzehn_Stopps()
    {
        Assert.Equal(BiomeId.Harbour, Biomes.Parse("hafen"));
        Assert.Equal(BiomeId.Harbour, Biomes.FromByte(4));
        Assert.Contains(BiomeId.Harbour, Biomes.Playable);
        Assert.Equal("BIOME_HARBOUR", Biomes.NameKey(BiomeId.Harbour));
        Assert.Same(HarbourLayout.Depots, Biomes.Depots(BiomeId.Harbour));
        Assert.Equal(4, ZweiAmSteuer.Core.Audio.MusicCatalog.ForBiome((int)BiomeId.Harbour).Biome);
        Assert.Equal(15, MetaProfile.StopsToUnlock(BiomeId.Harbour));
        var p = new MetaProfile();
        for (int i = 0; i < 7; i++) p.BookRun(new RunSummary(false, 10, 2, false, true, 100, 'D', TruckTrophy.None, 300f));
        Assert.False(p.IsBiomeUnlocked(BiomeId.Harbour));
        p.BookRun(new RunSummary(false, 10, 2, false, true, 100, 'D', TruckTrophy.None, 300f));
        Assert.True(p.IsBiomeUnlocked(BiomeId.Harbour));
        Assert.Equal(BiomeId.Harbour, p.NextUnlockedBiome(BiomeId.Garden));
    }

    [Fact]
    public void Stege_fuehren_trocken_uebers_Wasser()
    {
        Assert.False(HarbourLayout.InDeepWater(Vector2.Zero));
        Assert.True(HarbourLayout.InDeepWater(new Vector2(100f, -30f)));
        Assert.True(Biomes.IsWater(BiomeId.Harbour, new Vector2(100f, -30f)));
        Assert.True(HarbourLayout.InDeepWater(HarbourLayout.BasinCenter + new Vector2(15f, 15f)));
        // Jeder Steg ist von der Kaikante bis zum Kopf befahrbar.
        foreach (var pier in HarbourLayout.Piers)
            for (float t = pier.From; t <= pier.To; t += 2f)
            {
                var q = pier.AlongZ ? new Vector2(pier.Center, t) : new Vector2(t, pier.Center);
                Assert.False(HarbourLayout.InDeepWater(q), q.ToString());
            }
        // Leuchtturm steht auf der Plattform, Seebrücke ist breiter als die Stege.
        Assert.True(HarbourLayout.OnPier(HarbourLayout.Lighthouse));
        Assert.True(HarbourLayout.Piers.Max(l => l.HalfWidth) > HarbourLayout.PierHalfWidth);
        Assert.False(HarbourLayout.SafeGround(new Vector2(HarbourLayout.QuayX - 2f, -30f)));
        Assert.True(HarbourLayout.SafeGround(new Vector2(0f, 40f)));
    }

    [Fact]
    public void Containerstapel_lassen_Strassen_und_Start_frei()
    {
        var stacks = HarbourLayout.Stacks();
        Assert.InRange(stacks.Count, 25, 90);
        Assert.Same(stacks, HarbourLayout.Stacks());
        foreach (var s in stacks)
        {
            Assert.False(HarbourLayout.OnRoad(s), s.ToString());
            Assert.False(HarbourLayout.IsReserved(s), s.ToString());
            Assert.True(s.X < 0f && s.Y < 0f, s.ToString());
        }
        Assert.All(HarbourLayout.Cranes, c => Assert.DoesNotContain(stacks, s => Vector2.Distance(s, c) < 6f));
    }

    [Fact]
    public void Lagerplaetze_und_Abwuerfe_liegen_an_Land()
    {
        foreach (var d in HarbourLayout.Depots)
        {
            Assert.False(HarbourLayout.InDeepWater(d.Pos), d.ToString());
            Assert.False(HarbourLayout.IsReserved(d.Pos), d.ToString());
        }
        Assert.Equal(HarbourLayout.Cranes.Length, HarbourLayout.Depots.Count(d => d.Kind == DepotKind.Container));
        Assert.True(HarbourLayout.Depots.Where(d => d.Kind == DepotKind.FishBarrels).Sum(d => d.Count) >= 20);
        Assert.False(HarbourLayout.FreeForDrop(new Vector2(100f, -30f)));
        Assert.False(HarbourLayout.FreeForDrop(HarbourLayout.Stacks()[0]));

        var supply = new SupplyDrops();
        var rng = new DeterministicRandom(7);
        var drops = new System.Collections.Generic.List<SupplyDrop>();
        for (int i = 0; i < 60 * 600; i++)
            if (supply.Tick(Dt, new Vector2(-20f, 60f), 175f, rng, p => Biomes.FreeForDrop(BiomeId.Harbour, p), BiomeId.Harbour) is { } d) drops.Add(d);
        Assert.True(drops.Count >= 10);
        Assert.All(drops, d =>
        {
            Assert.True(HarbourLayout.FreeForDrop(d.Pos));
            Assert.Contains(d.Kind, new[] { DepotKind.FishBarrels, DepotKind.Barrels, DepotKind.Coolers });
        });
        Assert.Contains(drops, d => d.Kind == DepotKind.FishBarrels);
    }

    [Fact]
    public void Rettungsring_setzt_an_die_letzte_sichere_Stelle()
    {
        var r = new WaterRescue();
        bool Tick(Vector2 p, bool air = false) => r.Tick(Dt, p, 1.2f, air, HarbourLayout.InDeepWater, HarbourLayout.SafeGround);
        Assert.False(Tick(new Vector2(0f, 40f)));
        Assert.Equal(new Vector2(0f, 40f), r.LastSafe);
        Assert.Equal(1.2f, r.LastHeading);
        // Am Kai (nah am Wasser) gilt nicht als sicher, auf dem Steg auch nicht.
        Assert.False(Tick(new Vector2(HarbourLayout.QuayX - 2f, -30f)));
        Assert.False(Tick(new Vector2(100f, -60f)));
        Assert.Equal(new Vector2(0f, 40f), r.LastSafe);
        // Im Sprung über Wasser passiert nichts.
        for (int i = 0; i < 60; i++) Assert.False(Tick(new Vector2(100f, -30f), air: true));
        int ticks = 0;
        while (!Tick(new Vector2(100f, -30f))) ticks++;
        Assert.InRange(ticks * Dt, WaterRescue.SinkSeconds - 2 * Dt, WaterRescue.SinkSeconds + Dt);
        Assert.Equal(1, r.Falls);
    }

    [Fact]
    public void Fischkoeder_holt_Moewen_auf_den_Boden()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.Enemies.Spawn(new Vector2(30f, 40f), EnemyArchetype.Gull);
        w.Enemies.Spawn(new Vector2(80f, 40f), EnemyArchetype.Gull);
        w.ThrowImpact(ThrowableKind.FishBait, new Vector2(30f, 30f), Vector2.UnitX);
        Assert.True(w.Hazards.Contains(new Vector2(30f, 30f), HazardKind.FishBait));
        bool grounded = false;
        for (int i = 0; i < 60 * 5 && !grounded; i++)
        {
            w.Tick(Far, Vector2.Zero, false, Dt);
            grounded = w.Enemies.Items.ToArray().Any(e => e.Grounded && Vector2.Distance(e.Pos, new Vector2(30f, 30f)) < CombatWorld.BaitRadius + 1f);
        }
        Assert.True(grounded);
        Assert.Equal(1, w.Hazards.GullsLured);
        var near = w.Enemies.Items.ToArray().First(e => e.Grounded);
        Assert.False(near.Aloft);
        // Die ferne Möwe (über 22 m) bleibt in der Luft.
        Assert.Contains(w.Enemies.Items.ToArray(), e => e.Type == EnemyArchetype.Gull && e.Aloft);
    }

    [Fact]
    public void Container_trifft_Bosse_voll()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.Enemies.SpawnBoss(new Vector2(20f, 20f), 2000f, 0f);
        w.Enemies.Spawn(new Vector2(21f, 20f));
        w.Enemies.Spawn(new Vector2(40f, 20f));
        w.Enemies.RebuildGrid();
        float bossHp = w.Enemies[0].Hp;
        w.ThrowImpact(ThrowableKind.Container, new Vector2(20.5f, 20f), Vector2.UnitX);
        Assert.True(bossHp - w.Enemies[0].Hp >= CombatWorld.ContainerBossDamage);
        Assert.True(w.Enemies[1].Hp <= 0f);
        Assert.True(w.Enemies[2].Hp > 0f);
        Assert.Contains(w.Blasts, b => b.Kind == BlastKind.Explosion);
    }

    [Fact]
    public void Gegnermix_im_Hafen_hat_Moewen_und_Kraken()
    {
        var harbour = Enumerable.Range(1, 3000).Select(n => CombatWorld.PlannedType(n, 600f, BiomeId.Harbour, out _)).ToList();
        var beach = Enumerable.Range(1, 3000).Select(n => CombatWorld.PlannedType(n, 600f, BiomeId.Beach, out _)).ToList();
        Assert.DoesNotContain(EnemyArchetype.Mole, harbour);
        Assert.DoesNotContain(EnemyArchetype.Lifeguard, harbour);
        Assert.Contains(EnemyArchetype.Octopus, harbour);
        Assert.True(harbour.Count(t => t == EnemyArchetype.Gull) > beach.Count(t => t == EnemyArchetype.Gull));
        Assert.Equal(BiomeId.Harbour, Biomes.Next(BiomeId.Garden));
    }
}
