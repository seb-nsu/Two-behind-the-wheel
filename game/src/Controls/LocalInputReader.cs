using Godot;
using ZweiAmSteuer.CameraRig;
using ZweiAmSteuer.Core.Input;

namespace ZweiAmSteuer.Controls;

/// <summary>
/// Liest ein lokales Gerät und baut daraus ein neutrales <see cref="PlayerInputPacket"/> (Aufgabe 1.5).
/// Pollt die Geräte direkt statt über die InputMap, damit zwei Gamepads sauber getrennt bleiben.
/// <para>Gamepad: linker Stick, RT = Primär, LT = Sekundär, rechter Stick zielt, A/LB Drift, B Tausch,
/// X Hupe, Y Sonderwaffe, RB Greifhaken, Steuerkreuz rechts Sorte, links/unten/oben Pings.
/// Maus + Tastatur: WASD, Maus zielt, linke/rechte Taste = Primär/Sekundär, Leertaste/Shift Drift,
/// Tab Tausch, H Hupe, Q Sonderwaffe, 1/2/3 Pings, E oder Mausrad Sorte (solo wechselt die Sorte zusätzlich von selbst).</para>
/// </summary>
public static class LocalInputReader
{
    private const float StickDeadzone = 0.15f;
    private const float AimDeadzone = 0.2f;
    private static readonly System.Collections.Generic.Dictionary<int, Vector3> s_lastPadAim = new();
    private static int s_wheelFlavor;
    private static bool s_wheelHeld;

    /// <summary>
    /// Gemerkte Pad-Zielrichtung und Mausrad-Schritte vergessen. Beim Run-Start und bei Gerätewechsel, weil die
    /// Werte statisch sind und sonst einen Szenen-Neustart überleben (Codex-Prüfung T7).
    /// </summary>
    public static void Reset()
    {
        s_lastPadAim.Clear();
        s_wheelFlavor = 0;
        s_wheelHeld = false;
    }

    /// <summary>Mausrad wechselt die Sorte (Review-Solo-Prüfung). Ein Rad-Schritt = ein Druck, ein Tick lang gehalten.</summary>
    public static void WheelFlavor() => s_wheelFlavor++;

    public static PlayerInputPacket Read(InputDevice device, bool solo, KoopCameraRig rig, Viewport viewport, uint tick)
    {
        var p = device.Kind == InputDeviceKind.Gamepad
            ? ReadPad(device.JoyId, rig)
            : ReadKeyboardMouse(rig, viewport);
        p.Tick = tick;
        if (solo) p.Buttons |= InputButtons.Solo;
        return p;
    }

    private static PlayerInputPacket ReadPad(int id, KoopCameraRig rig)
    {
        var stick = Deadzone(new Vector2(Pads.Source.Axis(id, JoyAxis.LeftX), Pads.Source.Axis(id, JoyAxis.LeftY)), StickDeadzone);
        var right = Deadzone(new Vector2(Pads.Source.Axis(id, JoyAxis.RightX), Pads.Source.Axis(id, JoyAxis.RightY)), AimDeadzone);
        if (!s_lastPadAim.TryGetValue(id, out var lastDir)) lastDir = Vector3.Zero;
        var aim = rig.AimFromStick(right, ref lastDir);
        s_lastPadAim[id] = lastDir;

        var b = InputButtons.None;
        if (Pads.Source.Button(id, JoyButton.A) || Pads.Source.Button(id, JoyButton.LeftShoulder)) b |= InputButtons.Drift;
        if (Pads.Source.Button(id, JoyButton.B)) b |= InputButtons.Swap;
        if (Pads.Source.Button(id, JoyButton.X)) b |= InputButtons.Horn;
        if (Pads.Source.Button(id, JoyButton.Y)) b |= InputButtons.Special;
        if (Pads.Source.Button(id, JoyButton.RightShoulder)) b |= InputButtons.Hook;
        if (Pads.Source.Button(id, JoyButton.DpadRight)) b |= InputButtons.Flavor;
        // Pings (11.12.2026): links „Hier lang“, unten „Achtung“, oben „Tanken“.
        if (Pads.Source.Button(id, JoyButton.DpadLeft)) b |= InputButtons.Ping;
        if (Pads.Source.Button(id, JoyButton.DpadDown)) b |= InputButtons.PingDanger;
        if (Pads.Source.Button(id, JoyButton.DpadUp)) b |= InputButtons.PingFuel;

        return new PlayerInputPacket
        {
            StickLeft = new System.Numerics.Vector2(stick.X, stick.Y),
            Primary = Pads.Source.Axis(id, JoyAxis.TriggerRight),
            Secondary = Pads.Source.Axis(id, JoyAxis.TriggerLeft),
            AimWorldXZ = new System.Numerics.Vector2(aim.X, aim.Z),
            Buttons = b,
        };
    }

    private static PlayerInputPacket ReadKeyboardMouse(KoopCameraRig rig, Viewport viewport)
    {
        float x = Key(Godot.Key.D) - Key(Godot.Key.A);
        float y = Key(Godot.Key.S) - Key(Godot.Key.W);
        var aim = rig.AimFromMouse(viewport.GetMousePosition());

        var b = InputButtons.KeyboardMouse;
        if (Input.IsPhysicalKeyPressed(Godot.Key.Space) || Input.IsPhysicalKeyPressed(Godot.Key.Shift)) b |= InputButtons.Drift;
        if (Input.IsPhysicalKeyPressed(Godot.Key.Tab)) b |= InputButtons.Swap;
        if (Input.IsPhysicalKeyPressed(Godot.Key.H)) b |= InputButtons.Horn;
        if (Input.IsPhysicalKeyPressed(Godot.Key.Q)) b |= InputButtons.Special;
        if (Input.IsPhysicalKeyPressed(Godot.Key.E)) b |= InputButtons.Flavor;
        if (Input.IsPhysicalKeyPressed(Godot.Key.Key1)) b |= InputButtons.Ping;
        if (Input.IsPhysicalKeyPressed(Godot.Key.Key2)) b |= InputButtons.PingDanger;
        if (Input.IsPhysicalKeyPressed(Godot.Key.Key3)) b |= InputButtons.PingFuel;
        // Rad: abwechselnd gedrückt/losgelassen, damit jeder Schritt als eigene Flanke zählt.
        if (s_wheelHeld) s_wheelHeld = false;
        else if (s_wheelFlavor > 0) { s_wheelFlavor--; s_wheelHeld = true; b |= InputButtons.Flavor; }
        bool rmb = Input.IsMouseButtonPressed(MouseButton.Right);
        if (rmb) b |= InputButtons.Hook;

        return new PlayerInputPacket
        {
            StickLeft = new System.Numerics.Vector2(x, y),
            Primary = Input.IsMouseButtonPressed(MouseButton.Left) ? 1f : 0f,
            Secondary = rmb ? 1f : 0f,
            AimWorldXZ = new System.Numerics.Vector2(aim.X, aim.Z),
            Buttons = b,
        };
    }

    private static float Key(Godot.Key k) => Input.IsPhysicalKeyPressed(k) ? 1f : 0f;

    private static Vector2 Deadzone(Vector2 v, float dz)
    {
        float len = v.Length();
        if (len < dz) return Vector2.Zero;
        return v / len * Mathf.Min(1f, (len - dz) / (1f - dz));
    }
}
