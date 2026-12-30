using System.Linq;
using ZweiAmSteuer.Core.Release;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.Run;
using ZweiAmSteuer.UI;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Schwierigkeitsstufen „Schichten“ (Plan 7.3, GDD 11.4, 10.12.2026): Auswahl unter „Schicht fahren“, Regeln auf den
/// Kampf legen, Nachtschicht darstellen, Schichtzulage und Freischalten beim Buchen der Runde. Online gilt die Schicht
/// des Hosts (Welcome). Zombiemeister-Runden laufen immer als Frühschicht, Rennen und Duell kennen keine Schichten.
/// </summary>
public partial class Main
{
    // Statisch: Die Wahl aus dem Profil wird nur beim ersten Run übernommen, danach gilt NetSession.Shift.
    private static bool s_shiftLoaded;
    private NightShade? _night;

    /// <summary>Regeln der laufenden Runde.</summary>
    internal ShiftRules ShiftRules => new(_zm != null || BuildInfo.Variant == BuildVariant.Demo ? ShiftLevel.Early : NetSession.Shift);

    /// <summary>Nach dem Aufbau von Kampf, Profil und Zombiemeister: Schicht bestimmen und anwenden.</summary>
    private void InitShiftLevel()
    {
        if (_mode == SessionMode.Local && _script == null && !NetSession.ShiftForcedByArgs)
        {
            if (!s_shiftLoaded) NetSession.Shift = Profile.ChosenShift;
            // Nach einer Online-Runde mit der Schicht des Hosts nicht über der eigenen höchsten offenen bleiben.
            if (NetSession.Shift > Profile.MaxShiftUnlocked) NetSession.Shift = Profile.MaxShiftUnlocked;
        }
        s_shiftLoaded = true;
        ApplyShiftLevel();
    }

    /// <summary>Regeln auf den Kampf (Host und lokal) und Nacht ein- oder ausschalten (alle).</summary>
    private void ApplyShiftLevel()
    {
        var rules = ShiftRules;
        if (_mode != SessionMode.Guest) rules.Apply(_combat);
        _miniMap.EnemyRange = rules.Dark ? NightShade.MapEnemyRange : 0f;
        if (rules.Dark && _night == null)
        {
            NightShade.ApplyNightLight(this);
            _night = new NightShade { Name = "Nachtschicht" };
            AddChild(_night);
            _night.Target = _vehicle;
            _night.Aim = _aimMarker;
            _night.Drops = _combat.Drops;
        }
        else if (!rules.Dark && _night != null)
        {
            _night.QueueFree();
            _night = null;
            NightShade.RestoreDayLight(this, NetSession.Biome);
        }
    }

    /// <summary>Menü: nächste offene Schicht im Kreis. Wirkt sofort auf den wartenden Run (kein Neuaufbau nötig).</summary>
    private void ChooseNextShift()
    {
        var next = Profile.NextShift(NetSession.Shift);
        if (next == NetSession.Shift) { _sfx.Play(SfxId.Missed); return; }
        NetSession.Shift = next;
        Profile.ChosenShift = next;
        if (_script == null) ProfileStore.Save(Profile);
        ApplyShiftLevel();
        _sfx.Play(SfxId.CardLock);
    }

    internal static string ShiftName(ShiftLevel l) => Loc.T("SHIFT_" + (int)l);

    /// <summary>Regel, die diese Stufe neu dazubringt (Frühschicht: keine).</summary>
    internal static string ShiftRuleText(ShiftLevel l) => l switch
    {
        ShiftLevel.Late => Loc.F("SHIFT_RULE_1", Percent(ShiftRules.LateEnemyFactor - 1f)),
        ShiftLevel.Night => Loc.T("SHIFT_RULE_2"),
        ShiftLevel.Double => Loc.F("SHIFT_RULE_3", Percent(ShiftRules.DoubleEnemyHpFactor - 1f)),
        ShiftLevel.Weekend => Loc.F("SHIFT_RULE_4", (int)(Core.Combat.CustomerField.Patience * ShiftRules.WeekendPatienceFactor + 0.5f),
            (int)Core.Combat.CustomerField.Patience),
        ShiftLevel.Holiday => Loc.F("SHIFT_RULE_5", Percent(ShiftRules.HolidayDamageFactor - 1f)),
        _ => Loc.T("SHIFT_RULE_0"),
    };

    private static int Percent(float f) => (int)(f * 100f + 0.5f);

    /// <summary>Eintrag „Schicht“ im Menü: Name, Stufe, höchste offene.</summary>
    private string ShiftMenuText()
    {
        var l = NetSession.Shift;
        string text = Loc.F("MENU_SHIFT", ShiftName(l), (int)l, (int)Profile.MaxShiftUnlocked);
        return l > ShiftLevel.Early ? text + " · " + Loc.F("SHIFT_TIP_BONUS", new ShiftRules(l).TipBonusPercent) : text;
    }

    /// <summary>Rechte Spalte zum Eintrag „Schicht“: alle Regeln der gewählten Stufe und wie die nächste öffnet.</summary>
    private string ShiftDetail()
    {
        var rules = new ShiftRules(NetSession.Shift);
        var lines = new System.Collections.Generic.List<string> { ShiftName(rules.Level) };
        if (rules.Level == ShiftLevel.Early) lines.Add(ShiftRuleText(ShiftLevel.Early));
        else
        {
            lines.Add(Loc.F("SHIFT_TIP_BONUS", rules.TipBonusPercent));
            lines.Add("");
            lines.AddRange(rules.ActiveRules().Select(r => $"• {ShiftName(r)}: {ShiftRuleText(r)}"));
            lines.Add("");
            lines.Add(EventMenuLine(rules));
            lines.Add(Loc.List(AllEvents.Select(EventName).ToList()));
        }
        lines.Add("");
        var max = Profile.MaxShiftUnlocked;
        lines.Add(max >= ShiftRules.Max
            ? Loc.T("SHIFT_ALL_OPEN")
            : Loc.F("SHIFT_NEXT_OPENS", ShiftName(max + 1), ShiftName(max)));
        if (NetSession.Transport != null || _mode != SessionMode.Local) lines.Add(Loc.T("SHIFT_ONLINE"));
        return string.Join("\n", lines);
    }

    /// <summary>Briefing: welche Schicht mit welchen Regeln gilt (leer in der Frühschicht).</summary>
    private string ShiftBriefingText()
    {
        var rules = ShiftRules;
        if (rules.Level == ShiftLevel.Early) return "";
        return "\n\n" + Loc.F("BRIEF_SHIFT", ShiftName(rules.Level), rules.TipBonusPercent) + "\n"
            + string.Join("\n", rules.ActiveRules().Select(r => "• " + ShiftRuleText(r))) + EventBriefingText();
    }

    /// <summary>Beim Verlassen des Hofs bzw. Start in der Arena einmal ansagen, welche Schicht läuft.</summary>
    private void AnnounceShift()
    {
        var rules = ShiftRules;
        if (rules.Level == ShiftLevel.Early) return;
        _hud.Flash(Loc.F("SHIFT_START", ShiftName(rules.Level), ShiftRuleText(rules.Level)), 3.5, MessagePriority.Order);
    }

    /// <summary>Trinkgeld der Runde mit Schichtzulage (fürs Profil).</summary>
    private int TipsWithShiftBonus() => ShiftRules.TipsWithBonus(_director.Tips);

    /// <summary>Zusatz für den Endbildschirm: Zulage und neu geöffnete Schicht.</summary>
    private string ShiftReportText(MetaProfile p)
    {
        var rules = ShiftRules;
        string text = rules.Level > ShiftLevel.Early ? " " + Loc.F("REPORT_SHIFT_BONUS", ShiftName(rules.Level), rules.TipBonusPercent) : "";
        if (p.ShiftUnlockedByLastRun) text += "\n" + Loc.F("REPORT_SHIFT_UNLOCKED", ShiftName(p.MaxShiftUnlocked));
        if (p.VehicleGiftedByLastRun) text += "\n" + Loc.T("REPORT_VEHICLE_GIFT");
        return text + EventReportText();
    }
}
