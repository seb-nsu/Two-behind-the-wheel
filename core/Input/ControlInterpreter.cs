using System;
using System.Numerics;

namespace ZweiAmSteuer.Core.Input;

/// <summary>Was der Fahrer in diesem Tick will (GDD 4).</summary>
public readonly record struct DriverControls(float Steer, float Throttle, float Brake, bool Drift, bool Horn);

/// <summary>Was der Schütze in diesem Tick will (GDD 4). <see cref="Brake"/>: Doppelpedal im Fahrschulwagen (Drift-Taste).</summary>
public readonly record struct GunnerControls(Vector2 AimWorldXZ, bool Fire, bool Hook, bool Special, bool Flavor = false, bool Brake = false);

/// <summary>
/// Übersetzt ein neutrales <see cref="PlayerInputPacket"/> in Fahrer- oder Schützen-Steuerung.
/// Läuft auf dem Host. Belegung nach GDD 4 (Koop) und GDD 12 (Solo-Doppelsteuerung).
/// </summary>
public static class ControlInterpreter
{
    public const float TriggerThreshold = 0.5f;

    public static DriverControls AsDriver(in PlayerInputPacket p)
    {
        float steer = Math.Clamp(p.StickLeft.X, -1f, 1f);
        bool kbm = p.Has(InputButtons.KeyboardMouse);
        bool solo = p.Has(InputButtons.Solo);
        float throttle, brake;
        if (kbm)
        {
            // WASD: W = Gas, S = Bremse/Rückwärts (Stick-Y ist unten positiv).
            throttle = Math.Clamp(-p.StickLeft.Y, 0f, 1f);
            brake = Math.Clamp(p.StickLeft.Y, 0f, 1f);
        }
        else if (solo)
        {
            // Solo-Gamepad: Auto-Gas, linker Trigger lupft erst das Gas und bremst dann (rechter Trigger feuert).
            (throttle, brake) = AutoThrottle(p.Secondary);
        }
        else
        {
            throttle = Math.Clamp(p.Primary, 0f, 1f);
            brake = Math.Clamp(p.Secondary, 0f, 1f);
        }
        return new DriverControls(steer, throttle, brake, p.Has(InputButtons.Drift), p.Has(InputButtons.Horn));
    }

    /// <summary>Unterhalb davon gilt der linke Trigger als losgelassen (Rauschen alter Pads).</summary>
    public const float AutoThrottleDeadZone = 0.05f;

    /// <summary>Bis zu diesem Trigger-Weg nimmt der linke Trigger nur Gas weg, erst danach bremst er.</summary>
    public const float AutoThrottleLiftZone = 0.35f;

    /// <summary>
    /// Auto-Gas der Solo-Doppelsteuerung (GDD 12, Plan 5.7). Der Wagen rollt immer vorwärts. Der linke Trigger hat zwei
    /// Zonen: im ersten Drittel lupft er das Gas stufenlos (für enge Kurven und Kundenzonen, ohne abzubremsen), im Rest
    /// bremst er bis zur Vollbremsung und fährt im Stand rückwärts. Bis 08.12.2026 bremste jede Berührung sofort.
    /// </summary>
    public static (float Throttle, float Brake) AutoThrottle(float trigger)
    {
        float t = Math.Clamp(trigger, 0f, 1f);
        if (t <= AutoThrottleDeadZone) return (1f, 0f);
        if (t < AutoThrottleLiftZone)
            return (1f - (t - AutoThrottleDeadZone) / (AutoThrottleLiftZone - AutoThrottleDeadZone), 0f);
        return (0f, (t - AutoThrottleLiftZone) / (1f - AutoThrottleLiftZone));
    }

    public static GunnerControls AsGunner(in PlayerInputPacket p)
    {
        bool solo = p.Has(InputButtons.Solo);
        bool kbm = p.Has(InputButtons.KeyboardMouse);
        // Koop: linker Trigger = Greifhaken. Solo-Gamepad: linker Trigger bremst, Greifhaken liegt auf RB.
        bool hookFromTrigger = !solo || kbm;
        bool hook = p.Has(InputButtons.Hook) || (hookFromTrigger && p.Secondary >= TriggerThreshold);
        return new GunnerControls(p.AimWorldXZ, p.Primary >= TriggerThreshold, hook, p.Has(InputButtons.Special), p.Has(InputButtons.Flavor),
            !solo && p.Has(InputButtons.Drift));
    }

    /// <summary>
    /// Doppelpedal (Fahrschulwagen, GDD 9): Tritt der Fahrlehrer auf seine Bremse, bremst der Wagen voll und das Gas ist
    /// weg, egal was der Fahrer tut. Steht der Wagen, hält die Lehrerbremse ihn nur fest (kein Rückwärtsgang).
    /// </summary>
    public static DriverControls WithTeacherBrake(in DriverControls d, bool teacherBrakes, float forwardSpeed) =>
        !teacherBrakes ? d : d with { Brake = forwardSpeed > 0.5f ? 1f : 0f, Throttle = 0f };
}
