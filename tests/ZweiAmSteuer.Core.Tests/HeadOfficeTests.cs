using System.Collections.Generic;
using System.Linq;
using Xunit;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Firmenzentrale, zweite Stufe (Plan 5.5, 07.12.2026): Kartenpool, Sperrliste, Biom-Freischaltung, Duo-Statistik.</summary>
public class HeadOfficeTests
{
    [Fact]
    public void Gesperrte_Karte_kostet_Trinkgeld_und_kommt_dann_in_den_Pool()
    {
        var p = new MetaProfile { Tips = MetaProfile.CardUnlockCost - 1 };
        string id = MetaProfile.LockedAtStart[0];
        Assert.Equal(PoolCardState.Locked, p.CardState(id));
        Assert.Contains(id, p.ExcludedCards());
        Assert.False(p.TryUnlockCard(id));
        p.Tips += 1;
        Assert.True(p.TryUnlockCard(id));
        Assert.Equal(0, p.Tips);
        Assert.Equal(PoolCardState.InPool, p.CardState(id));
        Assert.DoesNotContain(id, p.ExcludedCards());
        Assert.False(p.TryUnlockCard(id));
        Assert.False(p.TryUnlockCard("magnet"));
    }

    [Fact]
    public void Sperrliste_hat_hoechstens_drei_Plaetze_und_laesst_sich_zuruecknehmen()
    {
        var p = new MetaProfile();
        Assert.True(p.ToggleBan("magnet"));
        Assert.True(p.ToggleBan("panzerung"));
        Assert.True(p.ToggleBan("kuehlbox"));
        Assert.False(p.ToggleBan("lautsprecher"));
        Assert.False(p.ToggleBan(MetaProfile.LockedAtStart[0]));
        Assert.Equal(PoolCardState.Banned, p.CardState("magnet"));
        Assert.Contains("magnet", p.ExcludedCards());
        Assert.True(p.ToggleBan("magnet"));
        Assert.Equal(PoolCardState.InPool, p.CardState("magnet"));
        Assert.Equal(2, p.BannedCount);
    }

    [Fact]
    public void Pool_bietet_ausgeschlossene_Karten_nicht_an()
    {
        var cards = new[] { "a", "b", "c", "d", "e" }.Select(id => new CardDefinition { Id = id, MaxStacks = 3 }).ToList();
        cards.Add(new CardDefinition { Id = "s", Kind = CardKind.Special });
        var pool = new CardPool(cards);
        pool.Exclude(new[] { "a", "b", "s", "gibt_es_nicht" });
        Assert.True(pool.IsExcluded(pool.IndexOf("a")));
        var rng = new DeterministicRandom(3);
        for (int round = 0; round < 200; round++)
            foreach (int i in pool.DrawOffer(rng))
                Assert.DoesNotContain(pool[i].Id, new[] { "a", "b", "s" });
        pool.Exclude(new string[0]);
        Assert.True(pool.IsAvailable(pool.IndexOf("a")));
    }

    [Fact]
    public void Evolutions_Kiste_ueberspringt_ausgeschlossene_Bausteine()
    {
        var pool = new CardPool(new[]
        {
            new CardDefinition { Id = "waffe", MaxStacks = 5 },
            new CardDefinition { Id = "modul" },
            new CardDefinition { Id = "evo", Kind = CardKind.Evolution, Requires = new[] { "waffe:5", "modul" } },
        });
        pool.Exclude(new[] { "modul" });
        var offer = pool.EvolutionCrateOffer();
        Assert.Single(offer);
        Assert.Equal("waffe", pool[offer[0]].Id);
    }

    [Fact]
    public void Campingplatz_oeffnet_nach_drei_Lieferstopps()
    {
        var p = new MetaProfile();
        Assert.True(p.IsBiomeUnlocked(BiomeId.Beach));
        Assert.False(p.IsBiomeUnlocked(BiomeId.Camping));
        Assert.Equal(3, p.StopsMissing(BiomeId.Camping));
        Assert.Equal(BiomeId.Beach, p.NextUnlockedBiome(BiomeId.Beach));
        p.BookRun(new RunSummary(false, 10, 2, false, true, 100, 'D', TruckTrophy.None, 300f));
        Assert.Equal(1, p.StopsMissing(BiomeId.Camping));
        p.BookRun(new RunSummary(true, 10, 1, false, true, 100, 'D', TruckTrophy.None, 300f));
        Assert.True(p.IsBiomeUnlocked(BiomeId.Camping));
        Assert.Equal(BiomeId.Camping, p.NextUnlockedBiome(BiomeId.Beach));
        Assert.Equal(BiomeId.Beach, p.NextUnlockedBiome(BiomeId.Camping));
    }

    [Fact]
    public void Duo_Statistik_zaehlt_nur_Runden_zu_zweit()
    {
        var p = new MetaProfile();
        Assert.Equal(50, p.DriveSharePercent());
        p.BookRun(new RunSummary(false, 0, 0, false, true, 0, 'D', TruckTrophy.None, 400f, 300f, 100f, WreckDriver: 2, Swaps: 4));
        p.BookRun(new RunSummary(true, 0, 0, false, true, 0, 'D', TruckTrophy.None, 400f, 400f, 0f, WreckDriver: 1, Swaps: 9));
        Assert.Equal(300f, p.DriveSeconds(0));
        Assert.Equal(100f, p.DriveSeconds(1));
        Assert.Equal(75, p.DriveSharePercent());
        Assert.Equal(0, p.DriverWrecks(0));
        Assert.Equal(1, p.DriverWrecks(1));
        Assert.Equal(4, p.Swaps);
    }

    [Fact]
    public void Speichern_und_Laden_behaelt_Karten_und_Duo_Werte()
    {
        var p = new MetaProfile { Tips = 500 };
        p.TryUnlockCard("frittenfett");
        p.ToggleBan("magnet");
        p.BookRun(new RunSummary(false, 0, 0, false, true, 0, 'D', TruckTrophy.None, 60f, 40f, 20f, 1, 3));
        var lists = p.CardLists();
        var q = MetaProfile.FromValues(p.ToValues());
        q.ReadCardLists(lists.Unlocked, lists.Banned);
        Assert.Equal(PoolCardState.InPool, q.CardState("frittenfett"));
        Assert.Equal(PoolCardState.Banned, q.CardState("magnet"));
        Assert.Equal(PoolCardState.Locked, q.CardState("offenes_verdeck"));
        Assert.Equal(40f, q.DriveSeconds(0));
        Assert.Equal(1, q.DriverWrecks(0));
        Assert.Equal(3, q.Swaps);
    }

    [Fact]
    public void Kaputte_Kartenlisten_werden_bereinigt()
    {
        var p = new MetaProfile();
        p.ReadCardLists("magnet, unsinn,frittenfett", "a,b,c,d,offenes_verdeck");
        Assert.Equal(new[] { "frittenfett" }, p.UnlockedCards.ToArray());
        Assert.Equal(MetaProfile.MaxBanned, p.BannedCount);
        Assert.DoesNotContain("offenes_verdeck", p.BannedCards);
        p.ReadCardLists(null, " ");
        Assert.Empty(p.UnlockedCards);
        Assert.Empty(p.BannedCards);
    }
}
