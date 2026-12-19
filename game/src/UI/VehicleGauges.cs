using System.Collections.Generic;
using Godot;

namespace ZweiAmSteuer.UI;

/// <summary>Werte für die Wagen-Tafel oben links (ein Aufruf mit 10 Hz).</summary>
public readonly record struct GaugeData(
    float Hp, float MaxHp, float Fuel, bool LowFuel, bool Reserve,
    int Level, int Xp, int XpToNext, int Kills, int Enemies, float SpeedKmh,
    string Jump, bool JumpReady, string Drive,
    int DriverPeer, string DriverDevice, int GunnerPeer, string GunnerDevice, bool Solo, bool Relaxed = false);

/// <summary>Eine genommene Karte als Mini-Karte unter der Tafel.</summary>
public readonly record struct TakenCard(string Id, int Kind, int Count);

/// <summary>
/// Wagen-Tafel oben links (10.12.2026, ersetzt die Textzeilen des Prototyps): Lebens-, Tank- und XP-Balken mit
/// Pixel-Symbolen, Erledigt/Gegner/Tempo als Zahlen, Dachsprung und Drift/Turbo, darunter wer fährt und wer schießt
/// und die genommenen Karten als Mini-Karten.
/// </summary>
public partial class VehicleGauges : Control
{
    public const float Width = 236;
    private SegmentBar _hp = null!, _fuel = null!, _xp = null!;
    private TextureRect _heart = null!, _can = null!, _star = null!;
    private Label _level = null!, _kills = null!, _enemies = null!, _speed = null!, _jump = null!, _drive = null!;
    private TextureRect _jumpIcon = null!, _driveIcon = null!;
    private Label _driver = null!, _gunner = null!;
    private TextureRect _driverIcon = null!, _gunnerIcon = null!;
    private Control _cards = null!;
    private Label _tech = null!;
    private double _t;
    private bool _lowHp, _lowFuel, _jumpReady;
    private int _shownLevel = -1;
    private float _levelPunch;
    private string _cardKey = "";

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        HudStyle.Panel(this, Vector2.Zero, new Vector2(Width, 116), HudStyle.PlateBox());

        _heart = Icon("heart", 2, new Vector2(6, 5));
        _hp = Bar(new Vector2(34, 6), new Vector2(Width - 40, 20), HudStyle.Green, 10, 12);
        _can = Icon("fuel", 2, new Vector2(6, 30));
        _fuel = Bar(new Vector2(34, 33), new Vector2(Width - 40, 16), HudStyle.Orange, 4, 11);
        _star = Icon("star", 2, new Vector2(6, 55));
        _star.PivotOffset = new Vector2(12, 12);
        _level = HudStyle.Label(this, new Vector2(4, 58), new Vector2(28, 20), 12, HudStyle.Cream, HorizontalAlignment.Center, 4);
        _xp = Bar(new Vector2(34, 57), new Vector2(Width - 40, 16), HudStyle.Sky, 0, 11);

        // Zahlenreihe: Erledigt, Gegner auf dem Feld, Tempo.
        Icon("skull", 1, new Vector2(8, 80));
        _kills = Trimmed(HudStyle.Label(this, new Vector2(23, 77), new Vector2(56, 18), 13, HudStyle.Cream));
        Icon("zombie", 1, new Vector2(84, 80));
        _enemies = HudStyle.Label(this, new Vector2(99, 77), new Vector2(50, 18), 13, HudStyle.Mint);
        Icon("speed", 1, new Vector2(152, 80));
        _speed = Trimmed(HudStyle.Label(this, new Vector2(167, 77), new Vector2(66, 18), 13, HudStyle.Cream));

        _jumpIcon = Icon("jump", 1, new Vector2(8, 98));
        _jump = Trimmed(HudStyle.Label(this, new Vector2(23, 95), new Vector2(Width - 28, 18), 11, HudStyle.Dim));

        // Drift und Turbo: eigene Marke rechts neben der Tafel, nur solange sie laufen.
        _drivePlate = HudStyle.Panel(this, new Vector2(Width + 6, 4), new Vector2(116, 24), HudStyle.PlateBox(HudStyle.Gold));
        _driveIcon = Icon("flame", 1, new Vector2(Width + 12, 10));
        _drive = Trimmed(HudStyle.Label(this, new Vector2(Width + 28, 7), new Vector2(150, 18), 12, HudStyle.Gold));

        // Sitzplätze unter der Tafel.
        _driverIcon = Icon("wheel", 1, new Vector2(4, 123));
        _driver = Trimmed(HudStyle.Label(this, new Vector2(19, 120), new Vector2(Width - 16, 18), 11, HudStyle.P1));
        _gunnerIcon = Icon("crosshair", 1, new Vector2(4, 139));
        _gunner = Trimmed(HudStyle.Label(this, new Vector2(19, 136), new Vector2(Width - 16, 18), 11, HudStyle.P2));

        _cards = new Control { Position = new Vector2(0, 158), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_cards);
        _tech = HudStyle.Label(this, new Vector2(0, 216), new Vector2(Width + 80, 16), 10, HudStyle.Dim);
        _tech.Visible = false;
    }

    private Panel _drivePlate = null!;

    /// <summary>Feste Breite: zu lange Texte enden mit „…“ (und der Texte-Test meldet sie).</summary>
    private static Label Trimmed(Label l)
    {
        l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        return l;
    }

    private TextureRect Icon(string name, int scale, Vector2 pos)
    {
        var r = PixelIcons.Rect(name, scale, pos);
        AddChild(r);
        return r;
    }

    private SegmentBar Bar(Vector2 pos, Vector2 size, Color color, int segments, int font)
    {
        var b = new SegmentBar(size, color, segments, font) { Position = pos };
        AddChild(b);
        return b;
    }

    public void Set(in GaugeData d)
    {
        float hp01 = d.Hp / Mathf.Max(1f, d.MaxHp);
        _hp.SetSegments(Mathf.RoundToInt(d.MaxHp / 10f));
        _hp.SetValue(hp01);
        _hp.Text = $"{d.Hp:0}/{d.MaxHp:0}";
        _hp.FillColor = hp01 > 0.5f ? HudStyle.Green : hp01 > 0.25f ? HudStyle.Gold : HudStyle.Red;
        _lowHp = hp01 <= 0.25f;

        _fuel.SetValue(d.Fuel);
        _fuel.Text = d.Reserve ? Loc.T("HUD_GAUGE_RESERVE") : $"{d.Fuel * 100f:0} %";
        _lowFuel = d.LowFuel || d.Reserve;
        if (!_lowFuel) { _fuel.FillColor = HudStyle.Orange; _can.Modulate = Colors.White; }

        if (d.Level != _shownLevel)
        {
            if (_shownLevel >= 0) _levelPunch = 1f;
            _shownLevel = d.Level;
        }
        _level.Text = d.Level.ToString();
        _xp.SetValue(d.Xp / (float)Mathf.Max(1, d.XpToNext));
        _xp.Text = Loc.F("HUD_GAUGE_XP", d.Xp, d.XpToNext);

        _kills.Text = d.Kills.ToString("N0");
        _enemies.Text = d.Enemies.ToString();
        _speed.Text = Loc.F("HUD_GAUGE_SPEED", d.SpeedKmh.ToString("0"));

        _jump.Text = d.Jump;
        _jumpReady = d.JumpReady;
        if (!_jumpReady) { _jump.Modulate = Colors.White; _jumpIcon.Modulate = new Color(1f, 1f, 1f, 0.45f); }
        _drive.Text = d.Drive;
        _drive.Visible = _driveIcon.Visible = _drivePlate.Visible = d.Drive.Length > 0;
        if (_drive.Visible) _drivePlate.Size = new Vector2(Mathf.Min(_drive.GetThemeFont("font").GetStringSize(d.Drive, HorizontalAlignment.Left, -1, 12).X, 150f) + 30f, 24);

        // Gutachten 18.12.2026: „Solo entspannt“ hieß hier noch „Solo-Doppelsteuerung“.
        _driver.Text = d.Solo ? Loc.F(d.Relaxed ? "HUD_SEAT_SOLO_RELAXED" : "HUD_SEAT_SOLO", d.DriverDevice) : Loc.F("HUD_SEAT_DRIVER", d.DriverPeer, d.DriverDevice);
        _gunner.Text = d.Solo ? "" : Loc.F("HUD_SEAT_GUNNER", d.GunnerPeer, d.GunnerDevice);
        _gunner.Visible = _gunnerIcon.Visible = !d.Solo;
        _driver.AddThemeColorOverride("font_color", d.DriverPeer == 2 ? HudStyle.P2 : HudStyle.P1);
        _gunner.AddThemeColorOverride("font_color", d.GunnerPeer == 1 ? HudStyle.P1 : HudStyle.P2);
    }

    /// <summary>Technik-Zeile (Gegner, Projektile, FPS, Rechenzeit), nur in Entwickler-Builds.</summary>
    public void SetTech(string text)
    {
        _tech.Visible = text.Length > 0;
        _tech.Text = text;
        _tech.Position = new Vector2(0, 160 + _cardRows * 38);
    }

    private int _cardRows;

    /// <summary>Genommene Karten als Mini-Karten (Symbol, Farbe der Kartenart, Stufe). Höchstens zwei Reihen.</summary>
    public void SetCards(IReadOnlyList<TakenCard> cards)
    {
        string key = string.Join(",", System.Linq.Enumerable.Select(cards, c => $"{c.Id}:{c.Count}"));
        if (key == _cardKey) return;
        _cardKey = key;
        foreach (var c in _cards.GetChildren()) c.QueueFree();
        const int perRow = 7, max = perRow * 2;
        _cardRows = cards.Count == 0 ? 0 : cards.Count > perRow ? 2 : 1;
        for (int i = 0; i < cards.Count && i < max; i++)
        {
            var c = cards[i];
            var pos = new Vector2(i % perRow * 34, i / perRow * 38);
            if (i == max - 1 && cards.Count > max)
            {
                HudStyle.Panel(_cards, pos, new Vector2(30, 34), HudStyle.PlateBox(HudStyle.Dim, border: 2, shadow: 2));
                HudStyle.Label(_cards, pos, new Vector2(30, 34), 12, HudStyle.Cream, HorizontalAlignment.Center).Text = $"+{cards.Count - max + 1}";
                break;
            }
            var col = CardLook.KindColor(c.Kind);
            HudStyle.Panel(_cards, pos, new Vector2(30, 34), HudStyle.PlateBox(col, new Color(0.16f, 0.12f, 0.24f, 0.9f), 2, 2));
            var icon = PixelIcons.Rect(PixelIcons.ForCard(c.Id), 2, pos + new Vector2(3, 4));
            _cards.AddChild(icon);
            if (c.Count > 1)
            {
                var badge = HudStyle.Label(_cards, pos + new Vector2(14, 20), new Vector2(18, 14), 10, HudStyle.Cream, HorizontalAlignment.Right, 3);
                badge.Text = $"×{c.Count}";
            }
        }
    }

    /// <summary>Für Tests: Text der Lebensanzeige und Zahl der Mini-Karten.</summary>
    public string HpText => _hp.Text;
    public string FuelText => _fuel.Text;
    public int CardCount => _cardKey.Length == 0 ? 0 : _cardKey.Split(',').Length;

    public override void _Process(double delta)
    {
        _t += delta;
        float blink = 0.5f + 0.5f * Mathf.Sin((float)_t * 9f);
        _heart.Scale = _lowHp ? Vector2.One * (1f + 0.12f * blink) : Vector2.One;
        _heart.PivotOffset = new Vector2(12, 12);
        if (_lowFuel)
        {
            _fuel.FillColor = HudStyle.Orange.Lerp(HudStyle.Red, blink);
            _can.Modulate = Colors.White.Lerp(new Color(1f, 0.4f, 0.4f), blink);
        }
        if (_jumpReady)
        {
            _jump.Modulate = Colors.White.Lerp(new Color(0.6f, 1f, 1f), blink);
            _jumpIcon.Modulate = Colors.White;
        }
        if (_levelPunch > 0f)
        {
            _levelPunch = Mathf.Max(0f, _levelPunch - (float)delta * 2.5f);
            _star.Scale = Vector2.One * (1f + 0.5f * _levelPunch);
            _star.Rotation = 0.6f * _levelPunch;
        }
    }
}
