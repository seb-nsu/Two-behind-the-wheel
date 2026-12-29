using System;
using Godot;
using ZweiAmSteuer.Core.Events;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.Core.World;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.Vehicle;

/// <summary>
/// Eiswagen in der Greybox (Aufgaben 1.1, 1.3, 1.4). Bewegung rechnet <see cref="ArcadeDriveModel"/>,
/// dieser Node setzt sie mit <see cref="CharacterBody3D.MoveAndSlide"/> um und kümmert sich um
/// 3-Stufen-Kollision, Rammen, Katapult-Sprünge und den Dachsprung-Dodge.
/// Wird von <c>Main</c> einmal pro Physik-Tick über <see cref="Simulate"/> getrieben (feste Reihenfolge,
/// damit der Ablauf später auch im Netz-Host gleich ist).
/// </summary>
public partial class VehicleController : CharacterBody3D
{
    private const float Gravity = 30f;
    private const float RoofJumpUpSpeed = Gravity * RoofJumpController.JumpDuration / 2f;
    private const float RoofJumpSteerAngle = 0.35f;

    private static readonly Vector3 BodySize = new(2.2f, 1.6f, 4.2f);

    [Export] public VehicleTuning? Tuning { get; set; }

    private ArcadeDriveModel _model = null!;
    private Node3D _visual = null!;
    private Node3D _turret = null!;
    private PhysicsShapeQueryParameters3D _sensorQuery = null!;
    private BoxShape3D _sensorShape = null!;
    private Label3D _swapIcon = null!;
    private MeshInstance3D _turboGlow = null!;
    private ShaderMaterial _sparkMat = null!;
    private readonly System.Collections.Generic.List<MeshInstance3D> _sparks = new();
    /// <summary>Drehpunkt der Tüte im Modell (Blockbench 0, 45, 6 bei 16 Einheiten je Meter).</summary>
    private static readonly Vector3 ModelTurretPivot = new(0, 2.8125f, 0.375f);
    /// <summary>Oberkante des Modells samt Kirsche über dem Boden.</summary>
    private const float ModelTop = 5.15f;

    private float _modelTop = 3.7f;
    private float _verticalVelocity;
    private float _lastSteer;
    private float _hornCooldown;
    private readonly BodySpring _spring = new();
    private bool _wasAirborne;
    private float _rollDirection = 1f;

    public GameplayEventBus Bus { get; private set; } = new();
    /// <summary>Trophäen und Schäden am Wagen (07.12.2026), federt mit dem Aufbau.</summary>
    public TruckDressing Dressing { get; private set; } = null!;
    public ArcadeDriveModel Model => _model;
    public RoofJumpController RoofJump { get; private set; } = null!;
    public bool Airborne { get; private set; }
    public int PropsBroken { get; private set; }
    public int Launches { get; private set; }

    public event Action<Vector3>? Shockwave;
    /// <summary>Überfahrenes Wurfobjekt aufladen (Greifhaken-System); true = geladen, nicht zerbrechen.</summary>
    public Func<BreakableProp, bool>? TryLoad { get; set; }

    private bool _initialized;

    public const string GarbageTuningPath = "res://data/vehicles/muellwagen_tuning.tres";
    public const string TractorTuningPath = "res://data/vehicles/traktor_tuning.tres";
    public const string LimoTuningPath = "res://data/vehicles/limousine_tuning.tres";
    public const string PizzaTuningPath = "res://data/vehicles/pizzaroller_tuning.tres";
    public const string FireTuningPath = "res://data/vehicles/feuerwehr_tuning.tres";
    public const string SchoolTuningPath = "res://data/vehicles/fahrschule_tuning.tres";
    /// <summary>Welcher Wagen gebaut wird: steht in <see cref="ZweiAmSteuer.Net.NetSession.Vehicle"/> (Menü, <c>--wagen=</c>, online vom Host).</summary>
    public static VehicleKind Kind => ZweiAmSteuer.Net.NetSession.Vehicle;

    public void Init(GameplayEventBus bus)
    {
        _initialized = true;
        Bus = bus;
        // Müllwagen, Traktor, Limousine (07.12.2026): eigene Fahrwerte; die Szene trägt die des Eiswagens.
        string? tuningPath = Kind switch
        {
            VehicleKind.GarbageTruck => GarbageTuningPath,
            VehicleKind.LawnTractor => TractorTuningPath,
            VehicleKind.WeddingLimo => LimoTuningPath,
            VehicleKind.PizzaScooter => PizzaTuningPath,
            VehicleKind.FireEngine => FireTuningPath,
            VehicleKind.DrivingSchool => SchoolTuningPath,
            _ => null,
        };
        if (tuningPath != null && ResourceLoader.Load<VehicleTuning>(tuningPath) is { } own) Tuning = own;
        _model = new ArcadeDriveModel((Tuning ?? new VehicleTuning()).ToCore(), bus);
        RoofJump = new RoofJumpController(bus) { CooldownSeconds = Vehicles.SwapCooldown(Kind) };
        RoofJump.JumpStarted += OnRoofJumpStarted;
        RoofJump.Landed += OnRoofJumpLanded;
    }

    public override void _Ready()
    {
        if (!_initialized) Init(new GameplayEventBus());
        CollisionLayer = PhysicsLayers.Vehicle;
        CollisionMask = PhysicsLayers.World | PhysicsLayers.PropMedium | PhysicsLayers.PropHeavy;
        FloorSnapLength = 0.4f;
        FloorStopOnSlope = true;
        SafeMargin = 0.02f;

        AddChild(Greybox.BoxShape(BodySize, new Vector3(0, BodySize.Y / 2f, 0)));
        BuildVisual();

        // Ramm-Sensor als Shape-Abfrage statt Area3D: erfasst auch statische Props zuverlässig
        // und sofort im selben Tick (wichtig für den Netz-Host später).
        _sensorShape = new BoxShape3D { Size = new Vector3(_model.Tuning.RamWidth, 2f, BodySize.Z + 1.2f) };
        _sensorQuery = new PhysicsShapeQueryParameters3D
        {
            Shape = _sensorShape,
            CollisionMask = PhysicsLayers.PropLight | PhysicsLayers.PropMedium,
            CollideWithBodies = true,
            CollideWithAreas = false,
        };
    }

    private void BuildVisual()
    {
        _visual = new Node3D { Name = "Visual", Position = new Vector3(0, BodySize.Y / 2f, 0) };
        AddChild(_visual);
        _turret = new Node3D { Name = "Turret" };
        _visual.AddChild(_turret);
        if (Kind == VehicleKind.IceCreamTruck)
        {
            if (!BuildModel()) BuildGreybox();
        }
        else if (!BuildVehicleModel(Kind))
        {
            if (Kind == VehicleKind.GarbageTruck) BuildGarbageTruck();
            else BuildGreyboxFor(Kind);
        }
        Dressing = new TruckDressing { Position = new Vector3(0, -BodySize.Y / 2f, 0), Kind = Kind };
        _visual.AddChild(Dressing);

        // Turbo-Flamme hinten (flackert), Drift-Funken an den Hinterrädern: orange beim Driften,
        // blau sobald der Turbo geladen ist (Loslassen lohnt sich).
        _turboGlow = new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.55f, Height = 2.4f, RadialSegments = 12, Rings = 1, Material = Greybox.Mat(LightEffects.Bright(new Color(0.3f, 0.85f, 1f, 0.85f), 1.8f), unshaded: true) },
            Position = new Vector3(0, -0.2f, 3.3f),
            RotationDegrees = new Vector3(-90, 0, 0),
            Visible = false,
        };
        _visual.AddChild(_turboGlow);
        _sparkMat = Greybox.Mat(new Color(1f, 0.55f, 0.1f), unshaded: true);
        foreach (float x in new[] { -1.2f, 1.2f })
        {
            var spark = new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.35f, Height = 0.7f, RadialSegments = 8, Rings = 4, Material = _sparkMat }, Position = new Vector3(x, -0.6f, 1.6f), Visible = false };
            _visual.AddChild(spark);
            _sparks.Add(spark);
        }

        _swapIcon = new Label3D
        {
            Text = "⇄ ?",
            FontSize = 96,
            PixelSize = 0.02f,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            Modulate = new Color(1f, 0.9f, 0.2f),
            OutlineSize = 16,
            Position = new Vector3(0, _modelTop + 0.5f, 0),
            Visible = false,
        };
        AddChild(_swapIcon);
        RoleMarkers = new RoleMarkers { Name = "RoleMarkers" };
        AddChild(RoleMarkers);
    }

    /// <summary>Spielermarken über dem Wagen beim Dachsprung (Gutachten 18.12.2026, Punkt 20).</summary>
    public RoleMarkers RoleMarkers { get; private set; } = null!;

    /// <summary>Spielermarken nachführen (Main, jeden Tick auf Host, lokal und Gast).</summary>
    public void TickRoleMarkers(float dt, int driverPeer, bool hidden) => RoleMarkers.Tick(dt, driverPeer, hidden, RoofJump, _modelTop);

    /// <summary>
    /// Blockbench-Modell (C-19/S-09): Karosserie und Räder in <c>fahrzeug_eiswagen.glb</c>, die drehbare Tüte in
    /// <c>fahrzeug_eiswagen_tuete.glb</c>. Beide haben den Ursprung am Boden unter der Wagenmitte, die Front zeigt
    /// nach −Z, die Ausgabe-Klappe nach +X (rechts). Fehlt eine Datei, bleibt die Greybox.
    /// </summary>
    private bool BuildModel()
    {
        Node3D? body = Ps1Model.Load("res://assets/modelle/fahrzeug_eiswagen.glb");
        Node3D? cone = Ps1Model.Load("res://assets/modelle/fahrzeug_eiswagen_tuete.glb");
        if (body == null || cone == null)
        {
            body?.Free();
            cone?.Free();
            return false;
        }
        var ground = new Vector3(0, -BodySize.Y / 2f, 0);
        body.Position = ground;
        _visual.AddChild(body);
        _turret.Position = ground + ModelTurretPivot;
        cone.Position = -ModelTurretPivot;
        _turret.AddChild(cone);
        // Rohr zeigt in Zielrichtung des Schützen (−Z des Turms), aus der Tüte heraus.
        _turret.AddChild(Greybox.Box(new Vector3(0.2f, 0.2f, 1.0f), new Color(0.88f, 0.26f, 0.42f), new Vector3(0, 0.9f, -0.6f)));
        _modelTop = ModelTop;
        return true;
    }

    /// <summary>
    /// Blockbench-Modelle der übrigen Wagen (07.12.2026, <c>tools/blockbench/fahrzeug_modelle.py</c>):
    /// Karosserie <c>fahrzeug_NAME.glb</c> und Aufsatz des Schützen <c>fahrzeug_NAME_turm.glb</c> mit Ursprung im Drehpunkt.
    /// Fehlt eine Datei, bleibt die Greybox.
    /// </summary>
    private bool BuildVehicleModel(VehicleKind kind)
    {
        var (name, pivot, top) = ModelParts(kind);
        if (name.Length == 0) return false;
        Node3D? body = Ps1Model.Load($"res://assets/modelle/fahrzeug_{name}.glb");
        Node3D? turret = Ps1Model.Load($"res://assets/modelle/fahrzeug_{name}_turm.glb");
        if (body == null || turret == null)
        {
            body?.Free();
            turret?.Free();
            return false;
        }
        var ground = new Vector3(0, -BodySize.Y / 2f, 0);
        body.Position = ground;
        _visual.AddChild(body);
        _turret.Position = ground + pivot;
        _turret.AddChild(turret);
        _modelTop = top;
        return true;
    }

    /// <summary>
    /// Dateien des Blockbench-Modells je Wagen, Ursprung am Boden unter der Wagenmitte (auch fürs Duell). Beim Eiswagen
    /// hat die Tüte ihren Ursprung ebenfalls am Boden, deshalb Drehpunkt null.
    /// </summary>
    public static (string Body, string Turret, Vector3 TurretPos) ModelFiles(VehicleKind kind)
    {
        var (name, pivot, _) = ModelParts(kind);
        return name.Length == 0
            ? ("res://assets/modelle/fahrzeug_eiswagen.glb", "res://assets/modelle/fahrzeug_eiswagen_tuete.glb", Vector3.Zero)
            : ($"res://assets/modelle/fahrzeug_{name}.glb", $"res://assets/modelle/fahrzeug_{name}_turm.glb", pivot);
    }

    private static (string Name, Vector3 Pivot, float Top) ModelParts(VehicleKind kind) => kind switch
    {
        VehicleKind.GarbageTruck => ("muellwagen", new Vector3(0.75f, 2.5f, -1.9f), 3.3f),
        VehicleKind.LawnTractor => ("traktor", new Vector3(0f, 2.1f, 1.55f), 2.8f),
        VehicleKind.WeddingLimo => ("limousine", new Vector3(0f, 1.9f, 0.9f), 2.6f),
        VehicleKind.PizzaScooter => ("pizzaroller", new Vector3(1.05f, 1.15f, 0.2f), 2.2f),
        VehicleKind.FireEngine => ("feuerwehr", new Vector3(0f, 2.65f, -0.5f), 3.3f),
        VehicleKind.DrivingSchool => ("fahrschule", new Vector3(0.45f, 1.75f, 0.1f), 2.4f),
        _ => ("", Vector3.Zero, 0f),
    };

    /// <summary>Greybox für Traktor, Limousine, Pizza-Roller und Feuerwehr, falls die Modelle fehlen.</summary>
    private void BuildGreyboxFor(VehicleKind kind)
    {
        if (kind == VehicleKind.PizzaScooter)
        {
            // Roller links der Mitte, Beiwagen mit Ofen rechts (+X), dort sitzt der Schütze.
            var red = new Color(0.86f, 0.2f, 0.18f);
            _visual.AddChild(Greybox.Box(new Vector3(0.6f, 0.7f, 2.0f), red, new Vector3(-0.45f, -0.35f, 0f)));
            _visual.AddChild(Greybox.Box(new Vector3(0.5f, 0.9f, 0.3f), new Color(0.95f, 0.92f, 0.85f), new Vector3(-0.45f, 0.35f, -0.85f)));
            _visual.AddChild(Greybox.Box(new Vector3(0.9f, 0.6f, 0.7f), new Color(0.95f, 0.55f, 0.15f), new Vector3(-0.45f, 0.1f, 0.75f)));
            _visual.AddChild(Greybox.Box(new Vector3(1.0f, 0.6f, 1.8f), new Color(0.95f, 0.92f, 0.85f), new Vector3(0.75f, -0.45f, 0.1f)));
            _turret.Position = new Vector3(0.75f, 0.35f, 0.2f);
            _turret.AddChild(Greybox.Cylinder(0.45f, 0.12f, new Color(0.95f, 0.7f, 0.3f), new Vector3(0, 0.2f, -0.5f)));
            _modelTop = 2.2f;
            return;
        }
        if (kind == VehicleKind.FireEngine)
        {
            var red = new Color(0.82f, 0.12f, 0.1f);
            _visual.AddChild(Greybox.Box(new Vector3(2.2f, 1.2f, 4.6f), red, new Vector3(0, 0f, 0.2f)));
            _visual.AddChild(Greybox.Box(new Vector3(2.0f, 0.9f, 1.4f), red, new Vector3(0, 0.6f, -1.6f)));
            _visual.AddChild(Greybox.Box(new Vector3(0.6f, 0.15f, 3.8f), new Color(0.85f, 0.85f, 0.88f), new Vector3(0, 0.75f, 0.9f)));
            _turret.Position = new Vector3(0, 0.95f, -0.5f);
            _turret.AddChild(Greybox.Box(new Vector3(0.25f, 0.25f, 1.1f), new Color(0.85f, 0.7f, 0.25f), new Vector3(0, 0.2f, -0.55f)));
            _modelTop = 3.2f;
            return;
        }
        if (kind == VehicleKind.LawnTractor)
        {
            var green = new Color(0.43f, 0.68f, 0.23f);
            _visual.AddChild(Greybox.Box(new Vector3(2.6f, 0.3f, 1.1f), new Color(0.42f, 0.39f, 0.47f), new Vector3(0, -0.55f, -1.95f)));
            _visual.AddChild(Greybox.Box(new Vector3(1.5f, 0.9f, 1.5f), green, new Vector3(0, -0.05f, -1.25f)));
            _visual.AddChild(Greybox.Box(new Vector3(1.4f, 0.8f, 1.1f), new Color(0.1f, 0.1f, 0.14f), new Vector3(0, 0.1f, 0.3f)));
            _visual.AddChild(Greybox.Box(new Vector3(1.8f, 1.3f, 1.2f), new Color(0.72f, 0.88f, 0.48f), new Vector3(0, 0.45f, 1.6f)));
            _turret.Position = new Vector3(0, 1.3f, 1.55f);
            _turret.AddChild(Greybox.Box(new Vector3(0.3f, 0.3f, 1.0f), new Color(1f, 0.48f, 0.18f), new Vector3(0, 0.2f, -0.5f)));
            _modelTop = 2.8f;
            return;
        }
        if (kind == VehicleKind.DrivingSchool)
        {
            // Kleiner weißer Kompaktwagen mit Fahrschul-Schild auf dem Dach.
            var paint = new Color(0.95f, 0.95f, 0.97f);
            _visual.AddChild(Greybox.Box(new Vector3(2.1f, 0.75f, 4.4f), paint, new Vector3(0, -0.4f, 0)));
            _visual.AddChild(Greybox.Box(new Vector3(1.9f, 0.8f, 2.4f), paint, new Vector3(0, 0.35f, 0.2f)));
            _visual.AddChild(Greybox.Box(new Vector3(1.95f, 0.5f, 2.0f), new Color(0.1f, 0.12f, 0.16f), new Vector3(0, 0.4f, 0.2f)));
            _visual.AddChild(Greybox.Box(new Vector3(1.0f, 0.45f, 0.25f), new Color(0.2f, 0.35f, 0.9f), new Vector3(0, 0.98f, 0.2f)));
            _turret.Position = new Vector3(0.45f, 0.95f, 0.1f);
            _turret.AddChild(Greybox.Box(new Vector3(0.22f, 0.22f, 0.8f), new Color(1f, 0.5f, 0.1f), new Vector3(0, 0.15f, -0.4f)));
            _modelTop = 2.4f;
            return;
        }
        var white = new Color(1f, 0.98f, 0.94f);
        _visual.AddChild(Greybox.Box(new Vector3(2.25f, 0.75f, 6.2f), white, new Vector3(0, -0.4f, 0)));
        _visual.AddChild(Greybox.Box(new Vector3(2.0f, 0.85f, 3.7f), white, new Vector3(0, 0.4f, 0.4f)));
        _visual.AddChild(Greybox.Box(new Vector3(2.05f, 0.55f, 3.2f), new Color(0.1f, 0.08f, 0.14f), new Vector3(0, 0.45f, 0.4f)));
        _turret.Position = new Vector3(0, 1.1f, 0.9f);
        _turret.AddChild(Greybox.Box(new Vector3(0.25f, 0.25f, 0.9f), new Color(1f, 0.62f, 0.72f), new Vector3(0, 0.2f, -0.45f)));
        _modelTop = 2.6f;
    }

    /// <summary>
    /// Greybox-Müllwagen (07.12.2026, Modell folgt per Blockbench): grüne Kabine vorn, hoher Aufbau, Räumschild,
    /// Schüttung hinten, drei Tonnen (gelb, grün, blau) an der Beifahrerseite und die Dosen-Schleuder am Beifahrerfenster.
    /// Ursprung wie beim Eiswagen in der Mitte des Kollisionskastens, Front nach −Z.
    /// </summary>
    private void BuildGarbageTruck()
    {
        var green = new Color(0.25f, 0.52f, 0.32f);
        var dark = new Color(0.18f, 0.36f, 0.24f);
        // Fahrgestell, Kabine, Aufbau mit Pressplatte hinten
        _visual.AddChild(Greybox.Box(new Vector3(2.4f, 0.3f, 4.8f), new Color(0.22f, 0.22f, 0.25f), new Vector3(0, -0.55f, 0.1f)));
        _visual.AddChild(Greybox.Box(new Vector3(2.4f, 1.6f, 1.4f), green, new Vector3(0, 0.4f, -1.75f)));
        _visual.AddChild(Greybox.Box(new Vector3(2.1f, 0.6f, 0.1f), new Color(0.6f, 0.85f, 0.95f), new Vector3(0, 0.75f, -2.46f)));
        _visual.AddChild(Greybox.Box(new Vector3(2.5f, 2.2f, 3.0f), dark, new Vector3(0, 0.75f, 0.5f)));
        _visual.AddChild(Greybox.Box(new Vector3(2.5f, 0.35f, 3.05f), new Color(1f, 0.55f, 0.1f), new Vector3(0, 0.2f, 0.5f)));
        _visual.AddChild(Greybox.Box(new Vector3(2.3f, 1.8f, 0.8f), new Color(0.35f, 0.35f, 0.38f), new Vector3(0, 0.45f, 2.3f)));
        // Räumschild vorn: breit wie die Ramm-Hitbox
        var plow = Greybox.Box(new Vector3(3.2f, 0.7f, 0.25f), new Color(0.75f, 0.72f, 0.2f), new Vector3(0, -0.35f, -2.65f));
        plow.RotationDegrees = new Vector3(-15, 0, 0);
        _visual.AddChild(plow);
        // Rundumleuchte
        _visual.AddChild(Greybox.Box(new Vector3(0.35f, 0.25f, 0.35f), new Color(1f, 0.6f, 0.05f), new Vector3(0, 1.32f, -1.75f)));
        foreach (var (x, z) in new[] { (-1.15f, -1.7f), (1.15f, -1.7f), (-1.15f, 1.0f), (1.15f, 1.0f), (-1.15f, 2.0f), (1.15f, 2.0f) })
        {
            var wheel = Greybox.Cylinder(0.5f, 0.4f, new Color(0.1f, 0.1f, 0.1f), new Vector3(x, -0.55f, z));
            wheel.RotationDegrees = new Vector3(0, 0, 90);
            _visual.AddChild(wheel);
        }
        // Drei Tonnen an der Beifahrerseite (rechts, +X): gelb, grün, blau wie die Mützen der Zwerge
        float tz = -0.4f;
        foreach (var c in new[] { new Color(1f, 0.85f, 0.15f), new Color(0.3f, 0.75f, 0.3f), new Color(0.3f, 0.45f, 1f) })
        {
            _visual.AddChild(Greybox.Box(new Vector3(0.55f, 0.75f, 0.6f), c, new Vector3(1.55f, -0.1f, tz)));
            tz += 0.75f;
        }
        // Dosen-Schleuder am Beifahrerfenster, dreht mit dem Ziel (nur nach vorn frei)
        _turret.Position = new Vector3(0.75f, 1.35f, -1.8f);
        _turret.AddChild(Greybox.Cylinder(0.3f, 0.3f, new Color(0.3f, 0.3f, 0.32f), Vector3.Zero));
        _turret.AddChild(Greybox.Box(new Vector3(0.28f, 0.28f, 1.1f), new Color(0.75f, 0.72f, 0.2f), new Vector3(0, 0.1f, -0.55f)));
        _modelTop = 3.2f;
    }

    /// <summary>Greybox-Eiswagen: Kasten, Fahrerkabine vorne, Eistüte als Turm auf dem Dach.</summary>
    private void BuildGreybox()
    {
        _visual.AddChild(Greybox.Box(new Vector3(2.2f, 1.3f, 3f), new Color(1f, 0.85f, 0.9f), new Vector3(0, 0.05f, 0.5f)));
        _visual.AddChild(Greybox.Box(new Vector3(2.1f, 1.0f, 1.3f), new Color(0.55f, 0.8f, 0.95f), new Vector3(0, -0.1f, -1.45f)));
        _visual.AddChild(Greybox.Box(new Vector3(2.3f, 0.25f, 4.3f), new Color(0.3f, 0.3f, 0.35f), new Vector3(0, -0.6f, 0)));
        foreach (var (x, z) in new[] { (-1.1f, -1.4f), (1.1f, -1.4f), (-1.1f, 1.4f), (1.1f, 1.4f) })
        {
            var wheel = Greybox.Cylinder(0.45f, 0.35f, new Color(0.1f, 0.1f, 0.1f), new Vector3(x, -0.55f, z));
            wheel.RotationDegrees = new Vector3(0, 0, 90);
            _visual.AddChild(wheel);
        }
        _turret.Position = new Vector3(0, 0.7f, 0.6f);
        var cone = Greybox.Cylinder(0.05f, 1.0f, new Color(0.85f, 0.6f, 0.3f), new Vector3(0, 0.5f, 0), topRadius: 0.4f);
        _turret.AddChild(cone);
        _turret.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.45f, Height = 0.8f, RadialSegments = 12, Rings = 6, Material = Greybox.Mat(new Color(1f, 0.95f, 0.85f)) }, Position = new Vector3(0, 1.1f, 0) });
        // Rohr zeigt in Zielrichtung des Schützen (−Z des Turms).
        _turret.AddChild(Greybox.Box(new Vector3(0.25f, 0.25f, 1.2f), new Color(0.9f, 0.4f, 0.6f), new Vector3(0, 1.1f, -0.8f)));
    }

    /// <summary>
    /// Ein Physik-Tick. <paramref name="aimWorld"/> ist der Zielpunkt des Schützen. <paramref name="timeScale"/> &lt; 1
    /// ist die Bullet-Time der Kartenwahl (<paramref name="dt"/> ist dann schon skaliert).
    /// </summary>
    public void Simulate(in DriverControls driver, Vector3 aimWorld, float dt, float timeScale = 1f)
    {
        _lastSteer = driver.Steer;
        Move(driver, dt, timeScale);
        RoofJump.Update(dt);
        HandleSensor();
        UpdateVisual(aimWorld, dt);
        if (_hornCooldown > 0f) _hornCooldown -= dt;
        if (driver.Horn && _hornCooldown <= 0f)
        {
            _hornCooldown = 0.5f;
            GD.Print("Bimmel-bimmel! (Hupe, Platzhalter-SFX)");
        }
    }

    /// <summary>Nur die Bewegung (Fahrmodell, Schwerkraft, MoveAndSlide, Kollision). Ohne Sensor und Anzeige.</summary>
    private void Move(in DriverControls driver, float dt, float timeScale)
    {
        bool grounded = IsOnFloor() && !RoofJump.IsJumping;
        Airborne = !IsOnFloor();

        _model.Step(driver, dt, grounded);

        // Mittlere Hindernisse im Drift, Turbo oder Sprung durchbrechen statt anstoßen.
        bool passMedium = ImpactRules.PassesThrough(CollisionTier.Medium, _model.IsDrifting, _model.IsTurbo, RoofJump.IsJumping);
        SetCollisionMaskValue(4, !passMedium);

        if (IsOnFloor() && _verticalVelocity <= 0f) _verticalVelocity = -1f;
        else _verticalVelocity -= Gravity * dt;

        // MoveAndSlide rechnet mit dem echten Physik-Takt; Zeitlupe über die Geschwindigkeit.
        float k = Mathf.Max(0.01f, timeScale);
        var v = _model.Velocity;
        Velocity = new Vector3(v.X, _verticalVelocity, v.Y) * k;
        Rotation = new Vector3(0, _model.Heading, 0);
        MoveAndSlide();
        Velocity /= k;
        HandleSlideCollisions();

        _verticalVelocity = Velocity.Y;
        _model.Velocity = new System.Numerics.Vector2(Velocity.X, Velocity.Z);
    }

    // ---------- Netz (Aufgaben 1.13/1.14) ----------

    /// <summary>Host: Zustand für den Snapshot.</summary>
    public VehicleNetState CaptureNetState(System.Numerics.Vector2 aim)
    {
        var p = GlobalPosition;
        var s = VehicleNetState.From(new System.Numerics.Vector3(p.X, p.Y, p.Z), _verticalVelocity, _model.Capture());
        s.Airborne = Airborne;
        s.RoofJumpState = (byte)RoofJump.State;
        s.RoofJumpRequester = (byte)(RoofJump.Requester is { } r ? (int)r + 1 : 0);
        s.RoofJumpTime = RoofJump.JumpTime;
        s.RoofJumpCooldown = RoofJump.CooldownLeft;
        s.Aim = aim;
        return s;
    }

    /// <summary>Gast: Fahrzeug hart auf einen Host-Zustand setzen (vor dem Nachrechnen).</summary>
    public void ApplyNetState(in VehicleNetState s)
    {
        GlobalPosition = new Vector3(s.Position.X, s.Position.Y, s.Position.Z);
        _model.Restore(s.ModelState);
        _verticalVelocity = s.VerticalVelocity;
        Airborne = s.Airborne;
        Rotation = new Vector3(0, _model.Heading, 0);
        RoofJump.LoadReplica((RoofJumpState)s.RoofJumpState, s.RoofJumpRequester == 0 ? null : (SeatRole)(s.RoofJumpRequester - 1), s.RoofJumpTime, s.RoofJumpCooldown);
    }

    /// <summary>Gast: einen Tick vorhersagen oder nachrechnen. Keine Ereignisse, keine Props zerlegen (macht der Host).</summary>
    public void PredictStep(in DriverControls driver, float dt, float timeScale)
    {
        _lastSteer = driver.Steer;
        _model.SuppressEvents = true;
        Move(driver, dt, timeScale);
        _model.SuppressEvents = false;
    }

    /// <summary>Gast: Anzeige aktualisieren (Turm, Funken, Neigung) mit optischem Versatz der Vorhersage-Glättung.</summary>
    /// <summary>Rammstoß: Aufbau federt kurz ein und wackelt seitlich nach.</summary>
    public void Bump(int hits)
    {
        if (hits <= 0) return;
        _spring.Kick(0.6f * Mathf.Min(hits, 4), (GD.Randf() - 0.5f) * 0.8f);
    }

    public void RefreshVisual(Vector3 aimWorld, float dt, Vector3 smoothing)
    {
        _visual.Position = new Vector3(0, BodySize.Y / 2f, 0) + smoothing;
        UpdateVisual(aimWorld, dt);
    }

    private void HandleSlideCollisions()
    {
        for (int i = 0; i < GetSlideCollisionCount(); i++)
        {
            var col = GetSlideCollision(i);
            if (col.GetCollider() is not BreakableProp prop) continue;
            if (prop.Tier == CollisionTier.Medium)
            {
                // Blockiert: deutlicher Tempoverlust, Drift reißt ab.
                Velocity *= 0.5f;
                _model.CancelDrift();
            }
            else if (prop.Tier == CollisionTier.Heavy)
            {
                // Abgleiten: MoveAndSlide hat schon den Tangentialanteil behalten, nur leichter Verlust.
                Velocity *= 0.92f;
            }
        }
    }

    private void HandleSensor()
    {
        float width = _model.RamWidth;
        if (!Mathf.IsEqualApprox(_sensorShape.Size.X, width))
            _sensorShape.Size = new Vector3(width, _sensorShape.Size.Y, _sensorShape.Size.Z);

        Vector3 vel = Velocity;
        _sensorQuery.Transform = GlobalTransform * new Transform3D(Basis.Identity, new Vector3(0, 1f, -0.6f));
        var hits = GetWorld3D().DirectSpaceState.IntersectShape(_sensorQuery, 32);
        foreach (var hit in hits)
        {
            switch (hit["collider"].AsGodotObject())
            {
                case BreakableProp prop when !prop.IsBroken:
                    // Wurfobjekte überfahren lädt sie auf einen freien Platz am Wagen, statt sie zu zerlegen.
                    if (prop.Throwable && TryLoad?.Invoke(prop) == true) break;
                    if (ImpactRules.PassesThrough(prop.Tier, _model.IsDrifting, _model.IsTurbo, RoofJump.IsJumping))
                    {
                        prop.Break(vel);
                        PropsBroken++;
                    }
                    break;
            }
        }
    }

    private void UpdateVisual(Vector3 aimWorld, float dt)
    {
        // Prozedurale Animation (Aufgabe 3.7, GDD 9): Federung aus der Beschleunigung (Neigen, Nicken),
        // Stauchen bei Landung und Rammen, Fassrolle im Dachsprung.
        if (_wasAirborne && !Airborne) _spring.Kick(2.5f);
        _wasAirborne = Airborne;
        _spring.Step(_model.Velocity, _model.Forward, _model.Right, dt);
        float jumpRoll = RoofJump.IsJumping ? RoofJump.JumpProgress * Mathf.Tau * _rollDirection : 0f;
        // Godot: positive Z-Rotation kippt nach links, positive X-Rotation hebt die Nase.
        _visual.Rotation = new Vector3(-_spring.Pitch, 0, _spring.Roll + jumpRoll);
        float sq = Mathf.Clamp(_spring.Squash, -0.25f, 0.35f);
        _visual.Scale = new Vector3(1f + sq * 0.5f, 1f - sq, 1f + sq * 0.5f);
        _turboGlow.Visible = _model.IsTurbo;
        if (_model.IsTurbo)
        {
            float flicker = 0.8f + 0.4f * GD.Randf();
            _turboGlow.Scale = new Vector3(flicker, flicker * (0.6f + _model.TurboTimeLeft / _model.Tuning.TurboDuration), flicker);
        }
        bool charged = _model.DriftCharged;
        Greybox.SetColor(_sparkMat, charged ? new Color(0.3f, 0.8f, 1f) : new Color(1f, 0.55f, 0.1f));
        foreach (var spark in _sparks)
        {
            spark.Visible = _model.IsDrifting;
            float k = (charged ? 1.4f : 0.8f) * (0.7f + 0.6f * GD.Randf());
            spark.Scale = new Vector3(k, k, k);
        }

        Vector3 toAim = (aimWorld - _turret.GlobalPosition) with { Y = 0 };
        if (toAim.LengthSquared() > 0.25f)
        {
            float yaw = Mathf.Atan2(-toAim.X, -toAim.Z);
            _turret.GlobalRotation = new Vector3(0, yaw, 0);
        }

        // Wer fragt, zeigen die pulsierenden Spielermarken (RoleMarkers); hier nur das Tausch-Zeichen dazwischen.
        _swapIcon.Visible = RoofJump.State == RoofJumpState.Requested;
    }

    private void OnRoofJumpStarted()
    {
        // Sprung in Lenkrichtung, +35 % Tempo (GDD 5.2).
        _model.Rotate(-_lastSteer * RoofJumpSteerAngle);
        _model.ApplySpeedBoost(RoofJumpController.SpeedBoost, RoofJumpController.JumpDuration + 0.6f);
        _verticalVelocity = RoofJumpUpSpeed;
        _rollDirection = _lastSteer > 0.1f ? -1f : 1f;
        Velocity = Velocity with { Y = _verticalVelocity };
        GD.Print("Dachsprung!");
    }

    private void OnRoofJumpLanded(bool swapped)
    {
        // Druckwelle 5 m: leichte Props zerlegen; Kleingegner schiebt der Kampf weg (Shockwave-Ereignis, GDD 5.2).
        Vector3 center = GlobalPosition;
        float r = RoofJumpController.ShockwaveRadius;
        foreach (var node in GetTree().GetNodesInGroup(BreakableProp.Group))
        {
            if (node is BreakableProp p && !p.IsBroken && p.Tier == CollisionTier.Light && (p.GlobalPosition - center).Length() <= r)
            {
                p.Break(((p.GlobalPosition - center) with { Y = 0 }).Normalized() * 12f);
                PropsBroken++;
            }
        }
        Shockwave?.Invoke(center);
    }

    /// <summary>Katapult-Rampe: Richtung Zentrum schleudern, Nase dorthin drehen, Turbo zünden.</summary>
    public void Launch(Vector3 arenaCenter, float speed, float upSpeed)
    {
        var pos = new System.Numerics.Vector2(GlobalPosition.X, GlobalPosition.Z);
        var center = new System.Numerics.Vector2(arenaCenter.X, arenaCenter.Z);
        var vel = ImpactRules.CatapultVelocity(pos, center, speed);
        if (vel == System.Numerics.Vector2.Zero) return;
        _model.CancelDrift();
        _model.Heading = ArcadeDriveModel.AngleOf(vel);
        _model.Velocity = vel;
        _model.StartTurbo(_model.Tuning.TurboDuration);
        _verticalVelocity = upSpeed;
        Velocity = new Vector3(vel.X, upSpeed, vel.Y);
        Launches++;
    }

    /// <summary>Booster-Pads am Fuß der Achterbahn-Dämme (Vulkan-Freizeitpark).</summary>
    public int Boosts { get; private set; }

    /// <summary>
    /// Booster-Pad (Vulkan-Freizeitpark, GDD 10.2): Nase in Pad-Richtung, Tempo mindestens <paramref name="speed"/>,
    /// Turbo und ein Hüpfer, der auf die Rampe des Achterbahn-Damms trägt.
    /// </summary>
    public void Boost(System.Numerics.Vector2 facing, float speed, float upSpeed)
    {
        if (facing == System.Numerics.Vector2.Zero) return;
        facing = System.Numerics.Vector2.Normalize(facing);
        _model.CancelDrift();
        _model.Heading = ArcadeDriveModel.AngleOf(facing);
        _model.Velocity = facing * Mathf.Max(speed, _model.Speed);
        _model.StartTurbo(_model.Tuning.TurboDuration);
        _verticalVelocity = upSpeed;
        Velocity = new Vector3(_model.Velocity.X, upSpeed, _model.Velocity.Y);
        Boosts++;
    }

    public void ApplyTuning(VehicleTuning tuning)
    {
        Tuning = tuning;
        _model.Tuning = tuning.ToCore();
    }

    /// <summary>
    /// Anker-Schwung (GDD 6): hält das Fahrzeug auf einem Kreis um den Anker. Der nach außen gerichtete Anteil der
    /// Geschwindigkeit wird entfernt, der Tangentialanteil bleibt, so schwingt das Auto herum.
    /// Die Korrektur auf die Seillänge läuft über <c>MoveAndCollide</c>, damit das Seil den Wagen nicht in Zaun oder
    /// Props zieht; die Drehung hängt an <paramref name="dt"/> statt am Physiktakt (Codex-Prüfung T6).
    /// </summary>
    public void ApplyRope(Vector3 anchor, float length, float dt)
    {
        Vector3 r = (GlobalPosition - anchor) with { Y = 0 };
        float dist = r.Length();
        if (dist <= length || dist < 0.01f) return;
        Vector3 n = r / dist;
        MoveAndCollide(-n * (dist - length));
        var v = new Vector3(_model.Velocity.X, 0, _model.Velocity.Y);
        float outward = v.Dot(n);
        if (outward > 0f) v -= n * outward;
        // Tempo erhalten, damit der Schwung nicht verpufft.
        float speed = _model.Speed;
        if (v.LengthSquared() > 0.01f) v = v.Normalized() * speed;
        _model.Velocity = new System.Numerics.Vector2(v.X, v.Z);
        // Nase dreht mit der Bewegung (Heck fegt durch die Masse).
        // 25 % pro Tick bei 60 Hz, auf beliebige Schrittweiten umgerechnet.
        float turn = 1f - Mathf.Pow(0.75f, dt * 60f);
        _model.Heading = Mathf.LerpAngle(_model.Heading, ArcadeDriveModel.AngleOf(_model.Velocity), turn);
    }

    /// <summary>Position der Stoßstange vorne (für die Stoßstangen-Bombe).</summary>
    public Vector3 BumperPosition => GlobalPosition + (-GlobalTransform.Basis.Z) * 2.6f + Vector3.Up * 0.8f;

    /// <summary>Halte-Punkt des Magneten über dem Turm.</summary>
    public Vector3 MagnetPosition => _turret.GlobalPosition + Vector3.Up * 2.2f;

    /// <summary>Setzt das Fahrzeug an eine Stelle (Smoke-Test, später Respawn).</summary>
    /// <summary>Fremder Schub, z. B. die Strandkorb-Krabbe schiebt das Fahrzeug (m/s, wird addiert).</summary>
    public void Shove(System.Numerics.Vector2 deltaVelocity) => _model.Velocity += deltaVelocity;

    public void Teleport(Vector3 position, float heading, float forwardSpeed)
    {
        GlobalPosition = position;
        _model.CancelDrift();
        _model.Heading = heading;
        _model.Velocity = ArcadeDriveModel.DirectionOf(heading) * forwardSpeed;
        _verticalVelocity = 0f;
        Velocity = Vector3.Zero;
        ResetPhysicsInterpolation(); // nicht vom alten Ort hergleiten
    }

    private bool _ghostOn;

    /// <summary>
    /// Geister-Überzug bei Unverwundbarkeit (Prüfbericht 09.12.2026): an, solange sie gilt, ohne Blinken und ohne den
    /// Wagen auszublenden. Rein Anzeige; Host und Gast rufen es mit ihrem eigenen Zustand.
    /// </summary>
    public void UpdateGhost(bool invulnerable)
    {
        if (invulnerable == _ghostOn) return;
        _ghostOn = invulnerable;
        Apply(_visual);

        void Apply(Node n)
        {
            foreach (var c in n.GetChildren())
            {
                if (c is MeshInstance3D mi) mi.MaterialOverlay = invulnerable ? World.Ambience.GhostOverlay() : null;
                Apply(c);
            }
        }
    }
}
