using Godot;
using ZweiAmSteuer.Vehicle;

namespace ZweiAmSteuer.World;

/// <summary>
/// Katapult-Zone an der Arenagrenze (GDD 5.4): wer hineinfährt, wird mit Turbo Richtung Zentrum geschleudert.
/// So gibt es keine Wand, an der man hängen bleibt.
/// </summary>
public partial class CatapultRamp : Area3D
{
    [Export] public Vector3 ArenaCenter { get; set; } = Vector3.Zero;
    [Export] public float LaunchSpeed { get; set; } = 26f;
    [Export] public float LaunchUpSpeed { get; set; } = 13f;

    public override void _Ready()
    {
        CollisionLayer = 0;
        CollisionMask = PhysicsLayers.Vehicle;
        Monitorable = false;
        BodyEntered += OnBodyEntered;
    }

    private void OnBodyEntered(Node3D body)
    {
        if (body is VehicleController v)
            v.Launch(ArenaCenter, LaunchSpeed, LaunchUpSpeed);
    }
}
