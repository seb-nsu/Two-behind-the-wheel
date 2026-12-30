using System;
using System.Collections.Generic;
using Godot;

namespace ZweiAmSteuer.UI;

/// <summary>Seiten des Menüs. Die Hauptseite verzweigt, statt alles in einer langen Liste zu zeigen (Testrunde 07.12.2026).</summary>
public enum MenuPage
{
    /// <summary>Schicht fahren, weitere Spielmodi, Firmenzentrale, Einstellungen, Beenden.</summary>
    Main,
    /// <summary>Schicht fahren: Einzelspieler, zu zweit, online, Wagen, Biom, Schwierigkeit (Schicht).</summary>
    Play,
    /// <summary>Rennen, Zombiemeister, Duell.</summary>
    Modes,
    /// <summary>Zombiemeister: an diesem Rechner oder online hosten.</summary>
    ZombieMaster,
    Online,
    /// <summary>Sprache, Retro-Look, Lautstärken, Steuerung, Replay-Taste, Streamer-Modus.</summary>
    Settings,
    /// <summary>Firmenzentrale: Werkstatt, Kartenpool, Gegner-Codex, Duo-Bild.</summary>
    Workshop,
    Cards,
    /// <summary>Gegner-Codex: ein Eintrag je Gegnertyp, Vorschau und Text rechts.</summary>
    Codex,
    /// <summary>Einsatz-Briefing vor der Schicht: Auftrag und die Gegner des Bioms.</summary>
    Briefing,
    /// <summary>Bestenliste (Plan 5.7): je Tafel ein Eintrag, die Plätze stehen rechts.</summary>
    Leaderboard,
    /// <summary>Steuerung (Hilfe): nur Text.</summary>
    Controls,
    /// <summary>Pause im Spiel: weiter, Steuerung, Codex, Neustart, Hauptmenü.</summary>
    Pause,
}

/// <summary>
/// Hauptmenü (Review-Paket C-06), seit der Testrunde vom 07.12.2026 in Unterseiten gegliedert: Die erste Seite hat nur
/// noch fünf Einträge (Schicht fahren, weitere Spielmodi, Firmenzentrale, Einstellungen, Beenden). Zurück geht immer
/// auf die Seite und den Eintrag, von dem man kam. Rechts neben der Liste stehen bei Bedarf eine Modellvorschau und
/// ein Erklärtext zum Eintrag mit dem Fokus (Codex, Briefing, Steuerung). Dasselbe Menü dient als Pausenmenü mit Hilfe.
/// Bedienbar mit Maus, Tastatur (Pfeile, Enter, Esc) und Gamepad (Steuerkreuz oder linker Stick, A, B). Das Menü
/// entscheidet nichts selbst: Reine Navigation macht es selbst, alles andere meldet es über <see cref="Chosen"/>.
/// </summary>
public partial class MainMenu : CanvasLayer
{
    public const string Play = "play";
    public const string Modes = "modes";
    public const string Settings = "settings";
    public const string Single = "single";
    public const string Couch = "couch";
    public const string Online = "online";
    public const string Race = "race";
    public const string ZombieMaster = "zombiemaster";
    /// <summary>Unterseite des Zombiemeisters: an diesem Rechner, online hosten (Steam/LAN).</summary>
    public const string ZmLocal = "zm_local";
    public const string ZmHostSteam = "zm_host_steam";
    public const string ZmHostLan = "zm_host_lan";
    public const string Duel = "duel";
    public const string HostSteam = "host_steam";
    public const string HostLan = "host_lan";
    public const string JoinLan = "join_lan";
    public const string Back = "back";
    public const string Biome = "biome";
    public const string Vehicle = "vehicle";
    /// <summary>Schwierigkeitsstufe „Schicht“ (Plan 7.3): Enter schaltet durch die offenen Stufen.</summary>
    public const string Shift = "shift";
    /// <summary>Solo-Steuerung: entspannt (nur fahren) oder Doppelsteuerung (Gutachten 11.12.2026, Punkt 8).</summary>
    public const string SoloStyle = "solo_style";
    public const string Language = "language";
    public const string Retro = "retro";
    public const string Music = "music";
    public const string Sfx = "sfx";
    public const string Controls = "controls";
    /// <summary>Replay-Puffer an/aus und Streamer-Modus an/aus (Plan 5.8).</summary>
    public const string Replay = "replay";
    public const string Streamer = "streamer";
    /// <summary>Einsteiger-Tipps an/aus (Tutorial-Runde 10.12.2026) und Schattenqualität (Leistungsrunde 10.12.2026).</summary>
    public const string Hints = "hints";
    public const string Shadows = "shadows";
    public const string Flashes = "flashes";
    /// <summary>Bedenkzeit der Kartenwahl (KI-Gutachten 11.12.2026).</summary>
    public const string CardTime = "card_time";
    public const string StopSwap = "stop_swap";
    /// <summary>Steuerungs-Seite: je Rolle ein Eintrag, der Text dazu steht rechts.</summary>
    public const string ControlsDriver = "controls_driver";
    public const string ControlsGunner = "controls_gunner";
    public const string ControlsBoth = "controls_both";
    public const string ControlsGame = "controls_system";
    public const string Quit = "quit";
    /// <summary>Demo und Friend's Pass: Vollversion auf die Wunschliste (Plan 4.10).</summary>
    public const string Wishlist = "wishlist";
    public const string Workshop = "workshop";
    /// <summary>Werkstatt-Einträge: Präfix plus Name der Verbesserung (z. B. „ws_cooler“).</summary>
    public const string WorkshopPrefix = "ws_";
    /// <summary>Kopfzeile der Werkstatt-Seite (Konto, Statistik) über <see cref="StateText"/>.</summary>
    public const string WorkshopHeader = "ws_header";
    /// <summary>Firmenzentrale: Kartenpool öffnen.</summary>
    /// <summary>Fuhrpark der Firmenzentrale: <c>fleet_</c> + Kurzname des Wagens (freischalten per Trinkgeld).</summary>
    public const string FleetPrefix = "fleet_";
    public const string CardsPage = "hq_cards";
    /// <summary>Firmenzentrale und Pause: Gegner-Codex öffnen.</summary>
    public const string CodexPage = "hq_codex";
    /// <summary>Firmenzentrale: Duo-Statistik als Bild speichern.</summary>
    public const string DuoImage = "hq_duo_image";
    /// <summary>Firmenzentrale: Bestenliste öffnen (Fokus auf der passenden Tafel, deshalb nicht über <c>Links</c>).</summary>
    public const string LeaderboardPage = "hq_leaderboard";
    /// <summary>Bestenlisten-Einträge: Präfix plus Tafel (z. B. „lb_solo_beach“).</summary>
    public const string LeaderboardPrefix = "lb_";
    /// <summary>Kopfzeile der Bestenliste über <see cref="StateText"/>.</summary>
    public const string LeaderboardHeader = "lb_header";
    /// <summary>Kartenpool-Einträge: Präfix plus Karten-Id (z. B. „card_magnet“).</summary>
    public const string CardPrefix = "card_";
    /// <summary>Codex- und Briefing-Einträge: Präfix plus Gegnertyp (z. B. „codex_gull“).</summary>
    public const string CodexPrefix = "codex_";
    /// <summary>Kopfzeile der Kartenpool-Seite über <see cref="StateText"/>.</summary>
    public const string CardsHeader = "cards_header";
    /// <summary>Kopfzeile der Codex-Seite über <see cref="StateText"/>.</summary>
    public const string CodexHeader = "codex_header";
    /// <summary>Titel und Auftrag des Briefings über <see cref="StateText"/>.</summary>
    public const string BriefingTitle = "briefing_title";
    public const string BriefingHeader = "briefing_header";
    /// <summary>Briefing: Schicht starten.</summary>
    public const string StartShift = "briefing_start";
    /// <summary>Pause: weiterspielen, Run neu starten, zurück ins Hauptmenü.</summary>
    public const string Resume = "pause_resume";
    public const string RestartRun = "pause_restart";
    public const string ToMainMenu = "pause_to_menu";
    private const int MaxListHeight = 340;
    private const int ListWidth = 380;
    private const int SideWidth = 340;

    private static readonly Dictionary<MenuPage, string[]> FixedPages = new()
    {
        [MenuPage.Main] = new[] { Play, Modes, Workshop, Settings, Wishlist, Quit },
        [MenuPage.Play] = new[] { Single, Couch, Online, Vehicle, Biome, Shift, SoloStyle, Back },
        [MenuPage.Modes] = new[] { Race, ZombieMaster, Duel, Back },
        [MenuPage.ZombieMaster] = new[] { ZmLocal, ZmHostSteam, ZmHostLan, Back },
        [MenuPage.Online] = new[] { HostSteam, HostLan, JoinLan, Back },
        [MenuPage.Settings] = new[] { Language, Retro, Shadows, Flashes, Music, Sfx, Controls, Hints, CardTime, StopSwap, Replay, Streamer, Back },
        [MenuPage.Workshop] = BuildWorkshopPage(),
        [MenuPage.Controls] = new[] { ControlsDriver, ControlsGunner, ControlsBoth, ControlsGame, Back },
        [MenuPage.Pause] = new[] { Resume, Controls, CodexPage, RestartRun, ToMainMenu },
    };

    /// <summary>Einträge, die eine Unterseite öffnen.</summary>
    private static readonly Dictionary<string, MenuPage> Links = new()
    {
        [Play] = MenuPage.Play,
        [Modes] = MenuPage.Modes,
        [Settings] = MenuPage.Settings,
        [Workshop] = MenuPage.Workshop,
        [Online] = MenuPage.Online,
        [ZombieMaster] = MenuPage.ZombieMaster,
        [CardsPage] = MenuPage.Cards,
        [CodexPage] = MenuPage.Codex,
        [Controls] = MenuPage.Controls,
    };

    private static string[] BuildWorkshopPage()
    {
        var ids = new List<string>();
        foreach (var u in ZweiAmSteuer.Core.Run.MetaProfile.All) ids.Add(WorkshopPrefix + u.ToString().ToLowerInvariant());
        foreach (var k in ZweiAmSteuer.Core.Vehicle.Vehicles.Playable)
            if (ZweiAmSteuer.Core.Run.MetaProfile.VehicleCost(k) > 0) ids.Add(FleetPrefix + ZweiAmSteuer.Core.Vehicle.Vehicles.Slug(k));
        ids.Add(CardsPage);
        ids.Add(CodexPage);
        ids.Add(DuoImage);
        ids.Add(LeaderboardPage);
        ids.Add(Back);
        return ids.ToArray();
    }

    private readonly Dictionary<string, Button> _buttons = new();
    private readonly Stack<(MenuPage Page, string? Focus)> _history = new();
    private VBoxContainer _list = null!;
    private ScrollContainer _scroll = null!;
    private Label _title = null!;
    private Label _subtitle = null!;
    private Label _devices = null!;
    private VBoxContainer _side = null!;
    private Label _detail = null!;
    private ScrollContainer _detailScroll = null!;
    private EnemyPreview _preview = null!;

    /// <summary>Gewählter Eintrag (Konstanten oben). Navigation zwischen Seiten erledigt das Menü selbst.</summary>
    public event Action<string>? Chosen;

    /// <summary>Links/Rechts auf einem Lautstärke-Eintrag: Eintrag und Richtung (−1 oder +1).</summary>
    public event Action<string, int>? Adjusted;

    /// <summary>Liefert den Text für Schalter mit Zustand (Sprache, Retro-Look an/aus) und für Kopfzeilen.</summary>
    public Func<string, string>? StateText { get; set; }

    /// <summary>Erklärtext zum Eintrag mit dem Fokus (rechts), null = keiner.</summary>
    public Func<string, string?>? DetailText { get; set; }

    /// <summary>Modellvorschau zum Eintrag mit dem Fokus: Gegnertyp und ob er nur als Schattenriss erscheint.</summary>
    public Func<string, (ZweiAmSteuer.Core.Combat.EnemyArchetype Type, bool Silhouette)?>? PreviewFor { get; set; }

    /// <summary>Einträge der Seiten, die sich aus dem Spielstand ergeben (Kartenpool, Codex, Briefing).</summary>
    public Func<MenuPage, IEnumerable<string>>? DynamicEntries { get; set; }

    /// <summary>Eintrag zeigen? Blendet je nach Build-Variante aus (Plan 4.1). Null: alle zeigen.</summary>
    public Func<string, bool>? EntryVisible { get; set; }

    /// <summary>Zeile unter dem Menü: welches Gerät welcher Spieler hat.</summary>
    public Func<string>? DeviceText { get; set; }

    /// <summary>Eintrag, der beim Öffnen den Fokus bekommt; liegt er auf einer Unterseite, öffnet das Menü diese.</summary>
    public string? InitialFocus { get; set; }

    /// <summary>Startseite: Hauptmenü oder Pause.</summary>
    public MenuPage RootPage { get; set; } = MenuPage.Main;

    /// <summary>Gerade offene Seite.</summary>
    public MenuPage Page { get; private set; }
    public bool OnlineOpen => Page == MenuPage.Online;
    public bool WorkshopOpen => Page == MenuPage.Workshop;
    public bool CardsOpen => Page == MenuPage.Cards;

    public override void _Ready()
    {
        Layer = 10;
        AddToGroup(ZweiAmSteuer.Clips.ReplayRecorder.HoldGroup); // Menübilder gehören nicht in den Clip.
        var dim = new ColorRect { Color = new Color(0.10f, 0.08f, 0.14f, 0.82f) };
        dim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(dim);

        var box = new VBoxContainer { Theme = MenuTheme() };
        box.SetAnchorsPreset(Control.LayoutPreset.Center);
        box.GrowHorizontal = Control.GrowDirection.Both;
        box.GrowVertical = Control.GrowDirection.Both;
        box.CustomMinimumSize = new Vector2(ListWidth, 0);
        box.AddThemeConstantOverride("separation", 6);
        AddChild(box);

        _title = MakeLabel(30, HudStyle.Pink);
        _title.AddThemeConstantOverride("outline_size", 8);
        box.AddChild(_title);
        _subtitle = MakeLabel(13, new Color(1f, 0.98f, 0.94f));
        _subtitle.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _subtitle.CustomMinimumSize = new Vector2(ListWidth, 0);
        box.AddChild(_subtitle);
        box.AddChild(new Control { CustomMinimumSize = new Vector2(0, 10) });

        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 18);
        box.AddChild(row);

        // Lange Seiten (Kartenpool, Codex) scrollen; der Fokus zieht die Liste mit.
        _scroll = new ScrollContainer { FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        row.AddChild(_scroll);
        _list = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _list.AddThemeConstantOverride("separation", 6);
        _scroll.AddChild(_list);

        // Rechte Spalte: Modellvorschau und Erklärtext (Codex, Briefing, Steuerung).
        _side = new VBoxContainer { CustomMinimumSize = new Vector2(SideWidth, 0), Visible = false };
        _side.AddThemeConstantOverride("separation", 6);
        row.AddChild(_side);
        _preview = new EnemyPreview { CustomMinimumSize = new Vector2(SideWidth, 150), Visible = false };
        _side.AddChild(_preview);
        _detailScroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, CustomMinimumSize = new Vector2(SideWidth, 230) };
        _side.AddChild(_detailScroll);
        _detail = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(SideWidth - 12, 0) };
        _detail.AddThemeFontSizeOverride("font_size", 13);
        _detail.AddThemeColorOverride("font_color", new Color(1f, 0.98f, 0.94f));
        _detail.AddThemeColorOverride("font_outline_color", new Color(0.10f, 0.08f, 0.14f));
        _detail.AddThemeConstantOverride("outline_size", 3);
        _detailScroll.AddChild(_detail);

        box.AddChild(new Control { CustomMinimumSize = new Vector2(0, 8) });
        _devices = MakeLabel(11, new Color(0.72f, 0.88f, 0.48f));
        box.AddChild(_devices);

        var (page, history) = PageOf(InitialFocus);
        foreach (var h in history) _history.Push(h);
        Show(page, InitialFocus);
    }

    /// <summary>Auf welcher Seite ein Eintrag steht und welcher Weg dorthin führt (für den Fokus nach dem Neuladen).</summary>
    private (MenuPage Page, List<(MenuPage, string?)> History) PageOf(string? id)
    {
        var history = new List<(MenuPage, string?)>();
        if (id == null || Array.IndexOf(FixedPages[RootPage], id) >= 0) return (RootPage, history);
        foreach (var (page, entries) in FixedPages)
        {
            if (page == RootPage || Array.IndexOf(entries, id) < 0) continue;
            foreach (var (link, target) in Links)
            {
                if (target != page || Array.IndexOf(FixedPages[RootPage], link) < 0) continue;
                history.Add((RootPage, link));
                return (page, history);
            }
        }
        return (RootPage, history);
    }

    /// <summary>Unterseite öffnen; Zurück führt auf die jetzige Seite und den Eintrag mit dem Fokus.</summary>
    public void Open(MenuPage page, string? focus = null, string? returnFocus = null)
    {
        _history.Push((Page, returnFocus ?? Focused));
        Show(page, focus);
    }

    /// <summary>Eine Seite zurück. Auf der Startseite: in der Pause weiterspielen, sonst nichts.</summary>
    public void GoBack()
    {
        if (_history.Count == 0)
        {
            if (RootPage == MenuPage.Pause) Chosen?.Invoke(Resume);
            return;
        }
        var (page, focus) = _history.Pop();
        Show(page, focus);
    }

    /// <summary>Aktuelle Seite neu aufbauen (nach Kauf, Freischaltung oder Sprachwechsel), Fokus bleibt.</summary>
    public void Rebuild() => Show(Page, Focused);

    private void Show(MenuPage page, string? focus)
    {
        Page = page;
        foreach (var b in _buttons.Values)
        {
            _list.RemoveChild(b);
            b.QueueFree();
        }
        _buttons.Clear();
        var ids = new List<string>();
        if (FixedPages.TryGetValue(page, out var fixedIds)) ids.AddRange(fixedIds);
        else
        {
            if (DynamicEntries != null) ids.AddRange(DynamicEntries(page));
            ids.Add(Back);
        }
        if (EntryVisible != null) ids.RemoveAll(id => id != Back && !EntryVisible(id));
        foreach (string id in ids)
        {
            // Lange Einträge (Werkstatt, Kartenpool, Briefing, andere Sprachen) brechen um statt abgeschnitten zu werden (Plan 5.9).
            var b = new Button { Name = id, FocusMode = Control.FocusModeEnum.All, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(ListWidth, 0) };
            b.AddThemeFontSizeOverride("font_size", 16);
            StyleEntry(page, id, b);
            b.Pressed += () => Press(id);
            b.FocusEntered += () => UpdateSide(id);
            _list.AddChild(b);
            _buttons[id] = b;
        }
        // Tafel-Knöpfe (11.12.2026) sind etwas höher als die alten; „Schicht fahren“ auf der Hauptseite noch einmal mehr.
        _scroll.CustomMinimumSize = new Vector2(ListWidth + 8, Mathf.Min(ids.Count * 44 + (page == MenuPage.Main ? 26 : 0), MaxListHeight));
        Refresh();
        string target = focus != null && _buttons.ContainsKey(focus) ? focus : ids[0];
        _buttons[target].GrabFocus();
        UpdateSide(target);
    }

    private void Press(string id)
    {
        if (id == Back) { GoBack(); return; }
        if (Links.TryGetValue(id, out var page)) { Open(page); return; }
        Chosen?.Invoke(id);
    }

    private void UpdateSide(string id)
    {
        string? detail = DetailText?.Invoke(id);
        var preview = PreviewFor?.Invoke(id);
        _side.Visible = detail != null || preview != null;
        _detail.Text = detail ?? "";
        _detailScroll.ScrollVertical = 0;
        _preview.Visible = preview != null;
        // Ohne Vorschau (Steuerung, Briefing-Überblick) bekommt der Text die ganze Höhe.
        _detailScroll.CustomMinimumSize = new Vector2(SideWidth, preview != null ? 230 : 340);
        if (preview is { } p) _preview.ShowEnemy(p.Type, p.Silhouette);
    }

    /// <summary>Esc oder B: eine Seite zurück. Links/Rechts: Lautstärke. Start/Esc in der Pause: weiter.</summary>
    public override void _UnhandledInput(InputEvent e)
    {
        if (Focused is Music or Sfx && (e.IsActionPressed("ui_left") || e.IsActionPressed("ui_right")))
        {
            GetViewport().SetInputAsHandled();
            Adjusted?.Invoke(Focused!, e.IsActionPressed("ui_left") ? -1 : 1);
            Refresh();
            return;
        }
        bool cancel = e.IsActionPressed("ui_cancel");
        if (cancel && Page != RootPage)
        {
            GetViewport().SetInputAsHandled();
            GoBack();
            return;
        }
        if (RootPage == MenuPage.Pause && (cancel || e.IsActionPressed(global::ZweiAmSteuer.Controls.InputActions.Pause)))
        {
            GetViewport().SetInputAsHandled();
            Chosen?.Invoke(Resume);
        }
    }

    /// <summary>Texte neu setzen (nach Sprachwechsel oder Zustandsänderung).</summary>
    public void Refresh()
    {
        _title.Text = Page switch
        {
            MenuPage.Briefing => StateText?.Invoke(BriefingTitle) ?? "",
            MenuPage.Main => Loc.T("MENU_TITLE"),
            _ => Loc.T("MENU_" + Page.ToString().ToUpperInvariant() + "_TITLE"),
        };
        _subtitle.Text = Page switch
        {
            MenuPage.Workshop => StateText?.Invoke(WorkshopHeader) ?? "",
            MenuPage.Cards => StateText?.Invoke(CardsHeader) ?? "",
            MenuPage.Codex => StateText?.Invoke(CodexHeader) ?? "",
            MenuPage.Leaderboard => StateText?.Invoke(LeaderboardHeader) ?? "",
            MenuPage.Briefing => StateText?.Invoke(BriefingHeader) ?? "",
            MenuPage.Main => Loc.T("MENU_SUBTITLE"),
            _ => Loc.T("MENU_" + Page.ToString().ToUpperInvariant() + "_SUBTITLE"),
        };
        foreach (var (id, b) in _buttons)
            b.Text = StateText?.Invoke(id) ?? Loc.T("MENU_" + id.ToUpperInvariant());
        _devices.Text = Page == MenuPage.Pause ? "" : DeviceText?.Invoke() ?? "";
        if (Focused is { } f) UpdateSide(f);
    }

    /// <summary>Text eines Eintrags (für Tests).</summary>
    public string? ButtonText(string id) => _buttons.TryGetValue(id, out var b) ? b.Text : null;

    /// <summary>Erklärtext rechts (für Tests).</summary>
    public string DetailShown => _side.Visible ? _detail.Text : "";

    /// <summary>Modellvorschau sichtbar (für Tests).</summary>
    public bool PreviewShown => _side.Visible && _preview.Visible && _preview.HasModel;

    /// <summary>Einträge der offenen Seite (für Tests).</summary>
    public IEnumerable<string> Entries => _buttons.Keys;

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

    /// <summary>
    /// Menü im Stil von HUD und Karten (Lesbarkeit 11.12.2026, Gutachten: „Platzhalter-Knöpfe“): dunkle Tafeln mit
    /// Pixelrand und hartem Schatten, Fokus mit goldenem Rand, Schrift mit dunklem Umriss.
    /// </summary>
    private static Theme MenuTheme()
    {
        var t = new Theme();
        var normal = HudStyle.PlateBox(HudStyle.Dim, border: 2, shadow: 3);
        normal.SetContentMarginAll(6);
        var focus = HudStyle.PlateBox(HudStyle.Gold, new Color(0.2f, 0.13f, 0.26f, 0.95f), border: 3, shadow: 3);
        focus.SetContentMarginAll(6);
        var pressed = HudStyle.PlateBox(HudStyle.Pink, new Color(0.3f, 0.15f, 0.3f, 0.95f), border: 3, shadow: 1);
        pressed.SetContentMarginAll(6);
        t.SetStylebox("normal", "Button", normal);
        t.SetStylebox("hover", "Button", focus);
        t.SetStylebox("focus", "Button", focus);
        t.SetStylebox("pressed", "Button", pressed);
        t.SetStylebox("hover_pressed", "Button", pressed);
        t.SetStylebox("disabled", "Button", normal);
        t.SetColor("font_color", "Button", HudStyle.Cream);
        t.SetColor("font_focus_color", "Button", HudStyle.Gold);
        t.SetColor("font_hover_color", "Button", HudStyle.Gold);
        t.SetColor("font_pressed_color", "Button", HudStyle.Cream);
        t.SetColor("font_hover_pressed_color", "Button", HudStyle.Cream);
        t.SetColor("font_outline_color", "Button", HudStyle.Ink);
        t.SetConstant("outline_size", "Button", 4);
        t.SetConstant("h_separation", "Button", 10);
        return t;
    }

    /// <summary>Symbol je Eintrag der Hauptseite (Pixel-Symbole wie im HUD).</summary>
    private static string? EntryIcon(string id) => id switch
    {
        Play => "cone",
        Modes => "star",
        Workshop => "coin",
        Settings => "wrench",
        Wishlist => "heart",
        Single => "cone",
        Couch => "heart",
        Online => "radio",
        Vehicle => "wheel",
        Biome => "star",
        Shift => "clock",
        Race => "speed",
        ZombieMaster => "zombie",
        ZmLocal => "heart",
        ZmHostSteam or ZmHostLan => "radio",
        Duel => "crosshair",
        _ => null,
    };

    /// <summary>
    /// Hauptseite: „Schicht fahren“ groß mit rosa Rand (der Kern), die übrigen kleiner; „Weitere Spielmodi“ klein
    /// darunter, damit die Zusatzmodi nicht vom Kern ablenken (Gutachten 11.12.2026, Punkt 24).
    /// </summary>
    private static void StyleEntry(MenuPage page, string id, Button b)
    {
        if (EntryIcon(id) is { } icon && PixelIcons.Has(icon))
        {
            b.Icon = PixelIcons.Scaled(icon, id == Play && page == MenuPage.Main ? 3 : 2);
            b.ExpandIcon = false;
        }
        if (page != MenuPage.Main) return;
        if (id == Play)
        {
            b.AddThemeFontSizeOverride("font_size", 26);
            b.CustomMinimumSize = new Vector2(ListWidth, 60);
            var big = HudStyle.PlateBox(HudStyle.Pink, new Color(0.24f, 0.1f, 0.2f, 0.92f), border: 3, shadow: 4);
            var bigFocus = HudStyle.PlateBox(HudStyle.Gold, new Color(0.32f, 0.12f, 0.26f, 0.96f), border: 4, shadow: 4);
            b.AddThemeStyleboxOverride("normal", big);
            b.AddThemeStyleboxOverride("hover", bigFocus);
            b.AddThemeStyleboxOverride("focus", bigFocus);
            return;
        }
        b.AddThemeFontSizeOverride("font_size", id == Modes ? 13 : 15);
        if (id == Modes) b.CustomMinimumSize = new Vector2(ListWidth * 0.75f, 0);
        if (id == Modes) b.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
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
