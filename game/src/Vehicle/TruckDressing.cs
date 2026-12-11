using Godot;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.Vehicle;

/// <summary>
/// Der Wagen als Unikat (Richtung C als zweite Schicht, 07.12.2026): Trophäen aus der Runde hängen sichtbar am
/// Eiswagen, und Schaden sieht man ihm an. Hängt unter dem federnden Visual des Wagens, Ursprung am Boden unter der
/// Wagenmitte, Front nach −Z, Ausgabe-Klappe nach +X. Maße aus <c>art/blockbench/fahrzeug_eiswagen.bbmodel</c>
/// (16 Einheiten je Meter). Rein optisch; der Zustand kommt aus <see cref="ShiftScore"/> und den HP (Host und Gast).
/// </summary>
public partial class TruckDressing : Node3D
{
    /// <summary>Ab diesen HP-Anteilen: Dellen, Rauch, lose Stoßstange mit Funken.</summary>
    public const float DentsBelow = 0.7f, SmokeBelow = 0.45f, LooseBelow = 0.2f;

    private readonly System.Collections.Generic.Dictionary<TruckTrophy, Node3D> _trophies = new();
    private readonly Node3D[] _stars = new Node3D[ShiftScore.GoalCount];
    private Node3D _dents = null!;
    private CpuParticles3D _smoke = null!;
    private Node3D _looseBumper = null!;
    private CpuParticles3D _sparks = null!;
    private TruckTrophy _shown;
    private float _time;
    /// <summary>Frisch angebrachte Trophäe wippt kurz (Squash), damit man hinschaut.</summary>
    private readonly System.Collections.Generic.Dictionary<TruckTrophy, float> _pop = new();

    public TruckTrophy Shown => _shown;

    /// <summary>
    /// Wagen, an dem die Trophäen hängen. Die Lagen sind für den Eiswagen gemessen; andere Wagen bekommen sie auf ihre
    /// Maße umgerechnet (KI-Gutachten 11.12.2026: Waffel und Wimpel schwebten über dem Traktor).
    /// </summary>
    public VehicleKind Kind { get; set; } = VehicleKind.IceCreamTruck;

    /// <summary>Eiswagen-Maße, auf die sich alle Lagen beziehen: halbe Breite des Koffers, Dachhöhe, halbe Länge (m).</summary>
    private const float RefHalfWidth = 1.1f, RefRoof = 2.81f, RefHalfLength = 2.31f;

    /// <summary>Außenmaße der Blockbench-Modelle in Metern (aus <c>art/blockbench/fahrzeug_*.bbmodel</c>, ohne Aufsatz).</summary>
    public static (float MinX, float MaxX, float Roof, float MinZ, float MaxZ) BodyBox(VehicleKind kind) => kind switch
    {
        VehicleKind.GarbageTruck => (-1.62f, 1.84f, 3.12f, -3.15f, 3.12f),
        VehicleKind.LawnTractor => (-1.33f, 1.62f, 2.12f, -2.62f, 2.5f),
        VehicleKind.WeddingLimo => (-1.25f, 1.25f, 2.19f, -3.22f, 4.19f),
        VehicleKind.PizzaScooter => (-1.12f, 2.03f, 2.5f, -1.81f, 1.75f),
        VehicleKind.FireEngine => (-1.31f, 1.31f, 2.56f, -3.31f, 3.62f),
        VehicleKind.DrivingSchool => (-1.09f, 1.09f, 2.44f, -2.28f, 2.28f),
        _ => (-RefHalfWidth, RefHalfWidth, RefRoof, -RefHalfLength, RefHalfLength),
    };

    /// <summary>Lage auf dem Eiswagen auf den Wagen <paramref name="kind"/> umrechnen.</summary>
    public static Vector3 MapPoint(VehicleKind kind, Vector3 p)
    {
        var (minX, maxX, roof, minZ, maxZ) = BodyBox(kind);
        float cx = (minX + maxX) / 2f, cz = (minZ + maxZ) / 2f;
        return new Vector3(cx + p.X * (maxX - minX) / 2f / RefHalfWidth, p.Y * roof / RefRoof, cz + p.Z * (maxZ - minZ) / 2f / RefHalfLength);
    }

    private void FitToKind()
    {
        if (Kind == VehicleKind.IceCreamTruck) return;
        var (minX, maxX, roof, minZ, maxZ) = BodyBox(Kind);
        var scale = new Vector3((maxX - minX) / 2f / RefHalfWidth, roof / RefRoof, (maxZ - minZ) / 2f / RefHalfLength);
        foreach (var child in GetChildren())
        {
            if (child is not Node3D n) continue;
            // Behälter am Ursprung (Flammen, Dellen) strecken mit, Einzelteile wandern nur an ihre neue Stelle.
            if (n.Position == Vector3.Zero)
            {
                n.Scale = scale;
                n.Position = MapPoint(Kind, Vector3.Zero);
            }
            else n.Position = MapPoint(Kind, n.Position);
        }
    }
    /// <summary>Nur für Bilder (<c>--wagen-bilder</c>): fester Stand statt Wertung und HP.</summary>
    public (TruckTrophy Trophies, int Stars, float Hp)? Override { get; set; }
    public int StarsShown { get; private set; }
    public bool SmokeOn => _smoke.Emitting;
    public bool DentsOn => _dents.Visible;
    public bool BumperLoose => _looseBumper.Visible;

    public override void _Ready()
    {
        Name = "Trophaeen";
        AddTrophy(TruckTrophy.GnomeOrnament, Gnome());
        AddTrophy(TruckTrophy.GiantWaffle, Waffle());
        AddTrophy(TruckTrophy.CrabClaw, Crab());
        AddTrophy(TruckTrophy.TipJar, TipJar());
        AddTrophy(TruckTrophy.FlameDecals, Flames());
        AddTrophy(TruckTrophy.HookPennant, Pennant());
        for (int k = 0; k < _stars.Length; k++)
        {
            // Sterne der Tagesaufträge auf dem Kabinendach (Oberkante 34/16 m), wie Aufkleber.
            var star = Greybox.Box(new Vector3(0.32f, 0.06f, 0.32f), new Color(1f, 0.85f, 0.2f), new Vector3(-0.45f + k * 0.45f, 2.16f, -1.2f));
            star.RotationDegrees = new Vector3(0, 45, 0);
            star.Visible = false;
            AddChild(star);
            _stars[k] = star;
        }
        BuildDamage();
        FitToKind();
    }

    private void AddTrophy(TruckTrophy t, Node3D n)
    {
        n.Visible = false;
        AddChild(n);
        _trophies[t] = n;
    }

    /// <summary>Gartenzwerg als Kühlerfigur auf der Motorhaube (Oberkante 20/16 m, Front −34/16 m).</summary>
    private static Node3D Gnome()
    {
        var root = new Node3D { Position = new Vector3(0, 1.25f, -1.95f) };
        if (Ps1Model.Load("res://assets/modelle/gegner_zwerg.glb") is { } m)
        {
            m.Scale = Vector3.One * 0.4f;
            root.AddChild(m);
        }
        else
        {
            root.AddChild(Greybox.Box(new Vector3(0.3f, 0.4f, 0.3f), new Color(0.2f, 0.45f, 0.9f), new Vector3(0, 0.2f, 0)));
            root.AddChild(Greybox.Cylinder(0.17f, 0.35f, new Color(0.9f, 0.15f, 0.15f), new Vector3(0, 0.55f, 0), topRadius: 0.02f));
        }
        return root;
    }

    /// <summary>Riesenwaffel hochkant hinten auf dem Dach (Oberkante 45/16 m), hinter der Tüte.</summary>
    private static Node3D Waffle()
    {
        var root = new Node3D { Position = new Vector3(0, 2.81f, 1.75f) };
        var waffle = Greybox.Box(new Vector3(1.6f, 1.0f, 0.22f), new Color(0.86f, 0.62f, 0.3f), new Vector3(0, 0.55f, 0));
        root.AddChild(waffle);
        // Waffelmuster: dunklere Rippen.
        for (int i = -2; i <= 2; i++)
            root.AddChild(Greybox.Box(new Vector3(0.06f, 0.95f, 0.26f), new Color(0.62f, 0.4f, 0.18f), new Vector3(i * 0.3f, 0.55f, 0)));
        for (int j = -1; j <= 1; j++)
            root.AddChild(Greybox.Box(new Vector3(1.55f, 0.06f, 0.26f), new Color(0.62f, 0.4f, 0.18f), new Vector3(0, 0.55f + j * 0.3f, 0)));
        // Sahnehaube obendrauf.
        root.AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 0.45f, Height = 0.6f, RadialSegments = 10, Rings = 5, Material = Greybox.Mat(new Color(1f, 0.96f, 0.9f)) },
            Position = new Vector3(0.35f, 1.1f, 0),
        });
        return root;
    }

    /// <summary>Krabbe des Bosses, klein, festgeschnallt an der vorderen Stoßstange (Oberkante 10/16 m).</summary>
    private static Node3D Crab()
    {
        var root = new Node3D { Position = new Vector3(-0.65f, 0.62f, -2.3f) };
        if (Ps1Model.Load("res://assets/modelle/gegner_krabbe.glb") is { } m)
        {
            m.Scale = Vector3.One * 0.32f;
            root.AddChild(m);
        }
        else root.AddChild(Greybox.Box(new Vector3(0.6f, 0.3f, 0.4f), new Color(0.9f, 0.3f, 0.2f), new Vector3(0, 0.15f, 0)));
        return root;
    }

    /// <summary>Trinkgeldglas auf der Theke an der Ausgabe-Klappe (+X, Theke 24/16 m hoch).</summary>
    private static Node3D TipJar()
    {
        var root = new Node3D { Position = new Vector3(1.2f, 1.5f, 0.85f) };
        root.AddChild(Greybox.Cylinder(0.16f, 0.4f, new Color(0.7f, 0.95f, 0.85f, 0.55f), new Vector3(0, 0.2f, 0)));
        root.AddChild(Greybox.Cylinder(0.13f, 0.22f, new Color(0.35f, 0.75f, 0.35f), new Vector3(0, 0.12f, 0)));
        root.AddChild(Greybox.Box(new Vector3(0.18f, 0.03f, 0.1f), new Color(1f, 0.85f, 0.2f), new Vector3(0.02f, 0.27f, 0)));
        return root;
    }

    /// <summary>Flammen-Aufkleber an beiden Seiten des Koffers, von vorn nach hinten breiter.</summary>
    private static Node3D Flames()
    {
        var root = new Node3D();
        var colors = new[] { new Color(1f, 0.85f, 0.15f), new Color(1f, 0.5f, 0.1f), new Color(0.9f, 0.2f, 0.1f) };
        foreach (float side in new[] { -1f, 1f })
        {
            for (int i = 0; i < 3; i++)
            {
                float len = 1.4f - i * 0.35f;
                var tongue = Greybox.Box(new Vector3(0.03f, 0.16f, len), colors[i], new Vector3(side * 1.1f, 0.75f + i * 0.17f, -0.9f + len / 2f));
                root.AddChild(tongue);
            }
        }
        return root;
    }

    /// <summary>Wimpel vorn links auf dem Dach: Stange mit Möwenfeder-Fahne, für viele Würfe mit dem Greifhaken.</summary>
    private static Node3D Pennant()
    {
        var root = new Node3D { Position = new Vector3(-0.85f, 2.81f, -0.75f) };
        root.AddChild(Greybox.Cylinder(0.03f, 1.6f, new Color(0.75f, 0.75f, 0.8f), new Vector3(0, 0.8f, 0)));
        var flag = Greybox.Box(new Vector3(0.04f, 0.4f, 0.7f), new Color(0.95f, 0.95f, 1f), new Vector3(0, 1.4f, 0.37f));
        root.AddChild(flag);
        root.AddChild(Greybox.Box(new Vector3(0.05f, 0.1f, 0.5f), new Color(0.3f, 0.35f, 0.45f), new Vector3(0, 1.32f, 0.3f)));
        return root;
    }

    private void BuildDamage()
    {
        // Dellen: dunkle, schief sitzende Flecken auf Koffer und Kabine.
        _dents = new Node3D { Visible = false };
        var dark = new Color(0.22f, 0.2f, 0.24f);
        (Vector3 pos, Vector3 size, float rot)[] dents =
        {
            (new Vector3(-1.09f, 1.2f, 0.9f), new Vector3(0.05f, 0.6f, 0.9f), 20f),
            (new Vector3(1.09f, 0.95f, -0.2f), new Vector3(0.05f, 0.5f, 0.8f), -15f),
            (new Vector3(-1.09f, 1.95f, -0.3f), new Vector3(0.05f, 0.45f, 0.6f), 35f),
            (new Vector3(1.09f, 1.9f, 1.6f), new Vector3(0.05f, 0.4f, 0.7f), -25f),
            (new Vector3(0.4f, 1.27f, -1.9f), new Vector3(0.6f, 0.05f, 0.35f), 0f),
        };
        foreach (var (pos, size, rot) in dents)
        {
            var d = Greybox.Box(size, dark, pos);
            d.RotationDegrees = new Vector3(rot, 0, 0);
            _dents.AddChild(d);
        }
        AddChild(_dents);

        // Rauch aus der Motorhaube.
        _smoke = new CpuParticles3D
        {
            Emitting = false, Amount = 24, Lifetime = 1.6f, Position = new Vector3(0.1f, 1.3f, -1.8f),
            Direction = new Vector3(0, 1, 0.3f), Spread = 18f, Gravity = new Vector3(0, 1.2f, 0),
            InitialVelocityMin = 1.2f, InitialVelocityMax = 2.2f, ScaleAmountMin = 0.6f, ScaleAmountMax = 1.3f,
            Mesh = new SphereMesh { Radius = 0.22f, Height = 0.44f, RadialSegments = 6, Rings = 3, Material = Greybox.Mat(new Color(0.35f, 0.35f, 0.38f, 0.7f), unshaded: true) },
        };
        AddChild(_smoke);

        // Lose vordere Stoßstange, schief, schleift am Boden; dazu Funken.
        _looseBumper = Greybox.Box(new Vector3(2.1f, 0.25f, 0.2f), new Color(0.55f, 0.55f, 0.6f), new Vector3(0.2f, 0.3f, -2.5f));
        _looseBumper.RotationDegrees = new Vector3(0, 12, -18);
        _looseBumper.Visible = false;
        AddChild(_looseBumper);
        _sparks = new CpuParticles3D
        {
            Emitting = false, Amount = 16, Lifetime = 0.35f, Position = new Vector3(-0.8f, 0.05f, -2.3f),
            Direction = new Vector3(0, 0.6f, 1f), Spread = 35f, Gravity = new Vector3(0, -12f, 0),
            InitialVelocityMin = 3f, InitialVelocityMax = 6f,
            Mesh = new SphereMesh { Radius = 0.06f, Height = 0.12f, RadialSegments = 4, Rings = 2, Material = Greybox.Mat(new Color(1f, 0.7f, 0.2f), unshaded: true) },
        };
        AddChild(_sparks);
    }

    /// <summary>Jedes Bild: Trophäen, Sterne und Schäden nach dem aktuellen Stand zeigen.</summary>
    public void Show(TruckTrophy trophies, int stars, float hpRatio, float speed, double delta)
    {
        float dt = (float)delta;
        _time += dt;
        if (Override is { } o) (trophies, stars, hpRatio) = o;
        foreach (var (t, n) in _trophies)
        {
            bool on = (trophies & t) != 0;
            if (on && (_shown & t) == 0) _pop[t] = 0.6f;
            n.Visible = on;
            if (_pop.TryGetValue(t, out float p) && p > 0f)
            {
                p = Mathf.Max(0f, p - dt);
                _pop[t] = p;
                float s = 1f + Mathf.Sin(p / 0.6f * Mathf.Pi * 3f) * p * 0.6f;
                n.Scale = new Vector3(s, s, s);
            }
            else n.Scale = Vector3.One;
        }
        _shown = trophies;
        StarsShown = Mathf.Clamp(stars, 0, _stars.Length);
        for (int k = 0; k < _stars.Length; k++) _stars[k].Visible = k < StarsShown;

        // Wimpel flattert mit dem Fahrtwind.
        if (_trophies[TruckTrophy.HookPennant].Visible)
            _trophies[TruckTrophy.HookPennant].RotationDegrees = new Vector3(0, Mathf.Sin(_time * (4f + speed * 0.4f)) * (6f + speed), 0);

        _dents.Visible = hpRatio < DentsBelow;
        _smoke.Emitting = hpRatio < SmokeBelow && hpRatio > 0f;
        bool loose = hpRatio < LooseBelow && hpRatio > 0f;
        _looseBumper.Visible = loose;
        _sparks.Emitting = loose && speed > 4f;
        if (loose) _looseBumper.RotationDegrees = new Vector3(Mathf.Sin(_time * 17f) * 4f, 12, -18);
    }
}
