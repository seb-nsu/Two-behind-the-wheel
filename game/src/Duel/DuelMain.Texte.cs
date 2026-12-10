using System.Collections.Generic;
using System.Linq;
using Godot;
using ZweiAmSteuer.Core.Duel;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.Testing;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Duel;

/// <summary>
/// Texte-Check des Duells (<c>--duell-test --texte</c>, Stabilitätsrunde 10.12.2026): nach dem Testduell alle sieben
/// Sprachen mit Auswahl (1:1/2:2, Computer/Mensch, längste Wagennamen), HUD, Pause und Ergebnis, dazu Platzproben
/// für jede Einblendung im Banner und die Wagenzeilen oben links/rechts mit jedem Wagen und jeder Sonderwaffe.
/// </summary>
public partial class DuelMain
{
    private static readonly string[] SweepViews =
    {
        "Auswahl 1:1 Computer", "Auswahl 1:1 Mensch", "Auswahl 1:1 online", "Auswahl 2:2 Computer", "Auswahl 2:2 Mensch",
        "HUD 1:1", "HUD 2:2", "Pause", "Ergebnis",
    };

    private bool _texte;
    private ModeTextSweep? _sweep;
    private string _sweepSummary = "";

    private void StartTextSweep(string summary)
    {
        _sweepSummary = summary;
        _sweep = new ModeTextSweep(_hud, SweepViews, ShowSweepView, SweepProbes, SweepExtra);
    }

    /// <summary>Aus <c>_PhysicsProcess</c>: einen Schritt weiter, am Ende Ergebnis ausgeben und beenden.</summary>
    private void SweepFrame()
    {
        var sweep = _sweep!;
        sweep.Frame();
        if (!sweep.Done) return;
        _sweep = null;
        string texte = $"Texte {Loc.Locales.Length} Sprachen × {SweepViews.Length} Ansichten, {sweep.Probes} Platzproben";
        if (sweep.Errors.Count == 0) GD.Print($"DUELL-TEST OK: {_sweepSummary}, {texte}");
        else
        {
            foreach (var e in sweep.Errors) GD.PrintErr("  " + e);
            GD.PrintErr($"DUELL-TEST FEHLER: {sweep.Errors.Count} Textstellen, z. B. {sweep.Errors[0]} ({_sweepSummary})");
        }
        GetTree().Quit(sweep.Errors.Count == 0 ? 0 : 1);
    }

    private static VehicleKind LongestCarName() => Vehicles.All.OrderByDescending(k => Loc.T(Vehicles.NameKey(k)).Length).First();

    private void ShowSweepView(string view)
    {
        _banner.Text = "";
        if (view.StartsWith("Auswahl"))
        {
            _screen = Screen.Select;
            _paused = false;
            s_format = view.Contains("2:2") ? DuelFormat.TwoVsTwo : DuelFormat.OneVsOne;
            s_vsComputer = view.EndsWith("Computer");
            s_online = view.EndsWith("online");
            s_carA = s_carB = LongestCarName();
            RefreshSelect();
            return;
        }
        if (view == "Ergebnis") { _paused = false; ShowResults(); return; }
        _screen = Screen.Duel;
        _paused = view == "Pause";
        ShowScreen(_paused ? Loc.T("DUEL_PAUSE") : null);
        _help.Text = Loc.T(view == "HUD 2:2" ? "DUEL_HELP_2V2" : "DUEL_HELP_1V1");
    }

    /// <summary>Team-Zeilen oben links/rechts dürfen nicht in die Punkte in der Mitte wachsen.</summary>
    private IEnumerable<string> SweepExtra()
    {
        foreach (var l in new[] { _teamA, _teamB })
            if (l.IsVisibleInTree() && l.Size.X > 321f)
                yield return $"{l.Name}: Wagenzeile {l.Size.X:0} px breit statt höchstens 320 („{l.Text.Replace('\n', ' ')}“)";
    }

    private void SweepProbes(ModeTextSweep s)
    {
        // Längster Teamname mit Computer-Zusatz, wie TeamTag ihn baut.
        string team = $"{Loc.T("DUEL_TEAM_B")} ({Loc.T("DUEL_OPP_COMPUTER")})";
        string car = Loc.T(Vehicles.NameKey(LongestCarName()));
        foreach (var key in new[] { "DUEL_GO", "DUEL_ZONE_OPEN", "DUEL_ZONE_BLOCKED", "DUEL_FINAL_MINUTE", "DUEL_TIME_UP" })
            s.Line(key, Loc.T(key), 960, 30);
        foreach (var key in new[] { "DUEL_SERVED", "DUEL_SLIP", "DUEL_STOLEN", "DUEL_DELIVERED", "DUEL_WRECKED", "DUEL_SPECIAL_FIRED", "DUEL_SPECIAL_HIT" })
            s.Line(key, Loc.F(key, team), 960, 30);
        s.Line("DUEL_LURED", Loc.F("DUEL_LURED", 88, team), 960, 30);
        // Wagenzeilen (13 pt, 320 px) mit jedem Wagen, jeder Sorte und jeder Sonderwaffe.
        foreach (var k in Vehicles.All)
        {
            s.Line("HUD " + k, Loc.T(Vehicles.NameKey(k)), 320, 13);
            s.Line("HUD_" + SpecialId(Vehicles.Special(k)), Loc.F("HUD_" + SpecialId(Vehicles.Special(k)), Loc.T("DUEL_SPECIAL_READY")), 320, 13);
        }
        s.Line("HUD Team", team, 320, 13);
        s.Line("DUEL_HUD_CAR", Loc.F("DUEL_HUD_CAR", 999, 100, Loc.T("FLAVOR_PISTACHIO")), 320, 13);
        s.Line("DUEL_HUD_TOOLS", Loc.F("DUEL_HUD_TOOLS", 88, 88, 88), 320, 13);
        // Ergebnis mit längsten Namen: 880 px, 15 pt, bis zum unteren Rand.
        var sb = new System.Text.StringBuilder();
        sb.Append(Loc.F("DUEL_RESULT_WRECK", team)).Append("\n\n");
        for (int t = 0; t < 2; t++)
            sb.Append(team).Append(" · ").Append(car).Append('\n').Append(Loc.F("DUEL_RESULT_LINE", 1888, 188, 88, 8, 888, 8, 88, 88)).Append("\n\n");
        sb.Append(Loc.T("DUEL_RESULT_KEYS"));
        s.Fit("Ergebnis", sb.ToString(), 880, 15, 540 - 50);
        // Warten auf den Mitspieler (Host): Status mit langer Steam-Zeile.
        s.Fit("DUEL_ONLINE_CANCEL", Loc.F("NET_WAITING", "Steam · Lobby 109775241234567890 · Freunde eingeladen") + "\n\n" + Loc.T("DUEL_ONLINE_CANCEL"), 880, 15, 540 - 50);
    }
}
