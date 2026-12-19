using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Greif-Poller, Strand-Start und Garten-Wahrzeichen (Gutachten 18.12.2026, Punkte 21, 25, 26).</summary>
public class WahrzeichenTests
{
    public static TheoryData<BiomeId> AlleBiome() => new() { BiomeId.Beach, BiomeId.Camping, BiomeId.Garden, BiomeId.Harbour, BiomeId.Volcano };

    /// <summary>Fahrbahn des Bioms (mit Rand).</summary>
    private static bool OnRoad(BiomeId b, Vector2 p, float margin) => b switch
    {
        BiomeId.Camping => CampingLayout.OnLane(p, margin),
        BiomeId.Garden => GardenLayout.OnPath(p, margin),
        BiomeId.Harbour => HarbourLayout.OnRoad(p, margin),
        BiomeId.Volcano => VolcanoLayout.OnPath(p, margin),
        _ => BeachLayout.OnDriveLane(p, margin),
    };

    [Theory]
    [MemberData(nameof(AlleBiome))]
    public void Greif_Poller_stehen_neben_dem_Weg_nicht_darauf(BiomeId b)
    {
        var posts = HookPosts.For(b);
        Assert.Equal(3, posts.Count);
        foreach (var p in posts)
        {
            Assert.False(OnRoad(b, p, 1f), $"{b} {p} steht auf der Fahrbahn");
            Assert.True(OnRoad(b, p, 4f), $"{b} {p} ist zu weit vom Weg");
            Assert.False(Biomes.IsWater(b, p), $"{b} {p} steht im Wasser oder in der Lava");
            Assert.False(BeachLayout.IsReserved(p), $"{b} {p} steht am Start oder im Testparcours");
            Assert.True(System.MathF.Max(System.MathF.Abs(p.X), System.MathF.Abs(p.Y)) < 150f, $"{b} {p} zu nah an der Katapult-Kante");
        }
    }

    [Theory]
    [MemberData(nameof(AlleBiome))]
    public void Greif_Poller_halten_Abstand_zu_Lagern_und_untereinander(BiomeId b)
    {
        var posts = HookPosts.For(b);
        foreach (var p in posts)
        {
            foreach (var d in Biomes.Depots(b))
                Assert.True(Vector2.Distance(p, d.Pos) > HookPosts.ClearRadius + 4f, $"{b} {p} zu nah am Lager {d.Pos}");
            Assert.True(HookPosts.InClearing(b, p));
            Assert.False(Biomes.FreeForDrop(b, p), "Abwürfe landen nicht auf dem Poller");
        }
        for (int i = 0; i < posts.Count; i++)
            for (int j = i + 1; j < posts.Count; j++)
                Assert.True(Vector2.Distance(posts[i], posts[j]) > 60f, "Poller verteilen sich über die Karte");
    }

    [Fact]
    public void Garten_Poller_stehen_nicht_in_Parzellen_oder_an_Hydranten()
    {
        foreach (var p in HookPosts.For(BiomeId.Garden))
        {
            Assert.False(GardenLayout.InParcel(p, HookPosts.ClearRadius));
            Assert.All(GardenLayout.Hydrants, h => Assert.True(Vector2.Distance(p, h) > HookPosts.ClearRadius + 1f));
        }
    }

    [Fact]
    public void Strand_startet_an_der_Wasserkante_mit_freier_Bucht()
    {
        var s = Biomes.ArenaStart(BiomeId.Beach);
        Assert.False(BeachLayout.IsInWater(s));
        Assert.InRange(BeachLayout.WaterStartX - s.X, 2f, 15f); // Meer im ersten Bild
        Assert.All(BeachLayout.CampCenters(), c => Assert.True(Vector2.Distance(c, s) >= BeachLayout.StartBayRadius));
        Assert.False(BeachLayout.FreeForDrop(s));
        Assert.True(Vector2.Distance(s, BeachLayout.LifeguardStation) < 40f, "Rettungsstation voraus");
        // Die anderen Biome starten weiter in der Mitte.
        Assert.Equal(Vector2.Zero, Biomes.ArenaStart(BiomeId.Garden));
        Assert.Equal(Vector2.Zero, Biomes.ArenaStart(BiomeId.Harbour));
    }

    [Fact]
    public void Garten_hat_drei_Wahrzeichen_in_drei_Vierteln()
    {
        var marks = GardenLayout.LandmarkParcels();
        Assert.Equal(3, marks.Count);
        Assert.Equal(3, marks.Select(m => m.Kind).Distinct().Count());
        Assert.Equal(3, marks.Select(m => m.Parcel.Quarter).Distinct().Count());
        Assert.Equal(GardenLayout.Quarter.OldColony, marks.Single(m => m.Kind == GardenLayout.LandmarkKind.GiantGnome).Parcel.Quarter);
        Assert.Equal(GardenLayout.Quarter.Arbours, marks.Single(m => m.Kind == GardenLayout.LandmarkKind.GardenParty).Parcel.Quarter);
        Assert.Equal(GardenLayout.Quarter.Vegetables, marks.Single(m => m.Kind == GardenLayout.LandmarkKind.Wilderness).Parcel.Quarter);
    }

    [Fact]
    public void Wahrzeichen_Parzellen_haben_keine_Beete()
    {
        foreach (var (_, pc) in GardenLayout.LandmarkParcels())
        {
            Assert.Equal(pc.Area.Center, GardenLayout.Parcels().Single(p => p.Area.Center == pc.Area.Center).Area.Center);
            Assert.DoesNotContain(GardenLayout.Beds(), bed => pc.Area.Contains(bed.Center));
        }
        Assert.Null(GardenLayout.LandmarkOf(GardenLayout.Parcels().First(p => GardenLayout.LandmarkOf(p) == null)));
    }
}
