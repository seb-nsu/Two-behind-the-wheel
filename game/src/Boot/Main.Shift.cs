using Godot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.Run;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Richtung A „Lieferdienst mit Ketten“ (entschieden 06.12.2026): Trinkgeld-Kette, Tagesaufträge der Chefin,
/// Rang und Bestenliste. Rechnen auf Host/lokal (<see cref="TickShift"/>), Anzeige auf allen (<see cref="WatchShift"/>).
/// </summary>
public partial class Main
{
    private ShiftScore _shift = null!;
    private int _driftTurbos;
    private int _shiftTipsBooked;
    private byte _wGoalSeq;
    private int _wChain;
    private byte _wTrophySeq;
    private bool _goalsAnnounced;
    private string _bestLine = "";
    private bool _bestRecorded;

    internal ShiftScore Shift => _shift;

    private void InitShift()
    {
        _shift = new ShiftScore();
        _shift.PickGoals(new DeterministicRandom(NetSession.Seed ^ 0xA11CEu));
        _bus.DriftEnded += t => { if (t >= _vehicle.Model.Tuning.DriftChargeTime) _driftTurbos++; };
    }

    private void HookShiftEvents() => _shift.GoalCompleted += _ => _director.Tips += ShiftScore.TipsPerStar;

    private ShiftSignals ShiftSignalsNow() => new()
    {
        Served = _combat.Report.OrdersServed,
        RamKills = _combat.Report.KillsBy(DamageSource.Ram),
        DriftTurbos = _driftTurbos,
        Delivered = _combat.Report.Delivered,
        HookThrows = _hookSystem.Throws,
        Bosses = _combat.Report.BossesDefeated,
        DamageTaken = _combat.Report.DamageTaken,
        ChimeServes = _combat.Report.ChimeServes,
    };

    private void TickShift(float dt)
    {
        _shift.MeltFactor = _combat.ChainMeltFactor;
        _shift.Tick(dt, ShiftSignalsNow());
        // Extra-Trinkgeld der Kunden, die während einer Kette bedient wurden.
        if (_shift.BonusTips > _shiftTipsBooked)
        {
            _director.Tips += _shift.BonusTips - _shiftTipsBooked;
            _shiftTipsBooked = _shift.BonusTips;
        }
    }

    /// <summary>Anzeige, Banner und Töne der Kette; gleich auf Host, lokal und Gast.</summary>
    private void WatchShift()
    {
        if (!_goalsAnnounced && !_director.Hof.Active && _shift.Goals[0] != DailyGoal.None)
        {
            _goalsAnnounced = true;
            // Lesbarkeit 11.12.2026: Die Aufträge stehen nur rechts in der Liste, der Funk nennt sie nicht noch einmal.
            _hud.Radio(Loc.T("CHEF_GOALS"), 5.0);
            _sfx.Play(SfxId.Radio);
            _sfx.ChefVoice(ChefMood.Neutral, 80, new[] { ChefRadio.GoalsVoiceId });
        }
        if (_shift.GoalSeq != _wGoalSeq)
        {
            _hud.Flash(Loc.F("GOAL_DONE_FLASH", GoalName(_shift.LastGoalDone), ShiftScore.TipsPerStar), 3.0);
            _sfx.Play(SfxId.TeamSpirit);
            _rig.AddTrauma(0.25f);
            _wGoalSeq = _shift.GoalSeq;
        }
        if (_shift.TrophySeq != _wTrophySeq)
        {
            // Der Wagen als Unikat (07.12.2026): neue Trophäe am Wagen, mit Banner und Ton.
            _hud.Flash(Loc.F("TROPHY_FLASH", TrophyName(_shift.LastTrophy)), 3.0);
            _sfx.Play(SfxId.LevelUp);
            _rig.AddTrauma(0.2f);
            _wTrophySeq = _shift.TrophySeq;
        }
        var res = _combat.Resources;
        _vehicle.Dressing.Show(_shift.Trophies, _shift.Stars, res.MaxHp > 0f ? res.Hp / res.MaxHp : 1f, _vehicle.Model.Velocity.Length(), Dt);
        int chain = _shift.Chain;
        if (chain == 0 && _wChain >= 5)
        {
            _hud.Flash(Loc.F("CHAIN_BROKEN", _wChain), 1.8);
            _sfx.Play(SfxId.Missed);
        }
        else if (chain / 10 > _wChain / 10)
        {
            _hud.Flash(Loc.F("CHAIN_MILESTONE", chain / 10 * 10), 1.2);
            _sfx.Play(SfxId.PerfectReload);
        }
        _wChain = chain;
        float cool = _shift.CoolingMax > 0f ? _shift.Cooling / _shift.CoolingMax : 0f;
        string eventLine = EventHudLine(), goals = GoalsText();
        _hud.SetChain(chain, _shift.Multiplier, cool, _shift.Score, eventLine.Length == 0 ? goals : goals.Length == 0 ? eventLine : eventLine + "\n\n" + goals);
    }

    private static string TrophyName(TruckTrophy t) => Loc.T($"TROPHY_{(int)t}");

    /// <summary>Zeile für den Endbildschirm: was diesmal am Wagen hängt.</summary>
    private string TrophyEndText()
    {
        var names = new System.Collections.Generic.List<string>();
        foreach (var t in ShiftScore.AllTrophies)
            if ((_shift.Trophies & t) != 0) names.Add(TrophyName(t));
        return names.Count == 0 ? Loc.T("REPORT_TROPHIES_NONE") : Loc.F("REPORT_TROPHIES", Loc.List(names));
    }

    private string GoalName(DailyGoal g) => Loc.F($"GOAL_{(int)g}", ShiftScore.Target(g));

    private string GoalsText()
    {
        if (_shift.Goals[0] == DailyGoal.None) return "";
        var s = ShiftSignalsNow();
        var sb = new System.Text.StringBuilder(Loc.T("HUD_GOALS_HEAD"));
        for (int k = 0; k < ShiftScore.GoalCount; k++)
        {
            var g = _shift.Goals[k];
            int target = ShiftScore.Target(g);
            int now = System.Math.Min(_shift.Progress(g, s), target);
            sb.Append('\n').Append(_shift.GoalDone[k] ? "[x] " : "[ ] ").Append(GoalName(g));
            if (!_shift.GoalDone[k] && target > 1) sb.Append($" ({now}/{target})");
        }
        return sb.ToString();
    }

    /// <summary>Zeilen für den Endbildschirm: Rang, Punkte, Sterne, beste Kette, Bestenliste.</summary>
    private string ShiftEndText()
    {
        int points = _shift.FinalPoints(_director.Delivered);
        char rank = ShiftScore.Rank(points);
        if (!_bestRecorded)
        {
            _bestRecorded = true;
            // Testläufe schreiben nicht in die echte Bestenliste.
            _bestLine = RecordLeaderboard(points, rank, save: _script == null);
        }
        return Loc.F("REPORT_SHIFT", rank, points.ToString("N0"), _shift.Stars, _shift.BestChain) + "\n" + TrophyEndText() + "\n" + _bestLine
               + "\n" + BookProfile(points, rank);
    }
}
