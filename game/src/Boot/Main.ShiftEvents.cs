using System.Linq;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Run;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Schichtereignisse (Gutachten 18.12.2026, Punkt 27): Funk der Chefin zu Beginn, Zeile über den Tagesaufträgen,
/// Ergebnis am Ende, Briefing und Endbildschirm. Gleich auf Host, lokal und Gast (liest nur das, was der Snapshot trägt).
/// </summary>
public partial class Main
{
    private ShiftEvent _wEvent;
    private byte _wEventEndSeq;
    private int _eventsWon, _eventsEnded;

    /// <summary>Ereignisse dieser Runde (Gast rechnet den Plan selbst aus dem gemeinsamen Seed, wie der Host).</summary>
    internal ShiftEventPlan EventPlan => ShiftEventPlan.For(ShiftRules.Level, _combat.Seed, !_combat.IsDrivingSchool);

    internal int EventsWon => _eventsWon;
    internal int EventsEnded => _eventsEnded;

    internal static string EventName(ShiftEvent e) => Loc.T("EVENT_" + (int)e);

    internal static string EventDescription(ShiftEvent e) => e switch
    {
        ShiftEvent.Vip => Loc.F("EVENT_DESC_2", CombatWorld.VipCourses, CombatWorld.VipBonusTips),
        ShiftEvent.RushHour => Loc.F("EVENT_DESC_3", (int)CombatWorld.RushSeconds, CombatWorld.RushBonusTips),
        _ => Loc.T("EVENT_DESC_" + (int)e),
    };

    /// <summary>Funk beim Start, Ergebnis beim Ende (alle Rollen).</summary>
    private void WatchShiftEvents()
    {
        var active = _combat.ActiveEvent;
        if (active != _wEvent && active != ShiftEvent.None)
        {
            _hud.Radio(Loc.T("EVENT_START_" + (int)active), 5.0, active == ShiftEvent.Vip ? ChefMood.Pleased : ChefMood.Angry);
            _sfx.Play(SfxId.Radio);
            _rig.AddTrauma(0.15f);
        }
        _wEvent = active;
        if (_combat.EventEndSeq != _wEventEndSeq)
        {
            _wEventEndSeq = _combat.EventEndSeq;
            _eventsEnded++;
            bool ok = _combat.LastEventSucceeded;
            if (ok) _eventsWon++;
            var e = _combat.LastEndedEvent;
            string text = e switch
            {
                ShiftEvent.Vip => ok ? Loc.F("EVENT_END_OK_2", CombatWorld.VipBonusTips) : Loc.T("EVENT_END_FAIL_2"),
                ShiftEvent.RushHour => ok ? Loc.F("EVENT_END_OK_3", _combat.RushServed) : Loc.T("EVENT_END_FAIL_3"),
                _ => Loc.T((ok ? "EVENT_END_OK_" : "EVENT_END_FAIL_") + (int)e),
            };
            _hud.Flash(text, 3.0);
            _sfx.Play(ok ? SfxId.TeamSpirit : SfxId.Missed);
        }
    }

    /// <summary>Zeile über den Tagesaufträgen, solange ein Ereignis läuft.</summary>
    private string EventHudLine()
    {
        var e = _combat.ActiveEvent;
        if (e == ShiftEvent.None) return "";
        int left = (int)System.MathF.Ceiling(_combat.EventTimeLeft);
        if (e == ShiftEvent.Vip)
        {
            int courses = 0;
            foreach (ref readonly var c in _combat.Customers.Items) if (c.Vip && c.State == CustomerState.Waiting) courses = c.Courses;
            return courses > 0 ? Loc.F("HUD_EVENT_VIP", courses, left) : Loc.F("HUD_EVENT", EventName(e), left);
        }
        return Loc.F("HUD_EVENT", EventName(e), left);
    }

    /// <summary>Briefing: welche Ereignisse diese Runde bringt (leer in der Frühschicht).</summary>
    private string EventBriefingText()
    {
        var plan = EventPlan;
        if (plan.Count == 0) return "";
        var lines = new System.Collections.Generic.List<string> { "", Loc.T("BRIEF_EVENTS") };
        foreach (var p in plan.Items) lines.Add($"• {EventName(p.Event)} ({(int)(p.StartAt / 60f)}:{(int)p.StartAt % 60:00}): {EventDescription(p.Event)}");
        return "\n" + string.Join("\n", lines);
    }

    /// <summary>Menü „Schicht“: wie viele Ereignisse die gewählte Stufe bringt.</summary>
    private static string EventMenuLine(ShiftRules rules) => rules.EventCount > 0 ? Loc.F("SHIFT_EVENTS", rules.EventCount) : "";

    /// <summary>Endbildschirm: wie viele Ereignisse gut ausgingen.</summary>
    private string EventReportText() => _eventsEnded > 0 ? "\n" + Loc.F("REPORT_EVENTS", _eventsWon, _eventsEnded) : "";

    /// <summary>Alle Ereignisse (für den Codex-Text der Schicht).</summary>
    internal static System.Collections.Generic.IEnumerable<ShiftEvent> AllEvents =>
        System.Enum.GetValues<ShiftEvent>().Where(e => e != ShiftEvent.None);
}
