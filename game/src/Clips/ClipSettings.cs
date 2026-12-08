using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Core.Streaming;

namespace ZweiAmSteuer.Clips;

/// <summary>
/// Einstellungen für Replay und Streamer-Modus (Plan 5.8), gespeichert wie die Lautstärken in
/// <c>user://einstellungen.cfg</c> (Abschnitt „clips“). Tests speichern nicht (<see cref="Audio.AudioSettings.Persist"/>).
/// </summary>
public static class ClipSettings
{
    private const string File = "user://einstellungen.cfg";
    private static bool s_loaded;

    /// <summary>Replay-Puffer läuft (Standard an). Aus spart etwas Rechenzeit und 30 MB Speicher.</summary>
    public static bool ReplayEnabled { get; private set; } = true;

    /// <summary>Streamer-Modus: keine IP-Adressen und Steam-Namen im Bild, Textdateien für OBS (Standard aus).</summary>
    public static bool StreamerMode { get; private set; }

    /// <summary>Namen, die im Streamer-Modus verschwinden (Steam-Freunde aus Einladungen und Verbindungen).</summary>
    public static readonly HashSet<string> PrivateNames = new();

    public static void Load()
    {
        if (s_loaded) return;
        s_loaded = true;
        var cfg = new ConfigFile();
        if (cfg.Load(File) != Error.Ok) return;
        ReplayEnabled = (bool)cfg.GetValue("clips", "replay", ReplayEnabled);
        StreamerMode = (bool)cfg.GetValue("clips", "streamer", StreamerMode);
    }

    public static void ToggleReplay() { ReplayEnabled = !ReplayEnabled; Save(); }

    public static void ToggleStreamer() { StreamerMode = !StreamerMode; Save(); }

    /// <summary>Nur für Tests: Zustand setzen, ohne zu speichern.</summary>
    internal static void SetForTest(bool replay, bool streamer) { ReplayEnabled = replay; StreamerMode = streamer; }

    /// <summary>Text fürs Bild: im Streamer-Modus ohne Adressen und private Namen, sonst unverändert.</summary>
    public static string Clean(string text) =>
        StreamerMode ? StreamerPrivacy.Redact(text, PrivateNames) : text;

    private static void Save()
    {
        if (!Audio.AudioSettings.Persist) return;
        var cfg = new ConfigFile();
        cfg.Load(File);
        cfg.SetValue("clips", "replay", ReplayEnabled);
        cfg.SetValue("clips", "streamer", StreamerMode);
        cfg.Save(File);
    }
}
