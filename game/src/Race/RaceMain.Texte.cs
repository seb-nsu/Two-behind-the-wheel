using System.Collections.Generic;
using System.Linq;
using Godot;
using ZweiAmSteuer.Core.Race;
using ZweiAmSteuer.Testing;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Race;

/// <summary>
/// Texte-Check des Rennens (<c>--renn-test --texte</c>, Stabilitätsrunde 10.12.2026): nach dem Testrennen alle sieben
/// Sprachen mit Auswahl, HUD (ganz und geteilt), Pause und Ergebnis, dazu Platzproben für jeden Wert der Auswahl, jeden
/// Wagen- und Streckentext, jede Einblendung im Banner, jede Sonderkarte und die Balken unten links.
/// </summary>
public partial class RaceMain
{
    private static readonly string[] SweepViews = { "Auswahl", "AuswahlOnline", "HUD", "HUDgeteilt", "Pause", "PauseOnline", "Ergebnis", "Pokal" };

    private bool _texte;
    private ModeTextSweep? _sweep;
    private string _sweepSummary = "";

    private void StartTextSweep(string summary)
    {
        _sweepSummary = summary;
        _sweep = new ModeTextSweep(this, SweepViews, ShowSweepView, SweepProbes, SweepLayout);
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

    /// <summary>Halbe Anzeige für den geteilten Bildschirm, nur für den Check.</summary>
    private RaceHud? _sweepHalf;

    private IEnumerable<string> SweepLayout() =>
        _select.LayoutIssues().Concat(_results.LayoutIssues()).Concat(_views[0].Hud.LayoutIssues()).Concat(_sweepHalf?.LayoutIssues() ?? System.Array.Empty<string>());

    private void ShowSweepView(string view)
    {
        if (_sweepHalf == null)
        {
            _sweepHalf = new RaceHud(480f, shots: true) { Name = "HalbesHud", HelpAlways = true };
            _front.AddChild(_sweepHalf);
            _sweepHalf.InitMap(_sim!);
        }
        _paused = false;
        // Ohne ClearWorld: das HUD danach braucht das fertige Rennen noch.
        _screen = Screen.Race;
        var hud = _views[0].Hud;
        hud.HelpAlways = true;
        switch (view)
        {
            case "Auswahl" or "AuswahlOnline":
                _screen = Screen.Select;
                ShowScreen(_select);
                _select.Notice(view == "Auswahl" ? null : Loc.F("NET_WAITING", "LAN 24690") + "\n" + Loc.T("RACE_ONLINE_CANCEL"));
                _select.Refresh(new RaceChoice(true, view == "Auswahl" ? RaceParty.TwoCars : RaceParty.OnlineTwoCars, RaceTrackId.Promenade, RaceVehicleId.FireEngine, RaceVehicleId.Mower, RaceRow.CarB, 2));
                break;
            case "Ergebnis" or "Pokal":
                var cup = GrandPrix.StartingAt(RaceTrackId.Promenade, Cars);
                do cup.Add(_sim!.Order.Select(r => r.Index).ToArray()); while (view == "Pokal" && !cup.Finished);
                ShowScreen(_results);
                _results.Show(_sim!, new[] { 0 }, Enumerable.Range(0, Cars).Select(i => i == 0 ? Loc.T("RACE_TAG_YOU_TWO") : i == 1 ? Loc.T("RACE_TAG_PARTNER") : "").ToArray(), cup, new RaceOutcome(20, 1234, true, true), false);
                break;
            case "Pause": SetPause(true); break;
            case "PauseOnline":
                SetPause(true);
                _pauseText.Text = Loc.T("RACE_PAUSE_ONLINE");
                break;
            default:
                ShowScreen(null);
                hud.SetHelp(Loc.T("RACE_HELP_DUO"));
                hud.Visible = view == "HUD";
                hud.Update(_sim!, _sim!.Racers[0], 0);
                break;
        }
        _sweepHalf.Visible = view == "HUDgeteilt";
        _sweepHalf.SetHelp(Loc.T("RACE_HELP_SOLO"));
        _sweepHalf.Update(_sim!, _sim!.Racers[3], 0);
    }

    private void SweepProbes(ModeTextSweep s)
    {
        string longest = RaceVehicles.All.Select(v => Loc.T(v.NameKey)).OrderByDescending(n => n.Length).First();
        // Auswahl: jeder Wert jeder Zeile, jeder Wagen- und Streckentext in seiner Tafel.
        foreach (var party in System.Enum.GetValues<RaceParty>())
        {
            var c = new RaceChoice(true, party, RaceTrackId.Promenade, RaceVehicleId.IceCream, RaceVehicleId.Mower, RaceRow.Party, 2);
            foreach (var row in System.Enum.GetValues<RaceRow>()) s.Line($"Auswahl {row}/{party}", "‹  " + RaceSelect.ValueText(row, c) + "  ›", RaceSelect.ValueWidth, 14);
            s.Fit($"Besetzung {party}", RaceSelect.PartyText(c), RaceSelect.InfoWidth, 11, 46);
        }
        s.Fit("RACE_NEEDS_DEVICE", Loc.T("RACE_NEEDS_DEVICE"), RaceSelect.InfoWidth, 11, 46);
        foreach (var t in RaceTracks.Playable)
        {
            s.Line(RaceTracks.NameKey(t), Loc.T(RaceTracks.NameKey(t)), RaceSelect.TrackTextWidth, 15);
            s.Line("Wert " + RaceTracks.NameKey(t), "‹  " + Loc.T(RaceTracks.NameKey(t)) + "  ›", RaceSelect.ValueWidth, 14);
            s.Fit(RaceTracks.NameKey(t) + "_TEXT", Loc.T(RaceTracks.NameKey(t) + "_TEXT"), RaceSelect.TrackTextWidth, 11, RaceSelect.TrackTextHeight);
        }
        foreach (var v in RaceVehicles.All)
        {
            s.Line("Wert " + v.NameKey, "‹  " + Loc.T(v.NameKey) + "  ›", RaceSelect.ValueWidth, 14);
            s.Fit("Wagentext " + v.Key, RaceSelect.CarText(v), RaceSelect.InfoWidth, 12, RaceSelect.InfoHeight);
            s.Line("Zeiten " + v.Key, Loc.F("RACE_RECORD_RACE", "2:34.56", Loc.T(v.NameKey)), RaceSelect.TrackTextWidth * 2, 12);
        }

        // Banner (440 × 84 im geteilten Bild, 22 pt, bricht um).
        void Banner(string key, string text) => s.Fit(key, text, 440, 22, 98);
        foreach (var key in new[] { "RACE_GO", "RACE_START_BOOST", "RACE_STALLED", "RACE_BLOCKED", "RACE_FINAL_LAP", "RACE_WRONG_WAY", "RACE_TRAP_SHOT", "RACE_BRIDGE_OPENING", "DRIFT_TURBO" })
            Banner(key, Loc.T(key));
        Banner("RACE_TICKET_FOR", Loc.F("RACE_TICKET_FOR", longest));
        Banner("RACE_YOU_HIT", Loc.F("RACE_YOU_HIT", longest));
        Banner("RACE_LAP", Loc.F("RACE_LAP", 3, 3));
        Banner("RACE_FINISHED", Loc.F("RACE_FINISHED", 6));
        foreach (var h in System.Enum.GetValues<RaceHit>()) Banner("RACE_HIT_" + h, Loc.T("RACE_HIT_" + h.ToString().ToUpperInvariant()));
        foreach (var t in RaceTracks.Playable)
            foreach (var sc in RaceTracks.Create(t).Shortcuts) Banner("RACE_SHORTCUT_" + sc.Key, Loc.T("RACE_SHORTCUT_" + sc.Key));

        // Kartenfeld oben rechts (10 pt, zwei Zeilen unter dem Symbol), Namen in den Balken unten links (10 pt).
        s.Fit("RACE_ITEM_EMPTY", Loc.T("RACE_ITEM_EMPTY"), RaceHud.ItemWidth - 8, 10, 80);
        foreach (var item in System.Enum.GetValues<RaceItem>().Where(i => i != RaceItem.None))
            s.Fit(ItemRoulette.NameKey(item), Loc.T(ItemRoulette.NameKey(item)) + (item == RaceItem.Espresso ? " ×3" : ""), RaceHud.ItemWidth - 8, 10, 34);
        foreach (var v in RaceVehicles.All)
        {
            s.Line(v.SpecialKey, Loc.T(v.SpecialKey), RaceHud.BarWidth - 8, 10);
            s.Line(v.PerkKey, Loc.T(v.PerkKey), RaceHud.BarWidth - 8, 10);
            Banner(v.SpecialKey, Loc.T(v.SpecialKey) + " " + Loc.T("RACE_SPECIAL_READY"));
            Banner(v.PerkKey + "_FULL", Loc.T(v.PerkKey + "_FULL"));
        }
        foreach (var help in new[] { "SOLO", "DUO", "DRIVER", "GUNNER" })
            s.Fit("RACE_HELP_" + help, Loc.T("RACE_HELP_" + help), 596, 11, 38);
        s.Fit("RACE_HELP_SOLO halb", Loc.T("RACE_HELP_SOLO"), 440, 11, 58);
    }
}
