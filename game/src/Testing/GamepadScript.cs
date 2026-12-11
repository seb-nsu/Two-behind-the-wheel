using System.Linq;
using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Controls;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Stats;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Gamepad-Test (Bot-Test 05.12.2026): <c>--gamepad-test</c> steckt zwei virtuelle Gamepads an und spielt über den
/// normalen Eingabeweg (<see cref="LocalInputReader"/>): Gas mit RT, Schießen mit RT des Schützen, Rollentausch mit B,
/// Pause mit Start, Neustart nur nach Bestätigung, fremdes Pad wirkungslos, dann Gamepad 2 abstecken und wieder
/// anstecken (beides pausiert mit Hinweis, Start setzt fort).
/// </summary>
internal sealed class GamepadScript : RunScript
{
    private const uint End = 420;
    private readonly VirtualPads _pads = new();
    private bool _assignOk, _driveOk, _fireOk, _swapOk, _pauseOk, _restartOk, _foreignOk, _unplugOk, _replugOk, _secondDriverOk, _pingOk;
    private Vector3 _start, _afterSwap;
    private int _shotsBefore;

    public GamepadScript(Main main) : base(main) { }

    /// <summary>Spielt über die normale Gerätezuordnung, nur mit virtuellen Pads.</summary>
    public override bool FixedPads => false;

    public override void Check(uint t)
    {
        var m = Main;
        if (t == 1)
        {
            _pads.Connect(0);
            _pads.Connect(1);
            Pads.Source = _pads;
            m.AssignDevicesForTest();
            _assignOk = m.Devices[0] == InputDevice.Pad(0) && m.Devices[1] == InputDevice.Pad(1) && !m.Solo && m.Seats.DriverPeer == 1;
            _start = m.Vehicle.GlobalPosition;
            _shotsBefore = m.Combat.SoftServeShots;
        }
        // Fahrer (Gamepad 1) gibt Gas, Schütze (Gamepad 2) feuert.
        _pads.SetAxis(0, JoyAxis.TriggerRight, t is >= 5 and < 200 ? 1f : 0f);
        // Ab Tick 260 fährt Gamepad 2 (nach dem Tausch), ebenfalls mit RT.
        _pads.SetAxis(1, JoyAxis.TriggerRight, t is >= 20 and < 80 or >= 260 and < 330 ? 1f : 0f);
        // Pings (11.12.2026): Fahrer Steuerkreuz links „Hier lang“, Schütze unten „Achtung“; je ein Symbol über dem Wagen.
        _pads.SetButton(0, JoyButton.DpadLeft, t is >= 90 and < 94);
        _pads.SetButton(1, JoyButton.DpadDown, t is >= 100 and < 104);
        if (t == 106)
        {
            var a = m.Pings.Of(0);
            var b = m.Pings.Of(1);
            var car = new System.Numerics.Vector2(m.Vehicle.GlobalPosition.X, m.Vehicle.GlobalPosition.Z);
            _pingOk = a is { Kind: PingKind.Here } && b is { Kind: PingKind.Danger } && m.Pings.Seq == 2
                      && System.Numerics.Vector2.Distance(a.Value.Pos, car) is > 10f and < 40f && m.PingView.Shown == 2;
        }
        if (t == 120)
        {
            _driveOk = (m.Vehicle.GlobalPosition - _start).Length() > 10f;
            _fireOk = m.Combat.SoftServeShots > _shotsBefore;
        }
        // Rollentausch: Fahrer bittet mit B, Schütze bestätigt mit B (Dachsprung).
        _pads.SetButton(0, JoyButton.B, t is >= 130 and < 135);
        _pads.SetButton(1, JoyButton.B, t is >= 140 and < 145);
        if (t == 260)
        {
            _swapOk = m.Seats.DriverPeer == 2;
            _afterSwap = m.Vehicle.GlobalPosition;
        }
        if (t == 330) _secondDriverOk = (m.Vehicle.GlobalPosition - _afterSwap).Length() > 5f;
        if (t == 335)
        {
            // Start pausiert und setzt fort.
            var start = new InputEventJoypadButton { ButtonIndex = JoyButton.Start, Pressed = true, Device = 0 };
            m._UnhandledInput(start);
            bool paused = m.Paused;
            m._UnhandledInput(start);
            _pauseOk = paused && !m.Paused;
            // Ein drittes, nicht zugeordnetes Pad pausiert nicht.
            m._UnhandledInput(new InputEventJoypadButton { ButtonIndex = JoyButton.Start, Pressed = true, Device = 5 });
            _foreignOk = !m.Paused;
            // Select einmal: nur Rückfrage, kein Neustart (die Szene liefe sonst neu und der Test bräche ab).
            m._UnhandledInput(new InputEventJoypadButton { ButtonIndex = JoyButton.Back, Pressed = true, Device = 0 });
            _restartOk = m.RestartArmed && m.Hud.BannerText == Loc.T("RESTART_CONFIRM");
            m.ClearRestartConfirm();
        }
        if (t == 340)
        {
            _pads.Disconnect(1);
            m.JoyChangedForTest(1, false);
            _unplugOk = m.Devices[0] == InputDevice.Pad(0) && m.Devices[1] == InputDevice.KeyboardMouse
                        && m.Hud.BannerText.StartsWith(Loc.F("PAD_DISCONNECTED", 2)) && m.Paused;
            Resume(m);
        }
        if (t == 360)
        {
            _pads.Connect(1);
            m.JoyChangedForTest(1, true);
            _replugOk = m.Devices[1] == InputDevice.Pad(1) && !m.Solo && m.Hud.BannerText.StartsWith(Loc.F("PAD_CONNECTED", 2))
                        && m.Paused;
            Resume(m);
        }
        if (t < End) return;

        Pads.Source = Pads.Real;
        bool ok = _assignOk && _driveOk && _fireOk && _swapOk && _secondDriverOk && _pauseOk && _foreignOk && _restartOk
                  && _unplugOk && _replugOk && _pingOk;
        string report = $"zuordnung={_assignOk} gas={_driveOk} schuss={_fireOk} tausch={_swapOk} fahrer2={_secondDriverOk} " +
                        $"pause={_pauseOk} fremdpad={_foreignOk} neustart-rueckfrage={_restartOk} " +
                        $"abstecken={_unplugOk} anstecken={_replugOk} pings={_pingOk} schuesse={m.Combat.SoftServeShots - _shotsBefore}";
        if (ok) GD.Print($"GAMEPAD-TEST OK: {t} Ticks. {report}");
        else GD.PrintErr($"GAMEPAD-TEST FEHLER: {report}");
        m.GetTree().Quit(ok ? 0 : 1);
    }

    /// <summary>Pause per Start von Gamepad 1 aufheben; während der Pause läuft dieses Skript nicht weiter.</summary>
    private static void Resume(Main m)
    {
        if (m.Paused) m._UnhandledInput(new InputEventJoypadButton { ButtonIndex = JoyButton.Start, Pressed = true, Device = 0 });
    }
}
