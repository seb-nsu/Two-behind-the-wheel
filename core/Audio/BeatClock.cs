using System;

namespace ZweiAmSteuer.Core.Audio;

/// <summary>
/// Takt-Rechnung für Musik und Effekte (Aufgabe 3.14): aus Tempo und Wiedergabeposition den laufenden Schlag,
/// die Zeit bis zum nächsten Schlag oder Takt und einen Puls für Effekte im Takt. Rein rechnerisch, ohne Godot.
/// </summary>
public readonly record struct BeatClock(double Bpm, int BeatsPerBar = 4)
{
    public double SecondsPerBeat => 60.0 / Math.Max(1.0, Bpm);
    public double SecondsPerBar => SecondsPerBeat * Math.Max(1, BeatsPerBar);

    /// <summary>Schläge seit Beginn (mit Nachkommastellen).</summary>
    public double Beats(double seconds) => Math.Max(0.0, seconds) / SecondsPerBeat;

    /// <summary>Ganzer Schlag seit Beginn.</summary>
    public long BeatIndex(double seconds) => (long)Math.Floor(Beats(seconds) + 1e-9);

    /// <summary>Lage im Schlag, 0 genau auf dem Schlag bis knapp 1.</summary>
    public double Phase(double seconds)
    {
        double b = Beats(seconds);
        double p = b - Math.Floor(b + 1e-9);
        return p < 0 ? 0 : p;
    }

    /// <summary>Sekunden bis zur nächsten Grenze eines Rasters aus <paramref name="unitBeats"/> Schlägen (1 = Schlag, 0,25 = Sechzehntel, Takt = BeatsPerBar). Auf der Grenze: 0.</summary>
    public double UntilNext(double seconds, double unitBeats)
    {
        double unit = Math.Max(1e-6, unitBeats) * SecondsPerBeat;
        double r = Math.Max(0.0, seconds) % unit;
        if (r < 1e-6 || unit - r < 1e-6) return 0.0;
        return unit - r;
    }

    public double UntilNextBeat(double seconds) => UntilNext(seconds, 1.0);
    public double UntilNextBar(double seconds) => UntilNext(seconds, BeatsPerBar);

    /// <summary>
    /// Verzögerung, damit ein musikalischer Effekt auf dem nächsten Rasterpunkt landet. Liegt der nächste Punkt weiter
    /// weg als <paramref name="maxDelay"/>, kommt der Effekt sofort (Reaktion geht vor Takt).
    /// </summary>
    public double QuantizeDelay(double seconds, double unitBeats, double maxDelay)
    {
        double d = UntilNext(seconds, unitBeats);
        return d <= maxDelay ? d : 0.0;
    }

    /// <summary>Puls für Effekte im Takt: 1 auf dem Schlag, fällt bis zum nächsten auf 0 ab (exponentiell).</summary>
    public float Pulse(double seconds) => (float)Math.Exp(-Phase(seconds) * 6.0);
}
