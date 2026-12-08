using System;
using System.Collections.Generic;

namespace ZweiAmSteuer.Core.Clips;

/// <summary>Bildformat eines Clips.</summary>
public enum ClipShape
{
    /// <summary>16:9 wie im Spiel, für YouTube und Discord.</summary>
    Landscape,
    /// <summary>9:16 (1080 × 1920) für TikTok, Shorts und Reels; der Ausschnitt folgt dem Wagen.</summary>
    Portrait,
}

/// <summary>Dateinamen und FFmpeg-Aufruf für den Clip-Export (enginefrei, damit testbar).</summary>
public static class ClipExport
{
    /// <summary>Bildrate der Clips. 30 reicht für Social Media und hält den Puffer klein.</summary>
    public const int Fps = 30;

    /// <summary>Länge des Puffers in Sekunden (GDD 13).</summary>
    public const double Seconds = 15.0;

    /// <summary>Zielgröße der MP4-Datei.</summary>
    public static (int Width, int Height) TargetSize(ClipShape shape) =>
        shape == ClipShape.Portrait ? (1080, 1920) : (1920, 1080);

    /// <summary>Dateiname ohne Endung, z. B. „zwei-am-steuer_2026-12-08_19-04-33_hoch“.</summary>
    public static string BaseName(DateTime time, ClipShape shape) =>
        $"zwei-am-steuer_{time:yyyy-MM-dd_HH-mm-ss}_{(shape == ClipShape.Portrait ? "hoch" : "quer")}";

    /// <summary>
    /// Argumente für FFmpeg: AVI (Motion-JPEG, PCM) nach MP4 (H.264, AAC), hochskaliert mit harten Pixeln, damit der
    /// Retro-Look scharf bleibt. yuv420p und faststart, weil TikTok und Browser sonst zicken.
    /// </summary>
    public static IReadOnlyList<string> FfmpegArgs(string input, string output, ClipShape shape, bool hasAudio)
    {
        var (w, h) = TargetSize(shape);
        var args = new List<string>
        {
            "-y", "-hide_banner", "-loglevel", "error",
            "-i", input,
            "-vf", $"scale={w}:{h}:flags=neighbor",
            "-c:v", "libx264", "-preset", "veryfast", "-crf", "20", "-pix_fmt", "yuv420p",
        };
        if (hasAudio) args.AddRange(new[] { "-c:a", "aac", "-b:a", "160k" });
        else args.Add("-an");
        args.AddRange(new[] { "-movflags", "+faststart", output });
        return args;
    }
}
