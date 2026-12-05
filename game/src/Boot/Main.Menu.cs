using Godot;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Hauptmenü (Review-Paket C-06). Erscheint beim ersten Start im lokalen Modus, bevor der Hof beginnt. Ein Neustart
/// (Rücktaste/Select, Start nach Rundenende) zeigt es nicht wieder; aus der Pause führt M bzw. Y dorthin zurück.
/// Solange es offen ist, steht die Simulation. Tests und Benchmark überspringen es, <c>--menue-test</c> prüft es.
/// </summary>
public partial class Main
{
    // Statisch: Das Menü kommt nur beim Spielstart und nach „Zum Hauptmenü“, nicht nach jedem Neustart.
    private static bool s_menuDone;
    private MainMenu? _menu;
    private MenuScript? _menuScript;

    private bool InMenu => _menu != null;

    private void OpenMenu()
    {
        _menu = new MainMenu { Name = "Hauptmenue", StateText = MenuStateText, DeviceText = MenuDeviceText };
        _menu.Chosen += OnMenuChosen;
        AddChild(_menu);
        _hud.Visible = false;
    }

    private void CloseMenuAndPlay()
    {
        s_menuDone = true;
        _menu?.QueueFree();
        _menu = null;
        _hud.Visible = true;
        if (_mode != SessionMode.Guest) StartHof();
    }

    private void OnMenuChosen(string id)
    {
        switch (id)
        {
            case MainMenu.Play:
                CloseMenuAndPlay();
                return;
            case MainMenu.Solo:
                s_soloForced = !s_soloForced;
                UpdateSolo();
                break;
            case MainMenu.Language:
                Loc.Toggle();
                s_language = Loc.IsGerman ? "de" : "en";
                _hud.RefreshHelp();
                break;
            case MainMenu.Retro:
                _ps1.Toggle();
                break;
            case MainMenu.HostSteam:
            case MainMenu.HostLan:
            case MainMenu.JoinLan:
                // Wie F9, F10, F11: lokal weiterspielen, bis der Mitspieler da ist; dann lädt die Szene als Host oder Gast.
                CloseMenuAndPlay();
                _hud.Flash(id switch
                {
                    MainMenu.HostSteam => HostSteamMessage(),
                    MainMenu.HostLan => HostLanMessage(),
                    _ => JoinLanMessage(),
                }, 4.0);
                return;
            case MainMenu.Quit:
                GetTree().Quit();
                return;
        }
        _menu?.Refresh();
    }

    private string MenuStateText(string id) => id switch
    {
        MainMenu.Solo => Loc.T(s_soloForced || _solo ? "MENU_SOLO_ON" : "MENU_SOLO_OFF"),
        MainMenu.Retro => Loc.T(_ps1.Enabled ? "MENU_RETRO_ON" : "MENU_RETRO_OFF"),
        _ => Loc.T("MENU_" + id.ToUpperInvariant()),
    };

    private string MenuDeviceText() => Loc.F("MENU_DEVICES", _devices[0], _devices[1]);

    /// <summary>Aus der Pause zurück ins Hauptmenü: Run verwerfen, online die Verbindung schließen.</summary>
    private void BackToMenu()
    {
        s_menuDone = false;
        if (NetSession.Transport != null) NetSession.Close(silent: false);
        GetTree().ReloadCurrentScene();
    }

    private string HostSteamMessage() =>
        NetSession.HostSteam() is { } err ? Loc.F("NET_STEAM_OFF", err) : Loc.F("NET_WAITING", "Steam");

    private string HostLanMessage() =>
        NetSession.HostEnet() ?? Loc.F("NET_WAITING", $"LAN, Port {EnetTransport.DefaultPort}");

    private string JoinLanMessage() =>
        NetSession.JoinEnet(JoinAddress()) ?? Loc.F("NET_CONNECTING", JoinAddress());

    /// <summary>
    /// Menü-Test (<c>--menue-test</c>): Menü erscheint, Simulation steht, Steuerkreuz/Pfeile bewegen den Fokus,
    /// Sprache umschalten wirkt, „Spielen“ startet den Hof. Danach Neustart per Szenen-Neuladen: Das Menü darf
    /// nicht wiederkommen, die Sprache bleibt. Gesteuert wird über echte UI-Aktionen (<c>ui_down</c>, <c>ui_accept</c>).
    /// </summary>
    private sealed class MenuScript
    {
        // Statisch: Phase 2 läuft nach dem Neuladen in einer neuen Main-Instanz weiter.
        private static int s_phase;
        private static string s_langAfterToggle = "";
        private readonly Main _main;
        private int _frames;
        private string _error = "";
        private string _langBefore = "";

        public MenuScript(Main main) => _main = main;

        private static void Ui(string action)
        {
            Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = true });
            Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = false });
        }

        private void Fail(string why) => _error = _error.Length == 0 ? why : _error;

        public void Frame()
        {
            var m = _main;
            _frames++;
            if (s_phase == 0)
            {
                switch (_frames)
                {
                    case 5:
                        if (m._menu == null) Fail("Menü fehlt");
                        else if (m._menu.Focused != MainMenu.Play) Fail($"Fokus {m._menu.Focused} statt Spielen");
                        if (m._director.Hof.Active) Fail("Hof läuft schon hinter dem Menü");
                        for (int i = 0; i < 5; i++) Ui("ui_down"); // Spielen → Solo → Steam → LAN hosten → beitreten → Sprache
                        break;
                    case 10:
                        if (m._menu?.Focused != MainMenu.Language) Fail($"Fokus {m._menu?.Focused} statt Sprache");
                        _langBefore = TranslationServer.GetLocale();
                        Ui("ui_accept"); // UI-Ereignisse kommen erst im nächsten Bild an
                        break;
                    case 13:
                        s_langAfterToggle = TranslationServer.GetLocale();
                        if (s_langAfterToggle == _langBefore) Fail("Sprache nicht umgeschaltet");
                        break;
                    case 15:
                        if (m._tick != 0) Fail($"Simulation lief im Menü ({m._tick} Ticks)");
                        for (int i = 0; i < 5; i++) Ui("ui_up");
                        break;
                    case 20:
                        if (m._menu?.Focused != MainMenu.Play) Fail($"Fokus {m._menu?.Focused} statt Spielen (zurück)");
                        Ui("ui_accept");
                        break;
                    case 30:
                        if (m._menu != null) Fail("Menü nach Spielen noch offen");
                        if (!m._director.Hof.Active) Fail("Hof nicht gestartet");
                        if (m._tick == 0) Fail("Simulation läuft nicht");
                        if (_error.Length > 0)
                        {
                            Finish();
                            return;
                        }
                        s_phase = 1;
                        m.Restart(notifyPeer: false);
                        break;
                }
                return;
            }
            // Phase 2, nach dem Neuladen.
            if (_frames == 10)
            {
                if (m._menu != null) Fail("Menü nach Neustart wieder da");
                if (!m._director.Hof.Active) Fail("Hof nach Neustart nicht gestartet");
                if (TranslationServer.GetLocale() != s_langAfterToggle) Fail("Sprache nach Neustart zurückgesetzt");
                Finish();
            }
        }

        private void Finish()
        {
            bool ok = _error.Length == 0;
            if (ok) GD.Print($"MENUE-TEST OK: Menü, Fokus, Sprache ({s_langAfterToggle}), Spielen, Neustart ohne Menü");
            else GD.PrintErr($"MENUE-TEST FEHLER: {_error}");
            _main.GetTree().Quit(ok ? 0 : 1);
        }
    }
}
