namespace ZweiAmSteuer.Core.Net;

/// <summary>
/// Gast: Welcher Snapshot zählt? Nur einer mit höherem Host-Tick als der letzte, überholte fallen weg. Ein Sprung nach
/// unten um mehr als <see cref="RemoteInputBuffer.RestartThreshold"/> Ticks gilt als Neustart des Hosts.
/// </summary>
public sealed class SnapshotOrder
{
    public uint Latest { get; private set; }

    /// <summary>True = übernehmen. <paramref name="restarted"/>: Der Host zählt wieder von vorn.</summary>
    public bool Accept(uint hostTick, out bool restarted)
    {
        restarted = hostTick + RemoteInputBuffer.RestartThreshold < Latest;
        if (hostTick <= Latest && !restarted) return false;
        Latest = hostTick;
        return true;
    }
}
