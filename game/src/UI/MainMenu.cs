using System;
using System.Collections.Generic;
using Godot;

namespace ZweiAmSteuer.UI;

/// <summary>
/// Kleines Hauptmenü (Review-Paket C-06). Erste Seite wählt die Spielart (Einzelspieler, zu zweit an einem Rechner,
/// online zu zweit), dazu Biom (Strandpromenade oder Campingplatz), Sprache, Retro-Look, Musik- und Effekt-Lautstärke (Enter weiter im Kreis, Links/Rechts
/// in 10er-Schritten) und Beenden. „Online“ öffnet eine zweite Seite (Steam hosten,
/// LAN hosten, LAN beitreten, zurück). Bedienbar mit Maus, Tastatur (Pfeile, Enter, Esc) und Gamepad
/// (Steuerkreuz oder linker Stick, A, B). Das Menü entscheidet nichts selbst, es meldet die Wahl über
/// <see cref="Chosen"/>; <c>Main</c> führt sie aus. Der Rennmodus (GDD 12.2), der Zombiemeister und das Duell
/// (GDD 12.1) haben je einen eigenen Eintrag. „Firmenzentrale“ öffnet die Werkstatt-Seite
/// (Plan 5.5, 07.12.2026): vier Verbesserungen kaufen, darüber Konto und Duo-Statistik; von dort geht es zum Kartenpool
/// (Karten freischalten, Sperrliste) und zum Duo-Bild.
/// </summary>
public partial class MainMenu : CanvasLayer
{
    public const string Single = "single";
    public const string Couch = "couch";
    public const string Online = "online";
    public const string Race = "race";
    public const string ZombieMaster = "zombiemaster";
    public const string Duel = "duel";
    public const string HostSteam = "host_steam";
    public const string HostLan = "host_lan";
    public const string JoinLan = "join_lan";
    public const string Back = "back";
    public const string Biome = "biome";
    public const string Vehicle = "vehicle";
    public const string Language = "language";
    public const string Retro = "retro";
    public const string Music = "music";
    public const string Sfx = "sfx";
    public const string Quit = "quit";
    public const string Workshop = "workshop";
    /// <summary>Werkstatt-Einträge: Präfix plus Name der Verbesserung (z. B. „ws_cooler“).</summary>
    public const string WorkshopPrefix = "ws_";
    /// <summary>Kopfzeile der Werkstatt-Seite (Konto, Statistik) über <see cref="StateText"/>.</summary>
    public const string WorkshopHeader = "ws_header";
    /// <summary>Firmenzentrale: Kartenpool öffnen.</summary>
    public const string CardsPage = "hq_cards";
    /// <summary>Firmenzentrale: Duo-Statistik als Bild speichern.</summary>
    public const string DuoImage = "hq_duo_image";
    /// <summary>Kartenpool-Einträge: Präfix plus Karten-Id (z. B. „card_magnet“).</summary>
    public const string CardPrefix = "card_";
    /// <summary>Kopfzeile der Kartenpool-Seite über <see cref="StateText"/>.</summary>
    public const string CardsHeader = "cards_header";
    private const int MaxListHeight = 430;

    private static readonly string[] MainPage = { Single, Couch, Online, Race, ZombieMaster, Duel, Workshop, Vehicle, Biome, Language, Retro, Music, Sfx, Quit };
    private static readonly string[] OnlinePage = { HostSteam, HostLan, JoinLan, Back };
    private static readonly string[] WorkshopPage = BuildWorkshopPage();

    private static string[] BuildWorkshopPage()
    {
        var ids = new List<string>();
        foreach (var u in ZweiAmSteuer.Core.Run.MetaProfile.All) ids.Add(WorkshopPrefix + u.ToString().ToLowerInvariant());
        ids.Add(CardsPage);
        ids.Add(DuoImage);
        ids.Add(Back);
        return ids.ToArray();
    }

    private readonly Dictionary<string, Button> _buttons = new();
    private VBoxContainer _list = null!;
    private ScrollContainer _scroll = null!;
    private Label _title = null!;
    private Label _subtitle = null!;
    private Label _devices = null!;

    /// <summary>Gewählter Eintrag (Konstanten oben).</summary>
    public event Action<string>? Chosen;

    /// <summary>Links/Rechts auf einem Lautstärke-Eintrag: Eintrag und Richtung (−1 oder +1).</summary>
    public event Action<string, int>? Adjusted;

    /// <summary>Liefert den Text für Schalter mit Zustand (Sprache, Retro-Look an/aus).</summary>
    public Func<string, string>? StateText { get; set; }

    /// <summary>Zeile unter dem Menü: welches Gerät welcher Spieler hat.</summary>
    public Func<string>? DeviceText { get; set; }

    /// <summary>Eintrag, der beim Öffnen den Fokus bekommt (nach dem Biom-Wechsel lädt der Run neu).</summary>
    public string? InitialFocus { get; set; }

    /// <summary>Gerade die Online-Seite offen.</summary>
    public bool OnlineOpen { get; private set; }
    /// <summary>Gerade die Werkstatt-Seite offen.</summary>
    public bool WorkshopOpen { get; private set; }
    /// <summary>Gerade die Kartenpool-Seite offen.</summary>
    public bool CardsOpen { get; private set; }

    public override void _Ready()
    {
        Layer = 10;
        var dim = new ColorRect { Color = new Color(0.10f, 0.08f, 0.14f, 0.82f) };
        dim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(dim);

        var box = new VBoxContainer();
        box.SetAnchorsPreset(Control.LayoutPreset.Center);
        box.GrowHorizontal = Control.GrowDirection.Both;
        box.GrowVertical = Control.GrowDirection.Both;
        box.CustomMinimumSize = new Vector2(380, 0);
        box.AddThemeConstantOverride("separation", 6);
        AddChild(box);

        _title = MakeLabel(34, new Color(1f, 0.62f, 0.72f));
        box.AddChild(_title);
        _subtitle = MakeLabel(13, new Color(1f, 0.98f, 0.94f));
        box.AddChild(_subtitle);
        box.AddChild(new Control { CustomMinimumSize = new Vector2(0, 10) });

        // Lange Seiten (Kartenpool) scrollen; der Fokus zieht die Liste mit.
        _scroll = new ScrollContainer { FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        box.AddChild(_scroll);
        _list = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _list.AddThemeConstantOverride("separation", 6);
        _scroll.AddChild(_list);

        box.AddChild(new Control { CustomMinimumSize = new Vector2(0, 8) });
        _devices = MakeLabel(11, new Color(0.72f, 0.88f, 0.48f));
        box.AddChild(_devices);

        ShowPage(online: false, focus: InitialFocus);
    }

    /// <summary>Hauptseite oder Online-Seite zeigen; der Fokus springt auf den passenden Eintrag.</summary>
    public void ShowPage(bool online, string? focus = null) => Show(online ? OnlinePage : MainPage, online, false, false, focus);

    /// <summary>Werkstatt-Seite der Firmenzentrale zeigen.</summary>
    public void ShowWorkshop(string? focus = null) => Show(WorkshopPage, false, true, false, focus);

    /// <summary>Kartenpool-Seite: ein Eintrag je Karte (Ids ohne Präfix), dazu Zurück.</summary>
    public void ShowCards(IEnumerable<string> cardIds, string? focus = null)
    {
        var ids = new List<string>();
        foreach (string id in cardIds) ids.Add(CardPrefix + id);
        ids.Add(Back);
        Show(ids.ToArray(), false, false, true, focus);
    }

    private void Show(string[] page, bool online, bool workshop, bool cards, string? focus)
    {
        OnlineOpen = online;
        WorkshopOpen = workshop;
        CardsOpen = cards;
        foreach (var b in _buttons.Values)
        {
            _list.RemoveChild(b);
            b.QueueFree();
        }
        _buttons.Clear();
        foreach (string id in page)
        {
            var b = new Button { Name = id, FocusMode = Control.FocusModeEnum.All };
            b.AddThemeFontSizeOverride("font_size", 16);
            b.Pressed += () => Chosen?.Invoke(id);
            _list.AddChild(b);
            _buttons[id] = b;
        }
        _scroll.CustomMinimumSize = new Vector2(380, Mathf.Min(page.Length * 38, MaxListHeight));
        Refresh();
        _buttons[focus != null && _buttons.ContainsKey(focus) ? focus : page[0]].GrabFocus();
    }

    /// <summary>Esc oder B: auf der Online-Seite zurück. Links/Rechts: Lautstärke.</summary>
    public override void _UnhandledInput(InputEvent e)
    {
        if (!OnlineOpen && Focused is Music or Sfx && (e.IsActionPressed("ui_left") || e.IsActionPressed("ui_right")))
        {
            GetViewport().SetInputAsHandled();
            Adjusted?.Invoke(Focused!, e.IsActionPressed("ui_left") ? -1 : 1);
            Refresh();
            return;
        }
        if ((OnlineOpen || WorkshopOpen || CardsOpen) && e.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            Chosen?.Invoke(Back);
        }
    }

    /// <summary>Texte neu setzen (nach Sprachwechsel oder Zustandsänderung).</summary>
    public void Refresh()
    {
        _title.Text = Loc.T(OnlineOpen ? "MENU_ONLINE_TITLE" : WorkshopOpen ? "MENU_WORKSHOP_TITLE" : CardsOpen ? "MENU_CARDS_TITLE" : "MENU_TITLE");
        _subtitle.Text = WorkshopOpen ? StateText?.Invoke(WorkshopHeader) ?? ""
            : CardsOpen ? StateText?.Invoke(CardsHeader) ?? ""
            : Loc.T(OnlineOpen ? "MENU_ONLINE_SUBTITLE" : "MENU_SUBTITLE");
        foreach (var (id, b) in _buttons)
            b.Text = StateText?.Invoke(id) ?? Loc.T("MENU_" + id.ToUpperInvariant());
        _devices.Text = DeviceText?.Invoke() ?? "";
    }

    /// <summary>Text eines Eintrags (für Tests).</summary>
    public string? ButtonText(string id) => _buttons.TryGetValue(id, out var b) ? b.Text : null;

    /// <summary>Der Eintrag mit dem Fokus (für Tests).</summary>
    public string? Focused
    {
        get
        {
            foreach (var (id, b) in _buttons)
                if (b.HasFocus()) return id;
            return null;
        }
    }

    private static Label MakeLabel(int size, Color color)
    {
        var l = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", color);
        l.AddThemeColorOverride("font_outline_color", new Color(0.10f, 0.08f, 0.14f));
        l.AddThemeConstantOverride("outline_size", 4);
        return l;
    }
}
