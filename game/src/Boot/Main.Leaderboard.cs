using System;
using System.Collections.Generic;
using System.Linq;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.Core.World;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.Run;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Bestenliste (Plan 5.7): Eintrag am Rundenende und die Seite in der Firmenzentrale. Je Tafel (Solo oder Duo, je Biom)
/// zehn Plätze; links die Tafeln, rechts die Liste der gewählten. Zombiemeister-Runden zählen nicht, weil dort ein
/// Mensch die Wellen schickt.
/// </summary>
public partial class Main
{
    /// <summary>Letztes Ergebnis des Eintrags (für Tests).</summary>
    internal LeaderboardResult? LastLeaderboard { get; private set; }

    private LeaderboardBoard CurrentBoard => new(_seats.IsSolo, NetSession.Biome);

    /// <summary>Lauf eintragen und die Zeile für den Endbildschirm liefern.</summary>
    private string RecordLeaderboard(int points, char rank, bool save)
    {
        if (_zm != null) return "";
        var rep = _combat.Report;
        var entry = new LeaderboardEntry(points, rank, NetSession.Biome, NetSession.Vehicle, (int)rep.Seconds, _director.Delivered,
            _shift.BestChain, _shift.Stars, rep.TotalKills, _director.Final == FinalPhase.Delivered, DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            ShiftRules.Level);
        var board = CurrentBoard;
        var result = LeaderboardStore.Record(board, entry, save);
        LastLeaderboard = result;
        string name = BoardName(board);
        if (result.Place == 0)
            return Loc.F("REPORT_BEST_OUT", name, LocalLeaderboard.Places);
        string line = Loc.F("REPORT_BEST_PLACE", name, result.Place);
        return result.NewBest ? Loc.T("REPORT_NEW_BEST") + " " + line : line;
    }

    private static string BoardName(LeaderboardBoard b) =>
        $"{Loc.T(b.Solo ? "MODE_SOLO" : "MODE_DUO")} · {Loc.T(Biomes.NameKey(b.Biome))}";

    internal static string BoardMenuId(LeaderboardBoard b) => MainMenu.LeaderboardPrefix + b.Id;

    private static LeaderboardBoard? BoardFromMenuId(string id) =>
        id.StartsWith(MainMenu.LeaderboardPrefix) && LeaderboardBoard.TryParse(id[MainMenu.LeaderboardPrefix.Length..], out var b) ? b : null;

    /// <summary>Alle Tafeln, auch leere, damit man sieht, was es zu holen gibt.</summary>
    private static IEnumerable<string> LeaderboardEntries() => LeaderboardBoard.All().Select(BoardMenuId);

    /// <summary>Seite öffnen, Fokus auf der Tafel, die zur aktuellen Wahl (Solo/Duo, Biom) passt.</summary>
    private void OpenLeaderboard() =>
        _menu?.Open(MenuPage.Leaderboard, BoardMenuId(new LeaderboardBoard(s_soloForced || _solo, NetSession.Biome)));

    private string LeaderboardButtonText(LeaderboardBoard b)
    {
        int best = LeaderboardStore.Best(b);
        return best > 0 ? Loc.F("LB_BOARD_BEST", BoardName(b), best.ToString("N0")) : Loc.F("LB_BOARD_EMPTY", BoardName(b));
    }

    /// <summary>Rechte Spalte: die zehn Plätze der Tafel.</summary>
    private static string LeaderboardDetail(LeaderboardBoard b)
    {
        var top = LeaderboardStore.Board.Top(b);
        if (top.Count == 0) return $"{BoardName(b)}\n\n{Loc.T("LB_EMPTY")}";
        var lines = top.Select((e, i) => Loc.F("LB_ROW", i + 1, e.Points.ToString("N0"), e.Rank, Loc.T(Vehicles.NameKey(e.Vehicle)),
            e.Seconds / 60, (e.Seconds % 60).ToString("00"), e.Delivered, e.BestChain, Date(e.UnixTime))
            + (e.FinalDelivered ? " " + Loc.T("LB_FINAL_MARK") : "")
            + (e.Shift > ShiftLevel.Early ? " · " + ShiftName(e.Shift) : ""));
        return $"{BoardName(b)}\n\n{string.Join("\n", lines)}\n\n{Loc.T("LB_LEGEND")}";
    }

    private static string Date(long unix) =>
        unix <= 0 ? "–" : DateTimeOffset.FromUnixTimeSeconds(unix).ToLocalTime().ToString("dd.MM.yy");

    private string LeaderboardHeaderText() =>
        LeaderboardStore.Board.IsEmpty ? Loc.T("LB_HEADER_EMPTY") : Loc.F("LB_HEADER", LeaderboardStore.Board.Filled().Count());
}
