using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Zeit der Grafikkarte und einzeln abschaltbare Effekte für <see cref="Benchmark"/> (29.12.2026).
/// Aus dem Baustein „Leistungsmessung“ der Spiele-Basis übernommen und an die vorhandene Messung gehängt.
/// </summary>
internal sealed class GraphicsCost
{
    /// <summary>Ein abschaltbarer Effekt: Ist er gerade an? Ausschalten, und danach den alten Stand herstellen.</summary>
    public sealed record Effect(string Name, Func<bool> IsOn, Action Off, Action Restore);

    private readonly Node _root;
    private readonly List<double> _gpu = new();
    private List<Rid> _viewports = new();
    private double _cpu;

    public GraphicsCost(Node root) => _root = root;

    /// <summary>
    /// Messung für das Hauptfenster und alle Unterfenster einschalten, die jedes Bild neu gezeichnet werden. Eines, das
    /// nur einmal oder bei Bedarf zeichnet, behielte seinen letzten Wert und zählte doppelt.
    /// </summary>
    public void Begin()
    {
        _gpu.Clear();
        _cpu = 0;
        _viewports = All<Viewport>().Where(DrawsEveryFrame).Select(v => v.GetViewportRid()).ToList();
        foreach (var rid in _viewports) RenderingServer.ViewportSetMeasureRenderTime(rid, true);
    }

    /// <summary>Einmal je gezeichnetem Bild.</summary>
    public void Sample()
    {
        _gpu.Add(_viewports.Sum(RenderingServer.ViewportGetMeasuredRenderTimeGpu));
        _cpu += _viewports.Sum(RenderingServer.ViewportGetMeasuredRenderTimeCpu) + RenderingServer.GetFrameSetupTimeCpu();
    }

    /// <summary>Mittel, p99 und Zeichenvorbereitung auf der CPU in ms. Null, wenn nichts gemessen wurde (headless, Treiber ohne Zeitstempel).</summary>
    public (double Gpu, double P99, double Cpu)? Result()
    {
        if (_gpu.Count == 0) return null;
        _gpu.Sort();
        return _gpu[^1] > 0 ? (_gpu.Average(), _gpu[(int)(_gpu.Count * 0.99)], _cpu / _gpu.Count) : null;
    }

    private static bool DrawsEveryFrame(Viewport v) => v is not SubViewport s || s.RenderTargetUpdateMode switch
    {
        SubViewport.UpdateMode.Always => true,
        SubViewport.UpdateMode.WhenVisible or SubViewport.UpdateMode.WhenParentVisible => s.GetParent() is not CanvasItem parent || parent.IsVisibleInTree(),
        _ => false,
    };

    /// <summary>
    /// Verlangte Effekte (<c>alle</c> oder Namen mit Komma), die in der Szene an sind. Ein unbekannter Name gibt einen
    /// Fehlertext, ein ausgeschalteter eine Zeile auf der Konsole.
    /// </summary>
    public (Queue<Effect> Open, string? Error) Plan(string wanted)
    {
        var open = new Queue<Effect>();
        var all = Effects().ToList();
        var names = wanted.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        bool every = names.Contains("alle");
        if (names.FirstOrDefault(n => n != "alle" && all.All(e => e.Name != n)) is { } unknown)
            return (open, $"Effekt „{unknown}“ unbekannt, es gibt alle, {string.Join(", ", all.Select(e => e.Name))}");
        foreach (var e in all.Where(e => every || names.Contains(e.Name)))
        {
            if (e.IsOn()) open.Enqueue(e);
            else if (names.Contains(e.Name)) GD.Print($"LEISTUNG {e.Name} ist in der Szene aus, übersprungen");
        }
        return (open, open.Count == 0 ? "keiner der verlangten Effekte ist in der Szene an" : null);
    }

    private IEnumerable<Effect> Effects()
    {
        var envs = All<WorldEnvironment>().Select(w => w.Environment).Concat(All<Camera3D>().Select(c => c.Environment))
            .Where(e => e is not null).Select(e => e!).Distinct().ToList();
        var lights = All<Light3D>().ToList();
        yield return Switch("ssao", envs, e => e.SsaoEnabled, (e, v) => e.SsaoEnabled = v, false);
        yield return Switch("glow", envs, e => e.GlowEnabled, (e, v) => e.GlowEnabled = v, false);
        yield return Switch("nebel", envs, e => e.FogEnabled, (e, v) => e.FogEnabled = v, false);
        yield return Switch("volumennebel", envs, e => e.VolumetricFogEnabled, (e, v) => e.VolumetricFogEnabled = v, false);
        yield return Switch("farbkorrektur", envs, e => e.AdjustmentEnabled, (e, v) => e.AdjustmentEnabled = v, false);
        yield return Switch("tonwert", envs, e => e.TonemapMode, (e, v) => e.TonemapMode = v, Godot.Environment.ToneMapper.Linear);
        yield return Switch("schatten", lights, l => l.ShadowEnabled, (l, v) => l.ShadowEnabled = v, false);
        yield return Switch("msaa", All<Viewport>().ToList(), v => v.Msaa3D, (v, m) => v.Msaa3D = m, Viewport.Msaa.Disabled);
        // Eigene: Farbtiefe mit Dithering (Bildschirm-Shader), Boden-Muster und das Lichtnetz auf dem Wasser.
        yield return Switch("ps1", All<Ps1Look>().SelectMany(p => p.GetChildren().OfType<ColorRect>()).ToList(), r => r.Visible, (r, v) => r.Visible = v, false);
        var meshes = All<MeshInstance3D>().ToList();
        yield return Shader("boden", meshes, "spatial_welt_boden");
        yield return Shader("kaustik", meshes, "spatial_kaustik");
    }

    /// <summary>Flächen mit einem bestimmten Shader zum Vergleich einfarbig zeichnen (PS1-Material gleicher Farbe).</summary>
    private static Effect Shader(string name, List<MeshInstance3D> meshes, string file)
    {
        var hit = meshes.Where(m => m.Mesh is { } mesh && mesh.GetSurfaceCount() > 0 && m.GetActiveMaterial(0) is ShaderMaterial s && s.Shader.ResourcePath.EndsWith(file + ".gdshader")).ToList();
        var old = new List<(MeshInstance3D Mesh, Material? Material)>();
        bool Shows(MeshInstance3D m) => GodotObject.IsInstanceValid(m) && m.GetActiveMaterial(0) is ShaderMaterial s && s.Shader.ResourcePath.EndsWith(file + ".gdshader");
        return new Effect(name, () => hit.Any(Shows),
            () =>
            {
                old = hit.Where(GodotObject.IsInstanceValid).Select(m => (m, m.MaterialOverride)).ToList()!;
                foreach (var (m, _) in old) m.MaterialOverride = Greybox.Mat(((ShaderMaterial)m.GetActiveMaterial(0)).GetShaderParameter("albedo").AsColor());
            },
            () => { foreach (var (m, mat) in old) if (GodotObject.IsInstanceValid(m)) m.MaterialOverride = mat; });
    }

    /// <summary>Effekt über einen Wert an mehreren Objekten; <paramref name="off"/> heißt aus. Alte Werte werden gemerkt.</summary>
    private static Effect Switch<T, TValue>(string name, IReadOnlyList<T> targets, Func<T, TValue> get, Action<T, TValue> set, TValue off) where T : GodotObject
    {
        var old = new List<(T Target, TValue Value)>();
        bool Active(T x) => GodotObject.IsInstanceValid(x) && !EqualityComparer<TValue>.Default.Equals(get(x), off);
        return new Effect(name, () => targets.Any(Active),
            () =>
            {
                old = targets.Where(Active).Select(x => (x, get(x))).ToList();
                foreach (var (x, _) in old) set(x, off);
            },
            () => { foreach (var (x, v) in old) if (GodotObject.IsInstanceValid(x)) set(x, v); });
    }

    private IEnumerable<T> All<T>() where T : Node
    {
        var stack = new Stack<Node>();
        stack.Push(_root);
        while (stack.Count > 0)
        {
            var n = stack.Pop();
            if (n is T hit) yield return hit;
            foreach (var c in n.GetChildren()) stack.Push(c);
        }
    }
}
