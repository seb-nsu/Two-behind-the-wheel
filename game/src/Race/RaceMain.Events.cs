using Godot;
using ZweiAmSteuer.Core.Race;
using ZweiAmSteuer.Run;
using ZweiAmSteuer.UI;
using ZweiAmSteuer.World;
using NVec2 = System.Numerics.Vector2;

namespace ZweiAmSteuer.Race;

/// <summary>Was im Rennen passiert, als Einblendung, Ton, Wackeln und Effekt. Online kommen die Ereignisse vom Host.</summary>
public partial class RaceMain
{
    private double _lastShotSound;

    /// <summary>Ereignis der eigenen Simulation; der Host reicht es an den Gast weiter.</summary>
    private void OnSimEvent(RaceEvent e)
    {
        if (_net == NetRole.Host) _netEvents.Add(e);
        OnRaceEvent(e);
    }

    private void OnRaceEvent(RaceEvent e)
    {
        var sim = _sim;
        if (sim == null) return;
        CountForTest(e);
        Effects(sim, e);
        switch (e.Kind)
        {
            case RaceEventKind.CountdownTick: _sfx.Play(SfxId.TimerTick); break;
            case RaceEventKind.Go: _sfx.Play(SfxId.Horn); break;
            case RaceEventKind.ItemUsed when e.Item == RaceItem.Ticket:
                foreach (var v in _views) v.Hud.Flash(Loc.F("RACE_TICKET_FOR", NameOf(sim, sim.Order[0].Index)));
                break;
        }
        foreach (var v in _views) ForView(sim, v, e);
    }

    private static string NameOf(RaceSimulation sim, int i) => i >= 0 && i < sim.Racers.Count ? Loc.T(sim.Racers[i].Spec.NameKey) : "";

    /// <summary>Einblendungen und Töne aus der Sicht eines Wagens.</summary>
    private void ForView(RaceSimulation sim, RaceView v, RaceEvent e)
    {
        var car = sim.Racers[v.Car];
        bool me = e.Racer == v.Car, byMe = e.Other == v.Car;
        float Away() => (new NVec2(e.Position.X, e.Position.Y) - car.Position).Length();
        void Say(string text, double seconds = 1.4) => v.Hud.Flash(text, seconds);
        switch (e.Kind)
        {
            case RaceEventKind.StartBoost when me: Say(Loc.T("RACE_START_BOOST")); _sfx.Play(SfxId.PerfectReload); break;
            case RaceEventKind.Stalled when me: Say(Loc.T("RACE_STALLED")); _sfx.Play(SfxId.Jam); break;
            case RaceEventKind.ItemGot when me: _sfx.Play(SfxId.CardLock); break;
            case RaceEventKind.ItemUsed when me: _sfx.Play(SfxId.SoftServe); break;
            case RaceEventKind.Hit when me:
                Say(Loc.T("RACE_HIT_" + e.Hit.ToString().ToUpperInvariant()));
                v.Shake(1f);
                _sfx.Play(e.Hit switch { RaceHit.Freeze => SfxId.Shatter, RaceHit.Blind => SfxId.GullScreech, RaceHit.Slow => SfxId.Splash, _ => SfxId.RamHit });
                break;
            case RaceEventKind.Hit when byMe:
                Say(Loc.F("RACE_YOU_HIT", NameOf(sim, e.Racer)), 1.0);
                _sfx.Play(SfxId.Pop);
                break;
            case RaceEventKind.Blocked when me || byMe: Say(Loc.T("RACE_BLOCKED"), 1.0); break;
            case RaceEventKind.LapDone when me: Say(Loc.F("RACE_LAP", car.Lap, sim.Laps)); _sfx.Play(SfxId.LevelUp); break;
            case RaceEventKind.FinalLap when me: Say(Loc.T("RACE_FINAL_LAP"), 2.0); break;
            case RaceEventKind.Finished when me:
                Say(Loc.F("RACE_FINISHED", car.Place), 3.0);
                _sfx.Play(car.Place == 1 ? SfxId.MotifVictory : SfxId.Delivered);
                break;
            case RaceEventKind.PerkFull when me: Say(Loc.T(car.Spec.PerkKey + "_FULL")); _sfx.Play(SfxId.TeamSpirit); break;
            case RaceEventKind.PerkUsed when me: _sfx.Play(SfxId.Swap); break;
            case RaceEventKind.SpecialReady when me: Say(Loc.T(car.Spec.SpecialKey) + " " + Loc.T("RACE_SPECIAL_READY"), 1.0); _sfx.Play(SfxId.Special); break;
            case RaceEventKind.SpecialFired when me: _sfx.Play(car.Spec.Special == RaceSpecial.FoamFlood ? SfxId.Splash : SfxId.Explosion); break;
            case RaceEventKind.AreaLanded or RaceEventKind.Foam when Away() < 30f: v.Shake(0.5f); break;
            case RaceEventKind.BoostPad when me: _sfx.Play(SfxId.Swap); break;
            case RaceEventKind.CastleBroken when me: _sfx.Play(SfxId.Pop); v.Shake(0.25f); break;
            case RaceEventKind.DriftTurbo when me: Say(Loc.T("DRIFT_TURBO"), 0.8); break;
            case RaceEventKind.Shortcut when me && car.OnShortcut:
                Say(Loc.T("RACE_SHORTCUT_" + sim.Track.Shortcuts[car.Shortcut].Key), 1.2);
                _sfx.Play(SfxId.Swap);
                break;
            // Strecken mit Höhe und lustige Streckendinge (10.12.2026)
            case RaceEventKind.Trick when me: Say(Loc.T("RACE_TRICK"), 0.6); _sfx.Play(SfxId.Swap); break;
            case RaceEventKind.TrickLanded when me: Say(Loc.T("RACE_TRICK_LANDED"), 0.8); _sfx.Play(SfxId.PerfectReload); break;
            case RaceEventKind.Landed when me: v.Shake(0.35f); _sfx.Play(SfxId.Shockwave); break;
            case RaceEventKind.Launched when me: Say(Loc.T("RACE_LAUNCHED"), 0.9); v.Shake(0.5f); break;
            case RaceEventKind.Bounce when me: Say(Loc.T("RACE_BOUNCE"), 0.6); _sfx.Play(SfxId.Pop); break;
            case RaceEventKind.Splash when me: Say(Loc.T("RACE_SPLASH"), 1.4); _sfx.Play(SfxId.Splash); v.Shake(0.6f); break;
            case RaceEventKind.GeyserBurst when Away() < 40f: _sfx.Play(SfxId.Splash); break;
            case RaceEventKind.BridgeOpening:
                // Nur warnen, wer gerade auf die Klappbrücke zufährt.
                foreach (var o in sim.Objects)
                {
                    if (o.Kind != TrackFeatureKind.Drawbridge) continue;
                    if (sim.Track.Delta(car.S, o.S) is > 0f and < 120f) { Say(Loc.T("RACE_BRIDGE_OPENING"), 1.2); _sfx.Play(SfxId.Chime); }
                }
                break;
            // Schüsse (30.12.2026)
            case RaceEventKind.ShotFired when me || Away() < 25f:
                // Sechs Türme gleichzeitig: Töne ausdünnen, sonst rauscht es nur.
                double now = Time.GetTicksMsec() / 1000.0;
                if (!me && now - _lastShotSound < 0.12) break;
                _lastShotSound = now;
                _sfx.Play(SfxId.SoftServe);
                break;
            case RaceEventKind.ShotHit when byMe: _sfx.Play(SfxId.Pop); break;
            case RaceEventKind.ShotHit when me: v.Shake(0.15f); break;
            case RaceEventKind.TrapShot when me: Say(Loc.T("RACE_TRAP_SHOT"), 0.8); _sfx.Play(SfxId.Pop); break;
        }
    }

    /// <summary>Sichtbare Wirkung an der Strecke: Spritzer, Brocken, Einschläge.</summary>
    private void Effects(RaceSimulation sim, RaceEvent e)
    {
        if (_world == null || _test) return;
        Vector3 At(float up) => new(e.Position.X, HeightNear(sim, e) + up, e.Position.Y);
        switch (e.Kind)
        {
            case RaceEventKind.ShotHit: LightEffects.AddDebris(_world, At(1.2f), 1.6f, HudStyle.Pink, spikes: false); break;
            case RaceEventKind.TrapShot: LightEffects.AddDebris(_world, At(0.4f), 3f, HudStyle.Cream, spikes: false); break;
            case RaceEventKind.CastleBroken: LightEffects.AddDebris(_world, At(0.6f), 3f, RaceTheme.For(sim.Track.Id).Ground.Darkened(0.1f), spikes: false); break;
            case RaceEventKind.BoxBroken or RaceEventKind.ItemGot when e.Racer >= 0:
                LightEffects.AddDebris(_world, CarAt(sim, e.Racer, 1.2f), 2.2f, HudStyle.Sky, spikes: false);
                break;
            case RaceEventKind.Hit when e.Racer >= 0:
                var color = e.Hit switch { RaceHit.Freeze => HudStyle.Sky, RaceHit.Blind or RaceHit.Slow => Colors.White, RaceHit.Stop => HudStyle.Gold, _ => HudStyle.Orange };
                LightEffects.AddDebris(_world, CarAt(sim, e.Racer, 1.4f), 3.2f, color, spikes: false);
                break;
            case RaceEventKind.AreaLanded:
                LightEffects.AddPunch(_world, At(0f), 5f, HudStyle.Pink);
                LightEffects.AddDebris(_world, At(0.5f), 6f, HudStyle.Pink, spikes: false);
                break;
            case RaceEventKind.Splash: LightEffects.AddDebris(_world, At(0.5f), 5f, HudStyle.Sky, spikes: false); break;
            case RaceEventKind.TrickLanded or RaceEventKind.Landed when e.Racer >= 0:
                LightEffects.AddDebris(_world, CarAt(sim, e.Racer, 0.2f), 2.4f, e.Kind == RaceEventKind.TrickLanded ? HudStyle.Gold : new Color(0.8f, 0.76f, 0.68f), spikes: false);
                break;
        }
    }

    private static Vector3 CarAt(RaceSimulation sim, int car, float up)
    {
        var r = sim.Racers[car];
        return new Vector3(r.Position.X, r.Height + up, r.Position.Y);
    }

    /// <summary>Höhe am Ort des Ereignisses; der beteiligte Wagen kennt sie am besten (Brücken über der eigenen Strecke).</summary>
    private static float HeightNear(RaceSimulation sim, RaceEvent e)
    {
        if (e.Racer >= 0 && (sim.Racers[e.Racer].Position - new NVec2(e.Position.X, e.Position.Y)).Length() < 12f) return sim.Racers[e.Racer].Ground;
        return sim.Track.HeightAt(sim.Track.Project(new NVec2(e.Position.X, e.Position.Y)).S);
    }
}
