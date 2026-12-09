using Godot;

namespace ZweiAmSteuer.World;

/// <summary>
/// Lebendigkeit (Grafikplan Schritt 4, 09.12.2026): Wiegen im Wind, schaukelnde Boote, Rauch und Funken. Nur Kulisse,
/// keine Kollision, kein Spielzustand. Partikel sind kleine Würfel im Palettenlook (CPU-Partikel, laufen auch im
/// Kompatibilitäts-Renderer).
/// </summary>
public static class Ambience
{
    /// <summary>
    /// Lässt alle Meshes unter <paramref name="root"/> im Wind wiegen (Material-Uniform ps1_sway). Ps1Model gibt jedem
    /// geladenen Modell eigene Materialien, daher wird der Wert direkt gesetzt.
    /// </summary>
    public static void Sway(Node root, float amount)
    {
        foreach (var child in root.GetChildren())
        {
            if (child is MeshInstance3D mi && mi.Mesh != null)
                for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++)
                    if (mi.GetSurfaceOverrideMaterial(i) is ShaderMaterial sm) sm.SetShaderParameter("ps1_sway", amount);
            Sway(child, amount);
        }
    }

    private static ShaderMaterial? s_ghost;

    /// <summary>
    /// Geister-Überzug für Unverwundbarkeit (Prüfbericht 09.12.2026): hell-kühle Schicht mit 50 % Dither über dem Wagen.
    /// Der Wagen bleibt voll sichtbar und blinkt nicht.
    /// </summary>
    public static ShaderMaterial GhostOverlay() =>
        s_ghost ??= Greybox.Mat(new Color(0.8f, 0.95f, 1f, 0.5f), unshaded: true);

    /// <summary>Wie stark ein Blockbench-Modell im Wind wiegt (nach Namen), 0 = gar nicht.</summary>
    public static float SwayFor(string model) =>
        model.Contains("palme") ? 0.6f
        : model.Contains("tanne") || model.Contains("obstbaum") ? 0.35f
        : model.Contains("flagge") || model.Contains("schirm") || model.Contains("vogelscheuche") ? 0.9f
        : model.Contains("waescheleine") ? 1.4f
        : 0f;

    /// <summary>Rauchsäule (Lagerfeuer, Grill, Vulkan): graue Würfel steigen auf, werden größer und verblassen.</summary>
    public static CpuParticles3D Smoke(Vector3 at, float scale = 1f, int amount = 14)
    {
        var p = Particles(amount, 2.6f, 0.08f * scale);
        p.Position = at;
        p.Direction = Vector3.Up;
        p.Spread = 12f;
        p.InitialVelocityMin = 0.8f * scale;
        p.InitialVelocityMax = 1.4f * scale;
        p.Gravity = new Vector3(0.25f, 0.15f, 0f); // leichter Wind
        p.ScaleAmountMin = 2.5f * scale;
        p.ScaleAmountMax = 4f * scale;
        p.ScaleAmountCurve = Ramp(0.5f, 1f, 1.6f);
        p.ColorRamp = Fade(new Color(0.55f, 0.52f, 0.58f, 0.85f), new Color(0.75f, 0.73f, 0.78f, 0f));
        return p;
    }

    /// <summary>Funken über Glut und Lava: kleine gelb-orange Würfel springen hoch und fallen zurück.</summary>
    public static CpuParticles3D Embers(Vector3 at, Vector3 extents, int amount = 10)
    {
        var p = Particles(amount, 1.2f, 0.06f);
        p.Position = at;
        p.EmissionShape = CpuParticles3D.EmissionShapeEnum.Box;
        p.EmissionBoxExtents = extents;
        p.Direction = Vector3.Up;
        p.Spread = 25f;
        p.InitialVelocityMin = 1.5f;
        p.InitialVelocityMax = 3.2f;
        p.Gravity = new Vector3(0f, -3.5f, 0f);
        p.ScaleAmountMin = 0.8f;
        p.ScaleAmountMax = 1.5f;
        p.ColorRamp = Fade(new Color(1f, 0.85f, 0.25f, 1f), new Color(1f, 0.35f, 0.05f, 0f));
        return p;
    }

    private static CpuParticles3D Particles(int amount, float life, float size) => new()
    {
        Amount = amount,
        Lifetime = life,
        Preprocess = life,
        Randomness = 0.5f,
        LocalCoords = false,
        Mesh = new BoxMesh { Size = Vector3.One * size, Material = Greybox.Mat(Colors.White, unshaded: true, vertexColor: true) },
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
    };

    private static Gradient Fade(Color from, Color to)
    {
        var g = new Gradient();
        g.SetColor(0, from);
        g.SetColor(1, to);
        return g;
    }

    private static Curve Ramp(float a, float b, float c)
    {
        var curve = new Curve();
        curve.MaxValue = 2f;
        curve.AddPoint(new Vector2(0f, a));
        curve.AddPoint(new Vector2(0.5f, b));
        curve.AddPoint(new Vector2(1f, c));
        return curve;
    }
}

/// <summary>Lässt sein Elternteil sanft auf dem Wasser schaukeln (Boote am See und im Hafen). Nur Optik.</summary>
public partial class Bobber : Node
{
    private Node3D? _target;
    private Vector3 _base, _baseRot;
    private float _phase;

    public override void _Ready()
    {
        _target = GetParent<Node3D>();
        _base = _target.Position;
        _baseRot = _target.RotationDegrees;
        _phase = (_base.X * 0.31f + _base.Z * 0.17f) % Mathf.Tau;
    }

    public override void _Process(double delta)
    {
        if (_target == null) return;
        float t = (float)Time.GetTicksMsec() / 1000f + _phase;
        _target.Position = _base + new Vector3(0f, Mathf.Sin(t * 1.3f) * 0.06f, 0f);
        _target.RotationDegrees = _baseRot + new Vector3(Mathf.Sin(t * 0.9f) * 1.5f, 0f, Mathf.Sin(t * 1.1f + 0.7f) * 2.5f);
    }
}
