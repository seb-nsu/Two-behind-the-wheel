using Godot;

namespace ZweiAmSteuer.CameraRig;

/// <summary>Kamera im Zombiemeister: aus, gemeinsamer Bildschirm oder eigener Bildschirm des Meisters.</summary>
public enum MasterCamera { Off, Shared, Overview }

/// <summary>
/// Koop-Kamera nach GDD 5.5 und Anhang B (Referenz-Code). Abweichungen von der Referenz:
/// Tempo kommt auch von einem <see cref="CharacterBody3D"/>, Ziele setzt <see cref="Attach"/> aus Code,
/// und <c>UpdateAndGetGunnerAimWorld</c> ist aufgeteilt in <see cref="AimFromStick"/>, <see cref="AimFromMouse"/>
/// und <see cref="SetGunnerAimWorld"/>. So zieht nur der aktuelle Schütze die Kamera, auch wenn er
/// nach einem Rollentausch ein anderes Gerät hat.
/// </summary>
public partial class KoopCameraRig : Node3D
{
    [ExportGroup("Targets")]
    [Export] public Node3D? VehicleTarget { get; set; }
    [Export] public Camera3D? Camera { get; set; }

    [ExportGroup("Angle Presets")]
    [Export] public float Angle34Deg = -52.0f;
    [Export] public float Distance34 = 22.0f;
    [Export] public float AngleSteepDeg = -70.0f;
    [Export] public float DistanceSteep = 25.5f;

    [ExportGroup("Coop Framing & Zoom")]
    [Export] public float FollowLerpSpeed = 8.0f;
    [Export] public float LookAheadDriver = 2.5f;
    [Export] public float LookAheadGunner = 1.5f;
    [Export] public float MaxSpeedZoomOut = 5.0f;
    /// <summary>Zusätzliches Sichtfeld im Turbo (Grad). Ergänzung zu Anhang B, damit der Schub spürbar wird.</summary>
    [Export] public float TurboFovKick = 10.0f;

    /// <summary>Vom Host gesetzt: Turbo aktiv.</summary>
    public bool TurboActive { get; set; }

    /// <summary>
    /// Blick des Zombiemeisters (30.12.2026). <see cref="MasterCamera.Shared"/>: beide an einem Bildschirm, höher und
    /// steiler, der Wagen bleibt groß genug zum Fahren. <see cref="MasterCamera.Overview"/>: der Meister hat seinen
    /// eigenen Bildschirm, Blick von oben, die Kamera wandert zum Zeiger mit.
    /// </summary>
    public MasterCamera Master { get; set; }
    /// <summary>Zeiger des Meisters in der Welt (nur für <see cref="MasterCamera.Overview"/>).</summary>
    public Vector3 MasterCursor { get; set; }
    private const float SharedPitch = -62f, SharedDistance = 38f, OverviewPitch = -72f, OverviewDistance = 50f, OverviewShift = 0.45f;
    /// <summary>Sichtbarer Bereich um den Wagen bei <see cref="MasterCamera.Shared"/> (X, Z in Metern), HUD-Ränder abgezogen.</summary>
    public static readonly Vector2 SharedViewMin = new(-23f, -18f), SharedViewMax = new(23f, 12.5f);

    private bool _useSteepAngle;
    private float _currentPitchDeg;
    private float _currentDistance;
    private Vector3 _gunnerAimDirXZ = Vector3.Zero;
    private readonly Plane _aimPlane = new(Vector3.Up, 1.0f);

    public bool UseSteepAngle => _useSteepAngle;

    /// <summary>Stärke des Kamerawackelns (0 = aus, 1 = normal). Für eine spätere Einstellung „Kamerawackeln“.</summary>
    public static float ShakeScale { get; set; } = 1f;
    [ExportGroup("Shake")]
    [Export] public float ShakeMaxOffset = 0.55f;
    [Export] public float ShakeMaxRollDeg = 1.6f;
    [Export] public float ShakeDecay = 1.8f;
    private float _trauma;
    private float _shakeTime;

    /// <summary>Aktuelles Trauma 0..1 (für Tests).</summary>
    public float Trauma => _trauma;

    /// <summary>
    /// Kamerawackeln anstoßen (Trauma-Modell: Ausschlag wächst mit Trauma², klingt von selbst ab).
    /// Kleine Werte (0,05) für Treffer, große (0,5+) für Explosionen in der Nähe und Bosse.
    /// </summary>
    public void AddTrauma(float amount) => _trauma = Mathf.Clamp(_trauma + amount, 0f, 1f);

    public void Attach(Node3D vehicle, Camera3D camera)
    {
        VehicleTarget = vehicle;
        Camera = camera;
        _Ready();
    }

    /// <summary>Nach einem Sprung des Fahrzeugs (Hof → Arena) sofort mitspringen statt hinterherzugleiten.</summary>
    public void Snap()
    {
        if (VehicleTarget != null) GlobalPosition = VehicleTarget.GlobalPosition;
        ResetPhysicsInterpolation();
    }

    public override void _Ready()
    {
        _currentPitchDeg = Angle34Deg;
        _currentDistance = Distance34;
        if (Camera != null)
        {
            Camera.Projection = Camera3D.ProjectionType.Perspective;
            Camera.Fov = 45.0f;
        }
        if (VehicleTarget != null) GlobalPosition = VehicleTarget.GlobalPosition;
        ResetPhysicsInterpolation();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (Controls.InputActions.Pressed(@event, Controls.InputActions.CameraAngle))
            _useSteepAngle = !_useSteepAngle;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (VehicleTarget == null || Camera == null) return;
        float dt = (float)delta;

        float targetPitch = _useSteepAngle ? AngleSteepDeg : Angle34Deg;
        float targetBaseDist = _useSteepAngle ? DistanceSteep : Distance34;

        if (Master != MasterCamera.Off)
        {
            targetPitch = Master == MasterCamera.Shared ? SharedPitch : OverviewPitch;
            targetBaseDist = Master == MasterCamera.Shared ? SharedDistance : OverviewDistance;
        }

        Vector3 velocity = VehicleTarget switch
        {
            RigidBody3D rb => rb.LinearVelocity,
            CharacterBody3D cb => cb.Velocity,
            _ => Vector3.Zero,
        };
        velocity.Y = 0;
        float speedFactor = Mathf.Clamp(velocity.Length() / 25.0f, 0.0f, 1.0f);

        _currentPitchDeg = Mathf.Lerp(_currentPitchDeg, targetPitch, dt * 6.0f);
        _currentDistance = Mathf.Lerp(_currentDistance, targetBaseDist + (Master == MasterCamera.Off ? speedFactor * MaxSpeedZoomOut : 0f), dt * 4.0f);
        Camera.Fov = Mathf.Lerp(Camera.Fov, 45.0f + (TurboActive ? TurboFovKick : 0f), dt * (TurboActive ? 8.0f : 3.0f));

        Vector3 forwardXZ = -VehicleTarget.GlobalTransform.Basis.Z;
        forwardXZ.Y = 0;
        forwardXZ = forwardXZ.Normalized();

        Vector3 focus = VehicleTarget.GlobalPosition;
        focus.Y = 0;
        Vector3 desiredFocus = focus
                               + (forwardXZ * LookAheadDriver)
                               + (_gunnerAimDirXZ * LookAheadGunner);

        // Der Meister schaut auf Wagen und Zeiger zugleich, nicht in Fahrtrichtung.
        if (Master == MasterCamera.Overview) desiredFocus = focus.Lerp(MasterCursor with { Y = 0f }, OverviewShift);

        GlobalPosition = GlobalPosition.Lerp(desiredFocus, dt * FollowLerpSpeed);
        RotationDegrees = new Vector3(_currentPitchDeg, 0.0f, 0.0f);
        _trauma = Mathf.Max(0f, _trauma - ShakeDecay * dt);
        _shakeTime += dt;
        float shake = _trauma * _trauma * ShakeScale;
        // Glattes Rauschen aus drei Sinus je Achse statt Zufall: wackelt, ohne zu flimmern.
        float nx = Mathf.Sin(_shakeTime * 37f) * 0.6f + Mathf.Sin(_shakeTime * 61f + 1.3f) * 0.4f;
        float ny = Mathf.Sin(_shakeTime * 43f + 2.1f) * 0.6f + Mathf.Sin(_shakeTime * 71f + 0.4f) * 0.4f;
        float nr = Mathf.Sin(_shakeTime * 29f + 4.2f);
        Camera.Position = new Vector3(nx * shake * ShakeMaxOffset, ny * shake * ShakeMaxOffset, _currentDistance);
        Camera.Rotation = new Vector3(0f, 0f, Mathf.DegToRad(nr * shake * ShakeMaxRollDeg));
    }

    /// <summary>
    /// Gamepad-Schütze: Stick gibt die Richtung, Ziel 10 m vor dem Fahrzeug auf Turmhöhe.
    /// Stick neutral: <paramref name="lastDir"/> (pro Gerät gemerkt) bleibt.
    /// </summary>
    public Vector3 AimFromStick(Vector2 gamepadRightStick, ref Vector3 lastDir)
    {
        if (VehicleTarget == null) return Vector3.Zero;
        if (gamepadRightStick.LengthSquared() > 0.04f)
            lastDir = new Vector3(gamepadRightStick.X, 0.0f, gamepadRightStick.Y).Normalized();
        Vector3 dir = lastDir == Vector3.Zero ? ForwardXZ() : lastDir;
        return VehicleTarget.GlobalPosition with { Y = 1.0f } + dir * 10.0f;
    }

    /// <summary>Maus-Schütze: Strahl schneidet die Zielebene auf Turmhöhe Y = 1 m (GDD 5.5).</summary>
    public Vector3 AimFromMouse(Vector2 screenMousePos)
    {
        if (VehicleTarget == null || Camera == null) return Vector3.Zero;
        Vector3 rayOrigin = Camera.ProjectRayOrigin(screenMousePos);
        Vector3 rayDir = Camera.ProjectRayNormal(screenMousePos);
        Vector3? hit = _aimPlane.IntersectsRay(rayOrigin, rayDir);
        return hit ?? VehicleTarget.GlobalPosition with { Y = 1.0f } + ForwardXZ() * 10f;
    }

    /// <summary>
    /// Look-Ahead in Zielrichtung des Schützen (GDD 5.5). Wird vom Host mit dem Zielpunkt
    /// des aktuellen Schützen gefüttert, damit nicht das Gerät des Fahrers die Kamera zieht.
    /// </summary>
    public void SetGunnerAimWorld(Vector3 aimWorld)
    {
        if (VehicleTarget == null) return;
        Vector3 delta = (aimWorld - VehicleTarget.GlobalPosition) with { Y = 0 };
        _gunnerAimDirXZ = delta.LengthSquared() > 0.1f ? delta.Normalized() : Vector3.Zero;
    }

    private Vector3 ForwardXZ()
    {
        if (VehicleTarget == null) return Vector3.Forward;
        Vector3 f = -VehicleTarget.GlobalTransform.Basis.Z;
        f.Y = 0;
        return f.LengthSquared() > 0.001f ? f.Normalized() : Vector3.Forward;
    }
}
