using System.Collections.Generic;
using Godot;

namespace ZweiAmSteuer.World;

/// <summary>Muster des Boden-Shaders <c>spatial_welt_boden.gdshader</c> (Grafikplan Schritt 2, 09.12.2026).</summary>
public enum SurfacePattern
{
    Noise = 0,
    Sand = 1,
    Grass = 2,
    Asphalt = 3,
    Paving = 4,
    Planks = 5,
    Basalt = 6,
    Water = 7,
    Lava = 8,
    Gravel = 9,
    ForestFloor = 10,
    WetSand = 11,
}

/// <summary>
/// Gibt flachen Flächen ein Pixelmuster in Weltkoordinaten statt einer einzigen Farbe (Grafikplan Schritt 2).
/// Läuft nach dem Aufbau einer Arena über alle Meshes: Was flach und groß ist (Höhe bis 1 m, mindestens
/// <see cref="MinArea"/> m² Grundfläche) und ein PS1-Material trägt, bekommt das Boden-Material. Welches Muster,
/// bestimmt die Tabelle des Aufrufers über die Farbe; unbekannte Farben bekommen leichtes Rauschen.
/// Farbe, Transparenz und „unshaded“ bleiben erhalten, damit Spielregeln, die an Farben hängen, nichts merken.
/// </summary>
public static class SurfaceLook
{
    public const float MinArea = 12f;
    private const float MaxHeight = 1.01f;

    private static Shader? s_shader;
    private static readonly Dictionary<(SurfacePattern, Color, bool, int), ShaderMaterial> s_cache = new();

    /// <summary>Boden-Material mit Muster; gleiche Eingaben teilen ein Material.</summary>
    public static ShaderMaterial Mat(SurfacePattern pattern, Color c, bool unshaded = false, int plankAxis = 0)
    {
        var key = (pattern, c, unshaded, plankAxis);
        if (s_cache.TryGetValue(key, out var cached) && IsInstanceValid(cached))
            return cached;
        s_shader ??= GD.Load<Shader>("res://shaders/spatial_welt_boden.gdshader");
        var m = new ShaderMaterial { Shader = s_shader };
        m.SetShaderParameter("albedo", c);
        m.SetShaderParameter("pattern", (int)pattern);
        m.SetShaderParameter("unshaded", unshaded);
        m.SetShaderParameter("plank_axis", plankAxis);
        s_cache[key] = m;
        return m;
    }

    private static bool IsInstanceValid(GodotObject o) => GodotObject.IsInstanceValid(o);

    /// <summary>Alle flachen Flächen unter <paramref name="root"/> umstellen. Gibt die Zahl der umgestellten Meshes zurück.</summary>
    public static int Apply(Node root, System.Func<Color, SurfacePattern?> classify)
    {
        int n = 0;
        Walk(root, classify, ref n);
        return n;
    }

    private static void Walk(Node node, System.Func<Color, SurfacePattern?> classify, ref int n)
    {
        if (node is MeshInstance3D mi && mi.Mesh != null && TryConvert(mi, classify))
            n++;
        foreach (Node child in node.GetChildren())
            Walk(child, classify, ref n);
    }

    private static bool TryConvert(MeshInstance3D mi, System.Func<Color, SurfacePattern?> classify)
    {
        if (mi.Mesh.GetSurfaceCount() != 1) return false;
        var aabb = mi.Mesh.GetAabb();
        var scale = mi.GlobalTransform.Basis.Scale;
        Vector3 size = aabb.Size * new Vector3(Mathf.Abs(scale.X), Mathf.Abs(scale.Y), Mathf.Abs(scale.Z));
        if (size.Y > MaxHeight || size.X * size.Z < MinArea) return false;
        // Nur waagerechte Flächen: gekippte Meshes (Rampen, Dächer) behalten ihre Farbe.
        if (mi.GlobalTransform.Basis.Y.Normalized().Dot(Vector3.Up) < 0.98f) return false;
        if ((mi.MaterialOverride ?? mi.GetActiveMaterial(0)) is not ShaderMaterial src) return false;
        string path = src.Shader?.ResourcePath ?? "";
        bool unshaded = path.EndsWith("ps1_unshaded.gdshader");
        if (!unshaded && !path.EndsWith("ps1_lit.gdshader")) return false;
        if (src.GetShaderParameter("use_vertex_color").AsBool()) return false;
        var c = src.GetShaderParameter("albedo").AsColor();
        var pattern = classify(c) ?? SurfacePattern.Noise;
        // Planken: Bretter quer zur langen Seite, wie bei Stegen und Bohlenwegen.
        int axis = size.X >= size.Z ? 0 : 1;
        var mat = Mat(pattern, c, unshaded, axis);
        if (mi.MaterialOverride != null) mi.MaterialOverride = mat;
        else mi.SetSurfaceOverrideMaterial(0, mat);
        return true;
    }

    /// <summary>Farbe gleich einer Tabellenfarbe (Konstanten aus dem Code, daher exakter Vergleich mit kleiner Toleranz).</summary>
    public static bool Same(Color a, Color b) =>
        Mathf.Abs(a.R - b.R) < 0.004f && Mathf.Abs(a.G - b.G) < 0.004f && Mathf.Abs(a.B - b.B) < 0.004f;
}
