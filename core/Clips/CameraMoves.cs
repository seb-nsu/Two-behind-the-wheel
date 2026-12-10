using System;
using System.Numerics;

namespace ZweiAmSteuer.Core.Clips;

/// <summary>Kamerafahrten des Fotomodus (Plan 3.23) für Screenshots und Trailer. <see cref="Free"/> steuert man selbst.</summary>
public enum CameraMove
{
    Free,
    /// <summary>Kreist langsam um den Wagen (Titelbild, Trailer-Anfang).</summary>
    Orbit,
    /// <summary>Tief hinter dem Wagen, leicht seitlich, schaut voraus (Tempo-Gefühl).</summary>
    Chase,
    /// <summary>Kran: startet tief neben dem Wagen und steigt in acht Sekunden hoch über die Horde.</summary>
    Crane,
    /// <summary>Vorbeiflug: Die Kamera steht seitlich, der Wagen rauscht alle vier Sekunden durchs Bild.</summary>
    Flyby,
    /// <summary>Senkrecht von oben, dreht sich langsam (Übersicht über die Horde).</summary>
    TopDown,
}

/// <summary>Kameralage: Ort, Blickpunkt und Sichtfeld (Grad).</summary>
public readonly record struct CameraPose(Vector3 Position, Vector3 LookAt, float Fov);

/// <summary>
/// Kamerafahrten ohne Zustand: Aus Zeit, Wagenposition und Fahrtrichtung folgt die Lage. Dadurch lassen sich Aufnahmen
/// wiederholen (gleiche Zeit, gleicher Bildausschnitt) und die Fahrten ohne Godot testen. Y zeigt nach oben.
/// </summary>
public static class CameraMoves
{
    public static readonly CameraMove[] All = (CameraMove[])Enum.GetValues(typeof(CameraMove));

    public const float OrbitRadius = 12f;
    public const float OrbitHeight = 4.5f;
    /// <summary>Winkelgeschwindigkeit der Kreisfahrt (rad/s): eine Runde in rund 18 Sekunden.</summary>
    public const float OrbitSpeed = 0.35f;
    public const float CraneSeconds = 8f;
    public const float FlybySeconds = 4f;
    public const float TopDownHeight = 28f;

    /// <summary>Nächste Fahrt im Kreis (Taste im Fotomodus).</summary>
    public static CameraMove Next(CameraMove m) => All[(Array.IndexOf(All, m) + 1) % All.Length];

    /// <summary>
    /// Lage der Kamera zur Zeit <paramref name="t"/> (Sekunden seit Start der Fahrt). <paramref name="forwardXZ"/> ist
    /// die Fahrtrichtung des Wagens in der Ebene (muss nicht normiert sein; null gilt als „nach -Z“).
    /// </summary>
    public static CameraPose Evaluate(CameraMove move, float t, Vector3 focus, Vector2 forwardXZ)
    {
        var fwd2 = forwardXZ.LengthSquared() > 1e-6f ? Vector2.Normalize(forwardXZ) : new Vector2(0f, -1f);
        var fwd = new Vector3(fwd2.X, 0f, fwd2.Y);
        var side = new Vector3(-fwd2.Y, 0f, fwd2.X);
        var center = focus with { Y = focus.Y + 1f };
        switch (move)
        {
            case CameraMove.Orbit:
            {
                float a = t * OrbitSpeed;
                var offset = new Vector3(MathF.Cos(a) * OrbitRadius, OrbitHeight, MathF.Sin(a) * OrbitRadius);
                return new CameraPose(focus + offset, center, 50f);
            }
            case CameraMove.Chase:
                return new CameraPose(focus - fwd * 7f + side * 1.5f + Vector3.UnitY * 1.6f, center + fwd * 6f, 62f);
            case CameraMove.Crane:
            {
                float k = SmoothStep(Frac(t / CraneSeconds));
                float dist = Lerp(6f, 20f, k);
                float height = Lerp(1.4f, 30f, k);
                var dir = Vector3.Normalize(side * 0.8f - fwd * 0.6f);
                return new CameraPose(focus + dir * dist + Vector3.UnitY * height, center, Lerp(58f, 45f, k));
            }
            case CameraMove.Flyby:
            {
                // Die Kamera gleitet entgegen der Fahrtrichtung: von 14 m vor bis 14 m hinter dem Wagen.
                float along = Lerp(14f, -14f, Frac(t / FlybySeconds));
                return new CameraPose(focus + side * 7f + fwd * along + Vector3.UnitY * 1.2f, center, 55f);
            }
            case CameraMove.TopDown:
            {
                // Ein Hauch Versatz gegen die Blickrichtung, damit „oben“ im Bild eindeutig bleibt (LookAt senkrecht nach unten).
                float a = t * 0.08f;
                var tilt = new Vector3(MathF.Cos(a), 0f, MathF.Sin(a)) * 0.01f;
                return new CameraPose(focus + Vector3.UnitY * TopDownHeight + tilt, focus, 50f);
            }
            default:
                return new CameraPose(focus + new Vector3(0f, 14f, 17f), center, 45f);
        }
    }

    private static float Frac(float x) => x - MathF.Floor(x);
    private static float Lerp(float a, float b, float k) => a + (b - a) * k;
    private static float SmoothStep(float k) => k * k * (3f - 2f * k);
}

/// <summary>
/// Freie Kamera des Fotomodus: fliegt in Blickrichtung, dreht um Gier und Neigung, Höhe getrennt. Ohne Godot, damit
/// Bewegungsgrenzen testbar sind.
/// </summary>
public sealed class FreeCamera
{
    public const float Speed = 14f;
    public const float FastFactor = 3f;
    public const float TurnSpeed = 1.6f;
    public const float MinHeight = 0.4f;
    public const float MaxHeight = 80f;
    public const float MinPitch = -1.5f;
    public const float MaxPitch = 0.6f;
    public const float MinFov = 15f;
    public const float MaxFov = 100f;

    public Vector3 Position { get; set; }
    /// <summary>Gier in Radiant, 0 = Blick nach -Z (wie Godot).</summary>
    public float Yaw { get; set; }
    /// <summary>Neigung in Radiant, negativ = nach unten.</summary>
    public float Pitch { get; set; } = -0.6f;
    public float Fov { get; private set; } = 45f;

    /// <summary>Blickrichtung (normiert).</summary>
    public Vector3 Forward
    {
        get
        {
            float c = MathF.Cos(Pitch);
            return new Vector3(-MathF.Sin(Yaw) * c, MathF.Sin(Pitch), -MathF.Cos(Yaw) * c);
        }
    }

    /// <summary>
    /// Einen Schritt fliegen. <paramref name="move"/>: X rechts, Y vorwärts (−1..1); <paramref name="lift"/> hoch/runter;
    /// <paramref name="turn"/>: X Gier (rechts positiv), Y Neigung (hoch positiv).
    /// </summary>
    public void Step(Vector2 move, float lift, Vector2 turn, bool fast, float dt)
    {
        Yaw -= turn.X * TurnSpeed * dt;
        Pitch = Math.Clamp(Pitch + turn.Y * TurnSpeed * dt, MinPitch, MaxPitch);
        var flatFwd = new Vector3(-MathF.Sin(Yaw), 0f, -MathF.Cos(Yaw));
        var right = new Vector3(MathF.Cos(Yaw), 0f, -MathF.Sin(Yaw));
        float v = Speed * (fast ? FastFactor : 1f) * dt;
        var p = Position + (flatFwd * move.Y + right * move.X) * v + Vector3.UnitY * lift * v;
        Position = p with { Y = Math.Clamp(p.Y, MinHeight, MaxHeight) };
    }

    /// <summary>Zoom in Grad (positiv = weiter).</summary>
    public void Zoom(float deltaDeg) => Fov = Math.Clamp(Fov + deltaDeg, MinFov, MaxFov);

    /// <summary>Von einer bestehenden Kameralage übernehmen (Fotomodus startet dort, wo die Spielkamera war).</summary>
    public void LookFrom(Vector3 position, Vector3 forward, float fov)
    {
        Position = position;
        var f = forward.LengthSquared() > 1e-6f ? Vector3.Normalize(forward) : new Vector3(0f, 0f, -1f);
        Pitch = Math.Clamp(MathF.Asin(Math.Clamp(f.Y, -1f, 1f)), MinPitch, MaxPitch);
        Yaw = MathF.Atan2(-f.X, -f.Z);
        Fov = Math.Clamp(fov, MinFov, MaxFov);
    }
}
