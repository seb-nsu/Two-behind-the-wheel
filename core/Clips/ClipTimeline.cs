using System;
using System.Collections.Generic;

namespace ZweiAmSteuer.Core.Clips;

/// <summary>
/// Zeitachse des Clips: Die Aufnahme liefert Bilder in unregelmäßigen Abständen (Ruckler, schwankende Bildrate), das
/// Video braucht eine feste Rate. Dazu kommt der Bildausschnitt fürs Hochformat, der dem Wagen ruhig folgt.
/// </summary>
public static class ClipTimeline
{
    /// <summary>
    /// Für jedes Ausgabebild mit fester Rate das zuletzt aufgenommene Bild davor (Index in <paramref name="times"/>).
    /// Lücken füllen Wiederholungen, zu dichte Bilder fallen weg. Die Länge ergibt sich aus erstem bis letztem Bild.
    /// </summary>
    public static int[] Resample(IReadOnlyList<double> times, int fps)
    {
        if (fps <= 0) throw new ArgumentOutOfRangeException(nameof(fps));
        if (times.Count == 0) return Array.Empty<int>();
        double t0 = times[0];
        int count = (int)Math.Floor((times[^1] - t0) * fps + 1e-6) + 1;
        var result = new int[count];
        int src = 0;
        for (int i = 0; i < count; i++)
        {
            double t = t0 + (double)i / fps + 1e-6;
            while (src + 1 < times.Count && times[src + 1] <= t) src++;
            result[i] = src;
        }
        return result;
    }

    /// <summary>
    /// Glättet die Wagenlage für den Hochformat-Ausschnitt in beide Richtungen (kein Nachlaufen, kein Zittern).
    /// <paramref name="strength"/> 0 = roh, nahe 1 = sehr ruhig.
    /// </summary>
    public static float[] SmoothFocus(IReadOnlyList<float> focus, float strength)
    {
        var a = new float[focus.Count];
        if (a.Length == 0) return a;
        float k = Math.Clamp(1f - strength, 0.01f, 1f);
        float v = Clamp01(focus[0]);
        for (int i = 0; i < a.Length; i++) { v += (Clamp01(focus[i]) - v) * k; a[i] = v; }
        v = a[^1];
        for (int i = a.Length - 1; i >= 0; i--) { v += (a[i] - v) * k; a[i] = v; }
        return a;
    }

    /// <summary>Breite des 9:16-Ausschnitts aus einem Bild der Höhe <paramref name="height"/>, gerade für Video-Codecs.</summary>
    public static int PortraitWidth(int frameWidth, int height)
    {
        int w = (int)Math.Round(height * 9.0 / 16.0);
        w -= w % 2;
        return Math.Clamp(w, 2, frameWidth - frameWidth % 2);
    }

    /// <summary>Linker Rand des Ausschnitts, damit der Fokus mittig liegt, ohne über den Bildrand zu ragen.</summary>
    public static int CropLeft(int frameWidth, int cropWidth, float focusX)
    {
        int left = (int)Math.Round(Clamp01(focusX) * frameWidth - cropWidth / 2.0);
        return Math.Clamp(left, 0, Math.Max(0, frameWidth - cropWidth));
    }

    private static float Clamp01(float v) => float.IsNaN(v) ? 0.5f : Math.Clamp(v, 0f, 1f);
}
