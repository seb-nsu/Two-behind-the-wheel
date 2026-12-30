using Godot;
using ZweiAmSteuer.Combat;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Duel;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.Duel;

/// <summary>
/// Bild der Duell-Arena: Strandparkplatz mit Bande, Strandkörben als Hindernissen, Parkbuchten, und alles Bewegliche
/// aus <see cref="DuelSimulation"/> als MultiMesh (Zwerge mit Mützenfarbe, Kunden mit Wunschsorte, Kanister, Schüsse,
/// Ölflecken) plus Lieferzone. Greybox wie die übrigen Arenen; Modelle folgen über Blockbench.
/// </summary>
public partial class DuelArenaView : Node3D
{
    private MultiMeshInstance3D _gnomes = null!;
    private MultiMeshInstance3D _caps = null!;
    private MultiMeshInstance3D _customers = null!;
    private MultiMeshInstance3D _wishes = null!;
    private MultiMeshInstance3D _canisters = null!;
    private MultiMeshInstance3D _shots = null!;
    private MultiMeshInstance3D _slicks = null!;
    private MultiMeshInstance3D _specials = null!;
    private MultiMeshInstance3D _marks = null!;
    private MeshInstance3D _zone = null!;
    private Label3D _zoneLabel = null!;
    private float _time;
    private bool _gnomeModel;
    private readonly Vector2[] _gnomeAt = new Vector2[DuelSimulation.MaxGnomes];
    private readonly float[] _gnomeHeading = new float[DuelSimulation.MaxGnomes];

    public static readonly Color TeamA = new(1f, 0.55f, 0.7f);
    public static readonly Color TeamB = new(0.4f, 0.75f, 1f);

    public static Color FlavorColor(IceFlavor f) => f switch
    {
        IceFlavor.Strawberry => new Color(1f, 0.45f, 0.6f),
        IceFlavor.Pistachio => new Color(0.55f, 0.9f, 0.35f),
        IceFlavor.Blueberry => new Color(0.35f, 0.5f, 1f),
        _ => new Color(0.6f, 0.6f, 0.62f),
    };

    public void Build(DuelSimulation sim)
    {
        float half = DuelSimulation.ArenaHalf;
        // Boden: Parkplatz-Asphalt mit Sandrand.
        AddChild(Greybox.Box(new Vector3(half * 2f + 60f, 0.2f, half * 2f + 60f), new Color(0.82f, 0.7f, 0.46f), new Vector3(0, -0.15f, 0)));
        // Meer im Norden, Promenade mit Palmen rundherum: man sieht, dass es der Strandparkplatz ist.
        AddChild(Greybox.Box(new Vector3(half * 2f + 400f, 0.2f, 300f), new Color(0.2f, 0.55f, 0.8f), new Vector3(0, -0.12f, -half - 30f - 150f)));
        for (int i = 0; i < 16; i++)
        {
            float t = -half + i * (half * 2f / 15f);
            foreach (var p in new[] { new Vector3(t, 0, -half - 10f), new Vector3(t, 0, half + 10f), new Vector3(-half - 10f, 0, t), new Vector3(half + 10f, 0, t) })
            {
                if (i % 2 == 1 && p.Z > half) continue;
                AddChild(Greybox.Cylinder(0.3f, 6f, new Color(0.55f, 0.4f, 0.25f), p + new Vector3(0, 3f, 0)));
                AddChild(Greybox.Box(new Vector3(3.2f, 0.4f, 3.2f), new Color(0.25f, 0.6f, 0.25f), p + new Vector3(0, 6.1f, 0)));
            }
        }
        // Kiosk und Eisbude am Südrand.
        AddChild(Greybox.Box(new Vector3(8f, 3.5f, 5f), new Color(0.95f, 0.85f, 0.4f), new Vector3(-24f, 1.75f, half + 18f)));
        AddChild(Greybox.Box(new Vector3(8f, 3.5f, 5f), new Color(1f, 0.6f, 0.7f), new Vector3(24f, 1.75f, half + 18f)));
        AddChild(Greybox.Box(new Vector3(half * 2f, 0.1f, half * 2f), new Color(0.42f, 0.42f, 0.45f), new Vector3(0, -0.04f, 0)));
        // Parkbuchten: weiße Striche in zwei Reihen, Mittellinie.
        for (int i = -5; i <= 5; i++)
        {
            AddChild(Greybox.Box(new Vector3(0.25f, 0.02f, 7f), Colors.White, new Vector3(i * 9f, 0.02f, half - 8f)));
            AddChild(Greybox.Box(new Vector3(0.25f, 0.02f, 7f), Colors.White, new Vector3(i * 9f, 0.02f, -half + 8f)));
        }
        AddChild(Greybox.Box(new Vector3(0.3f, 0.02f, half * 1.4f), new Color(1f, 0.85f, 0.2f), new Vector3(0, 0.02f, 0)));
        // Team-Hälften: farbige Startfelder.
        AddChild(Greybox.Box(new Vector3(10f, 0.03f, 10f), TeamA.Darkened(0.3f), new Vector3(-half * 0.6f, 0.02f, 0)));
        AddChild(Greybox.Box(new Vector3(10f, 0.03f, 10f), TeamB.Darkened(0.3f), new Vector3(half * 0.6f, 0.02f, 0)));
        // Bande: rot-weiße Absperrung.
        for (int side = 0; side < 4; side++)
        {
            bool x = side < 2;
            float s = side % 2 == 0 ? 1f : -1f;
            var size = x ? new Vector3(0.6f, 1.1f, half * 2f) : new Vector3(half * 2f, 1.1f, 0.6f);
            var pos = x ? new Vector3(s * (half + 0.3f), 0.55f, 0) : new Vector3(0, 0.55f, s * (half + 0.3f));
            AddChild(Greybox.Box(size, side % 2 == 0 ? new Color(0.9f, 0.2f, 0.2f) : new Color(0.95f, 0.95f, 0.95f), pos));
        }
        // Strandkörbe als Hindernisse.
        foreach (var o in sim.Obstacles)
        {
            var basket = new Node3D { Position = new Vector3(o.X, 0, o.Y) };
            basket.AddChild(Greybox.Box(new Vector3(3.6f, 1.2f, 2.4f), new Color(0.85f, 0.72f, 0.5f), new Vector3(0, 0.6f, 0)));
            basket.AddChild(Greybox.Box(new Vector3(3.6f, 2.2f, 0.5f), new Color(0.85f, 0.72f, 0.5f), new Vector3(0, 1.6f, -1f)));
            basket.AddChild(Greybox.Box(new Vector3(3.7f, 0.4f, 1.6f), new Color(0.2f, 0.55f, 0.95f), new Vector3(0, 2.8f, -0.4f)));
            AddChild(basket);
        }

        var unshaded = new StandardMaterial3D { VertexColorUseAsAlbedo = true, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        var shaded = new StandardMaterial3D { VertexColorUseAsAlbedo = true };
        // Dieselben Modelle wie in der Arena (Grafikrunde 30.12.2026); ohne Datei bleibt die Kapsel.
        var gnome = EnemyModels.LoadMesh("gegner_zwerg");
        _gnomeModel = gnome != null;
        _gnomes = Multi("Zwerge", (Mesh?)gnome ?? new CapsuleMesh { Radius = 0.4f, Height = 1.2f, Material = shaded }, DuelSimulation.MaxGnomes);
        _caps = Multi("Muetzen", new CylinderMesh { TopRadius = 0f, BottomRadius = 0.42f, Height = 0.7f, RadialSegments = 8, Material = shaded }, DuelSimulation.MaxGnomes);
        _customers = Multi("Kunden", PersonFigure.Get(0), DuelSimulation.MaxCustomers);
        _wishes = Multi("Wuensche", new SphereMesh { Radius = 0.45f, Height = 0.9f, Material = unshaded }, DuelSimulation.MaxCustomers);
        _canisters = Multi("Kanister", new BoxMesh { Size = new Vector3(0.7f, 0.9f, 0.45f), Material = shaded }, DuelSimulation.MaxCanisters + 8);
        _shots = Multi("Schuesse", new SphereMesh { Radius = 0.3f, Height = 0.6f, RadialSegments = 6, Rings = 3, Material = unshaded }, 256);
        _slicks = Multi("Oel", new CylinderMesh { TopRadius = 1f, BottomRadius = 1f, Height = 0.04f, RadialSegments = 14, Material = unshaded }, 32);
        // Sonderwaffen (10.12.2026): Geschosse als Kugeln, Kegel/Strauß/Schaum als Kegel bzw. flache Scheiben.
        _specials = Multi("Sonderwaffen", new SphereMesh { Radius = 1f, Height = 2f, RadialSegments = 10, Rings = 5, Material = shaded }, 16);
        _marks = Multi("Spuren", new CylinderMesh { TopRadius = 0.15f, BottomRadius = 1f, Height = 1f, RadialSegments = 8, Material = shaded }, 48);

        _zone = new MeshInstance3D
        {
            Name = "Lieferzone",
            Mesh = new TorusMesh { InnerRadius = DuelSimulation.ZoneRadius - 0.6f, OuterRadius = DuelSimulation.ZoneRadius, Material = Greybox.Mat(new Color(1f, 0.9f, 0.2f), unshaded: true) },
            Visible = false,
        };
        AddChild(_zone);
        _zoneLabel = new Label3D
        {
            FontSize = 48, PixelSize = 0.02f, OutlineSize = 10, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            Position = new Vector3(0, 4f, 0), Modulate = new Color(1f, 0.95f, 0.4f), NoDepthTest = true,
        };
        _zone.AddChild(_zoneLabel);
    }

    private MultiMeshInstance3D Multi(string name, Mesh mesh, int count)
    {
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh, InstanceCount = count, VisibleInstanceCount = 0 };
        var inst = new MultiMeshInstance3D { Name = name, Multimesh = mm };
        AddChild(inst);
        return inst;
    }

    public void Sync(DuelSimulation sim, float delta, string zoneText)
    {
        _time += delta;
        var g = sim.Gnomes;
        int n = Mathf.Min(g.Count, DuelSimulation.MaxGnomes);
        for (int i = 0; i < n; i++)
        {
            var e = g[i];
            float hop = Mathf.Abs(Mathf.Sin(_time * 9f + i)) * 0.15f;
            // Blick in Laufrichtung, aus der Bewegung seit dem letzten Bild. Ein großer Sprung heißt: Platz neu vergeben.
            var step = new Vector2(e.Pos.X, e.Pos.Y) - _gnomeAt[i];
            if (step.LengthSquared() is > 1e-6f and < 1f) _gnomeHeading[i] = Mathf.LerpAngle(_gnomeHeading[i], Mathf.Atan2(-step.X, -step.Y), 0.25f);
            _gnomeAt[i] = new Vector2(e.Pos.X, e.Pos.Y);
            var facing = new Basis(Vector3.Up, _gnomeHeading[i]);
            _gnomes.Multimesh.SetInstanceTransform(i, new Transform3D(facing, new Vector3(e.Pos.X, _gnomeModel ? hop : 0.6f + hop, e.Pos.Y)));
            _gnomes.Multimesh.SetInstanceColor(i, e.LureTeam >= 0 ? new Color(1f, 0.95f, 0.5f) : _gnomeModel ? Colors.White : new Color(0.85f, 0.75f, 0.6f));
            _caps.Multimesh.SetInstanceTransform(i, new Transform3D(facing, new Vector3(e.Pos.X, (_gnomeModel ? 1.8f : 1.5f) + hop, e.Pos.Y)));
            _caps.Multimesh.SetInstanceColor(i, FlavorColor(e.Cap));
        }
        _gnomes.Multimesh.VisibleInstanceCount = n;
        _caps.Multimesh.VisibleInstanceCount = n;

        var c = sim.Customers;
        for (int i = 0; i < c.Count; i++)
        {
            float urgent = c[i].Patience < 8f ? 0.2f * Mathf.Sin(_time * 12f) : 0f;
            _customers.Multimesh.SetInstanceTransform(i, new Transform3D(new Basis(Vector3.Up, i * 1.7f), new Vector3(c[i].Pos.X, 0f, c[i].Pos.Y)));
            _customers.Multimesh.SetInstanceColor(i, Colors.White);
            _wishes.Multimesh.SetInstanceTransform(i, new Transform3D(Basis.Identity.Scaled(Vector3.One * (1f + urgent)), new Vector3(c[i].Pos.X, 2.6f, c[i].Pos.Y)));
            _wishes.Multimesh.SetInstanceColor(i, FlavorColor(c[i].Wants));
        }
        _customers.Multimesh.VisibleInstanceCount = c.Count;
        _wishes.Multimesh.VisibleInstanceCount = c.Count;

        var k = sim.Canisters;
        int kn = Mathf.Min(k.Count, _canisters.Multimesh.InstanceCount);
        for (int i = 0; i < kn; i++)
        {
            var basis = new Basis(Vector3.Up, _time * 1.5f + i);
            _canisters.Multimesh.SetInstanceTransform(i, new Transform3D(basis, new Vector3(k[i].X, 0.6f + 0.15f * Mathf.Sin(_time * 3f + i), k[i].Y)));
            _canisters.Multimesh.SetInstanceColor(i, new Color(0.9f, 0.15f, 0.1f));
        }
        _canisters.Multimesh.VisibleInstanceCount = kn;

        var s = sim.Shots;
        int sn = Mathf.Min(s.Count, _shots.Multimesh.InstanceCount);
        for (int i = 0; i < sn; i++)
        {
            _shots.Multimesh.SetInstanceTransform(i, new Transform3D(Basis.Identity, new Vector3(s[i].Pos.X, 1.6f, s[i].Pos.Y)));
            _shots.Multimesh.SetInstanceColor(i, FlavorColor(s[i].Flavor));
        }
        _shots.Multimesh.VisibleInstanceCount = sn;

        var o = sim.Slicks;
        int on = Mathf.Min(o.Count, _slicks.Multimesh.InstanceCount);
        for (int i = 0; i < on; i++)
        {
            float fade = Mathf.Clamp(o[i].Life / 2f, 0.3f, 1f);
            _slicks.Multimesh.SetInstanceTransform(i, new Transform3D(Basis.Identity.Scaled(new Vector3(DuelSimulation.OilRadius, 1f, DuelSimulation.OilRadius)), new Vector3(o[i].Pos.X, 0.03f, o[i].Pos.Y)));
            _slicks.Multimesh.SetInstanceColor(i, new Color(0.12f, 0.1f, 0.08f) * new Color(1, 1, 1, fade) + new Color(0.1f * (o[i].Team == 0 ? 1 : 0), 0f, 0.1f * o[i].Team, 0f));
        }
        _slicks.Multimesh.VisibleInstanceCount = on;

        var sp = sim.SpecialShots;
        int spn = Mathf.Min(sp.Count, _specials.Multimesh.InstanceCount);
        for (int i = 0; i < spn; i++)
        {
            var (r, col) = sp[i].Kind switch
            {
                VehicleSpecialWeapon.Press => (1.6f, new Color(0.45f, 0.5f, 0.4f)),
                VehicleSpecialWeapon.HayBale => (1.5f, new Color(0.9f, 0.78f, 0.35f)),
                VehicleSpecialWeapon.FamilyPizza => (1.1f, new Color(0.95f, 0.55f, 0.2f)),
                _ => (1.3f, new Color(0.75f, 0.92f, 1f)),
            };
            var basis = new Basis(Vector3.Right, _time * 8f).Scaled(Vector3.One * r);
            _specials.Multimesh.SetInstanceTransform(i, new Transform3D(basis, new Vector3(sp[i].Pos.X, r, sp[i].Pos.Y)));
            _specials.Multimesh.SetInstanceColor(i, col);
        }
        _specials.Multimesh.VisibleInstanceCount = spn;

        var mk = sim.Marks;
        int mkn = Mathf.Min(mk.Count, _marks.Multimesh.InstanceCount);
        for (int i = 0; i < mkn; i++)
        {
            var m = mk[i];
            var (size, col) = m.Kind switch
            {
                VehicleSpecialWeapon.Cones => (new Vector3(0.6f, 1.1f, 0.6f), new Color(1f, 0.45f, 0.1f)),
                VehicleSpecialWeapon.Bouquet => (new Vector3(DuelSimulation.BouquetRadius, 0.15f, DuelSimulation.BouquetRadius), new Color(1f, 0.8f, 0.9f)),
                VehicleSpecialWeapon.Foam => (new Vector3(DuelSimulation.FoamRange * 0.5f, 0.3f, DuelSimulation.FoamRange * 0.5f), new Color(0.95f, 0.98f, 1f)),
                _ => (new Vector3(DuelSimulation.IceBallBlast, 0.4f, DuelSimulation.IceBallBlast), new Color(0.7f, 0.9f, 1f)),
            };
            _marks.Multimesh.SetInstanceTransform(i, new Transform3D(Basis.Identity.Scaled(size), new Vector3(m.Pos.X, size.Y * 0.5f, m.Pos.Y)));
            _marks.Multimesh.SetInstanceColor(i, col);
        }
        _marks.Multimesh.VisibleInstanceCount = mkn;

        _zone.Visible = sim.ZoneOpen;
        if (sim.ZoneOpen)
        {
            _zone.Position = new Vector3(sim.ZonePos.X, 0.1f, sim.ZonePos.Y);
            _zone.Scale = Vector3.One * (1f + 0.03f * Mathf.Sin(_time * 6f));
            _zoneLabel.Text = zoneText;
        }
    }
}
