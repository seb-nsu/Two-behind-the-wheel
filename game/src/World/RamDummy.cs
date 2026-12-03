using Godot;

namespace ZweiAmSteuer.World;

/// <summary>
/// Kapsel-Puppe zum Ausprobieren des Rammens in Woche 1. Wird in Woche 2 durch das
/// datenorientierte Gegner-Array (Aufgabe 1.7) ersetzt und ist bewusst ein einfacher RigidBody3D.
/// </summary>
public partial class RamDummy : RigidBody3D
{
    public const string Group = "ram_dummies";

    public static RamDummy Create(Color color)
    {
        var d = new RamDummy
        {
            Name = "RamDummy",
            Mass = 1f,
            CollisionLayer = PhysicsLayers.Dummy,
            CollisionMask = PhysicsLayers.World | PhysicsLayers.PropHeavy | PhysicsLayers.PropMedium | PhysicsLayers.Dummy,
            LinearDamp = 0.6f,
        };
        d.AddChild(new MeshInstance3D
        {
            Mesh = new CapsuleMesh { Radius = 0.45f, Height = 1.8f, Material = Greybox.Mat(color) },
            Position = new Vector3(0, 0.9f, 0),
        });
        d.AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.45f, Height = 1.8f }, Position = new Vector3(0, 0.9f, 0) });
        return d;
    }

    public override void _Ready() => AddToGroup(Group);

    public void Knock(Vector3 velocity)
    {
        LinearVelocity = velocity;
        AngularVelocity = new Vector3(GD.Randf() * 10f - 5f, GD.Randf() * 10f - 5f, GD.Randf() * 10f - 5f);
    }
}
