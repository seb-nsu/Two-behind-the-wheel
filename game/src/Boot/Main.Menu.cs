using Godot;
using ZweiAmSteuer.Audio;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.World;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.Run;
using ZweiAmSteuer.UI;
using ZweiAmSteuer.Core.Run;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Hauptmenü (Review-Paket C-06). Erscheint beim ersten Start im lokalen Modus, bevor der Hof beginnt. Ein Neustart
/// (Rücktaste/Select, Start nach Rundenende) zeigt es nicht wieder; aus der Pause führt M bzw. Y dorthin zurück.
/// Solange es offen ist, steht die Simulation. Tests und Benchmark überspringen es, <c>--menue-test</c> prüft es (<c>Testing/MenuScript.cs</c>).
/// </summary>
public partial class Main
{
    // Statisch: Das Menü kommt nur beim Spielstart und nach „Zum Hauptmenü“, nicht nach jedem Neustart.
    private static bool s_menuDone;
    private MainMenu? _menu;
    // Nach dem Biom-Wechsel baut ein neuer Run die andere Arena; das Menü kommt mit dem Fokus auf „Biom“ wieder.
    private static string? s_menuFocus;

    private bool InMenu => _menu != null;

    /// <summary>Einzelspieler im Menü gewählt (oder F2); das Rennen fragt das auch ab.</summary>
    public static bool SoloForced
    {
        get => s_soloForced;
        set => s_soloForced = value;
    }

    private void OpenMenu(MenuPage root = MenuPage.Main)
    {
        _menu = new MainMenu
        {
            Name = root == MenuPage.Pause ? "Pausenmenue" : "Hauptmenue", RootPage = root,
            StateText = MenuStateText, DeviceText = MenuDeviceText, DetailText = MenuDetail, PreviewFor = MenuPreview,
            DynamicEntries = MenuEntries, InitialFocus = s_menuFocus, EntryVisible = MenuEntryVisible,
        };
        s_menuFocus = null;
        _menu.Chosen += OnMenuChosen;
        _menu.Adjusted += OnMenuAdjusted;
        AddChild(_menu);
        _hud.Visible = false;
        if (root == MenuPage.Main) _sfx.Play(Run.SfxId.MotifMenu); // Leitmotiv als Spieluhr zum Titel
    }

    /// <summary>Pause mit Hilfe (Testrunde 07.12.2026): dasselbe Menü mit eigener Startseite, die Simulation steht.</summary>
    private void OpenPause(bool help = false)
    {
        _paused = true;
        OpenMenu(MenuPage.Pause);
        if (help) _menu!.Open(MenuPage.Controls, returnFocus: MainMenu.Controls);
    }

    private void ClosePause()
    {
        _menu?.QueueFree();
        _menu = null;
        _hud.Visible = true;
        _paused = false;
    }

    /// <summary>Das Pausenmenü ist offen (nicht das Hauptmenü).</summary>
    private bool InPauseMenu => _menu is { RootPage: MenuPage.Pause };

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
            case MainMenu.Single:
                // Einzelspieler: Solo-Doppelsteuerung (GDD 12), einer fährt und zielt. Vorher das Einsatz-Briefing.
                s_soloForced = true;
                UpdateSolo();
                _menu?.Open(MenuPage.Briefing);
                return;
            case MainMenu.Couch:
                // Zu zweit an einem Rechner. Mit nur einem Gerät bleibt es bei der Solo-Steuerung, das sagt der Hinweis.
                s_soloForced = false;
                UpdateSolo();
                _menu?.Open(MenuPage.Briefing);
                return;
            case MainMenu.StartShift:
                CloseMenuAndPlay();
                if (_solo && !s_soloForced) _hud.Flash(Loc.T("MENU_COUCH_ONE_DEVICE"), 5.0, MessagePriority.System);
                return;
            case MainMenu.Resume:
                ClosePause();
                return;
            case MainMenu.RestartRun:
                ClosePause();
                Restart(notifyPeer: true);
                return;
            case MainMenu.ToMainMenu:
                ClosePause();
                BackToMenu();
                return;
            case MainMenu.Race:
                // Rennmodus (GDD 12.2): Game tauscht den Run gegen das Rennen; das Menü kommt danach wieder.
                if (Game.Current == null) { _hud.Flash(Loc.T("MENU_RACE_NEEDS_GAME"), 3.0, MessagePriority.System); return; }
                Game.RaceMode = true;
                ReloadRun();
                return;
            case MainMenu.ZmLocal:
                // Zombiemeister (GDD 12.1): neuer Run, Gerät 1 fährt solo, Gerät 2 ist der Meister.
                StartZombieMaster();
                return;
            case MainMenu.ZmHostSteam:
            case MainMenu.ZmHostLan:
                HostZombieMaster(steam: id == MainMenu.ZmHostSteam);
                return;
            case MainMenu.Duel:
                // Duell (GDD 12.1): Game tauscht den Run gegen die Duell-Arena; das Menü kommt danach wieder.
                if (Game.Current == null) { _hud.Flash(Loc.T("MENU_RACE_NEEDS_GAME"), 3.0, MessagePriority.System); return; }
                Game.DuelMode = true;
                ReloadRun();
                return;
            case MainMenu.LeaderboardPage:
                OpenLeaderboard();
                return;
            case MainMenu.DuoImage:
                SaveDuoImage();
                break;
            case MainMenu.Vehicle:
                // Wagenwahl (07.12.2026): neuer Run mit dem nächsten freigeschalteten Wagen (Fuhrpark der Firmenzentrale,
                // 08.12.2026), Menü kommt mit Fokus auf „Wagen“ wieder. Gesperrte nennt der Eintrag mit Preis.
                var nextVehicle = Profile.NextUnlockedVehicle(NetSession.Vehicle);
                if (nextVehicle == NetSession.Vehicle) { _sfx.Play(Run.SfxId.Missed); break; }
                NetSession.Vehicle = nextVehicle;
                s_menuFocus = MainMenu.Vehicle;
                ReloadRun();
                return;
            case MainMenu.Biome:
                // Nur freigeschaltete Biome (Firmenzentrale); gesperrte nennt der Eintrag mit den fehlenden Lieferstopps.
                var nextBiome = Profile.NextUnlockedBiome(NetSession.Biome);
                if (nextBiome == NetSession.Biome) { _sfx.Play(Run.SfxId.Missed); break; }
                NetSession.Biome = nextBiome;
                s_menuFocus = MainMenu.Biome;
                ReloadRun();
                return;
            case MainMenu.Shift:
                ChooseNextShift();
                break;
            case MainMenu.SoloStyle:
                Profile.ToggleSoloStyle();
                if (_script == null) ProfileStore.Save(Profile);
                _sfx.Play(Run.SfxId.CardLock);
                break;
            case MainMenu.Language:
                Loc.Toggle();
                s_language = Loc.Current;
                _hud.RefreshHelp();
                break;
            case MainMenu.Retro:
                _ps1.Toggle();
                break;
            case MainMenu.Replay:
                Clips.ClipSettings.ToggleReplay();
                if (!Clips.ClipSettings.ReplayEnabled) Game.Current?.Replay.ClearBuffer();
                break;
            case MainMenu.Streamer:
                Clips.ClipSettings.ToggleStreamer();
                break;
            case MainMenu.CardTime:
                Profile.CycleCardTime();
                _draft.Limit = Profile.CardTimeSeconds;
                if (_script == null) ProfileStore.Save(Profile);
                break;
            case MainMenu.StopSwap:
                Profile.ToggleStopSwap();
                if (_script == null) ProfileStore.Save(Profile);
                break;
            case MainMenu.Hints:
                Profile.ToggleHints();
                _hints.Enabled = !Profile.HintsOff && _zm == null;
                if (_script == null) ProfileStore.Save(Profile);
                break;
            case MainMenu.Flashes:
                World.GraphicsSettings.ToggleFewerFlashes();
                break;
            case MainMenu.Shadows:
                World.GraphicsSettings.CycleShadows();
                World.GraphicsSettings.ApplyShadows(this);
                break;
            case MainMenu.Music:
            case MainMenu.Sfx:
                OnMenuAdjusted(id, 0);
                break;
            case MainMenu.HostSteam:
            case MainMenu.HostLan:
            case MainMenu.JoinLan:
                s_soloForced = false;
                UpdateSolo();
                // Wie F9, F10, F11: lokal weiterspielen, bis der Mitspieler da ist; dann lädt die Szene als Host oder Gast.
                CloseMenuAndPlay();
                _hud.Flash(id switch
                {
                    MainMenu.HostSteam => HostSteamMessage(),
                    MainMenu.HostLan => HostLanMessage(),
                    _ => JoinLanMessage(),
                }, 4.0);
                return;
            case MainMenu.Wishlist:
                OpenWishlist();
                break;
            case MainMenu.Quit:
                GetTree().Quit();
                return;
            default:
                if (id.StartsWith(MainMenu.WorkshopPrefix)) BuyUpgrade(id);
                else if (id.StartsWith(MainMenu.FleetPrefix)) BuyVehicle(id[MainMenu.FleetPrefix.Length..]);
                else if (id.StartsWith(MainMenu.CardPrefix)) ChoosePoolCard(id[MainMenu.CardPrefix.Length..]);
                break;
        }
        _menu?.Refresh();
    }

    /// <summary>Lautstärke ändern: 0 = weiter im Kreis (Enter), sonst 10er-Schritt. Effekte spielen zur Probe einen Ton.</summary>
    private void OnMenuAdjusted(string id, int dir)
    {
        if (id == MainMenu.Music) AudioSettings.ChangeMusic(dir);
        else { AudioSettings.ChangeSfx(dir); _sfx.Play(Run.SfxId.CardLock); }
    }

    private string MenuStateText(string id) => id switch
    {
        MainMenu.Biome => BiomeMenuText(),
        MainMenu.Vehicle => VehicleMenuText(),
        MainMenu.Shift => ShiftMenuText(),
        MainMenu.Music => Loc.F("MENU_MUSIC", AudioSettings.MusicPercent),
        MainMenu.Sfx => Loc.F("MENU_SFX", AudioSettings.SfxPercent),
        MainMenu.Retro => Loc.T(_ps1.Enabled ? "MENU_RETRO_ON" : "MENU_RETRO_OFF"),
        MainMenu.Replay => Loc.T(Clips.ClipSettings.ReplayEnabled ? "MENU_REPLAY_ON" : "MENU_REPLAY_OFF"),
        MainMenu.Streamer => Loc.T(Clips.ClipSettings.StreamerMode ? "MENU_STREAMER_ON" : "MENU_STREAMER_OFF"),
        MainMenu.Hints => Loc.T(Profile.HintsOff ? "MENU_HINTS_OFF" : "MENU_HINTS_ON"),
        MainMenu.SoloStyle => Loc.T(Profile.SoloDualControl ? "MENU_SOLO_DUAL" : "MENU_SOLO_RELAXED"),
        MainMenu.CardTime => Loc.T("MENU_CARDTIME_" + Profile.CardTime),
        MainMenu.StopSwap => Loc.T(Profile.StopSwapOff ? "MENU_STOPSWAP_OFF" : "MENU_STOPSWAP_ON"),
        MainMenu.Flashes => Loc.T(World.GraphicsSettings.FewerFlashes ? "MENU_FLASHES_FEWER" : "MENU_FLASHES_NORMAL"),
        MainMenu.Shadows => Loc.T("MENU_SHADOWS_" + World.GraphicsSettings.Shadows.ToString().ToUpperInvariant()),
        MainMenu.Workshop => Loc.F("MENU_WORKSHOP", Profile.Tips),
        MainMenu.WorkshopHeader => WorkshopHeaderText(),
        MainMenu.CardsHeader => CardsHeaderText(),
        MainMenu.CodexHeader => CodexHeaderText(),
        MainMenu.LeaderboardHeader => LeaderboardHeaderText(),
        _ when BoardFromMenuId(id) is { } board => LeaderboardButtonText(board),
        MainMenu.BriefingTitle => BriefingTitleText(),
        MainMenu.BriefingHeader => BriefingHeaderText(),
        _ when CodexType(id) is { } enemy => CodexButtonText(enemy),
        _ when ControlsButtonText(id) is { } role => role,
        MainMenu.DuoImage => _duoImageText ?? Loc.T("MENU_HQ_DUO_IMAGE"),
        _ when id.StartsWith(MainMenu.CardPrefix) => PoolCardText(id[MainMenu.CardPrefix.Length..]),
        _ when id.StartsWith(MainMenu.FleetPrefix) => FleetText(id[MainMenu.FleetPrefix.Length..]),
        _ when UpgradeFromId(id) is { } u => WorkshopText(u),
        _ => Loc.T("MENU_" + id.ToUpperInvariant()),
    };

    private string MenuDeviceText() => Loc.F("MENU_DEVICES", _devices[0], _devices[1]);

    /// <summary>Aus der Pause zurück ins Hauptmenü: Run verwerfen, online die Verbindung schließen.</summary>
    private void BackToMenu()
    {
        s_menuDone = false;
        s_zombieMaster = false;
        s_zmRound = 1;
        NetSession.GameMode = Core.Net.NetGameMode.Coop;
        if (NetSession.Transport != null) NetSession.Close(silent: false);
        ReloadRun();
    }

    private string HostSteamMessage() =>
        NetSession.HostSteam() is { } err ? Loc.F("NET_STEAM_OFF", err) : Loc.F("NET_WAITING", "Steam");

    private string HostLanMessage() =>
        NetSession.HostEnet() ?? Loc.F("NET_WAITING", $"LAN, Port {EnetTransport.DefaultPort}");

    private string JoinLanMessage() =>
        NetSession.JoinEnet(JoinAddress()) ?? Loc.F("NET_CONNECTING", JoinAddress());
}
