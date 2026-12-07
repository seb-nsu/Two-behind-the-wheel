using Xunit;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Firmenzentrale, erste Stufe (Plan 5.5, 07.12.2026): Konto, Werkstatt, Statistik, Vitrine.</summary>
public class WorkshopTests
{
    [Fact]
    public void Kaufen_kostet_Trinkgeld_und_endet_bei_Stufe_drei()
    {
        var p = new MetaProfile { Tips = 1000 };
        Assert.True(p.TryBuy(WorkshopUpgrade.Bumper));
        Assert.Equal(1000 - MetaProfile.Costs[0], p.Tips);
        Assert.True(p.TryBuy(WorkshopUpgrade.Bumper));
        Assert.True(p.TryBuy(WorkshopUpgrade.Bumper));
        Assert.Equal(MetaProfile.MaxLevel, p.Level(WorkshopUpgrade.Bumper));
        Assert.Null(p.NextCost(WorkshopUpgrade.Bumper));
        int left = p.Tips;
        Assert.False(p.TryBuy(WorkshopUpgrade.Bumper));
        Assert.Equal(left, p.Tips);
    }

    [Fact]
    public void Ohne_genug_Trinkgeld_kein_Kauf()
    {
        var p = new MetaProfile { Tips = MetaProfile.Costs[0] - 1 };
        Assert.False(p.CanBuy(WorkshopUpgrade.Cooler));
        Assert.False(p.TryBuy(WorkshopUpgrade.Cooler));
        Assert.Equal(0, p.Level(WorkshopUpgrade.Cooler));
    }

    [Fact]
    public void Stufen_wirken_auf_die_Rundenwerte()
    {
        var p = new MetaProfile { Tips = 10000 };
        foreach (var u in MetaProfile.All) { p.TryBuy(u); p.TryBuy(u); }
        var stats = new RunStats();
        float hp = stats[StatId.MaxHp], fuel = stats[StatId.FuelConsumption], magnet = stats[StatId.PickupRadius];
        p.Apply(stats);
        Assert.Equal(hp + 2 * MetaProfile.HpPerLevel, stats[StatId.MaxHp], 3);
        Assert.Equal(fuel * (1f - 2 * MetaProfile.FuelSavingPerLevel), stats[StatId.FuelConsumption], 3);
        Assert.Equal(magnet * (1f + 2 * MetaProfile.MagnetPerLevel), stats[StatId.PickupRadius], 3);
        Assert.Equal(2 * MetaProfile.CoolingPerLevel, p.CoolingBonus);
        // Zweimal anwenden stapelt nicht.
        p.Apply(stats);
        Assert.Equal(hp + 2 * MetaProfile.HpPerLevel, stats[StatId.MaxHp], 3);
    }

    [Fact]
    public void Kuehltruhe_verlaengert_das_Kettenfenster()
    {
        var plain = new ShiftScore();
        var cooled = new ShiftScore { WindowBonus = 2f };
        plain.Tick(1f / 60f, new ShiftSignals());
        cooled.Tick(1f / 60f, new ShiftSignals());
        plain.Tick(1f / 60f, new ShiftSignals { Served = 1 });
        cooled.Tick(1f / 60f, new ShiftSignals { Served = 1 });
        Assert.Equal(plain.CoolingMax + 2f, cooled.CoolingMax, 3);
    }

    [Fact]
    public void Runde_buchen_und_speichern()
    {
        var p = new MetaProfile();
        bool best = p.BookRun(new RunSummary(false, 120, 2, true, false, 9000, 'B', TruckTrophy.GiantWaffle, 900f));
        Assert.True(best);
        p.BookRun(new RunSummary(true, 40, 1, false, true, 2000, 'D', TruckTrophy.CrabClaw, 300f));
        Assert.False(p.BookRun(new RunSummary(false, 0, 0, false, true, 100, 'D', TruckTrophy.None, 60f)));
        Assert.Equal(160, p.Tips);
        Assert.Equal(1, p.RunsSolo);
        Assert.Equal(2, p.RunsDuo);
        Assert.Equal(3, p.Stops);
        Assert.Equal(1, p.FinalDeliveries);
        Assert.Equal(2, p.Wrecks);
        Assert.Equal(9000, p.BestDuo);
        Assert.Equal(2000, p.BestSolo);
        Assert.Equal(21, p.Minutes);
        Assert.Equal(2, p.TrophiesEverCount);

        p.TryBuy(WorkshopUpgrade.Magnet);
        var copy = MetaProfile.FromValues(p.ToValues());
        Assert.Equal(p.ToValues(), copy.ToValues());
        Assert.Equal(1, copy.Level(WorkshopUpgrade.Magnet));
    }

    [Fact]
    public void Kaputte_Werte_werden_begrenzt()
    {
        var p = MetaProfile.FromValues(new System.Collections.Generic.Dictionary<string, int> { ["trinkgeld"] = -5, ["stufe_bumper"] = 9 });
        Assert.Equal(0, p.Tips);
        Assert.Equal(MetaProfile.MaxLevel, p.Level(WorkshopUpgrade.Bumper));
    }
}
