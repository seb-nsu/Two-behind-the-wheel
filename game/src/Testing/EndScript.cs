using System.Linq;
using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Controls;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Stats;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Endbildschirm-Test (Bot-Test 05.12.2026): <c>--ende-test</c> spult wie der Fenster-Bot mit F7 bis zum Rundenende,
/// <c>--ende-test --ende-wrack</c> zerlegt den Wagen im Final-Sprint, <c>--ende-test --ende-kunde</c> stellt den Wagen
/// zum Schlusskunden und liefert aus (Final-Sprint, 07.12.2026). Danach kommen weitere F7-Drücke und Banner.
/// Ohne Variante fährt niemand zum Kunden: Die Runde endet nach der Nachspielzeit mit „Kunde ist weg“.
/// Erwartet: Der Endtext steht auch Sekunden später noch, die Simulation steht, die Physik läuft weiter.
/// </summary>
internal sealed class EndScript : RunScript
{
    private const uint SkipFrom = 30, SkipEvery = 10, Skips = 17, Settle = 300;
    private readonly bool _wreck;
    private readonly bool _deliver;
    private uint _endTick;
    private float _timeAtEnd;
    private int _f7Sent;

    public EndScript(Main main, bool wreck, bool deliver = false) : base(main)
    {
        _wreck = wreck;
        _deliver = deliver && !wreck;
    }

    public override bool Fill(uint t, PlayerInputPacket[] packets)
    {
        // Niemand fährt, wie im Bot-Lauf.
        packets[0] = new PlayerInputPacket { Tick = t };
        packets[1] = new PlayerInputPacket { Tick = t };
        return true;
    }

    private void PressF7()
    {
        var down = new InputEventKey { PhysicalKeycode = Key.F7, Pressed = true };
        Main._UnhandledInput(down);
        _f7Sent++;
    }

    public override void Check(uint t)
    {
        var m = Main;
        // Variante Feierabend: unverwundbar, damit die Runde über die Zeit endet und nicht vorher als Wrack.
        if (t == 1) m.Combat.GodMode = !_wreck;
        // F7 wie im Bot: 16 Minuten vorspulen, auch noch nach Rundenende.
        if (t >= SkipFrom && (t - SkipFrom) % SkipEvery == 0 && _f7Sent < Skips)
        {
            // Variante Wrack: im Final-Sprint vor dem Rundenende auf HP 0.
            if (_wreck && m.Director.FinalSprint && !m.Combat.Resources.IsWrecked)
                m.Combat.Resources.TakeDamage(m.Combat.Resources.MaxHp * 10f);
            PressF7();
        }
        // Variante Kunde: sobald der Kunde ruft, steht der Wagen in seiner Zone (niemand fährt, also festhalten).
        if (_deliver && m.Director.Final == FinalPhase.Open)
            m.Vehicle.Teleport(new Vector3(m.Director.FinalPos.X, 0.3f, m.Director.FinalPos.Y), 0f, 0f);
        if (_endTick == 0 && m.EndAnnounced)
        {
            _endTick = t;
            _timeAtEnd = m.Director.Time;
        }
        // Nach dem Ende: Banner aus anderen Quellen (wie Level, Bestellung, F7) dürfen den Endtext nicht ersetzen.
        if (_endTick != 0 && t == _endTick + 5) m.Hud.Flash("Störbanner", 1.0);

        uint limit = SkipFrom + SkipEvery * Skips + Settle + 60;
        bool done = _endTick != 0 && _f7Sent >= Skips && t >= _endTick + Settle && t >= SkipFrom + SkipEvery * Skips + Settle;
        if (!done && t < limit) return;

        string head = _wreck ? Loc.T("WRECK") : Loc.F(_deliver ? "FINAL_DONE" : "FINAL_GONE", m.Director.Delivered);
        string banner = m.Hud.BannerText;
        bool finalOk = _wreck || (_deliver
            ? m.Director.Final == FinalPhase.Delivered && m.Shift.FinalBonus > 0 && banner.Contains(m.Shift.FinalBonus.ToString("N0"))
            : m.Director.Final == FinalPhase.Missed && m.Director.Time >= RunDirector.RunLength + RunDirector.OvertimeLength);
        bool endedOk = _endTick != 0 && finalOk && (_wreck ? m.Combat.Resources.IsWrecked : m.Director.Finished);
        bool bannerOk = banner.StartsWith(head) && banner == m.EndTextForTest();
        bool frozenOk = _endTick != 0 && m.Director.Time == _timeAtEnd; // Simulation steht nach dem Ende (gewollt)
        bool aliveOk = t > _endTick + 200; // Physik-Takt läuft weiter, kein Hänger
        // Bestenliste (Plan 5.7): Runde mit Punkten bekommt einen Platz auf der Tafel ihres Bioms, ohne Platzhalter im Text.
        var lb = m.LastLeaderboard;
        bool boardOk = lb is { } r && r.Board.Biome == ZweiAmSteuer.Net.NetSession.Biome && (r.Place > 0 || m.Shift.FinalPoints(m.Director.Delivered) <= 0)
                       && !banner.Contains("REPORT_BEST") && !banner.Contains('{');
        bool ok = endedOk && bannerOk && frozenOk && aliveOk && boardOk;
        string report = $"variante={(_wreck ? "wrack" : _deliver ? "kunde" : "feierabend")} ende={endedOk} schluss={m.Director.Final}/{m.Shift.FinalBonus} endtext={bannerOk} sim-steht={frozenOk} takt={aliveOk} bestenliste={(lb is { } b ? $"{b.Board.Id}/{b.Place}" : "keine")} " +
                        $"f7={_f7Sent} hp={m.Combat.Resources.Hp:0} zeit={m.Director.Time:0} banner=\"{banner.Split('\n')[0]}\"";
        if (ok) GD.Print($"ENDE-TEST OK: {t} Ticks. {report}");
        else GD.PrintErr($"ENDE-TEST FEHLER: {report}");
        m.GetTree().Quit(ok ? 0 : 1);
    }
}
