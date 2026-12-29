using Godot;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.World;

/// <summary>
/// Schicht „Nachtschicht“ (Plan 7.3, 10.12.2026): halbe Sicht. Das Licht des Bioms wird zur Nacht (Mond statt Sonne,
/// wenig Umgebungslicht, dunkler Himmel), der Wagen bekommt Scheinwerfer und eine Lampe über der Theke, und eine Ebene
/// über dem 3D-Bild dunkelt alles außerhalb eines Kreises um den Wagen ab. Nur Darstellung: Der Kern rechnet wie sonst,
/// deshalb merken die Bots nichts davon. Die Ebene liegt unter dem Retro-Filter (Ebene 0) und dem HUD.
/// </summary>
public partial class NightShade : CanvasLayer
{
    /// <summary>Radius des hellen Kreises in Anteilen der Bildhöhe (die Kamera zeigt rund 60 m, sichtbar bleiben etwa 25 m).</summary>
    public const float ClearRadius = 0.27f;
    public const float FadeWidth = 0.2f;
    public const float Darkness = 0.82f;
    /// <summary>
    /// So weit um den Wagen zeigt die Minikarte in der Nacht Gegner (Bosse immer). Kleiner als der helle Kreis
    /// (Prüfpaket 11.12.2026, Punkt 28): Die Karte soll die Dunkelheit nicht verraten, nur das Gedränge am Wagen.
    /// </summary>
    public const float MapEnemyRange = 15f;

    private const string ShaderCode = @"
shader_type canvas_item;
uniform vec2 center = vec2(0.5);
uniform float radius = 0.27;
uniform float fade = 0.2;
uniform float darkness = 0.82;
uniform float aspect = 1.7778;
void fragment() {
    vec2 d = (SCREEN_UV - center) * vec2(aspect, 1.0);
    float k = smoothstep(radius, radius + fade, length(d));
    COLOR = vec4(0.01, 0.02, 0.06, k * darkness);
}";

    private ColorRect _rect = null!;
    private ShaderMaterial _mat = null!;
    private Node3D? _target;
    private Node3D? _lamps;

    /// <summary>Wagen, um den der helle Kreis liegt; bekommt die Scheinwerfer.</summary>
    public Node3D? Target
    {
        get => _target;
        set
        {
            _target = value;
            AttachLamps();
        }
    }

    public override void _Ready()
    {
        Layer = -1;
        _mat = new ShaderMaterial { Shader = new Shader { Code = ShaderCode } };
        _mat.SetShaderParameter("radius", ClearRadius);
        _mat.SetShaderParameter("fade", FadeWidth);
        _mat.SetShaderParameter("darkness", Darkness);
        _rect = new ColorRect { Name = "Dunkelheit", MouseFilter = Control.MouseFilterEnum.Ignore, Material = _mat };
        _rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_rect);
        AttachLamps();
    }

    public override void _ExitTree()
    {
        _lamps?.QueueFree();
        _lamps = null;
    }

    public override void _Process(double delta)
    {
        var vp = GetViewport();
        var cam = vp?.GetCamera3D();
        if (cam == null || _target == null || !IsInstanceValid(_target)) return;
        var size = vp!.GetVisibleRect().Size;
        if (size.Y <= 0f) return;
        var pos = _target.GlobalPosition + new Vector3(0f, 1f, 0f);
        var screen = cam.IsPositionBehind(pos) ? size / 2f : cam.UnprojectPosition(pos);
        _mat.SetShaderParameter("center", screen / size);
        _mat.SetShaderParameter("aspect", size.X / size.Y);
    }

    private void AttachLamps()
    {
        if (!IsInsideTree() || _target == null || _lamps != null) return;
        _lamps = new Node3D { Name = "Nachtlampen" };
        // Vorn ist -Z (wie beim Fahrmodell). Zwei Scheinwerfer, etwas nach unten geneigt.
        foreach (float x in new[] { -0.7f, 0.7f })
            _lamps.AddChild(new SpotLight3D
            {
                Name = x < 0 ? "ScheinwerferLinks" : "ScheinwerferRechts",
                Position = new Vector3(x, 1.0f, -2.2f),
                RotationDegrees = new Vector3(-12f, 0f, 0f),
                LightColor = new Color(1f, 0.95f, 0.8f),
                LightEnergy = 6f,
                SpotRange = 30f,
                SpotAngle = 32f,
                ShadowEnabled = false,
            });
        foreach (float x in new[] { -0.7f, 0.7f }) LightEffects.AddLens(_lamps, new Vector3(x, 0f, -2.35f));
        // Lampe über der Theke: der Wagen und sein Nahbereich bleiben lesbar.
        _lamps.AddChild(new OmniLight3D
        {
            Name = "Thekenlampe", Position = new Vector3(0f, 3.2f, 0f), LightColor = new Color(1f, 0.85f, 0.6f),
            LightEnergy = 1.6f, OmniRange = 11f, ShadowEnabled = false,
        });
        _target.AddChild(_lamps);
    }

    /// <summary>Licht der Szene auf Nacht stellen (nach <see cref="BiomeLook.ApplyLight"/>, das jeden Run neu kopiert).</summary>
    public static void ApplyNightLight(Node main)
    {
        if (main.GetNodeOrNull<WorldEnvironment>("WorldEnvironment") is { Environment: { } env })
        {
            if (env.Sky?.SkyMaterial is ProceduralSkyMaterial sky)
            {
                sky.SkyTopColor = new Color(0.02f, 0.03f, 0.09f);
                sky.SkyHorizonColor = new Color(0.08f, 0.1f, 0.2f);
                sky.GroundHorizonColor = sky.SkyHorizonColor;
                sky.GroundBottomColor = new Color(0.03f, 0.04f, 0.08f);
            }
            env.AmbientLightColor = new Color(0.45f, 0.52f, 0.8f);
            env.AmbientLightEnergy = 0.18f;
            env.FogLightColor = new Color(0.05f, 0.07f, 0.14f);
        }
        if (main.GetNodeOrNull<DirectionalLight3D>("Sun") is { } sun)
        {
            sun.LightColor = new Color(0.6f, 0.7f, 1f);
            sun.LightEnergy = 0.22f;
        }
    }

    /// <summary>Tageslicht des Bioms zurück (Schicht im Menü wieder gesenkt).</summary>
    public static void RestoreDayLight(Node main, BiomeId biome) => BiomeLook.ApplyLight(main, biome);
}
