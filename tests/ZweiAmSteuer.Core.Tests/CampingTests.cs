using System.Linq;
using System.Numerics;
using ZweiAmSteuer.Core.Audio;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.World;
using Xunit;

namespace ZweiAmSteuer.Core.Tests;

public class CampingTests
{
    private const float Dt = 1f / 60f;

    [Fact]
    public void Biome_wechseln_im_Kreis_und_lesen_sich_robust()
    {
        Assert.Equal(BiomeId.Camping, Biomes.Next(BiomeId.Beach));
        Assert.Equal(BiomeId.Garden, Biomes.Next(BiomeId.Camping));
        Assert.Equal(BiomeId.Harbour, Biomes.Next(BiomeId.Garden));
        Assert.Equal(BiomeId.Volcano, Biomes.Next(BiomeId.Harbour));
        Assert.Equal(BiomeId.Beach, Biomes.Next(BiomeId.Volcano));
        Assert.Equal(BiomeId.Camping, Biomes.Parse("Campingplatz"));
        Assert.Equal(BiomeId.Camping, Biomes.Parse("camping"));
        Assert.Equal(BiomeId.Beach, Biomes.Parse("strand"));
        Assert.Equal(BiomeId.Beach, Biomes.Parse(null));
        Assert.Equal(BiomeId.Beach, Biomes.FromByte(99));
        Assert.Equal(BiomeId.Camping, Biomes.FromByte(2));
        Assert.Equal("BIOME_CAMPING", Biomes.NameKey(BiomeId.Camping));
        Assert.Equal("BIOME_BEACH", Biomes.NameKey(BiomeId.Beach));
    }

    [Fact]
    public void Gassen_lassen_den_Start_frei_und_enden_am_See()
    {
        var lanes = CampingLayout.LaneCenters;
        Assert.Contains(0f, lanes);
        Assert.Equal(lanes.Count, lanes.Distinct().Count());
        Assert.All(lanes, c => Assert.True(System.MathF.Abs(c) <= CampingLayout.Inner));
        Assert.True(CampingLayout.OnLane(Vector2.Zero));
        Assert.True(CampingLayout.OnLane(new Vector2(50f + 3f, 77f)));
        Assert.True(CampingLayout.OnLane(new Vector2(-120f, 7f))); // Hauptstraße 16 m breit
        Assert.False(CampingLayout.OnLane(new Vector2(25f, 25f)));
        // Die südlichen Quergassen enden am Uferweg, die nördlichen laufen bis an die Ostkante.
        Assert.False(CampingLayout.OnLane(new Vector2(130f, 50f)));
        Assert.True(CampingLayout.OnLane(new Vector2(130f, -50f)));
        // Keine Gasse führt durch den See.
        for (float x = -150f; x <= 150f; x += 2f)
            for (float z = -150f; z <= 150f; z += 2f)
            {
                var p = new Vector2(x, z);
                if (CampingLayout.OnLane(p)) Assert.False(CampingLayout.InLake(p), p.ToString());
            }
    }

    [Fact]
    public void Badesee_Steg_und_Wald_liegen_wo_sie_sollen()
    {
        Assert.True(CampingLayout.InLake(CampingLayout.LakeCenter));
        Assert.False(CampingLayout.InLake(Vector2.Zero));
        Assert.True(CampingLayout.AtLake(CampingLayout.LakeCenter - new Vector2(CampingLayout.LakeRadius.X + 4f, 0f)));
        var jetty = new Vector2(CampingLayout.JettyStartX + 10f, CampingLayout.JettyZ);
        Assert.True(CampingLayout.OnJetty(jetty));
        Assert.False(CampingLayout.InLake(jetty));
        Assert.True(CampingLayout.InForest(new Vector2(-140f, 0f)));
        Assert.False(CampingLayout.InForest(Vector2.Zero));
        Assert.Equal(CampingLayout.Quarter.Seasonal, CampingLayout.QuarterOf(new Vector2(-60f, -60f)));
        Assert.Equal(CampingLayout.Quarter.TentMeadow, CampingLayout.QuarterOf(new Vector2(60f, -60f)));
        Assert.Equal(CampingLayout.Quarter.BurntCorner, CampingLayout.QuarterOf(new Vector2(-60f, 60f)));
        Assert.Equal(CampingLayout.Quarter.Family, CampingLayout.QuarterOf(new Vector2(60f, 60f)));
    }

    [Fact]
    public void Stellplatz_gruppen_lassen_Rasen_und_Gassen_frei()
    {
        var groups = CampingLayout.GroupCenters();
        Assert.InRange(groups.Count, 30, 90);
        Assert.All(groups, c =>
        {
            Assert.False(CampingLayout.OnLane(c, CampingLayout.GroupRadius));
            Assert.False(CampingLayout.IsReserved(c));
            Assert.False(CampingLayout.AtLake(c));
            Assert.False(CampingLayout.InForest(c));
        });
        for (int i = 0; i < groups.Count; i++)
            for (int j = i + 1; j < groups.Count; j++)
                Assert.True(Vector2.Distance(groups[i], groups[j]) > 2f * CampingLayout.GroupRadius, $"{groups[i]} / {groups[j]}");
        // Jedes Viertel hat seine Gruppen.
        foreach (CampingLayout.Quarter q in System.Enum.GetValues<CampingLayout.Quarter>())
            Assert.True(groups.Count(g => CampingLayout.QuarterOf(g) == q) >= 5, q.ToString());
    }

    [Fact]
    public void Lagerplaetze_am_Campingplatz_liegen_frei()
    {
        foreach (var d in CampingLayout.Depots)
        {
            Assert.False(CampingLayout.IsReserved(d.Pos), d.ToString());
            Assert.False(CampingLayout.InLake(d.Pos), d.ToString());
            Assert.False(CampingLayout.OnLane(d.Pos), d.ToString());
            Assert.False(CampingLayout.InForest(d.Pos), d.ToString());
        }
        Assert.True(CampingLayout.Depots.Where(d => d.Kind is DepotKind.Propane or DepotKind.Barrels).Sum(d => d.Count) >= 30);
        Assert.DoesNotContain(CampingLayout.Depots, d => d.Kind == DepotKind.Sunscreen);
        foreach (var (pos, _) in CampingLayout.Landmarks())
        {
            Assert.False(CampingLayout.OnLane(pos), pos.ToString());
            Assert.False(CampingLayout.IsReserved(pos), pos.ToString());
        }
        // Abwürfe: nie im See, im Wald oder in einer Gruppe.
        Assert.False(CampingLayout.FreeForDrop(CampingLayout.LakeCenter));
        Assert.False(CampingLayout.FreeForDrop(new Vector2(-145f, 10f)));
        Assert.False(CampingLayout.FreeForDrop(CampingLayout.GroupCenters()[0]));
        Assert.True(CampingLayout.FreeForDrop(new Vector2(-50f, 75f)));
    }

    [Fact]
    public void Nachschub_am_Campingplatz_faellt_auf_freien_Rasen()
    {
        var supply = new SupplyDrops();
        var rng = new DeterministicRandom(9);
        var drops = new System.Collections.Generic.List<SupplyDrop>();
        for (int i = 0; i < 60 * 600; i++)
            if (supply.Tick(1f / 60f, new Vector2(20f, 60f), 175f, rng, CampingLayout.FreeForDrop, camping: true) is { } d) drops.Add(d);
        Assert.True(drops.Count >= 10);
        Assert.All(drops, d =>
        {
            Assert.True(CampingLayout.FreeForDrop(d.Pos));
            Assert.Contains(d.Kind, new[] { DepotKind.Propane, DepotKind.Coolers });
        });
        var refill = new DepotRefill(CampingLayout.Depots);
        int got = -1;
        for (int i = 0; i < 60 * 50 && got < 0; i++) got = refill.Tick(1f / 60f, k => k == 3 ? 0 : CampingLayout.Depots[k].Count);
        Assert.Equal(3, got);
    }

    [Fact]
    public void Gegnermix_am_Campingplatz_ist_eigen()
    {
        var beach = Enumerable.Range(1, 3000).Select(n => CombatWorld.PlannedType(n, 600f, BiomeId.Beach, out _)).ToList();
        var camp = Enumerable.Range(1, 3000).Select(n => CombatWorld.PlannedType(n, 600f, BiomeId.Camping, out _)).ToList();
        Assert.DoesNotContain(EnemyArchetype.Crab, camp);
        Assert.DoesNotContain(EnemyArchetype.Lifeguard, camp);
        Assert.Contains(EnemyArchetype.Crab, beach);
        Assert.True(camp.Count(t => t == EnemyArchetype.Kamikaze) > beach.Count(t => t == EnemyArchetype.Kamikaze));
        Assert.True(camp.Count(t => t == EnemyArchetype.Mole) > beach.Count(t => t == EnemyArchetype.Mole));
        Assert.True(camp.Count(t => t == EnemyArchetype.Gnome) > camp.Count / 2);
        // Böller-Zwerge kommen schon nach 75 s, am Strand erst nach 120 s.
        Assert.Contains(EnemyArchetype.Kamikaze, Enumerable.Range(1, 500).Select(n => CombatWorld.PlannedType(n, 80f, BiomeId.Camping, out _)));
        Assert.DoesNotContain(EnemyArchetype.Kamikaze, Enumerable.Range(1, 500).Select(n => CombatWorld.PlannedType(n, 80f, BiomeId.Beach, out _)));
        Assert.Same(CombatWorld.SpawnPlan, CombatWorld.SpawnPlanFor(BiomeId.Beach));
    }

    [Fact]
    public void Runde_am_Campingplatz_spawnt_den_eigenen_Mix()
    {
        var w = new CombatWorld(5) { GodMode = true, Biome = BiomeId.Camping };
        var seen = new System.Collections.Generic.HashSet<EnemyArchetype>();
        var pos = Vector2.Zero;
        for (int i = 0; i < 60 * 300; i++)
        {
            if (i % 30 == 0) foreach (var e in w.Enemies.Items) seen.Add(e.Type);
            float a = i * 0.004f;
            var vel = new Vector2(System.MathF.Cos(a), System.MathF.Sin(a)) * 10f;
            pos += vel * Dt;
            if (i % 120 == 0) for (int k = 0; k < w.Enemies.Count; k += 3) w.Enemies.Damage(k, 500f);
            w.FlushDeaths();
            w.Tick(new VehicleSnapshot(pos, System.MathF.Atan2(-vel.X, -vel.Y), vel, 2.2f, false, false, false, 0.5f), pos + vel, true, Dt);
        }
        Assert.Contains(EnemyArchetype.Kamikaze, seen);
        Assert.Contains(EnemyArchetype.Mole, seen);
        Assert.DoesNotContain(EnemyArchetype.Crab, seen);
        Assert.DoesNotContain(EnemyArchetype.Lifeguard, seen);
    }

    [Fact]
    public void Stinkwolke_betaeubt_Gegner_und_brennt_nicht()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.Enemies.Spawn(new Vector2(30f, 30f));
        w.StinkCloud(new Vector2(30f, 31f));
        var far = new VehicleSnapshot(new Vector2(-50f, -50f), 0f, Vector2.Zero, 2.2f, false, false, false, 1f);
        w.Tick(far, Vector2.Zero, false, Dt);
        Assert.True(w.Enemies[0].StunTimer > 0f);
        Assert.True(w.Hazards.Contains(new Vector2(30f, 31f), HazardKind.Stink));
        // Läuft nach StinkLife ab.
        for (int i = 0; i < (int)((CombatWorld.StinkLife + 0.5f) / Dt); i++) w.Tick(far, Vector2.Zero, false, Dt);
        Assert.False(w.Hazards.Contains(new Vector2(30f, 31f), HazardKind.Stink));
    }

    [Fact]
    public void Welcome_traegt_das_Biom()
    {
        var wr = new ByteWriter(64);
        Protocol.WriteWelcome(wr, 1234u, (byte)BiomeId.Camping);
        var r = new ByteReader(wr.Written);
        Assert.Equal((byte)NetMessage.Welcome, r.Byte());
        Assert.Equal(Protocol.Version, r.UShort());
        var (seed, biome, _, _, _, _, _) = Protocol.ReadWelcome(ref r);
        Assert.Equal(1234u, seed);
        Assert.Equal((byte)BiomeId.Camping, biome);
    }

    [Fact]
    public void Musik_hat_einen_Campingplatz_Rahmen()
    {
        var set = MusicCatalog.ForBiome((int)BiomeId.Camping);
        Assert.Equal("b2_camping_stufe1", MusicCatalog.Track(MusicCue.Stage1, set)!.Id);
    }
}
