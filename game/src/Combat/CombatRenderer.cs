using Godot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.Combat;

/// <summary>
/// Zeichnet Gegner, Projektile und Drops aus den Core-Arrays per <see cref="MultiMeshInstance3D"/> (GPU-Instancing, GDD 15.1)
/// sowie die beiden Waffelräder. Keine Nodes pro Gegner.
/// </summary>
public partial class CombatRenderer : Node3D
{
    private static readonly Color GnomeRed = new(0.25f, 0.45f, 0.85f); // Gartenzwerg-Mob (Platzhalter: blaue Kapseln)
    private static readonly Color EliteViolet = new(0.55f, 0.2f, 0.8f);
    private static readonly Color InspectorOrange = new(1f, 0.45f, 0.05f); // Ordnungsamt-Inspektor
    private static readonly Color SlowedBlue = new(0.65f, 0.85f, 1f);
    private static readonly Color[] SprinkleColors =
    {
        new(1f, 0.3f, 0.5f), new(0.3f, 0.8f, 1f), new(1f, 0.9f, 0.2f), new(0.5f, 1f, 0.4f),
    };

    private MultiMesh _enemies = null!;
    private MultiMesh _projectiles = null!;
    private MultiMesh _drops = null!;
    private readonly MeshInstance3D[] _wheels = new MeshInstance3D[6];
    private float _time;

    public override void _Ready()
    {
        _enemies = AddMulti("Gegner", new CapsuleMesh { Radius = 0.45f, Height = 1.5f }, EnemyField.Capacity);
        _projectiles = AddMulti("Projektile", new SphereMesh { Radius = 0.3f, Height = 0.6f, RadialSegments = 8, Rings = 4 }, ProjectilePool.Capacity);
        _drops = AddMulti("Drops", new BoxMesh { Size = new Vector3(0.5f, 0.5f, 0.5f) }, DropField.Capacity);
        for (int k = 0; k < _wheels.Length; k++)
        {
            _wheels[k] = Greybox.Cylinder(0.85f, 0.18f, new Color(0.85f, 0.6f, 0.25f));
            AddChild(_wheels[k]);
        }
    }

    private MultiMesh AddMulti(string name, PrimitiveMesh mesh, int capacity)
    {
        mesh.Material = new StandardMaterial3D { VertexColorUseAsAlbedo = true };
        var mm = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            Mesh = mesh,
            InstanceCount = capacity,
            VisibleInstanceCount = 0,
        };
        AddChild(new MultiMeshInstance3D { Name = name, Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        return mm;
    }

    public void Render(CombatWorld w, Vector3 vehiclePos, double delta)
    {
        _time += (float)delta;

        var enemies = w.Enemies.Items;
        for (int i = 0; i < enemies.Length; i++)
        {
            ref readonly var e = ref enemies[i];
            float s = e.Radius / 0.45f;
            var basis = Basis.Identity.Scaled(new Vector3(s, s, s));
            _enemies.SetInstanceTransform(i, new Transform3D(basis, new Vector3(e.Pos.X, 0.75f * s, e.Pos.Y)));
            Color c = e.Inspector ? InspectorOrange : e.Elite ? EliteViolet : GnomeRed;
            if (e.SlowTimer > 0f) c = c.Lerp(SlowedBlue, 0.6f);
            if (e.HitFlash > 0f) c = Colors.White;
            _enemies.SetInstanceColor(i, c);
        }
        _enemies.VisibleInstanceCount = enemies.Length;

        var shots = w.Projectiles.Items;
        for (int i = 0; i < shots.Length; i++)
        {
            ref readonly var p = ref shots[i];
            float s = p.Kind == ProjectileKind.SoftServe ? 1.2f : 0.6f;
            _projectiles.SetInstanceTransform(i, new Transform3D(Basis.Identity.Scaled(new Vector3(s, s, s)), new Vector3(p.Pos.X, 1.0f, p.Pos.Y)));
            _projectiles.SetInstanceColor(i, p.Kind == ProjectileKind.SoftServe ? new Color(1f, 0.95f, 0.88f) : SprinkleColors[i % SprinkleColors.Length]);
        }
        _projectiles.VisibleInstanceCount = shots.Length;

        var drops = w.Drops.Items;
        for (int i = 0; i < drops.Length; i++)
        {
            ref readonly var d = ref drops[i];
            bool fuel = d.Kind is DropKind.Fuel or DropKind.ReserveFuel;
            float s = d.Kind switch { DropKind.XpGold => 1.4f, DropKind.Fuel => 1.8f, DropKind.ReserveFuel => 1.2f, DropKind.XpGreen => 1.1f, _ => 0.8f };
            float bob = 0.5f + 0.15f * Mathf.Sin(_time * 4f + i);
            var basis = new Basis(Vector3.Up, _time * 2f + i).Scaled(new Vector3(s, fuel ? s * 1.3f : s, s));
            _drops.SetInstanceTransform(i, new Transform3D(basis, new Vector3(d.Pos.X, bob, d.Pos.Y)));
            _drops.SetInstanceColor(i, d.Kind switch
            {
                DropKind.XpBlue => new Color(0.4f, 0.7f, 1f),
                DropKind.XpGreen => new Color(0.3f, 0.95f, 0.4f),
                DropKind.XpGold => new Color(1f, 0.8f, 0.1f),
                DropKind.Fuel => new Color(0.9f, 0.1f, 0.1f),
                _ => new Color(1f, 0.5f, 0.1f),
            });
        }
        _drops.VisibleInstanceCount = drops.Length;

        var vp = new System.Numerics.Vector2(vehiclePos.X, vehiclePos.Z);
        for (int k = 0; k < _wheels.Length; k++)
        {
            _wheels[k].Visible = k < w.WheelCount;
            if (!_wheels[k].Visible) continue;
            var wp = w.WheelPosition(vp, k);
            _wheels[k].GlobalPosition = new Vector3(wp.X, 0.9f, wp.Y);
            _wheels[k].Rotation = new Vector3(0, w.WheelAngle * 3f, 0);
        }
    }
}
