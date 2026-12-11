using System.Linq;
using Xunit;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Run;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Richtung A (06.12.2026): Trinkgeld-Kette, Tagesaufträge, Rang.</summary>
public class ShiftScoreTests
{
    private const float Dt = 1f / 60f;

    [Fact]
    public void Kunde_startet_Kette_und_gibt_Punkte()
    {
        var s = new ShiftScore();
        s.Tick(Dt, new ShiftSignals());
        s.Tick(Dt, new ShiftSignals { Served = 1 });
        Assert.Equal(1, s.Chain);
        Assert.Equal(ShiftScore.PointsCustomer, s.Score);
        Assert.True(s.Cooling > ShiftScore.BaseWindow - 1f);
    }

    [Fact]
    public void Kette_schmilzt_ohne_neues_Glied()
    {
        var s = new ShiftScore();
        var sig = new ShiftSignals();
        s.Tick(Dt, sig);
        sig.Served = 1;
        s.Tick(Dt, sig);
        for (int i = 0; i < (int)(ShiftScore.BaseWindow / Dt) + 5; i++) s.Tick(Dt, sig);
        Assert.Equal(0, s.Chain);
        Assert.Equal(1, s.BestChain);
    }

    [Fact]
    public void Schaden_laesst_schneller_schmelzen()
    {
        var a = new ShiftScore();
        var b = new ShiftScore();
        var sig = new ShiftSignals();
        a.Tick(Dt, sig); b.Tick(Dt, sig);
        sig.Served = 1;
        a.Tick(Dt, sig); b.Tick(Dt, sig);
        a.Tick(Dt, sig);
        b.Tick(Dt, sig with { DamageTaken = 10f });
        Assert.True(b.Cooling < a.Cooling - 2.5f);
    }

    [Fact]
    public void Multiplikator_steigt_und_Fenster_schrumpft()
    {
        var s = new ShiftScore();
        var sig = new ShiftSignals();
        s.Tick(Dt, sig);
        for (int i = 1; i <= 20; i++) { sig.Served = i; s.Tick(Dt, sig); }
        Assert.Equal(20, s.Chain);
        Assert.Equal(3f, s.Multiplier, 3);
        Assert.True(s.CoolingMax < ShiftScore.BaseWindow);
        for (int i = 21; i <= 200; i++) { sig.Served = i; s.Tick(Dt, sig); }
        Assert.Equal(ShiftScore.MaxMultiplier, s.Multiplier, 3);
        Assert.Equal(ShiftScore.MinWindow, s.CoolingMax, 3);
    }

    [Fact]
    public void Rammen_gibt_Punkte_aber_kein_Glied()
    {
        var s = new ShiftScore();
        s.Tick(Dt, new ShiftSignals());
        s.Tick(Dt, new ShiftSignals { RamKills = 10 });
        Assert.Equal(0, s.Chain);
        Assert.Equal(10 * ShiftScore.PointsRamKill, s.Score);
    }

    [Fact]
    public void Rammen_kuehlt_laufende_Kette_nach()
    {
        var s = new ShiftScore();
        var sig = new ShiftSignals();
        s.Tick(Dt, sig);
        sig.Served = 1;
        s.Tick(Dt, sig);
        for (int i = 0; i < 120; i++) s.Tick(Dt, sig); // 2 s geschmolzen
        float before = s.Cooling;
        sig.RamKills = 4;
        s.Tick(Dt, sig);
        Assert.Equal(before - Dt + 4 * ShiftScore.CoolingPerRamKill, s.Cooling, 3);
    }

    [Fact]
    public void Drift_und_Wurf_starten_keine_Kette_geben_aber_Punkte()
    {
        var s = new ShiftScore();
        s.Tick(Dt, new ShiftSignals());
        s.Tick(Dt, new ShiftSignals { DriftTurbos = 5, HookThrows = 3 });
        Assert.Equal(0, s.Chain);
        Assert.Equal(5 * ShiftScore.PointsDriftTurbo + 3 * ShiftScore.PointsHookThrow, s.Score);
    }

    [Fact]
    public void Manoever_kuehlen_nach_halten_die_Kette_aber_nicht_allein()
    {
        var s = new ShiftScore();
        var sig = new ShiftSignals();
        s.Tick(Dt, sig);
        sig.Served = 1;
        s.Tick(Dt, sig);
        for (int i = 0; i < 180; i++) s.Tick(Dt, sig); // 3 s geschmolzen
        float before = s.Cooling;
        sig.DriftTurbos = 1;
        s.Tick(Dt, sig);
        Assert.Equal(before - Dt + ShiftScore.CoolingPerManeuver, s.Cooling, 3);
        Assert.Equal(1, s.Chain);
        // Dauer-Drift (ein Turbo alle 2,5 s) hält die Kette nicht: nach einer Minute ist sie gerissen.
        for (int t = 0; t < 60 * 60; t++)
        {
            if (t % 150 == 0) sig.DriftTurbos++;
            s.Tick(Dt, sig);
        }
        Assert.Equal(0, s.Chain);
    }

    [Fact]
    public void Erster_Tagesauftrag_ist_immer_ein_Lieferauftrag()
    {
        for (uint seed = 1; seed < 40; seed++)
        {
            var s = new ShiftScore();
            s.PickGoals(new DeterministicRandom(seed));
            Assert.True(ShiftScore.IsDeliveryGoal(s.Goals[0]), $"Seed {seed}: {s.Goals[0]}");
            Assert.Equal(3, s.Goals.Distinct().Count());
        }
    }

    [Fact]
    public void Kunden_in_der_Kette_geben_Extra_Trinkgeld()
    {
        var s = new ShiftScore();
        var sig = new ShiftSignals();
        s.Tick(Dt, sig);
        sig.Delivered = 7;
        s.Tick(Dt, sig); // Kette 14, ×2,4
        sig.Served = 1;
        s.Tick(Dt, sig);
        Assert.True(s.BonusTips >= CombatWorld.CustomerTips);
    }

    [Fact]
    public void Tagesauftraege_sind_drei_verschiedene_und_geben_Sterne()
    {
        var s = new ShiftScore();
        s.PickGoals(new DeterministicRandom(5));
        Assert.Equal(3, s.Goals.Distinct().Count());
        Assert.DoesNotContain(DailyGoal.None, s.Goals);
        var sig = new ShiftSignals();
        s.Tick(Dt, sig);
        sig = new ShiftSignals
        {
            Served = 50, RamKills = 500, DriftTurbos = 50, Delivered = 3, HookThrows = 50, Bosses = 1,
        };
        DailyGoal? done = null;
        s.GoalCompleted += g => done = g;
        s.Tick(Dt, sig);
        Assert.Equal(3, s.Stars);
        Assert.NotNull(done);
        Assert.All(s.GoalDone, Assert.True);
    }

    [Fact]
    public void Verschiedene_Seeds_geben_verschiedene_Auftraege()
    {
        var seen = new System.Collections.Generic.HashSet<string>();
        for (uint seed = 1; seed < 20; seed++)
        {
            var s = new ShiftScore();
            s.PickGoals(new DeterministicRandom(seed));
            seen.Add(string.Join(",", s.Goals));
        }
        Assert.True(seen.Count > 5);
    }

    [Theory]
    [InlineData(0, 'D')]
    [InlineData(3499, 'D')]
    [InlineData(3500, 'C')]
    [InlineData(8000, 'B')]
    [InlineData(15000, 'A')]
    [InlineData(25000, 'S')]
    public void Rang_aus_Punkten(int points, char rank) => Assert.Equal(rank, ShiftScore.Rank(points));

    [Fact]
    public void Endpunkte_zaehlen_Sterne_und_Lieferungen()
    {
        var s = new ShiftScore();
        Assert.Equal(2 * ShiftScore.PointsPerDelivery, s.FinalPoints(2));
    }

    [Fact]
    public void Netz_ueberträgt_Stand()
    {
        var s = new ShiftScore();
        s.PickGoals(new DeterministicRandom(9));
        s.Tick(Dt, new ShiftSignals());
        s.Tick(Dt, new ShiftSignals { Served = 3, Bosses = 1 });
        var w = new ByteWriter();
        s.Write(w);
        var copy = new ShiftScore();
        var r = new ByteReader(w.Written);
        copy.Read(ref r);
        Assert.Equal(s.Chain, copy.Chain);
        Assert.Equal(s.BestChain, copy.BestChain);
        Assert.Equal(s.Score, copy.Score);
        Assert.Equal(s.Stars, copy.Stars);
        Assert.Equal(s.Goals, copy.Goals);
        Assert.Equal(s.GoalSeq, copy.GoalSeq);
        Assert.Equal(s.Cooling, copy.Cooling, 1);
        Assert.Equal(s.FinalBonus, copy.FinalBonus);
    }

    [Fact]
    public void Schlusslieferung_puenktlich_mit_Kette_zahlt_am_meisten()
    {
        float early = RunDirector.RunLength - 30f; // 30 s vor 15:00
        int plain = ShiftScore.FinalDeliveryPoints(early, 1f);
        Assert.Equal(ShiftScore.PointsFinal + 30 * ShiftScore.PointsPerSecondEarly, plain);
        Assert.Equal(plain * 3, ShiftScore.FinalDeliveryPoints(early, 3f));
        // Pünktlich auf die Sekunde: nur der Grundwert.
        Assert.Equal(ShiftScore.PointsFinal, ShiftScore.FinalDeliveryPoints(RunDirector.RunLength, 1f));
        // Nachspielzeit: schmilzt linear bis auf 40 %.
        int half = ShiftScore.FinalDeliveryPoints(RunDirector.RunLength + RunDirector.OvertimeLength / 2f, 1f);
        Assert.Equal(1050, half);
        int last = ShiftScore.FinalDeliveryPoints(RunDirector.RunLength + RunDirector.OvertimeLength, 1f);
        Assert.Equal(600, last);
    }

    [Fact]
    public void Schlusslieferung_zaehlt_einmal_mit_dem_Multiplikator_der_Kette()
    {
        var s = new ShiftScore();
        s.Tick(Dt, new ShiftSignals());
        s.Tick(Dt, new ShiftSignals { Served = 10 }); // Kette 10, ×2
        int before = s.Score;
        int bonus = s.DeliverFinal(RunDirector.RunLength);
        Assert.Equal(ShiftScore.PointsFinal * 2, bonus);
        Assert.Equal(before + bonus, s.Score);
        Assert.Equal(bonus, s.FinalBonus);
        Assert.Equal(0, s.DeliverFinal(RunDirector.RunLength));
        Assert.Equal(before + bonus, s.Score);
    }

    [Fact]
    public void Trophaeen_kommen_einmal_und_ueberstehen_das_Netz()
    {
        var s = new ShiftScore();
        var earned = new System.Collections.Generic.List<TruckTrophy>();
        s.TrophyEarned += earned.Add;
        s.Tick(Dt, new ShiftSignals());
        Assert.Equal(TruckTrophy.None, s.Trophies);

        var sig = new ShiftSignals { RamKills = ShiftScore.TrophyTarget(TruckTrophy.GnomeOrnament), Bosses = 1 };
        s.Tick(Dt, sig);
        Assert.Equal(TruckTrophy.GnomeOrnament | TruckTrophy.CrabClaw, s.Trophies);
        Assert.Equal(2, s.TrophyCount);
        Assert.Equal(2, s.TrophySeq);
        s.Tick(Dt, sig with { RamKills = sig.RamKills + 50 });
        Assert.Equal(2, earned.Count); // nicht doppelt

        var w = new ByteWriter();
        s.Write(w);
        var copy = new ShiftScore();
        var r = new ByteReader(w.Written);
        copy.Read(ref r);
        Assert.Equal(s.Trophies, copy.Trophies);
        Assert.Equal(s.TrophySeq, copy.TrophySeq);
        Assert.Equal(s.LastTrophy, copy.LastTrophy);
    }

    [Fact]
    public void Lange_Kette_bringt_die_Riesenwaffel()
    {
        var s = new ShiftScore();
        s.Tick(Dt, new ShiftSignals());
        int n = ShiftScore.TrophyTarget(TruckTrophy.GiantWaffle);
        s.Tick(Dt, new ShiftSignals { Served = n });
        Assert.True((s.Trophies & TruckTrophy.GiantWaffle) != 0);
        Assert.True((s.Trophies & TruckTrophy.TipJar) != 0); // 20 Kunden sind auch mehr als 10
    }
}
