using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Race;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Strecken der Biome, Standesamt-Allee und Abkürzungen (Rennen ausbauen, 07.12.2026).</summary>
public class RaceTrackTests
{
    private const float Dt = 1f / 60f;

    private static float Wrap(float a)
    {
        while (a > MathF.PI) a -= 2f * MathF.PI;
        while (a < -MathF.PI) a += 2f * MathF.PI;
        return a;
    }

    public static IEnumerable<object[]> Tracks => RaceTracks.Playable.Select(t => new object[] { t });

    [Theory]
    [MemberData(nameof(Tracks))]
    public void Strecke_ist_rund_ein_Kilometer_und_kreuzt_sich_nirgends(RaceTrackId id)
    {
        var t = RaceTracks.Create(id);
        Assert.Equal(id, t.Id);
        Assert.InRange(t.Length, 900f, 1300f);
        // Abschnitte, die auf der Strecke weit auseinander liegen, müssen auch im Raum weit genug auseinander liegen,
        // sonst springt die Projektion auf die falsche Stelle.
        for (int i = 0; i < t.SampleCount; i += 3)
            for (int j = i + 3; j < t.SampleCount; j += 3)
            {
                float along = MathF.Abs(t.Delta(i * t.Length / t.SampleCount, j * t.Length / t.SampleCount));
                if (along < 4f * t.HalfWidth + 20f) continue;
                // Brücke über die eigene Strecke: erlaubt, wenn die Stellen weit genug übereinander liegen.
                if (MathF.Abs(t.HeightAt(i * t.Length / t.SampleCount) - t.HeightAt(j * t.Length / t.SampleCount)) >= RaceTrack.CrossingClearance) continue;
                Assert.True(Vector2.Distance(t.Sample(i), t.Sample(j)) > 2f * t.HalfWidth + 4f, $"{id}: Stellen {i} und {j} zu nah");
            }
    }

    [Fact]
    public void Alle_sechs_Strecken_sind_fahrbar_und_die_Wahl_laeuft_im_Kreis()
    {
        Assert.Equal(6, RaceTracks.Playable.Length);
        Assert.All(Enum.GetValues<RaceTrackId>(), id => Assert.True(RaceTracks.IsPlayable(id)));
        var id = RaceTrackId.Promenade;
        var seen = new HashSet<RaceTrackId>();
        for (int i = 0; i < 6; i++) { seen.Add(id); id = RaceTracks.Next(id, 1); }
        Assert.Equal(6, seen.Count);
        Assert.Equal(RaceTrackId.Promenade, id);
        Assert.Equal(RaceTrackId.WeddingAvenue, RaceTracks.Next(RaceTrackId.Promenade, -1));
    }

    [Fact]
    public void Innenfeld_liegt_auf_der_Seite_des_Schwerpunkts()
    {
        var t = RaceTracks.Promenade();
        var c = Vector2.Zero;
        for (int i = 0; i < t.SampleCount; i++) c += t.Sample(i);
        c /= t.SampleCount;
        Assert.Equal(MathF.Sign(t.Project(c).Lateral), t.InnerSide);
    }

    [Theory]
    [MemberData(nameof(Tracks))]
    public void Heimstrecke_bietet_dem_Heimwagen_seinen_Vorteil(RaceTrackId id)
    {
        var t = RaceTracks.Create(id);
        var home = RaceVehicles.All.Single(v => v.HomeTrack == id);
        // Wie viel der Strecke ist Heimboden (Mitte und beide Hälften abgetastet)?
        int homeSamples = 0, all = 0;
        for (float s = 0f; s < t.Length; s += 2f)
            foreach (float lat in new[] { -t.HalfWidth * 0.6f, 0f, t.HalfWidth * 0.6f })
            {
                all++;
                if (home.IsHomeSurface(t.SurfaceAt(s, lat))) homeSamples++;
            }
        float share = homeSamples / (float)all;
        int obstacles = t.Features.Count(f => f.Kind == TrackFeatureKind.SandCastle) + t.Shortcuts.Sum(sc => sc.Blocks.Count);
        switch (home.Perk)
        {
            case HomePerk.ScrapCrusher: Assert.True(obstacles >= 10, $"nur {obstacles} Hindernisse"); break;
            case HomePerk.Boulevard: Assert.True(share > 0.8f, $"Asphalt nur {share:P0}"); break;
            default: Assert.True(share > 0.04f, $"Heimboden nur {share:P1}"); break;
        }
    }

    [Theory]
    [MemberData(nameof(Tracks))]
    public void Abkuerzungen_sind_kuerzer_fuehren_nicht_ueber_die_Linie_und_laufen_durchs_Innenfeld(RaceTrackId id)
    {
        var t = RaceTracks.Create(id);
        foreach (var sc in t.Shortcuts)
        {
            Assert.True(sc.FromS < sc.ToS);
            Assert.True(sc.Length < sc.MainSpan, $"{sc.Key} ist länger als die Strecke daneben");
            if (id != RaceTrackId.ThemePark) Assert.Equal(t.InnerSide, sc.Side); // die Acht hat kein einheitliches Innenfeld
            // Abseits von Ein- und Ausfahrt liegt die Abkürzung neben der Strecke, nicht auf ihr.
            for (float a = 25f; a < sc.Length - 25f; a += 2f)
            {
                var p = sc.PointAt(a);
                var pr = t.Project(p);
                Assert.True(MathF.Abs(pr.Lateral) > t.HalfWidth + sc.HalfWidth * 0.5f, $"{sc.Key} berührt bei {a:0} m die Strecke");
                Assert.Equal(sc.Side, MathF.Sign(pr.Lateral));
            }
        }
        if (id == RaceTrackId.Promenade) Assert.Empty(t.Shortcuts);
        else Assert.NotEmpty(t.Shortcuts);
    }

    [Fact]
    public void Gasse_passt_nur_fuer_schmale_Wagen()
    {
        var alley = RaceTracks.Camping().Shortcuts.Single(s => s.IsAlley);
        Assert.True(alley.Fits(RaceVehicles.Get(RaceVehicleId.PizzaScooter).Radius));
        Assert.True(alley.Fits(RaceVehicles.Get(RaceVehicleId.Mower).Radius));
        Assert.False(alley.Fits(RaceVehicles.Get(RaceVehicleId.Limousine).Radius));
        Assert.False(alley.Fits(RaceVehicles.Get(RaceVehicleId.GarbageTruck).Radius));
    }

    [Fact]
    public void Bots_nehmen_Abkuerzungen_nur_wenn_sie_sich_fuer_ihren_Wagen_lohnen()
    {
        var track = RaceTracks.ThemePark();
        var sim = new RaceSimulation(track, new[] { RaceVehicleId.FireEngine, RaceVehicleId.Limousine }, humans: 0);
        var lava = track.Shortcuts.Single(s => s.Key == "LAVACAVE");
        Assert.True(RaceBot.Saves(track, sim.Racers[0], lava));
        Assert.False(RaceBot.Saves(track, sim.Racers[1], lava));

        var camping = RaceTracks.Camping();
        var sim2 = new RaceSimulation(camping, new[] { RaceVehicleId.PizzaScooter, RaceVehicleId.IceCream }, humans: 0);
        var alley = camping.Shortcuts.Single(s => s.IsAlley);
        Assert.True(RaceBot.Saves(camping, sim2.Racers[0], alley));
        Assert.False(RaceBot.Saves(camping, sim2.Racers[1], alley));
    }

    /// <summary>Fährt einen Wagen von Hand (Lenkung auf einen Zielpunkt) in die Abkürzung und wieder hinaus.</summary>
    [Fact]
    public void Wagen_faehrt_in_die_Abkuerzung_kommt_wieder_heraus_und_die_Runde_zaehlt_weiter()
    {
        var track = RaceTracks.Harbour();
        var sc = track.Shortcuts.Single(s => s.Key == "WAREHOUSE");
        var sim = new RaceSimulation(track, new[] { RaceVehicleId.GarbageTruck }, humans: 1) { RubberBand = false };
        sim.SkipCountdown();
        var ev = new List<RaceEvent>();
        sim.Event += ev.Add;
        sim.Teleport(0, sc.FromS - 25f, sc.Side * 4f);
        var r = sim.Racers[0];
        int lap = r.Lap;
        bool wasOn = false;
        float lastS = r.S;
        var c = new RaceControls[1];
        for (int i = 0; i < 60 * 20; i++)
        {
            // Ziel: vor dem Abzweig die Einfahrt, auf der Abkürzung voraus, danach die Mitte der Strecke.
            Vector2 target;
            if (r.OnShortcut) target = sc.PointAt(sc.Project(r.Position).Along + 12f);
            else if (!wasOn) target = sc.PointAt(Math.Max(8f, 16f - track.Delta(r.S, sc.FromS)));
            else target = track.ToWorld(r.S + 15f, 0f);
            float diff = Wrap(RaceSimulation.ArcadeAngle(target - r.Position) - r.Heading);
            c[0] = new RaceControls(new DriverControls(Math.Clamp(-diff * 2.6f, -1f, 1f), 0.8f, 0f, false, false), default, false, false, false);
            sim.Step(c, Dt);
            if (r.OnShortcut)
            {
                wasOn = true;
                Assert.True(track.Delta(lastS, r.S) >= -0.5f, "Fortschritt läuft auf der Abkürzung rückwärts");
            }
            lastS = r.S;
            if (wasOn && !r.OnShortcut && track.Delta(sc.ToS, r.S) > 20f) break;
        }
        Assert.True(wasOn, "nicht in die Abkürzung gekommen");
        Assert.False(r.OnShortcut);
        Assert.Contains(ev, e => e.Kind == RaceEventKind.Shortcut);
        Assert.Equal(lap, r.Lap);
        Assert.True(track.Delta(sc.ToS, r.S) > 0f);
        // In der Halle stehen Kistenstapel (für den Müllwagen zum Plattwalzen).
        Assert.Contains(sim.Objects, o => o.Shortcut >= 0 && o.Kind == TrackFeatureKind.SandCastle);
    }

    [Fact]
    public void Wer_nicht_in_die_Gasse_passt_prallt_an_der_Bande_ab()
    {
        var track = RaceTracks.Camping();
        var sc = track.Shortcuts.Single(s => s.IsAlley);
        var sim = new RaceSimulation(track, new[] { RaceVehicleId.Limousine }, humans: 1) { RubberBand = false };
        sim.SkipCountdown();
        sim.Teleport(0, sc.FromS - 20f, sc.Side * 4f);
        var r = sim.Racers[0];
        var c = new RaceControls[1];
        for (int i = 0; i < 60 * 6; i++)
        {
            var target = sc.PointAt(20f);
            float diff = Wrap(RaceSimulation.ArcadeAngle(target - r.Position) - r.Heading);
            c[0] = new RaceControls(new DriverControls(Math.Clamp(-diff * 2.6f, -1f, 1f), 0.8f, 0f, false, false), default, false, false, false);
            sim.Step(c, Dt);
            Assert.False(r.OnShortcut);
            Assert.True(MathF.Abs(r.Lateral) <= track.HalfWidth - r.Radius + 0.01f);
        }
    }

    [Theory]
    [MemberData(nameof(Tracks))]
    public void Bots_fahren_auf_jeder_Strecke_ein_ganzes_Rennen(RaceTrackId id)
    {
        var ids = RaceVehicles.All.Select(v => v.Id).ToArray();
        var sim = new RaceSimulation(RaceTracks.Create(id), ids, humans: 0, laps: 3, seed: 11);
        var bots = ids.Select((_, i) => new RaceBot((uint)(200 + i))).ToArray();
        var ev = new List<RaceEvent>();
        sim.Event += ev.Add;
        var c = new RaceControls[ids.Length];
        int ticks = 0;
        while (sim.Phase != RacePhase.Finished && ticks < 60 * 300)
        {
            for (int i = 0; i < ids.Length; i++) c[i] = bots[i].Decide(sim, i, Dt);
            sim.Step(c, Dt);
            ticks++;
        }
        Assert.Equal(RacePhase.Finished, sim.Phase);
        Assert.All(sim.Racers, r => Assert.True(r.Finished));
        Assert.InRange(sim.Order[0].FinishTime, 80f, 200f);
        Assert.Equal(6, ev.Count(e => e.Kind == RaceEventKind.FinalLap));
        if (sim.Track.Shortcuts.Count > 0) Assert.Contains(ev, e => e.Kind == RaceEventKind.Shortcut);
    }
}
