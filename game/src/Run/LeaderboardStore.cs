using System.Linq;
using Godot;
using ZweiAmSteuer.Core.Run;

namespace ZweiAmSteuer.Run;

/// <summary>
/// Lokale Bestenliste (Plan 5.7) in <c>user://bestenliste.txt</c>. Die Logik steht enginefrei in
/// <see cref="LocalLeaderboard"/>; hier nur Laden, Speichern und die Übernahme der alten Liste. Ein Steam-Leaderboard
/// hängt sich später über <see cref="LocalLeaderboard.Backends"/> an (siehe docs/BESTENLISTE.md), ohne dass sich
/// Endbildschirm oder Menü ändern.
/// </summary>
public static class LeaderboardStore
{
    private const string Path = "user://bestenliste.txt";
    /// <summary>Alte Liste bis 07.12.2026: nur Punkte, fünf je Solo und Duo.</summary>
    private const string LegacyPath = "user://bestenliste.cfg";
    private static LocalLeaderboard? s_board;

    /// <summary>Die Liste dieses Spielstarts (einmal geladen, danach im Speicher).</summary>
    public static LocalLeaderboard Board => s_board ??= Load();

    private static LocalLeaderboard Load()
    {
        if (FileAccess.FileExists(Path)) return LocalLeaderboard.Parse(FileAccess.GetFileAsString(Path));
        var lb = new LocalLeaderboard();
        var cfg = new ConfigFile();
        if (cfg.Load(LegacyPath) != Error.Ok) return lb;
        foreach (bool solo in new[] { true, false })
            lb.ImportLegacy(solo, (int[])cfg.GetValue(solo ? "solo" : "duo", "punkte", System.Array.Empty<int>()));
        return lb;
    }

    /// <summary>Lauf eintragen; <paramref name="save"/> = false für Testläufe (zählen nur im Speicher, nicht in der Datei).</summary>
    public static LeaderboardResult Record(LeaderboardBoard board, LeaderboardEntry entry, bool save)
    {
        save &= Boot.BuildInfo.SavesProgress; // Friend's Pass (Plan 4.1): kein eigener Fortschritt
        var lb = save ? Board : LocalLeaderboard.Parse(Board.Serialize());
        var result = lb.Submit(board, entry);
        if (save) Write(lb);
        return result;
    }

    private static void Write(LocalLeaderboard lb)
    {
        using var f = FileAccess.Open(Path, FileAccess.ModeFlags.Write);
        f?.StoreString(lb.Serialize());
    }

    /// <summary>Bestwert einer Tafel oder 0.</summary>
    public static int Best(LeaderboardBoard board) => Board.Top(board).FirstOrDefault()?.Points ?? 0;
}
