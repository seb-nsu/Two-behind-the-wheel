using System.Collections.Generic;
using ZweiAmSteuer.Core.Input;

namespace ZweiAmSteuer.Core.Net;

/// <summary>
/// Host-Seite: Eingaben des Gasts in Tick-Reihenfolge. Pro Host-Tick wird genau eine verbraucht; fehlt eine
/// (Verlust, Schwankung), gilt die letzte weiter. Wächst der Puffer, wird aufgeholt, damit die Verzögerung klein bleibt.
/// </summary>
public sealed class RemoteInputBuffer
{
    /// <summary>Mehr gepufferte Eingaben werden übersprungen (3 Ticks = 50 ms Polster gegen Schwankung).</summary>
    public const int MaxBuffered = 3;

    private readonly SortedList<uint, PlayerInputPacket> _queue = new();
    private PlayerInputPacket _last;

    public uint LastConsumedTick { get; private set; }
    public bool HasReceived { get; private set; }
    public int Received { get; private set; }
    public int Repeated { get; private set; }
    public int Skipped { get; private set; }
    public int Buffered => _queue.Count;
    /// <summary>Wie oft seit der letzten verbrauchten Eingabe die alte wiederholt wurde (geht in den Snapshot,
    /// damit der Gast beim Nachrechnen genauso viele Ticks einschiebt).</summary>
    public int RepeatsSinceConsume { get; private set; }

    /// <summary>Tick-Sprung nach unten um mehr als 10 s: Der Gast hat die Runde neu gestartet.</summary>
    public const uint RestartThreshold = 600;

    /// <summary>Gast hat neu verbunden (C-15): alte Ticks vergessen, gehaltene Tasten loslassen.</summary>
    public void Reset()
    {
        _queue.Clear();
        _last = default;
        HasReceived = false;
        LastConsumedTick = 0;
        RepeatsSinceConsume = 0;
    }

    public void Add(in PlayerInputPacket p)
    {
        if (HasReceived && p.Tick + RestartThreshold < LastConsumedTick)
        {
            _queue.Clear();
            HasReceived = false;
            LastConsumedTick = 0;
        }
        if (HasReceived && p.Tick <= LastConsumedTick) return;
        if (_queue.ContainsKey(p.Tick)) return;
        _queue.Add(p.Tick, p);
        Received++;
    }

    /// <summary>Nächste Eingabe für diesen Host-Tick.</summary>
    public PlayerInputPacket Next()
    {
        var carry = InputButtons.None;
        while (_queue.Count > MaxBuffered)
        {
            // Tasten aus übersprungenen Paketen nicht verlieren (sonst fehlt z. B. ein kurzer Tausch-Druck).
            carry |= _queue.Values[0].Buttons;
            _queue.RemoveAt(0);
            Skipped++;
        }
        if (_queue.Count == 0)
        {
            if (HasReceived) { Repeated++; RepeatsSinceConsume++; }
            return _last;
        }
        _last = _queue.Values[0];
        _last.Buttons |= carry;
        _queue.RemoveAt(0);
        LastConsumedTick = _last.Tick;
        RepeatsSinceConsume = 0;
        HasReceived = true;
        return _last;
    }
}
