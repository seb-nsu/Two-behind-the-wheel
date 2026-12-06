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

/// <summary>Nachschub-Abwürfe während der Runde (06.12.2026).</summary>
public class SupplyDropTests
{
    private static System.Collections.Generic.List<SupplyDrop> Run(float seconds, System.Func<Vector2, bool> free, bool camping = false)
    {
        var s = new SupplyDrops();
        var rng = new ZweiAmSteuer.Core.Combat.DeterministicRandom(7);
        var list = new System.Collections.Generic.List<SupplyDrop>();
        for (float t = 0; t < seconds; t += 0.5f)
            if (s.Tick(0.5f, new Vector2(10f, 60f), 175f, rng, free, camping) is { } d) list.Add(d);
        return list;
    }

    [Fact]
    public void Abwuerfe_kommen_regelmaessig_aber_nicht_am_Wagen()
    {
        var drops = Run(300f, BeachLayout.FreeForDrop);
        Assert.InRange(drops.Count, 8, 14);
        Assert.All(drops, d =>
        {
            float dist = Vector2.Distance(d.Pos, new Vector2(10f, 60f));
            Assert.InRange(dist, SupplyDrops.MinDistance - 0.01f, SupplyDrops.MaxDistance + 0.01f);
            Assert.True(BeachLayout.FreeBeach(d.Pos));
            Assert.InRange(d.Count, 2, 3);
        });
        Assert.Contains(drops, d => d.Kind == DepotKind.Barrels);
        Assert.Contains(drops, d => d.Kind != DepotKind.Barrels);
    }

    [Fact]
    public void Erster_Abwurf_nach_der_Anlaufzeit()
    {
        var s = new SupplyDrops();
        var rng = new ZweiAmSteuer.Core.Combat.DeterministicRandom(1);
        Assert.Null(s.Tick(SupplyDrops.FirstDelay - 1f, Vector2.Zero, 175f, rng, _ => true));
        Assert.NotNull(s.Tick(1.1f, Vector2.Zero, 175f, rng, _ => true));
        Assert.True(s.MarkerVisible);
        s.Tick(SupplyDrops.MarkerTime, Vector2.Zero, 175f, rng, _ => false);
        Assert.False(s.MarkerVisible);
    }

    [Fact]
    public void Campingplatz_wirft_Gasflaschen_statt_Strandsachen()
    {
        var drops = Run(400f, _ => true, camping: true);
        Assert.All(drops, d => Assert.True(d.Kind is DepotKind.Propane or DepotKind.Coolers));
        Assert.Contains(drops, d => d.Kind == DepotKind.Propane);
    }

    [Fact]
    public void Kein_Platz_kein_Abwurf()
    {
        Assert.Empty(Run(200f, _ => false));
    }
}

public class DepotRefillTests
{
    [Fact]
    public void Leeres_Lager_fuellt_sich_langsam_wieder()
    {
        var depots = new[] { new Depot(Vector2.Zero, DepotKind.Barrels, 4), new Depot(new Vector2(50f, 0f), DepotKind.Coolers, 3) };
        var refill = new DepotRefill(depots);
        int[] present = { 0, 3 };
        int got = 0;
        for (float t = 0; t < DepotRefill.RefillTime * 4.5f; t += 0.5f)
        {
            int i = refill.Tick(0.5f, k => present[k]);
            if (i >= 0) { present[i]++; got++; Assert.Equal(0, i); }
        }
        Assert.Equal(4, present[0]);
        Assert.Equal(4, got);
        // Voll: kein weiterer Nachschub.
        for (float t = 0; t < DepotRefill.RefillTime * 2f; t += 0.5f) Assert.Equal(-1, refill.Tick(0.5f, k => present[k]));
    }

    [Fact]
    public void Nachschub_braucht_die_volle_Wartezeit()
    {
        var refill = new DepotRefill(new[] { new Depot(Vector2.Zero, DepotKind.Barrels, 4) });
        Assert.Equal(-1, refill.Tick(DepotRefill.RefillTime - 1f, _ => 3));
        Assert.Equal(0, refill.Tick(1.1f, _ => 3));
    }
}
