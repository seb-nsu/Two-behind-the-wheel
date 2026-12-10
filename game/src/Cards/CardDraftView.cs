using Godot;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Cards;

/// <summary>
/// Anzeige der Kartenwahl (Aufgabe 1.16): drei Karten, Cursor und Stimmen beider Spieler, gestrichene Karten,
/// Countdown, Kapitäns-Token und Veto-Stand. Liest nur den <see cref="CardDraft"/>-Zustand (lokal oder vom Host).
/// </summary>
public partial class CardDraftView : CanvasLayer
{
    private static readonly Color[] KindColors =
    {
        new(0.85f, 0.9f, 1f),     // Standard: weiß/blau
        new(0.95f, 0.8f, 0.1f),   // Kompromiss: gelb/schwarz
        new(0.35f, 0.85f, 0.4f),  // Duo: grün
        new(0.75f, 0.45f, 0.95f), // Sonderkarte: gold/lila
        new(1f, 0.55f, 0.1f),     // Evolution: orange-gold
    };
    private static readonly Color P1 = new(1f, 0.35f, 0.4f);
    private static readonly Color P2 = new(0.35f, 0.7f, 1f);

    private readonly Panel[] _panels = new Panel[3];
    private readonly Label[] _kind = new Label[3], _name = new Label[3], _text = new Label[3];
    private readonly Label[] _top = new Label[3], _bottom = new Label[3], _veto = new Label[3];
    private Label _title = null!, _info = null!, _help = null!;
    private Control _root = null!;

    public override void _Ready()
    {
        Layer = 5;
        _root = new Control { Size = new Vector2(960, 540), MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(_root);
        _root.AddChild(new ColorRect { Color = new Color(0f, 0f, 0.05f, 0.45f), Size = new Vector2(960, 540), MouseFilter = Control.MouseFilterEnum.Ignore });
        _title = MakeLabel(_root, new Vector2(0, 70), new Vector2(960, 30), 22, HorizontalAlignment.Center);
        _info = MakeLabel(_root, new Vector2(0, 100), new Vector2(960, 20), 12, HorizontalAlignment.Center);
        _help = MakeLabel(_root, new Vector2(0, 420), new Vector2(960, 20), 12, HorizontalAlignment.Center);

        for (int s = 0; s < 3; s++)
        {
            float x = 480 - 3 * 135 + s * 270 + 5;
            var panel = new Panel { Position = new Vector2(x, 150), Size = new Vector2(260, 210) };
            _root.AddChild(panel);
            _panels[s] = panel;
            _kind[s] = MakeLabel(panel, new Vector2(10, 8), new Vector2(240, 18), 11, HorizontalAlignment.Left);
            _name[s] = MakeLabel(panel, new Vector2(10, 28), new Vector2(240, 48), 17, HorizontalAlignment.Left);
            _name[s].AutowrapMode = TextServer.AutowrapMode.WordSmart;
            _text[s] = MakeLabel(panel, new Vector2(10, 82), new Vector2(240, 120), 12, HorizontalAlignment.Left);
            _text[s].AutowrapMode = TextServer.AutowrapMode.WordSmart;
            _veto[s] = MakeLabel(panel, new Vector2(0, 80), new Vector2(260, 40), 30, HorizontalAlignment.Center);
            _veto[s].Modulate = new Color(1f, 0.2f, 0.2f);
            _top[s] = MakeLabel(_root, new Vector2(x, 126), new Vector2(260, 20), 14, HorizontalAlignment.Center);
            _top[s].Modulate = P1;
            _bottom[s] = MakeLabel(_root, new Vector2(x, 364), new Vector2(260, 20), 14, HorizontalAlignment.Center);
            _bottom[s].Modulate = P2;
        }
        Visible = false;
    }

    private static Label MakeLabel(Control parent, Vector2 pos, Vector2 size, int fontSize, HorizontalAlignment align)
    {
        var l = new Label { Position = pos, Size = size, HorizontalAlignment = align, MouseFilter = Control.MouseFilterEnum.Ignore };
        l.AddThemeFontSizeOverride("font_size", fontSize);
        l.AddThemeColorOverride("font_outline_color", Colors.Black);
        l.AddThemeConstantOverride("outline_size", 4);
        parent.AddChild(l);
        return l;
    }

    /// <summary>Fotomodus (Plan 3.23): Kartenwahl nicht zeigen, auch wenn sie läuft.</summary>
    public bool Suppressed { get; set; }

    public void Show(CardDraft draft, CardPool pool)
    {
        Visible = draft.Active && !Suppressed;
        if (!draft.Active) return;
        _title.Text = Loc.F("DRAFT_TITLE", draft.TimeLeft.ToString("0.0"));
        _info.Text = draft.Solo
            ? Loc.T("DRAFT_SOLO")
            : $"{Loc.F("DRAFT_CAPTAIN", draft.Captain + 1)}   ·   {Loc.F("DRAFT_VETOS", YesNo(draft.VetoAvailable(0)), YesNo(draft.VetoAvailable(1)))}";
        _help.Text = Loc.T("DRAFT_HELP");

        for (int s = 0; s < 3; s++)
        {
            int card = draft.Offer[s];
            var panel = _panels[s];
            var def = card >= 0 && card < pool.Count ? pool[card] : null;
            panel.Visible = true;
            var style = new StyleBoxFlat
            {
                BgColor = def == null ? new Color(0.2f, 0.2f, 0.2f, 0.8f) : new Color(0.08f, 0.08f, 0.1f, 0.92f),
                BorderColor = def == null ? Colors.DimGray : KindColors[(int)def.Kind],
                BorderWidthLeft = 4, BorderWidthRight = 4, BorderWidthTop = 4, BorderWidthBottom = 4,
                CornerRadiusTopLeft = 8, CornerRadiusTopRight = 8, CornerRadiusBottomLeft = 8, CornerRadiusBottomRight = 8,
            };
            panel.AddThemeStyleboxOverride("panel", style);
            _veto[s].Text = def == null ? Loc.T("VETOED") : "";
            _kind[s].Text = def == null ? "" : Loc.T($"KIND_{(int)def.Kind}");
            _kind[s].Modulate = def == null ? Colors.White : KindColors[(int)def.Kind];
            _name[s].Text = def == null ? "" : Loc.T(def.NameKey);
            _text[s].Text = def == null ? "" : Loc.T(def.TextKey) + (def.MaxStacks > 1 ? $"\n({pool.TakenCount(card)}/{def.MaxStacks})" : "");

            bool p1Here = draft.CursorOf(0) == s, p2Here = !draft.Solo && draft.CursorOf(1) == s;
            bool p1Vote = draft.VoteOf(0) == s, p2Vote = !draft.Solo && draft.VoteOf(1) == s;
            _top[s].Text = p1Vote ? "✔ P1" : p1Here ? "▼ P1" : "";
            _bottom[s].Text = p2Vote ? "✔ P2" : p2Here ? "▲ P2" : "";
        }
    }

    private static string YesNo(bool b) => Loc.T(b ? "YES" : "NO");
}
