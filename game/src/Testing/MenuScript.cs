using System.Linq;
using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Controls;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Stats;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Menü-Test (<c>--menue-test</c>): Menü erscheint, Simulation steht, Steuerkreuz/Pfeile bewegen den Fokus,
/// Online-Seite öffnen und mit Esc/B zurück, Sprache umschalten, „Einzelspieler“ startet den Hof solo. Danach Neustart per Szenen-Neuladen: Das Menü darf
/// nicht wiederkommen, die Sprache bleibt. Gesteuert wird über echte UI-Aktionen (<c>ui_down</c>, <c>ui_accept</c>).
/// </summary>
internal sealed class MenuScript : RunScript
{
    // Statisch: Phase 2 läuft nach dem Neuladen in einer neuen Main-Instanz weiter.
    private static int s_phase;
    private static string s_langAfterToggle = "";
    private int _frames;
    private string _error = "";
    private string _langBefore = "";
    private ulong _lastProcessFrame = ulong.MaxValue;
    private uint _ticksPaused;

    private const string WsBumper = MainMenu.WorkshopPrefix + "bumper";
    /// <summary>Erste gesperrte Karte nach Id-Reihenfolge des Pools.</summary>
    private const string FirstCardId = "eisbrecher"; // seit 19.12.2026 (vorher finanzamt_luftschlag)
    private const string FirstCard = MainMenu.CardPrefix + FirstCardId;

    public MenuScript(Main main) : base(main) { }

    /// <summary>Prüft das Hauptmenü mit der normalen Gerätezuordnung, deshalb weder feste Pads noch Abkürzung.</summary>
    public override bool FixedPads => false;
    public override bool SkipsHof => false;

    private static void Ui(string action)
    {
        Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = true });
        Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = false });
    }

    private void Fail(string why) => _error = _error.Length == 0 ? why : _error;

    public override void Frame()
    {
        var m = Main;
        // Nur ein Schritt je gezeichnetem Bild: Bei einem Ladeholper laufen mehrere Physik-Bilder in einem Durchgang,
        // die UI-Ereignisse kämen dann erst nach der Prüfung an (Test war dadurch wackelig, 07.12.2026).
        ulong processFrame = Engine.GetProcessFrames();
        if (processFrame == _lastProcessFrame) return;
        _lastProcessFrame = processFrame;
        _frames++;
        if (s_phase == 0)
        {
            switch (_frames)
            {
                case 5:
                    // Hauptseite mit fünf Einträgen (Testrunde 07.12.2026: Menü gegliedert statt einer langen Liste).
                    if (m.Menu == null) Fail("Menü fehlt");
                    else if (m.Menu.Focused != MainMenu.Play) Fail($"Fokus {m.Menu.Focused} statt Schicht fahren");
                    else if (m.Menu.Entries.Count() != 5) Fail($"Hauptseite hat {m.Menu.Entries.Count()} Einträge statt 5");
                    if (m.Director.Hof.Active) Fail("Hof läuft schon hinter dem Menü");
                    Ui("ui_accept");
                    break;
                case 7:
                    if (m.Menu is not { Page: MenuPage.Play } || m.Menu.Focused != MainMenu.Single) Fail($"Schicht-Seite nicht offen (Fokus {m.Menu?.Focused})");
                    for (int i = 0; i < 2; i++) Ui("ui_down"); // Einzelspieler → Zu zweit → Online
                    break;
                case 10:
                    if (m.Menu?.Focused != MainMenu.Online) Fail($"Fokus {m.Menu?.Focused} statt Online");
                    Ui("ui_accept"); // UI-Ereignisse kommen erst im nächsten Bild an
                    break;
                case 15:
                    if (m.Menu is not { OnlineOpen: true } || m.Menu.Focused != MainMenu.HostSteam) Fail($"Online-Seite nicht offen (offen {m.Menu?.OnlineOpen}, Fokus {m.Menu?.Focused})");
                    Ui("ui_cancel"); // Esc/B: zurück
                    break;
                case 20:
                    if (m.Menu is not { Page: MenuPage.Play } || m.Menu.Focused != MainMenu.Online) Fail("Zurück von der Online-Seite klappt nicht");
                    Ui("ui_down"); // Online → Wagen
                    break;
                case 21:
                    // Wagenwahl (07.12.2026); Wählen baut den Run neu, das prüft der Müllwagen-Test über --wagen.
                    if (m.Menu?.Focused != MainMenu.Vehicle) Fail($"Fokus {m.Menu?.Focused} statt Wagen");
                    else if (!(m.Menu.ButtonText(MainMenu.Vehicle) ?? "").Contains("Eiswagen") && !(m.Menu.ButtonText(MainMenu.Vehicle) ?? "").Contains("Ice cream")) Fail($"Wagen-Text falsch: {m.Menu.ButtonText(MainMenu.Vehicle)}");
                    Ui("ui_down"); // Wagen → Biom
                    break;
                case 23:
                    if (m.Menu?.Focused != MainMenu.Biome) Fail($"Fokus {m.Menu?.Focused} statt Biom");
                    // Ohne Lieferstopps ist der Campingplatz noch zu (Firmenzentrale).
                    if (!(m.Menu?.ButtonText(MainMenu.Biome) ?? "").Contains(Loc.F("MENU_BIOME_LOCKED", Loc.T("BIOME_CAMPING"), 3, 3))) Fail($"Biom nennt die fehlenden Lieferstopps nicht: {m.Menu?.ButtonText(MainMenu.Biome)}");
                    Ui("ui_cancel");
                    break;
                case 25:
                    if (m.Menu is not { Page: MenuPage.Main } || m.Menu.Focused != MainMenu.Play) Fail($"Zurück zur Hauptseite klappt nicht (Fokus {m.Menu?.Focused})");
                    Ui("ui_down"); // Schicht fahren → Weitere Spielmodi
                    break;
                case 26:
                    if (m.Menu?.Focused != MainMenu.Modes) Fail($"Fokus {m.Menu?.Focused} statt Spielmodi");
                    Ui("ui_accept");
                    break;
                case 28:
                    if (m.Menu is not { Page: MenuPage.Modes } || m.Menu.Focused != MainMenu.Race) Fail($"Spielmodi-Seite nicht offen (Fokus {m.Menu?.Focused})");
                    // Zombiemeister und Duell (GDD 12.1) prüfen eigene Tests, das Rennen --renn-test.
                    m.Menu?.Open(MenuPage.ZombieMaster);
                    if (m.Menu is { } zmMenu)
                    {
                        // Online-Hosten steht seit 30.12.2026 im Menü, vorher ging es nur über F9/F10.
                        foreach (var id in new[] { MainMenu.ZmLocal, MainMenu.ZmHostSteam, MainMenu.ZmHostLan })
                            if (zmMenu.ButtonText(id) is not { Length: > 0 }) Fail($"Zombiemeister-Seite ohne {id}");
                        zmMenu.GoBack();
                    }
                    if (m.Menu?.ButtonText(MainMenu.ZombieMaster) is not { Length: > 0 } || m.Menu?.ButtonText(MainMenu.Duel) is not { Length: > 0 })
                        Fail("Zombiemeister oder Duell fehlt im Menü");
                    Ui("ui_cancel");
                    break;
                case 30:
                    if (m.Menu?.Focused != MainMenu.Modes) Fail($"Fokus {m.Menu?.Focused} statt Spielmodi (zurück)");
                    Ui("ui_down"); // Spielmodi → Firmenzentrale
                    break;
                case 31:
                    if (m.Menu?.Focused != MainMenu.Workshop) Fail($"Fokus {m.Menu?.Focused} statt Firmenzentrale");
                    Ui("ui_accept");
                    break;
                case 33:
                    // Werkstatt (Plan 5.5): ohne Trinkgeld kein Kauf.
                    if (m.Menu is not { WorkshopOpen: true } || m.Menu.Focused != WsBumper) Fail($"Werkstatt nicht offen (Fokus {m.Menu?.Focused})");
                    Ui("ui_accept");
                    break;
                case 35:
                    if (m.Profile.Level(WorkshopUpgrade.Bumper) != 0) Fail("Kauf ohne Trinkgeld");
                    m.Profile.Tips = MetaProfile.Costs[0] + 7;
                    Ui("ui_accept");
                    break;
                case 37:
                    if (m.Profile.Level(WorkshopUpgrade.Bumper) != 1 || m.Profile.Tips != 7) Fail($"Kauf klappt nicht (Stufe {m.Profile.Level(WorkshopUpgrade.Bumper)}, Konto {m.Profile.Tips})");
                    string text = m.Menu?.ButtonText(WsBumper) ?? "";
                    if (!text.Contains("1/3") || text.Contains('{') || text.Contains("WS_")) Fail($"Werkstatt-Text falsch: {text}");
                    // Fuhrpark (08.12.2026): gesperrte Wagen mit Preis zwischen Werkstatt und Kartenpool.
                    string fleet = m.Menu?.ButtonText(MainMenu.FleetPrefix + "fahrschule") ?? "";
                    if (!fleet.Contains(Loc.T("VEHICLE_SCHOOL")) || !fleet.Contains(MetaProfile.VehicleCost(ZweiAmSteuer.Core.Vehicle.VehicleKind.DrivingSchool).ToString()) || fleet.Contains('{'))
                        Fail($"Fuhrpark-Text falsch: {fleet}");
                    int fleetEntries = ZweiAmSteuer.Core.Vehicle.Vehicles.Playable.Count(k => MetaProfile.VehicleCost(k) > 0);
                    for (int i = 0; i < 4 + fleetEntries; i++) Ui("ui_down"); // Stoßstange → … → Fuhrpark → Kartenpool
                    break;
                case 38:
                    if (m.Menu?.Focused != MainMenu.CardsPage) Fail($"Fokus {m.Menu?.Focused} statt Kartenpool");
                    Ui("ui_accept");
                    break;
                case 40:
                    // Kartenpool: gesperrte Karten stehen oben, ohne genug Trinkgeld bleibt sie gesperrt.
                    if (m.Menu is not { CardsOpen: true } || m.Menu.Focused != FirstCard) Fail($"Kartenpool nicht offen (Fokus {m.Menu?.Focused})");
                    Ui("ui_accept");
                    break;
                case 42:
                    if (m.Profile.CardState(FirstCardId) != PoolCardState.Locked || m.Profile.Tips != 7) Fail("Karte ohne Trinkgeld freigeschaltet");
                    m.Profile.Tips = MetaProfile.CardUnlockCost;
                    Ui("ui_accept");
                    break;
                case 44:
                    if (m.Profile.CardState(FirstCardId) != PoolCardState.InPool || m.Profile.Tips != 0) Fail($"Freischalten klappt nicht ({m.Profile.CardState(FirstCardId)}, Konto {m.Profile.Tips})");
                    Ui("ui_accept"); // freie Karte: auf die Sperrliste
                    break;
                case 46:
                    if (m.Profile.CardState(FirstCardId) != PoolCardState.Banned) Fail("Sperrliste klappt nicht");
                    string card = m.Menu?.ButtonText(FirstCard) ?? "";
                    if (card.Contains('{') || card.Contains("CARD_") || card.Contains("KIND_") || card.Contains("CARDS_")) Fail($"Kartenpool-Text falsch: {card}");
                    Ui("ui_cancel");
                    break;
                case 48:
                    if (m.Menu is not { WorkshopOpen: true } || m.Menu.Focused != MainMenu.CardsPage) Fail("Zurück aus dem Kartenpool klappt nicht");
                    Ui("ui_down"); // Kartenpool → Gegner-Codex
                    break;
                case 49:
                    if (m.Menu?.Focused != MainMenu.CodexPage) Fail($"Fokus {m.Menu?.Focused} statt Gegner-Codex");
                    Ui("ui_accept");
                    break;
                case 51:
                {
                    // Codex (Testrunde 07.12.2026): leeres Profil kennt niemanden, Schattenriss und Hinweis statt Werte.
                    string gnome = Main.CodexId(EnemyArchetype.Gnome);
                    if (m.Menu is not { Page: MenuPage.Codex } || m.Menu.Focused != gnome) Fail($"Codex nicht offen (Fokus {m.Menu?.Focused})");
                    else
                    {
                        if (m.Menu.ButtonText(gnome) != Loc.T("CODEX_UNKNOWN")) Fail($"Unbekannter Gegner heißt {m.Menu.ButtonText(gnome)}");
                        if (!m.Menu.DetailShown.Contains(Loc.T("CODEX_NOT_MET"))) Fail($"Codex-Text für Unbekannte fehlt: {m.Menu.DetailShown}");
                        if (!m.Menu.PreviewShown) Fail("Codex zeigt keine Modellvorschau");
                    }
                    m.Profile.MarkSeen(EnemyArchetype.Gull);
                    m.Menu?.Refresh();
                    for (int i = 0; i < 3; i++) Ui("ui_down"); // Zwerg → Zäher Zwerg → Eimer-Zwerg → Möwe
                    break;
                }
                case 52:
                {
                    string gull = Main.CodexId(EnemyArchetype.Gull);
                    string detail = m.Menu?.DetailShown ?? "";
                    if (m.Menu?.Focused != gull) Fail($"Fokus {m.Menu?.Focused} statt Möwe");
                    else if (m.Menu.ButtonText(gull) != Loc.T("ENEMY_GULL")) Fail($"Gesehene Möwe heißt {m.Menu.ButtonText(gull)}");
                    if (!detail.Contains(Loc.T("CODEX_GULL")) || !detail.Contains(Loc.T("CODEX_FLYING")) || detail.Contains('{') || detail.Contains("CODEX_")) Fail($"Codex-Eintrag Möwe falsch: {detail}");
                    if (!m.Menu!.PreviewShown) Fail("Möwe ohne Vorschau");
                    Ui("ui_cancel");
                    break;
                }
                case 54:
                    if (m.Menu is not { WorkshopOpen: true } || m.Menu.Focused != MainMenu.CodexPage) Fail("Zurück aus dem Codex klappt nicht");
                    Ui("ui_down"); // Codex → Duo-Bild
                    break;
                case 55:
                    if (m.Menu?.Focused != MainMenu.DuoImage) Fail($"Fokus {m.Menu?.Focused} statt Duo-Bild");
                    // Zwei Beispielrunden, damit das Bild etwas zeigt (Testprofil, wird nicht gespeichert).
                    m.Profile.BookRun(new RunSummary(false, 120, 1, true, false, 9400, 'B', TruckTrophy.GnomeOrnament | TruckTrophy.CrabClaw, 840f, 500f, 340f, 0, 7));
                    m.Profile.BookRun(new RunSummary(false, 60, 0, false, true, 3100, 'D', TruckTrophy.FlameDecals, 380f, 150f, 230f, 2, 4));
                    Ui("ui_accept"); // ohne Fenster gibt es kein Bild, der Eintrag sagt das
                    break;
                case 59:
                    string duo = m.Menu?.ButtonText(MainMenu.DuoImage) ?? "";
                    bool window = DisplayServer.GetName() != "headless";
                    if (window ? m.LastDuoImage == null || !FileAccess.FileExists(m.LastDuoImage) : duo != Loc.T("MENU_HQ_DUO_IMAGE_FAILED"))
                        Fail($"Duo-Bild meldet nichts: {duo}");
                    if (window && m.LastDuoImage != null) GD.Print("DUO-BILD: " + ProjectSettings.GlobalizePath(m.LastDuoImage));
                    if (m.DuoCardLines().Any(l => l.Contains('{') || l.Contains("DUO_"))) Fail("Duo-Bild-Text falsch");
                    Ui("ui_down"); // Duo-Bild → Bestenliste
                    break;
                case 60:
                    if (m.Menu?.Focused != MainMenu.LeaderboardPage) Fail($"Fokus {m.Menu?.Focused} statt Bestenliste");
                    Ui("ui_accept");
                    break;
                case 62:
                {
                    // Bestenliste (Plan 5.7): alle Tafeln da, Fokus auf der zum Biom passenden Tafel, Liste rechts ohne Platzhalter.
                    string beach = m.Menu?.Focused ?? "";
                    if (!beach.StartsWith(MainMenu.LeaderboardPrefix) || !beach.EndsWith("_beach")) Fail($"Bestenliste: Fokus {beach} statt Strand-Tafel");
                    if (m.Menu is not { Page: MenuPage.Leaderboard }) Fail($"Bestenliste nicht offen ({m.Menu?.Page})");
                    else
                    {
                        if (m.Menu.Entries.Count(e => e.StartsWith(MainMenu.LeaderboardPrefix)) != LeaderboardBoard.All().Count()) Fail("Bestenliste zeigt nicht alle Tafeln");
                        string detail = m.Menu.DetailShown;
                        string button = m.Menu.ButtonText(beach) ?? "";
                        if (detail.Length == 0 || detail.Contains('{') || detail.Contains("LB_") || button.Contains("LB_") || button.Contains('{'))
                            Fail($"Bestenliste-Text falsch: {button} / {detail}");
                    }
                    Ui("ui_cancel");
                    break;
                }
                case 64:
                    if (m.Menu is not { WorkshopOpen: true } || m.Menu.Focused != MainMenu.LeaderboardPage) Fail("Zurück aus der Bestenliste klappt nicht");
                    Ui("ui_cancel");
                    break;
                case 69:
                    if (m.Menu is not { Page: MenuPage.Main } || m.Menu.Focused != MainMenu.Workshop) Fail("Zurück aus der Werkstatt klappt nicht");
                    Ui("ui_down"); // Firmenzentrale → Einstellungen
                    break;
                case 70:
                    if (m.Menu?.Focused != MainMenu.Settings) Fail($"Fokus {m.Menu?.Focused} statt Einstellungen");
                    Ui("ui_accept");
                    break;
                case 72:
                    if (m.Menu is not { Page: MenuPage.Settings } || m.Menu.Focused != MainMenu.Language) Fail($"Einstellungen nicht offen (Fokus {m.Menu?.Focused})");
                    _langBefore = TranslationServer.GetLocale();
                    Ui("ui_accept");
                    break;
                case 77:
                    s_langAfterToggle = TranslationServer.GetLocale();
                    if (s_langAfterToggle == _langBefore) Fail("Sprache nicht umgeschaltet");
                    if (m.Tick != 0) Fail($"Simulation lief im Menü ({m.Tick} Ticks)");
                    for (int i = 0; i < 6; i++) Ui("ui_down"); // Sprache → Retro → Schatten → Blitze → Musik → Effekte → Steuerung
                    break;
                case 78:
                    if (m.Menu?.Focused != MainMenu.Controls) Fail($"Fokus {m.Menu?.Focused} statt Steuerung");
                    Ui("ui_accept");
                    break;
                case 80:
                {
                    string help = m.Menu?.DetailShown ?? "";
                    if (m.Menu is not { Page: MenuPage.Controls } || m.Menu.Focused != MainMenu.ControlsDriver) Fail($"Steuerung nicht offen (Fokus {m.Menu?.Focused})");
                    if (!help.Contains(Loc.T("CONTROLS_DRIFT")) || help.Contains("CONTROLS_")) Fail($"Steuerungstext Fahrer falsch: {help}");
                    Ui("ui_down"); // Fahrer → Schütze
                    break;
                }
                case 81:
                {
                    string help = m.Menu?.DetailShown ?? "";
                    if (m.Menu?.Focused != MainMenu.ControlsGunner || !help.Contains(Loc.T("CONTROLS_HOOK")) || help.Contains("CONTROLS_")) Fail($"Steuerungstext Schütze falsch: {help}");
                    Ui("ui_cancel");
                    break;
                }
                case 82:
                    if (m.Menu?.Focused != MainMenu.Controls) Fail($"Fokus {m.Menu?.Focused} statt Steuerung (zurück)");
                    Ui("ui_down"); // Steuerung → Einsteiger-Tipps
                    Ui("ui_down"); // Einsteiger-Tipps → Bedenkzeit
                    Ui("ui_down"); // Bedenkzeit → Rollentausch am Stopp
                    Ui("ui_down"); // Rollentausch am Stopp → Replay-Taste
                    break;
                case 83:
                {
                    // Replay-Taste (Plan 5.8): Erklärtext rechts, Enter schaltet aus. Danach zurück ins Hauptmenü.
                    string detail = m.Menu?.DetailShown ?? "";
                    if (m.Menu?.Focused != MainMenu.Replay || !detail.Contains("15") || detail.Contains("MENU_")) Fail($"Replay-Eintrag falsch (Fokus {m.Menu?.Focused}): {detail}");
                    if (!ZweiAmSteuer.Clips.ClipSettings.ReplayEnabled) Fail("Replay-Taste ist schon aus");
                    Ui("ui_accept");
                    Ui("ui_cancel");
                    break;
                }
                case 84:
                    if (ZweiAmSteuer.Clips.ClipSettings.ReplayEnabled) Fail("Replay-Taste nicht ausgeschaltet");
                    ZweiAmSteuer.Clips.ClipSettings.SetForTest(replay: true, streamer: false);
                    if (m.Menu is not { Page: MenuPage.Main } || m.Menu.Focused != MainMenu.Settings) Fail("Zurück aus den Einstellungen klappt nicht");
                    for (int i = 0; i < 3; i++) Ui("ui_up"); // Einstellungen → Firmenzentrale → Spielmodi → Schicht fahren
                    break;
                case 85:
                    if (m.Menu?.Focused != MainMenu.Play) Fail($"Fokus {m.Menu?.Focused} statt Schicht fahren (zurück)");
                    Ui("ui_accept");
                    break;
                case 87:
                    if (m.Menu?.Focused != MainMenu.Single) Fail($"Fokus {m.Menu?.Focused} statt Einzelspieler");
                    Ui("ui_accept");
                    break;
                case 89:
                {
                    // Einsatz-Briefing vor der Schicht: Auftrag, alle Gegner des Bioms, neue markiert, Hof wartet.
                    var entries = m.Menu?.Entries.ToList() ?? new();
                    if (m.Menu is not { Page: MenuPage.Briefing } || m.Menu.Focused != MainMenu.StartShift) Fail($"Briefing nicht offen (Fokus {m.Menu?.Focused})");
                    if (!entries.Contains(Main.CodexId(EnemyArchetype.Gull)) || !entries.Contains(Main.CodexId(EnemyArchetype.CrabBoss))) Fail("Briefing zeigt die Gegner des Strands nicht");
                    if (!(m.Menu?.DetailShown ?? "").Contains(Loc.T("BRIEF_GOALS"))) Fail("Briefing ohne Auftrag");
                    string crab = m.Menu?.ButtonText(Main.CodexId(EnemyArchetype.Crab)) ?? "";
                    if (!crab.Contains(Loc.T("BRIEF_NEW")) || crab.Contains('{')) Fail($"Neuer Gegner nicht markiert: {crab}");
                    if ((m.Menu?.ButtonText(Main.CodexId(EnemyArchetype.Gull)) ?? "").Contains(Loc.T("BRIEF_NEW"))) Fail("Bekannte Möwe als neu markiert");
                    if (m.Director.Hof.Active) Fail("Hof startet schon vor dem Briefing");
                    Ui("ui_accept");
                    break;
                }
                case 99:
                    if (m.Menu != null) Fail("Menü nach dem Briefing noch offen");
                    if (!m.Solo) Fail("Einzelspieler startet nicht solo");
                    if (!m.Director.Hof.Active) Fail("Hof nicht gestartet");
                    if (m.Tick == 0) Fail("Simulation läuft nicht");
                    Ui(InputActions.Help); // F1: Pause mit der Steuerung
                    break;
                case 101:
                    if (m.Menu is not { RootPage: MenuPage.Pause, Page: MenuPage.Controls } || !m.Paused) Fail($"F1 öffnet die Hilfe nicht (Seite {m.Menu?.Page})");
                    Ui("ui_cancel");
                    break;
                case 103:
                    if (m.Menu is not { Page: MenuPage.Pause } || m.Menu.Focused != MainMenu.Controls) Fail($"Zurück aus der Hilfe in die Pause klappt nicht (Fokus {m.Menu?.Focused})");
                    _ticksPaused = m.Tick;
                    Ui("ui_cancel"); // in der Pause: weiter
                    break;
                case 107:
                    if (m.Menu != null || m.Paused) Fail("Pause schließt nicht");
                    if (m.Tick <= _ticksPaused) Fail("Simulation läuft nach der Pause nicht weiter");
                    if (_error.Length > 0)
                    {
                        Finish();
                        return;
                    }
                    s_phase = 1;
                    m.RestartForTest();
                    break;
            }
            return;
        }
        // Phase 2, nach dem Neuladen.
        if (_frames == 10)
        {
            if (m.Menu != null) Fail("Menü nach Neustart wieder da");
            if (!m.Director.Hof.Active) Fail("Hof nach Neustart nicht gestartet");
            if (TranslationServer.GetLocale() != s_langAfterToggle) Fail("Sprache nach Neustart zurückgesetzt");
            if (!m.Solo) Fail("Einzelspieler nach Neustart verloren");
            if (Game.Current == null || Game.RunsStarted != 2) Fail($"Neustart lief nicht über Game (Runs {Game.RunsStarted})");
            if (m.GetParent() != Game.Current) Fail("Neuer Run hängt nicht unter Game");
            Finish();
        }
    }

    private void Finish()
    {
        bool ok = _error.Length == 0;
        if (ok) GD.Print($"MENUE-TEST OK: Hauptseite mit Unterseiten, Online-Seite und zurück, Werkstatt (Kauf), Kartenpool (Freischalten, Sperrliste), Gegner-Codex, Duo-Bild, Bestenliste, Biom gesperrt, Sprache ({s_langAfterToggle}), Steuerung, Einsatz-Briefing, Einzelspieler, Hilfe und Pause, Neustart ohne Menü und ohne Szenen-Neuladen");
        else GD.PrintErr($"MENUE-TEST FEHLER: {_error}");
        Main.GetTree().Quit(ok ? 0 : 1);
    }
}
