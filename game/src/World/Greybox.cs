using Godot;

namespace ZweiAmSteuer.World;

/// <summary>Hilfen für Greybox-Geometrie: Meshes und Materialien ohne Assets.</summary>
public static class Greybox
{
    public static StandardMaterial3D Mat(Color c, bool unshaded = false) => new()
    {
        AlbedoColor = c,
        ShadingMode = unshaded ? BaseMaterial3D.ShadingModeEnum.Unshaded : BaseMaterial3D.ShadingModeEnum.PerPixel,
        Transparency = c.A < 1f ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled,
    };

    public static MeshInstance3D Box(Vector3 size, Color c, Vector3 pos = default)
    {
        return new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = Mat(c) }, Position = pos };
    }

    public static MeshInstance3D Cylinder(float radius, float height, Color c, Vector3 pos = default, float topRadius = -1f)
    {
        return new MeshInstance3D
        {
            Mesh = new CylinderMesh { BottomRadius = radius, TopRadius = topRadius < 0 ? radius : topRadius, Height = height, Material = Mat(c) },
            Position = pos,
        };
    }

    public static CollisionShape3D BoxShape(Vector3 size, Vector3 pos = default) =>
        new() { Shape = new BoxShape3D { Size = size }, Position = pos };

    public static CollisionShape3D CylinderShape(float radius, float height, Vector3 pos = default) =>
        new() { Shape = new CylinderShape3D { Radius = radius, Height = height }, Position = pos };
}
