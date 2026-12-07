using System.Linq;
using System.Numerics;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.World;
using Xunit;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Kleingartenkolonie (Biom 3, 07.12.2026): Layout, Gegnermix und die Gartensachen im Kampf.</summary>
public class GardenTests
{
    private const float Dt = 1f / 60f;
    private static readonly VehicleSnapshot Far = new(new Vector2(-150f, -150f), 0f, Vector2.Zero, 2.2f, false, false, false, 1f);

    [Fact]
    public void Kleingarten_ist_Biom_drei_und_wählbar()
    {
        Assert.Equal(BiomeId.Garden, Biomes.Parse("kleingarten"));
        Assert.Equal(BiomeId.Garden, Biomes.Parse("Garten"));
        Assert.Equal(BiomeId.Garden, Biomes.FromByte(3));
        Assert.Contains(BiomeId.Garden, Biomes.Playable);
        Assert.Equal("BIOME_GARDEN", Biomes.NameKey(BiomeId.Garden));
        Assert.Same(GardenLayout.Depots, Biomes.Depots(BiomeId.Garden));
        Assert.Equal(3, ZweiAmSteuer.Core.Audio.MusicCatalog.ForBiome((int)BiomeId.Garden).Biome);
        Assert.True(Biomes.IsWater(BiomeId.Garden, GardenLayout.PondCenter));
        Assert.False(Biomes.IsWater(BiomeId.Garden, Vector2.Zero));
    }

    [Fact]
    public void Kleingarten_oeffnet_nach_acht_Lieferstopps()
    {
        var p = new MetaProfile();
        Assert.False(p.IsBiomeUnlocked(BiomeId.Garden));
        Assert.Equal(8, MetaProfile.StopsToUnlock(BiomeId.Garden));
        for (int i = 0; i < 4; i++) p.BookRun(new RunSummary(false, 10, 2, false, true, 100, 'D', TruckTrophy.None, 300f));
        Assert.True(p.IsBiomeUnlocked(BiomeId.Garden));
        Assert.Equal(BiomeId.Garden, p.NextUnlockedBiome(BiomeId.Camping));
        Assert.Equal(BiomeId.Beach, p.NextUnlockedBiome(BiomeId.Garden));
    }

    [Fact]
    public void Wege_kreuzen_am_Start_und_laufen_im_Ring()
    {
        Assert.True(GardenLayout.OnPath(Vector2.Zero));
        Assert.True(GardenLayout.OnPath(new Vector2(GardenLayout.Ring, 40f)));
        Assert.True(GardenLayout.OnPath(new Vector2(-90f, -GardenLayout.Ring)));
        Assert.True(GardenLayout.OnPath(new Vector2(GardenLayout.GardenPath, -90f)));
        Assert.False(GardenLayout.OnPath(new Vector2(30f, 90f)));
        Assert.True(GardenLayout.InOrchard(new Vector2(140f, 0f)));
        Assert.False(GardenLayout.InOrchard(new Vector2(100f, 100f)));
        Assert.Equal(GardenLayout.Quarter.OldColony, GardenLayout.QuarterOf(new Vector2(-50f, -50f)));
        Assert.Equal(GardenLayout.Quarter.Vegetables, GardenLayout.QuarterOf(new Vector2(50f, -50f)));
        Assert.Equal(GardenLayout.Quarter.Arbours, GardenLayout.QuarterOf(new Vector2(-50f, 50f)));
        Assert.Equal(GardenLayout.Quarter.Club, GardenLayout.QuarterOf(new Vector2(50f, 50f)));
        // Der Teich liegt nicht auf einem Weg.
        for (float x = -150f; x <= 150f; x += 2f)
            for (float z = -150f; z <= 150f; z += 2f)
            {
                var p = new Vector2(x, z);
                if (GardenLayout.OnPath(p)) Assert.False(GardenLayout.InPond(p), p.ToString());
            }
    }

    [Fact]
    public void Bloecke_haben_feste_Sonderflaechen()
    {
        var blocks = GardenLayout.Blocks();
        Assert.Equal(16, blocks.Count);
        Assert.Single(blocks, b => b.Kind == GardenLayout.BlockKind.Clubhouse);
        Assert.Single(blocks, b => b.Kind == GardenLayout.BlockKind.Festival);
        Assert.Single(blocks, b => b.Kind == GardenLayout.BlockKind.Playground);
        Assert.Single(blocks, b => b.Kind == GardenLayout.BlockKind.Pond);
        Assert.All(blocks, b => Assert.False(GardenLayout.OnPath(b.Area.Center), b.ToString()));
    }

    [Fact]
    public void Parzellen_liegen_frei_und_haben_ein_Tor()
    {
        var parcels = GardenLayout.Parcels();
        Assert.InRange(parcels.Count, 30, 60);
        foreach (GardenLayout.Quarter q in System.Enum.GetValues<GardenLayout.Quarter>())
            Assert.True(parcels.Count(p => p.Quarter == q) >= 3, q.ToString());
        foreach (var pc in parcels)
        {
            Assert.False(GardenLayout.OnPath(pc.Area.Center, pc.Area.Half.X * 0.5f), pc.ToString());
            Assert.False(GardenLayout.IsReserved(pc.Area.Center), pc.ToString());
            Assert.False(GardenLayout.AtPond(pc.Area.Center), pc.ToString());
            Assert.InRange(pc.Area.Half.X, 8f, 15f);
            Assert.InRange(pc.Area.Half.Y, 8f, 15f);
            // Tor liegt auf dem Rand der Parzelle, und kein Wandstück versperrt es.
            Assert.True(pc.Area.Contains(pc.Gate, 0.01f) && !pc.Area.Contains(pc.Gate, -0.5f), pc.ToString());
            Assert.DoesNotContain(GardenLayout.Walls(), w => DistanceToWall(w, pc.Gate) < GardenLayout.GateWidth / 2f - 0.6f);
        }
        for (int i = 0; i < parcels.Count; i++)
            for (int j = i + 1; j < parcels.Count; j++)
                Assert.False(parcels[i].Area.Contains(parcels[j].Area.Center), $"{parcels[i]} / {parcels[j]}");
    }

    [Fact]
    public void Alte_Kolonie_ist_ein_Heckenlabyrinth_Gemuese_ist_offen()
    {
        var walls = GardenLayout.Walls();
        float Len(GardenLayout.Quarter q, GardenLayout.WallKind k) =>
            walls.Where(w => w.Kind == k && GardenLayout.QuarterOf((w.A + w.B) / 2f) == q).Sum(w => w.Length);
        Assert.True(Len(GardenLayout.Quarter.OldColony, GardenLayout.WallKind.Hedge) > 400f);
        Assert.Equal(0f, Len(GardenLayout.Quarter.OldColony, GardenLayout.WallKind.Fence));
        Assert.Equal(0f, Len(GardenLayout.Quarter.Vegetables, GardenLayout.WallKind.Hedge));
        Assert.True(Len(GardenLayout.Quarter.Vegetables, GardenLayout.WallKind.Fence) > 100f);
        Assert.True(Len(GardenLayout.Quarter.Arbours, GardenLayout.WallKind.Fence) > 20f);
        // Wände stehen nie auf einem Weg oder im Startbereich.
        foreach (var w in walls)
        {
            Assert.True(w.Length > 0.4f);
            for (float t = 0f; t <= 1f; t += 0.1f)
            {
                var p = Vector2.Lerp(w.A, w.B, t);
                Assert.False(GardenLayout.OnPath(p), w.ToString());
                Assert.False(GardenLayout.IsReserved(p), w.ToString());
            }
        }
        // Prop-Budget: Wandstücke à höchstens 5 m.
        int segments = walls.Sum(w => (int)System.MathF.Ceiling(w.Length / GardenLayout.WallSegment - 0.01f));
        Assert.InRange(segments, 200, 650);
    }

    [Fact]
    public void Beete_bremsen_Wege_nicht()
    {
        var beds = GardenLayout.Beds();
        Assert.True(beds.Count > GardenLayout.Parcels().Count);
        Assert.All(beds, b => Assert.True(GardenLayout.InParcel(b.Center), b.ToString()));
        var bed = beds[0].Center;
        Assert.Equal(GardenLayout.SoilSpeedFactor, GardenLayout.GroundSpeed(bed));
        Assert.Equal(1f, GardenLayout.GroundSpeed(Vector2.Zero));
        Assert.Equal(GardenLayout.LawnSpeedFactor, GardenLayout.GroundSpeed(new Vector2(140f, 140f) - new Vector2(5f, 9f)));
    }

    [Fact]
    public void Lagerplaetze_und_Abwuerfe_im_Kleingarten_liegen_frei()
    {
        foreach (var d in GardenLayout.Depots)
        {
            Assert.False(GardenLayout.IsReserved(d.Pos), d.ToString());
            Assert.False(GardenLayout.AtPond(d.Pos), d.ToString());
            Assert.False(GardenLayout.OnPath(d.Pos, 1f), d.ToString());
            Assert.False(GardenLayout.InParcel(d.Pos, 2f), d.ToString());
            foreach (var (pos, r) in GardenLayout.Landmarks()) Assert.True(Vector2.Distance(pos, d.Pos) > r, $"{d} / {pos}");
        }
        Assert.True(GardenLayout.Depots.Where(d => d.Kind == DepotKind.Fertilizer).Sum(d => d.Count) >= 25);
        foreach (var h in GardenLayout.Hydrants)
        {
            Assert.False(GardenLayout.OnPath(h), h.ToString());
            Assert.False(GardenLayout.InParcel(h), h.ToString());
            Assert.False(GardenLayout.IsReserved(h), h.ToString());
        }
        Assert.False(GardenLayout.FreeForDrop(GardenLayout.PondCenter));
        Assert.False(GardenLayout.FreeForDrop(GardenLayout.Parcels()[0].Area.Center));
        Assert.True(GardenLayout.FreeForDrop(new Vector2(140f, 110f)));

        var supply = new SupplyDrops();
        var rng = new DeterministicRandom(4);
        var drops = new System.Collections.Generic.List<SupplyDrop>();
        for (int i = 0; i < 60 * 600; i++)
            if (supply.Tick(Dt, new Vector2(60f, 90f), 175f, rng, p => Biomes.FreeForDrop(BiomeId.Garden, p), BiomeId.Garden) is { } d) drops.Add(d);
        Assert.True(drops.Count >= 10);
        Assert.All(drops, d =>
        {
            Assert.True(GardenLayout.FreeForDrop(d.Pos));
            Assert.Contains(d.Kind, new[] { DepotKind.Fertilizer, DepotKind.Barrels, DepotKind.Coolers });
        });
        Assert.Contains(drops, d => d.Kind == DepotKind.Fertilizer);
    }

    [Fact]
    public void Gegnermix_im_Kleingarten_ist_eigen_und_voller()
    {
        var beach = Enumerable.Range(1, 3000).Select(n => CombatWorld.PlannedType(n, 600f, BiomeId.Beach, out _)).ToList();
        var garden = Enumerable.Range(1, 3000).Select(n => CombatWorld.PlannedType(n, 600f, BiomeId.Garden, out _)).ToList();
        Assert.DoesNotContain(EnemyArchetype.Crab, garden);
        Assert.DoesNotContain(EnemyArchetype.Lifeguard, garden);
        Assert.DoesNotContain(EnemyArchetype.Jelly, garden);
        Assert.True(garden.Count(t => t == EnemyArchetype.Mole) > beach.Count(t => t == EnemyArchetype.Mole));
        Assert.True(garden.Count(t => t == EnemyArchetype.Bucket) > beach.Count(t => t == EnemyArchetype.Bucket));
        Assert.True(garden.Count(t => t == EnemyArchetype.Gnome) > garden.Count / 2);
        Assert.True(CombatWorld.CrowdFactor(BiomeId.Garden) > 1f);
        Assert.Equal(1f, CombatWorld.CrowdFactor(BiomeId.Beach));
        var a = new CombatWorld(1) { Biome = BiomeId.Beach };
        var g = new CombatWorld(1) { Biome = BiomeId.Garden };
        a.Tick(Far, Vector2.Zero, false, 200f);
        g.Tick(Far, Vector2.Zero, false, 200f);
        Assert.True(g.TargetEnemyCount > a.TargetEnemyCount);
    }

    [Fact]
    public void Zwergen_statue_zerspringt_in_Splitter()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        for (int k = 0; k < 4; k++) w.Enemies.Spawn(new Vector2(30f + k, 30f));
        w.Enemies.Spawn(new Vector2(60f, 30f));
        w.Enemies.RebuildGrid();
        int hit = w.GnomeShrapnel(new Vector2(31.5f, 30f));
        Assert.Equal(4, hit);
        Assert.True(w.Enemies[0].Hp <= 0f);
        Assert.True(w.Enemies[4].Hp > 0f);
        Assert.Contains(w.Blasts, b => b.Kind == BlastKind.Shatter);
    }

    [Fact]
    public void Duenger_wolke_schmilzt_Eimer_und_Krabben_panzer()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.Enemies.Spawn(new Vector2(30f, 30f), EnemyArchetype.Bucket);
        w.Enemies.Spawn(new Vector2(31f, 30f), EnemyArchetype.Crab);
        Assert.True(w.Enemies[0].Armor > 0f);
        w.AcidCloud(new Vector2(30.5f, 30f));
        w.Tick(Far, Vector2.Zero, false, Dt);
        Assert.Equal(0f, w.Enemies[0].Armor);
        int crab = w.Enemies[0].Type == EnemyArchetype.Crab ? 0 : 1;
        Assert.True(w.Enemies[crab].CorrodeTimer > 0f);
        // Von vorn schützt der Panzer nicht mehr.
        var crabEnemy = w.Enemies[crab];
        Assert.False(EnemyField.HitsArmor(crabEnemy, crabEnemy.Pos + crabEnemy.Forward * 3f));
        crabEnemy.CorrodeTimer = 0f;
        Assert.True(EnemyField.HitsArmor(crabEnemy, crabEnemy.Pos + crabEnemy.Forward * 3f));
        // Geworfen: Düngersack gibt die Wolke am Aufschlag.
        var w2 = new CombatWorld { SpawningEnabled = false };
        w2.ThrowImpact(ThrowableKind.Fertilizer, new Vector2(10f, 10f), Vector2.UnitX);
        Assert.True(w2.Hazards.Contains(new Vector2(10f, 10f), HazardKind.Acid));
        // Läuft nach AcidLife ab.
        for (int i = 0; i < (int)((CombatWorld.AcidLife + 0.5f) / Dt); i++) w2.Tick(Far, Vector2.Zero, false, Dt);
        Assert.False(w2.Hazards.Contains(new Vector2(10f, 10f), HazardKind.Acid));
    }

    [Fact]
    public void Fontaene_holt_Moewen_vom_Himmel_und_macht_Zwerge_langsam()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.Enemies.Spawn(new Vector2(30f, 30f), EnemyArchetype.Gull);
        w.Enemies.Spawn(new Vector2(31f, 31f), EnemyArchetype.Gnome);
        w.Spray(new Vector2(30f, 30f), hydrant: true);
        Assert.True(w.Hazards.Contains(new Vector2(30f + CombatWorld.HydrantRadius - 0.5f, 30f), HazardKind.Spray));
        bool slowed = false;
        for (int i = 0; i < 60; i++)
        {
            w.Tick(Far, Vector2.Zero, false, Dt);
            foreach (var e in w.Enemies.Items) if (e.Type == EnemyArchetype.Gnome && e.SlowTimer > 0f) slowed = true;
        }
        Assert.DoesNotContain(w.Enemies.Items.ToArray(), e => e.Type == EnemyArchetype.Gull);
        Assert.Equal(1, w.Hazards.SprayDowned);
        Assert.True(slowed);
        var small = new CombatWorld { SpawningEnabled = false };
        small.Spray(Vector2.Zero, hydrant: false);
        Assert.False(small.Hazards.Contains(new Vector2(CombatWorld.SprinklerRadius + 0.5f, 0f), HazardKind.Spray));
    }

    private static float DistanceToWall(GardenLayout.Wall w, Vector2 p)
    {
        var ab = w.B - w.A;
        float t = System.Math.Clamp(Vector2.Dot(p - w.A, ab) / ab.LengthSquared(), 0f, 1f);
        return Vector2.Distance(p, w.A + ab * t);
    }
}
