using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Core.Combat;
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
uniform vec4 spots[8]; // Mitte (Bild 0 bis 1), Radius (Anteil der Bildhöhe), Stärke
void fragment() {
    vec2 d = (SCREEN_UV - center) * vec2(aspect, 1.0);
    float k = smoothstep(radius, radius + fade, length(d));
    float open = 0.0;
    for (int i = 0; i < 8; i++) {
        vec2 s = (SCREEN_UV - spots[i].xy) * vec2(aspect, 1.0);
        open = max(open, spots[i].w * (1.0 - smoothstep(0.25, 1.0, length(s) / max(spots[i].z, 0.001))));
    }
    k *= 1.0 - open;
    COLOR = vec4(0.01, 0.02, 0.06, k * darkness);
}";

    private ColorRect _rect = null!;
    private ShaderMaterial _mat = null!;
    private Node3D? _target;
    private Node3D? _lamps;

    // Lichtinseln (30.12.2026): die nächsten Leuchtstellen der Arena bekommen ein Licht ohne Schatten und ein Loch in
    // der Dunkelheit. Das Loch deckt nur teilweise auf (SpotOpening), Gegner dort sind zu ahnen, nicht sicher zu sehen.
    private const int MaxSpots = 8;
    private const float SpotReach = 60f, SpotOpening = 0.7f, SpotFadePerSecond = 2.5f, SpotEnergy = 3.6f;
    private readonly SpotLightSlot[] _slots = new SpotLightSlot[MaxSpots];
    private readonly Vector4[] _holes = new Vector4[MaxSpots];
    private readonly List<(float Dist, int Index)> _near = new();
    private float _pickIn;
    private struct SpotLightSlot { public OmniLight3D Light; public int Index; public float Level; public bool Wanted; }

    private NightMarks _marks = null!;

    /// <summary>Fadenkreuz des Schützen: wird außerhalb des hellen Kreises über der Dunkelheit nachgezeichnet.</summary>
    public Node3D? Aim { get; set; }
    /// <summary>Beute am Boden: ebenso.</summary>
    public DropField? Drops { get; set; }
    /// <summary>Wie viele Lichtinseln gerade leuchten (Tests).</summary>
    public int LitSpots { get; private set; }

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
        _marks = new NightMarks { Name = "Nachtmarken", Shade = this, MouseFilter = Control.MouseFilterEnum.Ignore };
        _marks.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_marks);
        for (int i = 0; i < MaxSpots; i++)
        {
            var light = new OmniLight3D { Name = $"Lichtinsel{i}", ShadowEnabled = false, Visible = false };
            AddChild(light);
            _slots[i] = new SpotLightSlot { Light = light, Index = -1 };
        }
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
        UpdateSpots(cam, size, _target.GlobalPosition, (float)delta);
        _marks.Center = screen;
        _marks.QueueRedraw();
    }

    /// <summary>Alle Viertelsekunde die nächsten Stellen wählen; Wechsel blenden, statt zu springen.</summary>
    private void UpdateSpots(Camera3D cam, Vector2 size, Vector3 at, float dt)
    {
        var spots = ArenaBuilder.LightSpots;
        _pickIn -= dt;
        if (_pickIn <= 0f)
        {
            _pickIn = 0.25f;
            _near.Clear();
            for (int i = 0; i < spots.Count; i++)
            {
                float d = new Vector2(spots[i].Pos.X - at.X, spots[i].Pos.Z - at.Z).Length();
                if (d < SpotReach && spots[i].IsLit) _near.Add((d, i));
            }
            _near.Sort((a, b) => a.Dist.CompareTo(b.Dist));
            if (_near.Count > MaxSpots) _near.RemoveRange(MaxSpots, _near.Count - MaxSpots);
            for (int s = 0; s < MaxSpots; s++)
            {
                int index = _slots[s].Index;
                int found = index < 0 ? -1 : _near.FindIndex(n => n.Index == index);
                _slots[s].Wanted = found >= 0;
                if (found >= 0) _near.RemoveAt(found);
            }
            // Übrige Stellen in ausgeblendete Plätze.
            for (int s = 0; s < MaxSpots && _near.Count > 0; s++)
            {
                if (_slots[s].Wanted || _slots[s].Level > 0f) continue;
                var spot = spots[_near[0].Index];
                _slots[s].Index = _near[0].Index;
                _slots[s].Wanted = true;
                _slots[s].Light.Position = spot.Pos;
                _slots[s].Light.LightColor = spot.Color;
                _slots[s].Light.OmniRange = spot.Range;
                _near.RemoveAt(0);
            }
        }
        LitSpots = 0;
        for (int s = 0; s < MaxSpots; s++)
        {
            ref var slot = ref _slots[s];
            slot.Level = Mathf.MoveToward(slot.Level, slot.Wanted ? 1f : 0f, dt * SpotFadePerSecond);
            slot.Light.Visible = slot.Level > 0f;
            slot.Light.LightEnergy = SpotEnergy * slot.Level;
            _holes[s] = Vector4.Zero;
            if (slot.Level <= 0f) continue;
            LitSpots++;
            var ground = slot.Light.Position with { Y = 0.5f };
            if (cam.IsPositionBehind(ground)) continue;
            var mid = cam.UnprojectPosition(ground);
            var rim = cam.UnprojectPosition(ground + cam.GlobalBasis.X * slot.Light.OmniRange);
            _holes[s] = new Vector4(mid.X / size.X, mid.Y / size.Y, mid.DistanceTo(rim) / size.Y, SpotOpening * slot.Level);
        }
        _mat.SetShaderParameter("spots", _holes);
    }

    /// <summary>Wie dunkel eine Bildstelle ohne Lichtinseln ist (0 im hellen Kreis, 1 ganz draußen).</summary>
    internal static float ShadeAt(Vector2 screen, Vector2 center, float height) =>
        Mathf.SmoothStep(ClearRadius, ClearRadius + FadeWidth, (screen - center).Length() / height);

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
