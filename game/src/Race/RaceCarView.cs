using Godot;
using ZweiAmSteuer.Core.Race;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.Race;

/// <summary>
/// Bild eines Rennwagens: Blockbench-Modell des Hauptspiels mit drehbarem Turm, dazu Staub in der Farbe des Bodens,
/// Turbo-Flamme, Schild, Eis und der Schlinger-Balken über dem Wagen. Fehlt ein Modell, bleibt eine Greybox-Silhouette.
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

    /// <summary>Rennwagen mit dem Blockbench-Modell des Hauptspiels samt drehbarem Turm (seit 30.12.2026 alle sechs).</summary>
    public static RaceCarView Create(RaceVehicleSpec spec, string tag, Color tagColor)
    {
        var (body, turret, pivot) = ZweiAmSteuer.Vehicle.VehicleController.ModelFiles(RaceVehicles.KindOf(spec.Id));
        var v = new RaceCarView { Name = "Wagen_" + spec.Key, Spec = spec, _modelPath = body, _turretPath = turret, _turretPos = pivot, _raceTag = true };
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
    private Node3D? _turret;
    /// <summary>Name in fester Bildgröße für die Verfolgerkamera; das Duell schaut von weit oben und behält die Größe in Metern.</summary>
    private bool _raceTag;
    private float _aimYaw = float.NaN;
    private float _turretYaw;
    private Sprite3D _wobbleBack = null!;
    private Sprite3D _wobbleFill = null!;

    private bool BuildFromModel()
    {
        if (_modelPath == null || Ps1Model.Load(_modelPath) is not { } body) return false;
        var holder = new Node3D { Name = "Modell", Scale = Vector3.One * 0.8f };
        holder.AddChild(body);
        if (_turretPath != null && Ps1Model.Load(_turretPath) is { } top)
        {
            _turret = new Node3D { Name = "Turm", Position = _turretPos };
            _turret.AddChild(top);
            holder.AddChild(_turret);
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
                _body.AddChild(Greybox.Box(new Vector3(2.2f, 1.6f, 3.8f), c, new Vector3(0, 1.2f, 0.2f)));
                _body.AddChild(Greybox.Cylinder(0.05f, 1f, new Color(0.85f, 0.6f, 0.3f), new Vector3(0, 2.5f, 0.4f), topRadius: 0.4f));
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
        if (!fromModel)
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
            Mesh = new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.5f, Height = 2.2f, RadialSegments = 10, Rings = 1, Material = Greybox.Mat(LightEffects.Bright(new Color(0.3f, 0.85f, 1f), 1.9f), unshaded: true) },
            Position = new Vector3(0, 0.8f, Spec.Radius + 1.6f),
            RotationDegrees = new Vector3(-90, 0, 0),
            Visible = false,
        };
        _body.AddChild(_turbo);
        // Sandfontäne hinter den Hinterrädern: auf Sand immer etwas, beim Driften kräftig.
        _dust = new CpuParticles3D
        {
            Amount = 26,
            Lifetime = 0.55f,
            Emitting = false,
            Position = new Vector3(0, 0.3f, Spec.Radius + 0.4f),
            Direction = new Vector3(0, 0.6f, 1f),
            Spread = 35f,
            InitialVelocityMin = 2f,
            InitialVelocityMax = 4.5f,
            Gravity = new Vector3(0, -7f, 0),
            ScaleAmountMin = 0.6f,
            ScaleAmountMax = 1.4f,
            Mesh = new BoxMesh { Size = new Vector3(0.16f, 0.16f, 0.16f), Material = _dustMat = NewDustMaterial() },
        };
        _body.AddChild(_dust);
        // Name in fester Bildgröße: nah an der Kamera nicht riesig, weiter weg gar nicht (sonst überlagern sich alle Namen).
        _tag = new Label3D
        {
            Text = tag,
            FontSize = _raceTag ? 22 : 36,
            PixelSize = _raceTag ? 0.0011f : 0.012f,
            FixedSize = _raceTag,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            Modulate = tagColor,
            OutlineModulate = new Color(0.12f, 0.08f, 0.16f),
            OutlineSize = 7,
            Position = new Vector3(0, 3.5f, 0),
            VisibilityRangeBegin = _raceTag ? 6f : 0f,
            VisibilityRangeEnd = _raceTag ? 48f : 0f,
            Visible = tag.Length > 0,
        };
        AddChild(_tag);
        // Schlingern durch Schusstreffer: Balken über dem Wagen, voll = Dreher.
        _wobbleBack = Bar(new Color(0.12f, 0.08f, 0.16f), 1.9f, 0.3f, 0);
        _wobbleFill = Bar(new Color(1f, 0.82f, 0.25f), 1.8f, 0.2f, 1);
    }

    private ShaderMaterial _dustMat = null!;
    private TrackSurface _dustOf = (TrackSurface)255;

    /// <summary>Eigenes Material je Wagen, weil die Staubfarbe dem Boden folgt.</summary>
    private static ShaderMaterial NewDustMaterial() => (ShaderMaterial)Greybox.Mat(new Color(0.9f, 0.8f, 0.58f)).Duplicate();

    private static ImageTexture? s_white;

    private Sprite3D Bar(Color c, float width, float height, int order)
    {
        if (s_white == null || !IsInstanceValid(s_white))
        {
            var img = Image.CreateEmpty(4, 4, false, Image.Format.Rgba8);
            img.Fill(Colors.White);
            s_white = ImageTexture.CreateFromImage(img);
        }
        var s = new Sprite3D
        {
            Texture = s_white, PixelSize = 0.25f, Scale = new Vector3(width, height, 1f), Modulate = c, Shaded = false,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true, RenderPriority = 10 + order,
            Position = new Vector3(0, 3.1f, 0), Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(s);
        return s;
    }

    /// <summary>Zielrichtung des Schützen in der Welt; der Turm dreht weich dorthin.</summary>
    public void Aim(System.Numerics.Vector2 dir)
    {
        if (dir.LengthSquared() > 1e-4f) _aimYaw = Mathf.Atan2(-dir.X, -dir.Y);
    }

    /// <summary>Wo das Bild gegenüber der Simulation steht (Gast: weiche Korrektur nach einem Snapshot).</summary>
    public Vector3 Offset { get; set; }

    public void Sync(Racer r, float time)
    {
        Position = new Vector3(r.Position.X, r.Height, r.Position.Y) + Offset;
        Rotation = new Vector3(0, r.Heading + r.VisualSpin, 0);
        float bob = r.Model.IsDrifting ? 0.08f * Mathf.Sin(time * 40f) : 0f;
        _body.Position = new Vector3(0, bob, 0);
        // Nicken mit der Steigung bzw. in der Luft mit dem Flug; Trick = Rolle um die Längsachse (Strecken mit Höhe, 10.12.2026).
        float speed = Mathf.Max(4f, r.Model.Speed);
        float pitch = Mathf.Clamp(Mathf.Atan2(r.VerticalSpeed, speed), -0.6f, 0.6f);
        float roll = r.Model.IsDrifting ? -Mathf.Sign(r.Model.LateralSpeed) * Mathf.DegToRad(6f) : 0f;
        if (r.Wobble > 0.15f) roll += Mathf.Sin(time * 22f) * 0.12f * r.Wobble;
        if (r.Airborne && r.Trick) roll = Mathf.Min(1f, r.AirTime / 0.45f) * Mathf.Tau;
        _body.Rotation = new Vector3(pitch, 0, roll);
        _shield.Visible = r.ShieldTime > 0f;
        _ice.Visible = r.FreezeTime > 0f;
        _turbo.Visible = r.Model.IsTurbo && (int)(time * 30f) % 2 == 0;
        if (_turret != null)
        {
            float want = float.IsNaN(_aimYaw) ? 0f : Mathf.Wrap(_aimYaw - r.Heading, -Mathf.Pi, Mathf.Pi);
            _turretYaw = Mathf.LerpAngle(_turretYaw, want, 0.3f);
            _turret.Rotation = new Vector3(0, _turretYaw, 0);
        }
        bool wobbling = r.Wobble > 0.02f;
        _wobbleBack.Visible = _wobbleFill.Visible = wobbling;
        if (wobbling)
        {
            float w = Mathf.Clamp(r.Wobble, 0f, 1f);
            _wobbleFill.Scale = _wobbleFill.Scale with { X = Mathf.Max(0.02f, 1.8f * w) };
            _wobbleFill.Modulate = new Color(1f, 0.85f, 0.25f).Lerp(new Color(1f, 0.2f, 0.15f), w);
        }
        // Staub nur, wo der Boden welchen hergibt; auf Asphalt erst beim Driften (Reifenrauch).
        bool sand = (RaceSimulation.IsSand(r.Surface) || r.Surface is TrackSurface.Grass or TrackSurface.Water || r.Model.IsDrifting) && r.Model.Speed > 6f && !r.Airborne;
        _dust.Emitting = sand;
        if (sand && _dustOf != r.Surface)
        {
            _dustOf = r.Surface;
            _dustMat.SetShaderParameter("albedo", DustColor(r.Surface));
        }
        _dust.SpeedScale = r.Model.IsDrifting ? 1.6f : 1f;
        // Amount nur bei Wechsel setzen: jede Änderung startet die Partikel neu.
        int amount = r.Model.IsDrifting || r.Surface == TrackSurface.Sand ? 40 : 18;
        if (_dust.Amount != amount) _dust.Amount = amount;
    }

    private static Color DustColor(TrackSurface s) => s switch
    {
        TrackSurface.Sand or TrackSurface.PackedSand => new Color(0.86f, 0.74f, 0.5f),
        TrackSurface.Gravel => new Color(0.66f, 0.62f, 0.56f),
        TrackSurface.Grass => new Color(0.4f, 0.62f, 0.28f),
        TrackSurface.Water => new Color(0.75f, 0.9f, 1f),
        TrackSurface.Lava => new Color(1f, 0.5f, 0.15f),
        TrackSurface.Boards => new Color(0.6f, 0.46f, 0.32f),
        _ => new Color(0.82f, 0.82f, 0.84f),
    };

    public void SetTag(string text)
    {
        _tag.Text = text;
        _tag.Visible = text.Length > 0;
    }
}
