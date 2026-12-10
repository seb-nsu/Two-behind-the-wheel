using System.Linq;
using Godot;
using ZweiAmSteuer.Core.Race;
using ZweiAmSteuer.Testing;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Race;

/// <summary>
/// Texte-Check des Rennens (<c>--renn-test --texte</c>, Stabilitätsrunde 10.12.2026): nach dem Testrennen alle sieben
/// Sprachen mit Wagenwahl, HUD, Pause und Ergebnis, dazu Platzproben für die Wagenwahl jeder Strecke mit jedem Wagen
/// (Solo und zu zweit), jede Einblendung im Banner, jede Sonderkarte im Kartenfeld und die Zeilen unten links.
/// </summary>
public partial class RaceMain
{
    private static readonly string[] SweepViews = { "Auswahl", "HUD", "Pause", "Ergebnis" };

    private bool _texte;
    private ModeTextSweep? _sweep;
    private string _sweepSummary = "";

    private void StartTextSweep(string summary)
    {
        _sweepSummary = summary;
        _sweep = new ModeTextSweep(_hud, SweepViews, ShowSweepView, SweepProbes, _hud.LayoutIssues);
    }

    /// <summary>Aus <c>_PhysicsProcess</c>: einen Schritt weiter, am Ende Ergebnis ausgeben und beenden.</summary>
    private void SweepFrame()
    {
        var sweep = _sweep!;
        sweep.Frame();
        if (!sweep.Done) return;
        _sweep = null;
        string texte = $"Texte {Loc.Locales.Length} Sprachen × {SweepViews.Length} Ansichten, {sweep.Probes} Platzproben";
        if (sweep.Errors.Count == 0) GD.Print($"RENN-TEST OK: {_sweepSummary}, {texte}");
        else
        {
            foreach (var e in sweep.Errors) GD.PrintErr("  " + e);
            GD.PrintErr($"RENN-TEST FEHLER: {sweep.Errors.Count} Textstellen, z. B. {sweep.Errors[0]} ({_sweepSummary})");
        }
        GetTree().Quit(sweep.Errors.Count == 0 ? 0 : 1);
    }

    private void ShowSweepView(string view)
    {
        switch (view)
        {
            case "Auswahl":
                // Ohne ClearWorld: das HUD danach braucht das fertige Rennen noch.
                _screen = Screen.Select;
                _paused = false;
                _hud.ShowScreen(SelectText());
                break;
            case "Ergebnis":
                _paused = false;
                ShowResults();
                break;
            default:
                _screen = Screen.Race;
                _paused = view == "Pause";
                _hud.ShowScreen(_paused ? Loc.T("RACE_PAUSE") : null);
                _hud.SetHelp(HelpText());
                break;
        }
    }

    private void SweepProbes(ModeTextSweep s)
    {
        string longest = RaceVehicles.All.Select(v => Loc.T(v.NameKey)).OrderByDescending(n => n.Length).First();
        // Wagenwahl (RaceHud._screen: 880 × 500, 14 pt) für jede Strecke und jeden Wagen, allein und zu zweit.
        var (track, vehicle, solo) = (s_track, s_vehicle, _solo);
        foreach (var t in RaceTracks.Playable)
            foreach (var v in RaceVehicles.All)
                foreach (bool so in new[] { true, false })
                {
                    (s_track, s_vehicle, _solo) = (t, v.Id, so);
                    s.Fit($"Wagenwahl {t}/{v.Id}{(so ? " solo" : " zu zweit")}", SelectText(), 880, 14, 500);
                }
        (s_track, s_vehicle, _solo) = (track, vehicle, solo);

        // Banner (900 × 120, 30 pt, bricht um).
        void Banner(string key, string text) => s.Fit(key, text, 900, 30, 120);
        foreach (var key in new[] { "RACE_GO", "RACE_START_BOOST", "RACE_STALLED", "RACE_BLOCKED", "RACE_FINAL_LAP", "RACE_SPECIAL_READY", "DRIFT_TURBO" })
            Banner(key, Loc.T(key));
        Banner("RACE_TICKET_FOR", Loc.F("RACE_TICKET_FOR", longest));
        Banner("RACE_YOU_HIT", Loc.F("RACE_YOU_HIT", longest));
        Banner("RACE_LAP", Loc.F("RACE_LAP", 3, 3));
        Banner("RACE_FINISHED", Loc.F("RACE_FINISHED", 6));
        foreach (var h in System.Enum.GetValues<RaceHit>()) Banner("RACE_HIT_" + h, Loc.T("RACE_HIT_" + h.ToString().ToUpperInvariant()));
        foreach (var t in RaceTracks.Playable)
            foreach (var sc in RaceTracks.Create(t).Shortcuts) Banner("RACE_SHORTCUT_" + sc.Key, Loc.T("RACE_SHORTCUT_" + sc.Key));

        // Kartenfeld oben rechts (118 × 60, 14 pt), Zeilen unten links bis zur Minikarte (14 … 790 px, 12 pt).
        s.Fit("RACE_ITEM_EMPTY", Loc.T("RACE_ITEM_EMPTY"), 118, 14, 60);
        foreach (var item in System.Enum.GetValues<RaceItem>().Where(i => i != RaceItem.None))
            s.Fit(ItemRoulette.NameKey(item), Loc.T(ItemRoulette.NameKey(item)) + (item == RaceItem.Espresso ? " ×3" : ""), 118, 14, 60);
        foreach (var v in RaceVehicles.All)
        {
            s.Line(v.SpecialKey, Loc.T(v.SpecialKey) + "  " + Loc.T("RACE_SPECIAL_READY"), 770, 12);
            s.Line(v.PerkKey, Loc.T(v.PerkKey) + "  ✓", 770, 12);
            s.Fit(v.PerkKey + "_FULL", Loc.T(v.PerkKey + "_FULL"), 900, 30, 120);
        }
        // Hilfezeile (250 … 780 px, 10 pt): höchstens zwei Zeilen bis zum unteren Rand.
        s.Fit("RACE_HELP_SOLO", Loc.T("RACE_HELP_SOLO"), 530, 10, 36);
        s.Fit("RACE_HELP_DUO", Loc.T("RACE_HELP_DUO"), 530, 10, 36);
    }
}
