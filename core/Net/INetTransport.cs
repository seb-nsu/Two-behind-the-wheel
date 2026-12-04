using System;
using System.Collections.Generic;

namespace ZweiAmSteuer.Core.Net;

public enum TransportState : byte
{
    Idle,
    /// <summary>Host wartet auf den Gast bzw. Gast baut die Verbindung auf.</summary>
    Connecting,
    Connected,
    Disconnected,
}

/// <summary>
/// Punkt-zu-Punkt-Verbindung zwischen genau zwei Spielern (GDD 15.2). Umsetzungen: Steam Networking Sockets über
/// Valves Relay (online), ENet (LAN/lokaler Test mit zwei Fenstern), Loopback und Latenz-Simulation (Tests).
/// Nachrichten sind fertige Byte-Blöcke; <c>reliable</c> = garantiert und in Reihenfolge, sonst darf verloren gehen.
/// </summary>
public interface INetTransport : IDisposable
{
    TransportState State { get; }
    /// <summary>Für die Anzeige, z. B. „Steam“ oder „ENet 127.0.0.1:24680“.</summary>
    string Description { get; }
    void Send(ReadOnlySpan<byte> message, bool reliable);
    /// <summary>Einmal pro Frame/Tick: Netz pumpen und empfangene Nachrichten anhängen.</summary>
    void Poll(List<byte[]> received);
}

/// <summary>Zwei verbundene Enden im selben Prozess (Tests).</summary>
public sealed class LoopbackTransport : INetTransport
{
    private readonly Queue<byte[]> _inbox = new();
    private LoopbackTransport? _other;

    public static (LoopbackTransport host, LoopbackTransport guest) CreatePair()
    {
        var a = new LoopbackTransport();
        var b = new LoopbackTransport();
        a._other = b;
        b._other = a;
        return (a, b);
    }

    public TransportState State { get; private set; } = TransportState.Connected;
    public string Description => "Loopback";

    public void Send(ReadOnlySpan<byte> message, bool reliable)
    {
        if (State != TransportState.Connected || _other == null) return;
        _other._inbox.Enqueue(message.ToArray());
    }

    public void Poll(List<byte[]> received)
    {
        while (_inbox.Count > 0) received.Add(_inbox.Dequeue());
    }

    public void Dispose()
    {
        State = TransportState.Disconnected;
        if (_other != null) _other.State = TransportState.Disconnected;
    }
}

/// <summary>
/// Hängt künstliche Latenz, Schwankung und Verlust vor eine echte Verbindung (Aufgabe 1.15). Verzögert wird beim
/// Senden; ausgehende Nachrichten warten in einer Schlange, bis <see cref="Poll"/> sie fällig abschickt.
/// Die Uhr kommt von außen: in Tests eine virtuelle Zeit, im Spiel die Echtzeit (<c>--net-latency=100</c>).
/// Verlässliche Nachrichten gehen nie verloren und behalten ihre Reihenfolge. Für eine Rundlaufzeit von
/// 2 × <see cref="OneWayMs"/> beide Enden umhüllen.
/// </summary>
public sealed class LatencyTransport : INetTransport
{
    private readonly INetTransport _inner;
    private readonly Func<double> _clock;
    private readonly Combat.DeterministicRandom _rng;
    private readonly List<(double due, long seq, byte[] data, bool reliable)> _outbox = new();
    private double _lastReliableDue;
    private long _seq;

    /// <param name="oneWayMs">Verzögerung pro Richtung.</param>
    public LatencyTransport(INetTransport inner, Func<double> clockSeconds, double oneWayMs, double jitterMs = 0, double lossPercent = 0, uint seed = 7)
    {
        _inner = inner;
        _clock = clockSeconds;
        OneWayMs = oneWayMs;
        JitterMs = jitterMs;
        LossPercent = lossPercent;
        _rng = new Combat.DeterministicRandom(seed);
    }

    public double OneWayMs { get; set; }
    public double JitterMs { get; set; }
    public double LossPercent { get; set; }
    public int Dropped { get; private set; }

    public TransportState State => _inner.State;
    public string Description => $"{_inner.Description} (+{OneWayMs:0} ms simuliert)";

    public void Send(ReadOnlySpan<byte> message, bool reliable)
    {
        if (!reliable && _rng.NextFloat() * 100f < LossPercent)
        {
            Dropped++;
            return;
        }
        double due = _clock() + Math.Max(0, OneWayMs + (_rng.NextFloat() * 2f - 1f) * JitterMs) / 1000.0;
        if (reliable)
        {
            due = Math.Max(due, _lastReliableDue);
            _lastReliableDue = due;
        }
        _outbox.Add((due, _seq++, message.ToArray(), reliable));
    }

    public void Poll(List<byte[]> received)
    {
        Flush();
        _inner.Poll(received);
    }

    /// <summary>Fällige Nachrichten abschicken (auch ohne Empfang aufrufbar). <paramref name="all"/>: auch noch nicht
    /// fällige, z. B. vor dem Schließen, damit Bye und Restart nicht in der Verzögerung hängen bleiben.</summary>
    public void Flush(bool all = false)
    {
        if (_outbox.Count == 0) return;
        double now = all ? double.MaxValue : _clock();
        _outbox.Sort((a, b) => a.due != b.due ? a.due.CompareTo(b.due) : a.seq.CompareTo(b.seq));
        int n = 0;
        while (n < _outbox.Count && _outbox[n].due <= now)
        {
            _inner.Send(_outbox[n].data, _outbox[n].reliable);
            n++;
        }
        _outbox.RemoveRange(0, n);
    }

    public void Dispose() => _inner.Dispose();
}
