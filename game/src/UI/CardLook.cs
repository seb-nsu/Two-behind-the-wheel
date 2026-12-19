using Godot;
using ZweiAmSteuer.Core.Cards;

namespace ZweiAmSteuer.UI;

/// <summary>Farben und Kopfband-Muster je Kartenart (GDD 7.3: Weiß/Blau, Gelb/Schwarz, Grün, Gold/Lila, Orange-Gold).</summary>
public static class CardLook
{
    private static readonly Color[] Kind =
    {
        Color.FromHtml("#9fd0ff"), // Standard-Modul
        Color.FromHtml("#ffd23f"), // Kompromiss
        Color.FromHtml("#6ad46a"), // Duo-Synergie
        Color.FromHtml("#b07cff"), // Sonderkarte
        Color.FromHtml("#ff9a2a"), // Evolution
    };

    /// <summary>Kartengrund je Art, leicht eingefärbt.</summary>
    private static readonly Color[] Ground =
    {
        new(0.10f, 0.12f, 0.22f, 0.96f),
        new(0.16f, 0.13f, 0.08f, 0.96f),
        new(0.08f, 0.17f, 0.11f, 0.96f),
        new(0.16f, 0.09f, 0.24f, 0.96f),
        new(0.20f, 0.10f, 0.06f, 0.96f),
    };

    public static Color KindColor(int kind) => kind >= 0 && kind < Kind.Length ? Kind[kind] : HudStyle.Dim;
    public static Color GroundColor(int kind) => kind >= 0 && kind < Ground.Length ? Ground[kind] : HudStyle.Plate;

    /// <summary>Symbol im Kopfband je Art.</summary>
    public static string KindIcon(int kind) => kind switch
    {
        1 => "bolt",
        2 => "heart",
        3 => "star",
        4 => "flame",
        _ => "wrench",
    };
}

/// <summary>
/// Eine gestaltete Karte (10.12.2026): Rahmen in der Farbe der Kartenart, Kopfband (Kompromiss mit Warnstreifen,
/// Sonderkarte mit Glitzer), Pixel-Symbol im Kästchen, Name, Text und Stufen-Kästchen. Lange Texte werden kleiner
/// gesetzt statt abgeschnitten (für alle Sprachen).
/// </summary>
public partial class CardFace : Control
{
    public static readonly Vector2 CardSize = new(280, 232);
    public const float NameWidth = 196, NameHeight = 58, TextWidth = 256, TextHeight = 108;
    public static readonly int[] NameSizes = { 16, 14, 13, 12 };
    public static readonly int[] TextSizes = { 13, 12, 11 };

    private Panel _frame = null!;
    private Control _band = null!;
    private Label _kind = null!, _family = null!, _name = null!, _text = null!, _stamp = null!;
    private TextureRect _kindIcon = null!, _icon = null!;
    private Panel _iconBox = null!;
    private Control _pips = null!;
    private Control _sparkles = null!;
    private ColorRect _grey = null!;
    private int _shownKind = -2;
    private double _t;

    public override void _Ready()
    {
        Size = CardSize;
        PivotOffset = CardSize / 2f;
        MouseFilter = MouseFilterEnum.Ignore;
        _frame = HudStyle.Panel(this, Vector2.Zero, CardSize, HudStyle.PlateBox());
        _band = new Control { Position = new Vector2(4, 4), Size = new Vector2(CardSize.X - 8, 22), ClipContents = true, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_band);
        _kindIcon = PixelIcons.Rect("star", 1, new Vector2(10, 9));
        AddChild(_kindIcon);
        _kind = HudStyle.Label(this, new Vector2(28, 4), new Vector2(CardSize.X - 36, 22), 12, HudStyle.Ink, HorizontalAlignment.Left, 0);
        // Kartenfamilie rechts im Kopfband (Gutachten 18.12.2026, Punkt 16): Name und wie viele schon genommen sind.
        _family = HudStyle.Label(this, new Vector2(CardSize.X - 112, 6), new Vector2(102, 18), 11, HudStyle.Cream, HorizontalAlignment.Right, 4);

        _iconBox = HudStyle.Panel(this, new Vector2(10, 33), new Vector2(56, 56), HudStyle.PlateBox(shadow: 0));
        _icon = PixelIcons.Rect("star", 4, new Vector2(14, 37));
        AddChild(_icon);
        _name = HudStyle.Label(this, new Vector2(74, 32), new Vector2(NameWidth, NameHeight), NameSizes[0], HudStyle.Cream);
        _name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        AddChild(new ColorRect { Position = new Vector2(10, 96), Size = new Vector2(CardSize.X - 20, 2), Color = new Color(1f, 1f, 1f, 0.15f), MouseFilter = MouseFilterEnum.Ignore });
        _text = HudStyle.Label(this, new Vector2(12, 101), new Vector2(TextWidth, TextHeight), TextSizes[0], new Color(0.93f, 0.9f, 0.98f), HorizontalAlignment.Left, 3);
        _text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _text.VerticalAlignment = VerticalAlignment.Top;
        _pips = new Control { Position = new Vector2(12, CardSize.Y - 20), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_pips);
        _sparkles = new Control { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_sparkles);

        _grey = new ColorRect { Size = CardSize, Color = new Color(0.08f, 0.08f, 0.1f, 0.75f), Visible = false, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_grey);
        _stamp = HudStyle.Label(this, new Vector2(0, 86), new Vector2(CardSize.X, 60), 34, HudStyle.Red, HorizontalAlignment.Center, 6);
        _stamp.PivotOffset = new Vector2(CardSize.X / 2f, 30);
        _stamp.Rotation = -0.22f;
        _stamp.Visible = false;
    }

    /// <summary>
    /// Karte zeigen. <paramref name="def"/> null: gestrichen (Veto). <paramref name="family"/>: Kartenfamilie mit Stand,
    /// z. B. „Drift 2/5“, leer bei Karten ohne Familie.
    /// </summary>
    public void SetCard(CardDefinition? def, int taken, string? evolution = null, string? family = null)
    {
        bool vetoed = def == null;
        _family.Text = vetoed ? "" : family ?? "";
        _grey.Visible = _stamp.Visible = vetoed;
        _stamp.Text = vetoed ? Loc.T("VETOED") : "";
        if (vetoed)
        {
            _frame.AddThemeStyleboxOverride("panel", HudStyle.PlateBox(HudStyle.Dim, new Color(0.15f, 0.15f, 0.17f, 0.9f), 3, 4));
            return;
        }
        int kind = (int)def!.Kind;
        var col = CardLook.KindColor(kind);
        if (kind != _shownKind)
        {
            _shownKind = kind;
            _frame.AddThemeStyleboxOverride("panel", HudStyle.PlateBox(col, CardLook.GroundColor(kind), 3, 4));
            BuildBand(kind, col);
            _iconBox.AddThemeStyleboxOverride("panel", HudStyle.PlateBox(col.Darkened(0.25f), new Color(0f, 0f, 0f, 0.35f), 2, 0));
            _kindIcon.Texture = PixelIcons.Get(CardLook.KindIcon(kind));
            _kind.AddThemeColorOverride("font_color", kind == 1 ? HudStyle.Cream : HudStyle.Ink);
            _kind.AddThemeConstantOverride("outline_size", kind == 1 ? 4 : 0);
            _sparkles.Visible = kind == 3;
            if (kind == 3 && _sparkles.GetChildCount() == 0) BuildSparkles();
        }
        _kind.Text = Loc.T($"KIND_{kind}");
        _icon.Texture = PixelIcons.Get(PixelIcons.ForCard(def.Id));
        Fit(_name, Loc.T(def.NameKey), NameSizes);
        string text = Loc.T(def.TextKey);
        if (!string.IsNullOrEmpty(evolution)) text += "\n" + Loc.F("CARD_EVOLUTION_HINT", evolution);
        Fit(_text, text, TextSizes);
        BuildPips(def.MaxStacks, taken, col);
    }

    /// <summary>Größte Schriftgröße, bei der der Text in seinen Kasten passt.</summary>
    private static void Fit(Label label, string text, int[] sizes)
    {
        label.Text = text;
        var font = label.GetThemeFont("font");
        foreach (int s in sizes)
        {
            label.AddThemeFontSizeOverride("font_size", s);
            if (FitsAt(font, text, label.Size, s)) return;
        }
    }

    /// <summary>Passt der Text bei Schriftgröße <paramref name="size"/> in den Kasten? (auch für den Texte-Test)</summary>
    public static bool FitsAt(Font font, string text, Vector2 box, int size)
    {
        var need = font.GetMultilineStringSize(text, HorizontalAlignment.Left, box.X, size, -1, TextServer.LineBreakFlag.Mandatory | TextServer.LineBreakFlag.WordBound);
        return need.Y <= box.Y && need.X <= box.X + 0.5f;
    }

    private void BuildBand(int kind, Color col)
    {
        foreach (var c in _band.GetChildren()) c.QueueFree();
        _band.AddChild(new ColorRect { Size = _band.Size, Color = col, MouseFilter = MouseFilterEnum.Ignore });
        if (kind == 1)
        {
            // Warnstreifen Gelb/Schwarz für Kompromiss-Karten.
            for (float x = -22; x < _band.Size.X + 22; x += 16)
                _band.AddChild(new Polygon2D { Color = HudStyle.Ink, Polygon = new[] { new Vector2(x, 22), new Vector2(x + 8, 22), new Vector2(x + 30, 0), new Vector2(x + 22, 0) } });
            _band.AddChild(new ColorRect { Position = new Vector2(18, 3), Size = new Vector2(Mathf.Min(_band.Size.X - 30, 190), 16), Color = HudStyle.Ink, MouseFilter = MouseFilterEnum.Ignore });
        }
        else
        {
            // Glanzkante oben, Schattenkante unten.
            _band.AddChild(new ColorRect { Size = new Vector2(_band.Size.X, 3), Color = new Color(1f, 1f, 1f, 0.35f), MouseFilter = MouseFilterEnum.Ignore });
            _band.AddChild(new ColorRect { Position = new Vector2(0, 19), Size = new Vector2(_band.Size.X, 3), Color = new Color(0f, 0f, 0f, 0.25f), MouseFilter = MouseFilterEnum.Ignore });
        }
    }

    private void BuildSparkles()
    {
        // Sonderkarte: ein paar goldene Funken am Rand, die blinken.
        var spots = new[] { new Vector2(258, 34), new Vector2(246, 72), new Vector2(264, 120), new Vector2(18, 200), new Vector2(250, 206), new Vector2(70, 92) };
        foreach (var p in spots)
        {
            var s = new Control { Position = p, MouseFilter = MouseFilterEnum.Ignore };
            s.AddChild(new ColorRect { Position = new Vector2(-1, -4), Size = new Vector2(2, 8), Color = HudStyle.Gold, MouseFilter = MouseFilterEnum.Ignore });
            s.AddChild(new ColorRect { Position = new Vector2(-4, -1), Size = new Vector2(8, 2), Color = HudStyle.Gold, MouseFilter = MouseFilterEnum.Ignore });
            _sparkles.AddChild(s);
        }
    }

    private void BuildPips(int max, int taken, Color col)
    {
        foreach (var c in _pips.GetChildren()) c.QueueFree();
        if (max <= 1) return;
        var label = HudStyle.Label(_pips, new Vector2(0, -3), new Vector2(60, 16), 11, HudStyle.Dim);
        label.Text = Loc.T("CARD_LEVEL");
        float x = label.GetMinimumSize().X + 6;
        for (int i = 0; i < max; i++)
        {
            bool have = i < taken, next = i == taken;
            var box = new StyleBoxFlat { BgColor = have ? col : next ? col with { A = 0.35f } : new Color(0f, 0f, 0f, 0.4f), BorderColor = next ? HudStyle.Cream : col.Darkened(0.3f), AntiAliasing = false };
            box.SetBorderWidthAll(2);
            HudStyle.Panel(_pips, new Vector2(x + i * 16, 0), new Vector2(12, 10), box);
        }
    }

    public override void _Process(double delta)
    {
        if (!_sparkles.Visible) return;
        _t += delta;
        int i = 0;
        foreach (var c in _sparkles.GetChildren())
        {
            if (c is Control s)
            {
                float a = Mathf.Max(0f, Mathf.Sin((float)_t * 3f + i * 1.7f));
                s.Modulate = new Color(1f, 1f, 1f, a);
                s.Scale = Vector2.One * (0.6f + 0.5f * a);
            }
            i++;
        }
    }
}
