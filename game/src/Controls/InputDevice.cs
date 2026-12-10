using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Controls;

public enum InputDeviceKind
{
    Gamepad,
    KeyboardMouse,
}

/// <summary>Ein lokales Eingabegerät: Gamepad mit Godot-Geräte-Id oder Maus + Tastatur.</summary>
public readonly record struct InputDevice(InputDeviceKind Kind, int JoyId = -1)
{
    public static InputDevice KeyboardMouse => new(InputDeviceKind.KeyboardMouse);
    public static InputDevice Pad(int id) => new(InputDeviceKind.Gamepad, id);

    /// <summary>Anzeigename in der Spielsprache (Menü, Pause bei Gerätewechsel).</summary>
    public override string ToString() =>
        Kind == InputDeviceKind.KeyboardMouse ? Loc.T("DEVICE_KEYBOARD_MOUSE") : Loc.F("DEVICE_GAMEPAD", JoyId + 1);
}
