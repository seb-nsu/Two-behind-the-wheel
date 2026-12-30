using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Race;
using ZweiAmSteuer.Core.Run;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Rennmodus 30.12.2026: Schüsse, Großer Preis, Bestzeiten, Trinkgeld.</summary>
public class RaceShotTests
{
    private const float Dt = 1f / 60f;

    private static RaceTrack Oval() => new(RaceTrackId.Promenade, new Vector2[]
    {
        new(0, 0), new(100, 0), new(140, -40), new(100, -80), new(0, -80), new(-40, -40),
    }, halfWidth: 10f);

    private static RaceSimulation Sim(bool shots = true)
    {
        var sim = new RaceSimulation(Oval(), new[] { RaceVehicleId.IceCream, RaceVehicleId.Mower }, humans: 1) { RubberBand = false, ShotsEnabled = shots };
        sim.SkipCountdown();
        sim.Teleport(0, 30f, 0f);
        sim.Teleport(1, 45f, 0f);
        return sim;
    }

    private static RaceControls Shoot(Vector2 aim = default) => new(default, aim, false, false, false, Fire: true);

    [Fact]
    public void Magazin_leert_sich_und_laedt_nach()
    {
        var sim = Sim();
        sim.Teleport(1, 200f, 0f);
        int fired = 0;
        sim.Event += e => { if (e.Kind == RaceEventKind.ShotFired) fired++; };
        var c = new[] { Shoot(), default };
        for (int i = 0; i < 60 * 2.1f; i++) sim.Step(c, Dt);
        Assert.Equal(RaceSimulation.ShotMagazine, fired);
        Assert.True(sim.Racers[0].ReloadTime > 0f);
        for (int i = 0; i < 60 * RaceSimulation.ShotReloadTime; i++) sim.Step(c, Dt);
        Assert.True(fired > RaceSimulation.ShotMagazine);
    }

    [Fact]
    public void Ohne_Freigabe_wird_nicht_geschossen()
    {
        var sim = Sim(shots: false);
        for (int i = 0; i < 60; i++) sim.Step(new[] { Shoot(), default }, Dt);
        Assert.Empty(sim.Shots);
        Assert.Equal(RaceSimulation.ShotMagazine, sim.Racers[0].Ammo);
    }

    [Fact]
    public void Treffer_bringen_ins_Schlingern_und_dann_zum_Drehen()
    {
        var sim = Sim();
        var hits = new List<RaceEvent>();
        sim.Event += e => { if (e.Kind is RaceEventKind.ShotHit or RaceEventKind.Hit) hits.Add(e); };
        for (int i = 0; i < 30; i++) sim.Step(new[] { Shoot(), default }, Dt);
        Assert.InRange(sim.Racers[1].Wobble, 0.1f, 0.99f);
        Assert.DoesNotContain(hits, h => h.Kind == RaceEventKind.Hit);
        // Ein ganzes Magazin im Ziel reicht für einen Dreher.
        for (int i = 0; i < 150; i++) sim.Step(new[] { Shoot(), default }, Dt);
        Assert.Single(hits, h => h.Kind == RaceEventKind.Hit && h.Racer == 1 && h.Other == 0);
        Assert.True(sim.Racers[0].SpecialCharge > 0f);
        Assert.True(sim.Racers[0].ShotHits >= 5);
        // Schonfrist: gleich danach zählt kein weiterer Treffer zum Schlingern.
        Assert.Equal(0f, sim.Racers[1].Wobble);
    }

    [Fact]
    public void Schuesse_raeumen_Fallen_und_Sandburgen()
    {
        var sim = new RaceSimulation(RaceTracks.Promenade(), new[] { RaceVehicleId.IceCream, RaceVehicleId.Mower }, humans: 1) { ShotsEnabled = true };
        sim.SkipCountdown();
        var castle = sim.Objects.First(o => o.Kind == TrackFeatureKind.SandCastle && o.Shortcut < 0);
        sim.Teleport(0, castle.S - 20f, 0f);
        sim.Teleport(1, castle.S + 100f, 0f);
        for (int i = 0; i < 40 && castle.Active; i++) sim.Step(new[] { Shoot(castle.Position - sim.Racers[0].Position), default }, Dt);
        Assert.False(castle.Active);

        // Sahne vom Gegner vor den Wagen, dann wegschießen.
        sim.Give(1, RaceItem.Cream);
        sim.Step(new[] { default, new RaceControls(default, default, true, false, false) }, Dt);
        var cream = Assert.Single(sim.Traps);
        for (int i = 0; i < 60; i++) sim.Step(new[] { default(RaceControls), default }, Dt);
        sim.Teleport(0, castle.S + 80f, 0f);
        sim.Teleport(1, castle.S + 200f, 0f);
        for (int i = 0; i < 60 && sim.Traps.Count > 0; i++) sim.Step(new[] { Shoot(cream.Position - sim.Racers[0].Position), default }, Dt);
        Assert.Empty(sim.Traps);
    }

    [Fact]
    public void Lichtschutzfaktor_haelt_Schuesse_ab()
    {
        var sim = Sim();
        sim.Give(1, RaceItem.Sunscreen);
        sim.Step(new[] { default, new RaceControls(default, default, true, false, false) }, Dt);
        for (int i = 0; i < 90; i++) sim.Step(new[] { Shoot(), default }, Dt);
        Assert.Equal(0f, sim.Racers[1].Wobble);
        Assert.Equal(0, sim.Racers[0].ShotHits);
    }

    [Fact]
    public void Bots_schiessen_im_Koop_Rennen_und_kommen_alle_an()
    {
        var ids = RaceVehicles.All.Select(v => v.Id).ToArray();
        var sim = new RaceSimulation(RaceTracks.Create(RaceTrackId.Harbour), ids, humans: 0, laps: 1, seed: 5) { ShotsEnabled = true };
        var bots = ids.Select((_, i) => new RaceBot((uint)(i + 11))).ToArray();
        int shots = 0, hits = 0;
        sim.Event += e => { if (e.Kind == RaceEventKind.ShotFired) shots++; else if (e.Kind == RaceEventKind.ShotHit) hits++; };
        var c = new RaceControls[6];
        for (int t = 0; t < 60 * 180 && sim.Phase != RacePhase.Finished; t++)
        {
            for (int i = 0; i < 6; i++) c[i] = bots[i].Decide(sim, i, Dt);
            sim.Step(c, Dt);
        }
        Assert.Equal(RacePhase.Finished, sim.Phase);
        Assert.True(shots > 60, $"nur {shots} Schüsse");
        Assert.InRange(hits / (float)shots, 0.1f, 0.85f);
    }

    [Fact]
    public void Grosser_Preis_zaehlt_Punkte_ueber_alle_Strecken()
    {
        var gp = GrandPrix.StartingAt(RaceTrackId.Harbour, 6);
        Assert.Equal(RaceTracks.Playable.Count(), gp.Tracks.Count);
        Assert.Equal(gp.Tracks.Count, gp.Tracks.Distinct().Count());
        Assert.Equal(RaceTrackId.Harbour, gp.Current);
        gp.Add(new[] { 3, 0, 1, 2, 4, 5 });
        Assert.Equal(10, gp.TotalOf(3));
        Assert.Equal(1, gp.LastOf(5));
        Assert.Equal(1, gp.PlaceOf(3));
        gp.Add(new[] { 0, 3, 1, 2, 4, 5 });
        // 18 zu 18: der bessere letzte Lauf entscheidet.
        Assert.Equal(gp.TotalOf(0), gp.TotalOf(3));
        Assert.Equal(new[] { 0, 3, 1, 2, 4, 5 }, gp.Standings());
        while (!gp.Finished) gp.Add(new[] { 5, 4, 3, 2, 1, 0 });
        int before = gp.TotalOf(5);
        gp.Add(new[] { 5, 4, 3, 2, 1, 0 });
        Assert.Equal(before, gp.TotalOf(5));
    }

    [Fact]
    public void Bestzeiten_merken_nur_Verbesserungen_und_ueberstehen_die_Datei()
    {
        var rec = new RaceRecords();
        Assert.Equal((true, true), rec.Submit(RaceTrackId.Camping, RaceVehicleId.PizzaScooter, 120.5f, 38.25f));
        Assert.Equal((false, true), rec.Submit(RaceTrackId.Camping, RaceVehicleId.Mower, 121f, 37f));
        Assert.Equal((false, false), rec.Submit(RaceTrackId.Camping, RaceVehicleId.Mower, float.NaN, 0f));
        rec.AddCup();
        var back = RaceRecords.Parse("Müll\nCamping;rennen;abc;Mower\nNix;runde;3;Mower\n" + rec.Serialize());
        Assert.Equal(new RaceRecord(120.5f, RaceVehicleId.PizzaScooter), back.BestRace(RaceTrackId.Camping));
        Assert.Equal(new RaceRecord(37f, RaceVehicleId.Mower), back.BestLap(RaceTrackId.Camping));
        Assert.Null(back.BestLap(RaceTrackId.Harbour));
        Assert.Equal(1, back.Cups);
    }

    [Fact]
    public void Trinkgeld_faellt_mit_dem_Platz_und_landet_auf_dem_Konto()
    {
        for (int p = 1; p < 6; p++) Assert.True(RaceTips.ForRace(p) > RaceTips.ForRace(p + 1));
        Assert.Equal(0, RaceTips.ForRace(0));
        Assert.Equal(0, RaceTips.ForGrandPrix(4));
        var profile = new MetaProfile();
        profile.EarnTips(RaceTips.ForRace(1));
        profile.EarnTips(-5);
        Assert.Equal(RaceTips.ForRace(1), profile.Tips);
        Assert.Equal(profile.Tips, profile.TipsEarned);
    }
}
