using System;
using System.Numerics;
using ZweiAmSteuer.Core.Events;
using ZweiAmSteuer.Core.Input;

namespace ZweiAmSteuer.Core.Vehicle;

/// <summary>
/// Arcade-Fahrmodell auf der XZ-Ebene (GDD 5.1): hohe Haftung, kontrollierter Drift, Drift-Turbo.
/// Rein deterministisch und ohne Godot, damit es getestet und später beim Gast vorhergesagt werden kann
/// (Client-Side Prediction, GDD 15.2). Die Engine bewegt den Körper und meldet die Geschwindigkeit
/// nach Kollisionen über <see cref="Velocity"/> zurück.
/// <para>Koordinaten wie Godot: Gier <see cref="Heading"/> = 0 schaut nach −Z, positiv dreht nach links.
/// Vektoren sind (X, Z).</para>
/// </summary>
public sealed class ArcadeDriveModel
{
    private readonly GameplayEventBus? _bus;
    private float _boostTimer;
    private float _boostMultiplier = 1f;

    public ArcadeDriveModel(DriveTuning tuning, GameplayEventBus? bus = null)
    {
        Tuning = tuning;
        _bus = bus;
    }

    public DriveTuning Tuning { get; set; }

    public float Heading { get; set; }
    public Vector2 Velocity { get; set; }

    public bool IsDrifting { get; private set; }
    public float DriftTime { get; private set; }
    public bool DriftCharged => IsDrifting && DriftTime >= Tuning.DriftChargeTime;
    public float TurboTimeLeft { get; private set; }
    public bool IsTurbo => TurboTimeLeft > 0f;

    /// <summary>Drift-Turbo erlaubt (aus beim Reserve-Stottern, GDD 8.1).</summary>
    public bool DriftTurboEnabled { get; set; } = true;

    /// <summary>Tempo von außen (Schleim, Wasser, Sonnencreme …), 1 = neutral, bis 1,5 schneller. Turbo ist immun (GDD 5.1).</summary>
    public float ExternalSpeedMultiplier { get; set; } = 1f;
    /// <summary>Haftung von außen (Glibber einer Quallen-Pfütze): unter 1 rutscht der Wagen quer weiter.</summary>
    public float ExternalGripMultiplier { get; set; } = 1f;

    public Vector2 Forward => DirectionOf(Heading);
    public Vector2 Right => new(MathF.Cos(Heading), -MathF.Sin(Heading));
    public float ForwardSpeed => Vector2.Dot(Velocity, Forward);
    public float LateralSpeed => Vector2.Dot(Velocity, Right);
    public float Speed => Velocity.Length();
    public float RamWidth => IsDrifting ? Tuning.RamWidthDrifting : Tuning.RamWidth;

    /// <summary>Aktuelle Höchstgeschwindigkeit inkl. Turbo, Sprung-Schub und Verlangsamung.</summary>
    public float CurrentMaxSpeed
    {
        get
        {
            float max = Tuning.MaxSpeed * _boostMultiplier;
            if (IsTurbo) return max * Tuning.TurboSpeedMultiplier;
            return max * Math.Clamp(ExternalSpeedMultiplier, 0f, 1.5f);
        }
    }

    /// <summary>Kurzer Tempo-Schub, z. B. Dachsprung +35 % (GDD 5.2). Hebt Tempo und Höchstgeschwindigkeit an.</summary>
    public void ApplySpeedBoost(float multiplier, float duration)
    {
        _boostMultiplier = multiplier;
        _boostTimer = duration;
        float fwd = ForwardSpeed;
        float target = Math.Max(fwd, Tuning.MaxSpeed * 0.5f) * multiplier;
        Velocity = Forward * target + Right * LateralSpeed;
    }

    /// <summary>Dreht Fahrzeug und Geschwindigkeit gemeinsam (Sprung in Lenkrichtung).</summary>
    public void Rotate(float radians)
    {
        Heading += radians;
        Velocity = Rotate(Velocity, radians);
    }

    /// <summary>Kompletter innerer Zustand (Client-Side Prediction: auf Host-Stand zurücksetzen und neu rechnen).</summary>
    public readonly record struct State(
        float Heading, Vector2 Velocity, bool Drifting, float DriftTime, float TurboTimeLeft, float BoostTimer, float BoostMultiplier);

    public State Capture() => new(Heading, Velocity, IsDrifting, DriftTime, TurboTimeLeft, _boostTimer, _boostMultiplier);

    public void Restore(in State s)
    {
        Heading = s.Heading;
        Velocity = s.Velocity;
        IsDrifting = s.Drifting;
        DriftTime = s.DriftTime;
        TurboTimeLeft = s.TurboTimeLeft;
        _boostTimer = s.BoostTimer;
        _boostMultiplier = s.BoostMultiplier;
    }

    /// <summary>Beim Nachrechnen (Replay) keine Ereignisse auslösen, sonst blinken Banner mehrfach.</summary>
    public bool SuppressEvents { get; set; }

    /// <summary>Zündet den Turbo direkt (Katapult-Rampe).</summary>
    public void StartTurbo(float duration) => TurboTimeLeft = Math.Max(TurboTimeLeft, duration);

    public void Step(in DriverControls c, float dt, bool grounded = true)
    {
        if (dt <= 0f) return;

        if (_boostTimer > 0f)
        {
            _boostTimer -= dt;
            if (_boostTimer <= 0f) _boostMultiplier = 1f;
        }
        if (TurboTimeLeft > 0f) TurboTimeLeft = Math.Max(0f, TurboTimeLeft - dt);

        float fwd = ForwardSpeed;
        float steer = Math.Clamp(c.Steer, -1f, 1f);

        UpdateDrift(c, steer, fwd, grounded, dt);

        // Lenken: Drehrate wächst mit Tempo, rückwärts umgekehrt.
        float turnFactor = Math.Clamp(MathF.Abs(fwd) / Tuning.FullTurnSpeed, 0f, 1f) * MathF.Sign(fwd);
        float turnRate = Tuning.TurnRate * (IsDrifting ? Tuning.DriftTurnMultiplier : 1f);
        if (!grounded) turnRate *= Tuning.AirControl;
        float yaw = -steer * turnRate * turnFactor * dt;
        Heading += yaw;

        if (!grounded)
        {
            // In der Luft: Geschwindigkeit bleibt, nur das Fahrzeug dreht minimal.
            return;
        }

        if (IsDrifting)
        {
            StepDrift(c, dt);
            return;
        }

        // Normale Fahrt: hohe Haftung baut Quergeschwindigkeit schnell ab.
        // Das Tempo bleibt dabei erhalten, Lenken bremst also nicht (Arcade).
        float keepLat = MathF.Exp(-Tuning.Grip * Math.Clamp(ExternalGripMultiplier, 0.05f, 1f) * dt);
        float oldFwd = Vector2.Dot(Velocity, Forward);
        float newLat = Vector2.Dot(Velocity, Right) * keepLat;
        float speedSq = Velocity.LengthSquared();
        float newFwd = (oldFwd < 0f ? -1f : 1f) * MathF.Sqrt(MathF.Max(0f, speedSq - newLat * newLat));

        newFwd = ApplyLongitudinal(newFwd, c, dt);
        Velocity = Forward * newFwd + Right * newLat;
    }

    /// <summary>
    /// Drift: Die Fahrtrichtung folgt der Nase nur langsam (Heck bricht aus), der Winkel zwischen beiden
    /// ist auf <see cref="DriveTuning.MaxDriftAngle"/> begrenzt. Das Tempo bleibt weitgehend erhalten.
    /// </summary>
    private void StepDrift(in DriverControls c, float dt)
    {
        float speed = Velocity.Length();
        float velAngle = speed > 0.01f ? AngleOf(Velocity) : Heading;
        float slip = WrapAngle(Heading - velAngle);
        slip *= MathF.Exp(-Tuning.DriftGrip * Math.Clamp(ExternalGripMultiplier, 0.05f, 1f) * dt);
        slip = Math.Clamp(slip, -Tuning.MaxDriftAngle, Tuning.MaxDriftAngle);
        velAngle = Heading - slip;

        speed = ApplyLongitudinal(speed, c, dt);
        speed *= 1f - Tuning.DriftDrag * dt;
        Velocity = DirectionOf(velAngle) * speed;
    }

    /// <summary>Richtung zum Gierwinkel (gleiche Konvention wie <see cref="Forward"/>).</summary>
    public static Vector2 DirectionOf(float angle) => new(-MathF.Sin(angle), -MathF.Cos(angle));

    public static float AngleOf(Vector2 dir) => MathF.Atan2(-dir.X, -dir.Y);

    private static float WrapAngle(float a)
    {
        while (a > MathF.PI) a -= 2f * MathF.PI;
        while (a < -MathF.PI) a += 2f * MathF.PI;
        return a;
    }

    private float ApplyLongitudinal(float fwd, in DriverControls c, float dt)
    {
        float max = CurrentMaxSpeed;
        float accel = Tuning.Acceleration * (IsTurbo ? Tuning.TurboAccelerationMultiplier : 1f);
        float throttle = Math.Clamp(c.Throttle, 0f, 1f);
        float brake = Math.Clamp(c.Brake, 0f, 1f);
        if (IsTurbo) throttle = 1f;

        if (brake > 0.05f && fwd > 0.5f)
        {
            fwd = Math.Max(0f, fwd - Tuning.BrakeDeceleration * brake * dt);
        }
        else if (brake > 0.05f && throttle < 0.05f)
        {
            fwd = Math.Max(-Tuning.MaxReverseSpeed, fwd - Tuning.ReverseAcceleration * brake * dt);
        }
        else if (throttle > 0.05f)
        {
            if (fwd < 0f) fwd = Math.Min(0f, fwd + Tuning.BrakeDeceleration * throttle * dt);
            else if (fwd < max) fwd = Math.Min(max, fwd + accel * throttle * dt);
        }
        else
        {
            fwd = MoveToward(fwd, 0f, Tuning.CoastDeceleration * dt);
        }

        // Über dem Limit (z. B. nach Turbo-Ende) sanft abbremsen statt hart kappen.
        if (fwd > max) fwd = Math.Max(max, fwd - Tuning.BrakeDeceleration * 0.5f * dt);
        return fwd;
    }

    private void UpdateDrift(in DriverControls c, float steer, float fwd, bool grounded, float dt)
    {
        if (!IsDrifting)
        {
            if (c.Drift && grounded && fwd >= Tuning.DriftMinSpeed && MathF.Abs(steer) >= Tuning.DriftMinSteer)
            {
                IsDrifting = true;
                DriftTime = 0f;
                if (!SuppressEvents) _bus?.RaiseDriftStarted();
            }
            return;
        }

        DriftTime += dt;
        bool keep = c.Drift && fwd >= Tuning.DriftMinSpeed * 0.6f;
        if (keep) return;

        IsDrifting = false;
        float time = DriftTime;
        // Turbo nur beim bewussten Loslassen, nicht wenn der Drift durch Tempoverlust abreißt.
        if (!c.Drift && DriftTurboEnabled && time >= Tuning.DriftChargeTime) StartTurbo(Tuning.TurboDuration);
        DriftTime = 0f;
        if (!SuppressEvents) _bus?.RaiseDriftEnded(time);
    }

    /// <summary>Beendet einen Drift ohne Turbo (z. B. bei hartem Aufprall).</summary>
    public void CancelDrift()
    {
        if (!IsDrifting) return;
        IsDrifting = false;
        float t = DriftTime;
        DriftTime = 0f;
        if (!SuppressEvents) _bus?.RaiseDriftEnded(t);
    }

    private static float MoveToward(float from, float to, float delta) =>
        MathF.Abs(to - from) <= delta ? to : from + MathF.Sign(to - from) * delta;

    private static Vector2 Rotate(Vector2 v, float radians)
    {
        // Gleiche Drehrichtung wie Heading: positiv = nach links (gegen den Uhrzeigersinn von oben, Godot-Y nach oben).
        float cos = MathF.Cos(radians), sin = MathF.Sin(radians);
        return new Vector2(v.X * cos + v.Y * sin, -v.X * sin + v.Y * cos);
    }
}
