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
        Assert.Equal(BiomeId.Beach, Biomes.Next(BiomeId.Camping));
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
    public void Gassen_raster_laesst_den_Start_frei()
    {
        var lanes = CampingLayout.LaneCenters;
        Assert.Contains(0f, lanes);
        Assert.Equal(lanes.Count, lanes.Distinct().Count());
        Assert.All(lanes, c => Assert.True(System.MathF.Abs(c) <= CampingLayout.Inner));
        Assert.True(CampingLayout.OnLane(Vector2.Zero));
        Assert.True(CampingLayout.OnLane(new Vector2(CampingLayout.LaneSpacing + 3f, 77f)));
        Assert.True(CampingLayout.OnLane(new Vector2(50f, 7f))); // Hauptstraße 16 m breit
        Assert.False(CampingLayout.OnLane(new Vector2(16f, 16f)));
        var plots = CampingLayout.PlotCenters().ToList();
        Assert.True(plots.Count > 40);
        Assert.All(plots, p => Assert.False(CampingLayout.IsReserved(p)));
        Assert.All(plots, p => Assert.False(CampingLayout.OnLane(p)));
        Assert.Equal(12f, CampingLayout.PlotHalf);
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
        var (seed, biome) = Protocol.ReadWelcome(ref r);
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
