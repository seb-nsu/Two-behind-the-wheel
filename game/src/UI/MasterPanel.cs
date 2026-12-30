using Godot;
using ZweiAmSteuer.Core.Run;

namespace ZweiAmSteuer.UI;

/// <summary>
/// Anzeige des Zombiemeisters (30.12.2026): links eine Tafel mit Runde, Budget-Balken, Auswahl und Meldung, unten der
/// ganze Katalog als Leiste mit Symbol und Preis. Vorher sah der Meister nur den gewählten Eintrag und blätterte blind.
/// Der Fahrer am anderen Rechner sieht nur Kopfzeile und Meldung (<see cref="DriverView"/>).
/// </summary>
public partial class MasterPanel : Control
{
    private const float SlotW = 47f, SlotH = 44f, Gap = 2f, BarY = 492f;

    private readonly Label _head, _pick, _hint, _message;
    private readonly SegmentBar _budget;
    private readonly Control _master = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly Panel _plate;
    private readonly Slot[] _slots = new Slot[ZombieMaster.Catalog.Length];
    private static readonly StyleBoxFlat Idle = HudStyle.PlateBox(HudStyle.Dim, border: 1, shadow: 2);
    private static readonly StyleBoxFlat Picked = HudStyle.PlateBox(HudStyle.Gold, new Color(0.24f, 0.13f, 0.34f, 0.95f), border: 3, shadow: 2);

    private readonly record struct Slot(Panel Plate, TextureRect Icon, Label Cost);

    public MasterPanel()
    {
        Name = "Meister";
        MouseFilter = MouseFilterEnum.Ignore;
        _plate = HudStyle.Panel(this, new Vector2(6, 122), new Vector2(268, 88), HudStyle.PlateBox(HudStyle.Violet));
        AddChild(PixelIcons.Rect("zombie", 1, new Vector2(12, 128)));
        _head = HudStyle.Label(this, new Vector2(28, 124), new Vector2(242, 20), 12, new Color(0.9f, 0.78f, 1f));
        AddChild(_master);
        _budget = new SegmentBar(new Vector2(254, 16), HudStyle.Violet, 13) { Position = new Vector2(13, 146) };
        _master.AddChild(_budget);
        _pick = HudStyle.Label(_master, new Vector2(14, 164), new Vector2(254, 18), 12, HudStyle.Cream);
        _message = HudStyle.Label(this, new Vector2(14, 184), new Vector2(254, 20), 12, HudStyle.Gold);
        foreach (var l in new[] { _head, _pick, _message }) { l.ClipText = true; l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; }

        float x = 480f - (_slots.Length * (SlotW + Gap) - Gap) / 2f;
        for (int i = 0; i < _slots.Length; i++, x += SlotW + Gap)
        {
            var p = HudStyle.Panel(_master, new Vector2(x, BarY), new Vector2(SlotW, SlotH), Idle);
            var icon = PixelIcons.Rect(IconOf(ZombieMaster.Catalog[i].Order), 2, new Vector2((SlotW - 24f) / 2f, 3));
            p.AddChild(icon);
            _slots[i] = new Slot(p, icon, HudStyle.Label(p, new Vector2(0, 27), new Vector2(SlotW, 16), 11, HudStyle.Cream, HorizontalAlignment.Center, 3));
        }
        _hint = HudStyle.Label(_master, new Vector2(180, BarY - 17), new Vector2(600, 16), 10, HudStyle.Cream, HorizontalAlignment.Center, 4);
        _hint.Text = Loc.T("ZM_KEYS");
    }

    /// <summary>Fahrer-Sicht am eigenen Rechner: kein Budget, kein Katalog, damit der Meister überraschen kann.</summary>
    public bool DriverView
    {
        set
        {
            _master.Visible = !value;
            _message.Position = new Vector2(14, value ? 143 : 184);
            _plate.Size = new Vector2(268, value ? 46 : 88);
        }
    }

    /// <summary>Tastenhilfe über der Leiste (nur am Anfang der Runde).</summary>
    public bool HintVisible { set => _hint.Visible = value; }

    public string PickText => _pick.Text;

    /// <summary>Lange Zeilen („Buhuu, das Geisterbahn-Gespenst (220) · ab 6:00“) kleiner statt abgeschnitten: Hinten steht, ab wann.</summary>
    private void SetPick(string text)
    {
        if (_pick.Text == text) return;
        _pick.Text = text;
        int size = 12;
        while (size > 8 && _pick.GetThemeFont("font").GetStringSize(text, HorizontalAlignment.Left, -1, size).X > _pick.Size.X - 2) size--;
        _pick.AddThemeFontSizeOverride("font_size", size);
    }

    public void Show(ZombieMaster m, string head, string pick, bool can, string message)
    {
        _head.Text = head;
        SetPick(pick);
        _pick.Modulate = can ? Colors.White : new Color(1f, 0.7f, 0.65f);
        _message.Text = message;
        _budget.SetValue(m.Budget / ZombieMaster.MaxBudget);
        _budget.Text = Loc.F("ZM_BUDGET", (int)m.Budget, ZombieMaster.IncomeAt(m.Time).ToString("0.0"));
        for (int i = 0; i < _slots.Length; i++)
        {
            var (plate, icon, cost) = _slots[i];
            var o = ZombieMaster.Catalog[i];
            bool buyable = m.CanBuy(i, out string? why);
            bool locked = why == "ZM_LOCKED";
            plate.AddThemeStyleboxOverride("panel", i == m.Selected ? Picked : Idle);
            icon.Modulate = buyable ? Colors.White : locked ? new Color(0.35f, 0.3f, 0.45f) : new Color(0.65f, 0.6f, 0.7f);
            cost.Text = locked ? $"{(int)o.UnlockAt / 60}:{(int)o.UnlockAt % 60:00}" : o.Cost.ToString();
            cost.Modulate = buyable ? HudStyle.Gold : locked ? HudStyle.Dim : new Color(1f, 0.55f, 0.5f);
        }
    }

    public static string IconOf(MasterOrder o) => o switch
    {
        MasterOrder.Squad => "zombie",
        MasterOrder.Buckets => "shield",
        MasterOrder.Gulls => "ghost",
        MasterOrder.Oil => "fuel",
        MasterOrder.Hose => "wrench",
        MasterOrder.Kamikaze => "flame",
        MasterOrder.Crabs => "ram",
        MasterOrder.Elite => "weight",
        MasterOrder.Inspector => "letter",
        MasterOrder.Frenzy => "bolt",
        _ => "skull",
    };
}
