using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Race;

namespace ZweiAmSteuer.Race;

/// <summary>Bestzeiten des Rennmodus in <c>user://rennzeiten.txt</c>; Regeln und Format in <see cref="RaceRecords"/>.</summary>
public static class RaceRecordStore
{
    private const string Path = "user://rennzeiten.txt";
    private static RaceRecords? s_records;

    /// <summary>Bestzeiten dieses Spielstarts (einmal geladen, danach im Speicher).</summary>
    public static RaceRecords Records =>
        s_records ??= FileAccess.FileExists(Path) ? RaceRecords.Parse(FileAccess.GetFileAsString(Path)) : new RaceRecords();

    /// <summary>Speichern; Friend's Pass und Demo behalten keinen eigenen Fortschritt.</summary>
    public static void Save()
    {
        if (!BuildInfo.SavesProgress) return;
        using var f = FileAccess.Open(Path, FileAccess.ModeFlags.Write);
        f?.StoreString(Records.Serialize());
    }
}
