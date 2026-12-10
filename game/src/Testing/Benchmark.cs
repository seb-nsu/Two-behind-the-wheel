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
/// <para>Seit 10.12.2026 (Leistungsrunde) zusätzlich Bildzeit (Ø, p99), Zeichenaufrufe, Objekte und Dreiecke pro Bild
/// sowie die Szene (Nodes, Mesh-Instanzen, davon mit Schatten, Physikkörper). Mit <c>--biom=</c> je Biom,
/// <c>--gegner=N</c> ändert die Gegnerzahl nicht (fest 300), <c>--csv=datei</c> hängt eine Zeile an.
/// Alle Biome nacheinander: <c>tools/leistung.sh</c> bzw. <c>tools\leistung.ps1</c>.</para>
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
    private readonly System.Collections.Generic.List<double> _frames = new();
    private double _drawSum, _objSum, _primSum, _drawMax;
    private ulong _lastFrameUsec;
    private ulong _lastDrawn;
    private readonly System.Collections.Generic.Dictionary<string, int> _busy = new();
    private double _renderSum, _hudSum, _mainSum, _activeSum, _pairSum;

    public Benchmark(Main main) : base(main) { }

    public override bool AimsAhead => true;
    public override string? DefaultLanguage => "de";

    /// <summary>300 Gegner dauerhaft, der Wagen ist unverwundbar.</summary>
    public override void Prepare()
    {
        Main.Combat.StressTest = true;
        Main.Combat.GodMode = true;
        // Gegenprobe: ohne Props (alle Physikkörper der Arena weg), um Engine-Physik vom Rest zu trennen.
        if (OS.GetCmdlineUserArgs().Contains("--ohne-interpolation")) Main.GetTree().PhysicsInterpolation = false;
        if (OS.GetCmdlineUserArgs().Contains("--ohne-props"))
            foreach (var n in Main.GetTree().GetNodesInGroup(ZweiAmSteuer.World.BreakableProp.Group)) n.QueueFree();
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
        _renderSum += Main.RenderMs;
        _hudSum += Main.HudMs;
        _mainSum += Main.MainMs;
        _activeSum += Performance.GetMonitor(Performance.Monitor.Physics3DActiveObjects);
        _pairSum += Performance.GetMonitor(Performance.Monitor.Physics3DCollisionPairs);
        // Bildzeit: Wanduhr zwischen zwei gezeichneten Bildern (mehrere Physik-Ticks können auf ein Bild fallen).
        ulong drawn = (ulong)Engine.GetFramesDrawn();
        if (drawn != _lastDrawn)
        {
            ulong now = Time.GetTicksUsec();
            if (_lastFrameUsec != 0) _frames.Add((now - _lastFrameUsec) / 1000.0 / System.Math.Max(1UL, drawn - _lastDrawn));
            _lastFrameUsec = now;
            _lastDrawn = drawn;
        }
        double draws = Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame);
        _drawSum += draws;
        _drawMax = System.Math.Max(_drawMax, draws);
        _objSum += Performance.GetMonitor(Performance.Monitor.RenderTotalObjectsInFrame);
        _primSum += Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame);
    }

    /// <summary>Was in der Szene steht: Nodes, sichtbare Mesh-Instanzen, davon mit Schatten, Physikkörper, Lichter.</summary>
    private (int Nodes, int Meshes, int Shadow, int Multi, int Bodies, int Lights) Scene()
    {
        int nodes = 0, meshes = 0, shadow = 0, multi = 0, bodies = 0, lights = 0;
        var stack = new System.Collections.Generic.Stack<Node>();
        stack.Push(Main.GetTree().Root);
        while (stack.Count > 0)
        {
            var n = stack.Pop();
            nodes++;
            switch (n)
            {
                case MeshInstance3D m when m.IsVisibleInTree():
                    meshes++;
                    if (m.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off) shadow++;
                    break;
                case MultiMeshInstance3D mm when mm.IsVisibleInTree():
                    multi++;
                    if (mm.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off) shadow++;
                    break;
                case PhysicsBody3D:
                    bodies++;
                    break;
                case Light3D l when l.IsVisibleInTree():
                    lights++;
                    break;
            }
            if (n.IsPhysicsProcessing() || n.IsProcessing() || n.IsPhysicsProcessingInternal())
            {
                string key = n.GetClass() + (n.IsPhysicsProcessingInternal() ? "(intern)" : "");
                _busy.TryGetValue(key, out int had);
                _busy[key] = had + 1;
            }
            foreach (var c in n.GetChildren()) stack.Push(c);
        }
        if (OS.GetCmdlineUserArgs().Contains("--knoten"))
            GD.Print("LEISTUNG Knoten mit Process: " + string.Join(", ", _busy.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Key} {kv.Value}")));
        return (nodes, meshes, shadow, multi, bodies, lights);
    }

    public override void Check(uint t)
    {
        string? cap = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--capture="))?.Substring("--capture=".Length);
        if (cap != null && t is 400 or 900)
            Main.GetViewport().GetTexture().GetImage().SavePng($"{cap}/bench_{t}.png");
        if (t < End) return;
        _samples.Sort();
        _frames.Sort();
        double avg = _samples.Average();
        double p99 = _samples[(int)(_samples.Count * 0.99)];
        double max = _samples[^1];
        GD.Print($"BENCHMARK: {_samples.Count} Ticks, Gegner min {_minEnemies}, Kampf-Tick Ø {avg:0.000} ms, " +
                 $"p99 {p99:0.000} ms, max {max:0.000} ms, Physik-Frame Ø {_physicsSum / System.Math.Max(1, _fpsCount):0.000} ms " +
                 $"(max {_physicsMax:0.00} ms, {ProjectSettings.GetSetting("physics/3d/physics_engine")}), FPS Ø {_fpsSum / System.Math.Max(1, _fpsCount):0}");
        int n = System.Math.Max(1, _fpsCount);
        double fAvg = _frames.Count > 0 ? _frames.Average() : 0, fP99 = _frames.Count > 0 ? _frames[(int)(_frames.Count * 0.99)] : 0;
        var sc = Scene();
        string biome = ZweiAmSteuer.Net.NetSession.Biome.ToString();
        GD.Print($"LEISTUNG {biome}: Gegner zeichnen Ø {_renderSum / n:0.000} ms, HUD+Zustand Ø {_hudSum / n:0.000} ms, Main gesamt Ø {_mainSum / n:0.000} ms, aktive Körper Ø {_activeSum / n:0}, Kontaktpaare Ø {_pairSum / n:0}, Bildzeit Ø {fAvg:0.0} ms, p99 {fP99:0.0} ms, Zeichenaufrufe Ø {_drawSum / n:0} (max {_drawMax:0}), " +
                 $"Objekte Ø {_objSum / n:0}, Dreiecke Ø {_primSum / n / 1000:0}k, Nodes {sc.Nodes}, Meshes {sc.Meshes} " +
                 $"(Schatten {sc.Shadow}), MultiMeshes {sc.Multi}, Körper {sc.Bodies}, Lichter {sc.Lights}");
        string? csv = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--csv="))?.Substring("--csv=".Length);
        if (csv != null)
        {
            bool fresh = !System.IO.File.Exists(csv);
            using var w = new System.IO.StreamWriter(csv, append: true);
            if (fresh) w.WriteLine("biom;kampf_ms;kampf_p99;zeichnen_ms;hud_ms;physik_ms;bild_ms;bild_p99;fps;zeichenaufrufe;objekte;dreiecke;nodes;meshes;schatten;multimeshes;koerper;lichter");
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            w.WriteLine(string.Join(";", biome, avg.ToString("0.000", inv), p99.ToString("0.000", inv),
                (_renderSum / n).ToString("0.000", inv), (_hudSum / n).ToString("0.000", inv),
                (_physicsSum / n).ToString("0.000", inv), fAvg.ToString("0.0", inv), fP99.ToString("0.0", inv),
                (_fpsSum / n).ToString("0", inv), (_drawSum / n).ToString("0", inv), (_objSum / n).ToString("0", inv),
                (_primSum / n).ToString("0", inv), sc.Nodes, sc.Meshes, sc.Shadow, sc.Multi, sc.Bodies, sc.Lights));
        }
        Main.GetTree().Quit(0);
    }
}
