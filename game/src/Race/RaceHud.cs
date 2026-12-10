using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Core.Race;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Race;

/// <summary>
/// Anzeige des Rennmodus: Platz und Runde, Sonderkarte mit Glücksrad, Ladung der Sonderwaffe, Heimvorteil,
/// Platzliste, Minikarte, Banner (Countdown, Treffer), Möwen-Sichtschutz, Wagenwahl und Ergebnis.
/// </summary>
public partial class RaceHud : CanvasLayer
{
    private Label _place = null!;
    private Label _lap = null!;
    private Label _item = null!;
    private Label _special = null!;
    private Label _perk = null!;
    private Label _standings = null!;
    private Label _banner = null!;
    private Label _help = null!;
    private Label _screen = null!;
    private ColorRect _dim = null!;
    private ColorRect _chargeFill = null!;
    private ColorRect _perkFill = null!;
    private Panel _itemCard = null!;
    private RaceMiniMap _map = null!;
    private readonly List<Panel> _feathers = new();
    private double _bannerTime;
    private static readonly RaceItem[] RollCycle =
    {
        RaceItem.Espresso, RaceItem.Cream, RaceItem.FizzBomb, RaceItem.Gulls, RaceItem.GnomeCrew, RaceItem.Ticket, RaceItem.Sunscreen,
    };

    public override void _Ready()
    {
        Layer = 5;
        // Möwen-Federn über dem Bild (Treffer der Möwen nimmt die Sicht)
        var rng = new RandomNumberGenerator { Seed = 99 };
        for (int i = 0; i < 9; i++)
        {
            var style = new StyleBoxFlat { BgColor = new Color(1f, 1f, 1f, 0.92f) };
            style.SetCornerRadiusAll(40);
            var p = new Panel
            {
                Position = new Vector2(rng.RandfRange(120, 760), rng.RandfRange(80, 380)),
                Size = new Vector2(rng.RandfRange(90, 170), rng.RandfRange(40, 70)),
                Rotation = rng.RandfRange(-0.6f, 0.6f),
                Visible = false,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            p.AddThemeStyleboxOverride("panel", style);
            AddChild(p);
            _feathers.Add(p);
        }

        _place = MakeLabel(new Vector2(14, 4), 44, new Color(1f, 0.95f, 0.5f));
        _lap = MakeLabel(new Vector2(16, 62), 16, Colors.White);
        _standings = MakeLabel(new Vector2(14, 120), 12, Colors.White);

        _itemCard = new Panel { Position = new Vector2(820, 10), Size = new Vector2(130, 70) };
        var cardStyle = new StyleBoxFlat { BgColor = new Color(0.98f, 0.95f, 0.88f, 0.92f), BorderColor = new Color(0.45f, 0.8f, 1f) };
        cardStyle.SetBorderWidthAll(3);
        cardStyle.SetCornerRadiusAll(8);
        _itemCard.AddThemeStyleboxOverride("panel", cardStyle);
        AddChild(_itemCard);
        _item = MakeLabel(new Vector2(826, 16), 14, new Color(0.2f, 0.15f, 0.25f));
        _item.Size = new Vector2(118, 60);
        _item.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _item.HorizontalAlignment = HorizontalAlignment.Center;
        _item.RemoveThemeColorOverride("font_outline_color");
        _item.AddThemeConstantOverride("outline_size", 0);

        AddChild(new ColorRect { Position = new Vector2(14, 474), Size = new Vector2(220, 12), Color = new Color(0, 0, 0, 0.5f) });
        _chargeFill = new ColorRect { Position = new Vector2(14, 474), Size = new Vector2(0, 12), Color = new Color(1f, 0.62f, 0.78f) };
        AddChild(_chargeFill);
        _special = MakeLabel(new Vector2(14, 452), 12, Colors.White);
        AddChild(new ColorRect { Position = new Vector2(14, 512), Size = new Vector2(220, 8), Color = new Color(0, 0, 0, 0.5f) });
        _perkFill = new ColorRect { Position = new Vector2(14, 512), Size = new Vector2(0, 8), Color = new Color(0.5f, 0.9f, 0.4f) };
        AddChild(_perkFill);
        _perk = MakeLabel(new Vector2(14, 490), 12, new Color(0.75f, 1f, 0.6f));

        // Hilfe zwischen Ladebalken und Minikarte (250 … 780 px), bricht in längeren Sprachen auf zwei Zeilen um.
        _help = MakeLabel(new Vector2(250, 504), 10, new Color(1f, 1f, 1f, 0.8f));
        _help.Size = new Vector2(530, 0);
        _help.AutowrapMode = TextServer.AutowrapMode.WordSmart;

        _map = new RaceMiniMap { Position = new Vector2(960 - 160 - 10, 540 - 140 - 10) };
        AddChild(_map);

        _banner = MakeLabel(new Vector2(30, 150), 30, new Color(1f, 0.9f, 0.3f));
        _banner.Size = new Vector2(900, 120);
        _banner.HorizontalAlignment = HorizontalAlignment.Center;
        _banner.AutowrapMode = TextServer.AutowrapMode.WordSmart;

        _dim = new ColorRect { Color = new Color(0.10f, 0.08f, 0.14f, 0.85f), Visible = false };
        _dim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_dim);
        // Wagenwahl hat bis zu 20 Zeilen: 14 pt auf 880 × 500 (Texte-Check 10.12.2026, vorher 15 pt reichten nicht).
        _screen = MakeLabel(new Vector2(40, 24), 14, Colors.White);
        _screen.Size = new Vector2(880, 500);
        _screen.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _screen.Visible = false;
    }

    public void InitMap(RaceSimulation sim) => _map.Init(sim);

    /// <summary>Großer Bildschirm (Wagenwahl, Ergebnis); null blendet ihn aus und zeigt das Renn-HUD.</summary>
    public void ShowScreen(string? text)
    {
        _dim.Visible = text != null;
        _screen.Visible = text != null;
        if (text != null) _screen.Text = text;
        foreach (var c in new Control[] { _place, _lap, _standings, _itemCard, _item, _special, _perk, _chargeFill, _perkFill, _help, _map })
            c.Visible = text == null;
    }

    public void Flash(string text, double seconds = 1.4)
    {
        _banner.Text = text;
        _bannerTime = seconds;
        _banner.Visible = true;
    }

    public void SetHelp(string text) => _help.Text = text;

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
        }

        _place.Text = $"{me.Place}./{sim.Racers.Count}";
        int lap = Mathf.Clamp(me.Lap, 1, sim.Laps);
        _lap.Text = Loc.F("RACE_LAP", lap, sim.Laps) + $"   {FormatTime(sim.Time)}";

        var sb = new System.Text.StringBuilder();
        foreach (var r in sim.Order)
        {
            string mark = r == me ? "▶ " : "   ";
            sb.Append(mark).Append(r.Place).Append(". ").Append(Loc.T(r.Spec.NameKey));
            if (r.Finished) sb.Append("  ").Append(FormatTime(r.FinishTime));
            sb.Append('\n');
        }
        _standings.Text = sb.ToString();

        if (me.Item == RaceItem.None) _item.Text = Loc.T("RACE_ITEM_EMPTY");
        else if (me.ItemRoll > 0f)
            _item.Text = Loc.T(ItemRoulette.NameKey(RollCycle[(int)(me.ItemRoll * 14f) % RollCycle.Length]));
        else
        {
            _item.Text = Loc.T(ItemRoulette.NameKey(me.Item));
            if (me.Item == RaceItem.Espresso) _item.Text += $" ×{me.ItemCharges}";
        }

        bool ready = me.SpecialCharge >= 1f;
        _special.Text = Loc.T(me.Spec.SpecialKey) + (ready ? "  " + Loc.T("RACE_SPECIAL_READY") : "");
        _chargeFill.Size = new Vector2(220f * me.SpecialCharge, 12);
        _chargeFill.Color = ready && (int)(sim.Time * 6f) % 2 == 0 ? Colors.White : new Color(1f, 0.62f, 0.78f);

        _perk.Text = Loc.T(me.Spec.PerkKey) + (me.OnHomeSurface ? "  ✓" : "");
        _perkFill.Size = new Vector2(220f * me.PerkMeter, 8);

        bool blind = me.BlindTime > 0f;
        foreach (var f in _feathers) f.Visible = blind;
        _map.QueueRedraw();
    }

    /// <summary>Für den Texte-Check: Kartenname bleibt im Kartenfeld, Hilfezeile endet vor der Minikarte.</summary>
    public IEnumerable<string> LayoutIssues()
    {
        if (_item.IsVisibleInTree() && _item.Size.Y > 62f) yield return $"Kartenfeld: „{_item.Text}“ {_item.Size.Y:0} px hoch statt höchstens 62";
        if (_help.IsVisibleInTree() && _help.GetGlobalRect().End.X > 790f) yield return $"Hilfezeile reicht bis x {_help.GetGlobalRect().End.X:0}, Minikarte beginnt bei 790";
        if (_screen.IsVisibleInTree() && _screen.GetGlobalRect().End.Y > 540f) yield return $"Bildschirmtext reicht bis y {_screen.GetGlobalRect().End.Y:0}";
    }

    public static string FormatTime(float t)
    {
        int m = (int)(t / 60f);
        float s = t - m * 60f;
        return $"{m}:{s:00.00}";
    }

    private Label MakeLabel(Vector2 pos, int size, Color color)
    {
        var l = new Label { Position = pos };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", color);
        l.AddThemeColorOverride("font_outline_color", new Color(0.10f, 0.08f, 0.14f));
        l.AddThemeConstantOverride("outline_size", 5);
        AddChild(l);
        return l;
    }
}

/// <summary>Minikarte der Strecke mit Punkten für alle Wagen.</summary>
public partial class RaceMiniMap : Control
{
    private RaceSimulation? _sim;
    private Vector2[] _line = System.Array.Empty<Vector2>();
    private readonly List<Vector2[]> _cuts = new();
    private Rect2 _bounds;

    public void Init(RaceSimulation sim)
    {
        _sim = sim;
        Size = new Vector2(160, 140);
        var pts = new List<Vector2>();
        float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
        for (int i = 0; i <= sim.Track.SampleCount; i += 2)
        {
            var p = sim.Track.Sample(i);
            pts.Add(new Vector2(p.X, p.Y));
            minX = Mathf.Min(minX, p.X); maxX = Mathf.Max(maxX, p.X);
            minY = Mathf.Min(minY, p.Y); maxY = Mathf.Max(maxY, p.Y);
        }
        pts.Add(pts[0]);
        _bounds = new Rect2(minX, minY, maxX - minX, maxY - minY);
        _line = pts.ToArray();
        for (int i = 0; i < _line.Length; i++) _line[i] = Map(_line[i]);
        _cuts.Clear();
        foreach (var sc in sim.Track.Shortcuts)
        {
            var cut = new Vector2[sc.SampleCount];
            for (int i = 0; i < cut.Length; i++) cut[i] = Map(new Vector2(sc.Sample(i).X, sc.Sample(i).Y));
            _cuts.Add(cut);
        }
    }

    private Vector2 Map(Vector2 world)
    {
        float scale = Mathf.Min((Size.X - 16f) / _bounds.Size.X, (Size.Y - 16f) / _bounds.Size.Y);
        return new Vector2(8f, 8f) + (world - _bounds.Position) * scale;
    }

    public override void _Draw()
    {
        if (_sim == null) return;
        DrawRect(new Rect2(Vector2.Zero, Size), new Color(0, 0, 0, 0.35f));
        DrawPolyline(_line, new Color(1f, 1f, 1f, 0.8f), 3f);
        foreach (var cut in _cuts) DrawPolyline(cut, new Color(1f, 0.6f, 0.2f, 0.8f), 2f);
        foreach (var r in _sim.Racers)
        {
            var p = Map(new Vector2(r.Position.X, r.Position.Y));
            DrawCircle(p, r.IsHuman ? 5f : 3.5f, r.IsHuman ? new Color(1f, 0.95f, 0.3f) : RaceCarView.ColorOf(r.Spec.Id));
        }
    }
}
