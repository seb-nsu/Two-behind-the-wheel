using Godot;
using ZweiAmSteuer.Audio;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.UI;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.Run;

/// <summary>
/// Platzhalter-Lieferstopp (Aufgabe 1.17, GDD 5.3): blinkende Zone am Boden mit Fortschritt und ein Pfeil am
/// Bildschirmrand, der zur Zone zeigt. Im Final-Sprint zeigt dieselbe Ansicht den Schlusskunden: größer, in Rosa,
/// mit Riesenwaffel über dem Pfosten.
/// </summary>
public partial class DeliveryZoneView : Node3D
{
    private MeshInstance3D _ring = null!;
    private MeshInstance3D _fill = null!;
    private Label3D _label = null!;
    private ShaderMaterial _ringMat = null!;
    private Label _arrow = null!;
    private Node3D _cone = null!;
    private float _time;
    private static readonly Color StopColor = new(1f, 0.85f, 0.1f);
    private static readonly Color FinalColor = new(1f, 0.45f, 0.75f);

    public override void _Ready()
    {
        _ringMat = Greybox.Mat(new Color(1f, 0.85f, 0.1f, 0.55f), unshaded: true);
        _ring = new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = RunDirector.ZoneRadius, BottomRadius = RunDirector.ZoneRadius, Height = 0.15f, RadialSegments = 32, Rings = 1, Material = _ringMat },
        };
        AddChild(_ring);
        _fill = new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 1f, BottomRadius = 1f, Height = 0.2f, RadialSegments = 12, Rings = 1, Material = Greybox.Mat(new Color(0.3f, 1f, 0.4f, 0.8f), unshaded: true) },
        };
        AddChild(_fill);
        // Kunde als Platzhalter: hoher Pfosten mit Schild.
        AddChild(Greybox.Box(new Vector3(0.4f, 6f, 0.4f), new Color(0.9f, 0.9f, 0.9f), new Vector3(0, 3f, 0)));
        // Schlusskunde: Riesenwaffel mit Kugel obendrauf, damit man das Ziel von weitem sieht.
        _cone = new Node3D();
        _cone.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 1.6f, BottomRadius = 0.15f, Height = 3.2f, RadialSegments = 10, Rings = 1, Material = Greybox.Mat(new Color(0.85f, 0.62f, 0.3f)) },
            Position = new Vector3(0, 7.6f, 0),
        });
        _cone.AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 1.7f, Height = 3.2f, RadialSegments = 12, Rings = 6, Material = Greybox.Mat(FinalColor) },
            Position = new Vector3(0, 9.7f, 0),
        });
        AddChild(_cone);
        _label = new Label3D
        {
            FontSize = 72, PixelSize = 0.03f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true,
            OutlineSize = 12, Position = new Vector3(0, 7.5f, 0), Modulate = new Color(1f, 0.95f, 0.4f),
        };
        AddChild(_label);

        var layer = new CanvasLayer { Layer = 3 };
        AddChild(layer);
        _arrow = new Label { Size = new Vector2(160, 40), HorizontalAlignment = HorizontalAlignment.Center };
        _arrow.AddThemeFontSizeOverride("font_size", 14);
        _arrow.AddThemeColorOverride("font_outline_color", Colors.Black);
        _arrow.AddThemeConstantOverride("outline_size", 5);
        _arrow.Modulate = new Color(1f, 0.85f, 0.1f);
        layer.AddChild(_arrow);
        Visible = false;
    }

    public void Show(RunDirector d, Camera3D camera, Vector3 vehiclePos, double delta)
    {
        bool final = d.Final == FinalPhase.Open && !d.Finished;
        bool open = final || (d.Phase == StopPhase.Open && !d.Finished);
        Visible = open;
        _arrow.Visible = open;
        if (!open) return;
        _time += (float)delta;
        var at = final ? d.FinalPos : d.ZonePos;
        float radius = final ? RunDirector.FinalZoneRadius : RunDirector.ZoneRadius;
        float hold = final ? d.FinalHold : d.HoldProgress;
        float holdTime = final ? RunDirector.FinalHoldTime : RunDirector.HoldTime;
        bool inside = final ? d.InsideFinal : d.InsideZone;
        var color = final ? FinalColor : StopColor;
        var zone = new Vector3(at.X, 0.08f, at.Y);
        GlobalPosition = zone;
        _cone.Visible = final;
        float ring = radius / RunDirector.ZoneRadius;
        _ring.Scale = new Vector3(ring, 1f, ring);
        // Blinkt im Takt der Musik (Aufgabe 3.14); ohne Musik wie bisher gleichmäßig.
        float blink = MusicPlayer.Current?.Track != null ? 0.3f + 0.45f * MusicPlayer.Pulse : 0.35f + 0.3f * Mathf.Sin(_time * 6f);
        Greybox.SetColor(_ringMat, color with { A = blink });
        float k = hold / holdTime;
        _fill.Visible = k > 0f;
        _fill.Scale = new Vector3(Mathf.Max(0.01f, k * radius), 1f, Mathf.Max(0.01f, k * radius));
        string waiting = final ? Loc.F("FINAL_LABEL", Mathf.CeilToInt(d.TimeLeft)) : $"{d.Stop}/3  {Mathf.CeilToInt(d.StopTimeLeft)} s";
        _label.Text = inside ? Loc.F("STOP_HOLD", Mathf.CeilToInt(holdTime - hold)) : waiting;
        _label.Modulate = final ? FinalColor.Lightened(0.3f) : new Color(1f, 0.95f, 0.4f);
        _arrow.Modulate = color;

        // Pfeil: Richtung zur Zone auf dem Bildschirm, am Rand festgeklemmt.
        float dist = (zone - vehiclePos with { Y = 0.08f }).Length();
        var screen = new Vector2(960, 540);
        var center = screen / 2f;
        Vector2 p = camera.IsPositionBehind(zone) ? center - (camera.UnprojectPosition(zone) - center) * 100f : camera.UnprojectPosition(zone);
        bool onScreen = p.X > 40 && p.X < screen.X - 40 && p.Y > 40 && p.Y < screen.Y - 60 && !camera.IsPositionBehind(zone);
        Vector2 dir = (p - center).Normalized();
        Vector2 pos = onScreen ? p - new Vector2(80, 50) : center + dir * Mathf.Min(center.X - 90, center.Y - 40) / Mathf.Max(Mathf.Abs(dir.X), Mathf.Abs(dir.Y)) * new Vector2(Mathf.Abs(dir.X), Mathf.Abs(dir.Y)).Length() - new Vector2(80, 20);
        pos = pos.Clamp(new Vector2(0, 30), screen - new Vector2(160, 40));
        string glyph = onScreen ? "▼" : Arrow(dir);
        _arrow.Text = $"{glyph}\n{Loc.F(final ? "FINAL_ARROW" : "STOP_ARROW", Mathf.RoundToInt(dist))}";
        _arrow.Position = pos;
    }

    private static string Arrow(Vector2 dir)
    {
        float a = Mathf.RadToDeg(Mathf.Atan2(dir.Y, dir.X));
        string[] glyphs = { "→", "↘", "↓", "↙", "←", "↖", "↑", "↗" };
        int i = (int)Mathf.PosMod(Mathf.Round(a / 45f), 8f);
        return glyphs[i];
    }
}
