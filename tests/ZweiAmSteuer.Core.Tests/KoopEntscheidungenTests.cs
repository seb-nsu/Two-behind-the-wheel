using System;
using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Audio;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Stats;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>
/// Gutachten 11.12.2026, Paket D: Kundenpaare, Überhitzung abschaltbar, Abzweigung des Fahrlehrers, Lieferstopp-Arten,
/// Boss-Sieg in der Kette, Wrack-Auswertung, Tempo im Final-Sprint.
/// </summary>
public class KoopEntscheidungenTests
{
    private const float Dt = 1f / 60f;
    private static readonly VehicleSnapshot Still = new(Vector2.Zero, 0f, Vector2.Zero, 2.2f, false, false, false, 0f);

    // ---------- Punkt 6: Kunden ----------

    [Fact]
    public void Kunden_kommen_als_Paar_links_und_rechts_mit_verschiedenen_Sorten()
    {
        for (uint seed = 1; seed <= 6; seed++)
        {
            var w = new CombatWorld(seed);
            while (w.Customers.Count == 0) w.Tick(Still, Vector2.Zero, false, Dt);
            Assert.Equal(2, w.Customers.Count);
            var a = w.Customers.Items[0];
            var b = w.Customers.Items[1];
            float sa = Vector2.Dot(a.Pos, Still.Right), sb = Vector2.Dot(b.Pos, Still.Right);
            Assert.True(sa * sb < 0f, $"Seed {seed}: beide auf derselben Seite ({sa:0.0}, {sb:0.0})");
            Assert.NotEqual(a.Wants, b.Wants);
            Assert.InRange(a.Pos.Length(), 20f, 43f);
        }
    }

    [Fact]
    public void Nachzuegler_kommt_auf_die_andere_Seite()
    {
        var w = new CombatWorld(3);
        while (w.Customers.Count == 0) w.Tick(Still, Vector2.Zero, false, Dt);
        // Den rechten Kunden bedienen lassen (aus dem Feld nehmen), dann auf den nächsten warten.
        int right = Vector2.Dot(w.Customers.Items[0].Pos, Still.Right) > 0f ? 0 : 1;
        w.Customers[right].State = CustomerState.Gone;
        w.Customers[right].StateTimer = 0.01f;
        var left = w.Customers.Items[1 - right];
        int before = w.Customers.Waiting;
        while (w.Customers.Waiting == before) w.Tick(Still, Vector2.Zero, false, Dt);
        var fresh = w.Customers.Items.ToArray().First(c => c.State == CustomerState.Waiting && c.Id != left.Id);
        Assert.True(Vector2.Dot(fresh.Pos, Still.Right) > 0f);
    }

    [Fact]
    public void Ohne_Paare_kommt_ein_Kunde_allein()
    {
        var w = new CombatWorld(2) { PairedCustomers = false };
        while (w.Customers.Count == 0) w.Tick(Still, Vector2.Zero, false, Dt);
        Assert.Equal(1, w.Customers.Count);
    }

    [Fact]
    public void Ohne_Ueberhitzung_feuert_der_Werfer_durch()
    {
        var w = new CombatWorld { SpawningEnabled = false, HeatEnabled = false };
        for (int i = 0; i < 60 * 10; i++) w.Tick(Still, new Vector2(0f, -10f), true, Dt);
        Assert.False(w.Overheated);
        Assert.Equal(0f, w.Heat);
        Assert.Equal(0, w.Overheats);
        // Mit Überhitzung wären es nach gut 4 s nur 28 Schüsse bis zur Pause.
        Assert.True(w.SoftServeShots > 40, $"nur {w.SoftServeShots} Schüsse");
    }

    // ---------- Punkt 17: Abzweigung ----------

    private static VehicleSnapshot Drive(float heading) =>
        new(Vector2.Zero, heading, new Vector2(-MathF.Sin(heading), -MathF.Cos(heading)) * 10f, 2.1f, false, false, false, 1f);

    [Theory]
    [InlineData(1f)]
    [InlineData(-1f)]
    public void Abzweigung_besteht_in_beide_Richtungen(float turn)
    {
        var w = new CombatWorld { SpawningEnabled = false, Vehicle = VehicleKind.DrivingSchool };
        Vehicles.Apply(VehicleKind.DrivingSchool, w.Stats);
        w.ForceSign(DrivingSign.Fork);
        w.Tick(Drive(0f), Vector2.Zero, false, Dt, flavor: false);
        w.Tick(Drive(0f), Vector2.Zero, false, Dt, flavor: true);
        Assert.Equal(SignPhase.Shown, w.SignPhase);
        float heading = 0f;
        for (int i = 0; i < 120 && w.SignPhase == SignPhase.Shown; i++)
        {
            heading += turn * 1.5f * Dt;
            w.Tick(Drive(heading), Vector2.Zero, false, Dt);
        }
        Assert.Equal(1, w.SignsPassed);
        Assert.Equal(0, w.SignsFailed);
    }

    [Fact]
    public void Abzweigung_kommt_im_Lauf_der_Ansagen_vor()
    {
        var w = new CombatWorld(5) { SpawningEnabled = true, CustomersEnabled = false, Vehicle = VehicleKind.DrivingSchool };
        Vehicles.Apply(VehicleKind.DrivingSchool, w.Stats);
        bool fork = false;
        for (int i = 0; i < 60 * 240 && !fork; i++)
        {
            w.Tick(Still, Vector2.Zero, false, Dt);
            fork = w.Sign == DrivingSign.Fork;
        }
        Assert.True(fork);
    }

    // ---------- Punkt 19: Lieferstopps ----------

    private static RunDirector OpenStop(int stop, uint seed, out DeterministicRandom rng)
    {
        var d = new RunDirector();
        rng = new DeterministicRandom(seed);
        d.SkipAhead(stop * RunDirector.StageLength - RunDirector.StopWindow + 1f, Vector2.Zero, rng, 175f);
        Assert.Equal(stop, d.Stop);
        Assert.Equal(StopPhase.Open, d.Phase);
        return d;
    }

    [Fact]
    public void Erster_Stopp_Boxenstopp_danach_Durchfahrt_und_Wahl()
    {
        for (uint seed = 1; seed <= 8; seed++)
        {
            var d = new RunDirector();
            var rng = new DeterministicRandom(seed);
            var kinds = new StopKind[3];
            d.StopOpened += n => kinds[n - 1] = d.Kind;
            d.SkipAhead(3 * RunDirector.StageLength, new Vector2(1000f, 1000f), rng, 175f);
            Assert.Equal(StopKind.Hold, kinds[0]);
            Assert.Contains(StopKind.DriveThru, kinds);
            Assert.Contains(StopKind.Choice, kinds);
        }
    }

    [Fact]
    public void Ohne_Abwechslung_bleiben_alle_Stopps_Boxenstopps()
    {
        var d = new RunDirector { VariedStops = false };
        var rng = new DeterministicRandom(1);
        var kinds = new StopKind[3];
        d.StopOpened += n => kinds[n - 1] = d.Kind;
        d.SkipAhead(3 * RunDirector.StageLength, Vector2.Zero, rng, 175f);
        Assert.All(kinds, k => Assert.Equal(StopKind.Hold, k));
    }

    private static RunDirector OpenKind(StopKind kind, out DeterministicRandom rng)
    {
        for (uint seed = 1; seed < 50; seed++)
        {
            for (int stop = 2; stop <= 3; stop++)
            {
                var d = OpenStop(stop, seed, out rng);
                if (d.Kind == kind) return d;
            }
        }
        throw new InvalidOperationException("Stopp-Art nicht gefunden");
    }

    [Fact]
    public void Durchfahrt_drei_Tore_ohne_Halten()
    {
        var d = OpenKind(StopKind.DriveThru, out var rng);
        int entered = 0, done = 0;
        d.StopEntered += _ => entered++;
        d.StopCompleted += _ => done++;
        Assert.Equal(RunDirector.GateRadius, d.ZoneRadiusNow);
        var gates = new Vector2[RunDirector.DriveThruGates];
        for (int g = 0; g < gates.Length; g++)
        {
            Assert.Equal(g, d.Gate);
            Assert.Equal(0, entered); // Rollentausch erst nach dem letzten Tor (Gutachten 18.12., Punkt 2)
            gates[g] = d.ZonePos;
            d.Tick(Dt, d.ZonePos, rng, 175f); // ein Bild im Tor reicht
        }
        Assert.Equal(1, entered);
        Assert.Equal(1, done);
        Assert.Equal(StopPhase.Completed, d.Phase);
        Assert.Equal(StopReward.Standard, d.Reward);
        Assert.Equal(1f, d.StopProgress, 3);
        Assert.True(Vector2.Distance(gates[0], gates[1]) > RunDirector.GateRadius * 2f);
    }

    [Fact]
    public void Wahl_Werkstatt_oder_Grossbestellung()
    {
        // Werkstatt: in die erste Zone, die zweite verschwindet.
        var d = OpenKind(StopKind.Choice, out var rng);
        Assert.True(d.SecondOpen);
        Assert.Equal(StopReward.Workshop, d.Reward);
        Assert.True(Vector2.Distance(d.ZonePos, d.SecondPos) > RunDirector.ZoneRadius * 2f);
        d.Tick(Dt, d.ZonePos, rng, 175f);
        Assert.False(d.SecondOpen);
        for (int t = 0; t < (RunDirector.HoldTime + 1f) * 60; t++) d.Tick(Dt, d.ZonePos, rng, 175f);
        Assert.Equal(StopPhase.Completed, d.Phase);
        Assert.Equal(StopReward.Workshop, d.Reward);

        // Großbestellung: in die zweite Zone, mehr Trinkgeld.
        var e = OpenKind(StopKind.Choice, out var rng2);
        int tipsBefore = e.Tips;
        var big = e.SecondPos;
        for (int t = 0; t < (RunDirector.HoldTime + 1f) * 60; t++) e.Tick(Dt, big, rng2, 175f);
        Assert.Equal(StopPhase.Completed, e.Phase);
        Assert.Equal(StopReward.BigOrder, e.Reward);
        Assert.Equal(tipsBefore + 10 + RunDirector.TipsBigOrder, e.Tips);
    }

    [Fact]
    public void Belohnung_je_Stopp()
    {
        var rules = new ShiftRules(ShiftLevel.Early);
        Assert.Equal(RunDirector.RepairOnDelivery, rules.RepairFor(StopReward.Standard));
        Assert.Equal(RunDirector.RepairWorkshop, rules.RepairFor(StopReward.Workshop));
        Assert.Equal(0f, rules.RepairFor(StopReward.BigOrder));
        Assert.Equal(1, ShiftRules.DraftsFor(StopReward.Standard));
        Assert.Equal(0, ShiftRules.DraftsFor(StopReward.Workshop));
        Assert.Equal(2, ShiftRules.DraftsFor(StopReward.BigOrder));
        var holiday = new ShiftRules(ShiftLevel.Holiday);
        Assert.Equal(RunDirector.RepairWorkshop * holiday.RepairFactor, holiday.RepairFor(StopReward.Workshop), 4);
    }

    [Fact]
    public void Stopp_Art_uebersteht_Netz()
    {
        var d = OpenKind(StopKind.Choice, out _);
        var w = new ByteWriter();
        d.Write(w);
        var copy = new RunDirector();
        var r = new ByteReader(w.Written);
        copy.Read(ref r);
        Assert.Equal(0, r.Remaining);
        Assert.Equal(StopKind.Choice, copy.Kind);
        Assert.Equal(StopReward.Workshop, copy.Reward);
        Assert.True(copy.SecondOpen);
        Assert.Equal(d.SecondPos.X, copy.SecondPos.X, 1);

        var g = OpenKind(StopKind.DriveThru, out var rng);
        g.Tick(Dt, g.ZonePos, rng, 175f);
        w = new ByteWriter();
        g.Write(w);
        copy = new RunDirector();
        r = new ByteReader(w.Written);
        copy.Read(ref r);
        Assert.Equal(StopKind.DriveThru, copy.Kind);
        Assert.Equal(1, copy.Gate);
        Assert.Equal(g.ZonePos.X, copy.ZonePos.X, 1);
    }

    // ---------- Punkt 19: Boss in der Kette ----------

    [Fact]
    public void Boss_Sieg_fuellt_Kuehlung_und_hebt_Multiplikator()
    {
        var s = new ShiftScore();
        s.Tick(Dt, new ShiftSignals());
        s.Tick(Dt, new ShiftSignals { Served = 1 });
        for (int i = 0; i < 60 * 5; i++) s.Tick(Dt, new ShiftSignals { Served = 1 });
        float before = s.Multiplier;
        Assert.True(s.Cooling < s.CoolingMax);
        s.Tick(Dt, new ShiftSignals { Served = 1, Bosses = 1 });
        Assert.Equal(1 + ShiftScore.BossLinks, s.Chain);
        Assert.Equal(before + ShiftScore.BossLinks / 10f, s.Multiplier, 3);
        Assert.Equal(s.CoolingMax, s.Cooling, 3);
    }

    // ---------- Punkt 20: Wrack-Auswertung ----------

    [Fact]
    public void Wrack_nennt_die_Hauptursache_und_eine_offene_Karte()
    {
        var r = new RunReport { Missed = 2 };
        r.AddHarm(HarmSource.Crowd, 30f);
        r.AddHarm(HarmSource.Spit, 60f);
        r.AddHarm(HarmSource.Boss, 10f);
        var v = WreckAdvice.Analyze(r, id => id != "softeis_tempo");
        Assert.Equal(HarmSource.Spit, v.Cause);
        Assert.Equal(0.6f, v.Share, 3);
        Assert.Equal("softeis_stufe", v.CardId);
        Assert.Equal(2, v.StopsMissed);
        Assert.Equal("", WreckAdvice.Analyze(r, _ => false).CardId);
    }

    [Fact]
    public void Schaden_wird_nach_Quelle_gezaehlt_und_uebersteht_Netz()
    {
        // Gedränge: ein Gegner steht im stehenden Wagen.
        var w = new CombatWorld { SpawningEnabled = false, CustomersEnabled = false };
        w.Enemies.Spawn(new Vector2(0.5f, 0f));
        for (int i = 0; i < 90; i++) w.Tick(Still, Vector2.Zero, false, Dt);
        Assert.True(w.Report.HarmBy(HarmSource.Crowd) > 0f);
        Assert.Equal(w.Report.DamageTaken, Enum.GetValues<HarmSource>().Sum(h => w.Report.HarmBy(h)), 2);

        var bw = new ByteWriter();
        w.Report.Write(bw);
        var copy = new RunReport();
        var br = new ByteReader(bw.Written);
        copy.Read(ref br);
        Assert.Equal((int)w.Report.HarmBy(HarmSource.Crowd), (int)copy.HarmBy(HarmSource.Crowd));
    }

    [Theory]
    [InlineData(HarmSource.Crowd)]
    [InlineData(HarmSource.RamBack)]
    [InlineData(HarmSource.Spit)]
    [InlineData(HarmSource.Blast)]
    [InlineData(HarmSource.Sea)]
    [InlineData(HarmSource.Lava)]
    [InlineData(HarmSource.Boss)]
    public void Jede_Ursache_hat_Karten(HarmSource s) => Assert.NotEmpty(WreckAdvice.CardsAgainst(s));

    // ---------- Punkt 31: Final-Sprint ----------

    [Fact]
    public void Musik_schneller_solange_der_Schlusskunde_wartet()
    {
        Assert.Equal(1f, MusicDirector.Tempo(new MusicState(Stage: 4, FinalSprint: true)));
        Assert.Equal(MusicDirector.FinalCallTempo, MusicDirector.Tempo(new MusicState(Stage: 4, FinalSprint: true, FinalCall: true)));
        Assert.Equal(1f, MusicDirector.Tempo(new MusicState(FinalCall: true, Finished: true)));
        Assert.Equal(1f, MusicDirector.Tempo(new MusicState(FinalCall: true, Wrecked: true)));
    }
}
