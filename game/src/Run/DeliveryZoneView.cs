using Godot;
using ZweiAmSteuer.Audio;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.UI;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.Run;

/// <summary>
/// Platzhalter-Lieferstopp (Aufgabe 1.17, GDD 5.3): blinkende Zone am Boden mit Fortschritt und ein Pfeil am
/// Bildschirmrand, der zur Zone zeigt. Im Final-Sprint zeigt dieselbe Ansicht den Schlusskunden: größer, in Rosa,
/// mit Riesenwaffel über dem Pfosten und großem, pulsierendem Pfeil (Gutachten 11.12.2026, Punkt 31).
/// <para>
/// Lieferstopp-Arten (Punkt 19): Bei der Durchfahrt zeigt die Ansicht das nächste Tor (kleiner, orange), bei der Wahl
/// zeigt eine zweite Ansicht (<see cref="Secondary"/>) die Großbestellung in Türkis neben der Werkstatt.
/// </para>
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
    private static readonly Color GateColor = new(1f, 0.55f, 0.1f);
    private static readonly Color BigOrderColor = new(0.3f, 0.9f, 1f);
    private int _arrowFont;

    /// <summary>Zweite Zone der Wahl (Großbestellung) statt Lieferstopp und Schlusskunde.</summary>
    public bool Secondary { get; init; }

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
        bool stopOpen = d.Phase == StopPhase.Open && !d.Finished;
        bool final = !Secondary && d.Final == FinalPhase.Open && !d.Finished;
        bool open = Secondary ? stopOpen && d.SecondOpen : final || stopOpen;
        Visible = open;
        _arrow.Visible = open;
        if (!open) return;
        _time += (float)delta;
        var at = Secondary ? d.SecondPos : final ? d.FinalPos : d.ZonePos;
        float radius = Secondary ? RunDirector.ZoneRadius : final ? RunDirector.FinalZoneRadius : d.ZoneRadiusNow;
        float k = Secondary ? 0f : final ? d.FinalHold / RunDirector.FinalHoldTime : d.StopProgress;
        bool inside = !Secondary && (final ? d.InsideFinal : d.InsideZone);
        var color = Secondary ? BigOrderColor : final ? FinalColor : d.Kind == StopKind.DriveThru ? GateColor : StopColor;
        var zone = new Vector3(at.X, 0.08f, at.Y);
        GlobalPosition = zone;
        _cone.Visible = final;
        float ring = radius / RunDirector.ZoneRadius;
        _ring.Scale = new Vector3(ring, 1f, ring);
        // Blinkt im Takt der Musik (Aufgabe 3.14); ohne Musik wie bisher gleichmäßig.
        float blink = MusicPlayer.Current?.Track != null ? 0.3f + 0.45f * MusicPlayer.Pulse : 0.35f + 0.3f * Mathf.Sin(_time * 6f);
        Greybox.SetColor(_ringMat, color with { A = blink });
        _fill.Visible = k > 0f;
        _fill.Scale = new Vector3(Mathf.Max(0.01f, k * radius), 1f, Mathf.Max(0.01f, k * radius));
        _label.Text = LabelText(d, final, inside);
        _label.Modulate = color.Lightened(0.3f);
        _arrow.Modulate = color;

        // Final-Sprint: großer Pfeil, der im Takt pumpt.
        int font = final ? 26 : 14;
        var box = final ? new Vector2(240, 72) : new Vector2(160, 40);
        if (font != _arrowFont)
        {
            _arrowFont = font;
            _arrow.AddThemeFontSizeOverride("font_size", font);
            _arrow.AddThemeConstantOverride("outline_size", final ? 8 : 5);
            _arrow.Size = box;
            _arrow.PivotOffset = box / 2f;
        }
        float pulse = MusicPlayer.Current?.Track != null ? MusicPlayer.Pulse : 0.5f + 0.5f * Mathf.Sin(_time * 7f);
        _arrow.Scale = Vector2.One * (final ? 1f + 0.15f * pulse : 1f);

        // Pfeil: Richtung zur Zone auf dem Bildschirm, am Rand festgeklemmt.
        float dist = (zone - vehiclePos with { Y = 0.08f }).Length();
        var screen = new Vector2(960, 540);
        var center = screen / 2f;
        var half = box / 2f;
        Vector2 p = camera.IsPositionBehind(zone) ? center - (camera.UnprojectPosition(zone) - center) * 100f : camera.UnprojectPosition(zone);
        bool onScreen = p.X > 40 && p.X < screen.X - 40 && p.Y > 40 && p.Y < screen.Y - 60 && !camera.IsPositionBehind(zone);
        Vector2 dir = (p - center).Normalized();
        Vector2 pos = onScreen ? p - new Vector2(half.X, box.Y + 10) : center + dir * Mathf.Min(center.X - 10 - half.X, center.Y - half.Y) / Mathf.Max(Mathf.Abs(dir.X), Mathf.Abs(dir.Y)) * new Vector2(Mathf.Abs(dir.X), Mathf.Abs(dir.Y)).Length() - half;
        pos = pos.Clamp(new Vector2(0, 30), screen - box);
        string glyph = onScreen ? "▼" : Arrow(dir);
        string key = Secondary ? "BIG_ORDER_ARROW" : final ? "FINAL_ARROW" : d.Kind == StopKind.DriveThru ? "GATE_ARROW"
            : d.Reward == StopReward.Workshop ? "WORKSHOP_ARROW" : d.Reward == StopReward.BigOrder ? "BIG_ORDER_ARROW" : "STOP_ARROW";
        _arrow.Text = $"{glyph}\n{Loc.F(key, Mathf.RoundToInt(dist))}";
        _arrow.Position = pos;
    }

    /// <summary>Schild über der Zone: Restzeit, Art und Belohnung des Stopps.</summary>
    private string LabelText(RunDirector d, bool final, bool inside)
    {
        int left = Mathf.CeilToInt(d.StopTimeLeft);
        if (Secondary) return Loc.F("STOP_LABEL_BIG_ORDER", left);
        if (final)
            return inside ? Loc.F("STOP_HOLD", Mathf.CeilToInt(RunDirector.FinalHoldTime - d.FinalHold)) : Loc.F("FINAL_LABEL", Mathf.CeilToInt(d.TimeLeft));
        if (d.Kind == StopKind.DriveThru) return Loc.F("STOP_LABEL_GATE", d.Gate + 1, RunDirector.DriveThruGates, left);
        if (inside) return Loc.F("STOP_HOLD", Mathf.CeilToInt(RunDirector.HoldTime - d.HoldProgress));
        return d.Reward switch
        {
            StopReward.Workshop => Loc.F("STOP_LABEL_WORKSHOP", left),
            StopReward.BigOrder => Loc.F("STOP_LABEL_BIG_ORDER", left),
            _ => $"{d.Stop}/3  {left} s",
        };
    }

    private static string Arrow(Vector2 dir)
    {
        float a = Mathf.RadToDeg(Mathf.Atan2(dir.Y, dir.X));
        string[] glyphs = { "→", "↘", "↓", "↙", "←", "↖", "↑", "↗" };
        int i = (int)Mathf.PosMod(Mathf.Round(a / 45f), 8f);
        return glyphs[i];
    }
}
