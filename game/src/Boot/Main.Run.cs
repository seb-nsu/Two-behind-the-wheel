using Godot;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.Run;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Boot;

/// <summary>Woche 3 (Aufgaben 1.16, 1.17): Kartenwahl, Sonderkarten, Lieferstopps, 15-Minuten-Timer, Banner und Töne.</summary>
public partial class Main
{
    /// <summary>Nur wo gerechnet wird (lokal, Host). Der Gast sieht die Folgen über den Snapshot.</summary>
    private void HookRunEvents()
    {
        _combat.Resources.LevelUp += _ => _pendingLevelUps++;
        _director.StopEntered += _ =>
        {
            // GDD 5.3: Einfahren tauscht sofort die Rollen, mit Dachsprung, ohne Abklingzeit zu verbrauchen.
            if (!_seats.IsSolo) _vehicle.RoofJump.ForceSwapJump();
        };
        _director.StopCompleted += stop =>
        {
            _combat.Resources.Refuel();
            _combat.Resources.Repair(RunDirector.RepairOnDelivery);
            _pendingLevelUps++; // Gratis-Upgrade-Kiste: eine zusätzliche Kartenwahl
            _bus.RaiseDeliveryCompleted(stop);
        };
        _director.StopMissed += _ => _combat.SpawnInspector(VehicleSnap(0f));
    }

    private void TryBeginDraft()
    {
        if (_pendingLevelUps <= 0 || _pool.Count == 0) return;
        _pendingLevelUps--;
        var offer = _pool.DrawOffer(_runRng);
        if (offer.Length == 0) return;
        _draft.Begin(offer, _seats.IsSolo);
        _swapHeld[0] = _swapHeld[1] = true; // Tausch-Taste erst nach der Wahl wieder als Druck werten
    }

    private void DraftTick(float realDt)
    {
        int players = _seats.IsSolo ? 1 : 2;
        for (int p = 0; p < players && _draft.Active; p++)
        {
            var input = DraftInput.FromPackets(_prevPackets[p], _packets[p]);
            if (_draft.Input(p, input) is { } result) ApplyDraftResult(result);
        }
        if (_draft.Active && _draft.Update(realDt) is { } timeout) ApplyDraftResult(timeout);
    }

    private void ApplyDraftResult(DraftResult r)
    {
        if (r.CardIndex < 0 || r.CardIndex >= _pool.Count) return;
        var card = _pool[r.CardIndex];
        if (card.Kind == CardKind.Special)
        {
            _pool.Take(r.CardIndex, _combat.Stats);
            _special.Load(r.CardIndex, card.Special);
        }
        else
        {
            _pool.Take(r.CardIndex, _combat.Stats);
        }
        if (r.Resolution == DraftResolution.TeamSpirit)
            _combat.Resources.AddXp(Mathf.CeilToInt(_combat.Resources.XpToNext * CardDraft.TeamSpiritXpBonus));
    }

    /// <summary>Sonderkarte: beide drücken fast gleichzeitig die Hupe (GDD 7.3).</summary>
    private void HandleHorns(float dt)
    {
        int players = _seats.IsSolo ? 1 : 2;
        for (int p = 0; p < players; p++)
        {
            bool edge = _packets[p].Has(InputButtons.Horn) && !_prevPackets[p].Has(InputButtons.Horn);
            if (!edge) continue;
            var pos = new System.Numerics.Vector2(_vehicle.GlobalPosition.X, _vehicle.GlobalPosition.Z);
            _special.Press(p, _seats.IsSolo, _combat.Stats, _combat, pos);
        }
    }

    /// <summary>F7: eine Minute vorspulen (zum Testen von Lieferstopp und Final-Sprint).</summary>
    private void SkipMinute()
    {
        var pos = new System.Numerics.Vector2(_vehicle.GlobalPosition.X, _vehicle.GlobalPosition.Z);
        _director.SkipAhead(60f, pos, _runRng, _combat.ArenaHalfExtent);
        _hud.Flash(Loc.T("DEBUG_SKIP"), 1.0);
    }

    // ---------- Banner und Töne aus Zustandswechseln (gleich auf Host, lokal und Gast) ----------

    private int _wLevel = 1, _wRound, _wStop, _wDriver = 1, _wSpecialCard = -1, _wStage = 1, _wSecond = -1;
    private StopPhase _wPhase;
    private bool _wSwapped, _wFinished, _wVeto0 = true, _wVeto1 = true, _wDraftActive;
    private SpecialEffect _wRunning;

    private void WatchState()
    {
        var r = _combat.Resources;
        if (r.Level > _wLevel) { _sfx.Play(SfxId.LevelUp); _hud.Flash(Loc.F("LEVEL_UP", r.Level), 1.2); }
        _wLevel = r.Level;

        if (_draft.Round != _wRound)
        {
            _wRound = _draft.Round;
            if (_draft.LastCard >= 0 && _draft.LastCard < _pool.Count)
            {
                string name = Loc.T(_pool[_draft.LastCard].NameKey);
                switch (_draft.LastResolution)
                {
                    case DraftResolution.TeamSpirit:
                        _hud.Flash($"{Loc.T("TEAM_SPIRIT")}\n{Loc.F("CARD_TAKEN", name)}", 2.5);
                        _sfx.Play(SfxId.TeamSpirit);
                        break;
                    case DraftResolution.Captain:
                        _hud.Flash($"{Loc.F("CAPTAIN_DECIDED", _draft.LastDecidedBy + 1)}\n{Loc.F("CARD_TAKEN", name)}", 2.5);
                        _sfx.Play(SfxId.CardLock);
                        break;
                    default:
                        _hud.Flash(Loc.F("CARD_TAKEN", name), 2.0);
                        _sfx.Play(SfxId.CardLock);
                        break;
                }
            }
        }
        if (_draft.Active && _wDraftActive)
        {
            if (_wVeto0 && !_draft.VetoAvailable(0)) { _hud.Flash(Loc.F("VETO_USED", 1), 1.2); _sfx.Play(SfxId.Veto); }
            if (_wVeto1 && !_draft.VetoAvailable(1)) { _hud.Flash(Loc.F("VETO_USED", 2), 1.2); _sfx.Play(SfxId.Veto); }
        }
        _wDraftActive = _draft.Active;
        _wVeto0 = _draft.VetoAvailable(0);
        _wVeto1 = _draft.VetoAvailable(1);

        if (_director.Stop != _wStop || _director.Phase != _wPhase)
        {
            switch (_director.Phase)
            {
                case StopPhase.Open:
                    _hud.Flash(Loc.F("STOP_OPEN", _director.Stop), 3.0);
                    _sfx.Play(SfxId.StopOpen);
                    break;
                case StopPhase.Completed:
                    _hud.Flash(Loc.T("STOP_DONE"), 3.0);
                    _sfx.Play(SfxId.Delivered);
                    break;
                case StopPhase.Missed:
                    _hud.Flash(Loc.T("STOP_MISSED"), 3.0);
                    _sfx.Play(SfxId.Missed);
                    break;
            }
            _wStop = _director.Stop;
            _wPhase = _director.Phase;
        }
        if (_director.SwappedThisStop && !_wSwapped && !_seats.IsSolo) _hud.Flash(Loc.T("STOP_SWAP"), 2.0);
        _wSwapped = _director.SwappedThisStop;
        if (_director.Stage != _wStage && _director.FinalSprint) _hud.Flash(Loc.T("FINAL_START"), 3.0);
        _wStage = _director.Stage;
        if (_director.Finished && !_wFinished && _mode == SessionMode.Guest)
        {
            _hud.Flash(Loc.F("RUN_DONE", _director.Delivered), 999);
            _sfx.Play(SfxId.RunDone);
        }
        _wFinished = _director.Finished;
        int sec = (int)_director.TimeLeft;
        if (sec != _wSecond && sec < 10 && !_director.Finished) _sfx.Play(SfxId.TimerTick);
        _wSecond = sec;

        if (_seats.DriverPeer != _wDriver)
        {
            _wDriver = _seats.DriverPeer;
            if (!_seats.IsSolo)
            {
                _sfx.Play(SfxId.Swap);
                if (!_director.SwappedThisStop || _director.Phase != StopPhase.Open)
                    _hud.Flash($"Rollentausch! Jetzt fährt Spieler {_seats.DriverPeer}");
            }
        }

        if (_special.CardIndex != _wSpecialCard)
        {
            if (_special.CardIndex >= 0) _sfx.Play(SfxId.CardLock);
            _wSpecialCard = _special.CardIndex;
        }
        if (_special.Running != _wRunning)
        {
            if (_special.Running != SpecialEffect.None && !_special.FoodComa)
            {
                _hud.Flash(Loc.F("SPECIAL_FIRED", Loc.T(SpecialName(_special.Running))), 2.5);
                _sfx.Play(SfxId.Special);
            }
            _wRunning = _special.Running;
        }
    }
}
