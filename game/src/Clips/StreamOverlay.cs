using System.Collections.Generic;
using Godot;

namespace ZweiAmSteuer.Clips;

/// <summary>
/// Textdateien für OBS (Streamer-Modus, Plan 5.8): Zeit, Abschnitt, Kette und Punkte der laufenden Schicht, je eine
/// Datei in <c>user://stream/</c>. In OBS eine Quelle „Text (GDI+)“ mit „Aus Datei lesen“ anlegen. Kein Konto, keine
/// Verbindung nach außen. Geschrieben wird höchstens einmal je Sekunde und nur, was sich geändert hat.
/// </summary>
public static class StreamOverlay
{
    public const string Dir = "user://stream";
    private static readonly Dictionary<string, string> s_values = new();
    private static readonly Dictionary<string, string> s_written = new();

    /// <summary>Wert merken (billig, darf jedes Bild aufgerufen werden). Geschrieben wird in <see cref="Flush"/>.</summary>
    public static void Set(string name, string text)
    {
        if (!ClipSettings.StreamerMode) return;
        s_values[name] = text;
    }

    /// <summary>Geänderte Werte in die Dateien schreiben. Gibt die Zahl geschriebener Dateien zurück.</summary>
    public static int Flush()
    {
        if (!ClipSettings.StreamerMode || s_values.Count == 0) return 0;
        DirAccess.MakeDirRecursiveAbsolute(Dir);
        int n = 0;
        foreach (var (name, text) in s_values)
        {
            if (s_written.TryGetValue(name, out var old) && old == text) continue;
            using var f = FileAccess.Open($"{Dir}/{name}.txt", FileAccess.ModeFlags.Write);
            if (f == null) continue;
            f.StoreString(text);
            s_written[name] = text;
            n++;
        }
        return n;
    }

    /// <summary>Ordner als Pfad im Dateisystem (für den Hinweis in den Einstellungen).</summary>
    public static string GlobalDir => ProjectSettings.GlobalizePath(Dir);
}
