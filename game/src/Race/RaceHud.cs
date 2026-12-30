using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Core.Race;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Race;

/// <summary>
/// Anzeige für einen Wagen im Rennen, im Tafel-Look des Hauptspiels (<see cref="HudStyle"/>): Platz, Runde, Zeit,
/// Platzliste, Sonderkarte mit Glücksrad, Sonderwaffe, Heimvorteil, Magazin des Schützen, Minikarte, Banner und
/// Möwen-Sichtschutz. Zu zweit in zwei Wagen gibt es zwei davon in halber Breite; dann fehlt die Platzliste.
/// </summary>
public partial class RaceHud : Control
{
    private const float Height = 540f;
    /// <summary>So lange nach dem Start steht die Tastenhilfe im Bild, danach stört sie nur.</summary>
    private const float HelpSeconds = 12f;

    private readonly float _width;
    private readonly bool _compact;
    private readonly bool _shots;
    private Label _place = null!, _of = null!, _lap = null!, _time = null!, _item = null!, _banner = null!, _help = null!;
    private Panel _helpPlate = null!, _itemPlate = null!;
    private TextureRect _itemIcon = null!;
    private StyleBoxFlat _itemStyle = null!;
    private SegmentBar _special = null!, _perk = null!;
    private SegmentBar? _ammo;
    private RaceMiniMap _map = null!;
    private readonly List<(ColorRect Row, ColorRect Swatch, Label Place, Label Name)> _standings = new();
    private readonly List<Panel> _feathers = new();
    private double _bannerTime;
    private float _wrongWay;
    private int _lastPlace;
    private float _placePulse;

    private static readonly RaceItem[] RollCycle =
    {
        RaceItem.Espresso, RaceItem.Cream, RaceItem.FizzBomb, RaceItem.Gulls, RaceItem.GnomeCrew, RaceItem.Ticket, RaceItem.Sunscreen,
    };

    /// <param name="width">960 oder 480 (geteilter Bildschirm).</param>
    /// <param name="shots">Sitzt ein Schütze am Turm? Dann mit Magazin.</param>
    public RaceHud(float width, bool shots)
    {
        _width = width;
        _compact = width < 700f;
        _shots = shots;
        Size = new Vector2(width, Height);
        ClipContents = true;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>Symbol einer Sonderkarte.</summary>
    public static string IconOf(RaceItem item) => item switch
    {
        RaceItem.Espresso => "espresso",
        RaceItem.Cream => "cone",
        RaceItem.FizzBomb => "candy",
        RaceItem.Gulls => "gull",
        RaceItem.GnomeCrew => "gnome",
        RaceItem.Ticket => "letter",
        RaceItem.Sunscreen => "shield",
        _ => "star",
    };

    public override void _Ready()
    {
        // Möwen-Federn über dem Bild (Treffer der Möwen nimmt die Sicht)
        var rng = new RandomNumberGenerator { Seed = 99 };
        for (int i = 0; i < 9; i++)
        {
            var style = new StyleBoxFlat { BgColor = new Color(1f, 1f, 1f, 0.92f) };
            style.SetCornerRadiusAll(40);
            var p = HudStyle.Panel(this, new Vector2(rng.RandfRange(0.12f, 0.78f) * _width, rng.RandfRange(80, 380)), new Vector2(rng.RandfRange(90, 170), rng.RandfRange(40, 70)), style);
            p.Rotation = rng.RandfRange(-0.6f, 0.6f);
            p.Visible = false;
            _feathers.Add(p);
        }

        HudStyle.Panel(this, new Vector2(8, 8), new Vector2(PlateWidth, 56), HudStyle.PlateBox());
        _place = HudStyle.Label(this, new Vector2(12, 8), new Vector2(46, 56), 38, HudStyle.Gold, HorizontalAlignment.Center, 6);
        _place.PivotOffset = new Vector2(23, 28);
        _of = HudStyle.Label(this, new Vector2(57, 30), new Vector2(26, 24), 14, HudStyle.Dim);
        _lap = HudStyle.Label(this, new Vector2(84, 11), new Vector2(PlateWidth - 82, 24), 13, HudStyle.Cream);
        _time = HudStyle.Label(this, new Vector2(84, 34), new Vector2(PlateWidth - 82, 24), 15, HudStyle.Mint);
        if (!_compact)
        {
            HudStyle.Panel(this, new Vector2(8, 70), new Vector2(PlateWidth, 6 * 16 + 8), HudStyle.PlateBox(HudStyle.Dim, border: 1, shadow: 2));
            for (int i = 0; i < 6; i++)
            {
                float y = 74 + i * 16;
                var row = Rect(new Vector2(10, y), new Vector2(PlateWidth - 4, 16), new Color(HudStyle.Gold, 0.28f));
                var place = HudStyle.Label(this, new Vector2(12, y), new Vector2(16, 16), 11, HudStyle.Dim, HorizontalAlignment.Right, 3);
                var swatch = Rect(new Vector2(32, y + 4), new Vector2(8, 8), Colors.White);
                var name = HudStyle.Label(this, new Vector2(45, y), new Vector2(PlateWidth - 41, 16), 11, HudStyle.Cream, outline: 3);
                name.ClipText = true;
                _standings.Add((row, swatch, place, name));
            }
        }

        _itemStyle = HudStyle.PlateBox(HudStyle.Sky, border: 3);
        _itemPlate = HudStyle.Panel(this, new Vector2(_width - 8 - ItemWidth, 8), new Vector2(ItemWidth, 88), _itemStyle);
        _itemIcon = PixelIcons.Rect("star", 4, new Vector2(_width - 8 - ItemWidth + (ItemWidth - 48) / 2f, 13));
        AddChild(_itemIcon);
        _item = HudStyle.Label(this, new Vector2(_width - 8 - ItemWidth + 4, 60), new Vector2(ItemWidth - 8, 34), 10, HudStyle.Cream, HorizontalAlignment.Center, 3);
        _item.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _item.AddThemeConstantOverride("line_spacing", -2);

        int rows = _shots ? 3 : 2;
        float bottom = Height - 8 - (rows * 21 + 7);
        HudStyle.Panel(this, new Vector2(8, bottom), new Vector2(BarWidth + 34, rows * 21 + 7), HudStyle.PlateBox());
        float line = bottom + 5;
        if (_shots)
        {
            AddChild(PixelIcons.Rect("crosshair", 1, new Vector2(14, line + 2)));
            _ammo = Bar(new SegmentBar(new Vector2(BarWidth, 17), HudStyle.Pink, RaceSimulation.ShotMagazine, 10), line);
            line += 21;
        }
        AddChild(PixelIcons.Rect("bolt", 1, new Vector2(14, line + 2)));
        _special = Bar(new SegmentBar(new Vector2(BarWidth, 17), HudStyle.Orange, 0, 10), line);
        line += 21;
        AddChild(PixelIcons.Rect("star", 1, new Vector2(14, line + 2)));
        _perk = Bar(new SegmentBar(new Vector2(BarWidth, 17), HudStyle.Green, 0, 10), line);

        var mapSize = _compact ? new Vector2(112, 98) : new Vector2(160, 140);
        _map = new RaceMiniMap { Size = mapSize, Position = new Vector2(_width - 8 - mapSize.X, Height - 8 - mapSize.Y) };
        AddChild(_map);

        _banner = HudStyle.Label(this, new Vector2(20, 118), new Vector2(_width - 40, 84), _compact ? 22 : 30, HudStyle.Gold, HorizontalAlignment.Center, 7);
        _banner.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _banner.Visible = false;

        float helpWidth = Mathf.Min(_width - 24, 612);
        _helpPlate = HudStyle.Panel(this, new Vector2((_width - helpWidth) / 2f, HelpTop), new Vector2(helpWidth, HelpHeight), HudStyle.PlateBox(HudStyle.Dim, border: 1, shadow: 2));
        _help = HudStyle.Label(_helpPlate, new Vector2(8, 2), new Vector2(helpWidth - 16, HelpHeight - 4), 11, HudStyle.Cream, HorizontalAlignment.Center, 3);
        _help.AutowrapMode = TextServer.AutowrapMode.WordSmart;
    }

    internal const float ItemWidth = 96f;
    internal const float BarWidth = 186f;
    internal float PlateWidth => _compact ? 170f : 186f;
    /// <summary>Countdown groß, Einblendungen normal.</summary>
    private void SetBannerSize(int size)
    {
        if (_bannerSize == size) return;
        _bannerSize = size;
        _banner.AddThemeFontSizeOverride("font_size", size);
    }

    private int _bannerSize;

    /// <summary>Lange Wagennamen (Portugiesisch, Spanisch) kleiner statt abgeschnitten.</summary>
    private static void SetName(Label l, string text)
    {
        if (l.Text == text) return;
        l.Text = text;
        int size = 11;
        while (size > 8 && l.GetThemeFont("font").GetStringSize(text, HorizontalAlignment.Left, -1, size).X > l.Size.X - 2) size--;
        l.AddThemeFontSizeOverride("font_size", size);
    }

    private float HelpHeight => _compact ? 62f : 42f;
    private float HelpTop => _compact ? 366f : 398f;

    private SegmentBar Bar(SegmentBar bar, float y)
    {
        bar.Position = new Vector2(32, y);
        AddChild(bar);
        return bar;
    }

    private ColorRect Rect(Vector2 pos, Vector2 size, Color color)
    {
        var r = new ColorRect { Position = pos, Size = size, Color = color, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(r);
        return r;
    }

    public void InitMap(RaceSimulation sim) => _map.Init(sim);

    public void Flash(string text, double seconds = 1.4)
    {
        _banner.Text = text;
        SetBannerSize(_compact ? 22 : 30);
        _bannerTime = seconds;
        _banner.Visible = true;
    }

    public void SetHelp(string text) => _help.Text = text;

    /// <summary>Für den Texte-Check: Hilfe unabhängig von der Rennzeit zeigen.</summary>
    internal bool HelpAlways { get; set; }

    public void Update(RaceSimulation sim, Racer me, double delta)
    {
        _bannerTime -= delta;
        if (_bannerTime <= 0) _banner.Visible = false;
        if (sim.Phase == RacePhase.Countdown)
        {
            int n = (int)Mathf.Ceil(sim.CountdownLeft);
            _banner.Text = n > 0 ? n.ToString() : Loc.T("RACE_GO");
            _banner.Visible = true;
            _bannerTime = 0.3;
            SetBannerSize(_compact ? 56 : 76);
        }
        _helpPlate.Visible = HelpAlways || sim.Phase == RacePhase.Countdown || sim.Time < HelpSeconds;

        if (_lastPlace != 0 && me.Place < _lastPlace) _placePulse = 1f; // Überholt: Zahl hüpft kurz
        _lastPlace = me.Place;
        _placePulse = Mathf.Max(0f, _placePulse - (float)delta * 3f);
        _place.Scale = Vector2.One * (1f + 0.35f * _placePulse);
        _place.Text = me.Place + ".";
        _place.AddThemeColorOverride("font_color", me.Place switch { 1 => HudStyle.Gold, 2 => new Color(0.86f, 0.88f, 0.95f), 3 => HudStyle.Orange, _ => HudStyle.Cream });
        _of.Text = "/" + sim.Racers.Count;
        _lap.Text = Loc.F("RACE_LAP", Mathf.Clamp(me.Lap, 1, sim.Laps), sim.Laps);
        _time.Text = FormatTime(me.Finished ? me.FinishTime : sim.Time);

        for (int i = 0; i < _standings.Count && i < sim.Order.Count; i++)
        {
            var r = sim.Order[i];
            var (row, swatch, place, name) = _standings[i];
            row.Visible = r.IsHuman;
            place.Text = r.Place.ToString();
            swatch.Color = RaceCarView.ColorOf(r.Spec.Id);
            SetName(name, Loc.T(r.Spec.NameKey));
            name.Modulate = r.Finished ? new Color(1f, 1f, 1f, 0.6f) : Colors.White;
        }

        UpdateItem(sim, me);
        bool ready = me.SpecialCharge >= 1f;
        _special.Text = Loc.T(me.Spec.SpecialKey);
        _special.SetValue(me.SpecialCharge);
        _special.FillColor = ready ? ((int)(sim.Time * 6f) % 2 == 0 ? HudStyle.Gold : HudStyle.Orange) : HudStyle.Orange.Darkened(0.25f);
        _perk.Text = Loc.T(me.Spec.PerkKey);
        // Heimvorteil ohne Vorrat (Sandkönig, Prachtallee …): voll, solange der Wagen auf seinem Boden fährt.
        _perk.SetValue(me.Spec.Perk == HomePerk.GrassCatcher ? me.PerkMeter : me.OnHomeSurface ? 1f : me.PerkMeter);
        _perk.FillColor = me.OnHomeSurface ? HudStyle.Green : HudStyle.Green.Darkened(0.3f);
        if (_ammo != null)
        {
            bool reload = me.ReloadTime > 0f;
            _ammo.SetValue(reload ? 1f - me.ReloadTime / RaceSimulation.ShotReloadTime : me.Ammo / (float)RaceSimulation.ShotMagazine);
            _ammo.FillColor = reload ? HudStyle.Dim : HudStyle.Pink;
            _ammo.Text = reload ? Loc.T("RACE_RELOAD") : $"{me.Ammo}/{RaceSimulation.ShotMagazine}";
        }

        // Falsche Richtung: Nase und Tempo gegen die Strecke, länger als einen Dreher.
        bool wrong = sim.Phase == RacePhase.Running && !me.Finished && !me.OnShortcut && !me.Disabled && me.Model.Speed > 4f
                     && System.Numerics.Vector2.Dot(me.Velocity, sim.Track.DirectionAt(me.S)) < -3f && System.Numerics.Vector2.Dot(me.Forward, sim.Track.DirectionAt(me.S)) < -0.3f;
        _wrongWay = wrong ? _wrongWay + (float)delta : 0f;
        if (_wrongWay > 0.8f) Flash(Loc.T("RACE_WRONG_WAY"), 0.3);

        bool blind = me.BlindTime > 0f;
        foreach (var f in _feathers) f.Visible = blind;
        _map.QueueRedraw();
    }

    private void UpdateItem(RaceSimulation sim, Racer me)
    {
        bool none = me.Item == RaceItem.None;
        var shown = none ? RaceItem.None : me.ItemRoll > 0f ? RollCycle[(int)(me.ItemRoll * 14f) % RollCycle.Length] : me.Item;
        _itemIcon.Visible = !none;
        _itemStyle.BorderColor = none ? HudStyle.Dim : me.ItemRoll > 0f ? HudStyle.Violet : HudStyle.Gold;
        _item.Position = _item.Position with { Y = none ? 12 : 63 };
        _item.Size = new Vector2(ItemWidth - 8, none ? 80 : 30);
        if (none) { _item.Text = Loc.T("RACE_ITEM_EMPTY"); return; }
        _itemIcon.Texture = PixelIcons.Get(IconOf(shown));
        _item.Text = Loc.T(ItemRoulette.NameKey(shown)) + (me.ItemRoll <= 0f && me.Item == RaceItem.Espresso ? $" ×{me.ItemCharges}" : "");
    }

    /// <summary>Für den Texte-Check: Texte bleiben in ihren Tafeln.</summary>
    public IEnumerable<string> LayoutIssues()
    {
        if (!IsVisibleInTree()) yield break;
        float itemMax = _itemIcon.Visible ? 32f : 82f;
        if (_item.Size.Y > itemMax) yield return $"Kartenfeld: „{_item.Text}“ {_item.Size.Y:0} px hoch statt höchstens {itemMax:0}";
        if (_help.IsVisibleInTree() && _help.Size.Y > HelpHeight) yield return $"Hilfe {_help.Size.Y:0} px hoch, Tafel {HelpHeight:0}";
        if (_lap.Size.X > PlateWidth - 80) yield return $"Rundenzeile „{_lap.Text}“ {_lap.Size.X:0} px breit";
    }

    public static string FormatTime(float t)
    {
        int m = (int)(t / 60f);
        float s = t - m * 60f;
        return $"{m}:{s.ToString("00.00", System.Globalization.CultureInfo.InvariantCulture)}";
    }
}

/// <summary>Minikarte der Strecke mit Punkten für alle Wagen.</summary>
public partial class RaceMiniMap : Control
{
    private RaceSimulation? _sim;
    private RaceTrack? _track;
    private Vector2[] _line = System.Array.Empty<Vector2>();
    private readonly List<Vector2[]> _cuts = new();
    private Rect2 _bounds;

    public void Init(RaceSimulation sim)
    {
        _sim = sim;
        Show(sim.Track);
    }

    /// <summary>Nur die Strecke, ohne Wagen (Auswahl).</summary>
    public void Show(RaceTrack track)
    {
        MouseFilter = MouseFilterEnum.Ignore;
        _track = track;
        var pts = new List<Vector2>();
        float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
        for (int i = 0; i <= track.SampleCount; i += 2)
        {
            var p = track.Sample(i);
            pts.Add(new Vector2(p.X, p.Y));
            minX = Mathf.Min(minX, p.X); maxX = Mathf.Max(maxX, p.X);
            minY = Mathf.Min(minY, p.Y); maxY = Mathf.Max(maxY, p.Y);
        }
        pts.Add(pts[0]);
        _bounds = new Rect2(minX, minY, maxX - minX, maxY - minY);
        _line = pts.ToArray();
        for (int i = 0; i < _line.Length; i++) _line[i] = Map(_line[i]);
        _cuts.Clear();
        foreach (var sc in track.Shortcuts)
        {
            var cut = new Vector2[sc.SampleCount];
            for (int i = 0; i < cut.Length; i++) cut[i] = Map(new Vector2(sc.Sample(i).X, sc.Sample(i).Y));
            _cuts.Add(cut);
        }
        QueueRedraw();
    }

    private Vector2 Map(Vector2 world)
    {
        float scale = Mathf.Min((Size.X - 20f) / _bounds.Size.X, (Size.Y - 20f) / _bounds.Size.Y);
        return Size / 2f + (world - _bounds.GetCenter()) * scale;
    }

    public override void _Draw()
    {
        if (_track == null) return;
        DrawRect(new Rect2(Vector2.Zero, Size), HudStyle.Plate);
        DrawRect(new Rect2(Vector2.Zero, Size), HudStyle.Rim, filled: false, width: 2f);
        foreach (var cut in _cuts) DrawPolyline(cut, HudStyle.Orange, 2f);
        DrawPolyline(_line, HudStyle.Ink, 6f);
        DrawPolyline(_line, HudStyle.Cream, 3f);
        // Startlinie quer zur Strecke
        var side = (_line[1] - _line[0]).Normalized().Orthogonal() * 6f;
        DrawLine(_line[0] - side, _line[0] + side, HudStyle.Red, 3f);
        if (_sim == null) return;
        // Computer zuerst, Menschen obendrauf mit Rand.
        foreach (var r in _sim.Racers)
            if (!r.IsHuman) DrawRect(new Rect2(Map(new Vector2(r.Position.X, r.Position.Y)) - Vector2.One * 3f, Vector2.One * 6f), RaceCarView.ColorOf(r.Spec.Id));
        foreach (var r in _sim.Racers)
        {
            if (!r.IsHuman) continue;
            var p = Map(new Vector2(r.Position.X, r.Position.Y));
            DrawRect(new Rect2(p - Vector2.One * 5f, Vector2.One * 10f), HudStyle.Ink);
            DrawRect(new Rect2(p - Vector2.One * 4f, Vector2.One * 8f), r.Index == 0 ? HudStyle.Gold : HudStyle.P2);
        }
    }
}
