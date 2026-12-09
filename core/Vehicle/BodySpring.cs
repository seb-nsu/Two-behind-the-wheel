using System;
using System.Numerics;

namespace ZweiAmSteuer.Core.Vehicle;

/// <summary>
/// Prozedurale Federung des Aufbaus (Aufgabe 3.7, GDD 9): Neigung (Roll), Nicken (Pitch) und Stauchen (Squash)
/// als gedämpfte Federn, angetrieben von der Beschleunigung. Keine Keyframes; rein Anzeige, beeinflusst die Physik nicht.
/// Seit 09.12.2026 zwei getrennte Federn (Prüfbericht docs/pruefung-2026-12-09.md): Neigen/Nicken ruhig und gut
/// gedämpft (2,5 Hz, z 0,65), Stauchen schnell und federnd (7 Hz, z 0,35).
/// </summary>
public sealed class BodySpring
{
    /// <summary>Neigen und Nicken: Federhärte (1/s², = (2π·f)²) und Dämpfung (Anteil der kritischen, unter 1 schwingt nach).</summary>
    public float Stiffness { get; init; } = Hz(2.5f);
    public float Damping { get; init; } = 0.65f;
    /// <summary>Stauchen: eigene, schnellere Feder.</summary>
    public float SquashStiffness { get; init; } = Hz(7f);
    public float SquashDamping { get; init; } = 0.35f;

    /// <summary>Bezugshärte der alten gemeinsamen Feder (1,33 Hz): Stöße werden darauf umgerechnet, damit ein Kick gleich weit ausschlägt.</summary>
    private const float KickReference = 70f;

    public static float Hz(float f) => (2f * MathF.PI * f) * (2f * MathF.PI * f);
    /// <summary>Neigung pro m/s² Querbeschleunigung (rad), begrenzt auf <see cref="MaxTilt"/>.</summary>
    public float RollPerAccel { get; init; } = 0.012f;
    public float PitchPerAccel { get; init; } = 0.01f;
    public float MaxTilt { get; init; } = 0.22f;

    public float Roll { get; private set; }
    public float Pitch { get; private set; }
    /// <summary>Stauchung: 0 = normal, positiv = flach gedrückt (Landung, Aufprall).</summary>
    public float Squash { get; private set; }

    private float _rollVel, _pitchVel, _squashVel;
    private Vector2 _lastVel;
    private bool _hasLast;

    /// <summary>Ein Schritt. <paramref name="velocity"/> in Welt-XZ, Richtungen wie im Fahrmodell.</summary>
    public void Step(Vector2 velocity, Vector2 forward, Vector2 right, float dt)
    {
        if (dt <= 0f) return;
        Vector2 accel = _hasLast ? (velocity - _lastVel) / dt : Vector2.Zero;
        _lastVel = velocity;
        _hasLast = true;
        // Fliehkraft: Kurve nach rechts (Beschleunigung nach rechts) kippt den Aufbau nach links, Bremsen nickt nach vorn.
        float targetRoll = Math.Clamp(-Vector2.Dot(accel, right) * RollPerAccel, -MaxTilt, MaxTilt);
        float targetPitch = Math.Clamp(-Vector2.Dot(accel, forward) * PitchPerAccel, -MaxTilt, MaxTilt);
        Roll = Spring(Roll, ref _rollVel, targetRoll, Stiffness, Damping, dt);
        Pitch = Spring(Pitch, ref _pitchVel, targetPitch, Stiffness, Damping, dt);
        Squash = Spring(Squash, ref _squashVel, 0f, SquashStiffness, SquashDamping, dt);
    }

    /// <summary>Stoß von außen (Landung, Rammen): drückt den Aufbau kurz zusammen und lässt ihn nachfedern.</summary>
    public void Kick(float squash, float roll = 0f)
    {
        // Ausschlag ≈ Stoß / ω: auf die Bezugsfeder umrechnen, damit härtere Federn nicht kleiner wirken.
        _squashVel += squash * MathF.Sqrt(SquashStiffness / KickReference);
        _rollVel += roll * MathF.Sqrt(Stiffness / KickReference);
    }

    private static float Spring(float x, ref float v, float target, float k, float damping, float dt)
    {
        float c = 2f * MathF.Sqrt(k) * damping;
        // Halbimplizit (symplektisch), stabil bei 60 Hz (ω·dt ≈ 0,73 bei 7 Hz).
        v += (-(x - target) * k - v * c) * dt;
        return x + v * dt;
    }
}
