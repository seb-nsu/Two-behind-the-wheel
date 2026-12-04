using System;
using System.Globalization;

namespace ZweiAmSteuer.Core.Net;

/// <summary>Ein Messwert pro Sekunde (Review 12/2026, Paket C-04: Netz-Messung für den echten Steam-Test).</summary>
public readonly record struct NetSample(
    double Time,
    int SentMessages,
    int SentBytes,
    int ReceivedMessages,
    int ReceivedBytes,
    int Snapshots,
    int SnapshotAvgBytes,
    int SnapshotMaxBytes,
    float FragmentedPercent,
    float SnapshotLossPercent,
    double PingMs,
    float Correction,
    int Enemies,
    int Projectiles);

/// <summary>
/// Zählt, was über die Leitung geht, und fasst es sekundenweise zusammen. Reiner Kern-Code, Host und Gast nutzen
/// dieselbe Klasse. Der Host misst die Snapshots beim Senden (Größe, Zerlegung), der Gast beim Empfang
/// (Größe, Verlust an Lücken in der Host-Tick-Folge).
/// </summary>
public sealed class NetStats
{
    /// <summary>Größer als das gehen Steam Networking Sockets und ENet nicht mehr in ein UDP-Paket (≈ MTU).</summary>
    public const int FragmentThreshold = 1200;

    private int _sentMsgs, _sentBytes, _recvMsgs, _recvBytes;
    private int _snaps, _snapBytes, _snapMax, _fragmented, _snapExpected, _snapLost;
    private uint _lastSnapTick;
    private bool _haveSnap;

    public NetSample Last { get; private set; }
    public int TotalSnapshotsLost { get; private set; }
    public int MaxSnapshotBytes { get; private set; }

    public void Sent(int bytes) { _sentMsgs++; _sentBytes += bytes; }

    public void Received(int bytes) { _recvMsgs++; _recvBytes += bytes; }

    /// <summary>Host: einen Snapshot verschickt.</summary>
    public void SnapshotSent(int bytes) => CountSnapshot(bytes);

    /// <summary>Gast: einen Snapshot empfangen. Lücken in der Tick-Folge zählen als verloren, verspätete nicht doppelt.</summary>
    public void SnapshotReceived(uint hostTick, int bytes, int everyTicks)
    {
        CountSnapshot(bytes);
        if (_haveSnap && hostTick > _lastSnapTick)
        {
            int steps = (int)((hostTick - _lastSnapTick) / (uint)Math.Max(1, everyTicks));
            if (steps > 1)
            {
                _snapLost += steps - 1;
                TotalSnapshotsLost += steps - 1;
            }
            _snapExpected += Math.Max(1, steps);
        }
        else if (!_haveSnap) _snapExpected++;
        if (!_haveSnap || hostTick > _lastSnapTick) _lastSnapTick = hostTick;
        _haveSnap = true;
    }

    /// <summary>Host hat neu gestartet: Tick-Folge beginnt von vorn.</summary>
    public void ResetSequence() => _haveSnap = false;

    private void CountSnapshot(int bytes)
    {
        _snaps++;
        _snapBytes += bytes;
        if (bytes > _snapMax) _snapMax = bytes;
        if (bytes > MaxSnapshotBytes) MaxSnapshotBytes = bytes;
        if (bytes > FragmentThreshold) _fragmented++;
    }

    /// <summary>Messfenster schließen (einmal pro Sekunde) und zurücksetzen.</summary>
    public NetSample Close(double time, double pingMs, float correction, int enemies, int projectiles)
    {
        var s = new NetSample(
            time, _sentMsgs, _sentBytes, _recvMsgs, _recvBytes, _snaps,
            _snaps > 0 ? _snapBytes / _snaps : 0, _snapMax,
            _snaps > 0 ? 100f * _fragmented / _snaps : 0f,
            _snapExpected > 0 ? 100f * _snapLost / _snapExpected : 0f,
            pingMs, correction, enemies, projectiles);
        _sentMsgs = _sentBytes = _recvMsgs = _recvBytes = 0;
        _snaps = _snapBytes = _snapMax = _fragmented = _snapExpected = _snapLost = 0;
        Last = s;
        return s;
    }

    public const string CsvHeader =
        "zeit_s,gesendet_nachrichten,gesendet_bytes,empfangen_nachrichten,empfangen_bytes,snapshots,snapshot_bytes_mittel,snapshot_bytes_max,zerlegt_prozent,snapshot_verlust_prozent,ping_ms,korrektur_m,gegner,projektile";

    public static string ToCsv(in NetSample s) => string.Create(CultureInfo.InvariantCulture,
        $"{s.Time:0.0},{s.SentMessages},{s.SentBytes},{s.ReceivedMessages},{s.ReceivedBytes},{s.Snapshots},{s.SnapshotAvgBytes},{s.SnapshotMaxBytes},{s.FragmentedPercent:0.0},{s.SnapshotLossPercent:0.0},{s.PingMs:0},{s.Correction:0.00},{s.Enemies},{s.Projectiles}");

    /// <summary>Kurzzeile für die Anzeige (Taste N).</summary>
    public static string ToHud(in NetSample s) => string.Create(CultureInfo.InvariantCulture,
        $"↑ {s.SentBytes / 1024f:0.0} KB/s ↓ {s.ReceivedBytes / 1024f:0.0} KB/s · Snapshot Ø {s.SnapshotAvgBytes} B, max {s.SnapshotMaxBytes} B · zerlegt {s.FragmentedPercent:0} % · Verlust {s.SnapshotLossPercent:0} %");
}
