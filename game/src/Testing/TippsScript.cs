using System.Linq;
using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.UI;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Einsteiger-Tipps und Schatten (<c>--tipps-test</c>, Tutorial- und Leistungsrunde 10.12.2026): Nach dem Tor kommt
/// der Rollen-Tipp, mit dem ersten Kunden der Wagen-Tipp; beide stehen im HUD, landen im Profil und kommen nicht doppelt.
/// Dazu: die Sonne hat zwei Schattenstufen bis 80 m, Kleinteile werfen keinen Schatten, die Einstellung schaltet im Kreis.
/// Mit <c>--capture=ordner</c> (nur mit Fenster) je ein Bild der beiden Tipps.
/// </summary>
internal sealed class TippsScript : RunScript
{
    private const uint Limit = 75 * 60;
    private string _error = "";
    private uint _rolesAt, _taskAt;
    private readonly string? _capture = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--capture="))?["--capture=".Length..];

    public override string? DefaultLanguage => "de";

    public TippsScript(Main main) : base(main) { }

    public override void Prepare()
    {
        Main.Combat.GodMode = true;
        Main.Hints.Enabled = true;
    }

    public override bool Fill(uint t, PlayerInputPacket[] packets)
    {
        packets[0] = new PlayerInputPacket { Tick = t, Primary = 0.5f, StickLeft = new System.Numerics.Vector2(0.35f, 0f) };
        packets[1] = new PlayerInputPacket { Tick = t };
        return true;
    }

    private void Fail(string why) => _error = _error.Length == 0 ? why : _error;

    public override void Check(uint t)
    {
        var m = Main;
        if (t == 2) { CheckShadows(); CheckFlashes(); }
        string hint = m.Hud.HintText;
        if (_rolesAt == 0 && m.Hints.Current == HintId.Roles)
        {
            _rolesAt = t;
            if (!hint.Contains("Fahrer") || !hint.StartsWith("TIPP")) Fail($"Rollen-Tipp falsch im HUD: „{hint}“");
        }
        if (_taskAt == 0 && m.Hints.Current == HintId.VehicleTask)
        {
            _taskAt = t;
            if (!hint.Contains("Waffel")) Fail($"Eiswagen-Tipp falsch im HUD: „{hint}“");
            if (m.Combat.Customers.Waiting == 0 && m.Director.Time < ShiftHints.VehicleTaskLatest) Fail("Wagen-Tipp ohne Kunden vor der Frist");
        }
        if (_capture != null && (t == _rolesAt + 30 || t == _taskAt + 30) && t > 30)
            m.GetViewport().GetTexture().GetImage().SavePng($"{_capture}/tipp_{(t == _rolesAt + 30 ? "rollen" : "wagen")}.png");

        if (_taskAt == 0 || t < _taskAt + 40)
        {
            if (t < Limit) return;
            Fail(_rolesAt == 0 ? "kein Rollen-Tipp" : "kein Wagen-Tipp bis 75 s");
        }
        if (_rolesAt == 0 || _rolesAt > 4 * 60) Fail($"Rollen-Tipp erst bei Tick {_rolesAt}");
        int seen = m.ProfileForTest.HintsSeen;
        if ((seen & (1 << (int)HintId.Roles)) == 0 || (seen & ShiftHints.VehicleBit(VehicleKind.IceCreamTruck)) == 0)
            Fail($"Profil kennt die Tipps nicht ({seen})");
        foreach (var key in ShiftHints.AllKeys().Append("MENU_HINTS_ON").Append("MENU_SHADOWS_LOW"))
            if (!Loc.Has(key)) Fail($"Text {key} fehlt (Import?)");
        Finish();
    }

    /// <summary>„Weniger Blitze“: große Explosion mit hellem Kern, mit der Einstellung ohne.</summary>
    private void CheckFlashes()
    {
        int Cores() => Main.GetChildren().Count(n => n.Name.ToString().Contains(LightEffects.CoreName));
        var at = Main.Vehicle.GlobalPosition + new Vector3(30f, 0f, 0f);
        bool before = GraphicsSettings.FewerFlashes;
        GraphicsSettings.SetFewerFlashesForTest(true);
        Main.ExplosionForTest(at, 6f);
        if (Cores() != 0) Fail("Weniger Blitze an, der helle Kern kommt trotzdem");
        GraphicsSettings.SetFewerFlashesForTest(false);
        Main.ExplosionForTest(at, 6f);
        if (Cores() != 1) Fail($"Große Explosion mit {Cores()} hellen Kernen statt einem");
        GraphicsSettings.SetFewerFlashesForTest(before);
    }

    private void CheckShadows()
    {
        var sun = Main.GetNodeOrNull<DirectionalLight3D>("Sun");
        if (sun == null) { Fail("keine Sonne"); return; }
        if (GraphicsSettings.Shadows != ShadowQuality.High) Fail($"Schatten-Standard {GraphicsSettings.Shadows}");
        if (!sun.ShadowEnabled || sun.DirectionalShadowMode != DirectionalLight3D.ShadowMode.Parallel2Splits
            || !Mathf.IsEqualApprox(sun.DirectionalShadowMaxDistance, GraphicsSettings.HighDistance))
            Fail($"Sonne: {sun.ShadowEnabled}, {sun.DirectionalShadowMode}, {sun.DirectionalShadowMaxDistance} m");
        int high = GraphicsSettings.ApplyShadows(Main);
        GraphicsSettings.SetForTest(ShadowQuality.Low);
        int low = GraphicsSettings.ApplyShadows(Main);
        if (low >= high || low == 0) Fail($"Niedrig wirft nicht weniger Schatten ({low} gegen {high})");
        GraphicsSettings.SetForTest(ShadowQuality.Off);
        GraphicsSettings.ApplyShadows(Main);
        if (sun.ShadowEnabled) Fail("Schatten aus, Sonne wirft trotzdem");
        GraphicsSettings.SetForTest(ShadowQuality.High);
        if (GraphicsSettings.ApplyShadows(Main) != high) Fail("Zurück auf hoch: andere Werferzahl");
        GD.Print($"Schattenwerfer hoch {high}, niedrig {low}");
    }

    private void Finish()
    {
        if (_error.Length == 0)
        {
            GD.Print($"TIPPS-TEST OK (Rollen bei {_rolesAt / 60f:0.0} s, Wagen bei {_taskAt / 60f:0.0} s)");
            Main.GetTree().Quit(0);
        }
        else
        {
            GD.PrintErr($"TIPPS-TEST FEHLER: {_error}");
            Main.GetTree().Quit(1);
        }
    }
}
