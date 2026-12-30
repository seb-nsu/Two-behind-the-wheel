using System;
using System.Collections.Generic;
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
    private static readonly Color GnomeRed = new(0.62f, 0.55f, 0.45f); // Gartenzwerg-Mob (Platzhalter: sandfarbene Kapseln, Mütze zeigt die Sorte)
    private static readonly Color CapGrey = new(0.5f, 0.5f, 0.52f);

    /// <summary>
    /// Farbe einer Eissorte (Mütze, Softeis, Bestellung). Beim Müllwagen sind es die Tonnen: Erdbeere wird zur gelben
    /// Tonne, Pistazie zum Glas (grün), Blaubeere zum Papier (blau).
    /// </summary>
    private static readonly Color PizzaGold = new(0.98f, 0.72f, 0.3f);
    private static readonly Color WaterBlue = new(0.55f, 0.8f, 1f);
    private static readonly Color FlameA = new(1f, 0.45f, 0.08f);
    private static readonly Color FlameB = new(1f, 0.82f, 0.2f);

    public static Color FlavorColor(IceFlavor f) => f switch
    {
        // Pizza-Roller: der Hauptschuss sind Peperoni-Scheiben.
        _ when ZweiAmSteuer.Net.NetSession.Vehicle == ZweiAmSteuer.Core.Vehicle.VehicleKind.PizzaScooter => new Color(0.78f, 0.16f, 0.12f),
        IceFlavor.Strawberry when ZweiAmSteuer.Net.NetSession.Vehicle == ZweiAmSteuer.Core.Vehicle.VehicleKind.GarbageTruck => new Color(1f, 0.85f, 0.15f),
        // Limousine: Reis ist weiß, Rosen rot, Konfetti bleibt blau.
        IceFlavor.Pistachio when ZweiAmSteuer.Net.NetSession.Vehicle == ZweiAmSteuer.Core.Vehicle.VehicleKind.WeddingLimo => new Color(1f, 0.98f, 0.9f),
        IceFlavor.Strawberry => new Color(1f, 0.3f, 0.45f),
        IceFlavor.Pistachio => new Color(0.45f, 0.85f, 0.3f),
        IceFlavor.Blueberry => new Color(0.3f, 0.45f, 1f),
        _ => new Color(1f, 0.95f, 0.88f),
    };
    /// <summary>
    /// Sorten haben eine Form (Mütze, Softeis, Kundenblase, Klappe): beim Eiswagen, Müllwagen (Tonnen) und der
    /// Limousine (Gaben). Pizza, Traktor, Feuerwehr und Fahrschule schießen ohne Sorte.
    /// </summary>
    public static bool FlavorShapes => ZweiAmSteuer.Net.NetSession.Vehicle is ZweiAmSteuer.Core.Vehicle.VehicleKind.IceCreamTruck
        or ZweiAmSteuer.Core.Vehicle.VehicleKind.GarbageTruck or ZweiAmSteuer.Core.Vehicle.VehicleKind.WeddingLimo;

    /// <summary>Pixel-Symbol der Sortenform (weiß, wird eingefärbt): Erdbeere Dreieck, Pistazie Quadrat, Blaubeere Kreis.</summary>
    public static string FlavorIcon(IceFlavor f) => f switch
    {
        IceFlavor.Strawberry => "shape_tri",
        IceFlavor.Pistachio => "shape_square",
        _ => "shape_circle",
    };

    internal static readonly Color EliteViolet = new(0.55f, 0.2f, 0.8f);
    private static readonly Color GullWhite = new(0.95f, 0.95f, 0.92f);
    /// <summary>
    /// Mutanten-Möwe (Testrunde 07.12.2026: „müsste klar als Feind erkennbar sein“): rot getönt statt strandweiß,
    /// größer, mit rotem Zielkreis am Boden, der im Sturzflug aufleuchtet, und einem Kreischen beim Herabstoßen.
    /// </summary>
    private static readonly Color GullMutant = new(1f, 0.42f, 0.36f);
    private static readonly Color GullMark = new(1f, 0.15f, 0.1f, 0.35f);
    private static readonly Color GullMarkDive = new(1f, 0.1f, 0.05f, 0.75f);
    public const float GullScale = 1.35f;
    private const int MaxGullMarks = 64;
    private static readonly Color BeachCrab = new(0.95f, 0.45f, 0.2f);
    private static readonly Color SpitterCream = new(1f, 0.9f, 0.55f);
    private static readonly Color KamikazeRed = new(1f, 0.1f, 0.05f);
    private static readonly Color BucketBlue = new(0.2f, 0.55f, 1f);
    private static readonly Color LifeguardRed = new(1f, 0.25f, 0.2f);
    private static readonly Color MoleBrown = new(0.35f, 0.25f, 0.2f);
    private static readonly Color DirtBrown = new(0.5f, 0.36f, 0.2f);
    private static readonly Color InspectorOrange = new(1f, 0.45f, 0.05f); // Ordnungsamt-Inspektor
    private static readonly Color SlowedBlue = new(0.65f, 0.85f, 1f);
    private static readonly Color FrozenIce = new(0.75f, 0.97f, 1f);
    private static readonly Color StunnedYellow = new(1f, 0.92f, 0.35f);
    private static readonly Color OilBrown = new(0.22f, 0.16f, 0.05f);
    private static readonly Color StinkGreen = new(0.55f, 0.7f, 0.15f, 0.45f);
    private static readonly Color SunscreenCream = new(1f, 0.97f, 0.85f);
    private static readonly Color JellyBlue = new(0.45f, 0.78f, 0.95f, 0.7f);
    private static readonly Color AcidYellow = new(0.8f, 0.9f, 0.1f, 0.5f);
    private static readonly Color SprayBlue = new(0.7f, 0.9f, 1f, 0.45f);
    private static readonly Color BaitSilver = new(0.75f, 0.8f, 0.85f, 0.75f);
    private static readonly Color OctopusViolet = new(0.45f, 0.2f, 0.62f);
    private static readonly Color UmbrellaRed = new(0.95f, 0.35f, 0.35f);
    private static readonly Color FireOrange = new(1f, 0.45f, 0.05f);
    private static readonly Color[] SprinkleColors =
    {
        new(1f, 0.3f, 0.5f), new(0.3f, 0.8f, 1f), new(1f, 0.9f, 0.2f), new(0.5f, 1f, 0.4f),
    };

    private MultiMesh _enemies = null!;
    private readonly EnemyModels _models = new();
    /// <summary>Geladene Blockbench-Gegnermodelle (Smoke-Test).</summary>
    public int EnemyModelsLoaded => _models.Loaded;
    private MultiMesh _caps = null!;
    // Mützen je Sorte mit eigener Form (Lesbarkeit 11.12.2026, auch bei Farbsehschwäche): Erdbeere Spitzmütze (_caps),
    // Pistazie Würfel, Blaubeere Kugel; graue Mützen (keine Lieblingssorte) liegen flach wie eine Schiebermütze.
    private MultiMesh _capBox = null!, _capBall = null!, _capFlat = null!;
    // Softeis-Kugeln in derselben Form wie die Mütze ihrer Sorte.
    private MultiMesh _shotBox = null!, _shotCone = null!;
    private readonly Node3D[] _customers = new Node3D[CustomerField.Capacity];
    private MultiMesh _projectiles = null!;
    private MultiMesh _drops = null!;
    private MultiMesh _gullMarks = null!;
    private HashSet<ushort> _gullsDiving = new(), _gullsDivingNext = new();
    /// <summary>Möwen, die in diesem Bild zum Sturzflug ansetzen (Main spielt dazu das Kreischen).</summary>
    public int GullDivesThisFrame { get; private set; }
    private MultiMesh _hazards = null!;
    private readonly MeshInstance3D[] _wheels = new MeshInstance3D[6];
    private float _time;
    /// <summary>Bewegungsprüfer (Testskripte): jede gezeichnete Lage mit Höhe der Unterkante und Boss-Knoten. Im Spiel leer.</summary>
    internal Action<Enemy, Transform3D, float, Node3D?>? Trace { get; set; }

    // Gerammte Gegner fliegen im Bogen weg, statt zu verschwinden (nur Optik, auf Host und Gast gleich).
    private const int MaxFlyers = 96;
    private const float FlyRange = 4.8f;      // so nah am Fahrzeug gilt ein verschwundener Gegner als gerammt
    private const float FlyMinSpeed = 4f;     // wie in CombatWorld.Ram
    private struct Flyer { public Vector3 Pos, Vel, Axis; public float Angle, Spin, Life, ModelScale; public Basis Facing; public MultiMesh? Model; public Look Look; }
    /// <summary>Letztes Aussehen eines Gegners: Damit fliegt nach dem Rammen dasselbe Modell samt Mütze weg.</summary>
    private struct Look
    {
        public Vector3 Pos;          // Körpermitte
        public Basis Body;           // Haltung samt Skalierung und Stauchung
        public float Scale, Squash;
        public EnemyArchetype Type;
        public Color Color, Accent, Tint;
        public bool Elite, Bucket, Cap;
        public IceFlavor Flavor;
        public bool HasModel;        // sonst Kapsel
    }
    private readonly List<Flyer> _flyers = new(MaxFlyers);
    private MultiMesh _flying = null!;
    private Dictionary<ushort, Look> _seen = new(), _seenNext = new();
    private int _capCount, _capBoxCount, _capBallCount, _capFlatCount;

    // Treffer-Gefühl: Abschüsse platzen in Splitter in Körper- und Mützenfarbe, statt einfach zu verschwinden.
    private const int MaxShards = 480;
    private const float PopRange = 45f;       // weiter weg verschwindet ein Gegner (z. B. Neuverteilung), ohne zu platzen
    private struct Shard { public Vector3 Pos, Vel, Axis; public float Life, MaxLife, Scale, Spin; public Color Color; }
    private readonly List<Shard> _shards = new(MaxShards);
    private MultiMesh _shardMesh = null!;

    /// <summary>Gegner, die in diesem Bild geplatzt sind (Schuss, Explosion, Haken). Für Ton, Rütteln und Kamera.</summary>
    public int PopsThisFrame { get; private set; }
    /// <summary>Gegner, die in diesem Bild weggerammt wurden.</summary>
    public int RamFlyersThisFrame { get; private set; }
    /// <summary>Bosse, die in diesem Bild besiegt wurden.</summary>
    public int BossPopsThisFrame { get; private set; }
    /// <summary>Zähe Gegner (Elite, Inspektor), die in diesem Bild besiegt wurden (für den Hit-Stop).</summary>
    public int ElitePopsThisFrame { get; private set; }
    /// <summary>Gesamtzahl geplatzter Gegner (Smoke-Test).</summary>
    public int TotalPops { get; private set; }
    private Vector3 _lastVehiclePos;
    private bool _hasLastVehicle;
    private readonly RandomNumberGenerator _rng = new() { Seed = 7 };

    // Boss Riesen-Strandkorb-Krabbe: eigene Nodes (höchstens zwei gleichzeitig).
    private readonly Dictionary<ushort, Node3D> _bosses = new();
    private readonly HashSet<ushort> _bossSeen = new();
    private static readonly Color Wicker = new(0.82f, 0.68f, 0.42f);
    private static readonly Color Canopy = new(0.2f, 0.55f, 0.85f);
    private static readonly Color CrabRed = new(0.85f, 0.25f, 0.15f);

    public override void _Ready()
    {
        // Wenige Segmente: 300 Zwerge à Standard-Kapsel (64 Segmente) wären über 1 Mio. Dreiecke (Codex-Prüfung T3).
        _enemies = AddMulti("Gegner", new CapsuleMesh { Radius = 0.45f, Height = 1.5f, RadialSegments = 12, Rings = 2 }, EnemyField.Capacity);
        _models.Load(this, EnemyField.Capacity + MaxFlyers);
        _caps = AddMulti("Muetzen", new CylinderMesh { TopRadius = 0f, BottomRadius = 0.42f, Height = 0.7f, RadialSegments = 8, Rings = 1 }, EnemyField.Capacity + MaxFlyers);
        _capBox = AddMulti("Muetzen_Wuerfel", new BoxMesh { Size = new Vector3(0.62f, 0.62f, 0.62f) }, EnemyField.Capacity + MaxFlyers);
        _capBall = AddMulti("Muetzen_Kugel", new SphereMesh { Radius = 0.38f, Height = 0.76f, RadialSegments = 8, Rings = 4 }, EnemyField.Capacity + MaxFlyers);
        _capFlat = AddMulti("Muetzen_flach", new CylinderMesh { TopRadius = 0.38f, BottomRadius = 0.46f, Height = 0.22f, RadialSegments = 8, Rings = 1 }, EnemyField.Capacity + MaxFlyers);
        for (int k = 0; k < _customers.Length; k++)
        {
            var c = new Node3D { Name = $"Kunde{k}", Visible = false };
            var person = new MeshInstance3D { Name = "Person", Mesh = PersonFigure.Get(k) };
            c.AddChild(person);
            // Feuerwehr: statt Kunden brennende Gartenlauben (Holzhütte mit Dach, die Kugel wird zur Flamme).
            var shed = new Node3D { Name = "Laube", Visible = false };
            shed.AddChild(Greybox.Box(new Vector3(2.4f, 1.9f, 2.2f), new Color(0.55f, 0.38f, 0.22f), new Vector3(0f, 0.95f, 0f)));
            var roof = Greybox.Box(new Vector3(2.8f, 0.25f, 2.6f), new Color(0.35f, 0.22f, 0.15f), new Vector3(0f, 2.05f, 0f));
            shed.AddChild(roof);
            c.AddChild(shed);
            var cone = Greybox.Cylinder(0.5f, 0.9f, Colors.White, new Vector3(0f, 2.9f, 0f), topRadius: 0f);
            cone.RotationDegrees = new Vector3(180f, 0f, 0f); // Waffel steht auf der Spitze
            cone.Name = "Waffel";
            c.AddChild(cone);
            var scoop = new MeshInstance3D { Name = "Kugel", Mesh = new SphereMesh { Radius = 0.5f, Height = 1f, RadialSegments = 12, Rings = 6 }, Position = new Vector3(0f, 3.5f, 0f) };
            c.AddChild(scoop);
            // Bestellblase (Lesbarkeit 11.12.2026): Form und Farbe der Wunschsorte, gleich wie über der Klappe des Wagens.
            c.AddChild(new Sprite3D
            {
                Name = "Blase", Texture = ZweiAmSteuer.UI.PixelIcons.Get("shape_circle"), PixelSize = 0.13f, Visible = false,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
                NoDepthTest = true, RenderPriority = 2, Shaded = false, Position = new Vector3(0f, 5.4f, 0f),
            });
            var bar = Greybox.Box(new Vector3(1.6f, 0.15f, 0.15f), new Color(0.3f, 0.9f, 0.3f), new Vector3(0f, 4.3f, 0f));
            bar.Name = "Geduld";
            c.AddChild(bar);
            // Hat die Bimmel gehört: Noten über dem Kopf (Bimmel-Kunde, gibt Extra-Trinkgeld).
            c.AddChild(new Label3D
            {
                Name = "Noten", Text = "♪♫", FontSize = 72, PixelSize = 0.02f, OutlineSize = 12, Visible = false,
                Modulate = new Color(1f, 0.92f, 0.45f), Position = new Vector3(0f, 5.1f, 0f), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            });
            // VIP-Kunde (Schichtereignis): goldenes Schild mit den offenen Gängen.
            c.AddChild(new Label3D
            {
                Name = "Vip", Text = "VIP", FontSize = 48, PixelSize = 0.014f, OutlineSize = 10, Visible = false,
                Modulate = new Color(1f, 0.82f, 0.2f), Position = new Vector3(0f, 6.6f, 0f), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                NoDepthTest = true, RenderPriority = 3,
            });
            AddChild(c);
            _customers[k] = c;
        }
        _projectiles = AddMulti("Projektile", new SphereMesh { Radius = 0.3f, Height = 0.6f, RadialSegments = 8, Rings = 4 }, ProjectilePool.Capacity);
        _shotBox = AddMulti("Softeis_Wuerfel", new BoxMesh { Size = new Vector3(0.5f, 0.5f, 0.5f) }, ProjectilePool.Capacity);
        _shotCone = AddMulti("Softeis_Spitze", new CylinderMesh { TopRadius = 0f, BottomRadius = 0.34f, Height = 0.7f, RadialSegments = 8, Rings = 1 }, ProjectilePool.Capacity);
        _flying = AddMulti("Weggeflogen", new CapsuleMesh { Radius = 0.45f, Height = 1.5f, RadialSegments = 12, Rings = 2 }, MaxFlyers);
        _hazards = AddMulti("Bodenflaechen", new CylinderMesh { TopRadius = 1f, BottomRadius = 1f, Height = 0.04f, RadialSegments = 12, Rings = 1 }, HazardField.Capacity);
        _shardMesh = AddMulti("Splitter", new BoxMesh { Size = new Vector3(0.28f, 0.28f, 0.28f) }, MaxShards);
        _drops = AddMulti("Drops", new BoxMesh { Size = new Vector3(0.5f, 0.5f, 0.5f) }, DropField.Capacity);
        _gullMarks = AddMulti("Moewen_Zielkreise", new CylinderMesh { TopRadius = 1f, BottomRadius = 1f, Height = 0.03f, RadialSegments = 16, Rings = 1 }, MaxGullMarks);
        for (int k = 0; k < _wheels.Length; k++)
        {
            _wheels[k] = Greybox.Cylinder(0.85f, 0.18f, new Color(0.85f, 0.6f, 0.25f));
            AddChild(_wheels[k]);
        }
    }

    private void ShowBoss(in Enemy e)
    {
        _bossSeen.Add(e.Id);
        if (!_bosses.TryGetValue(e.Id, out var node))
        {
            node = new Node3D { Name = $"Krabbe{e.Id}" };
            // Strandkorb als Panzer, Markise oben, rote Krabbenbeine, leuchtende Schwachstelle hinten.
            node.AddChild(Greybox.Box(new Vector3(4.6f, 2.2f, 3.8f), Wicker, new Vector3(0, 1.4f, 0)));
            node.AddChild(Greybox.Box(new Vector3(4.8f, 0.3f, 2.4f), Canopy, new Vector3(0, 2.7f, -0.4f)));
            node.AddChild(Greybox.Box(new Vector3(1.4f, 0.6f, 1.8f), CrabRed, new Vector3(-3.0f, 0.6f, -1.6f)));
            node.AddChild(Greybox.Box(new Vector3(1.4f, 0.6f, 1.8f), CrabRed, new Vector3(3.0f, 0.6f, -1.6f)));
            for (int k = 0; k < 3; k++)
            {
                node.AddChild(Greybox.Box(new Vector3(0.3f, 0.3f, 1.6f), CrabRed, new Vector3(-2.6f, 0.4f, k * 1.1f - 0.4f)));
                node.AddChild(Greybox.Box(new Vector3(0.3f, 0.3f, 1.6f), CrabRed, new Vector3(2.6f, 0.4f, k * 1.1f - 0.4f)));
            }
            var weak = Greybox.Box(new Vector3(2.4f, 1.4f, 0.3f), new Color(1f, 0.2f, 0.5f), new Vector3(0, 1.3f, 2.0f));
            weak.MaterialOverride = Greybox.Mat(new Color(1f, 0.2f, 0.5f), unshaded: true);
            node.AddChild(weak);
            AddChild(node);
            _bosses[e.Id] = node;
        }
        bool flipped = e.FlipTimer > 0f;
        // Vorn = -Z wie beim Fahrzeug; Heading ist um Y gedreht.
        var basis = new Basis(Vector3.Up, e.Heading);
        if (flipped) basis = basis * new Basis(Vector3.Forward, Mathf.Pi);
        float flash = Flashing(e.HitFlash) ? 1.06f : 1f;
        node.Transform = new Transform3D(basis.Scaled(Vector3.One * flash), new Vector3(e.Pos.X, flipped ? 3.0f : 0f, e.Pos.Y));
        ShowWeakSpot(e, 0f);
    }

    private static Color StatusTint(in Enemy e, Color c)
    {
        if (e.SlowTimer > 0f) c = c.Lerp(SlowedBlue, 0.6f);
        if (e.StunTimer > 0f) c = c.Lerp(StunnedYellow, 0.6f);
        if (e.FrozenTimer > 0f) c = FrozenIce;
        if (Flashing(e.HitFlash)) c = new Color(2f, 2f, 2f); // Modell: Textur kurz überstrahlen
        return c;
    }

    /// <summary>
    /// Getaktetes Aufblitzen (Prüfbericht 09.12.2026): von den 6 Ticks eines Treffers sind 2 hell, 2 normal, 2 hell,
    /// statt 6 Ticks durchgehend weiß. So liest sich ein Treffer als Blitz und nicht als Farbwechsel.
    /// </summary>
    internal static bool Flashing(float hitFlash)
    {
        if (hitFlash <= 0f) return false;
        int ticksLeft = Mathf.CeilToInt(hitFlash * 60f - 0.01f);
        return (ticksLeft - 1) / 2 % 2 == 0;
    }

    // Vorwarnung (Prüfbericht 09.12.2026): Seit wann steht ein Gegner im Anlauf? Wird hier gemessen statt übertragen,
    // damit Host und Gast dieselbe Ansage zeigen, ohne dass das Netzprotokoll den Angriffs-Timer kennen muss.
    private readonly Dictionary<ushort, float> _windUpSince = new();

    /// <summary>Sekunden seit Beginn des Anlaufs, oder -1, wenn der Gegner nicht im Anlauf ist.</summary>
    private float WindUpAge(in Enemy e)
    {
        if (e.State != EnemyState.WindUp)
        {
            _windUpSince.Remove(e.Id);
            return -1f;
        }
        if (!_windUpSince.TryGetValue(e.Id, out float since))
        {
            if (_windUpSince.Count > 512) _windUpSince.Clear(); // Reste besiegter Gegner
            _windUpSince[e.Id] = since = _time;
        }
        return _time - since;
    }

    /// <summary>Im Ansage-Teil des Anlaufs (vor Sturzflug, Satz oder Spucken)?</summary>
    private bool Warning(in Enemy e, float warnSeconds)
    {
        float age = WindUpAge(e);
        return age >= 0f && age < warnSeconds;
    }

    /// <summary>Haltung der Blockbench-Modelle je Typ und Zustand (Flughöhe, Anlauf, umgedreht, Erdhügel).</summary>
    private void ModelPose(in Enemy e, float s, float heading, bool held, ref Basis basis, ref Vector3 pos, ref Color tint)
    {
        var face = new Basis(Vector3.Up, heading);
        switch (e.Type)
        {
            case EnemyArchetype.Gull:
            {
                bool warn = Warning(e, EnemyField.GullWarnSeconds);
                bool diving = e.State == EnemyState.WindUp && !warn;
                // Ansage: steht in der Luft, schlägt hektisch mit den Flügeln und blinkt rot, dann stößt sie herab.
                float flap = held ? 0f : Mathf.Sin(_time * (warn ? 30f : 14f) + e.Id) * (warn ? 0.6f : 0.35f);
                s *= GullScale * (warn ? 1.15f : 1f);
                tint = (diving || warn) && Mathf.Sin(_time * 24f) > 0f ? new Color(1f, 0.2f, 0.15f) : GullMutant;
                basis = face * new Basis(Vector3.Right, diving ? -0.6f : 0f) * new Basis(Vector3.Forward, flap * 0.3f) * Basis.Identity.Scaled(Vector3.One * s);
                pos = new Vector3(e.Pos.X, diving ? 1.2f : 4.5f + 0.3f * Mathf.Sin(_time * 2f + e.Id), e.Pos.Y);
                if (e.State == EnemyState.Dazed)
                {
                    // Am Fischköder gelandet: pickt am Boden und kann gerammt werden.
                    basis = face * new Basis(Vector3.Right, -0.4f - 0.3f * Mathf.Abs(Mathf.Sin(_time * 9f + e.Id))) * Basis.Identity.Scaled(Vector3.One * s);
                    pos = new Vector3(e.Pos.X, 0.3f, e.Pos.Y);
                }
                break;
            }
            case EnemyArchetype.Crab:
                basis = face * Basis.Identity.Scaled(Vector3.One * s / 1.6f);
                if (e.FlipTimer > 0f)
                {
                    basis = new Basis(Vector3.Forward, Mathf.Pi) * basis;
                    pos.Y = 0.8f;
                }
                break;
            case EnemyArchetype.Kamikaze:
                basis = basis * new Basis(Vector3.Right, -0.35f);
                if (Mathf.Sin(_time * 30f + e.Id) > 0f) tint = new Color(1f, 0.55f, 0.45f);
                break;
            case EnemyArchetype.Lifeguard:
                basis = face * Basis.Identity.Scaled(Vector3.One * s / 1.4f);
                if (e.State == EnemyState.WindUp)
                {
                    pos += new Vector3(Mathf.Sin(_time * 60f) * 0.08f, 0f, 0f);
                    tint = new Color(1f, 0.95f, 0.5f);
                }
                else if (e.State == EnemyState.Attack) basis = face * new Basis(Vector3.Right, -0.6f) * Basis.Identity.Scaled(Vector3.One * s / 1.4f);
                else if (e.State == EnemyState.Dazed) basis = face * new Basis(Vector3.Forward, Mathf.Sin(_time * 6f) * 0.4f) * Basis.Identity.Scaled(Vector3.One * s / 1.4f);
                break;
            case EnemyArchetype.Jelly:
            {
                // Liegt flach und hoppelt nicht; der Schirm pulsiert langsam wie eine Qualle im Wasser.
                float pulse = held ? 1f : 1f + 0.08f * Mathf.Sin(_time * 3f + e.Id);
                basis = face * Basis.Identity.Scaled(new Vector3(s / 2f * pulse, s / 2f * (2f - pulse), s / 2f * pulse));
                pos = new Vector3(e.Pos.X, 0.02f, e.Pos.Y);
                break;
            }
            case EnemyArchetype.Octopus:
                OctopusPose(e, s, ref basis, ref pos, ref tint);
                break;
            case EnemyArchetype.Spitter:
                SpitterPose(e, ref basis, ref tint);
                break;
            case EnemyArchetype.Mole when e.Hidden:
            {
                bool rising = e.State == EnemyState.WindUp;
                basis = Basis.Identity.Scaled(Vector3.One * (rising ? 1.3f : 1f));
                pos = new Vector3(e.Pos.X + (rising ? Mathf.Sin(_time * 50f) * 0.06f : 0f), 0f, e.Pos.Y);
                break;
            }
        }
    }

    /// <summary>
    /// Klammer-Krake: am Wagen sitzt sie auf der Karosserie (Höhe des Aufbaus) und schaut nach außen, wackelt beim
    /// Saugen; abgeschüttelt dreht sie sich benommen.
    /// </summary>
    private void OctopusPose(in Enemy e, float s, ref Basis basis, ref Vector3 pos, ref Color tint)
    {
        var scale = Basis.Identity.Scaled(Vector3.One * s);
        if (e.Clinging)
        {
            Vector3 out3 = new Vector3(e.Pos.X, 0f, e.Pos.Y) - (_lastVehiclePos with { Y = 0f });
            float outward = out3.LengthSquared() > 1e-4f ? Mathf.Atan2(-out3.X, -out3.Z) : 0f;
            float squeeze = 1f + 0.12f * Mathf.Sin(_time * 9f + e.Id);
            // Kopf nach außen gekippt, als klebe sie seitlich am Wagen.
            basis = new Basis(Vector3.Up, outward + Mathf.Pi) * new Basis(Vector3.Right, -1.1f)
                * Basis.Identity.Scaled(new Vector3(s * squeeze, s / squeeze, s * squeeze));
            pos = new Vector3(e.Pos.X, 1.3f, e.Pos.Y);
            tint = tint.Lerp(new Color(1f, 0.7f, 1f), 0.3f);
        }
        else if (e.State == EnemyState.Dazed)
        {
            basis = new Basis(Vector3.Up, _time * 8f + e.Id) * scale;
        }
        else if (Warning(e, EnemyField.OctopusWarnSeconds))
        {
            // Ansage: duckt sich flach und breit, zittert und färbt sich heller, dann der Satz.
            float shake = Mathf.Sin(_time * 55f + e.Id) * 0.05f;
            basis = basis * Basis.Identity.Scaled(new Vector3(1.3f, 0.6f, 1.3f));
            pos += new Vector3(shake, 0f, 0f);
            tint = tint.Lerp(new Color(1f, 0.6f, 0.9f), 0.5f);
        }
    }

    /// <summary>Spucker: bläht sich vor dem Schuss auf (Backen voll Creme), wird heller und zittert.</summary>
    private void SpitterPose(in Enemy e, ref Basis basis, ref Color tint)
    {
        float age = WindUpAge(e);
        if (age < 0f) return;
        float k = Mathf.Clamp(age / EnemyField.SpitWarnSeconds, 0f, 1f);
        basis = basis * Basis.Identity.Scaled(new Vector3(1f + 0.35f * k, 1f + 0.12f * k, 1f + 0.35f * k));
        tint = tint.Lerp(new Color(1.4f, 1.4f, 1.3f), 0.5f * k);
    }

    /// <summary>
    /// Roter Zielkreis unter jeder fliegenden Möwe: zeigt, dass sie zum Schwarm der Gegner gehört und wo sie landet.
    /// Im Sturzflug wird er größer und kräftiger; der Beginn eines Sturzflugs zählt für das Kreischen.
    /// </summary>
    private void RenderGullMarks(System.ReadOnlySpan<Enemy> enemies)
    {
        int n = 0;
        int dives = 0;
        _gullsDivingNext.Clear();
        for (int i = 0; i < enemies.Length && n < MaxGullMarks; i++)
        {
            ref readonly var e = ref enemies[i];
            if (e.Type != EnemyArchetype.Gull || e.State == EnemyState.Dazed) continue;
            bool diving = e.State == EnemyState.WindUp;
            if (diving)
            {
                _gullsDivingNext.Add(e.Id);
                if (!_gullsDiving.Contains(e.Id)) dives++;
            }
            float r = diving ? 1.5f + 0.2f * Mathf.Sin(_time * 20f) : 0.9f + 0.08f * Mathf.Sin(_time * 4f + e.Id);
            _gullMarks.SetInstanceTransform(n, new Transform3D(Basis.Identity.Scaled(new Vector3(r, 1f, r)), new Vector3(e.Pos.X, 0.06f, e.Pos.Y)));
            _gullMarks.SetInstanceColor(n++, diving ? GullMarkDive : GullMark);
        }
        _gullMarks.VisibleInstanceCount = n;
        (_gullsDiving, _gullsDivingNext) = (_gullsDivingNext, _gullsDiving);
        GullDivesThisFrame = dives;
    }

    /// <summary>Form und Farbe der C-08-Gegner aus der gemeinsamen Kapsel (Greybox).</summary>
    private void EnemyLook(in Enemy e, float s, float phase, bool held, ref Basis basis, ref Vector3 pos, ref Color color)
    {
        var face = new Basis(Vector3.Up, e.Heading);
        switch (e.Type)
        {
            case EnemyArchetype.Gull:
            {
                // Flach und hoch oben; im Sturzflug tief und nach vorn geneigt. Flügelschlag über die Breite.
                bool diving = e.State == EnemyState.WindUp;
                float flap = held ? 1f : 1f + 0.35f * Mathf.Sin(_time * 14f + e.Id);
                basis = face * new Basis(Vector3.Right, diving ? -0.6f : 0f) * Basis.Identity.Scaled(new Vector3(1.4f * flap * s, 0.4f * s, 1.1f * s));
                pos = new Vector3(e.Pos.X, e.State == EnemyState.Dazed ? 0.4f : diving ? 1.2f : 4.5f + 0.3f * Mathf.Sin(_time * 2f + e.Id), e.Pos.Y);
                color = GullMutant;
                break;
            }
            case EnemyArchetype.Crab:
            {
                bool flipped = e.FlipTimer > 0f;
                var b = face * Basis.Identity.Scaled(new Vector3(1.8f * s, 0.5f * s, 1.1f * s));
                if (flipped) b = new Basis(Vector3.Forward, Mathf.Pi) * b;
                basis = b;
                pos = new Vector3(e.Pos.X, flipped ? 0.6f : 0.35f * s + Mathf.Abs(Mathf.Sin(phase)) * 0.05f, e.Pos.Y);
                color = BeachCrab;
                break;
            }
            case EnemyArchetype.Spitter:
                basis = basis * Basis.Identity.Scaled(new Vector3(0.9f, 1.35f, 0.9f));
                pos.Y *= 1.35f;
                color = SpitterCream;
                SpitterPose(e, ref basis, ref color);
                break;
            case EnemyArchetype.Kamikaze:
            {
                // Rennt vorgebeugt und blinkt wie eine Zündschnur.
                basis = basis * new Basis(Vector3.Right, -0.35f);
                bool blink = Mathf.Sin(_time * 30f + e.Id) > 0f;
                color = blink ? KamikazeRed : new Color(1f, 0.85f, 0.3f);
                break;
            }
            case EnemyArchetype.Lifeguard:
            {
                switch (e.State)
                {
                    case EnemyState.WindUp: // Anlauf: zittert und duckt sich
                        basis = face * Basis.Identity.Scaled(new Vector3(s * 1.1f, s * 0.85f, s * 1.1f));
                        pos += new Vector3(Mathf.Sin(_time * 60f) * 0.08f, -0.1f, 0f);
                        color = new Color(1f, 0.9f, 0.2f);
                        break;
                    case EnemyState.Attack: // Sprint: weit vorgebeugt
                        basis = face * new Basis(Vector3.Right, -0.8f) * Basis.Identity.Scaled(Vector3.One * s);
                        color = LifeguardRed;
                        break;
                    case EnemyState.Dazed: // benommen: torkelt
                        basis = face * new Basis(Vector3.Forward, Mathf.Sin(_time * 6f) * 0.4f) * Basis.Identity.Scaled(Vector3.One * s);
                        color = LifeguardRed.Lerp(StunnedYellow, 0.5f);
                        break;
                    default:
                        color = LifeguardRed;
                        break;
                }
                break;
            }
            case EnemyArchetype.Jelly:
            {
                float pulse = held ? 1f : 1f + 0.08f * Mathf.Sin(_time * 3f + e.Id);
                basis = Basis.Identity.Scaled(new Vector3(1.9f * pulse * s, 0.25f * s, 1.9f * pulse * s));
                pos = new Vector3(e.Pos.X, 0.1f, e.Pos.Y);
                color = JellyBlue;
                break;
            }
            case EnemyArchetype.Octopus:
            {
                var tint = Colors.White;
                OctopusPose(e, s, ref basis, ref pos, ref tint);
                color = OctopusViolet * tint;
                break;
            }
            case EnemyArchetype.Mole:
            {
                if (e.Hidden)
                {
                    // Erdhügel wandert über den Boden; beim Hochwühlen wird er größer und zittert.
                    bool rising = e.State == EnemyState.WindUp;
                    float grow = rising ? 1.5f : 1f;
                    basis = Basis.Identity.Scaled(new Vector3(1.5f * grow, 0.3f * grow, 1.5f * grow));
                    pos = new Vector3(e.Pos.X + (rising ? Mathf.Sin(_time * 50f) * 0.06f : 0f), 0.12f, e.Pos.Y);
                    color = DirtBrown;
                }
                else
                {
                    basis = basis * Basis.Identity.Scaled(new Vector3(1.1f, 0.8f, 1.1f));
                    pos.Y *= 0.8f;
                    color = MoleBrown;
                }
                break;
            }
        }
    }

    private void LaunchFlyer(in Look look, Vector3 away, Vector3 vehVel)
    {
        if (_flyers.Count >= MaxFlyers) _flyers.RemoveAt(0);
        float speed = vehVel.Length();
        Vector3 side = away.Length() > 0.1f ? away.Normalized() : vehVel.Normalized();
        // Mischung aus Fahrtrichtung und seitlich weg; schwere Gegner fliegen weniger weit.
        Vector3 dir = (vehVel.Normalized() * 0.6f + side * 0.8f).Normalized();
        float weight = 1f / Mathf.Max(1f, look.Scale);
        var vel = dir * speed * (0.9f + _rng.Randf() * 0.4f) * weight;
        vel.Y = (7f + speed * 0.35f + _rng.Randf() * 2f) * weight;
        _flyers.Add(new Flyer
        {
            Pos = look.Pos, Vel = vel, Look = look, Life = 0f,
            // Erst hier zerlegen: Die meisten Gegner fliegen nie, und bei 300 kostet das jedes Bild messbar Zeit.
            Facing = look.Body.Orthonormalized(), ModelScale = look.Body.Scale.X / (1f + look.Squash * 0.6f),
            Model = look.HasModel ? _models.InFlight(look.Type) : null,
            Axis = new Vector3(_rng.Randf() - 0.5f, 0.2f, _rng.Randf() - 0.5f).Normalized(),
            Spin = 10f + _rng.Randf() * 8f,
        });
    }

    private static readonly Vector3 ModelCapOffset = new(0f, 1.8f, 0f);

    /// <summary>Sandeimer oder Mütze auf einen Körper setzen (lebend oder im Flug).</summary>
    private void AddHeadgear(bool bucket, bool cap, IceFlavor flavor, in Transform3D body, Vector3 offset)
    {
        if (bucket)
        {
            // Sandeimer: umgedrehter Kegel als Eimer, deutlich größer als eine Mütze.
            var turned = body.Basis * new Basis(Vector3.Right, Mathf.Pi).Scaled(new Vector3(1.25f, 0.9f, 1.25f));
            Put(_caps, ref _capCount, new Transform3D(turned, body * (offset - new Vector3(0f, 0.05f, 0f))), BucketBlue);
            return;
        }
        if (!cap) return;
        var at = new Transform3D(body.Basis, body * offset);
        switch (flavor)
        {
            case IceFlavor.Strawberry: Put(_caps, ref _capCount, at, FlavorColor(flavor)); break;
            case IceFlavor.Pistachio: Put(_capBox, ref _capBoxCount, at.TranslatedLocal(new Vector3(0f, -0.02f, 0f)), FlavorColor(flavor)); break;
            case IceFlavor.Blueberry: Put(_capBall, ref _capBallCount, at, FlavorColor(flavor)); break;
            default: Put(_capFlat, ref _capFlatCount, at.TranslatedLocal(new Vector3(0f, -0.22f, 0f)), CapGrey); break;
        }
    }

    private static void Put(MultiMesh mm, ref int count, in Transform3D t, Color c)
    {
        if (count >= mm.InstanceCount) return;
        mm.SetInstanceTransform(count, t);
        mm.SetInstanceColor(count++, c);
    }

    private void UpdateFlyers(float dt)
    {
        int n = 0, capsules = 0;
        for (int k = 0; k < _flyers.Count; k++)
        {
            var f = _flyers[k];
            f.Life += dt;
            f.Vel.Y -= 22f * dt;
            f.Pos += f.Vel * dt;
            f.Angle += f.Spin * dt;
            if (f.Pos.Y < 0.4f * f.Look.Scale && f.Vel.Y < 0f) { f.Pos.Y = 0.4f * f.Look.Scale; f.Vel *= 0.35f; f.Vel.Y = -f.Vel.Y * 0.5f; f.Spin *= 0.5f; }
            if (f.Life > 1.6f) continue;
            _flyers[n++] = f;
            float shrink = f.Life > 1.2f ? 1f - (f.Life - 1.2f) / 0.4f : 1f;
            ref readonly var look = ref f.Look;
            shrink = Mathf.Max(0.05f, shrink);
            var spin = new Basis(f.Axis, f.Angle);
            if (f.Model == null)
            {
                _flying.SetInstanceTransform(capsules, new Transform3D(spin.Scaled(Vector3.One * look.Scale * shrink), f.Pos));
                _flying.SetInstanceColor(capsules++, look.Color.Lerp(Colors.White, 0.25f));
                continue;
            }
            // Um die Körpermitte drehen: Der Ursprung der Modelle liegt am Boden.
            var basis = (spin * f.Facing).Scaled(Vector3.One * f.ModelScale * shrink);
            var body = new Transform3D(basis, f.Pos - basis * new Vector3(0f, EnemyModels.BoundsOf(f.Model).GetCenter().Y, 0f));
            _models.Add(f.Model, body, look.Tint);
            AddHeadgear(look.Bucket, look.Cap, look.Flavor, body, ModelCapOffset);
        }
        _flyers.RemoveRange(n, _flyers.Count - n);
        _flying.VisibleInstanceCount = capsules;
    }

    /// <summary>Splitter-Wolke: kurz nach oben und außen, fällt, hüpft einmal und schrumpft weg.</summary>
    private void Burst(Vector3 pos, float scale, Color body, Color accent, int count)
    {
        for (int k = 0; k < count; k++)
        {
            if (_shards.Count >= MaxShards) _shards.RemoveAt(0);
            float a = _rng.Randf() * Mathf.Tau;
            float outward = (3f + _rng.Randf() * 4f) * Mathf.Sqrt(scale);
            _shards.Add(new Shard
            {
                Pos = pos + new Vector3(0f, 0.3f * scale, 0f),
                Vel = new Vector3(Mathf.Cos(a) * outward, 5f + _rng.Randf() * 5f, Mathf.Sin(a) * outward),
                Axis = new Vector3(_rng.Randf() - 0.5f, _rng.Randf() - 0.5f, _rng.Randf() - 0.5f).Normalized(),
                Spin = 8f + _rng.Randf() * 12f,
                MaxLife = 0.45f + _rng.Randf() * 0.35f,
                Scale = (0.7f + _rng.Randf() * 0.8f) * Mathf.Sqrt(scale),
                Color = k % 2 == 0 ? body.Lerp(Colors.White, 0.15f) : accent,
            });
        }
    }

    private void UpdateShards(float dt)
    {
        int n = 0;
        for (int k = 0; k < _shards.Count; k++)
        {
            var f = _shards[k];
            f.Life += dt;
            if (f.Life > f.MaxLife) continue;
            f.Vel.Y -= 26f * dt;
            f.Pos += f.Vel * dt;
            if (f.Pos.Y < 0.1f && f.Vel.Y < 0f) { f.Pos.Y = 0.1f; f.Vel *= 0.4f; f.Vel.Y = -f.Vel.Y; }
            _shards[n++] = f;
            float left = f.MaxLife - f.Life;
            float shrink = left < 0.2f ? left / 0.2f : 1f;
            // Erstes Bild groß und weiß: das „Plopp“ liest sich auch in dichten Mobs.
            bool first = f.Life < 0.05f;
            var basis = new Basis(f.Axis, f.Life * f.Spin).Scaled(Vector3.One * f.Scale * Mathf.Max(0.05f, shrink) * (first ? 1.6f : 1f));
            _shardMesh.SetInstanceTransform(n - 1, new Transform3D(basis, f.Pos));
            _shardMesh.SetInstanceColor(n - 1, first ? Colors.White : f.Color);
        }
        _shards.RemoveRange(n, _shards.Count - n);
        _shardMesh.VisibleInstanceCount = n;
    }

    /// <summary>Kunden am Wegesrand: Waffel in der gewünschten Sorte, Balken = Geduld. Grün = bedient, grau = gegangen.</summary>
    private void RenderCustomers(CombatWorld w)
    {
        var items = w.Customers.Items;
        for (int k = 0; k < _customers.Length; k++)
        {
            var node = _customers[k];
            if (k >= items.Length) { node.Visible = false; continue; }
            var c = items[k];
            node.Visible = true;
            bool walking = c.Heard && c.State == CustomerState.Waiting && w.ChimeTime > 0f;
            float bob = c.State == CustomerState.Happy ? MathF.Abs(MathF.Sin(_time * 12f)) * 0.6f
                : walking ? MathF.Abs(MathF.Sin(_time * 9f + k)) * 0.3f : 0f;
            var notes = node.GetNode<Label3D>("Noten");
            notes.Visible = c.Heard && c.State != CustomerState.Gone;
            notes.Position = new Vector3(1.4f + MathF.Sin(_time * 3f + k) * 0.3f, 5.1f + MathF.Sin(_time * 4f + k) * 0.15f, 0f);
            node.Position = new Vector3(c.Pos.X, bob, c.Pos.Y);
            var vip = node.GetNode<Label3D>("Vip");
            vip.Visible = c.Vip && c.State != CustomerState.Gone;
            if (vip.Visible) vip.Text = c.State == CustomerState.Waiting ? $"VIP ×{c.Courses}" : "VIP";
            node.Scale = Vector3.One * (c.Vip ? 1.3f : 1f);
            var scoop = node.GetNode<MeshInstance3D>("Kugel");
            bool fire = w.IsFireEngine;
            node.GetNode<Node3D>("Laube").Visible = fire;
            node.GetNode<Node3D>("Person").Visible = !fire;
            node.GetNode<Node3D>("Waffel").Visible = !fire;
            Color want = c.State == CustomerState.Gone ? CapGrey
                : w.IsTractor ? new Color(0.72f, 0.88f, 0.48f)
                : w.IsPizza ? PizzaGold
                : fire ? (c.State == CustomerState.Waiting ? (MathF.Sin(_time * 18f + k) > 0f ? FlameA : FlameB) : new Color(0.85f, 0.88f, 0.92f))
                : FlavorColor(c.Wants);
            bool blink = c.State == CustomerState.Waiting && c.Patience < 6f && MathF.Sin(_time * 14f) > 0f;
            scoop.MaterialOverride = CachedMat(blink ? Colors.White : want);
            // Flamme über dem Dach: flackert, wird beim Löschen zum Dampf.
            float flame = fire && c.State == CustomerState.Waiting ? 2.2f + 0.25f * MathF.Sin(_time * 11f + k) : 1f;
            scoop.Scale = new Vector3(flame, flame * (fire ? 1.4f : 1f), flame);
            scoop.Position = new Vector3(0f, fire ? 3.0f : 3.5f, 0f);
            bool shaped = FlavorShapes && c.State == CustomerState.Waiting;
            scoop.Mesh = shaped ? ScoopMesh(c.Wants) : ScoopMesh(IceFlavor.Blueberry);
            var bubble = node.GetNode<Sprite3D>("Blase");
            bubble.Visible = shaped;
            if (shaped)
            {
                bubble.Texture = ZweiAmSteuer.UI.PixelIcons.Get(FlavorIcon(c.Wants));
                // Passt die Sorte an der Klappe, pocht die Blase: jetzt ausliefern.
                bool match = w.Flavor == c.Wants;
                float pulse = match ? 1.15f + 0.15f * MathF.Sin(_time * 10f) : 1f;
                bubble.PixelSize = 0.13f * pulse;
                bubble.Modulate = blink ? Colors.White : FlavorColor(c.Wants);
            }
            var bar = node.GetNode<MeshInstance3D>("Geduld");
            float frac = c.State == CustomerState.Waiting ? Math.Clamp(c.Patience / MathF.Max(1f, c.MaxPatience), 0f, 1f) : 0f;
            bar.Visible = c.State == CustomerState.Waiting;
            bar.Scale = new Vector3(MathF.Max(0.02f, frac), 1f, 1f);
            bar.MaterialOverride = CachedMat(new Color(MathF.Round((1f - frac) * 8f) / 8f, 0.3f + 0.6f * MathF.Round(frac * 8f) / 8f, 0.2f));
        }
    }

    private static Mesh? _scoopBall, _scoopBox, _scoopCone;

    /// <summary>Kugel auf der Waffel in der Form der Wunschsorte.</summary>
    private static Mesh ScoopMesh(IceFlavor f) => f switch
    {
        IceFlavor.Strawberry => _scoopCone ??= new CylinderMesh { TopRadius = 0f, BottomRadius = 0.55f, Height = 1.0f, RadialSegments = 8, Rings = 1 },
        IceFlavor.Pistachio => _scoopBox ??= new BoxMesh { Size = new Vector3(0.85f, 0.85f, 0.85f) },
        _ => _scoopBall ??= new SphereMesh { Radius = 0.5f, Height = 1f, RadialSegments = 12, Rings = 6 },
    };

    private readonly Dictionary<Color, ShaderMaterial> _mats = new();
    private ShaderMaterial CachedMat(Color c)
    {
        if (!_mats.TryGetValue(c, out var m)) _mats[c] = m = Greybox.Mat(c, unshaded: true);
        return m;
    }

    private MultiMesh AddMulti(string name, PrimitiveMesh mesh, int capacity)
    {
        mesh.Material = Greybox.Mat(Colors.White, vertexColor: true);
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

    /// <summary>Farbe der Beute, auch für die Nachtmarken (<see cref="NightMarks"/>).</summary>
    public static Color DropColor(DropKind kind, float blink) => kind switch
    {
        DropKind.XpBlue => new Color(0.4f, 0.7f, 1f),
        DropKind.XpGreen => new Color(0.3f, 0.95f, 0.4f),
        DropKind.XpGold => new Color(1f, 0.8f, 0.1f),
        DropKind.Fuel => new Color(0.9f, 0.1f, 0.1f),
        // Werkzeugkasten: weiß-grün blinkend, damit er sich von XP und Kanistern abhebt.
        DropKind.RepairKit => Colors.White.Lerp(new Color(0.2f, 1f, 0.45f), 0.5f + 0.5f * Mathf.Sin(blink)),
        _ => new Color(1f, 0.5f, 0.1f),
    };

    public void Render(CombatWorld w, Vector3 vehiclePos, double delta)
    {
        PopsThisFrame = 0;
        RamFlyersThisFrame = 0;
        BossPopsThisFrame = 0;
        ElitePopsThisFrame = 0;
        _time += (float)delta;
        float dt = (float)delta;
        RenderDrivingSchool(w, vehiclePos);

        var enemies = w.Enemies.Items;
        _seenNext.Clear();
        _models.Begin();
        int capsules = 0;
        _capCount = _capBoxCount = _capBallCount = _capFlatCount = 0;
        for (int i = 0; i < enemies.Length; i++)
        {
            ref readonly var e = ref enemies[i];
            if (e.Boss)
            {
                if (e.CrabBoss) ShowBoss(e);
                else ShowFinalBoss(e, vehiclePos, dt);
                Trace?.Invoke(e, _bosses[e.Id].Transform, _bosses[e.Id].Position.Y, _bosses[e.Id]);
                continue;
            }
            float s = e.Radius / 0.45f;
            // Prozedurale Animation (Aufgabe 3.7): Hoppeln im eigenen Takt, Stauchen bei Treffern, Stillstand wenn gehalten.
            bool held = e.FrozenTimer > 0f || e.StunTimer > 0f;
            float phase = _time * (e.Elite ? 6f : 9f) + e.Id * 0.73f;
            float hop = held ? 0f : Mathf.Abs(Mathf.Sin(phase)) * 0.22f * s;
            float squash = e.HitFlash > 0f ? 0.25f : held ? 0f : (1f - Mathf.Abs(Mathf.Sin(phase))) * 0.12f;
            float wobble = held ? 0f : Mathf.Sin(phase * 0.5f) * 0.12f;
            var stretch = new Vector3(s * (1f + squash * 0.6f), s * (1f - squash), s * (1f + squash * 0.6f));
            Color baseColor = e.Inspector ? InspectorOrange : e.Elite ? EliteViolet : GnomeRed;
            Basis basis;
            Vector3 pos;
            Vector3 capOffset;
            Color bodyTint = Colors.White;
            var model = _models.For(e);
            if (model != null)
            {
                // Blockbench-Modell: Ursprung am Boden, schaut zum Fahrzeug (oder in seine Laufrichtung).
                float heading = e.HasHeading ? e.Heading : Mathf.Atan2(-(vehiclePos.X - e.Pos.X), -(vehiclePos.Z - e.Pos.Y));
                basis = new Basis(Vector3.Up, heading) * new Basis(Vector3.Forward, wobble) * Basis.Identity.Scaled(stretch);
                pos = new Vector3(e.Pos.X, hop, e.Pos.Y);
                Color tint = e.Inspector ? InspectorOrange.Lerp(Colors.White, 0.35f) : e.Elite ? EliteViolet.Lerp(Colors.White, 0.3f) : Colors.White;
                ModelPose(e, s, heading, held, ref basis, ref pos, ref tint);
                bodyTint = tint;
                capOffset = ModelCapOffset;
                _models.Add(model, new Transform3D(basis, pos), StatusTint(e, tint));
                Trace?.Invoke(e, new Transform3D(basis, pos), (new Transform3D(basis, pos) * EnemyModels.BoundsOf(model)).Position.Y, null);
            }
            else
            {
                basis = new Basis(Vector3.Forward, wobble).Scaled(stretch);
                pos = new Vector3(e.Pos.X, 0.75f * s * (1f - squash) + hop, e.Pos.Y);
                // C-08: jeder neue Typ ist an Form, Farbe und Bewegung erkennbar (Greybox, wenn das Modell fehlt).
                EnemyLook(e, s, phase, held, ref basis, ref pos, ref baseColor);
                capOffset = new Vector3(0f, 1.05f, 0f);
                _enemies.SetInstanceTransform(capsules, new Transform3D(basis, pos));
                _enemies.SetInstanceColor(capsules, StatusTint(e, baseColor));
                capsules++;
            }
            AddHeadgear(e.Armor > 0f, e.Has(EnemyTraits.Cap), e.Cap, new Transform3D(basis, pos), capOffset);
            Color accent = e.Armor > 0f ? BucketBlue : e.Has(EnemyTraits.Cap) && e.Cap != IceFlavor.None ? FlavorColor(e.Cap) : Colors.White;
            _seenNext[e.Id] = new Look
            {
                Pos = pos + new Vector3(0f, model != null ? 0.75f * s : 0f, 0f), Body = basis,
                Scale = s, Squash = squash, Type = e.Type, Color = baseColor, Accent = accent, Tint = bodyTint,
                Elite = e.Elite, Bucket = e.Armor > 0f, Cap = e.Has(EnemyTraits.Cap), Flavor = e.Cap,
                HasModel = model != null,
            };
        }
        _enemies.VisibleInstanceCount = capsules;
        RenderGullMarks(enemies);
        RenderCustomers(w);
        foreach (var id in new List<ushort>(_bosses.Keys))
        {
            if (_bossSeen.Contains(id)) continue;
            Burst(_bosses[id].GlobalPosition + new Vector3(0f, 1.5f, 0f), 2.2f, Wicker, CrabRed, 36);
            BossPopsThisFrame++;
            _bosses[id].QueueFree();
            _bosses.Remove(id);
            DropBossView(id);
        }
        _bossSeen.Clear();

        // Fahrzeug-Tempo aus der Positionsänderung (funktioniert auch beim Gast ohne Zusatzdaten).
        Vector3 vehVel = _hasLastVehicle && dt > 1e-4f ? (vehiclePos - _lastVehiclePos) / dt : Vector3.Zero;
        vehVel.Y = 0f;
        if (vehVel.Length() > 60f) vehVel = Vector3.Zero; // Teleport (Neustart, Korrektur)
        _lastVehiclePos = vehiclePos;
        _hasLastVehicle = true;
        bool ramming = vehVel.Length() >= FlyMinSpeed;
        foreach (var (id, old) in _seen)
        {
            if (_seenNext.ContainsKey(id)) continue;
            var away = old.Pos - vehiclePos;
            away.Y = 0f;
            float dist = away.Length();
            if (ramming && dist <= FlyRange)
            {
                LaunchFlyer(old, away, vehVel);
                RamFlyersThisFrame++;
                if (old.Elite) ElitePopsThisFrame++;
            }
            else if (dist <= PopRange)
            {
                Burst(old.Pos, old.Scale, old.Color, old.Accent, 7);
                PopsThisFrame++;
                TotalPops++;
                if (old.Elite) ElitePopsThisFrame++;
            }
        }
        (_seen, _seenNext) = (_seenNext, _seen);
        UpdateFlyers(dt);
        // Erst jetzt sind alle Körper und Mützen gezählt: Weggeflogene nutzen dieselben Modelle wie die lebenden Gegner.
        _models.End();
        _caps.VisibleInstanceCount = _capCount;
        _capBox.VisibleInstanceCount = _capBoxCount;
        _capBall.VisibleInstanceCount = _capBallCount;
        _capFlat.VisibleInstanceCount = _capFlatCount;
        UpdateShards(dt);

        var shots = w.Projectiles.Items;
        bool shaped = FlavorShapes;
        int balls = 0, boxes = 0, cones = 0;
        for (int i = 0; i < shots.Length; i++)
        {
            ref readonly var p = ref shots[i];
            float s = p.Kind switch { ProjectileKind.SoftServe => 1.2f, ProjectileKind.Umbrella => 1.8f, ProjectileKind.Cream => 1.5f, ProjectileKind.Pizza => 2.4f, ProjectileKind.Water => 0.9f, _ => 0.6f };
            // Lieferpizza fliegt flach wie ein Frisbee.
            var scale = p.Kind == ProjectileKind.Pizza ? new Vector3(s, 0.25f, s) : new Vector3(s, s, s);
            var at = new Transform3D(Basis.Identity.Scaled(scale), new Vector3(p.Pos.X, p.Kind == ProjectileKind.Umbrella ? 1.6f : 1.0f, p.Pos.Y));
            // Softeis in der Form der Sorte (Lesbarkeit 11.12.2026): Erdbeere spitz, Pistazie Würfel, Blaubeere rund.
            if (shaped && p.Kind == ProjectileKind.SoftServe && p.Flavor is IceFlavor.Strawberry or IceFlavor.Pistachio)
            {
                var mm = p.Flavor == IceFlavor.Strawberry ? _shotCone : _shotBox;
                int n = p.Flavor == IceFlavor.Strawberry ? cones++ : boxes++;
                mm.SetInstanceTransform(n, at);
                mm.SetInstanceColor(n, FlavorColor(p.Flavor));
                continue;
            }
            _projectiles.SetInstanceTransform(balls, at);
            _projectiles.SetInstanceColor(balls++, p.Kind switch
            {
                ProjectileKind.SoftServe => FlavorColor(p.Flavor),
                ProjectileKind.Umbrella => UmbrellaRed,
                ProjectileKind.Cream => SunscreenCream,
                ProjectileKind.Pizza => PizzaGold,
                ProjectileKind.Water => WaterBlue,
                _ => SprinkleColors[i % SprinkleColors.Length],
            });
        }
        _projectiles.VisibleInstanceCount = balls;
        _shotBox.VisibleInstanceCount = boxes;
        _shotCone.VisibleInstanceCount = cones;

        var hz = w.Hazards.Items;
        for (int i = 0; i < hz.Length; i++)
        {
            ref readonly var h = ref hz[i];
            bool fire = h.Kind == HazardKind.Fire;
            bool stink = h.Kind == HazardKind.Stink;
            float flicker = fire ? 1f + 0.15f * Mathf.Sin(_time * 20f + i) : 1f;
            float fade = Mathf.Clamp(h.Life / 0.5f, 0.2f, 1f);
            bool acid = h.Kind == HazardKind.Acid, spray = h.Kind == HazardKind.Spray, bait = h.Kind == HazardKind.FishBait;
            // Dünger-Wolke wabert flach, die Fontäne steht hoch und pulsiert (gut von der Möwen-Höhe aus zu sehen).
            float height = fire ? 6f : stink ? 40f + 5f * Mathf.Sin(_time * 3f + i) : acid ? 18f + 3f * Mathf.Sin(_time * 4f + i)
                : spray ? 100f + 15f * Mathf.Sin(_time * 9f + i) : bait ? 3f : 1f;
            float radius = h.Radius * (spray ? 0.85f + 0.15f * Mathf.Sin(_time * 7f + i) : flicker);
            if (BossHazardLook(h, i, out var bc, out float bh, out float by))
            {
                // Baken der Baustelle als schmale Pfosten (die Bremswirkung reicht bis zum Nachbarn), sonst Fläche in voller Größe.
                float br = h.Kind == HazardKind.Roadworks ? h.Radius * 0.4f : h.Radius;
                _hazards.SetInstanceTransform(i, new Transform3D(Basis.Identity.Scaled(new Vector3(br, bh, br)), new Vector3(h.Pos.X, by, h.Pos.Y)));
                _hazards.SetInstanceColor(i, bc);
                continue;
            }
            var basis = Basis.Identity.Scaled(new Vector3(radius, height, radius));
            _hazards.SetInstanceTransform(i, new Transform3D(basis, new Vector3(h.Pos.X, fire ? 0.12f : stink ? 0.8f : acid ? 0.4f : spray ? 2f : 0.03f, h.Pos.Y)));
            var hc = h.Kind switch { HazardKind.Fire => FireOrange, HazardKind.Sunscreen => SunscreenCream, HazardKind.Stink => StinkGreen, HazardKind.Jelly => JellyBlue, HazardKind.Acid => AcidYellow, HazardKind.Spray => SprayBlue, HazardKind.FishBait => BaitSilver, HazardKind.Hose => SprayBlue,
                HazardKind.Sprinkles => Color.FromHsv(Mathf.PosMod(i * 0.13f + _time * 0.25f, 1f), 0.65f, 1f), _ => OilBrown };
            _hazards.SetInstanceColor(i, hc * new Color(1f, 1f, 1f, fade));
        }
        _hazards.VisibleInstanceCount = hz.Length;

        var drops = w.Drops.Items;
        for (int i = 0; i < drops.Length; i++)
        {
            ref readonly var d = ref drops[i];
            bool fuel = d.Kind is DropKind.Fuel or DropKind.ReserveFuel;
            float s = d.Kind switch { DropKind.XpGold => 1.4f, DropKind.Fuel => 1.8f, DropKind.ReserveFuel => 1.2f, DropKind.XpGreen => 1.1f, DropKind.RepairKit => 1.6f + 0.2f * Mathf.Sin(_time * 6f + i), _ => 0.8f };
            float bob = 0.5f + 0.15f * Mathf.Sin(_time * 4f + i);
            var basis = new Basis(Vector3.Up, _time * 2f + i).Scaled(new Vector3(s, fuel ? s * 1.3f : s, s));
            _drops.SetInstanceTransform(i, new Transform3D(basis, new Vector3(d.Pos.X, bob, d.Pos.Y)));
            _drops.SetInstanceColor(i, DropColor(d.Kind, _time * 8f + i));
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
