using System.Linq;
using Godot;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Einstiegsszene. Im Moment nur Greybox-Boden, Kamera und Licht.
/// Mit dem Benutzer-Argument <c>--smoke-test</c> läuft das Spiel ein paar Physik-Frames,
/// prüft, dass die Core-Bibliothek geladen ist, und beendet sich mit Exit-Code 0 (für CI).
/// Aufruf: <c>godot --headless --path game -- --smoke-test</c>
/// </summary>
public partial class Main : Node3D
{
    private const int SmokeTestFrames = 120;

    private bool _smokeTest;
    private int _physicsFrames;

    public override void _Ready()
    {
        _smokeTest = OS.GetCmdlineUserArgs().Contains("--smoke-test");
        var info = Engine.GetVersionInfo();
        GD.Print($"Zwei am Steuer startet. Godot {info["string"]}, Physik {Engine.PhysicsTicksPerSecond} Hz.");
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_smokeTest) return;

        _physicsFrames++;
        if (_physicsFrames < SmokeTestFrames) return;

        var stat = new ModifiableStat(10f);
        stat.AddModifier(new StatModifier(StatModifierKind.PercentAdditive, 1f, "smoke"));
        bool coreOk = Mathf.IsEqualApprox(stat.Value, 20f);

        GD.Print(coreOk
            ? $"SMOKE-TEST OK: {_physicsFrames} Physik-Frames, Core-Bibliothek geladen."
            : "SMOKE-TEST FEHLER: Core-Bibliothek liefert falschen Wert.");
        GetTree().Quit(coreOk ? 0 : 1);
    }
}
