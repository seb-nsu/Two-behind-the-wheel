using System.Collections.Generic;
using System.Linq;
using Godot;

namespace ZweiAmSteuer.Controls;

/// <summary>
/// Woher die Gamepad-Werte kommen. Im Spiel echte Geräte über <see cref="Input"/>, in Tests ein <see cref="VirtualPads"/>.
/// Testhook aus dem Bot-Test 05.12.2026: Gamepads ließen sich ohne angeschlossenes Gerät nicht prüfen.
/// </summary>
public interface IPadSource
{
    float Axis(int id, JoyAxis axis);
    bool Button(int id, JoyButton button);
    int[] Connected();
}

/// <summary>Die aktive Quelle. Standard sind die echten Geräte.</summary>
public static class Pads
{
    public static readonly IPadSource Real = new GodotPads();
    public static IPadSource Source { get; set; } = Real;

    private sealed class GodotPads : IPadSource
    {
        public float Axis(int id, JoyAxis axis) => Input.GetJoyAxis(id, axis);
        public bool Button(int id, JoyButton button) => Input.IsJoyButtonPressed(id, button);
        public int[] Connected() => Input.GetConnectedJoypads().Select(i => (int)i).OrderBy(i => i).ToArray();
    }
}

/// <summary>Virtuelle Gamepads für Tests: Achsen und Tasten setzen, Geräte an- und abstecken.</summary>
public sealed class VirtualPads : IPadSource
{
    private readonly SortedSet<int> _connected = new();
    private readonly Dictionary<(int, JoyAxis), float> _axes = new();
    private readonly HashSet<(int, JoyButton)> _buttons = new();

    public void Connect(int id) => _connected.Add(id);

    /// <summary>Abstecken lässt auch alle Achsen und Tasten des Geräts los.</summary>
    public void Disconnect(int id)
    {
        _connected.Remove(id);
        foreach (var k in _axes.Keys.Where(k => k.Item1 == id).ToArray()) _axes.Remove(k);
        _buttons.RemoveWhere(k => k.Item1 == id);
    }

    public void SetAxis(int id, JoyAxis axis, float value) => _axes[(id, axis)] = value;

    public void SetButton(int id, JoyButton button, bool pressed)
    {
        if (pressed) _buttons.Add((id, button));
        else _buttons.Remove((id, button));
    }

    /// <summary>Alle Achsen auf 0, alle Tasten los. Geräte bleiben verbunden.</summary>
    public void ReleaseAll()
    {
        _axes.Clear();
        _buttons.Clear();
    }

    public float Axis(int id, JoyAxis axis) => _connected.Contains(id) && _axes.TryGetValue((id, axis), out float v) ? v : 0f;
    public bool Button(int id, JoyButton button) => _connected.Contains(id) && _buttons.Contains((id, button));
    public int[] Connected() => _connected.ToArray();
}
