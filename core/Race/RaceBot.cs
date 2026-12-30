using System;
using System.Numerics;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;

namespace ZweiAmSteuer.Core.Race;

/// <summary>
/// Computer-Fahrer für den Rennmodus. Fährt eine eigene Spur, driftet in Kurven für den Turbo, weicht Fallen und
/// Sandburgen aus, sucht seinen Heimboden und setzt Sonderkarten mit einfachen Regeln ein. Dient auch als Autopilot
/// in Tests und nach dem Zieleinlauf.
/// </summary>
public sealed class RaceBot
{
    private readonly DeterministicRandom _rng;
    private float _lane;
    private float _laneTimer;
    private float _itemDelay;
    private float _driftHold;
    // Abkürzungen: je Abzweig einmal pro Anfahrt entscheiden, ob er genommen wird.
    private bool[] _decided = System.Array.Empty<bool>();
    private bool[] _take = System.Array.Empty<bool>();

    public RaceBot(uint seed, float skill = 1f)
    {
        _rng = new DeterministicRandom(seed);
        Skill = Math.Clamp(skill, 0.5f, 1.2f);
        _lane = _rng.Range(-0.5f, 0.5f);
    }

    /// <summary>1 = sauber, weniger = mehr Fehler in der Linie.</summary>
    public float Skill { get; }

    public RaceControls Decide(RaceSimulation sim, int index, float dt)
    {
        var r = sim.Racers[index];
        var track = sim.Track;
        if (sim.Phase == RacePhase.Countdown)
        {
            // Kaltstart: Gas im richtigen Moment.
            bool gas = sim.CountdownLeft < RaceSimulation.StartBoostWindow * (0.6f + 0.4f * Skill) && sim.CountdownLeft > 0.05f;
            return new RaceControls(new DriverControls(0f, gas ? 1f : 0f, 0f, false, false), default, false, false, false);
        }

        if (r.Airborne)
        {
            // In der Luft: geradeaus halten und (meistens) einen Trick machen.
            bool trick = !r.Trick && r.AirTime > 0.08f && _rng.Range(0f, 1f) < 0.5f * Skill;
            var fwd = track.DirectionAt(r.S + 6f);
            float d = RaceTrack.WrapAngle(RaceSimulation.ArcadeAngle(fwd) - r.Heading);
            return new RaceControls(new DriverControls(Math.Clamp(-d * 2f, -1f, 1f), 1f, 0f, trick, false), default, false, false, false);
        }

        _laneTimer -= dt;
        if (_laneTimer <= 0f)
        {
            _laneTimer = _rng.Range(2f, 5f);
            _lane = Math.Clamp(_lane + _rng.Range(-0.35f, 0.35f), -0.6f, 0.6f);
        }

        float speed = r.Model.Speed;
        float look = 7f + speed * 0.45f;
        float targetS = r.S + look;
        float lateral = PreferredLateral(sim, r, targetS);
        var target = ShortcutTarget(sim, r, look) ?? track.ToWorld(targetS, lateral);

        var toTarget = target - r.Position;
        float desired = RaceSimulation.ArcadeAngle(toTarget);
        float diff = RaceTrack.WrapAngle(desired - r.Heading);
        // Positiver Winkel = links; Lenkung positiv = rechts.
        float steer = Math.Clamp(-diff * 2.6f, -1f, 1f);

        float turn = MathF.Abs(track.TurnAhead(r.S + 4f, 26f));
        float throttle = 1f, brake = 0f;
        if (turn > 0.9f && speed > r.Spec.Tuning.MaxSpeed * 0.8f) { throttle = 0f; brake = 0.3f; }

        // Driften in Kurven, loslassen sobald geladen und die Kurve endet.
        bool drift = false;
        if (r.Model.IsDrifting)
        {
            _driftHold += dt;
            drift = !(r.Model.DriftCharged && (turn < 0.35f || _driftHold > 2.6f));
            if (MathF.Abs(diff) > 0.9f) drift = false;
        }
        else
        {
            _driftHold = 0f;
            drift = turn > 0.55f && MathF.Abs(steer) > 0.35f && speed > r.Spec.Tuning.DriftMinSpeed + 2f && Skill > 0.7f;
        }

        var (useItem, aim) = DecideItem(sim, r, dt);
        bool special = r.SpecialCharge >= 1f && WantsSpecial(sim, r);
        bool perk = r.Spec.Perk == HomePerk.GrassCatcher && r.PerkMeter >= 1f && turn < 0.4f;
        if (r.Finished) { useItem = false; special = false; }
        // Beim Werfen zielt der Bot mit der Karte, sonst mit dem Turm.
        bool fire = false;
        if (!useItem && !special) (fire, aim) = DecideShot(sim, r, dt);
        return new RaceControls(new DriverControls(steer, throttle, brake, drift, false), aim, useItem, special, perk, fire);
    }

    private float _aimError;
    private float _aimTimer;
    private float _burst;

    /// <summary>
    /// Computer-Schütze: nur auf Ziele voraus oder knapp dahinter, in kurzen Salven und mit Streuung, damit er lästig
    /// ist, aber keine Maschine. Auch allein nutzbar, wenn der Beifahrer ein Computer ist.
    /// </summary>
    public (bool Fire, Vector2 Aim) DecideShot(RaceSimulation sim, Racer r, float dt)
    {
        if (!sim.ShotsEnabled || r.Finished || sim.Phase != RacePhase.Running) return (false, default);
        _aimTimer -= dt;
        _burst -= dt;
        if (_aimTimer <= 0f)
        {
            _aimTimer = _rng.Range(0.4f, 0.9f);
            _aimError = _rng.Range(-0.28f, 0.28f) / Skill;
        }
        if (_burst < -1.6f) _burst = _rng.Range(0.6f, 1.2f);
        Racer? best = null;
        float bestScore = 32f;
        foreach (var o in sim.Racers)
        {
            if (o == r || o.Finished || o.Disabled || !RaceSimulation.SameLevel(o.Height, r.Height, 3f)) continue;
            var d = o.Position - r.Position;
            float len = d.Length();
            // Nach hinten wird nur geschossen, wer direkt am Heck klebt.
            float score = Vector2.Dot(d, r.Forward) >= 0f ? len : len * 2.5f;
            if (score < bestScore) { bestScore = score; best = o; }
        }
        if (best == null) return (false, default);
        var to = best.Position - r.Position;
        float t = to.Length() / RaceSimulation.ShotSpeed;
        to += (best.Velocity - r.Velocity) * t;
        float c = MathF.Cos(_aimError), s = MathF.Sin(_aimError);
        return (_burst > 0f, new Vector2(to.X * c - to.Y * s, to.X * s + to.Y * c));
    }

    /// <summary>Spur: eigene Grundspur, Heimboden suchen, Hindernissen und Fallen ausweichen.</summary>
    private float PreferredLateral(RaceSimulation sim, Racer r, float targetS)
    {
        var track = sim.Track;
        float half = track.HalfWidth - r.Radius - 0.5f;
        float lat = _lane * half;

        // Heimboden in Reichweite? Dann hinüber (z. B. Mäher auf die Liegewiese).
        for (float probe = -half; probe <= half; probe += half / 2f)
        {
            if (r.Spec.IsHomeSurface(track.SurfaceAt(targetS, probe)) && !r.Spec.IsHomeSurface(track.SurfaceAt(targetS, lat)))
            {
                lat = probe;
                break;
            }
        }
        // Fremdes Wasser und Rasen meiden, wenn es daneben besser geht.
        if (!r.Spec.IsHomeSurface(track.SurfaceAt(targetS, lat)) && RaceSimulation.SurfaceFactor(track.SurfaceAt(targetS, lat)) < 0.81f)
        {
            float best = lat, bestF = RaceSimulation.SurfaceFactor(track.SurfaceAt(targetS, lat));
            for (float probe = -half; probe <= half; probe += half / 3f)
            {
                var s = track.SurfaceAt(targetS, probe);
                float f = r.Spec.IsHomeSurface(s) ? 1.1f : RaceSimulation.SurfaceFactor(s);
                if (f > bestF + 0.01f) { bestF = f; best = probe; }
            }
            lat = best;
        }

        // Ausweichen: Fallen, aktive Sandburgen und Krabben auf den nächsten Metern.
        float avoid = 0f;
        foreach (var t in sim.Traps)
            avoid += Dodge(track, r, t.Position, t.Radius + r.Radius + 0.8f, lat);
        foreach (var o in sim.Objects)
        {
            if (!o.Active || o.Shortcut >= 0) continue;
            if (o.Kind == TrackFeatureKind.SandCastle && r.Spec.Perk != HomePerk.ScrapCrusher)
                avoid += Dodge(track, r, o.Position, o.Radius + r.Radius + 0.8f, lat);
            else if (o.Kind == TrackFeatureKind.Crab && r.Spec.Perk != HomePerk.ScrapCrusher)
                avoid += Dodge(track, r, o.Position, o.Radius + r.Radius + 1.5f, lat);
            else if (o.Kind == TrackFeatureKind.Bumper)
                avoid += Dodge(track, r, o.Position, o.Radius + r.Radius + 1f, lat);
            else if (o.Kind == TrackFeatureKind.Geyser && (o.Erupting || o.Warning > 0.3f || Skill < 0.8f))
                avoid += Dodge(track, r, o.Position, o.Radius + r.Radius + 1f, lat);
            else if (o.Kind == TrackFeatureKind.Sweeper && Skill >= 0.9f)
            {
                // Gute Fahrer weichen der Armspitze aus (wo sie gerade ist); schwächere fahren einfach durch.
                var tip = o.Position + RaceSimulation.ArcadeDir(o.Angle) * o.Reach * 0.8f;
                avoid += Dodge(track, r, tip, r.Radius + 2f, lat);
            }
            else if (o.Kind == TrackFeatureKind.Ramp && Skill >= 0.8f)
            {
                // Schanzen ansteuern: Sprung mit Trick gibt Turbo.
                float ahead = track.Delta(r.S, o.S);
                if (ahead > 6f && ahead < 32f && MathF.Abs(o.Lateral - lat) < 5f) lat = o.Lateral;
            }
            else if (o.Kind == TrackFeatureKind.ItemRow && r.Item == RaceItem.None)
            {
                // Ohne Karte gezielt in eine Kühlbox.
                var pr = track.Project(o.Position, r.Hint);
                float ahead = track.Delta(r.S, pr.S);
                if (ahead > 4f && ahead < 30f && MathF.Abs(pr.Lateral - lat) < 4f) lat = pr.Lateral;
            }
        }
        return Math.Clamp(lat + avoid, -half, half);
    }

    /// <summary>
    /// Ziel auf oder vor einer Abkürzung. Bots nehmen sie, wenn sie für ihren Wagen schneller ist (fremder Boden zählt mit)
    /// und meistens, aber nicht immer, damit Rennen verschieden ausgehen.
    /// </summary>
    private Vector2? ShortcutTarget(RaceSimulation sim, Racer r, float look)
    {
        var track = sim.Track;
        int n = track.Shortcuts.Count;
        if (n == 0) return null;
        if (_decided.Length != n) { _decided = new bool[n]; _take = new bool[n]; }
        if (r.OnShortcut)
        {
            var sc = track.Shortcuts[r.Shortcut];
            float along = sc.Project(r.Position).Along;
            float a = along + look;
            if (a > sc.Length) return track.ToWorld(sc.ToS + (a - sc.Length), 0f);
            // Kistenstapel auf der Abkürzung umfahren (der Müllwagen walzt sie platt).
            float lat = 0f, half = sc.HalfWidth - r.Radius - 0.3f;
            if (r.Spec.Perk != HomePerk.ScrapCrusher)
                foreach (var o in sim.Objects)
                {
                    if (o.Shortcut != r.Shortcut || !o.Active) continue;
                    float ahead = o.Along - along;
                    float clear = o.Radius + r.Radius + 0.8f;
                    if (ahead < -2f || ahead > 26f || MathF.Abs(o.Lateral - lat) >= clear) continue;
                    float side = o.Lateral > 0f ? -1f : 1f;
                    if (MathF.Abs(o.Lateral + side * clear) > half) side = -side;
                    lat = o.Lateral + side * clear;
                }
            return sc.ToWorld(MathF.Min(a, sc.Length), Math.Clamp(lat, -half, half));
        }
        for (int k = 0; k < n; k++)
        {
            var sc = track.Shortcuts[k];
            float d = track.Delta(r.S, sc.FromS);
            if (d < -6f || d > look + 40f) { _decided[k] = false; continue; }
            if (!_decided[k])
            {
                _decided[k] = true;
                _take[k] = sc.Fits(r.Radius) && Saves(track, r, sc) && _rng.Range(0f, 1f) < 0.8f + 0.15f * (Skill - 0.8f);
            }
            if (!_take[k]) continue;
            if (d > look) return track.ToWorld(r.S + look, sc.Side * (track.HalfWidth - r.Radius - 0.5f));
            return sc.PointAt(MathF.Max(8f, look + 4f - MathF.Max(0f, d)));
        }
        return null;
    }

    /// <summary>Spart die Abkürzung für diesen Wagen Zeit? Vergleicht Weg geteilt durch Bodentempo auf beiden Linien.</summary>
    public static bool Saves(RaceTrack track, Racer r, TrackShortcut sc)
    {
        float main = 0f;
        for (float s = 0f; s < sc.MainSpan; s += 5f)
        {
            var surf = track.SurfaceAt(sc.FromS + s, 0f);
            main += 5f / (r.Spec.IsHomeSurface(surf) ? 1f : RaceSimulation.SurfaceFactor(surf));
        }
        float cut = sc.Length / (r.Spec.IsHomeSurface(sc.Surface) ? 1f : RaceSimulation.SurfaceFactor(sc.Surface));
        return cut < main * 0.995f;
    }

    private static float Dodge(RaceTrack track, Racer r, Vector2 pos, float clearance, float lat)
    {
        var pr = track.Project(pos, r.Hint);
        float ahead = track.Delta(r.S, pr.S);
        if (ahead < 0f || ahead > 28f) return 0f;
        float gap = lat - pr.Lateral;
        if (MathF.Abs(gap) >= clearance) return 0f;
        float side = gap >= 0f ? 1f : -1f;
        if (MathF.Abs(pr.Lateral + side * clearance) > track.HalfWidth - r.Radius) side = -side;
        return side * (clearance - MathF.Abs(gap));
    }

    private (bool Use, Vector2 Aim) DecideItem(RaceSimulation sim, Racer r, float dt)
    {
        if (r.Item == RaceItem.None || r.ItemRoll > 0f) { _itemDelay = _rng.Range(0.3f, 1.5f); return (false, default); }
        _itemDelay -= dt;
        if (_itemDelay > 0f) return (false, default);
        var track = sim.Track;
        Racer? ahead = null, behind = null;
        float aheadD = float.MaxValue, behindD = float.MaxValue;
        foreach (var o in sim.Racers)
        {
            if (o == r) continue;
            float d = track.Delta(r.S, o.S);
            if (d > 0f && d < aheadD) { aheadD = d; ahead = o; }
            if (d < 0f && -d < behindD) { behindD = -d; behind = o; }
        }
        float turn = MathF.Abs(track.TurnAhead(r.S, 30f));
        bool use = r.Item switch
        {
            RaceItem.Espresso => turn < 0.3f,
            RaceItem.Sunscreen => true,
            RaceItem.Gulls or RaceItem.Ticket => r.Place > 1,
            RaceItem.FizzBomb => ahead != null && aheadD < 35f && turn < 0.4f,
            RaceItem.Cream or RaceItem.GnomeCrew => behind != null && behindD < 22f,
            _ => false,
        };
        if (!use && _itemDelay < -12f) use = true; // nicht ewig horten
        if (!use) return (false, default);
        _itemDelay = 0.5f;
        var aim = r.Item is RaceItem.Cream or RaceItem.GnomeCrew ? -r.Forward : (ahead != null ? ahead.Position - r.Position : r.Forward);
        return (true, aim);
    }

    private static bool WantsSpecial(RaceSimulation sim, Racer r)
    {
        foreach (var o in sim.Racers)
        {
            if (o == r) continue;
            float d = sim.Track.Delta(r.S, o.S);
            bool good = r.Spec.Special == RaceSpecial.Bouquet ? d < -3f && d > -18f : d > 3f && d < 30f;
            if (good) return true;
        }
        return false;
    }
}
