using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.Core.Run;

/// <summary>
/// Ein Eintrag der Bestenliste (Plan 5.7, GDD 11.2.1 und 12). Punkte sind der Wert, nach dem sortiert wird; der Rest
/// beschreibt den Lauf. <see cref="ToDetails"/> passt in die Zusatzwerte eines Steam-Leaderboards (bis 64 int).
/// </summary>
public sealed record LeaderboardEntry(
    int Points,
    char Rank,
    BiomeId Biome,
    VehicleKind Vehicle,
    int Seconds,
    int Delivered,
    int BestChain,
    int Stars,
    int Kills,
    bool FinalDelivered,
    long UnixTime,
    ShiftLevel Shift = ShiftLevel.Early)
{
    /// <summary>Version des Details-Formats, steht als erster Wert im Array.</summary>
    public const int DetailsVersion = 1;

    /// <summary>Zusatzwerte für ein Online-Leaderboard (Steam: <c>UploadLeaderboardScore</c>, Parameter details).</summary>
    public int[] ToDetails() => new[]
    {
        DetailsVersion, Rank, (int)Biome, (int)Vehicle, Seconds, Delivered, BestChain, Stars, Kills, FinalDelivered ? 1 : 0,
        (int)(UnixTime & 0xFFFFFFFF), (int)(UnixTime >> 32), (int)Shift,
    };

    /// <summary>Gegenstück zu <see cref="ToDetails"/>; null, wenn die Werte nicht passen.</summary>
    public static LeaderboardEntry? FromDetails(int points, IReadOnlyList<int> d)
    {
        if (d.Count < 12 || d[0] != DetailsVersion) return null;
        long time = (uint)d[10] | ((long)d[11] << 32);
        // Schicht (Plan 7.3) steht seit 10.12.2026 als 13. Wert dahinter; ältere Einträge sind Frühschicht.
        var shift = d.Count > 12 ? ShiftRules.Clamp(d[12]) : ShiftLevel.Early;
        return new LeaderboardEntry(points, (char)d[1], (BiomeId)d[2], (VehicleKind)d[3], d[4], d[5], d[6], d[7], d[8], d[9] != 0, time, shift);
    }
}

/// <summary>Eine Tafel der Bestenliste: Solo oder Duo, je Biom. Biome sind verschieden schwer, deshalb getrennt.</summary>
public readonly record struct LeaderboardBoard(bool Solo, BiomeId Biome)
{
    /// <summary>Name der Tafel, auch als Name des späteren Steam-Leaderboards gedacht (z. B. „solo_beach“).</summary>
    public string Id => (Solo ? "solo_" : "duo_") + Biome.ToString().ToLowerInvariant();

    public static bool TryParse(string id, out LeaderboardBoard board)
    {
        board = default;
        int cut = id.IndexOf('_');
        if (cut < 0) return false;
        string mode = id[..cut];
        if (mode != "solo" && mode != "duo") return false;
        foreach (var b in Enum.GetValues<BiomeId>())
        {
            if (!string.Equals(b.ToString(), id[(cut + 1)..], StringComparison.OrdinalIgnoreCase)) continue;
            board = new LeaderboardBoard(mode == "solo", b);
            return true;
        }
        return false;
    }

    /// <summary>Alle Tafeln in Anzeige-Reihenfolge: erst Solo, dann Duo, je Biom.</summary>
    public static IEnumerable<LeaderboardBoard> All()
    {
        foreach (bool solo in new[] { true, false })
            foreach (var b in Biomes.Playable) yield return new LeaderboardBoard(solo, b);
    }
}

/// <summary>Ergebnis eines Eintrags: Platz (1-basiert, 0 = nicht unter den besten) und ob es ein neuer Rekord ist.</summary>
public readonly record struct LeaderboardResult(LeaderboardBoard Board, int Place, bool NewBest);

/// <summary>
/// Anschluss an eine Online-Bestenliste. Heute gibt es nur die lokale Liste; Steam (Plan 5.7, Leaderboards in
/// Steamworks anlegen) kommt als weitere Umsetzung dazu, ohne dass sich Spiel oder lokale Liste ändern.
/// </summary>
public interface ILeaderboardBackend
{
    /// <summary>Bereit (z. B. Steam läuft und die Tafel ist gefunden).</summary>
    bool Available { get; }

    /// <summary>Lauf hochladen. Darf asynchron arbeiten und Fehler still schlucken; die lokale Liste bleibt maßgeblich.</summary>
    void Submit(LeaderboardBoard board, LeaderboardEntry entry);
}

/// <summary>
/// Lokale Bestenliste (Plan 5.7): zehn Plätze je Tafel, Speicherformat als Text, enginefrei. Das Spiel liest und
/// schreibt die Datei (<c>user://bestenliste.txt</c>) und reicht Einträge zusätzlich an <see cref="Backends"/> weiter.
/// </summary>
public sealed class LocalLeaderboard
{
    public const int Places = 10;
    private const string Header = "bestenliste v1";
    private readonly Dictionary<LeaderboardBoard, List<LeaderboardEntry>> _boards = new();

    /// <summary>Online-Anschlüsse (später Steam). Bekommen jeden Eintrag, auch wenn er lokal nicht unter die zehn kommt.</summary>
    public List<ILeaderboardBackend> Backends { get; } = new();

    public IReadOnlyList<LeaderboardEntry> Top(LeaderboardBoard board) =>
        _boards.TryGetValue(board, out var list) ? list : Array.Empty<LeaderboardEntry>();

    public bool IsEmpty => _boards.Values.All(l => l.Count == 0);

    /// <summary>Tafeln mit mindestens einem Eintrag, in Anzeige-Reihenfolge.</summary>
    public IEnumerable<LeaderboardBoard> Filled() => LeaderboardBoard.All().Where(b => Top(b).Count > 0);

    /// <summary>Lauf eintragen. Runden ohne Punkte zählen nicht.</summary>
    public LeaderboardResult Submit(LeaderboardBoard board, LeaderboardEntry entry)
    {
        if (entry.Points <= 0) return new LeaderboardResult(board, 0, false);
        foreach (var b in Backends)
            if (b.Available) b.Submit(board, entry);
        var list = Insert(board, entry);
        int place = list.IndexOf(entry) + 1;
        return new LeaderboardResult(board, place, place == 1);
    }

    private List<LeaderboardEntry> Insert(LeaderboardBoard board, LeaderboardEntry entry)
    {
        if (!_boards.TryGetValue(board, out var list)) _boards[board] = list = new List<LeaderboardEntry>();
        // Bei Punktgleichstand bleibt der ältere Lauf vorn.
        int at = list.FindIndex(e => e.Points < entry.Points);
        list.Insert(at < 0 ? list.Count : at, entry);
        if (list.Count > Places) list.RemoveRange(Places, list.Count - Places);
        return list;
    }

    /// <summary>
    /// Alte Liste (bis 07.12.2026, <c>bestenliste.cfg</c>: nur Punkte, nicht nach Biom getrennt) übernehmen.
    /// Die Einträge landen beim Strand, dem einzigen Biom, das es damals sicher gab.
    /// </summary>
    public void ImportLegacy(bool solo, IEnumerable<int> points)
    {
        var board = new LeaderboardBoard(solo, BiomeId.Beach);
        foreach (int p in points.Where(p => p > 0))
            Insert(board, new LeaderboardEntry(p, ShiftScore.Rank(p), BiomeId.Beach, VehicleKind.IceCreamTruck, 0, 0, 0, 0, 0, false, 0));
    }

    // ---------- Speicherformat ----------
    // Kopfzeile, dann je Eintrag eine Zeile: Tafel;Punkte;Rang;Wagen;Sekunden;Lieferungen;Kette;Sterne;Kills;Schluss;Zeit;Schicht
    // (Schicht seit 10.12.2026; Zeilen ohne sie gelten als Frühschicht.)

    public string Serialize()
    {
        var sb = new StringBuilder(Header).Append('\n');
        foreach (var board in LeaderboardBoard.All())
            foreach (var e in Top(board))
                sb.Append(string.Join(";", board.Id, I(e.Points), e.Rank.ToString(), I((int)e.Vehicle), I(e.Seconds), I(e.Delivered),
                    I(e.BestChain), I(e.Stars), I(e.Kills), e.FinalDelivered ? "1" : "0", e.UnixTime.ToString(CultureInfo.InvariantCulture), I((int)e.Shift))).Append('\n');
        return sb.ToString();
    }

    /// <summary>Liest das Format von <see cref="Serialize"/>. Kaputte Zeilen werden übersprungen, nicht das Ganze verworfen.</summary>
    public static LocalLeaderboard Parse(string? text)
    {
        var lb = new LocalLeaderboard();
        if (string.IsNullOrWhiteSpace(text)) return lb;
        var lines = text.Replace("\r", "").Split('\n', StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length == 0 || lines[0].Trim() != Header) return lb;
        foreach (string line in lines.Skip(1))
        {
            var f = line.Split(';');
            if (f.Length < 11 || !LeaderboardBoard.TryParse(f[0], out var board)) continue;
            if (!TryInts(f, out var n) || f[2].Length != 1 || !long.TryParse(f[10], NumberStyles.Integer, CultureInfo.InvariantCulture, out long time)) continue;
            if (!Enum.IsDefined(typeof(VehicleKind), (byte)n[3])) continue;
            var shift = f.Length > 11 && int.TryParse(f[11], NumberStyles.Integer, CultureInfo.InvariantCulture, out int sh) ? ShiftRules.Clamp(sh) : ShiftLevel.Early;
            lb.Insert(board, new LeaderboardEntry(n[1], f[2][0], board.Biome, (VehicleKind)n[3], n[4], n[5], n[6], n[7], n[8], n[9] != 0, time, shift));
        }
        return lb;
    }

    private static bool TryInts(string[] f, out int[] n)
    {
        n = new int[10];
        for (int k = 1; k < 10; k++)
        {
            if (k == 2) continue;
            if (!int.TryParse(f[k], NumberStyles.Integer, CultureInfo.InvariantCulture, out n[k])) return false;
        }
        return true;
    }

    private static string I(int v) => v.ToString(CultureInfo.InvariantCulture);
}
