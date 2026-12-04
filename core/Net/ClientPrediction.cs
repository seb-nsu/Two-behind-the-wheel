using System;
using System.Numerics;
using ZweiAmSteuer.Core.Input;

namespace ZweiAmSteuer.Core.Net;

/// <summary>
/// Client-Side Prediction beim Gast (GDD 15.2), klassisch mit Zurücksetzen und Nachrechnen: Fährt der Gast, wirkt
/// seine Eingabe sofort. Jeder Snapshot bringt den Host-Zustand nach Verarbeitung von Gast-Eingabe <c>ack</c>.
/// Der Gast setzt das Fahrzeug darauf zurück und rechnet alle seitdem gegebenen Eingaben noch einmal
/// (<see cref="ReplayTicks"/>). Den Sprung zwischen alter und neuer Lage glättet <see cref="Smoothing"/> nur optisch.
/// </summary>
public sealed class ClientPrediction
{
    public const int HistorySize = 256;
    /// <summary>Optischer Versatz klingt pro Tick um diesen Anteil ab.</summary>
    public const float SmoothingDecay = 0.15f;
    /// <summary>Größere Sprünge werden nicht geglättet (z. B. Katapult, Teleport).</summary>
    public const float SnapDistance = 4f;

    private readonly uint[] _ticks = new uint[HistorySize];
    private readonly DriverControls[] _controls = new DriverControls[HistorySize];

    /// <summary>Optischer Versatz: Anzeige = Simulation + Smoothing.</summary>
    public Vector3 Smoothing { get; private set; }
    public float LastCorrection { get; private set; }
    public int Replays { get; private set; }
    public int Snaps { get; private set; }

    public void Reset()
    {
        Array.Clear(_ticks);
        Smoothing = Vector3.Zero;
    }

    public void Record(uint tick, in DriverControls c)
    {
        int i = (int)(tick % HistorySize);
        _ticks[i] = tick;
        _controls[i] = c;
    }

    public bool Has(uint tick) => tick != 0 && _ticks[tick % HistorySize] == tick;

    /// <summary>
    /// Eingaben, die nach dem Zurücksetzen auf den Host-Stand nachgerechnet werden müssen: erst die vom Host
    /// wiederholte Eingabe <paramref name="ack"/> (<paramref name="hostRepeats"/> mal), dann alle neueren bis einschließlich
    /// <paramref name="lastPredicted"/>. Fehlt etwas in der Historie, gibt es kein Nachrechnen (leer).
    /// </summary>
    public int ReplayTicks(uint ack, int hostRepeats, uint lastPredicted, Span<DriverControls> into)
    {
        if (!Has(ack) || lastPredicted < ack) return 0;
        int n = 0;
        for (int k = 0; k < hostRepeats && n < into.Length; k++) into[n++] = _controls[ack % HistorySize];
        for (uint t = ack + 1; t <= lastPredicted && n < into.Length; t++)
        {
            if (!Has(t)) return 0;
            into[n++] = _controls[t % HistorySize];
        }
        Replays++;
        return n;
    }

    /// <summary>Nach dem Nachrechnen: alte minus neue Lage als optischen Versatz übernehmen.</summary>
    public void AddCorrection(Vector3 oldPos, Vector3 newPos)
    {
        var d = oldPos - newPos;
        LastCorrection = d.Length();
        Smoothing += d;
        if (Smoothing.Length() > SnapDistance)
        {
            Smoothing = Vector3.Zero;
            Snaps++;
        }
    }

    /// <summary>Pro Tick: Versatz abklingen lassen und zurückgeben.</summary>
    public Vector3 StepSmoothing()
    {
        Smoothing *= 1f - SmoothingDecay;
        if (Smoothing.LengthSquared() < 1e-6f) Smoothing = Vector3.Zero;
        return Smoothing;
    }
}
