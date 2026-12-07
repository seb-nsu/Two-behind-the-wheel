using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Race;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Rennmodus (GDD 12.2): Strecke, Runden, Heimvorteile, Sonderkarten, Sonderwaffen, Bots.</summary>
public class RaceTests
{
    private const float Dt = 1f / 60f;

    /// <summary>Schlichtes Oval ohne Dinge auf der Strecke, für gezielte Prüfungen.</summary>
    private static RaceTrack Oval() => new(RaceTrackId.Promenade, new Vector2[]
    {
        new(0, 0), new(100, 0), new(140, -40), new(100, -80), new(0, -80), new(-40, -40),
    }, halfWidth: 10f);

    private static RaceSimulation Sim(RaceTrack track, params RaceVehicleId[] cars)
    {
        var sim = new RaceSimulation(track, cars, humans: 1) { RubberBand = false };
        sim.SkipCountdown();
        return sim;
    }

    private static RaceControls Gas(float steer = 0f) => new(new DriverControls(steer, 1f, 0f, false, false), default, false, false, false);
    private static RaceControls Idle => default;

    private static void Run(RaceSimulation sim, RaceControls[] c, int ticks)
    {
        for (int i = 0; i < ticks; i++) sim.Step(c, Dt);
    }

    private static List<RaceEvent> Record(RaceSimulation sim)
    {
        var list = new List<RaceEvent>();
        sim.Event += list.Add;
        return list;
    }

    // ---------- Strecke ----------

    [Fact]
    public void Projektion_findet_Fortschritt_und_Seite()
    {
        var t = Oval();
        foreach (float s in new[] { 5f, 60f, 150f, t.Length - 10f })
        {
            var p = t.Project(t.ToWorld(s, 4f));
            Assert.InRange(MathF.Abs(t.Delta(p.S, s)), 0f, 0.5f);
            Assert.InRange(p.Lateral, 3.6f, 4.4f);
        }
    }

    [Fact]
    public void Rechts_ist_positiv_wie_beim_Fahrmodell()
    {
        var t = Oval();
        // Fahrmodell: Rechts von der Nase ist (cos h, −sin h).
        float h = RaceSimulation.ArcadeAngle(t.DirectionAt(10f));
        var modelRight = new Vector2(MathF.Cos(h), -MathF.Sin(h));
        Assert.True(Vector2.Dot(modelRight, t.RightAt(10f)) > 0.99f);
    }

    [Fact]
    public void Promenade_ist_rund_ein_Kilometer_Strandsand_und_hat_die_Heimboeden_der_Strandwagen()
    {
        var t = RaceTracks.Promenade();
        Assert.InRange(t.Length, 800f, 1200f);
        var surfaces = new HashSet<TrackSurface>();
        for (float s = 0; s < t.Length; s += 5f)
            for (float lat = -9f; lat <= 9f; lat += 3f)
                surfaces.Add(t.SurfaceAt(s, lat));
        Assert.Contains(TrackSurface.Sand, surfaces);
        Assert.Contains(TrackSurface.Grass, surfaces);
        Assert.Contains(TrackSurface.Water, surfaces);
        Assert.Contains(TrackSurface.Boards, surfaces);
        Assert.DoesNotContain(TrackSurface.Asphalt, surfaces);
        Assert.Equal(TrackSurface.PackedSand, t.BaseSurface);
        Assert.Contains(t.Features, f => f.Kind == TrackFeatureKind.ItemRow);
    }

    [Fact]
    public void Jeder_Wagen_hat_eine_eigene_Heimstrecke_und_alle_sind_verschieden()
    {
        Assert.Equal(6, RaceVehicles.All.Length);
        Assert.Equal(6, RaceVehicles.All.Select(v => v.Perk).Distinct().Count());
        Assert.Equal(6, RaceVehicles.All.Select(v => v.Special).Distinct().Count());
        var homes = RaceVehicles.All.Select(v => v.HomeTrack).ToList();
        Assert.DoesNotContain(null, homes);
        Assert.Equal(6, homes.Distinct().Count());
        Assert.Equal(RaceTrackId.WeddingAvenue, RaceVehicles.Get(RaceVehicleId.Limousine).HomeTrack);
    }

    // ---------- Start und Runden ----------

    [Fact]
    public void Gas_im_letzten_Moment_gibt_Kaltstart_Turbo_zu_frueh_wuergt_ab()
    {
        var sim = new RaceSimulation(Oval(), new[] { RaceVehicleId.IceCream, RaceVehicleId.Mower }, humans: 2);
        var ev = Record(sim);
        var c = new RaceControls[2];
        while (sim.Phase == RacePhase.Countdown)
        {
            c[0] = sim.CountdownLeft < 0.4f ? Gas() : Idle;
            c[1] = sim.CountdownLeft < 2.5f ? Gas() : Idle;
            sim.Step(c, Dt);
        }
        Assert.True(sim.Racers[0].Model.IsTurbo);
        Assert.True(sim.Racers[1].StopTime > 0f);
        Assert.Contains(ev, e => e.Kind == RaceEventKind.StartBoost && e.Racer == 0);
        Assert.Contains(ev, e => e.Kind == RaceEventKind.Stalled && e.Racer == 1);
        Assert.Equal(3, ev.Count(e => e.Kind == RaceEventKind.CountdownTick));
    }

    [Fact]
    public void Menschen_starten_hinten()
    {
        var sim = new RaceSimulation(Oval(), RaceVehicles.All.Select(v => v.Id).ToArray(), humans: 1);
        Assert.Equal(6, sim.Racers[0].Place);
    }

    [Fact]
    public void Rueckwaerts_ueber_die_Linie_zaehlt_keine_Runde()
    {
        var t = Oval();
        var sim = Sim(t, RaceVehicleId.IceCream);
        var c = new[] { Idle };
        sim.Teleport(0, 2f, 0f);
        sim.Step(c, Dt);
        Assert.Equal(1, sim.Racers[0].Lap);
        // Hin und her über die Linie bringt nichts.
        for (int k = 0; k < 3; k++)
        {
            sim.Teleport(0, t.Length - 2f, 0f, countCrossing: true);
            sim.Step(c, Dt);
            sim.Teleport(0, 2f, 0f, countCrossing: true);
            sim.Step(c, Dt);
        }
        Assert.Equal(1, sim.Racers[0].Lap);
    }

    [Fact]
    public void Abkuerzen_ueber_die_Linie_ohne_Zwischenmarken_zaehlt_nicht()
    {
        var t = Oval();
        var sim = Sim(t, RaceVehicleId.IceCream);
        var c = new[] { Idle };
        sim.Teleport(0, 2f, 0f);
        sim.Step(c, Dt);
        // Vorwärts bis kurz vor die Linie, aber ohne die Zwischenmarken zu passieren …
        sim.Teleport(0, t.Length * 0.25f, 0f, countCrossing: true);
        sim.Step(c, Dt);
        sim.Teleport(0, t.Length * 0.9f, 0f, countCrossing: true);
        sim.Step(c, Dt);
        // … und dann drüber.
        sim.Teleport(0, 2f, 0f, countCrossing: true);
        sim.Step(c, Dt);
        Assert.Equal(1, sim.Racers[0].Lap);
    }

    [Fact]
    public void Bande_haelt_den_Wagen_auf_der_Strecke()
    {
        var t = Oval();
        var sim = Sim(t, RaceVehicleId.IceCream);
        var c = new[] { Gas(1f) };
        Run(sim, c, 600);
        Assert.InRange(MathF.Abs(sim.Racers[0].Lateral), 0f, t.HalfWidth);
    }

    [Fact]
    public void Bots_fahren_ein_ganzes_Rennen_auf_der_Promenade_zu_Ende()
    {
        var ids = RaceVehicles.All.Select(v => v.Id).ToArray();
        var sim = new RaceSimulation(RaceTracks.Promenade(), ids, humans: 1, laps: 3, seed: 7);
        var bots = ids.Select((_, i) => new RaceBot((uint)(100 + i))).ToArray();
        var ev = Record(sim);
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
        Assert.Equal(Enumerable.Range(1, 6), sim.Order.Select(r => r.Place));
        Assert.InRange(sim.Order[0].FinishTime, 60f, 240f);
        Assert.Contains(ev, e => e.Kind == RaceEventKind.ItemGot);
        Assert.Contains(ev, e => e.Kind == RaceEventKind.ItemUsed);
        Assert.Contains(ev, e => e.Kind == RaceEventKind.Hit);
        Assert.Equal(6, ev.Count(e => e.Kind == RaceEventKind.FinalLap));
    }

    [Fact]
    public void Reines_Bot_Rennen_endet_erst_wenn_alle_im_Ziel_sind()
    {
        // Ohne Menschen gab es früher sofort die Gnadenfrist: nach 12 s war Schluss und die Zeiten waren geschätzt.
        var ids = RaceVehicles.All.Select(v => v.Id).ToArray();
        var sim = new RaceSimulation(RaceTracks.Promenade(), ids, humans: 0, laps: 1, seed: 5);
        var bots = ids.Select((_, i) => new RaceBot((uint)(11 + i))).ToArray();
        var c = new RaceControls[ids.Length];
        for (int t = 0; t < 60 * 120 && sim.Phase != RacePhase.Finished; t++)
        {
            for (int i = 0; i < ids.Length; i++) c[i] = bots[i].Decide(sim, i, Dt);
            sim.Step(c, Dt);
        }
        Assert.Equal(RacePhase.Finished, sim.Phase);
        Assert.True(sim.Time > 30f, $"Rennen endete schon nach {sim.Time:0.0} s");
        Assert.All(sim.Racers, r => Assert.True(r.Progress >= sim.Track.Length - 1f));
    }

    [Fact]
    public void Auf_Sand_rutschen_alle_ausser_dem_Eiswagen_im_Tiefsand()
    {
        var packed = new RaceTrack(RaceTrackId.Promenade, new Vector2[] { new(0, 0), new(100, 0), new(140, -40), new(100, -80), new(0, -80), new(-40, -40) }, 10f) { BaseSurface = TrackSurface.PackedSand };
        var sim = Sim(packed, RaceVehicleId.IceCream, RaceVehicleId.Limousine);
        sim.Teleport(1, 60f, 5f);
        Run(sim, new[] { Gas(), Gas() }, 5);
        // Fester Sand gilt für alle gleich: etwas langsamer und weniger Haftung, auch für den Eiswagen.
        foreach (var r in sim.Racers)
        {
            Assert.False(r.OnHomeSurface);
            Assert.Equal(RaceSimulation.PackedSandFactor, r.SpeedFactor, 3);
            Assert.Equal(r.Spec.Tuning.Grip * Racer.SandGrip, r.Model.Tuning.Grip, 3);
        }
        var deep = Oval().AddZone(new SurfaceZone(0f, 1f, -20f, 20f, TrackSurface.Sand));
        var sim2 = Sim(deep, RaceVehicleId.IceCream, RaceVehicleId.Limousine);
        sim2.Teleport(1, 60f, 5f);
        Run(sim2, new[] { Gas(), Gas() }, 5);
        Assert.Equal(sim2.Racers[0].Spec.Tuning.Grip, sim2.Racers[0].Model.Tuning.Grip, 3);
        Assert.Equal(sim2.Racers[1].Spec.Tuning.Grip * Racer.SandGrip, sim2.Racers[1].Model.Tuning.Grip, 3);
    }

    [Fact]
    public void Startplaetze_liegen_drei_Meter_auseinander()
    {
        var ids = Enumerable.Repeat(RaceVehicleId.IceCream, 4).ToArray();
        var sim = new RaceSimulation(RaceTracks.Promenade(), ids, humans: 0);
        var s = sim.Racers.Select(r => sim.Track.Delta(0f, r.S)).OrderByDescending(x => x).ToArray();
        for (int i = 1; i < s.Length; i++) Assert.InRange(s[i - 1] - s[i], RaceSimulation.GridSpacing - 0.3f, RaceSimulation.GridSpacing + 0.3f);
    }

    [Fact]
    public void Promenade_hat_drei_enge_Kurven_zum_Driften()
    {
        var t = RaceTracks.Promenade();
        int corners = 0;
        bool inCorner = false;
        float max = 0f;
        for (float s = 0; s < t.Length; s += 2f)
        {
            float turn = MathF.Abs(t.TurnAhead(s, 26f));
            max = MathF.Max(max, turn);
            bool tight = turn > 0.9f;
            if (tight && !inCorner) corners++;
            inCorner = tight;
        }
        Assert.True(max > 1.2f, $"größte Kurve nur {max:0.00} rad");
        Assert.InRange(corners, 3, 6);
    }

    [Fact]
    public void Limousine_ist_nur_auf_ihrer_Heimstrecke_deutlich_schneller()
    {
        var away = Sim(Oval(), RaceVehicleId.Limousine);
        Run(away, new[] { Gas() }, 5);
        Assert.Equal(RaceSimulation.BoulevardAsphaltBonus, away.Racers[0].SpeedFactor, 3);
        var avenue = new RaceTrack(RaceTrackId.WeddingAvenue, new Vector2[] { new(0, 0), new(100, 0), new(140, -40), new(100, -80), new(0, -80), new(-40, -40) }, 10f);
        var home = Sim(avenue, RaceVehicleId.Limousine);
        Run(home, new[] { Gas() }, 5);
        Assert.Equal(RaceSimulation.BoulevardHomeTrackBonus, home.Racers[0].SpeedFactor, 3);
    }

    [Fact]
    public void Gleicher_Seed_gleiches_Rennen()
    {
        float Race()
        {
            var ids = RaceVehicles.All.Select(v => v.Id).ToArray();
            var sim = new RaceSimulation(RaceTracks.Promenade(), ids, humans: 0, laps: 1, seed: 3);
            var bots = ids.Select((_, i) => new RaceBot((uint)(7 + i))).ToArray();
            var c = new RaceControls[ids.Length];
            for (int t = 0; t < 60 * 40; t++)
            {
                for (int i = 0; i < ids.Length; i++) c[i] = bots[i].Decide(sim, i, Dt);
                sim.Step(c, Dt);
            }
            return sim.Racers.Sum(r => r.Progress);
        }
        Assert.Equal(Race(), Race());
    }

    // ---------- Heimvorteil ----------

    [Fact]
    public void Sand_bremst_den_Eiswagen_nicht_aber_die_Limousine()
    {
        var t = Oval().AddZone(new SurfaceZone(0f, 1f, -20f, 20f, TrackSurface.Sand));
        var sim = Sim(t, RaceVehicleId.IceCream, RaceVehicleId.Limousine);
        sim.Teleport(1, 60f, 5f);
        Run(sim, new[] { Gas(), Gas() }, 5);
        Assert.True(sim.Racers[0].OnHomeSurface);
        Assert.Equal(1f, sim.Racers[0].SpeedFactor, 3);
        Assert.Equal(RaceSimulation.SurfaceFactor(TrackSurface.Sand), sim.Racers[1].SpeedFactor, 3);
        // Und der Drift-Turbo lädt auf Sand doppelt so schnell.
        Assert.Equal(RaceVehicles.Get(RaceVehicleId.IceCream).Tuning.DriftChargeTime * 0.5f, sim.Racers[0].Model.Tuning.DriftChargeTime, 3);
    }

    [Fact]
    public void Maeher_fuellt_auf_Rasen_den_Korb_und_zuendet_Turbo_ohne_Driften()
    {
        var t = Oval().AddZone(new SurfaceZone(0f, 1f, -20f, 20f, TrackSurface.Grass));
        var sim = Sim(t, RaceVehicleId.Mower);
        var ev = Record(sim);
        Run(sim, new[] { Gas() }, 60 * 4);
        Assert.Equal(1f, sim.Racers[0].PerkMeter);
        Assert.Contains(ev, e => e.Kind == RaceEventKind.PerkFull);
        Assert.False(sim.Racers[0].Model.IsTurbo);
        var perk = new RaceControls(new DriverControls(0f, 1f, 0f, false, true), default, false, false, Perk: true);
        sim.Step(new[] { perk }, Dt);
        Assert.True(sim.Racers[0].Model.IsTurbo);
        Assert.Equal(0f, sim.Racers[0].PerkMeter);
    }

    [Fact]
    public void Feuerwehr_laedt_im_Wasser_die_Sonderwaffe()
    {
        var t = Oval().AddZone(new SurfaceZone(0f, 1f, -20f, 20f, TrackSurface.Water));
        var sim = Sim(t, RaceVehicleId.FireEngine, RaceVehicleId.IceCream);
        sim.Teleport(0, 10f, -4f);
        sim.Teleport(1, 10f, 4f);
        Run(sim, new[] { Gas(), Gas() }, 60 * 3);
        Assert.True(sim.Racers[0].SpecialCharge > 0.2f);
        Assert.Equal(0f, sim.Racers[1].SpecialCharge);
        Assert.True(sim.Racers[0].Model.Speed > sim.Racers[1].Model.Speed);
    }

    [Fact]
    public void Muellwagen_walzt_Sandburgen_ohne_zu_bremsen()
    {
        var t = Oval().AddFeature(new TrackFeature(TrackFeatureKind.SandCastle, 0.2f, 0f, 1.8f));
        float Speed(RaceVehicleId id)
        {
            var sim = Sim(t, id);
            float castle = t.Length * 0.2f;
            sim.Teleport(0, castle - 40f, 0f);
            for (int i = 0; i < 60 * 10 && sim.Racers[0].S < castle + 3f; i++) sim.Step(new[] { Gas() }, Dt);
            return sim.Racers[0].Model.Speed / sim.Racers[0].Spec.Tuning.MaxSpeed;
        }
        Assert.True(Speed(RaceVehicleId.GarbageTruck) > Speed(RaceVehicleId.IceCream) + 0.2f);
    }

    [Fact]
    public void Dosenkette_der_Limousine_bremst_wer_dicht_dahinter_faehrt()
    {
        var t = Oval();
        var sim = Sim(t, RaceVehicleId.IceCream, RaceVehicleId.Limousine);
        sim.Teleport(0, 20f, 0f);
        sim.Teleport(1, 28f, 0f);
        sim.Step(new[] { Idle, Idle }, Dt);
        Assert.Equal(0.9f, sim.Racers[0].SpeedFactor, 3);
    }

    // ---------- Sonderkarten ----------

    [Fact]
    public void Kuehlbox_gibt_nach_dem_Gluecksrad_eine_Karte()
    {
        var t = Oval().AddFeature(new TrackFeature(TrackFeatureKind.ItemRow, 0.1f, 0f));
        var sim = Sim(t, RaceVehicleId.IceCream);
        sim.Teleport(0, t.Length * 0.1f, -2f);
        sim.Step(new[] { Idle }, Dt);
        var r = sim.Racers[0];
        Assert.NotEqual(RaceItem.None, r.Item);
        Assert.True(r.ItemRoll > 0f);
        Assert.Contains(sim.Objects, o => o.Kind == TrackFeatureKind.ItemRow && !o.Active);
    }

    [Fact]
    public void Gluecksrad_gibt_dem_Fuehrenden_kein_Knoellchen_und_hinten_mehr_Espresso()
    {
        Assert.Equal(0f, ItemRoulette.Weight(RaceItem.Ticket, 1, 6));
        Assert.Equal(0f, ItemRoulette.Weight(RaceItem.Sunscreen, 1, 6));
        Assert.True(ItemRoulette.Weight(RaceItem.Espresso, 6, 6) > ItemRoulette.Weight(RaceItem.Espresso, 1, 6));
        var rng = new DeterministicRandom(5);
        for (int i = 0; i < 500; i++)
            Assert.NotEqual(RaceItem.Ticket, ItemRoulette.Roll(rng, 1, 6));
        var back = Enumerable.Range(0, 500).Select(_ => ItemRoulette.Roll(rng, 6, 6)).ToList();
        Assert.Contains(RaceItem.Ticket, back);
        Assert.Contains(RaceItem.Sunscreen, back);
    }

    [Fact]
    public void Sahne_hinter_sich_bringt_den_Verfolger_ins_Schleudern()
    {
        var t = Oval();
        var sim = Sim(t, RaceVehicleId.IceCream, RaceVehicleId.Mower);
        sim.Teleport(0, 40f, 0f);
        sim.Teleport(1, 15f, 0f);
        sim.Give(0, RaceItem.Cream);
        var use = new RaceControls(default, default, UseItem: true, false, false);
        sim.Step(new[] { use, Idle }, Dt);
        Assert.Single(sim.Traps);
        Run(sim, new[] { Idle, Gas() }, 60 * 3);
        Assert.Empty(sim.Traps);
        Assert.True(sim.Racers[1].SpinTime > 0f || sim.Racers[1].VisualSpin > 0f || sim.Racers[1].Model.Speed < 15f);
    }

    [Fact]
    public void Lichtschutzfaktor_wehrt_Sahne_ab()
    {
        var t = Oval();
        var sim = Sim(t, RaceVehicleId.IceCream, RaceVehicleId.Mower);
        var ev = Record(sim);
        sim.Teleport(0, 40f, 0f);
        sim.Teleport(1, 15f, 0f);
        sim.Give(0, RaceItem.Cream);
        sim.Give(1, RaceItem.Sunscreen);
        var use = new RaceControls(default, default, UseItem: true, false, false);
        sim.Step(new[] { use, use }, Dt);
        Assert.True(sim.Racers[1].ShieldTime > 0f);
        Run(sim, new[] { Idle, Gas() }, 60 * 2);
        Assert.Contains(ev, e => e.Kind == RaceEventKind.Blocked && e.Racer == 1);
        Assert.DoesNotContain(ev, e => e.Kind == RaceEventKind.Hit && e.Racer == 1);
    }

    [Fact]
    public void Brausebombe_trifft_den_Wagen_davor()
    {
        var t = Oval();
        var sim = Sim(t, RaceVehicleId.IceCream, RaceVehicleId.Mower);
        var ev = Record(sim);
        sim.Teleport(0, 10f, 0f);
        sim.Teleport(1, 40f, 0f);
        sim.Give(0, RaceItem.FizzBomb);
        var aim = t.ToWorld(40f, 0f) - t.ToWorld(10f, 0f);
        sim.Step(new[] { new RaceControls(default, aim, true, false, false), Idle }, Dt);
        Run(sim, new[] { Idle, Idle }, 60);
        Assert.Contains(ev, e => e.Kind == RaceEventKind.Hit && e.Racer == 1 && e.Other == 0 && e.Hit == RaceHit.Spin);
        Assert.True(sim.Racers[0].SpecialCharge > 0f); // Treffer lädt die eigene Sonderwaffe
    }

    [Fact]
    public void Moewen_klauen_dem_Vordermann_die_Karte()
    {
        var t = Oval();
        var sim = Sim(t, RaceVehicleId.IceCream, RaceVehicleId.Mower);
        sim.Teleport(0, 10f, 0f);
        sim.Teleport(1, 60f, 0f);
        sim.Step(new[] { Idle, Idle }, Dt);
        sim.Give(0, RaceItem.Gulls);
        sim.Give(1, RaceItem.Espresso);
        sim.Step(new[] { new RaceControls(default, default, true, false, false), Idle }, Dt);
        Run(sim, new[] { Idle, Idle }, 60 * 3);
        Assert.Equal(RaceItem.None, sim.Racers[1].Item);
        Assert.Equal(RaceItem.Espresso, sim.Racers[0].Item);
        Assert.True(sim.Racers[1].BlindTime > 0f);
    }

    [Fact]
    public void Knoellchen_trifft_den_Fuehrenden_egal_wo()
    {
        var t = Oval();
        var sim = Sim(t, RaceVehicleId.IceCream, RaceVehicleId.Mower, RaceVehicleId.PizzaScooter);
        sim.Teleport(0, 10f, 0f);
        sim.Teleport(1, 40f, 0f);
        sim.Teleport(2, 150f, 0f);
        sim.Step(new[] { Idle, Idle, Idle }, Dt);
        Assert.Equal(1, sim.Racers[2].Place);
        sim.Give(0, RaceItem.Ticket);
        sim.Step(new[] { new RaceControls(default, default, true, false, false), Idle, Idle }, Dt);
        Run(sim, new[] { Idle, Idle, Idle }, 60 * 3);
        Assert.True(sim.Racers[2].StopTime > 0f || sim.Racers[2].Model.Speed < 1f);
        Assert.Equal(0f, sim.Racers[1].StopTime);
    }

    [Fact]
    public void Espresso_gibt_drei_Turbos()
    {
        var sim = Sim(Oval(), RaceVehicleId.IceCream);
        sim.Give(0, RaceItem.Espresso);
        var use = new RaceControls(default, default, true, false, false);
        for (int k = 0; k < 3; k++)
        {
            sim.Step(new[] { use }, Dt);
            Assert.True(sim.Racers[0].Model.IsTurbo);
            sim.Step(new[] { Idle }, Dt);
        }
        Assert.Equal(RaceItem.None, sim.Racers[0].Item);
    }

    [Fact]
    public void Zwergen_Baustelle_bremst_Turbo_walzt_sie_um()
    {
        var t = Oval();
        var sim = Sim(t, RaceVehicleId.IceCream, RaceVehicleId.Mower);
        sim.Teleport(0, 50f, 0f);
        sim.Teleport(1, 20f, 0f);
        sim.Give(0, RaceItem.GnomeCrew);
        sim.Step(new[] { new RaceControls(default, default, true, false, false), Idle }, Dt);
        Assert.Single(sim.Traps);
        var trap = sim.Traps[0];
        var p = t.Project(trap.Position);
        sim.Teleport(1, p.S, p.Lateral);
        sim.Step(new[] { Idle, Gas() }, Dt);
        sim.Step(new[] { Idle, Gas() }, Dt);
        Assert.True(sim.Racers[1].SpeedFactor < 0.5f);
        // Mit Turbo durch: Baustelle weg.
        sim.Racers[1].Model.StartTurbo(1f);
        sim.Step(new[] { Idle, Gas() }, Dt);
        Assert.Empty(sim.Traps);
    }

    // ---------- Sonderwaffen ----------

    [Fact]
    public void Sonderwaffe_feuert_nur_geladen()
    {
        var sim = Sim(Oval(), RaceVehicleId.IceCream);
        var fire = new RaceControls(default, default, false, FireSpecial: true, false);
        sim.Step(new[] { fire }, Dt);
        Assert.Empty(sim.Projectiles);
        sim.Give(0, RaceItem.None, charge: 1f);
        sim.Step(new[] { Idle }, Dt);
        sim.Step(new[] { fire }, Dt);
        Assert.Single(sim.Projectiles);
        Assert.Equal(0f, sim.Racers[0].SpecialCharge);
    }

    [Fact]
    public void Eiskugel_friert_Wagen_im_Umkreis_ein()
    {
        var t = Oval();
        var sim = Sim(t, RaceVehicleId.IceCream, RaceVehicleId.Mower, RaceVehicleId.PizzaScooter);
        sim.Teleport(0, 10f, 0f);
        sim.Teleport(1, 38f, 2f);
        sim.Teleport(2, 38f, -3f);
        sim.Give(0, RaceItem.None, charge: 1f);
        var aim = t.ToWorld(38f, 0f) - t.ToWorld(10f, 0f);
        sim.Step(new[] { new RaceControls(default, aim, false, true, false), Idle, Idle }, Dt);
        Run(sim, new[] { Idle, Idle, Idle }, 60);
        Assert.True(sim.Racers[1].FreezeTime > 0f);
        Assert.True(sim.Racers[2].FreezeTime > 0f);
        Assert.Equal(0f, sim.Racers[0].FreezeTime);
    }

    [Theory]
    [InlineData(RaceVehicleId.Mower)]
    [InlineData(RaceVehicleId.GarbageTruck)]
    public void Walzen_rollen_die_Strecke_entlang_und_treffen_mehrere(RaceVehicleId shooter)
    {
        var t = Oval();
        var sim = Sim(t, shooter, RaceVehicleId.IceCream, RaceVehicleId.PizzaScooter);
        var ev = Record(sim);
        sim.Teleport(0, 5f, 0f);
        sim.Teleport(1, 35f, 0.5f);
        sim.Teleport(2, 60f, -0.5f);
        sim.Give(0, RaceItem.None, charge: 1f);
        sim.Step(new[] { new RaceControls(default, default, false, true, false), Idle, Idle }, Dt);
        Run(sim, new[] { Idle, Idle, Idle }, 120);
        Assert.Contains(ev, e => e.Kind == RaceEventKind.Hit && e.Racer == 1);
        Assert.Contains(ev, e => e.Kind == RaceEventKind.Hit && e.Racer == 2);
    }

    [Fact]
    public void Brautstrauss_haelt_die_Verfolger_auf()
    {
        var t = Oval();
        var sim = Sim(t, RaceVehicleId.Limousine, RaceVehicleId.IceCream);
        sim.Teleport(0, 40f, 0f);
        sim.Teleport(1, 27f, 1f);
        sim.Give(0, RaceItem.None, charge: 1f);
        sim.Step(new[] { new RaceControls(default, default, false, true, false), Idle }, Dt);
        Run(sim, new[] { Idle, Idle }, 50);
        Assert.True(sim.Racers[1].StopTime > 0f);
    }

    [Fact]
    public void Loeschschaum_bremst_Wagen_im_Kegel()
    {
        var t = Oval();
        var sim = Sim(t, RaceVehicleId.FireEngine, RaceVehicleId.IceCream, RaceVehicleId.Mower);
        sim.Teleport(0, 10f, 0f);
        sim.Teleport(1, 22f, 1f);
        sim.Teleport(2, 60f, 0f);
        sim.Give(0, RaceItem.None, charge: 1f);
        sim.Step(new[] { new RaceControls(default, default, false, true, false), Idle, Idle }, Dt);
        Assert.True(sim.Racers[1].SlowTime > 0f);
        Assert.Equal(0f, sim.Racers[2].SlowTime);
    }

    [Fact]
    public void Pizza_Frisbee_prallt_von_der_Bande_ab()
    {
        var t = Oval();
        var sim = Sim(t, RaceVehicleId.PizzaScooter);
        sim.Teleport(0, 40f, 0f);
        sim.Give(0, RaceItem.None, charge: 1f);
        sim.Step(new[] { new RaceControls(default, default, false, true, false) }, Dt);
        Run(sim, new[] { Idle }, 90);
        Assert.Single(sim.Projectiles);
        var p = t.Project(sim.Projectiles[0].Position);
        Assert.InRange(MathF.Abs(p.Lateral), 0f, t.HalfWidth);
    }
}
