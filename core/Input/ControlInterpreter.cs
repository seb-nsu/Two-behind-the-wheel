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
            // Solo-Gamepad: Auto-Gas, linker Trigger bremst (rechter Trigger feuert).
            brake = Math.Clamp(p.Secondary, 0f, 1f);
            throttle = brake > 0.05f ? 0f : 1f;
        }
        else
        {
            throttle = Math.Clamp(p.Primary, 0f, 1f);
            brake = Math.Clamp(p.Secondary, 0f, 1f);
        }
        return new DriverControls(steer, throttle, brake, p.Has(InputButtons.Drift), p.Has(InputButtons.Horn));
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
