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
/// Performance-Messung (Aufgabe 1.11): <c>--benchmark</c> hält 300 Gegner, das Fahrzeug fährt Kreise und schießt,
/// nach 20 s wird die Kampf-Rechenzeit pro Tick und die Bildrate ausgegeben.
/// </summary>
internal sealed class Benchmark : RunScript
{
    private const uint Warmup = 120;
    private const uint End = Warmup + 1200;
    private readonly System.Collections.Generic.List<double> _samples = new();
    private double _fpsSum;
    private double _physicsSum;
    private double _physicsMax;
    private int _fpsCount;
    private int _minEnemies = int.MaxValue;

    public Benchmark(Main main) : base(main) { }

    public override bool AimsAhead => true;
    public override string? DefaultLanguage => "de";

    /// <summary>300 Gegner dauerhaft, der Wagen ist unverwundbar.</summary>
    public override void Prepare()
    {
        Main.Combat.StressTest = true;
        Main.Combat.GodMode = true;
    }

    public override bool Fill(uint t, PlayerInputPacket[] packets)
    {
        packets[0] = new PlayerInputPacket { Tick = t, Primary = 0.8f, StickLeft = new System.Numerics.Vector2(0.45f, 0f) };
        packets[1] = new PlayerInputPacket { Tick = t, Primary = 1f };
        return true;
    }

    public override void Record(double ms)
    {
        if (Main.Tick <= Warmup) return;
        _samples.Add(ms);
        _minEnemies = System.Math.Min(_minEnemies, Main.Combat.Enemies.Count);
        _fpsSum += Engine.GetFramesPerSecond();
        // Ganzer Physik-Frame (Engine-Physik plus alle _PhysicsProcess), zum Vergleich Godot-Physik gegen Jolt.
        double phys = Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000.0;
        _physicsSum += phys;
        _physicsMax = System.Math.Max(_physicsMax, phys);
        _fpsCount++;
    }

    public override void Check(uint t)
    {
        string? cap = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--capture="))?.Substring("--capture=".Length);
        if (cap != null && t is 400 or 900)
            Main.GetViewport().GetTexture().GetImage().SavePng($"{cap}/bench_{t}.png");
        if (t < End) return;
        _samples.Sort();
        double avg = _samples.Average();
        double p99 = _samples[(int)(_samples.Count * 0.99)];
        double max = _samples[^1];
        GD.Print($"BENCHMARK: {_samples.Count} Ticks, Gegner min {_minEnemies}, Kampf-Tick Ø {avg:0.000} ms, " +
                 $"p99 {p99:0.000} ms, max {max:0.000} ms, Physik-Frame Ø {_physicsSum / System.Math.Max(1, _fpsCount):0.000} ms " +
                 $"(max {_physicsMax:0.00} ms, {ProjectSettings.GetSetting("physics/3d/physics_engine")}), FPS Ø {_fpsSum / System.Math.Max(1, _fpsCount):0}");
        Main.GetTree().Quit(0);
    }
}
