using System.Collections.Generic;
using ZweiAmSteuer.Cards;
using ZweiAmSteuer.Combat;
using ZweiAmSteuer.Controls;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Run;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Zugriff für die Testskripte in <c>game/src/Testing/</c> (C-06): Sie lesen den Zustand des Runs und lösen
/// dieselben Abläufe aus wie Spieler. Alles <c>internal</c>, nur innerhalb der Spiel-Assembly sichtbar.
/// </summary>
public partial class Main
{
    internal CombatWorld Combat => _combat;
    /// <summary>Zustand für den Vergleich Host gegen Gast in den Netztests.</summary>
    internal SyncState SyncStateForTest(in VehicleNetState vehicle)
    {
        var s = SyncState.Of(_parts, vehicle, _mode == SessionMode.Guest ? _replica : null);
        s.Add("einstieg/stufe", Onboarding.Stage);
        if (_zm != null)
        {
            s.Add("meister/runde", _zmRunRound);
            s.Add("meister/kaeufe", _zm.Purchases);
            s.Add("meister/auswahl", _zm.Selected);
            s.Add("meister/budget", _zm.Budget, System.Math.Max(0.02, _zm.Budget / 1000.0));
        }
        return s;
    }
    internal CardDraft Draft => _draft;
    internal CardPool Pool => _pool;
    internal SpecialSlot Special => _special;
    internal RunDirector Director => _director;
    internal DeterministicRandom RunRng => _runRng;
    internal ChefRadio Chef => _chef;
    internal CombatRenderer Renderer => _renderer;
    internal HookSystem Hooks => _hookSystem;
    internal Sfx Sounds => _sfx;
    internal PrototypeHud Hud => _hud;
    internal ZweiAmSteuer.Vehicle.HatchMarker Hatch => _hatch;
    internal MainMenu? Menu => _menu;
    internal SessionMode Mode => _mode;
    internal uint Tick => _tick;
    internal IReadOnlyList<InputDevice> Devices => _devices;
    internal bool Solo => _solo;
    internal bool Paused => _paused;
    internal bool EndAnnounced => _endAnnounced;
    internal bool RestartArmed => _restartArmedUntilMs > 0;
    internal float CorrectionAvg => _correctionAvg;
    internal int Reconnects => _reconnects;
    internal int LagCompensated => _lag.Compensated;

    /// <summary>Rückfrage zum Neustart verwerfen, damit ein Test nicht versehentlich neu startet.</summary>
    internal void ClearRestartConfirm() => _restartArmedUntilMs = 0;

    internal string EndTextForTest() => EndText();
    internal void CelebrateEvolutionForTest(CardDefinition card) => CelebrateEvolution(card);
    internal string ChefTextForTest() => ChefText();
    internal string OrderHudTextForTest() => OrderHudText();
    internal string NetHudTextForTest() => NetHudText();
    internal VehicleSnapshot VehicleSnapForTest() => VehicleSnap(0f);
    /// <summary>Explosion nur als Optik (Vergleichsbilder, Messung).</summary>
    internal void ExplosionForTest(Godot.Vector3 center, float r) => SpawnExplosion(center, r);
    internal void AssignDevicesForTest() => AssignDevices();
    internal void JoyChangedForTest(long device, bool connected) => OnJoyConnectionChanged(device, connected);
    internal void UpdateSoloForTest() => UpdateSolo();
    internal void SkipHofForTest() => SkipHof();
    internal void StartHofForTest() => StartHof();
    internal void RestartForTest() => Restart(notifyPeer: false);
    /// <summary>Online neu starten wie mit der Taste: die Gegenseite lädt mit (Seitentausch im Zombiemeister).</summary>
    internal void RestartOnlineForTest() => Restart(notifyPeer: true);
    internal int ZombieMasterRoundForTest => _zmRunRound;
    internal void BuyVehicleForTest(string slug) => BuyVehicle(slug);
    internal string FleetTextForTest(string slug) => FleetText(slug);
    internal string VehicleMenuTextForTest() => VehicleMenuText();
    internal string ShiftMenuTextForTest() => ShiftMenuText();
    internal string ShiftDetailForTest() => ShiftDetail();
    internal string ShiftBriefingForTest() => ShiftBriefingText();
    internal string EventHudLineForTest() => EventHudLine();
    internal void ApplyShiftLevelForTest() => ApplyShiftLevel();
    internal int TipsWithShiftBonusForTest() => TipsWithShiftBonus();
    internal void ChooseNextShiftForTest() => ChooseNextShift();
    internal MetaProfile ProfileForTest => Profile;
    internal bool MenuEntryVisibleForTest(string id) => MenuEntryVisible(id);

    /// <summary>Menü für Bilder öffnen (Hauptmenü oder Pause), optional gleich auf einer Unterseite.</summary>
    internal void OpenMenuForTest(MenuPage root, MenuPage? page = null)
    {
        CloseMenuForTest();
        if (root == MenuPage.Pause) _paused = true;
        OpenMenu(root);
        if (page is { } p) _menu!.Open(p);
    }

    internal void CloseMenuForTest()
    {
        if (_menu == null) return;
        RemoveChild(_menu);
        _menu.QueueFree();
        _menu = null;
        _hud.Visible = true;
        _paused = false;
    }
}
