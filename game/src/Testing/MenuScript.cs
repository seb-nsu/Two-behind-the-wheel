using System.Linq;
using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Controls;
using ZweiAmSteuer.Core.Cards;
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

    private const string WsBumper = MainMenu.WorkshopPrefix + "bumper";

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
        _frames++;
        if (s_phase == 0)
        {
            switch (_frames)
            {
                case 5:
                    if (m.Menu == null) Fail("Menü fehlt");
                    else if (m.Menu.Focused != MainMenu.Single) Fail($"Fokus {m.Menu.Focused} statt Einzelspieler");
                    if (m.Director.Hof.Active) Fail("Hof läuft schon hinter dem Menü");
                    for (int i = 0; i < 2; i++) Ui("ui_down"); // Einzelspieler → Zu zweit → Online
                    break;
                case 10:
                    if (m.Menu?.Focused != MainMenu.Online) Fail($"Fokus {m.Menu?.Focused} statt Online");
                    Ui("ui_accept"); // UI-Ereignisse kommen erst im nächsten Bild an
                    break;
                case 15:
                    if (m.Menu is not { OnlineOpen: true } || m.Menu.Focused != MainMenu.HostSteam) Fail("Online-Seite nicht offen");
                    Ui("ui_cancel"); // Esc/B: zurück
                    break;
                case 20:
                    if (m.Menu is not { OnlineOpen: false } || m.Menu.Focused != MainMenu.Online) Fail("Zurück von der Online-Seite klappt nicht");
                    Ui("ui_down"); // Online → Rennen
                    break;
                case 21:
                    if (m.Menu?.Focused != MainMenu.Race) Fail($"Fokus {m.Menu?.Focused} statt Rennen");
                    Ui("ui_down"); // Rennen → Firmenzentrale (das Rennen selbst prüft --renn-test)
                    break;
                case 22:
                    if (m.Menu?.Focused != MainMenu.Workshop) Fail($"Fokus {m.Menu?.Focused} statt Firmenzentrale");
                    Ui("ui_accept");
                    break;
                case 24:
                    // Werkstatt (Plan 5.5): ohne Trinkgeld kein Kauf.
                    if (m.Menu is not { WorkshopOpen: true } || m.Menu.Focused != WsBumper) Fail($"Werkstatt nicht offen (Fokus {m.Menu?.Focused})");
                    Ui("ui_accept");
                    break;
                case 26:
                    if (m.Profile.Level(WorkshopUpgrade.Bumper) != 0) Fail("Kauf ohne Trinkgeld");
                    m.Profile.Tips = MetaProfile.Costs[0] + 7;
                    Ui("ui_accept");
                    break;
                case 28:
                    if (m.Profile.Level(WorkshopUpgrade.Bumper) != 1 || m.Profile.Tips != 7) Fail($"Kauf klappt nicht (Stufe {m.Profile.Level(WorkshopUpgrade.Bumper)}, Konto {m.Profile.Tips})");
                    string text = m.Menu?.ButtonText(WsBumper) ?? "";
                    if (!text.Contains("1/3") || text.Contains('{') || text.Contains("WS_")) Fail($"Werkstatt-Text falsch: {text}");
                    Ui("ui_cancel"); // Esc/B: zurück
                    break;
                case 30:
                    if (m.Menu is not { WorkshopOpen: false } || m.Menu.Focused != MainMenu.Workshop) Fail("Zurück aus der Werkstatt klappt nicht");
                    Ui("ui_down"); // Firmenzentrale → Wagen
                    break;
                case 31:
                    // Wagenwahl (07.12.2026); Wählen baut den Run neu, das prüft der Müllwagen-Test über --wagen.
                    if (m.Menu?.Focused != MainMenu.Vehicle) Fail($"Fokus {m.Menu?.Focused} statt Wagen");
                    else if (!(m.Menu.ButtonText(MainMenu.Vehicle) ?? "").Contains("Eiswagen") && !(m.Menu.ButtonText(MainMenu.Vehicle) ?? "").Contains("Ice cream")) Fail($"Wagen-Text falsch: {m.Menu.ButtonText(MainMenu.Vehicle)}");
                    Ui("ui_down"); // Wagen → Biom
                    break;
                case 33:
                    if (m.Menu?.Focused != MainMenu.Biome) Fail($"Fokus {m.Menu?.Focused} statt Biom");
                    Ui("ui_down"); // Biom → Sprache (Biom selbst baut den Run neu, das prüft der Camping-Test nicht hier)
                    break;
                case 35:
                    if (m.Menu?.Focused != MainMenu.Language) Fail($"Fokus {m.Menu?.Focused} statt Sprache");
                    _langBefore = TranslationServer.GetLocale();
                    Ui("ui_accept");
                    break;
                case 40:
                    s_langAfterToggle = TranslationServer.GetLocale();
                    if (s_langAfterToggle == _langBefore) Fail("Sprache nicht umgeschaltet");
                    if (m.Tick != 0) Fail($"Simulation lief im Menü ({m.Tick} Ticks)");
                    for (int i = 0; i < 7; i++) Ui("ui_up");
                    break;
                case 45:
                    if (m.Menu?.Focused != MainMenu.Single) Fail($"Fokus {m.Menu?.Focused} statt Einzelspieler (zurück)");
                    Ui("ui_accept");
                    break;
                case 55:
                    if (m.Menu != null) Fail("Menü nach Einzelspieler noch offen");
                    if (!m.Solo) Fail("Einzelspieler startet nicht solo");
                    if (!m.Director.Hof.Active) Fail("Hof nicht gestartet");
                    if (m.Tick == 0) Fail("Simulation läuft nicht");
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
        if (ok) GD.Print($"MENUE-TEST OK: Menü, Fokus, Online-Seite und zurück, Werkstatt (Kauf), Sprache ({s_langAfterToggle}), Einzelspieler, Neustart ohne Menü und ohne Szenen-Neuladen");
        else GD.PrintErr($"MENUE-TEST FEHLER: {_error}");
        Main.GetTree().Quit(ok ? 0 : 1);
    }
}
