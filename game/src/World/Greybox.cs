using Godot;

namespace ZweiAmSteuer.World;

/// <summary>Hilfen für Greybox-Geometrie: Meshes und Materialien ohne Assets.</summary>
public static class Greybox
{
    private static Shader? s_lit, s_unshaded;

    /// <summary>PS1-Material (Aufgabe 3.1): Vertex-Snapping, affine Texturen, Dither-Transparenz.</summary>
    public static ShaderMaterial Mat(Color c, bool unshaded = false, bool vertexColor = false)
    {
        s_lit ??= GD.Load<Shader>("res://shaders/ps1_lit.gdshader");
        s_unshaded ??= GD.Load<Shader>("res://shaders/ps1_unshaded.gdshader");
        var m = new ShaderMaterial { Shader = unshaded ? s_unshaded : s_lit };
        m.SetShaderParameter("albedo", c);
        if (vertexColor) m.SetShaderParameter("use_vertex_color", true);
        return m;
    }

    /// <summary>Farbe eines <see cref="Mat"/> nachträglich ändern.</summary>
    public static void SetColor(ShaderMaterial m, Color c) => m.SetShaderParameter("albedo", c);

    public static MeshInstance3D Box(Vector3 size, Color c, Vector3 pos = default)
    {
        return new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = Mat(c) }, Position = pos };
    }

    public static MeshInstance3D Cylinder(float radius, float height, Color c, Vector3 pos = default, float topRadius = -1f)
    {
        return new MeshInstance3D
        {
            Mesh = new CylinderMesh { BottomRadius = radius, TopRadius = topRadius < 0 ? radius : topRadius, Height = height, RadialSegments = 16, Rings = 1, Material = Mat(c) },
            Position = pos,
        };
    }

    public static CollisionShape3D BoxShape(Vector3 size, Vector3 pos = default) =>
        new() { Shape = new BoxShape3D { Size = size }, Position = pos };

    public static CollisionShape3D CylinderShape(float radius, float height, Vector3 pos = default) =>
        new() { Shape = new CylinderShape3D { Radius = radius, Height = height }, Position = pos };
}
