using Godot;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.World;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.World;

/// <summary>
/// Innenhof von Speedy Späti (GDD 11.3, Aufgabe 3.12) aus Code: Mauern, Pappkarton-Barriere mit Drift-Pfeilen,
/// Fässer, Tor-Schalter, erster Kunde, Ausfahrtstor mit vier Lampen und gemalte Schilder statt Text-Tutorial.
/// Liegt außerhalb der Arena; die Logik steckt in <see cref="Courtyard"/>, hier nur Bild, Kollision und Tor.
/// </summary>
public partial class CourtyardBuilder : Node3D
{
    private static readonly Color Asphalt = new(0.42f, 0.42f, 0.45f);
    private static readonly Color Brick = new(0.68f, 0.36f, 0.28f);
    private static readonly Color Cardboard = new(0.74f, 0.58f, 0.36f);
    private static readonly Color Paint = new(1f, 0.85f, 0.1f);
    private static readonly Color BarrelRed = new(0.85f, 0.15f, 0.1f);
    private static readonly Color GateGrey = new(0.3f, 0.33f, 0.38f);
    private static readonly Color LampOff = new(0.25f, 0.25f, 0.25f);
    private static readonly Color LampOn = new(0.3f, 1f, 0.35f);
    private static readonly Color SwitchRed = new(0.95f, 0.1f, 0.1f);

    private static readonly Vector3[] BarrelSpots =
    {
        new(-8f, 0, -10f), new(-14f, 0, -16f), new(-20f, 0, -8f), new(10f, 0, -6f), new(4f, 0, -18f),
    };

    private Courtyard _hof = null!;
    private StaticBody3D _gate = null!;
    private Node3D _gateVisual = null!;
    private readonly ShaderMaterial[] _lamps = new ShaderMaterial[4];
    private readonly System.Collections.Generic.List<BreakableProp> _barrels = new();
    private float _gateLift;
    private float _respawnTimer;

    /// <summary>Hupen-Schild: nur sichtbar, wenn beide Aufgaben erledigt sind.</summary>
    private Label3D _hornSign = null!, _driftSign = null!, _switchSign = null!, _orderSign = null!;
    private MeshInstance3D _orderLamp = null!;

    private static Vector3 V(System.Numerics.Vector2 p, float y = 0f) => new(p.X, y, p.Y);

    public void Init(Courtyard hof) => _hof = hof;

    public override void _Ready()
    {
        var c = V(Courtyard.Center);
        float h = Courtyard.HalfSize;
        Position = c;

        // Boden: Hof und Ausfahrt bis zur Weiterfahrt.
        var ground = new StaticBody3D { Name = "HofBoden", CollisionLayer = PhysicsLayers.World, CollisionMask = 0 };
        ground.AddChild(Greybox.Box(new Vector3(h * 2f + 4f, 1f, h * 2f + 30f), Asphalt, new Vector3(0, -0.5f, -12f)));
        ground.AddChild(Greybox.BoxShape(new Vector3(h * 2f + 4f, 1f, h * 2f + 30f), new Vector3(0, -0.5f, -12f)));
        AddChild(ground);

        // Mauern ringsum, vorne mit Tor-Lücke, dazu eine kurze Ausfahrt mit Seitenmauern.
        Wall(new Vector3(0, 0, h), new Vector3(h * 2f + 2f, 3f, 1f));
        Wall(new Vector3(-h, 0, 0), new Vector3(1f, 3f, h * 2f));
        Wall(new Vector3(h, 0, 0), new Vector3(1f, 3f, h * 2f));
        float side = (h - Courtyard.GateHalfWidth);
        Wall(new Vector3(-Courtyard.GateHalfWidth - side / 2f, 0, -h), new Vector3(side, 3f, 1f));
        Wall(new Vector3(Courtyard.GateHalfWidth + side / 2f, 0, -h), new Vector3(side, 3f, 1f));
        Wall(new Vector3(-Courtyard.GateHalfWidth - 0.5f, 0, -h - 13f), new Vector3(1f, 3f, 26f));
        Wall(new Vector3(Courtyard.GateHalfWidth + 0.5f, 0, -h - 13f), new Vector3(1f, 3f, 26f));
        Wall(new Vector3(0, 0, -h - 26f), new Vector3(Courtyard.GateHalfWidth * 2f + 2f, 3f, 1f)); // dahinter geht's nur per Wechsel in die Arena

        // Ausfahrtstor: fährt beim Öffnen nach oben.
        _gate = new StaticBody3D { Name = "Tor", CollisionLayer = PhysicsLayers.World, CollisionMask = 0, Position = new Vector3(0, 0, -h) };
        _gate.AddChild(Greybox.BoxShape(new Vector3(Courtyard.GateHalfWidth * 2f, 6f, 1f), new Vector3(0, 3f, 0)));
        AddChild(_gate);
        _gateVisual = new Node3D { Position = new Vector3(0, 0, -h) };
        for (float x = -Courtyard.GateHalfWidth + 0.5f; x < Courtyard.GateHalfWidth; x += 1.2f)
            _gateVisual.AddChild(Greybox.Box(new Vector3(0.2f, 3.4f, 0.2f), GateGrey, new Vector3(x, 1.7f, 0)));
        _gateVisual.AddChild(Greybox.Box(new Vector3(Courtyard.GateHalfWidth * 2f, 0.3f, 0.3f), GateGrey, new Vector3(0, 3.3f, 0)));
        AddChild(_gateVisual);

        // Vier Lampen über dem Tor: Drift, Schalter, Bestellung, Hupe (ohne Hof-Bestellung bleibt die dritte aus dem Bild).
        AddChild(Greybox.Box(new Vector3(12f, 1.2f, 0.6f), GateGrey, new Vector3(0, 5.2f, -h)));
        for (int i = 0; i < 4; i++)
        {
            var lamp = Greybox.Cylinder(0.45f, 0.3f, LampOff, new Vector3(-4.5f + i * 3f, 5.2f, -h + 0.45f));
            lamp.RotationDegrees = new Vector3(90f, 0, 0);
            _lamps[i] = (ShaderMaterial)((CylinderMesh)lamp.Mesh).Material;
            AddChild(lamp);
            if (i == 2) _orderLamp = lamp;
        }
        for (int i = 0; i < 2; i++)
            AddChild(Greybox.Box(new Vector3(0.4f, 5.2f, 0.4f), GateGrey, new Vector3(i == 0 ? -5.9f : 5.9f, 2.6f, -h)));

        // Pappkarton-Barriere quer durch den Hof, davor gelbe Drift-Pfeile auf dem Asphalt.
        float bz = (Courtyard.BarrierMin.Y + Courtyard.BarrierMax.Y) / 2f - Courtyard.Center.Y;
        for (float x = -h + 1.5f; x < h - 0.5f; x += 1.6f)
            AddChild(ArenaBuilder.Register(Prop(BreakableProp.Create(CollisionTier.Light, new Vector3(1.4f, 1.2f, 1.2f), Cardboard), new Vector3(x, 0, bz))));
        for (int k = 0; k < 3; k++)
            for (float x = -16f; x <= 16f; x += 16f)
                AddChild(Chevron(new Vector3(x, 0.03f, bz + 6f + k * 2.2f)));

        // Fässer zum Schleudern und der Schalter neben dem Tor (rote Kuppel, Zielkreis am Boden).
        foreach (var p in BarrelSpots) ArenaBuilder.Register(SpawnBarrel(p)!);
        var sw = V(Courtyard.SwitchPos - Courtyard.Center);
        AddChild(Greybox.Box(new Vector3(2.4f, 2.4f, 0.6f), GateGrey, sw + new Vector3(0, 1.4f, -1.2f)));
        AddChild(Greybox.Cylinder(0.9f, 0.6f, SwitchRed, sw + new Vector3(0, 1.4f, -0.7f), topRadius: 0.6f));
        AddChild(new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = Courtyard.SwitchRadius - 0.4f, OuterRadius = Courtyard.SwitchRadius, Material = Greybox.Mat(SwitchRed, unshaded: true) },
            Position = sw + new Vector3(0, 0.05f, 0),
            Scale = new Vector3(1f, 0.05f, 1f),
        });

        // Gemalte Schilder (Welt statt Text-Tutorial).
        _driftSign = Sign(Loc.T("HOF_SIGN_DRIFT"), new Vector3(0, 2.2f, bz + 5f), 0f, billboard: true);
        AddChild(_driftSign);
        _switchSign = Sign(Loc.T("HOF_SIGN_SWITCH"), sw + new Vector3(0, 4.2f, -1.0f), 0f, billboard: true);
        AddChild(_switchSign);
        // Erste Bestellung (Gutachten 11.12.2026): gemalter Kreis, in dem der Hof-Kunde steht, und ein Schild darüber.
        var cu = V(Courtyard.CustomerPos - Courtyard.Center);
        AddChild(new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = 2.1f, OuterRadius = 2.5f, Material = Greybox.Mat(Paint, unshaded: true) },
            Position = cu + new Vector3(0, 0.05f, 0),
            Scale = new Vector3(1f, 0.05f, 1f),
        });
        _orderSign = Sign(Loc.T("HOF_SIGN_ORDER"), cu + new Vector3(0, 4.2f, 0), 0f, billboard: true);
        AddChild(_orderSign);
        _hornSign = Sign(Loc.T("HOF_SIGN_HORN"), new Vector3(0, 7.5f, -h + 0.4f), 0f, billboard: true);
        AddChild(_hornSign);
        AddChild(Sign("SPEEDY SPÄTI", new Vector3(0, 2.4f, h - 0.6f), 180f));
    }

    public override void _Process(double delta)
    {
        if (_hof == null) return;
        Greybox.SetColor(_lamps[0], _hof.Drifted ? LampOn : LampOff);
        Greybox.SetColor(_lamps[1], _hof.SwitchHit ? LampOn : LampOff);
        Greybox.SetColor(_lamps[2], _hof.Served ? LampOn : LampOff);
        Greybox.SetColor(_lamps[3], _hof.Honked ? LampOn : LampOff);
        _orderLamp.Visible = _hof.HasOrder;
        _orderSign.Visible = _hof.HasOrder && !_hof.Served;
        _hornSign.Visible = _hof.ReadyToHonk && !_hof.Honked;
        _driftSign.Visible = !_hof.Drifted;
        _switchSign.Visible = !_hof.SwitchHit;

        float target = _hof.GateOpen ? 4f : 0f;
        _gateLift = Mathf.MoveToward(_gateLift, target, (float)delta * 3f);
        _gateVisual.Position = new Vector3(0, _gateLift, -Courtyard.HalfSize);
        _gate.GetChild<CollisionShape3D>(0).Disabled = _hof.GateOpen;

        // Alle Fässer verballert, Schalter nicht getroffen: Nachschub aus dem Lager.
        _barrels.RemoveAll(b => !IsInstanceValid(b) || b.IsBroken);
        if (_hof.Active && !_hof.SwitchHit && _barrels.Count < 2)
        {
            _respawnTimer += (float)delta;
            if (_respawnTimer > 1.5f)
            {
                _respawnTimer = 0f;
                foreach (var p in BarrelSpots)
                    if (_barrels.Count < BarrelSpots.Length) SpawnBarrel(p);
            }
        }
    }

    /// <summary>Fass an einen freien Platz stellen. Nur die ersten Fässer haben feste Netz-Nummern (Nachschub nicht).</summary>
    private BreakableProp? SpawnBarrel(Vector3 local)
    {
        foreach (var b in _barrels)
            if (IsInstanceValid(b) && b.Position.DistanceTo(local) < 1f) return null;
        var barrel = BreakableProp.Create(CollisionTier.Light, new Vector3(1.0f, 1.3f, 1.0f), BarrelRed, cylinder: true, explosive: true);
        AddChild(Prop(barrel, local));
        _barrels.Add(barrel);
        return barrel;
    }

    private static BreakableProp Prop(BreakableProp p, Vector3 local)
    {
        p.Position = local;
        return p;
    }

    private void Wall(Vector3 center, Vector3 size)
    {
        var body = new StaticBody3D { CollisionLayer = PhysicsLayers.World, CollisionMask = 0, Position = center };
        body.AddChild(Greybox.Box(size, Brick, new Vector3(0, size.Y / 2f, 0)));
        body.AddChild(Greybox.BoxShape(size, new Vector3(0, size.Y / 2f, 0)));
        AddChild(body);
    }

    private static Node3D Chevron(Vector3 pos)
    {
        // Pfeil nach −Z (Richtung Tor) aus zwei schrägen Streifen.
        var n = new Node3D { Position = pos };
        var l = Greybox.Box(new Vector3(3f, 0.02f, 0.5f), Paint, new Vector3(-1f, 0, 0.6f));
        l.RotationDegrees = new Vector3(0, 35f, 0);
        var r = Greybox.Box(new Vector3(3f, 0.02f, 0.5f), Paint, new Vector3(1f, 0, 0.6f));
        r.RotationDegrees = new Vector3(0, -35f, 0);
        n.AddChild(l);
        n.AddChild(r);
        return n;
    }

    private static Label3D Sign(string text, Vector3 pos, float yaw, bool billboard = false) => new()
    {
        Billboard = billboard ? BaseMaterial3D.BillboardModeEnum.Enabled : BaseMaterial3D.BillboardModeEnum.Disabled,
        Text = text,
        FontSize = 64,
        PixelSize = 0.02f,
        OutlineSize = 10,
        Modulate = Paint,
        Position = pos,
        RotationDegrees = new Vector3(0, yaw, 0),
        DoubleSided = true,
    };
}
