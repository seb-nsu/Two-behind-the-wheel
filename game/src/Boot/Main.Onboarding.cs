using System;
using System.Linq;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Einstieg und Solo (Gutachten 11.12.2026, Punkte 7 und 8):
/// <list type="bullet">
/// <item>Die Systeme kommen über die ersten drei Runden im Profil (<see cref="OnboardingRules"/>). Online bestimmt das
/// Profil des Hosts die Stufe (zweites ChatGPT-Gutachten 18.12.2026, Punkt 5): Sie steht im Welcome und im Snapshot des
/// Rundenablaufs (Protokoll 31), der Gast übernimmt sie und bekommt dieselbe Ansage. In Testskripten und im
/// Zombiemeister gilt alles, außer <c>--einstieg=N</c> erzwingt eine Stufe.</item>
/// <item>„Solo entspannt“: Wer allein spielt, fährt nur; der Wagen zielt und feuert selbst (<see cref="AutoGunner"/>),
/// die Sorte stellt die Solo-Automatik. Greifhaken (RB · rechte Maustaste) zielt mit rechtem Stick oder Maus,
/// Sonderwaffe zündet selbst oder per Y · Q. Die Doppelsteuerung bleibt als Option unter „Schicht fahren“.</item>
/// </list>
/// </summary>
public partial class Main
{
    private OnboardingRules _onboarding = OnboardingRules.Full;
    private readonly AutoGunner _autoGunner = new();
    private bool _autoLastFire, _autoLastFlavor;

    /// <summary>Einstiegsstufe der laufenden Runde (für Tests).</summary>
    internal OnboardingRules Onboarding => _onboarding;

    /// <summary>Solo entspannt aktiv (lokal, allein, nicht im Zombiemeister, nicht abgewählt).</summary>
    internal bool SoloRelaxed => _solo && _zm == null && _mode == SessionMode.Local && !Profile.SoloDualControl;

    /// <summary>
    /// Einstiegsstufe bestimmen und anwenden (Host/lokal, beim Start des Hofs: dann stehen Spielart, Schicht und Wagen
    /// fest; ohne Hof gleich beim Start). <c>--einstieg=N</c> erzwingt eine Stufe (Tests, Ausprobieren). Die Stufe geht
    /// über den Rundenablauf an den Gast und steht für das nächste Welcome bereit.
    /// </summary>
    private void ApplyOnboarding()
    {
        _onboarding = DecideOnboarding();
        _director.Onboarding = _onboarding.ToByte();
        NetSession.Onboarding = _director.Onboarding;
        if (!_onboarding.DailyGoals) Array.Clear(_shift.Goals);
        _chef.OrdersEnabled = _onboarding.ChefOrders;
        var excluded = _script != null ? Enumerable.Empty<string>() : Profile.ExcludedCards();
        // Bimmel-Karten nur, wo es eine Bimmel gibt (Eiswagen, ab der zweiten Runde).
        var noChime = _pool.Cards.Where(c => c.NeedsChime && !_combat.HasChime).Select(c => c.Id);
        _pool.Exclude(excluded.Concat(_onboarding.LockedCards(_pool.Cards)).Concat(noChime));
    }

    /// <summary>Stufe, die dieser Rechner als Host oder lokal jetzt hätte (Profil, Schicht, Spielart).</summary>
    private OnboardingRules DecideOnboarding()
    {
        int forced = ForcedOnboardingStage();
        if (forced > 0) return new OnboardingRules(Math.Clamp(forced, 1, OnboardingRules.FullStage), Fresh: true);
        if (_mode != SessionMode.Guest && _zm == null && _script == null && NetSession.GameMode == NetGameMode.Coop) return OnboardingRules.For(Profile, ShiftRules.Level);
        return OnboardingRules.Full;
    }

    /// <summary>
    /// In der Lobby vor jedem Handshake: die Stufe fürs Welcome bereitlegen. Der Host kann noch im Menü stehen, dann
    /// gilt die Stufe zu Profil und gewählter Schicht; nach dem Neustart als Host kommt dieselbe heraus.
    /// </summary>
    private void PrepareWelcomeOnboarding() => NetSession.Onboarding = DecideOnboarding().ToByte();

    private static int ForcedOnboardingStage()
    {
        foreach (string a in Godot.OS.GetCmdlineUserArgs())
            if (a.StartsWith("--einstieg=") && int.TryParse(a["--einstieg=".Length..], out int n)) return n;
        return 0;
    }

    private bool _guestSawHof;

    /// <summary>Gast beim Start: Stufe aus dem Welcome des Hosts (bis der erste Snapshot sie bestätigt).</summary>
    private void InitGuestOnboarding()
    {
        _onboarding = OnboardingRules.FromByte(NetSession.Onboarding);
        _director.Onboarding = _onboarding.ToByte();
    }

    /// <summary>
    /// Gast nach jedem Snapshot: Stufe des Hosts übernehmen (ändert sich nach einem Neustart, wenn der Host eine Runde
    /// mehr im Profil hat) und beim Verlassen des Hofs dieselbe Ansage zeigen wie der Host.
    /// </summary>
    private void SyncGuestOnboarding()
    {
        if (_director.Onboarding != _onboarding.ToByte()) _onboarding = OnboardingRules.FromByte(_director.Onboarding);
        if (_director.Hof.Active) _guestSawHof = true;
        else if (_guestSawHof)
        {
            _guestSawHof = false;
            AnnounceOnboarding();
        }
    }

    /// <summary>Beim Verlassen des Hofs: sagen, was in dieser Runde neu dazukommt.</summary>
    private void AnnounceOnboarding()
    {
        string key = _onboarding.NewSystemsKey;
        if (key.Length > 0) _hud.Flash(Loc.T(key), 5.0, MessagePriority.Tip);
    }

    /// <summary>
    /// Schütze für „Solo entspannt“: Zielpunkt und Feuer vom <see cref="AutoGunner"/> (menschlich nachgeführt), Haken,
    /// Sonderwaffe und Sorte von Hand weiterhin möglich.
    /// </summary>
    private GunnerControls RelaxedGunner(in PlayerInputPacket p, float dt)
    {
        var snap = VehicleSnap(0f);
        var d = _autoGunner.Decide(_combat, snap, useFlavors: true, _autoLastFire, _autoLastFlavor, dt);
        var aim = _autoGunner.Smooth(d.Aim, snap.Pos, dt);
        _autoLastFire = d.Fire;
        _autoLastFlavor = p.Has(InputButtons.Flavor);
        return new GunnerControls(aim, d.Fire, p.Has(InputButtons.Hook), d.Special || p.Has(InputButtons.Special), p.Has(InputButtons.Flavor));
    }
}
