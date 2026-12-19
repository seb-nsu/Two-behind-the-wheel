using Godot;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Combat;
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
        _combat.Resources.LevelUp += _ => _drafts.Add();
        HookShiftEvents();
        HookCustomerBoss();
        _chef.OrderCompleted += _ =>
        {
            // Belohnung (GDD 11.2): Trinkgeld und eine Bonus-Kartenwahl.
            _director.Tips += ChefRadio.TipsPerOrder;
            _drafts.Add();
        };
        _special.Fired += e => { if (e == SpecialEffect.GhostTow) _chef.OnGhostTow(_seats.DriverPeer); };
        // Im Zombiemeister kauft der Meister die Bosse selbst.
        _director.BossDue += n => { if (_zm == null) _combat.SpawnBoss(n, VehicleSnap(0f)); };
        _combat.CratePicked += () => _pendingCrates++;
        _combat.CustomerServed += tips => _director.Tips += tips;
        _combat.SignPassed += tips => _director.Tips += tips;
        _director.StopEntered += _ =>
        {
            // GDD 5.3: Einfahren tauscht sofort die Rollen, mit Dachsprung, ohne Abklingzeit zu verbrauchen.
            // Einstellung „Rollentausch am Stopp: frei“ (Gutachten 18.12.2026, Punkt 12): nur per Tausch-Taste.
            if (!_seats.IsSolo && !Profile.StopSwapOff) _vehicle.RoofJump.ForceSwapJump();
        };
        _director.StopCompleted += stop =>
        {
            // Belohnung je nach Stopp (Gutachten 11.12.2026, Punkt 19): Werkstatt repariert mehr, Großbestellung gibt
            // zwei Kartenwahlen und Trinkgeld. Feiertagsschicht: Reparatur nur halb so viel.
            var reward = _director.Reward;
            _combat.Resources.Refuel();
            _combat.Resources.Repair(ShiftRules.RepairFor(reward));
            _combat.Report.Delivered++;
            _combat.AddSpecialCharge(CombatWorld.SpecialChargePerDelivery);
            _chef.OnDelivered();
            _drafts.Add(ShiftRules.DraftsFor(reward)); // Gratis-Upgrade-Kiste: zusätzliche Kartenwahl
            _bus.RaiseDeliveryCompleted(stop);
        };
        // Final-Sprint (07.12.2026): Solange der Schlusskunde wartet, drängen mehr Gegner nach.
        _director.FinalOpened += () => _combat.Rush = CombatWorld.FinalRush;
        _director.FinalDelivered += t =>
        {
            _shift.DeliverFinal(t);
            _combat.Rush = 1f;
            _chef.OnFinal(true);
        };
        _director.FinalMissed += () =>
        {
            _combat.Rush = 1f;
            _chef.OnFinal(false);
        };
        _director.StopMissed += _ =>
        {
            _combat.Report.Missed++;
            _chef.OnStopMissed();
            _combat.SpawnInspector(VehicleSnap(0f));
        };
    }

    private void TryBeginDraft()
    {
        if (_pendingCrates > 0 && _pool.Count > 0)
        {
            _pendingCrates--;
            var crate = _pool.EvolutionCrateOffer();
            if (crate.Length > 0)
            {
                _crateDraft = true;
                _draft.Begin(crate, _seats.IsSolo);
                _hud.Flash(Loc.T("CRATE_OPEN"), 3.0);
                _swapHeld[0] = _swapHeld[1] = true;
                return;
            }
            _drafts.Add(); // alle Evolutionen schon da: normale Kartenwahl
        }
        // Takt (Gutachten 18.12.2026, Punkt 17): höchstens eine Wahl je DraftPacer.MinGap Sekunden, Gesammeltes zählt doppelt.
        if (!_drafts.Ready || _pool.Count == 0) return;
        var offer = _pool.DrawOffer(_runRng);
        if (offer.Length == 0) return;
        _draftTimes = _drafts.Take();
        _draft.Begin(offer, _seats.IsSolo, _draftTimes);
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
        if (_crateDraft)
        {
            // Evolutions-Kiste: Waffe sofort auf Stufe 5 bzw. das fehlende Passiv-Modul (GDD 7.1).
            _crateDraft = false;
            _pool.TakeToMax(r.CardIndex, _combat.Stats);
        }
        else if (card.Kind == CardKind.Special)
        {
            _pool.Take(r.CardIndex, _combat.Stats);
            _special.Load(r.CardIndex, card.Special);
            _drafts.Refund(_draftTimes - 1); // Sonderkarte zählt nur einmal
        }
        else
        {
            // Doppel-Aufwertung: Karte zweimal nehmen, soweit sie noch Stufen frei hat; der Rest wartet auf die nächste Wahl.
            int n = DraftPacer.Times(card, _pool.TakenCount(r.CardIndex), _draftTimes);
            _drafts.Refund(_draftTimes - n);
            for (int k = 0; k < n; k++) _pool.Take(r.CardIndex, _combat.Stats);
        }
        _draftTimes = 1;
        if (r.Resolution == DraftResolution.TeamSpirit) { _combat.Report.TeamSpirit++; _chef.OnTeamSpirit(); }
        if (r.Resolution == DraftResolution.Captain) { _combat.Report.CaptainDecisions++; _chef.OnCaptainOverride(r.DecidedBy + 1); }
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
            _director.Hof.Horn(p, _seats.IsSolo);
            PressChime();
            var pos = new System.Numerics.Vector2(_vehicle.GlobalPosition.X, _vehicle.GlobalPosition.Z);
            _special.Press(p, _seats.IsSolo, _combat.Stats, _combat, pos);
        }
    }

    /// <summary>F7: eine Minute vorspulen (zum Testen von Lieferstopp und Final-Sprint).</summary>
    private void SkipMinute()
    {
        var pos = new System.Numerics.Vector2(_vehicle.GlobalPosition.X, _vehicle.GlobalPosition.Z);
        _director.SkipAhead(60f, pos, _runRng, _combat.ArenaHalfExtent);
        _hud.Flash(Loc.T("DEBUG_SKIP"), 1.0, MessagePriority.System);
    }

    /// <summary>Anfahrt auf eine offene Zone (Lieferstopp oder Schlusskunde) gilt ab diesem Abstand.</summary>
    private const float ChefHushDistance = 40f;

    /// <summary>Prüfpaket 11.12.2026 (Punkt 21): Funkstille bei Anfahrt, Lieferung und Bosswarnung.</summary>
    private bool ChefShouldHush()
    {
        var pos = new System.Numerics.Vector2(_vehicle.GlobalPosition.X, _vehicle.GlobalPosition.Z);
        if (_director.Phase == StopPhase.Open && System.Numerics.Vector2.Distance(pos, _director.ZonePos) < ChefHushDistance) return true;
        if (_director.Final is FinalPhase.Open or FinalPhase.Boss
            && System.Numerics.Vector2.Distance(pos, _director.FinalPos) < ChefHushDistance) return true;
        foreach (ref readonly var h in _combat.Hazards.Items)
            if (h.Kind == HazardKind.BossWarning) return true;
        return false;
    }

    private void TickChef(float dt, in DriverControls driver)
    {
        var s = new ChefSignals
        {
            RamKills = _combat.Report.KillsBy(DamageSource.Ram),
            Swaps = _combat.Report.Swaps,
            HookThrows = _hookSystem.Throws,
            Braking = driver.Brake > 0.3f,
            Drifting = _vehicle.Model.IsDrifting,
            Reserve = _combat.Resources.IsReserve,
            DriverPeer = _seats.DriverPeer,
            DamageTaken = _combat.Report.DamageTaken,
            Chain = _shift.Chain,
            Stars = _shift.Stars,
            Trophies = _shift.TrophyCount,
            Bosses = _combat.Report.BossesDefeated,
            CustomersLost = _combat.Report.OrdersMissed,
            ChimeServes = _combat.Report.ChimeServes,
            ChimesWasted = _combat.Report.ChimesWasted,
            Honks = _honks,
            Busy = ChefShouldHush(),
        };
        _chef.Tick(dt, _director.Time, s, _runRng, _seats.IsSolo);
    }

    /// <summary>
    /// Funkspruch der Chefin als Text (Platzhalter für die Sprachaufnahmen, Aufgabe 3.15). Der Schlüssel kommt aus
    /// <see cref="ChefRadio.TextKey"/>; {0} ist je nach Spruch der Spieler, das Trinkgeld oder die Kettenlänge.
    /// </summary>
    private string ChefText()
    {
        string key = ChefRadio.TextKey(_chef.Line, _chef.LineSeq, _chef.LineValue, _chef.LineOrder);
        if (key.Length == 0) return "";
        object arg = _chef.Line switch
        {
            ChefLine.OrderDone => ChefRadio.TipsPerOrder,
            ChefLine.ChainMilestone or ChefLine.ChainBroken => _chef.LineValue,
            _ => _chef.LinePeer > 0 ? Loc.F("PLAYER_N", _chef.LinePeer) : "",
        };
        return Loc.F("CHEF_PREFIX", Loc.F(key, arg));
    }

    /// <summary>
    /// Rollenkarte nach dem Tausch (Gutachten 18.12.2026, Punkt 20): wer jetzt fährt und wer schießt, in Spielerfarben,
    /// mit den Tasten der neuen Aufgabe. Online heißt die eigene Zeile „Du fährst jetzt“; Tasten nur für eigene Geräte.
    /// </summary>
    private void AnnounceRoles()
    {
        int localPeer = _mode switch { SessionMode.Host => PeerOne, SessionMode.Guest => PeerTwo, _ => 0 };
        PrototypeHud.RoleLine Line(int peer, bool drives)
        {
            bool own = peer == localPeer;
            string name = own ? Loc.T(drives ? "ROLE_CARD_YOU_DRIVE" : "ROLE_CARD_YOU_SHOOT")
                : Loc.F(drives ? "ROLE_CARD_DRIVES" : "ROLE_CARD_SHOOTS", peer);
            string keys = "";
            if (_mode == SessionMode.Local || own)
            {
                var device = _mode == SessionMode.Local ? _devices[peer - 1] : _devices[0];
                string kind = device.Kind == Controls.InputDeviceKind.Gamepad ? "PAD" : "KB";
                keys = Loc.T($"ROLE_KEYS_{(drives ? "DRIVE" : "SHOOT")}_{kind}");
            }
            return new PrototypeHud.RoleLine(peer, drives, name, keys);
        }
        _hud.ShowRoles(Line(_seats.DriverPeer, true), Line(_seats.GunnerPeer, false));
    }

    private string OrderHudText()
    {
        var hof = _director.Hof;
        if (hof.Active)
        {
            // Rückmeldung 05.12.2026: ohne Hinweis kam man nicht aus dem Hof. Nächste offene Aufgabe mit Tasten.
            // Seit 11.12.2026 mit erster Bestellung (Aufgabe 3 von 4, nur Wagen mit Kunden-Wurf).
            bool order = hof.HasOrder && !hof.Served;
            string key = !hof.Drifted ? "HOF_HINT_DRIFT" : !hof.SwitchHit ? "HOF_HINT_SWITCH"
                : order ? (SoloRelaxed ? "HOF_HINT_ORDER_RELAXED" : _seats.IsSolo ? "HOF_HINT_ORDER_SOLO" : "HOF_HINT_ORDER")
                : !hof.Honked ? "HOF_HINT_HORN" : "HOF_HINT_GO";
            int step = !hof.Drifted ? 1 : !hof.SwitchHit ? 2 : order ? 3 : hof.Tasks;
            string skip = _mode == SessionMode.Guest ? "" : "\n" + Loc.T("HOF_HINT_SKIP");
            return Loc.F(key, step, hof.Tasks) + skip;
        }
        if (_chef.Order == ChefOrder.None) return "";
        int o = (int)_chef.Order;
        string progress = _chef.Order is ChefOrder.NoBrake or ChefOrder.DriftTime
            ? $"{_chef.Progress:0}/{ChefRadio.Goal(_chef.Order):0} s"
            : $"{_chef.Progress:0}/{ChefRadio.Goal(_chef.Order):0}";
        return Loc.F("ORDER_HUD", Loc.T($"ORDER_{o}"), progress, (int)_chef.OrderTimeLeft);
    }

    /// <summary>Endbildschirm mit Statistik für den Playtest (1.19). Gleich auf Host, lokal und Gast.</summary>
    private string EndText()
    {
        var rep = _combat.Report;
        string head = _combat.Resources.IsWrecked ? Loc.T("WRECK") : _director.Final switch
        {
            FinalPhase.Delivered => Loc.F("FINAL_DONE", _director.Delivered),
            FinalPhase.Missed => Loc.F("FINAL_GONE", _director.Delivered),
            _ => Loc.F("RUN_DONE", _director.Delivered),
        };
        int sec = (int)rep.Seconds;
        int at = (int)_director.DeliveredAt;
        string final = _director.Final switch
        {
            FinalPhase.Delivered when _director.CustomerArrivedAt > 0f => Loc.F("REPORT_FINAL", _shift.FinalBonus.ToString("N0"), at / 60, (at % 60).ToString("00"))
                + "\n" + Loc.F("REPORT_CUSTOMER", (int)(_director.DeliveredAt - _director.CustomerArrivedAt)),
            FinalPhase.Delivered => Loc.F("REPORT_FINAL", _shift.FinalBonus.ToString("N0"), at / 60, (at % 60).ToString("00")),
            FinalPhase.None => "",
            _ => Loc.T("REPORT_FINAL_MISSED"),
        };
        if (_combat.Resources.IsWrecked) head += "\n" + WreckText();
        string text = string.Join("\n",
            head,
            final.Length > 0 ? ShiftEndText() + "\n" + final : ShiftEndText(),
            Loc.F("REPORT_KILLS", rep.TotalKills, rep.KillsBy(DamageSource.Ram), rep.KillsBy(DamageSource.SoftServe),
                rep.KillsBy(DamageSource.Wheel), rep.KillsBy(DamageSource.Sprinkle), rep.KillsBy(DamageSource.Explosion) + rep.KillsBy(DamageSource.Hook) + rep.KillsBy(DamageSource.Prop),
                rep.KillsBy(DamageSource.Special)),
            Loc.F("REPORT_RUN", rep.Delivered, rep.Missed, rep.Swaps, (int)rep.DamageTaken, rep.BossesDefeated),
            Loc.F("REPORT_DRAFT", rep.TeamSpirit, rep.CaptainDecisions, rep.Vetos, rep.SpecialsFired),
            Loc.F("REPORT_TIME", sec / 60, (sec % 60).ToString("00"), _combat.Resources.Level) + BuildText(),
            Loc.F("REPORT_CHEF", _chef.OrdersDone, _chef.OrdersDone + _chef.OrdersFailed, _director.Tips),
            Loc.F("REPORT_CUSTOMERS", rep.OrdersServed, rep.OrdersServed + rep.OrdersMissed, rep.WrongOrders),
            Loc.F("REPORT_CHIME", rep.Chimes, rep.ChimeServes),
            _chef.WorstDriver > 0
                ? Loc.F("REPORT_BLAME", _chef.WorstDriver, (int)_chef.DamageWhileDriving[_chef.WorstDriver])
                : Loc.T("REPORT_BLAME_EVEN"));
        return text + DemoEndText();
    }

    /// <summary>Build der Runde für den Endbildschirm (Kartenfamilie mit den meisten Karten, Evolutionen); leer ohne Build.</summary>
    private string BuildText()
    {
        var family = _pool.LeadingFamily();
        int evolutions = _pool.EvolutionsTaken();
        if (family == CardFamily.None && evolutions == 0) return "";
        string name = family == CardFamily.None ? "–" : Loc.T($"FAMILY_{(int)family}");
        return " · " + Loc.F("REPORT_BUILD", name, evolutions);
    }

    /// <summary>
    /// „Daran ist es gescheitert“ plus Build-Vorschlag (Gutachten 11.12.2026, Punkt 20). Aus dem Bericht, der auch beim
    /// Gast ankommt; Karten, die das Duo voll hatte oder die gesperrt sind, schlägt er nicht vor.
    /// </summary>
    private string WreckText()
    {
        var v = WreckAdvice.Analyze(_combat.Report, id =>
        {
            int i = _pool.IndexOf(id);
            return i >= 0 && _pool.IsAvailable(i) && (_pool[i].Kind != CardKind.Special || _pool.TakenCount(i) == 0);
        });
        string cause = Loc.F("WRECK_CAUSE", Loc.T($"WRECK_CAUSE_{(int)v.Cause}"), Mathf.RoundToInt(v.Share * 100f));
        string tip = Loc.T($"WRECK_TIP_{(int)v.Cause}");
        string build = v.CardId.Length > 0 ? "\n" + Loc.F("WRECK_BUILD", Loc.T($"CARD_{v.CardId.ToUpperInvariant()}_NAME")) : "";
        string stops = v.StopsMissed > 0 ? "\n" + Loc.F("WRECK_STOPS", v.StopsMissed) : "";
        return $"{cause}\n{tip}{build}{stops}";
    }

    // ---------- Banner und Töne aus Zustandswechseln (gleich auf Host, lokal und Gast) ----------

    private int _wLevel = 1, _wRound, _wStop, _wDriver = 1, _wSpecialCard = -1, _wStage = 1, _wSecond = -1;
    private StopPhase _wPhase;
    private FinalPhase _wFinal;
    private bool _wOvertime;
    private bool _wSwapped, _wFinished, _wVeto0 = true, _wVeto1 = true, _wDraftActive;
    private SpecialEffect _wRunning;
    private byte _wChefSeq;
    private bool _wBoss;
    private bool _wOverheated, _wReloadWindow, _wHotStreak, _wJammed;
    private int _wServed, _wLost, _wWrong, _wShots, _wRams;
    private IceFlavor _wFlavor = IceFlavor.Strawberry;
    private int _wBossesDefeated, _wArmorHits, _wCling;
    private bool _wSlip;
    private double _armorFlashCooldown;

    private void WatchState()
    {
        var r = _combat.Resources;
        if (r.Level > _wLevel) { _sfx.Play(SfxId.LevelUp); _hud.Flash(Loc.F("LEVEL_UP", r.Level), 1.2); }
        _wLevel = r.Level;

        // Softeis-Hitze: Töne für Überhitzen, grünen Bereich, perfektes Nachladen und Klemmen.
        var c = _combat;
        bool window = c.Overheated && !c.Jammed && c.Heat <= CombatWorld.ReloadWindowHigh && c.Heat >= CombatWorld.ReloadWindowLow;
        if (c.Overheated && !_wOverheated) _sfx.Play(SfxId.Overheat);
        if (window && !_wReloadWindow) _sfx.Play(SfxId.ReloadWindow);
        if (c.HotStreak > 0f && !_wHotStreak) _sfx.Play(SfxId.PerfectReload);
        if (c.Jammed && !_wJammed) _sfx.Play(SfxId.Jam);
        _wOverheated = c.Overheated;
        _wReloadWindow = window;
        _wHotStreak = c.HotStreak > 0f;
        _wJammed = c.Jammed;

        // Bestellungen und Sortenwechsel.
        var rep = c.Report;
        if (rep.OrdersServed > _wServed) { _sfx.Play(SfxId.Delivered); _hud.Flash(Loc.F("ORDER_SERVED", CombatWorld.CustomerTips), 1.5, MessagePriority.Order); }
        if (rep.OrdersMissed > _wLost) { _sfx.Play(SfxId.Missed); _hud.Flash(Loc.T("ORDER_LOST"), 1.5, MessagePriority.Order); }
        if (rep.WrongOrders > _wWrong) _hud.Flash(Loc.T("ORDER_WRONG"), 1.0, MessagePriority.Order);
        if (c.Flavor != _wFlavor) _sfx.Play(SfxId.CardLock);
        _wServed = rep.OrdersServed;
        _wLost = rep.OrdersMissed;
        _wWrong = rep.WrongOrders;
        _wFlavor = c.Flavor;
        // Vergleich auf „ungleich“: Der Gast bekommt nur die unteren 8 Bit der Zähler.
        if ((byte)c.SoftServeShots != (byte)_wShots) _sfx.Play(SfxId.SoftServe);
        if ((byte)c.TotalRamHits != (byte)_wRams) _sfx.Play(SfxId.RamHit);
        _wShots = c.SoftServeShots;
        _wRams = c.TotalRamHits;

        if (_draft.Round != _wRound)
        {
            _wRound = _draft.Round;
            if (_draft.LastCard >= 0 && _draft.LastCard < _pool.Count && _pool[_draft.LastCard].Kind == CardKind.Evolution)
                CelebrateEvolution(_pool[_draft.LastCard]);
            else if (_draft.LastCard >= 0 && _draft.LastCard < _pool.Count)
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
            bool counts = _mode != SessionMode.Guest;
            if (_wVeto0 && !_draft.VetoAvailable(0)) { _hud.Flash(Loc.F("VETO_USED", 1), 1.2); _sfx.Play(SfxId.Veto); if (counts) { _combat.Report.Vetos++; _chef.OnVeto(1); } }
            if (_wVeto1 && !_draft.VetoAvailable(1)) { _hud.Flash(Loc.F("VETO_USED", 2), 1.2); _sfx.Play(SfxId.Veto); if (counts) { _combat.Report.Vetos++; _chef.OnVeto(2); } }
        }
        _wDraftActive = _draft.Active;
        _wVeto0 = _draft.VetoAvailable(0);
        _wVeto1 = _draft.VetoAvailable(1);

        if (_director.Stop != _wStop || _director.Phase != _wPhase)
        {
            switch (_director.Phase)
            {
                case StopPhase.Open:
                    string open = _director.Kind switch
                    {
                        StopKind.DriveThru => "STOP_OPEN_GATES",
                        StopKind.Choice => "STOP_OPEN_CHOICE",
                        _ => "STOP_OPEN",
                    };
                    _hud.Flash(Loc.F(open, _director.Stop), 3.5, MessagePriority.Order);
                    _sfx.Play(SfxId.StopOpen);
                    break;
                case StopPhase.Completed:
                    string done = _director.Reward switch
                    {
                        StopReward.Workshop => "STOP_DONE_WORKSHOP",
                        StopReward.BigOrder => "STOP_DONE_BIG_ORDER",
                        _ => "STOP_DONE",
                    };
                    _hud.Flash(Loc.F(done, (int)(RunDirector.RepairWorkshop * 100f), RunDirector.TipsBigOrder + 10), 3.0, MessagePriority.Order);
                    _sfx.Play(SfxId.Delivered);
                    break;
                case StopPhase.Missed:
                    _hud.Flash(Loc.T("STOP_MISSED"), 3.0, MessagePriority.Order);
                    _sfx.Play(SfxId.Missed);
                    break;
            }
            _wStop = _director.Stop;
            _wPhase = _director.Phase;
        }
        if (_director.SwappedThisStop && !_wSwapped && !_seats.IsSolo) _hud.Flash(Loc.T("STOP_SWAP"), 2.0);
        _wSwapped = _director.SwappedThisStop;
        if (_director.Stage != _wStage && _director.FinalSprint) _hud.Flash(Loc.T("FINAL_START"), 3.0, MessagePriority.Order);
        _wStage = _director.Stage;
        WatchFinal();
        if (_director.Finished && !_wFinished && _mode == SessionMode.Guest)
        {
            _hud.ShowEnd(EndText());
            _sfx.Play(SfxId.MotifVictory);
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
                AnnounceRoles();
            }
        }

        bool boss = _combat.BossAlive;
        // Abschlussbosse stellen sich mit ihrem eigenen Hinweis vor (HudPresenter), die Krabbe mit dem allgemeinen.
        if (boss && !_wBoss) { if (_combat.MainBossIndex() is int bi && bi >= 0 && _combat.Enemies[bi].CrabBoss) _hud.Flash(Loc.T("BOSS_SPAWN"), 4.0, MessagePriority.Danger); _sfx.Play(SfxId.MotifBoss); }
        _wBoss = boss;
        WatchFinalBoss();
        if (_combat.Report.BossesDefeated > _wBossesDefeated)
        {
            _hud.Flash(Loc.T(_combat.Report.BossesDefeated == 1 ? "BOSS_DOWN_CRATE" : "BOSS_DOWN"), 4.0, MessagePriority.Order);
            _sfx.Play(SfxId.Delivered);
        }
        _wBossesDefeated = _combat.Report.BossesDefeated;
        TickFeel(Dt);
        WatchShift();
        WatchShiftEvents();
        TrackDuo(Dt);
        WatchChime(Dt);
        // Klammer-Krake los (Drift, Sprung, Turbo oder Haken) und Quallen-Glibber: kurze Rückmeldung (Host und Gast).
        int cling = _combat.ClingCount;
        if (_wCling > 0 && cling == 0) { _hud.Flash(Loc.T("OCTOPUS_SHAKEN"), 1.0); _sfx.Play(SfxId.Pop); }
        _wCling = cling;
        bool slip = _combat.SlipTimer > 0f;
        if (slip && !_wSlip) _sfx.Play(SfxId.Pop);
        _wSlip = slip;
        _armorFlashCooldown -= Dt;
        if (_combat.Enemies.ArmorHits > _wArmorHits + 4 && _armorFlashCooldown <= 0)
        {
            _hud.Flash(Loc.T("BOSS_ARMOR"), 1.2, MessagePriority.Danger);
            _armorFlashCooldown = 6.0;
            _wArmorHits = _combat.Enemies.ArmorHits;
        }

        if (_chef.LineSeq != _wChefSeq)
        {
            _wChefSeq = _chef.LineSeq;
            string line = ChefText();
            if (line.Length > 0)
            {
                var mood = ChefRadio.Mood(_chef.Line);
                _hud.Radio(line, ChefRadio.LineShowTime, mood);
                _sfx.Play(SfxId.Radio);
                _sfx.ChefVoice(mood, line.Length, ChefRadio.VoiceIds(_chef.Line, _chef.LineSeq, _chef.LineValue, _chef.LineOrder, _chef.LinePeer));
            }
        }
        _hud.SetOrder(OrderHudText());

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
                if (_mode != SessionMode.Guest) _combat.Report.SpecialsFired++;
                _sfx.Play(SfxId.Special);
            }
            _wRunning = _special.Running;
        }
    }

    /// <summary>Banner, Funk und Töne der Schlusslieferung; gleich auf Host, lokal und Gast.</summary>
    private void WatchFinal()
    {
        if (_director.Final != _wFinal)
        {
            switch (_director.Final)
            {
                case FinalPhase.Open:
                    // Final-Sprint inszenieren (Gutachten 11.12.2026, Punkt 31): Fanfare, Kamera-Ruck, großer Pfeil
                    // (DeliveryZoneView) und schnellere Musik (MusicDirector.Tempo).
                    bool boss = _zm == null && CombatWorld.HasCustomerBoss(NetSession.Biome);
                    _hud.Flash(Loc.T(boss ? "FINAL_CALL_BOSS" : "FINAL_CALL"), 4.0, MessagePriority.Danger);
                    _hud.Radio(Loc.F("CHEF_PREFIX", Loc.T("CHEF_FINAL_CALL")), ChefRadio.LineShowTime);
                    _sfx.ChefVoice(ChefMood.Neutral, 80, new[] { ChefRadio.FinalCallVoiceId });
                    _sfx.Play(SfxId.Fanfare);
                    _rig.AddTrauma(0.35f);
                    break;
                case FinalPhase.Delivered:
                    _hud.Flash(Loc.F("FINAL_BONUS_FLASH", _shift.FinalBonus.ToString("N0")), 4.0, MessagePriority.Order);
                    _sfx.Play(SfxId.Delivered);
                    _rig.AddTrauma(0.5f);
                    break;
                case FinalPhase.Missed:
                    _sfx.Play(SfxId.Missed);
                    break;
                case FinalPhase.Boss:
                    AnnounceCustomer();
                    break;
            }
            _wFinal = _director.Final;
        }
        bool overtime = _director.InOvertime;
        if (overtime && !_wOvertime)
        {
            _hud.Flash(Loc.F("OVERTIME", (int)RunDirector.OvertimeLength), 3.5, MessagePriority.Danger);
            _sfx.Play(SfxId.Missed);
        }
        _wOvertime = overtime;
    }

    /// <summary>
    /// Waffen-Evolution groß feiern (Gutachten 11.12.2026, Punkt 20: der Build-Moment fehlt): eigener Jubel, kurzer
    /// Standbild-Ruck, Kamera und ein Banner mit dem, was die Waffe jetzt kann. Gleich auf Host, lokal und Gast.
    /// </summary>
    private void CelebrateEvolution(CardDefinition card)
    {
        _hud.Flash($"{Loc.T("EVOLUTION_BANNER")}\n{Loc.T(card.NameKey)}\n{Loc.T(card.TextKey)}", 4.5);
        _sfx.Play(SfxId.Evolution);
        _rig.AddTrauma(0.6f);
        HitStop(HitStopBig);
        Rumble(0.6f, 0.9f, 0.5f);
        Evolutions++;
    }

    /// <summary>Gefeierte Evolutionen dieser Runde (für Spieltests).</summary>
    internal int Evolutions { get; private set; }
}
