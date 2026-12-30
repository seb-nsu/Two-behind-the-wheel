using System;
using System.Collections.Generic;
using System.Numerics;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;

namespace ZweiAmSteuer.Core.Race;

public enum RacePhase : byte
{
    Countdown,
    Running,
    Finished,
}

/// <summary>
/// Rennmodus (GDD 12.2), komplett enginefrei: Fahren mit dem Arcade-Modell der Kampagne, Bande, Remplern,
/// Windschatten, Böden mit Heimvorteil, Sonderkarten aus Kühlboxen, Sonderwaffen und Streckenhindernisse.
/// Godot zeichnet nur und liefert die Eingaben. So lässt sich ein ganzes Rennen mit Bots im Test fahren.
/// </summary>
public sealed partial class RaceSimulation
{
    public const float CountdownTime = 3f;
    /// <summary>Gas in diesem Fenster vor dem Start gibt den Kaltstart-Turbo, länger vorher würgt ab.</summary>
    public const float StartBoostWindow = 0.6f;
    public const float StallAfter = 1.5f;
    /// <summary>Abstand der Startplätze in Fahrtrichtung (Bot-Tests 07.12.2026: 5 m auf 3 m verkürzt).</summary>
    public const float GridSpacing = 3f;
    /// <summary>Limousine auf Asphalt: etwas schneller, auf ihrer Heimstrecke deutlich (Bot-Tests 07.12.2026: vorher überall +4 %).</summary>
    public const float BoulevardAsphaltBonus = 1.015f;
    public const float BoulevardHomeTrackBonus = 1.03f;
    /// <summary>Tempo des Mähers auf Rasen seiner Heimstrecke.</summary>
    public const float GrassHomeTrackBonus = 1.08f;
    /// <summary>Nach dem Zieleinlauf des letzten Menschen bekommen die Bots noch so lange Zeit.</summary>
    public const float FinishGrace = 12f;

    // Ladung der Sonderwaffe (1 = bereit), nur über Zusammenspiel (GDD 12.2). Nach den Bot-Tests vom 07.12.2026 verdoppelt:
    // Bots haben sie so rund dreimal je Rennen bereit, vorher kaum einmal.
    public const float ChargeDriftTurbo = 0.16f;
    public const float ChargeHit = 0.36f;
    public const float ChargeOvertake = 0.06f;

    private readonly DeterministicRandom _rng;
    private readonly List<Racer> _racers = new();
    private readonly List<Racer> _order = new();
    private float _countdown = CountdownTime;
    private int _lastTick = 4;
    private float _graceLeft = -1f;
    private readonly int _humans;

    public RaceSimulation(RaceTrack track, IReadOnlyList<RaceVehicleId> vehicles, int humans, int laps = 3, uint seed = 1)
    {
        if (vehicles.Count < 1) throw new ArgumentException("Mindestens ein Wagen", nameof(vehicles));
        Track = track;
        Laps = laps;
        _rng = new DeterministicRandom(seed);
        for (int i = 0; i < vehicles.Count; i++)
            _racers.Add(new Racer(i, RaceVehicles.Get(vehicles[i]), i < humans));
        _humans = Math.Clamp(humans, 0, vehicles.Count);
        PlaceOnGrid();
        InitTrackObjects();
        UpdateStandings(initial: true);
    }

    public RaceTrack Track { get; }
    public int Laps { get; }
    public RacePhase Phase { get; private set; } = RacePhase.Countdown;
    /// <summary>Rennzeit seit dem Start (ohne Countdown).</summary>
    public float Time { get; private set; }
    public float CountdownLeft => _countdown;
    public IReadOnlyList<Racer> Racers => _racers;
    /// <summary>Wagen in Platzierungsreihenfolge.</summary>
    public IReadOnlyList<Racer> Order => _order;

    /// <summary>Gummiband für Bots (aus = gleiche Bedingungen, z. B. im Bot-Vergleich).</summary>
    public bool RubberBand { get; set; } = true;

    public event Action<RaceEvent>? Event;

    private void Raise(RaceEventKind kind, int racer, int other = -1, RaceItem item = RaceItem.None, Vector2 pos = default, RaceHit hit = RaceHit.Spin)
    {
        // Beim Nachrechnen des eigenen Wagens (Gast) keine Ereignisse, die kommen verlässlich vom Host.
        if (!_silent) Event?.Invoke(new RaceEvent(kind, racer, other, item, pos, hit));
    }

    /// <summary>Startaufstellung: zwei Spalten hinter der Linie, Menschen hinten (Kart-Racer-Brauch: von hinten aufholen).</summary>
    private void PlaceOnGrid()
    {
        int n = _racers.Count;
        for (int slot = 0; slot < n; slot++)
        {
            // Menschen bekommen die hinteren Plätze, Bots die vorderen.
            var r = _racers[(slot + CountHumans()) % n];
            float s = -6f - slot * GridSpacing;
            float lat = (slot % 2 == 0 ? -1f : 1f) * Track.HalfWidth * 0.4f;
            var p = Track.ToWorld(s, lat);
            r.Position = p;
            r.Model.Heading = ArcadeAngle(Track.DirectionAt(s));
            r.Model.Velocity = Vector2.Zero;
            var proj = Track.Project(p, Track.HintAt(s));
            r.S = proj.S;
            r.Lateral = proj.Lateral;
            r.Hint = proj.Index;
            r.Lap = 0;
            r.Progress = r.S - Track.Length;
            r.Height = r.Ground = Track.GroundAt(r.S, r.Lateral);
        }
    }

    private int CountHumans()
    {
        int h = 0;
        foreach (var r in _racers) if (r.IsHuman) h++;
        return h;
    }

    /// <summary>Gierwinkel des Fahrmodells zu einer Richtung (−Z = 0, links positiv).</summary>
    public static float ArcadeAngle(Vector2 dir) => MathF.Atan2(-dir.X, -dir.Y);

    /// <summary>Ein Tick. <paramref name="controls"/> hat einen Eintrag je Wagen (Menschen und Bots).</summary>
    public void Step(ReadOnlySpan<RaceControls> controls, float dt)
    {
        if (dt <= 0f || Phase == RacePhase.Finished) return;
        if (Phase == RacePhase.Countdown)
        {
            StepCountdown(controls, dt);
            return;
        }

        Time += dt;
        for (int i = 0; i < _racers.Count; i++)
            StepRacer(_racers[i], i < controls.Length ? controls[i] : default, dt);
        ResolveRacerContacts();
        StepProjectiles(dt);
        StepShots(dt);
        StepTraps(dt);
        StepTrackObjects(dt);
        UpdateStandings(initial: false);
        CheckRaceEnd(dt);
    }

    private void StepCountdown(ReadOnlySpan<RaceControls> controls, float dt)
    {
        _countdown -= dt;
        int tick = (int)MathF.Ceiling(_countdown);
        if (tick < _lastTick && tick > 0)
        {
            _lastTick = tick;
            Raise(RaceEventKind.CountdownTick, tick);
        }
        for (int i = 0; i < _racers.Count; i++)
        {
            var r = _racers[i];
            bool gas = i < controls.Length && controls[i].Drive.Throttle > 0.5f;
            r.ThrottleHeld = gas ? r.ThrottleHeld + dt : 0f;
        }
        if (_countdown > 0f) return;

        Phase = RacePhase.Running;
        Raise(RaceEventKind.Go, -1);
        foreach (var r in _racers)
        {
            r.LapStartTime = 0f;
            if (r.ThrottleHeld <= 0f) continue;
            if (r.ThrottleHeld <= StartBoostWindow)
            {
                r.Model.Velocity = r.Forward * r.Spec.Tuning.MaxSpeed * 0.5f;
                r.Model.StartTurbo(1.2f);
                Raise(RaceEventKind.StartBoost, r.Index);
            }
            else if (r.ThrottleHeld >= StallAfter)
            {
                r.StopTime = 0.8f;
                Raise(RaceEventKind.Stalled, r.Index);
            }
        }
    }

    private void StepRacer(Racer r, RaceControls c, float dt)
    {
        TickTimers(r, dt);
        StepGun(r, c, dt);

        var drive = c.Drive;
        if (r.Disabled) drive = new DriverControls(0f, 0f, r.StopTime > 0f ? 1f : 0f, false, false);

        if (r.Airborne)
        {
            // In der Luft: Tempo bleibt, Lenken nur ein wenig, Drift-Taste = Trick.
            StepAirControl(r, drive, dt);
            r.PrevDrift = c.Drive.Drift;
            r.Position += r.Model.Velocity * dt;
            KeepOnTrack(r);
            StepVertical(r, dt);
            UpdateLap(r);
            StepPerk(r, c, dt);
            HandleButtons(r, c);
            return;
        }
        r.PrevDrift = c.Drive.Drift;

        r.Surface = r.OnShortcut ? Track.Shortcuts[r.Shortcut].Surface : Track.SurfaceAt(r.S, r.Lateral);
        bool home = r.OnHomeSurface;
        r.Model.Tuning = home ? r.HomeTuning : IsSand(r.Surface) ? r.SandTuning : r.NormalTuning;
        r.SpeedFactor = SpeedFactorFor(r, home);
        r.Model.ExternalSpeedMultiplier = r.SpeedFactor;

        bool wasTurbo = r.Model.IsTurbo;
        float driftTime = r.Model.DriftTime;
        r.Model.Step(drive, dt);
        if (!wasTurbo && r.Model.IsTurbo && r.WasDrifting && !r.Model.IsDrifting && driftTime >= r.Model.Tuning.DriftChargeTime)
        {
            AddCharge(r, ChargeDriftTurbo);
            Raise(RaceEventKind.DriftTurbo, r.Index);
        }
        r.WasDrifting = r.Model.IsDrifting;

        if (r.FreezeTime > 0f) r.Model.Velocity *= MathF.Exp(-6f * dt);
        else if (r.StopTime > 0f) r.Model.Velocity *= MathF.Exp(-7f * dt);
        else if (r.SpinTime > 0f)
        {
            r.Model.Velocity *= MathF.Exp(-1.6f * dt);
            r.VisualSpin += 13f * dt;
        }
        if (r.SpinTime <= 0f) r.VisualSpin = 0f;

        r.Position += r.Model.Velocity * dt;
        KeepOnTrack(r);
        StepVertical(r, dt);
        UpdateLap(r);
        StepPerk(r, c, dt);
        HandleButtons(r, c);
    }

    private void HandleButtons(Racer r, RaceControls c)
    {
        bool item = c.UseItem && !r.PrevItem;
        bool special = c.FireSpecial && !r.PrevSpecial;
        r.PrevItem = c.UseItem;
        r.PrevSpecial = c.FireSpecial;
        if (r.Disabled || r.Finished && !r.IsHuman) return;
        if (item) UseItem(r, c.Aim);
        if (special) FireSpecial(r, c.Aim);
    }

    private static void TickTimers(Racer r, float dt)
    {
        r.SpinTime = MathF.Max(0f, r.SpinTime - dt);
        r.FreezeTime = MathF.Max(0f, r.FreezeTime - dt);
        r.StopTime = MathF.Max(0f, r.StopTime - dt);
        r.BlindTime = MathF.Max(0f, r.BlindTime - dt);
        r.ShieldTime = MathF.Max(0f, r.ShieldTime - dt);
        r.BoostPadCooldown = MathF.Max(0f, r.BoostPadCooldown - dt);
        r.ItemRoll = MathF.Max(0f, r.ItemRoll - dt);
        r.SlowTime = MathF.Max(0f, r.SlowTime - dt);
        if (r.SlowTime <= 0f) r.SlowFactor = 1f;
    }

    /// <summary>Sand (tief oder fest): Reifen rutschen, wer vom Gas geht, wird schneller langsam (siehe <see cref="Racer.SandTuning"/>).</summary>
    public static bool IsSand(TrackSurface s) => s is TrackSurface.Sand or TrackSurface.PackedSand or TrackSurface.Gravel;

    /// <summary>Tempo auf festem Strandsand (gilt für alle Wagen).</summary>
    public const float PackedSandFactor = 0.96f;

    /// <summary>Tempo auf Kies- und Schotterwegen (Campingplatz, Kleingarten); rutschig wie fester Sand, für alle gleich.</summary>
    public const float GravelFactor = 0.97f;

    /// <summary>Bodenfaktoren für fremde Wagen. Der Heimboden bremst nicht (GDD 12.2).</summary>
    public static float SurfaceFactor(TrackSurface s) => s switch
    {
        TrackSurface.Sand => 0.82f,
        TrackSurface.Grass => 0.8f,
        TrackSurface.Water => 0.7f,
        TrackSurface.Boards => 0.78f,
        TrackSurface.Lava => 0.55f,
        TrackSurface.PackedSand => PackedSandFactor,
        TrackSurface.Gravel => GravelFactor,
        _ => 1f,
    };

    private float SpeedFactorFor(Racer r, bool home)
    {
        float f = home ? 1f : SurfaceFactor(r.Surface);
        if (home && r.Spec.Perk == HomePerk.Boulevard) f *= Track.Id == r.Spec.HomeTrack ? BoulevardHomeTrackBonus : BoulevardAsphaltBonus;
        // Der Mäher im eigenen Kleingarten: Rasen ist sein Revier (Bot-Rennen 30.12.2026: Er gewann dort nur 11 %).
        if (home && r.Spec.Perk == HomePerk.GrassCatcher && Track.Id == r.Spec.HomeTrack) f *= GrassHomeTrackBonus;
        f *= r.SlowFactor;
        if (r.ShieldTime > 0f) f *= 1.12f;
        f *= Slipstream(r);
        f *= SlopeFactor(r);
        if (RubberBand && !r.IsHuman) f *= RubberBandFactor(r);
        return f;
    }

    /// <summary>Windschatten: dicht hinter einem anderen Wagen +6 %; hinter der Limousine bremst stattdessen die Dosenkette.</summary>
    private float Slipstream(Racer r)
    {
        foreach (var o in _racers)
        {
            if (o == r || o.Shortcut != r.Shortcut) continue;
            float ahead = Track.Delta(r.S, o.S);
            if (ahead < 3f || ahead > 14f || MathF.Abs(o.Lateral - r.Lateral) > 2.6f) continue;
            return o.Spec.Perk == HomePerk.Boulevard ? 0.9f : 1.06f;
        }
        return 1f;
    }

    /// <summary>Bots weit vor dem besten Menschen fahren etwas langsamer, weit dahinter etwas schneller.</summary>
    private float RubberBandFactor(Racer bot)
    {
        float best = float.MinValue;
        foreach (var o in _racers) if (o.IsHuman && !o.Finished) best = MathF.Max(best, o.Progress);
        if (best == float.MinValue) return 1f;
        float diff = bot.Progress - best;
        return Math.Clamp(0.985f - diff / 1000f, 0.9f, 1.06f);
    }

    /// <summary>Bande: Wer über den Rand will, wird zurückgeschoben und verliert etwas Tempo. An Abzweigen geht es auf die Abkürzung.</summary>
    private void KeepOnTrack(Racer r)
    {
        float oldS = r.S;
        if (r.OnShortcut) StayOnShortcut(r);
        else StayOnMain(r);
        CountLapLine(r, oldS);
    }

    private void StayOnMain(Racer r)
    {
        var proj = Track.Project(r.Position, r.Hint);
        float limit = Track.HalfWidth - r.Radius;
        if (MathF.Abs(proj.Lateral) > limit)
        {
            if (TryEnterShortcut(r, proj)) return;
            var right = Track.RightAt(proj.S);
            float over = MathF.Abs(proj.Lateral) - limit;
            float sign = MathF.Sign(proj.Lateral);
            r.Position -= right * (over * sign);
            var v = r.Model.Velocity;
            float outward = Vector2.Dot(v, right) * sign;
            if (outward > 0f) v -= right * (outward * sign * 1.3f);
            r.Model.Velocity = v * 0.985f;
            proj = proj with { Lateral = sign * limit };
        }
        r.Hint = proj.Index;
        r.Lateral = proj.Lateral;
        r.S = proj.S;
    }

    /// <summary>Wagen drückt gegen die Bande genau an einem Abzweig, in den er passt: Er ist jetzt auf der Abkürzung.</summary>
    private bool TryEnterShortcut(Racer r, RaceTrack.Projection proj)
    {
        for (int k = 0; k < Track.Shortcuts.Count; k++)
        {
            var sc = Track.Shortcuts[k];
            if (!sc.Fits(r.Radius) || MathF.Sign(proj.Lateral) != sc.Side) continue;
            float d = Track.Delta(sc.FromS, proj.S);
            if (d < -4f || d > 30f) continue;
            var sp = sc.Project(r.Position);
            if (sp.Along > 30f || sp.Distance > sc.HalfWidth - r.Radius + 0.5f) continue;
            r.Shortcut = k;
            r.S = Track.Wrap(sc.MainS(sp.Along));
            r.Lateral = sp.Lateral;
            Raise(RaceEventKind.Shortcut, r.Index, pos: r.Position);
            return true;
        }
        return false;
    }

    private void StayOnShortcut(Racer r)
    {
        var sc = Track.Shortcuts[r.Shortcut];
        var sp = sc.Project(r.Position);
        // Am Anfang oder Ende zurück auf die Strecke, sobald der Wagen wieder innerhalb ihrer Banden steht.
        if (sp.Along < 8f || sp.Along > sc.Length - 14f)
        {
            var proj = Track.Project(r.Position, sp.Along < sc.Length / 2f ? sc.EntryHint : sc.ExitHint);
            if (MathF.Abs(proj.Lateral) <= Track.HalfWidth - r.Radius)
            {
                r.Shortcut = -1;
                r.Hint = proj.Index;
                r.Lateral = proj.Lateral;
                r.S = proj.S;
                return;
            }
        }
        float limit = sc.HalfWidth - r.Radius;
        if (MathF.Abs(sp.Lateral) > limit)
        {
            var right = sc.RightAt(sp.Along);
            float sign = MathF.Sign(sp.Lateral);
            r.Position -= right * ((MathF.Abs(sp.Lateral) - limit) * sign);
            var v = r.Model.Velocity;
            float outward = Vector2.Dot(v, right) * sign;
            if (outward > 0f) v -= right * (outward * sign * 1.3f);
            r.Model.Velocity = v * 0.985f;
            sp = sp with { Lateral = sign * limit };
        }
        r.Lateral = sp.Lateral;
        r.S = Track.Wrap(sc.MainS(sp.Along));
    }

    private void CountLapLine(Racer r, float oldS)
    {
        // Rundenwechsel über die Linie (vorwärts oder rückwärts).
        float L = Track.Length;
        if (oldS > L * 0.8f && r.S < L * 0.2f)
        {
            if (r.PassedFirstThird && r.PassedSecondThird)
            {
                r.Lap++;
                r.PassedFirstThird = r.PassedSecondThird = false;
                OnLapStarted(r);
            }
        }
        else if (oldS < L * 0.2f && r.S > L * 0.8f && r.Lap > 0 && !r.PassedFirstThird)
        {
            // Rückwärts über die Linie: Runde zurücknehmen, damit Hin- und Herfahren nichts bringt.
            r.Lap--;
            r.PassedFirstThird = r.PassedSecondThird = true;
        }
    }

    private void UpdateLap(Racer r)
    {
        float f = r.S / Track.Length;
        if (!r.PassedFirstThird && f > 0.3f && f < 0.4f) r.PassedFirstThird = true;
        if (r.PassedFirstThird && !r.PassedSecondThird && f > 0.63f && f < 0.73f) r.PassedSecondThird = true;
        r.Progress = (r.Lap - 1) * Track.Length + r.S;
        if (r.Lap == 0) r.Progress = r.S - Track.Length;
    }

    private void OnLapStarted(Racer r)
    {
        if (r.Lap <= 1) { r.LapStartTime = Time; return; }
        float lapTime = Time - r.LapStartTime;
        r.LapStartTime = Time;
        if (r.BestLap <= 0f || lapTime < r.BestLap) r.BestLap = lapTime;
        if (r.Lap > Laps)
        {
            if (r.Finished) return;
            r.Finished = true;
            r.FinishTime = Time;
            Raise(RaceEventKind.Finished, r.Index);
            return;
        }
        Raise(RaceEventKind.LapDone, r.Index);
        if (r.Lap == Laps) Raise(RaceEventKind.FinalLap, r.Index);
    }

    /// <summary>Heimvorteile, die laufend wirken (GDD 12.2).</summary>
    private void StepPerk(Racer r, RaceControls c, float dt)
    {
        bool perk = c.Perk && !r.PrevPerk;
        r.PrevPerk = c.Perk;
        bool home = r.OnHomeSurface;
        switch (r.Spec.Perk)
        {
            case HomePerk.GrassCatcher:
                if (home && r.Model.Speed > 6f && r.PerkMeter < 1f)
                {
                    r.PerkMeter = MathF.Min(1f, r.PerkMeter + 0.4f * dt);
                    if (r.PerkMeter >= 1f) Raise(RaceEventKind.PerkFull, r.Index);
                }
                if (perk && r.PerkMeter >= 1f && !r.Disabled)
                {
                    r.PerkMeter = 0f;
                    r.Model.StartTurbo(2.2f);
                    Raise(RaceEventKind.PerkUsed, r.Index);
                }
                break;
            case HomePerk.WaterTank:
                if (home && r.Model.Speed > 4f)
                {
                    r.PerkMeter = MathF.Min(1f, r.PerkMeter + 0.5f * dt);
                    AddCharge(r, 0.12f * dt);
                }
                else r.PerkMeter = MathF.Max(0f, r.PerkMeter - 0.2f * dt);
                break;
            case HomePerk.SandDrift:
                r.PerkMeter = home ? 1f : 0f;
                break;
            case HomePerk.AlleyRunner:
            case HomePerk.Boulevard:
                r.PerkMeter = home ? 1f : 0f;
                break;
        }
    }

    internal void AddCharge(Racer r, float amount)
    {
        if (r.SpecialCharge >= 1f) return;
        r.SpecialCharge = MathF.Min(1f, r.SpecialCharge + amount);
        if (r.SpecialCharge >= 1f) Raise(RaceEventKind.SpecialReady, r.Index);
    }

    /// <summary>Remplern: Wagen schieben sich nach Masse auseinander. Mit Lichtschutzfaktor dreht sich der andere.</summary>
    private void ResolveRacerContacts()
    {
        for (int i = 0; i < _racers.Count; i++)
        for (int j = i + 1; j < _racers.Count; j++)
        {
            var a = _racers[i];
            var b = _racers[j];
            // Über- und untereinander (Brücke, Sprung) berühren sich Wagen nicht.
            if (!SameLevel(a.Height, b.Height, 1.8f)) continue;
            var d = b.Position - a.Position;
            float min = a.Radius + b.Radius;
            float dist2 = d.LengthSquared();
            if (dist2 >= min * min || dist2 < 1e-6f) continue;
            float dist = MathF.Sqrt(dist2);
            var n = d / dist;
            float overlap = min - dist;
            float ma = a.Spec.Mass, mb = b.Spec.Mass;
            a.Position -= n * (overlap * mb / (ma + mb));
            b.Position += n * (overlap * ma / (ma + mb));
            float vrel = Vector2.Dot(b.Model.Velocity - a.Model.Velocity, n);
            if (vrel < 0f)
            {
                float j2 = -(1f + 0.35f) * vrel / (1f / ma + 1f / mb);
                a.Model.Velocity -= n * (j2 / ma);
                b.Model.Velocity += n * (j2 / mb);
            }
            if (a.ShieldTime > 0f && b.ShieldTime <= 0f) Hit(b, RaceHit.Spin, 1.0f, a);
            else if (b.ShieldTime > 0f && a.ShieldTime <= 0f) Hit(a, RaceHit.Spin, 1.0f, b);
        }
    }

    /// <summary>Treffer anwenden. Lichtschutzfaktor wehrt alles ab. Der Verursacher lädt seine Sonderwaffe.</summary>
    internal bool Hit(Racer target, RaceHit kind, float duration, Racer? by, float charge = ChargeHit)
    {
        if (target.Finished && target.IsHuman) return false;
        // Wer sich schon dreht oder festsitzt, wird nicht erneut getroffen (kein Dauer-Treffer beim Remplern).
        if (kind is RaceHit.Spin or RaceHit.Freeze or RaceHit.Stop && target.Disabled) return false;
        if (target.ShieldTime > 0f)
        {
            Raise(RaceEventKind.Blocked, target.Index, by?.Index ?? -1, pos: target.Position);
            return false;
        }
        switch (kind)
        {
            case RaceHit.Spin:
                target.SpinTime = MathF.Max(target.SpinTime, duration * target.Spec.SpinFactor);
                target.Model.CancelDrift();
                break;
            case RaceHit.Freeze:
                target.FreezeTime = MathF.Max(target.FreezeTime, duration);
                target.Model.CancelDrift();
                break;
            case RaceHit.Stop:
                target.StopTime = MathF.Max(target.StopTime, duration);
                target.Model.CancelDrift();
                break;
            case RaceHit.Blind:
                target.BlindTime = MathF.Max(target.BlindTime, duration);
                target.SlowTime = MathF.Max(target.SlowTime, duration);
                target.SlowFactor = MathF.Min(target.SlowFactor, 0.75f);
                break;
            case RaceHit.Slow:
                target.SlowTime = MathF.Max(target.SlowTime, duration);
                target.SlowFactor = MathF.Min(target.SlowFactor, 0.55f);
                break;
        }
        if (by != null && by != target) AddCharge(by, charge);
        Raise(RaceEventKind.Hit, target.Index, by?.Index ?? -1, pos: target.Position, hit: kind);
        return true;
    }

    private void UpdateStandings(bool initial)
    {
        var before = new int[_racers.Count];
        for (int i = 0; i < _racers.Count; i++) before[i] = _racers[i].Place;
        _order.Clear();
        _order.AddRange(_racers);
        _order.Sort((x, y) =>
        {
            if (x.Finished != y.Finished) return x.Finished ? -1 : 1;
            if (x.Finished) return x.FinishTime.CompareTo(y.FinishTime);
            return y.Progress.CompareTo(x.Progress);
        });
        for (int i = 0; i < _order.Count; i++) _order[i].Place = i + 1;
        if (initial) return;
        foreach (var r in _racers)
        {
            if (r.Place < before[r.Index] && !r.Finished)
            {
                AddCharge(r, ChargeOvertake);
                if (r.IsHuman) Raise(RaceEventKind.Overtake, r.Index);
            }
        }
    }

    private void CheckRaceEnd(float dt)
    {
        bool allDone = true, humansDone = true;
        foreach (var r in _racers)
        {
            if (!r.Finished) allDone = false;
            if (r.IsHuman && !r.Finished) humansDone = false;
        }
        if (allDone) { Phase = RacePhase.Finished; return; }
        // Reine Bot-Rennen (Bot-Simulation, Tests) laufen bis zum Schluss; die Gnadenfrist gilt nur nach Menschen.
        if (!humansDone || _humans == 0) return;
        if (_graceLeft < 0f) _graceLeft = FinishGrace;
        _graceLeft -= dt;
        if (_graceLeft > 0f) return;
        // Wer dann noch fährt, kommt nach Fortschritt ins Ziel (geschätzte Zeit).
        foreach (var r in _order)
        {
            if (r.Finished) continue;
            r.Finished = true;
            float left = Laps * Track.Length - r.Progress;
            r.FinishTime = Time + MathF.Max(0f, left) / MathF.Max(8f, r.Spec.Tuning.MaxSpeed * 0.8f);
        }
        UpdateStandings(initial: true);
        Phase = RacePhase.Finished;
    }

    /// <summary>
    /// Test- und Debug-Hilfe: Wagen auf eine Stelle der Strecke setzen. Normal gilt er danach als in Runde 1 (oder später);
    /// mit <paramref name="countCrossing"/> wird nur die Position gesetzt und der nächste Tick wertet sie wie gefahren.
    /// </summary>
    public void Teleport(int racer, float s, float lateral, bool countCrossing = false)
    {
        var r = _racers[racer];
        r.Position = Track.ToWorld(s, lateral);
        r.Model.Heading = ArcadeAngle(Track.DirectionAt(s));
        r.Shortcut = -1;
        r.Airborne = false;
        r.VerticalSpeed = 0f;
        r.Height = r.Ground = Track.GroundAt(s, lateral);
        if (countCrossing) return;
        var proj = Track.Project(r.Position, Track.HintAt(s));
        r.S = proj.S;
        r.Lateral = proj.Lateral;
        r.Hint = proj.Index;
        r.Lap = Math.Max(1, r.Lap);
        float f = r.S / Track.Length;
        r.PassedFirstThird = f > 0.4f;
        r.PassedSecondThird = f > 0.73f;
        UpdateLap(r);
    }

    /// <summary>Test-Hilfe: Countdown überspringen.</summary>
    public void SkipCountdown()
    {
        if (Phase != RacePhase.Countdown) return;
        _countdown = 0f;
        Phase = RacePhase.Running;
        Raise(RaceEventKind.Go, -1);
    }

    /// <summary>Test-Hilfe: Sonderkarte oder Ladung direkt geben.</summary>
    public void Give(int racer, RaceItem item, float charge = -1f)
    {
        var r = _racers[racer];
        r.Item = item;
        r.ItemCharges = item == RaceItem.Espresso ? 3 : 1;
        r.ItemRoll = 0f;
        if (charge >= 0f) r.SpecialCharge = charge;
    }
}
