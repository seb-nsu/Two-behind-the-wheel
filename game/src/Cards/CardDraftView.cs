using Godot;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Cards;

/// <summary>
/// Anzeige der Kartenwahl (Aufgabe 1.16, gestaltet 10.12.2026): drei <see cref="CardFace"/>-Karten, Cursor und Stimmen
/// beider Spieler als farbige Marken, gestrichene Karten mit Stempel, Zeitbalken, Kapitäns-Token und Veto-Stand.
/// Liest nur den <see cref="CardDraft"/>-Zustand (lokal oder vom Host).
/// </summary>
public partial class CardDraftView : CanvasLayer
{
    private const float Gap = 16f, Top = 146f;

    private readonly CardFace[] _cards = new CardFace[3];
    private readonly Control[] _top = new Control[3], _bottom = new Control[3];
    private readonly Label[] _topText = new Label[3], _bottomText = new Label[3];
    private readonly float[] _lift = new float[3];
    private Label _title = null!, _info = null!, _help = null!;
    private ColorRect _timeFill = null!;
    private Control _root = null!;
    private Panel _infoPlate = null!, _helpPlate = null!;

    public override void _Ready()
    {
        Layer = 5;
        _root = new Control { Size = new Vector2(960, 540), MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(_root);
        _root.AddChild(new ColorRect { Color = new Color(0.04f, 0.02f, 0.08f, 0.55f), Size = new Vector2(960, 540), MouseFilter = Control.MouseFilterEnum.Ignore });

        // Titel-Tafel mit Zeitbalken.
        HudStyle.Panel(_root, new Vector2(330, 56), new Vector2(300, 40), HudStyle.PlateBox(HudStyle.Gold));
        _title = HudStyle.Label(_root, new Vector2(330, 56), new Vector2(300, 32), 22, HudStyle.Gold, HorizontalAlignment.Center);
        var timeBack = new ColorRect { Position = new Vector2(340, 87), Size = new Vector2(280, 4), Color = new Color(0f, 0f, 0f, 0.5f), MouseFilter = Control.MouseFilterEnum.Ignore };
        _root.AddChild(timeBack);
        _timeFill = new ColorRect { Size = new Vector2(280, 4), Color = HudStyle.Gold, MouseFilter = Control.MouseFilterEnum.Ignore };
        timeBack.AddChild(_timeFill);
        _infoPlate = HudStyle.Panel(_root, new Vector2(180, 100), new Vector2(600, 22), HudStyle.PlateBox(HudStyle.Dim, border: 1, shadow: 2));
        _info = HudStyle.Label(_root, new Vector2(180, 100), new Vector2(600, 22), 12, HudStyle.Cream, HorizontalAlignment.Center);
        _helpPlate = HudStyle.Panel(_root, new Vector2(180, 412), new Vector2(600, 22), HudStyle.PlateBox(HudStyle.Dim, border: 1, shadow: 2));
        _help = HudStyle.Label(_root, new Vector2(0, 412), new Vector2(960, 22), 12, HudStyle.Cream, HorizontalAlignment.Center);

        float total = 3 * CardFace.CardSize.X + 2 * Gap;
        for (int s = 0; s < 3; s++)
        {
            float x = (960 - total) / 2f + s * (CardFace.CardSize.X + Gap);
            _cards[s] = new CardFace { Position = new Vector2(x, Top) };
            _root.AddChild(_cards[s]);
            (_top[s], _topText[s]) = Marker(new Vector2(x + CardFace.CardSize.X / 2f - 34, Top - 22), HudStyle.P1);
            (_bottom[s], _bottomText[s]) = Marker(new Vector2(x + CardFace.CardSize.X / 2f - 34, Top + CardFace.CardSize.Y + 4), HudStyle.P2);
        }
        Visible = false;
    }

    /// <summary>Spieler-Marke: farbige Pille mit „▼ P1“ (zeigt) oder „✓ P1“ (gewählt).</summary>
    private (Control, Label) Marker(Vector2 pos, Color color)
    {
        var box = new Control { Position = pos, Size = new Vector2(68, 18), MouseFilter = Control.MouseFilterEnum.Ignore };
        _root.AddChild(box);
        HudStyle.Panel(box, Vector2.Zero, box.Size, HudStyle.PlateBox(HudStyle.Ink, color, 2, 2));
        var l = HudStyle.Label(box, new Vector2(0, -1), box.Size, 13, HudStyle.Cream, HorizontalAlignment.Center, 4);
        return (box, l);
    }

    /// <summary>Fotomodus (Plan 3.23): Kartenwahl nicht zeigen, auch wenn sie läuft.</summary>
    public bool Suppressed { get; set; }

    public void Show(CardDraft draft, CardPool pool)
    {
        Visible = draft.Active && !Suppressed;
        if (!draft.Active) return;
        _title.Text = draft.Untimed ? Loc.T("DRAFT_TITLE_UNTIMED") : Loc.F("DRAFT_TITLE", draft.TimeLeft.ToString("0.0"));
        _timeFill.Size = new Vector2(280f * (draft.Untimed ? 1f : Mathf.Clamp(draft.TimeLeft / Mathf.Max(0.1f, draft.CurrentLimit), 0f, 1f)), 4f);
        _timeFill.Color = !draft.Untimed && draft.TimeLeft < 2f ? HudStyle.Red : HudStyle.Gold;
        _info.Text = draft.Solo
            ? Loc.T("DRAFT_SOLO")
            : $"{Loc.F("DRAFT_CAPTAIN", draft.Captain + 1)}   ·   {Loc.F("DRAFT_VETOS", YesNo(draft.VetoAvailable(0)), YesNo(draft.VetoAvailable(1)))}";
        // Doppel-Aufwertung (Gutachten 18.12.2026, Punkt 17): seltener wählen, dafür zählt die Karte zweimal.
        if (draft.Multiplier >= 2) _info.Text = $"{Loc.T("DRAFT_DOUBLE")}   ·   {_info.Text}";
        _info.Modulate = draft.Multiplier >= 2 ? HudStyle.Gold : Colors.White;
        float w = Mathf.Min(900f, _info.GetMinimumSize().X + 28f);
        _infoPlate.Position = new Vector2(480f - w / 2f, 100);
        _infoPlate.Size = new Vector2(w, 22);
        _help.Text = Loc.T("DRAFT_HELP");
        float hw = Mathf.Min(940f, _help.GetMinimumSize().X + 28f);
        _helpPlate.Position = new Vector2(480f - hw / 2f, 412);
        _helpPlate.Size = new Vector2(hw, 22);

        for (int s = 0; s < 3; s++)
        {
            int card = draft.Offer[s];
            var def = card >= 0 && card < pool.Count ? pool[card] : null;
            int evo = def == null ? -1 : pool.EvolutionFor(card);
            string? family = def == null || def.Family == CardFamily.None ? null
                : Loc.F("CARD_FAMILY", Loc.T($"FAMILY_{(int)def.Family}"), pool.FamilyCount(def.Family), pool.FamilySize(def.Family));
            _cards[s].SetCard(def, def == null ? 0 : pool.TakenCount(card), evo >= 0 ? EvolutionHint(pool, evo) : null, family);

            bool p1Here = draft.CursorOf(0) == s, p2Here = !draft.Solo && draft.CursorOf(1) == s;
            bool p1Vote = draft.VoteOf(0) == s, p2Vote = !draft.Solo && draft.VoteOf(1) == s;
            _top[s].Visible = p1Vote || p1Here;
            _topText[s].Text = p1Vote ? "✓ P1" : "▼ P1";
            _bottom[s].Visible = p2Vote || p2Here;
            _bottomText[s].Text = p2Vote ? "✓ P2" : "▲ P2";
            // Karte unter einem Cursor hebt sich etwas an, gewählte Karten etwas mehr.
            float lift = def == null ? 0f : (p1Vote || p2Vote) ? 8f : (p1Here || p2Here) ? 4f : 0f;
            _lift[s] = Mathf.Lerp(_lift[s], lift, 0.35f);
            _cards[s].Position = new Vector2(_cards[s].Position.X, Top - _lift[s]);
            _cards[s].Modulate = def != null && (p1Here || p2Here || p1Vote || p2Vote) ? Colors.White : new Color(0.86f, 0.86f, 0.9f);
        }
    }

    /// <summary>Für Tests: Karten-Ansichten (Name, Text, Schriftgröße).</summary>
    internal CardFace[] Faces => _cards;

    private static string YesNo(bool b) => Loc.T(b ? "YES" : "NO");

    /// <summary>„EVOLUTION: Flammenwaffel (Waffelrad + ×4 + Turbo-Modul)“: Ziel und Rezept in einer Zeile.</summary>
    private static string EvolutionHint(CardPool pool, int evo)
    {
        var parts = new System.Collections.Generic.List<string>();
        foreach (var (card, count) in pool.Recipe(evo))
            parts.Add(count > 1 ? $"{Loc.T(pool[card].NameKey)} ×{count}" : Loc.T(pool[card].NameKey));
        return Loc.F("CARD_EVOLUTION_RECIPE", Loc.T(pool[evo].NameKey), string.Join(" + ", parts));
    }
}
