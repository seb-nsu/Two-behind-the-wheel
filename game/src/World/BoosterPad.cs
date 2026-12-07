using Godot;
using ZweiAmSteuer.Vehicle;

namespace ZweiAmSteuer.World;

/// <summary>
/// Achterbahn-Booster-Pad (Vulkan-Freizeitpark, GDD 10.2): wer drüberfährt, wird in Pad-Richtung mit Turbo auf die
/// Rampe des Achterbahn-Damms katapultiert. Kurze Sperre, damit ein Wagen nicht zweimal hintereinander zündet.
/// </summary>
public partial class BoosterPad : Area3D
{
    public const float LaunchSpeed = 24f;
    public const float LaunchUpSpeed = 5f;
    private const double Cooldown = 0.8;

    /// <summary>Richtung des Katapults (X/Z).</summary>
    public System.Numerics.Vector2 Facing { get; set; } = System.Numerics.Vector2.UnitX;
    private double _ready;

    public override void _Ready()
    {
        CollisionLayer = 0;
        CollisionMask = PhysicsLayers.Vehicle;
        Monitorable = false;
        BodyEntered += OnBodyEntered;
    }

    private void OnBodyEntered(Node3D body)
    {
        double now = Time.GetTicksMsec() / 1000.0;
        if (body is not VehicleController v || now < _ready) return;
        // Nur wer grob in Pad-Richtung fährt, wird gestartet (quer drüber passiert nichts).
        var vel = v.Model.Velocity;
        if (vel.LengthSquared() > 1f && System.Numerics.Vector2.Dot(System.Numerics.Vector2.Normalize(vel), Facing) < 0.2f) return;
        _ready = now + Cooldown;
        v.Boost(Facing, LaunchSpeed, LaunchUpSpeed);
    }
}
