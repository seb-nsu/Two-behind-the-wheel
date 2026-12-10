using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Race;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>
/// Rennstrecken mit Höhe (Umsetzungsplan 5.16) und lustige Streckendinge (Sebastian 10.12.2026): Kuppen, Schanzen, Tricks,
/// Brücke über die eigene Strecke, Tunnel, Klappbrücke, Geysir, Gummidinge, Schwenkarm.
/// </summary>
public class RaceHeightTests
{
    private const float Dt = 1f / 60f;

    /// <summary>Langes Oval mit 300 m Startgerade, damit Prüfungen in Ruhe auf der Geraden laufen.</summary>
    private static RaceTrack Oval() => new(RaceTrackId.Promenade, new Vector2[]
    {
        new(0, 0), new(150, 0), new(300, 0), new(360, -60), new(300, -120), new(150, -120), new(0, -120), new(-60, -60),
    }, halfWidth: 10f);

    private static RaceSimulation Sim(RaceTrack track, params RaceVehicleId[] cars)
    {
        var sim = new RaceSimulation(track, cars.Length == 0 ? new[] { RaceVehicleId.IceCream } : cars, humans: 1) { RubberBand = false };
        sim.SkipCountdown();
        return sim;
    }

    private static RaceControls Drive(float throttle = 1f, bool drift = false) =>
        new(new DriverControls(0f, throttle, 0f, drift, false), default, false, false, false);

    /// <summary>Fährt geradeaus mit festem Tempo (Gas so, dass das Tempo gehalten wird) und sammelt Ereignisse.</summary>
    private static List<RaceEvent> Run(RaceSimulation sim, float seconds, Func<int, RaceControls>? controls = null, float? holdSpeed = null)
    {
        var ev = new List<RaceEvent>();
        sim.Event += ev.Add;
        var c = new RaceControls[sim.Racers.Count];
        for (int t = 0; t < seconds * 60f; t++)
        {
            for (int i = 0; i < c.Length; i++) c[i] = controls?.Invoke(t) ?? Drive();
            if (holdSpeed is { } v)
                foreach (var r in sim.Racers)
                    if (!r.Airborne) r.Model.Velocity = r.Forward * v;
            sim.Step(c, Dt);
        }
        sim.Event -= ev.Add;
        return ev;
    }

    [Fact]
    public void Hoehenprofil_laeuft_weich_durch_die_Stuetzstellen()
    {
        var t = Oval().Heights(0f, 0f, 0.2f, 6f, 0.4f, 6f, 0.6f, 0f);
        Assert.True(t.HasHeight);
        Assert.Equal(0f, t.HeightAt(0f), 2);
        Assert.Equal(6f, t.HeightAt(0.3f * t.Length), 2);
        Assert.Equal(MathF.PI / 2f * 6f / (0.2f * t.Length), t.SlopeAt(0.1f * t.Length), 2);
        Assert.Equal(-MathF.PI / 2f * 6f / (0.2f * t.Length), t.SlopeAt(0.5f * t.Length), 2);
        Assert.Equal(0f, t.SlopeAt(0.3f * t.Length), 2);
        var (lo, hi) = t.HeightRange();
        Assert.Equal(0f, lo, 2);
        Assert.Equal(6f, hi, 2);
        t.Hump(0.8f, 2f);
        Assert.Equal(2f, t.HeightAt(0.8f * t.Length), 1);
    }

    [Fact]
    public void Flache_Strecke_bleibt_am_Boden()
    {
        var sim = Sim(Oval());
        var ev = Run(sim, 6f);
        Assert.DoesNotContain(ev, e => e.Kind == RaceEventKind.Jump);
        Assert.All(sim.Racers, r => Assert.Equal(0f, r.Height, 3));
    }

    [Fact]
    public void Bergauf_ist_langsamer_als_bergab()
    {
        static float Distance(float slopeSign)
        {
            var t = Oval().Heights(0f, 0f, 0.05f, 0f, 0.3f, slopeSign > 0 ? 18f : 0f, 0.55f, slopeSign > 0 ? 18f : 0f, 0.9f, 0f);
            if (slopeSign < 0) t = Oval().Heights(0f, 18f, 0.05f, 18f, 0.3f, 0f, 0.95f, 18f);
            var sim = Sim(t);
            sim.Teleport(0, 0.06f * t.Length, 0f);
            float start = sim.Racers[0].S;
            Run(sim, 4f);
            return sim.Racers[0].S - start;
        }
        Assert.True(Distance(+1f) < Distance(-1f) - 3f);
    }

    [Fact]
    public void Kuppe_laesst_schnelle_Wagen_abheben_langsame_nicht()
    {
        var t = Oval().Hump(0.15f, 3f);
        float before = 0.15f * t.Length - 30f;

        var fast = Sim(t);
        fast.Teleport(0, before, 0f);
        var ev = Run(fast, 2.5f, holdSpeed: 25f);
        Assert.Contains(ev, e => e.Kind == RaceEventKind.Jump);

        var slow = Sim(Oval().Hump(0.15f, 3f));
        slow.Teleport(0, before, 0f);
        ev = Run(slow, 6f, holdSpeed: 7f);
        Assert.DoesNotContain(ev, e => e.Kind == RaceEventKind.Jump);
        Assert.True(slow.Racers[0].S > 0.15f * t.Length + 5f, "der langsame Wagen ist über die Kuppe gerollt");
    }

    [Fact]
    public void Schanze_mit_Trick_gibt_Turbo_bei_der_Landung()
    {
        var t = Oval().Ramp(0.1f, 0f, 4f);
        var sim = Sim(t);
        sim.Teleport(0, 0.1f * t.Length - 15f, 0f);
        bool tricked = false;
        var ev = Run(sim, 2.5f, tick =>
        {
            var r = sim.Racers[0];
            // Drift-Taste kurz drücken, sobald der Wagen in der Luft ist.
            bool press = r.Airborne && r.AirTime > 0.1f && !tricked;
            if (press) tricked = true;
            return Drive(1f, press);
        }, holdSpeed: 24f);
        Assert.Contains(ev, e => e.Kind == RaceEventKind.Jump);
        Assert.Contains(ev, e => e.Kind == RaceEventKind.Trick);
        Assert.Contains(ev, e => e.Kind == RaceEventKind.TrickLanded);
        Assert.False(sim.Racers[0].Airborne);
    }

    [Fact]
    public void Im_Sprung_geht_es_ueber_Sandburgen_hinweg()
    {
        var t = Oval().Ramp(0.1f, 0f, 4f);
        t.AddFeature(new TrackFeature(TrackFeatureKind.SandCastle, 0.1f + 12f / t.Length, 0f, 1.6f));
        var sim = Sim(t);
        sim.Teleport(0, 0.1f * t.Length - 15f, 0f);
        var ev = Run(sim, 2f, holdSpeed: 26f);
        Assert.Contains(ev, e => e.Kind == RaceEventKind.Jump);
        Assert.DoesNotContain(ev, e => e.Kind == RaceEventKind.CastleBroken);
    }

    [Fact]
    public void Im_Tunnel_hebt_niemand_ab()
    {
        var t = Oval().Hump(0.15f, 3f).Tunnel(0.1f, 0.2f);
        var sim = Sim(t);
        sim.Teleport(0, 0.15f * t.Length - 30f, 0f);
        var ev = Run(sim, 2.5f, holdSpeed: 25f);
        Assert.DoesNotContain(ev, e => e.Kind == RaceEventKind.Jump);
        Assert.True(t.IsTunnel(0.15f * t.Length));
        Assert.False(t.IsBridge(0.15f * t.Length));
    }

    [Fact]
    public void Klappbruecke_langsame_fallen_ins_Wasser_schnelle_springen_hinueber()
    {
        RaceTrack Track()
        {
            var t = Oval();
            t.AddFeature(new TrackFeature(TrackFeatureKind.Drawbridge, 0.15f, 0f, 7f));
            return t;
        }
        // Brücke ganz offen: so lange laufen lassen, bis die Klappen oben sind.
        static void WaitOpen(RaceSimulation sim)
        {
            var bridge = sim.Objects.Single(o => o.Kind == TrackFeatureKind.Drawbridge);
            var idle = new RaceControls[sim.Racers.Count];
            for (int i = 0; i < 60 * 30 && bridge.Angle < RaceSimulation.DrawbridgeMaxAngle * 0.98f; i++)
            {
                foreach (var r in sim.Racers) r.Model.Velocity = Vector2.Zero;
                sim.Step(idle, Dt);
            }
            Assert.True(bridge.Angle > 0.5f);
        }

        var slow = Sim(Track());
        WaitOpen(slow);
        float center = slow.Objects.Single(o => o.Kind == TrackFeatureKind.Drawbridge).S;
        slow.Teleport(0, center - 4f, 0f);
        var ev = Run(slow, 1.5f, holdSpeed: 3f);
        Assert.Contains(ev, e => e.Kind == RaceEventKind.Splash);
        Assert.Equal(1, slow.Racers[0].Splashes);
        Assert.True(slow.Racers[0].S > center + 7f, "am anderen Ufer herausgefischt");

        var fast = Sim(Track());
        WaitOpen(fast);
        fast.Teleport(0, center - 14f, 0f);
        ev = Run(fast, 1.5f, holdSpeed: 26f);
        Assert.Contains(ev, e => e.Kind == RaceEventKind.Jump);
        Assert.DoesNotContain(ev, e => e.Kind == RaceEventKind.Splash);
        Assert.True(fast.Racers[0].S > center + 7f);
    }

    [Fact]
    public void Geschlossene_Klappbruecke_ist_eine_normale_Fahrbahn()
    {
        var t = Oval();
        t.AddFeature(new TrackFeature(TrackFeatureKind.Drawbridge, 0.15f, 0f, 7f));
        var sim = Sim(t);
        // Zu Beginn ist die Brücke zu (DrawbridgeClosed Sekunden).
        sim.Teleport(0, 0.15f * t.Length - 20f, 0f);
        var ev = Run(sim, 2f, holdSpeed: 18f);
        Assert.DoesNotContain(ev, e => e.Kind is RaceEventKind.Splash or RaceEventKind.Jump);
    }

    [Fact]
    public void Geysir_warnt_und_schleudert_dann_in_die_Luft()
    {
        var t = Oval();
        t.AddFeature(new TrackFeature(TrackFeatureKind.Geyser, 0.15f, 0f, 2.6f));
        var sim = Sim(t);
        var geyser = sim.Objects.Single(o => o.Kind == TrackFeatureKind.Geyser);
        sim.Teleport(0, 0.15f * t.Length, 0f);
        bool warned = false;
        var ev = new List<RaceEvent>();
        sim.Event += ev.Add;
        var c = new RaceControls[1];
        for (int i = 0; i < 60 * 8 && !ev.Any(e => e.Kind == RaceEventKind.Launched); i++)
        {
            sim.Racers[0].Model.Velocity = Vector2.Zero; // steht mitten drauf
            if (geyser.Warning > 0f) warned = true;
            sim.Step(c, Dt);
        }
        Assert.True(warned, "Vorwarnung vor dem Ausbruch");
        Assert.Contains(ev, e => e.Kind == RaceEventKind.GeyserBurst);
        Assert.Contains(ev, e => e.Kind == RaceEventKind.Launched);
        Assert.True(sim.Racers[0].Airborne);
    }

    [Fact]
    public void Gummiding_schubst_zur_Seite_ohne_Dreher_und_ohne_Umkehr()
    {
        var t = Oval();
        t.AddFeature(new TrackFeature(TrackFeatureKind.Bumper, 0.1f, 0f, 2.2f));
        var sim = Sim(t);
        var bumper = sim.Objects.Single(o => o.Kind == TrackFeatureKind.Bumper);
        var ev = new List<RaceEvent>();
        sim.Event += ev.Add;
        var c = new RaceControls[] { Drive() };
        // Genau auf das Gummiding zu fahren, wo es gerade ist.
        sim.Teleport(0, 0.1f * t.Length - 20f, 0f);
        for (int i = 0; i < 60 * 2 && !ev.Any(e => e.Kind == RaceEventKind.Bounce); i++)
        {
            var r = sim.Racers[0];
            var to = bumper.Position - r.Position;
            r.Model.Heading = RaceSimulation.ArcadeAngle(to);
            r.Model.Velocity = Vector2.Normalize(to) * 20f;
            sim.Step(c, Dt);
        }
        Assert.Contains(ev, e => e.Kind == RaceEventKind.Bounce);
        Assert.DoesNotContain(ev, e => e.Kind == RaceEventKind.Hit);
        var me = sim.Racers[0];
        Assert.True(Vector2.Dot(me.Velocity, t.DirectionAt(me.S)) > 0f, "fährt weiter vorwärts");
        Assert.True(MathF.Abs(Vector2.Dot(me.Velocity, t.RightAt(me.S))) >= RaceSimulation.BumperKick * 0.9f, "seitlich weggeschubst");
    }

    [Fact]
    public void Schwenkarm_dreht_wen_er_erwischt()
    {
        var t = Oval();
        t.AddFeature(new TrackFeature(TrackFeatureKind.Sweeper, 0.15f, 1f, 14f));
        var sim = Sim(t);
        var arm = sim.Objects.Single(o => o.Kind == TrackFeatureKind.Sweeper);
        var ev = new List<RaceEvent>();
        sim.Event += ev.Add;
        var c = new RaceControls[1];
        for (int i = 0; i < 60 * (int)(RaceSimulation.SweeperPeriod + 1f) && !ev.Any(e => e.Kind == RaceEventKind.Hit); i++)
        {
            // Wagen steht quer zur Mitte am Drehpunkt-Rand; irgendwann streicht der Arm darüber.
            sim.Teleport(0, arm.S + 3f, 3f);
            sim.Racers[0].Model.Velocity = Vector2.Zero;
            sim.Step(c, Dt);
        }
        Assert.Contains(ev, e => e.Kind == RaceEventKind.Hit && e.Hit == RaceHit.Spin);
    }

    [Fact]
    public void Vulkan_Acht_Bruecke_ueber_der_eigenen_Strecke_trennt_die_Ebenen()
    {
        var t = RaceTracks.ThemePark();
        // Kreuzungsstelle suchen: zwei weit auseinanderliegende Stellen, die im Raum fast zusammenfallen.
        int n = t.SampleCount;
        (float SLow, float SHigh, float Dist) best = (0, 0, float.MaxValue);
        for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++)
            {
                float si = i * t.Length / n, sj = j * t.Length / n;
                if (MathF.Abs(t.Delta(si, sj)) < 100f) continue;
                float d = Vector2.Distance(t.Sample(i), t.Sample(j));
                if (d < best.Dist) best = t.HeightAt(si) < t.HeightAt(sj) ? (si, sj, d) : (sj, si, d);
            }
        Assert.True(best.Dist < 3f, "die Acht kreuzt sich");
        Assert.True(t.HeightAt(best.SHigh) - t.HeightAt(best.SLow) >= RaceTrack.CrossingClearance);
        Assert.True(t.IsBridge(best.SHigh));

        // Zwei Wagen genau übereinander: Sie berühren sich nicht und bleiben jeder auf seiner Ebene.
        var sim = new RaceSimulation(t, new[] { RaceVehicleId.IceCream, RaceVehicleId.GarbageTruck }, humans: 1) { RubberBand = false };
        sim.SkipCountdown();
        sim.Teleport(0, best.SLow, 0f);
        sim.Teleport(1, best.SHigh, 0f);
        var c = new[] { Drive(), Drive() };
        var ev = new List<RaceEvent>();
        sim.Event += ev.Add;
        for (int i = 0; i < 40; i++) sim.Step(c, Dt);
        Assert.True(MathF.Abs(sim.Track.Delta(best.SLow, sim.Racers[0].S)) < 15f, "unten bleibt unten");
        Assert.True(MathF.Abs(sim.Track.Delta(best.SHigh, sim.Racers[1].S)) < 15f, "oben bleibt oben");
        Assert.True(sim.Racers[1].Height - sim.Racers[0].Height > 5f);
        Assert.DoesNotContain(ev, e => e.Kind == RaceEventKind.Hit);
    }

    public static IEnumerable<object[]> Tracks => RaceTracks.Playable.Select(t => new object[] { t });

    [Theory]
    [MemberData(nameof(Tracks))]
    public void Jede_Strecke_hat_Hoehe_und_lustige_Dinge(RaceTrackId id)
    {
        var t = RaceTracks.Create(id);
        Assert.True(t.HasHeight || t.Structures.Count > 0, "Hügel, Brücke oder Tunnel");
        var fun = t.Features.Select(f => f.Kind)
            .Where(k => k is TrackFeatureKind.Ramp or TrackFeatureKind.Bumper or TrackFeatureKind.Geyser or TrackFeatureKind.Sweeper or TrackFeatureKind.Drawbridge)
            .Distinct().Count();
        Assert.True(fun >= 3, $"{id}: nur {fun} Arten lustiger Dinge");
        // Schanzen liegen nicht in Tunneln oder auf Abkürzungs-Einfahrten.
        foreach (var f in t.Features.Where(f => f.Kind == TrackFeatureKind.Ramp))
            Assert.False(t.IsTunnel(f.At * t.Length));
        // Brücken und Tunnel liegen innerhalb der Runde und nicht über der Startlinie.
        foreach (var st in t.Structures) Assert.True(st.From > 0f && st.To < 1f && st.From < st.To);
    }
}
