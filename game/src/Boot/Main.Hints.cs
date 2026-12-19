using System.Linq;
using Godot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.Run;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Einsteiger-Tipps der ersten Schichten (Tutorial-Runde 10.12.2026): Nach dem Hof erklärt je ein kurzer Tipp jede
/// Mechanik in dem Moment, in dem sie zum ersten Mal auftaucht (Kunde, Kette, Kartenwahl, Lieferstopp, Sonderwaffe …),
/// samt Tasten. Jeder Tipp kommt einmal je Profil; der Wagen-Tipp einmal je Wagen. Auswahl und Takt rechnet
/// <see cref="ShiftHints"/> im Kern, die Texte stehen unter <c>HINT_*</c> in <c>texte.csv</c>. Abschaltbar in den
/// Einstellungen; Einschalten zeigt alle noch einmal. Testskripte sehen keine Tipps, außer mit <c>--tipps</c>.
/// </summary>
public partial class Main
{
    private ShiftHints _hints = null!;

    /// <summary>Für Tests: die Tipp-Auswahl dieses Runs.</summary>
    internal ShiftHints Hints => _hints;

    private void InitHints()
    {
        bool scripted = _script != null && !OS.GetCmdlineUserArgs().Contains("--tipps");
        _hints = new ShiftHints(Profile.HintsSeen) { Enabled = !Profile.HintsOff && _zm == null && !scripted };
        _hints.Shown += id =>
        {
            Profile.HintsSeen = _hints.Seen;
            if (_script == null) ProfileStore.Save(Profile);
            _sfx.Play(SfxId.CardLock);
        };
    }

    /// <summary>Jeden Tick aus <see cref="UpdateHud"/> (Host, lokal, Gast): Signale sammeln und den Tipp anzeigen.</summary>
    private void TickHints()
    {
        if (_hints == null) return;
        bool running = !InMenu && !_director.Hof.Active && !_endAnnounced && !_paused;
        if (running)
        {
            var res = _combat.Resources;
            var s = new HintSignals
            {
                Time = _director.Time,
                Solo = _seats.IsSolo,
                Vehicle = NetSession.Vehicle,
                DraftActive = _draft.Active,
                CustomersWaiting = _combat.Customers.Waiting,
                Chain = _shift.Chain,
                StopOpen = _director.Phase == StopPhase.Open,
                StopsDone = _director.Delivered,
                Fuel = res.Fuel,
                SpecialReady = _combat.SpecialReady,
                ChimeReady = _combat.ChimeReady,
                HpFraction = res.MaxHp > 0f ? res.Hp / res.MaxHp : 1f,
                BossActive = _combat.BossAlive,
                FinalOpen = _director.Final == FinalPhase.Open,
                CapsAround = _director.Time >= CombatWorld.FlavorCapsFrom,
                MessageShowing = _hud.MessageShowing,
            };
            _hints.Tick(Dt, s);
        }
        _hud.SetHint(running && _hints.Current is { } id ? HintText(id) : "", _hints.TimeLeft);
    }

    private string HintText(HintId id) =>
        Loc.F("HINT_PREFIX", Loc.T(RelaxedHintKey(ShiftHints.TextKey(id, _hints.CurrentVehicle, _seats.IsSolo))));

    /// <summary>Solo entspannt: Rollen- und Eiswagen-Tipp erklären, dass der Wagen selbst schießt.</summary>
    private string RelaxedHintKey(string key) => !SoloRelaxed ? key : key switch
    {
        "HINT_ROLES_SOLO" => "HINT_ROLES_RELAXED",
        "HINT_TASK_ICECREAM_SOLO" => "HINT_TASK_ICECREAM_RELAXED",
        _ => key,
    };
}
