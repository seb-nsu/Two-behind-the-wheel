using System.Collections.Generic;
using System.Linq;
using Godot;

namespace ZweiAmSteuer.World;

/// <summary>
/// Bildversuche (29.12.2026): Änderungen am Bild, über die noch entschieden wird. Jeder ist einzeln schaltbar und
/// standardmäßig aus: <c>-- --versuch=glow,tonwert,kaustik,wucht</c>. Bilder, Kosten und Urteil stehen in
/// <c>docs/BILDVERSUCHE.md</c>.
/// </summary>
public static class LookTrials
{
    /// <summary>Leuchten um Scheinwerfer (Nachtschicht) und Turbo-Flamme.</summary>
    public const string Glow = "glow";
    /// <summary>Tonwertkurve „Filmic“ statt linear.</summary>
    public const string Tonemap = "tonwert";
    /// <summary>Lichtnetz auf dem Badesee (Campingplatz) und im Hafenbecken.</summary>
    public const string Caustics = "kaustik";
    /// <summary>Explosionen mit hellem Kern beim Einschlag und Rauch als Nachwirkung.</summary>
    public const string Punch = "wucht";

    public static readonly string[] Names = { Glow, Tonemap, Caustics, Punch };

    private static HashSet<string>? s_on;

    public static bool On(string name) => (s_on ??= Parse(OS.GetCmdlineUserArgs())).Contains(name);

    private static HashSet<string> Parse(string[] args)
    {
        var on = new HashSet<string>();
        foreach (string a in args.Where(a => a.StartsWith("--versuch=")))
            foreach (string n in a["--versuch=".Length..].Split(',', System.StringSplitOptions.TrimEntries | System.StringSplitOptions.RemoveEmptyEntries))
            {
                if (Names.Contains(n)) on.Add(n);
                else GD.PushWarning($"Bildversuch „{n}“ unbekannt, es gibt {string.Join(", ", Names)}");
            }
        return on;
    }

    /// <summary>Helle Farbe für das Leuchten: ohne den Versuch unverändert, mit ihm über 1 (nur das überstrahlt).</summary>
    public static Color Bright(Color c, float factor) =>
        On(Glow) ? new Color(c.R * factor, c.G * factor, c.B * factor, c.A) : c;

    /// <summary>Leuchten und Tonwertkurve ins Environment der Szene (nach dem Licht des Bioms).</summary>
    public static void ApplyEnvironment(Godot.Environment env)
    {
        if (On(Glow))
        {
            env.GlowEnabled = true;
            env.GlowNormalized = false;
            env.GlowIntensity = 0.7f;
            env.GlowStrength = 1f;
            env.GlowBloom = 0f; // nur was über der Schwelle liegt, kein Schleier über dem ganzen Bild
            env.GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Additive;
            env.GlowHdrThreshold = 1.6f; // Sand und weiße Flächen in der Sonne bleiben darunter
        }
        if (On(Tonemap)) { env.TonemapMode = Godot.Environment.ToneMapper.Filmic; env.TonemapWhite = 2f; }
    }

    /// <summary>Wasserflächen unter <paramref name="arena"/> auf das Lichtnetz umstellen (nur See und Hafen).</summary>
    public static int ApplyWater(Node arena)
    {
        if (!On(Caustics)) return 0;
        var res = GD.Load<Shader>("res://shaders/spatial_kaustik.gdshader");
        int n = 0;
        var stack = new Stack<Node>();
        stack.Push(arena);
        while (stack.Count > 0)
        {
            var node = stack.Pop();
            foreach (var c in node.GetChildren()) stack.Push(c);
            if (node is not MeshInstance3D { Mesh: not null } mi || mi.GetActiveMaterial(0) is not ShaderMaterial m) continue;
            if (m.GetShaderParameter("pattern") is not { VariantType: Variant.Type.Int } p || p.AsInt32() != (int)SurfacePattern.Water) continue;
            var mat = new ShaderMaterial { Shader = res };
            mat.SetShaderParameter("albedo", m.GetShaderParameter("albedo"));
            mat.SetShaderParameter("pixel_je_meter", 8f); // Raster des Boden-Shaders, glatte Linien fallen aus dem PS1-Look
            mat.SetShaderParameter("staerke", 0.8f);
            mat.SetShaderParameter("dichte", 0.6f);
            mat.SetShaderParameter("breite", 0.28f);
            if (mi.MaterialOverride != null) mi.MaterialOverride = mat;
            else mi.SetSurfaceOverrideMaterial(0, mat);
            n++;
        }
        return n;
    }

    /// <summary>Einschlag und Nachwirkung zum Ring dazu: heller Kern für drei Bilder, danach Rauchwürfel und ein dunkler Fleck.</summary>
    public static void AddPunch(Node parent, Vector3 center, float radius, Color color)
    {
        if (!On(Punch) || radius < 2.5f) return; // kleine Platzer bleiben ruhig, sonst wird die Meute zum Blitzgewitter
        var core = new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = radius * 0.55f, Height = radius * 0.8f, RadialSegments = 8, Rings = 4, Material = Greybox.Mat(Bright(new Color(1f, 0.97f, 0.8f), 2f), unshaded: true) },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        parent.AddChild(core);
        core.GlobalPosition = center with { Y = 0.6f };
        var flash = core.CreateTween();
        flash.TweenInterval(0.05);
        flash.TweenProperty(core, "scale", Vector3.One * 0.05f, 0.08);
        flash.TweenCallback(Callable.From(core.QueueFree));

        var spot = new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = radius * 0.6f, BottomRadius = radius * 0.6f, Height = 0.02f, RadialSegments = 10, Rings = 1, Material = Greybox.Mat(new Color(0.12f, 0.1f, 0.12f, 0.45f), unshaded: true) },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        parent.AddChild(spot);
        spot.GlobalPosition = center with { Y = 0.36f };
        var fade = spot.CreateTween();
        fade.TweenInterval(0.9);
        fade.TweenProperty(spot, "scale", new Vector3(0.05f, 1f, 0.05f), 0.4);
        fade.TweenCallback(Callable.From(spot.QueueFree));

        var smoke = Greybox.Mat(color.Lerp(new Color(0.35f, 0.33f, 0.36f), 0.75f) with { A = 0.8f }, unshaded: true);
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.Tau / 6f + radius;
            var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            var puff = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = Vector3.One * radius * 0.28f, Material = smoke },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            parent.AddChild(puff);
            puff.GlobalPosition = center + dir * radius * 0.35f + Vector3.Up * 0.8f;
            var rise = puff.CreateTween();
            rise.TweenProperty(puff, "position", puff.Position + dir * radius * 0.45f + Vector3.Up * (1.6f + i % 3 * 0.5f), 0.7);
            rise.Parallel().TweenProperty(puff, "scale", Vector3.One * 0.05f, 0.7).SetDelay(0.15);
            rise.TweenCallback(Callable.From(puff.QueueFree));
        }
    }

    /// <summary>Leuchtende Streuscheiben an den Nachtlampen (nur mit <see cref="Glow"/>, sonst gäbe es nichts zum Überstrahlen).</summary>
    public static void AddLens(Node3D lamps, Vector3 at)
    {
        if (!On(Glow)) return;
        lamps.AddChild(new MeshInstance3D
        {
            Name = at.X < 0 ? "StreuscheibeLinks" : "StreuscheibeRechts",
            Mesh = new BoxMesh { Size = new Vector3(0.45f, 0.4f, 0.12f), Material = Greybox.Mat(Bright(new Color(1f, 0.95f, 0.8f), 2f), unshaded: true) },
            Position = at,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }
}
