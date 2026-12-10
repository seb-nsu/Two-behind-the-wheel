using Godot;

namespace ZweiAmSteuer.UI;

/// <summary>
/// Gemeinsamer Look für HUD und Karten (10.12.2026): dunkle Pflaumen-Tafeln mit hellem Pixelrand und hartem Schatten,
/// Balken mit Segmenten, Farben aus der Voxel-Palette. Ecken bleiben eckig, damit es zum Pixel-Look passt.
/// </summary>
public static class HudStyle
{
    public static readonly Color Ink = Color.FromHtml("#1e1428");
    public static readonly Color Plate = new(0.11f, 0.08f, 0.17f, 0.84f);
    public static readonly Color Rim = Color.FromHtml("#f6e3c0");
    public static readonly Color Cream = Color.FromHtml("#fff1d6");
    public static readonly Color Pink = Color.FromHtml("#ff8fb5");
    public static readonly Color Mint = Color.FromHtml("#8ff0d0");
    public static readonly Color Gold = Color.FromHtml("#ffd23f");
    public static readonly Color Orange = Color.FromHtml("#ff8a2a");
    public static readonly Color Red = Color.FromHtml("#e8443a");
    public static readonly Color Green = Color.FromHtml("#6ad46a");
    public static readonly Color Sky = Color.FromHtml("#7fd8ff");
    public static readonly Color Violet = Color.FromHtml("#a86bf0");
    public static readonly Color Dim = Color.FromHtml("#a89cb8");
    public static readonly Color P1 = new(1f, 0.42f, 0.45f);
    public static readonly Color P2 = new(0.4f, 0.72f, 1f);

    /// <summary>Tafel: dunkler Grund, 2 px Rand, harter Schatten nach rechts unten.</summary>
    public static StyleBoxFlat PlateBox(Color? rim = null, Color? bg = null, int border = 2, int shadow = 3)
    {
        var s = new StyleBoxFlat
        {
            BgColor = bg ?? Plate,
            BorderColor = rim ?? Rim,
            ShadowColor = new Color(0f, 0f, 0f, 0.45f),
            ShadowSize = 0,
            ShadowOffset = new Vector2(shadow, shadow),
            AntiAliasing = false,
        };
        s.SetBorderWidthAll(border);
        if (shadow > 0) s.ShadowSize = 1;
        s.SetContentMarginAll(4);
        return s;
    }

    public static Panel Panel(Control parent, Vector2 pos, Vector2 size, StyleBox style)
    {
        var p = new Panel { Position = pos, Size = size, MouseFilter = Control.MouseFilterEnum.Ignore };
        p.AddThemeStyleboxOverride("panel", style);
        parent.AddChild(p);
        return p;
    }

    public static Label Label(Control parent, Vector2 pos, Vector2 size, int fontSize, Color color, HorizontalAlignment align = HorizontalAlignment.Left, int outline = 4)
    {
        var l = new Label { Position = pos, Size = size, HorizontalAlignment = align, VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        l.AddThemeFontSizeOverride("font_size", fontSize);
        l.AddThemeColorOverride("font_color", color);
        l.AddThemeColorOverride("font_outline_color", Ink);
        l.AddThemeConstantOverride("outline_size", outline);
        parent.AddChild(l);
        return l;
    }
}

/// <summary>
/// Balken mit dunklem Rahmen, Segmentstrichen, Glanzkante und Text darin. Sinkt der Wert, bleibt kurz ein heller
/// Rest stehen (zeigt, wie viel gerade verloren ging).
/// </summary>
public partial class SegmentBar : Control
{
    private readonly ColorRect _fill, _lost, _shine;
    private readonly Control _ticks;
    private readonly Label _text;
    private float _value = 1f, _shown = 1f;
    private int _segments;

    public SegmentBar(Vector2 size, Color color, int segments, int fontSize = 11)
    {
        Size = size;
        MouseFilter = MouseFilterEnum.Ignore;
        var frame = new StyleBoxFlat { BgColor = new Color(0.05f, 0.03f, 0.08f, 0.9f), BorderColor = HudStyle.Ink, AntiAliasing = false };
        frame.SetBorderWidthAll(2);
        HudStyle.Panel(this, Vector2.Zero, size, frame);
        _lost = new ColorRect { Position = new Vector2(2, 2), Size = new Vector2(0, size.Y - 4), Color = new Color(1f, 0.95f, 0.85f), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_lost);
        _fill = new ColorRect { Position = new Vector2(2, 2), Size = new Vector2(0, size.Y - 4), Color = color, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_fill);
        _shine = new ColorRect { Position = new Vector2(2, 2), Size = new Vector2(0, Mathf.Max(1, (size.Y - 4) / 3)), Color = new Color(1f, 1f, 1f, 0.3f), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_shine);
        _ticks = new Control { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_ticks);
        SetSegments(segments);
        _text = HudStyle.Label(this, new Vector2(4, -1), new Vector2(size.X - 8, size.Y + 2), fontSize, HudStyle.Cream, HorizontalAlignment.Right, 3);
    }

    public Color FillColor { get => _fill.Color; set => _fill.Color = value; }
    public string Text { get => _text.Text; set => _text.Text = value; }

    /// <summary>Segmentstriche, z. B. je 10 HP einer. 0 oder 1: keine.</summary>
    public void SetSegments(int segments)
    {
        segments = Mathf.Clamp(segments, 0, 40);
        if (segments == _segments) return;
        _segments = segments;
        foreach (var c in _ticks.GetChildren()) c.QueueFree();
        float inner = Size.X - 4;
        for (int i = 1; i < segments; i++)
            _ticks.AddChild(new ColorRect { Position = new Vector2(2 + Mathf.Round(inner * i / segments), 2), Size = new Vector2(1, Size.Y - 4), Color = new Color(0f, 0f, 0f, 0.35f), MouseFilter = MouseFilterEnum.Ignore });
    }

    public void SetValue(float value01)
    {
        _value = Mathf.Clamp(value01, 0f, 1f);
        if (_value > _shown) _shown = _value;
        Layout();
    }

    public override void _Process(double delta)
    {
        if (_shown > _value)
        {
            _shown = Mathf.Max(_value, _shown - (float)delta * 0.6f);
            Layout();
        }
    }

    private void Layout()
    {
        float inner = Size.X - 4;
        _fill.Size = new Vector2(Mathf.Round(inner * _value), _fill.Size.Y);
        _lost.Size = new Vector2(Mathf.Round(inner * _shown), _lost.Size.Y);
        _shine.Size = new Vector2(_fill.Size.X, _shine.Size.Y);
    }
}
