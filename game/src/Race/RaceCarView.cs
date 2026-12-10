using Godot;
using ZweiAmSteuer.Core.Race;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.Race;

/// <summary>
/// Bild eines Rennwagens. Der Eiswagen nutzt das Blockbench-Modell, die übrigen fünf sind Greybox-Silhouetten,
/// die man auf einen Blick unterscheidet (GDD 9: Traktor flach mit Mähwerk, Roller schmal mit Beiwagen, Limousine
/// lang und weiß, Müllwagen hoch und grün, Feuerwehr rot mit Leiter). Modelle folgen über Blockbench.
/// </summary>
public partial class RaceCarView : Node3D
{
    private Node3D _body = null!;
    private MeshInstance3D _shield = null!;
    private MeshInstance3D _ice = null!;
    private MeshInstance3D _turbo = null!;
    private Label3D _tag = null!;
    private CpuParticles3D _dust = null!;

    public RaceVehicleSpec Spec { get; private set; } = null!;

    public static RaceCarView Create(RaceVehicleSpec spec, string tag, Color tagColor)
    {
        var v = new RaceCarView { Name = "Wagen_" + spec.Key, Spec = spec };
        v.Build(tag, tagColor);
        return v;
    }

    /// <summary>
    /// Wie <see cref="Create"/>, aber mit einem Blockbench-Modell statt der Greybox (Duell mit allen sieben Wagen,
    /// 10.12.2026). <paramref name="model"/> ist die Karosserie, <paramref name="turret"/> der Aufsatz des Schützen an
    /// <paramref name="turretPos"/>. Fehlt eine Datei, bleibt die Greybox des Spec.
    /// </summary>
    public static RaceCarView CreateWithModel(RaceVehicleSpec spec, string tag, Color tagColor, string model, string? turret, Vector3 turretPos)
    {
        var v = new RaceCarView { Name = "Wagen_" + spec.Key, Spec = spec, _modelPath = model, _turretPath = turret, _turretPos = turretPos };
        v.Build(tag, tagColor);
        return v;
    }

    private string? _modelPath;
    private string? _turretPath;
    private Vector3 _turretPos;

    private bool BuildFromModel()
    {
        if (_modelPath == null || Ps1Model.Load(_modelPath) is not { } body) return false;
        var holder = new Node3D { Name = "Modell", Scale = Vector3.One * 0.8f };
        holder.AddChild(body);
        if (_turretPath != null && Ps1Model.Load(_turretPath) is { } top)
        {
            top.Position = _turretPos;
            holder.AddChild(top);
        }
        _body.AddChild(holder);
        return true;
    }

    /// <summary>Grundfarbe je Wagen, auch für Minikarte und Platzliste.</summary>
    public static Color ColorOf(RaceVehicleId id) => id switch
    {
        RaceVehicleId.IceCream => new Color(1f, 0.72f, 0.82f),
        RaceVehicleId.Mower => new Color(0.36f, 0.72f, 0.28f),
        RaceVehicleId.PizzaScooter => new Color(0.95f, 0.55f, 0.15f),
        RaceVehicleId.Limousine => new Color(0.96f, 0.96f, 0.98f),
        RaceVehicleId.GarbageTruck => new Color(0.25f, 0.5f, 0.35f),
        _ => new Color(0.86f, 0.14f, 0.12f),
    };

    private void Build(string tag, Color tagColor)
    {
        _body = new Node3D { Name = "Karosserie" };
        AddChild(_body);
        var c = ColorOf(Spec.Id);
        var dark = new Color(0.12f, 0.12f, 0.14f);
        bool fromModel = BuildFromModel();
        if (!fromModel)
        switch (Spec.Id)
        {
            case RaceVehicleId.IceCream:
                if (Ps1Model.Load("res://assets/modelle/fahrzeug_eiswagen.glb") is { } model)
                {
                    model.Scale = Vector3.One * 0.8f;
                    _body.AddChild(model);
                }
                else
                {
                    _body.AddChild(Greybox.Box(new Vector3(2.2f, 1.6f, 3.8f), c, new Vector3(0, 1.2f, 0.2f)));
                    _body.AddChild(Greybox.Cylinder(0.05f, 1f, new Color(0.85f, 0.6f, 0.3f), new Vector3(0, 2.5f, 0.4f), topRadius: 0.4f));
                }
                break;
            case RaceVehicleId.Mower:
                _body.AddChild(Greybox.Box(new Vector3(1.8f, 0.6f, 2.4f), c, new Vector3(0, 0.7f, 0)));
                _body.AddChild(Greybox.Box(new Vector3(2.4f, 0.3f, 0.9f), new Color(0.75f, 0.75f, 0.7f), new Vector3(0, 0.3f, -0.6f)));
                _body.AddChild(Greybox.Box(new Vector3(0.6f, 0.8f, 0.6f), new Color(0.95f, 0.85f, 0.2f), new Vector3(0, 1.3f, 0.5f)));
                _body.AddChild(Greybox.Box(new Vector3(1.4f, 1.0f, 0.9f), new Color(0.3f, 0.5f, 0.25f), new Vector3(0, 1.0f, 1.45f)));
                break;
            case RaceVehicleId.PizzaScooter:
                _body.AddChild(Greybox.Box(new Vector3(0.7f, 0.9f, 2.0f), c, new Vector3(-0.35f, 0.8f, 0)));
                _body.AddChild(Greybox.Box(new Vector3(0.9f, 0.6f, 1.4f), new Color(0.9f, 0.2f, 0.15f), new Vector3(0.6f, 0.6f, 0.1f)));
                _body.AddChild(Greybox.Box(new Vector3(0.9f, 0.9f, 0.9f), new Color(0.95f, 0.9f, 0.8f), new Vector3(-0.35f, 1.6f, 0.6f)));
                break;
            case RaceVehicleId.Limousine:
                _body.AddChild(Greybox.Box(new Vector3(2.0f, 0.9f, 5.2f), c, new Vector3(0, 0.75f, 0)));
                _body.AddChild(Greybox.Box(new Vector3(1.8f, 0.6f, 2.4f), new Color(0.5f, 0.6f, 0.7f), new Vector3(0, 1.45f, 0.3f)));
                _body.AddChild(Greybox.Box(new Vector3(0.2f, 0.2f, 1.6f), new Color(0.75f, 0.75f, 0.78f), new Vector3(0, 0.4f, 3.3f)));
                break;
            case RaceVehicleId.GarbageTruck:
                _body.AddChild(Greybox.Box(new Vector3(2.4f, 2.4f, 3.6f), c, new Vector3(0, 1.6f, 0.6f)));
                _body.AddChild(Greybox.Box(new Vector3(2.3f, 1.6f, 1.3f), new Color(0.95f, 0.75f, 0.1f), new Vector3(0, 1.2f, -1.9f)));
                break;
            default:
                _body.AddChild(Greybox.Box(new Vector3(2.1f, 1.3f, 4.2f), c, new Vector3(0, 1.05f, 0)));
                _body.AddChild(Greybox.Box(new Vector3(0.5f, 0.2f, 3.6f), new Color(0.8f, 0.8f, 0.8f), new Vector3(0, 1.85f, 0.2f)));
                _body.AddChild(Greybox.Cylinder(0.25f, 0.3f, new Color(0.2f, 0.4f, 1f), new Vector3(0, 1.85f, -1.6f)));
                break;
        }
        if (!fromModel && (Spec.Id != RaceVehicleId.IceCream || _body.GetChildCount() > 1))
        {
            float half = Spec.Radius * 0.75f;
            foreach (var (x, z) in new[] { (-half, -1.1f), (half, -1.1f), (-half, 1.1f), (half, 1.1f) })
            {
                var wheel = Greybox.Cylinder(0.4f, 0.3f, dark, new Vector3(x, 0.4f, z));
                wheel.RotationDegrees = new Vector3(0, 0, 90);
                _body.AddChild(wheel);
            }
        }

        _shield = new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = Spec.Radius + 1.2f, Height = (Spec.Radius + 1.2f) * 1.4f, RadialSegments = 12, Rings = 6, Material = Greybox.Mat(new Color(1f, 0.85f, 0.3f, 0.35f), unshaded: true) },
            Position = new Vector3(0, 1.2f, 0),
            Visible = false,
        };
        AddChild(_shield);
        _ice = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(Spec.Radius * 2f + 0.6f, 2.8f, Spec.Radius * 2.6f + 0.6f), Material = Greybox.Mat(new Color(0.6f, 0.9f, 1f, 0.55f), unshaded: true) },
            Position = new Vector3(0, 1.3f, 0),
            Visible = false,
        };
        AddChild(_ice);
        _turbo = new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.5f, Height = 2.2f, RadialSegments = 10, Rings = 1, Material = Greybox.Mat(new Color(0.3f, 0.85f, 1f, 0.85f), unshaded: true) },
            Position = new Vector3(0, 0.8f, Spec.Radius + 1.6f),
            RotationDegrees = new Vector3(-90, 0, 0),
            Visible = false,
        };
        _body.AddChild(_turbo);
        // Sandfontäne hinter den Hinterrädern: auf Sand immer etwas, beim Driften kräftig.
        _dust = new CpuParticles3D
        {
            Amount = 24,
            Lifetime = 0.7f,
            Emitting = false,
            Position = new Vector3(0, 0.3f, Spec.Radius + 0.4f),
            Direction = new Vector3(0, 0.6f, 1f),
            Spread = 35f,
            InitialVelocityMin = 2f,
            InitialVelocityMax = 4.5f,
            Gravity = new Vector3(0, -7f, 0),
            ScaleAmountMin = 0.6f,
            ScaleAmountMax = 1.4f,
            Mesh = new BoxMesh { Size = new Vector3(0.35f, 0.35f, 0.35f), Material = Greybox.Mat(new Color(0.9f, 0.8f, 0.58f)) },
        };
        _body.AddChild(_dust);
        _tag = new Label3D
        {
            Text = tag,
            FontSize = 36,
            PixelSize = 0.012f,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            Modulate = tagColor,
            OutlineSize = 8,
            Position = new Vector3(0, 3.6f, 0),
        };
        AddChild(_tag);
    }

    public void Sync(Racer r, float time)
    {
        Position = new Vector3(r.Position.X, r.Height, r.Position.Y);
        Rotation = new Vector3(0, r.Heading + r.VisualSpin, 0);
        float bob = r.Model.IsDrifting ? 0.08f * Mathf.Sin(time * 40f) : 0f;
        _body.Position = new Vector3(0, bob, 0);
        // Nicken mit der Steigung bzw. in der Luft mit dem Flug; Trick = Rolle um die Längsachse (Strecken mit Höhe, 10.12.2026).
        float speed = Mathf.Max(4f, r.Model.Speed);
        float pitch = Mathf.Clamp(Mathf.Atan2(r.VerticalSpeed, speed), -0.6f, 0.6f);
        float roll = r.Model.IsDrifting ? -Mathf.Sign(r.Model.LateralSpeed) * Mathf.DegToRad(6f) : 0f;
        if (r.Airborne && r.Trick) roll = Mathf.Min(1f, r.AirTime / 0.45f) * Mathf.Tau;
        _body.Rotation = new Vector3(pitch, 0, roll);
        _shield.Visible = r.ShieldTime > 0f;
        _ice.Visible = r.FreezeTime > 0f;
        _turbo.Visible = r.Model.IsTurbo && (int)(time * 30f) % 2 == 0;
        bool sand = RaceSimulation.IsSand(r.Surface) && r.Model.Speed > 6f;
        _dust.Emitting = sand;
        _dust.SpeedScale = r.Model.IsDrifting ? 1.6f : 1f;
        // Amount nur bei Wechsel setzen: jede Änderung startet die Partikel neu.
        int amount = r.Model.IsDrifting || r.Surface == TrackSurface.Sand ? 40 : 18;
        if (_dust.Amount != amount) _dust.Amount = amount;
    }

    public void SetTag(string text) => _tag.Text = text;
}
