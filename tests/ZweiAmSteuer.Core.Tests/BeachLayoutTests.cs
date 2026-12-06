using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Ordnung auf dem Sand (06.12.2026): Strandlager, freie Fahrbahnen, feste Lagerplätze.</summary>
public class BeachLayoutTests
{
    [Fact]
    public void Strandlager_stehen_nicht_auf_Fahrbahnen_und_nicht_am_Start()
    {
        var camps = BeachLayout.CampCenters();
        Assert.InRange(camps.Count, 25, 60);
        Assert.All(camps, c =>
        {
            Assert.False(BeachLayout.OnDriveLane(c, BeachLayout.CampRadius));
            Assert.False(BeachLayout.IsReserved(c));
        });
    }

    [Fact]
    public void Strandlager_halten_Abstand_zueinander()
    {
        var camps = BeachLayout.CampCenters();
        for (int i = 0; i < camps.Count; i++)
            for (int j = i + 1; j < camps.Count; j++)
                Assert.True(Vector2.Distance(camps[i], camps[j]) > 2f * BeachLayout.CampRadius, $"{camps[i]} / {camps[j]}");
    }

    [Fact]
    public void Lagerplaetze_liegen_frei_und_neben_der_Fahrbahn()
    {
        foreach (var d in BeachLayout.Depots)
        {
            Assert.False(BeachLayout.IsReserved(d.Pos), d.ToString());
            Assert.False(BeachLayout.IsInWater(d.Pos), d.ToString());
            Assert.False(BeachLayout.OnDriveLane(d.Pos), d.ToString());
        }
        Assert.True(BeachLayout.Depots.Where(d => d.Kind == DepotKind.Barrels).Sum(d => d.Count) >= 30);
        foreach (var k in BeachLayout.Kiosks) Assert.False(BeachLayout.OnDriveLane(k), k.ToString());
        foreach (var p in BeachLayout.Pavilions) Assert.False(BeachLayout.OnDriveLane(p), p.ToString());
    }

    [Fact]
    public void Fahrbahnen_liegen_nur_auf_dem_Sand()
    {
        Assert.True(BeachLayout.OnDriveLane(new Vector2(-70f, 40f)));
        Assert.True(BeachLayout.OnDriveLane(new Vector2(50f, 75f)));
        Assert.False(BeachLayout.OnDriveLane(new Vector2(-70f, 40f) with { X = -125f }));
        Assert.False(BeachLayout.OnDriveLane(new Vector2(140f, 10f)));
    }
}
