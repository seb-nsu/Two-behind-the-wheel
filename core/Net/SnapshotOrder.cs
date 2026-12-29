namespace ZweiAmSteuer.Core.Net;

/// <summary>
/// Gast: Welcher Snapshot zählt? Nur einer aus der laufenden Runde mit höherem Host-Tick als der letzte. Der Host zählt
/// seine Runden mit (Byte im Snapshot): Nachzügler einer älteren Runde fallen weg, eine neuere Runde gilt sofort. So
/// kann der Gast auch dann nicht hängen bleiben, wenn eine Neustart-Nachricht verloren geht.
/// </summary>
public sealed class SnapshotOrder
{
    /// <param name="firstRound">Älteste Runde, die noch zählt; null = die erste, die ankommt (frisch verbunden).</param>
    public SnapshotOrder(byte? firstRound = null) => Round = firstRound;

    public uint Latest { get; private set; }
    public byte? Round { get; private set; }

    /// <summary>Älteste Runde, die nach einem Neustart durch den Gast noch zählt.</summary>
    public byte? NextRound => Round is { } r ? unchecked((byte)(r + 1)) : null;

    /// <summary>True = übernehmen. <paramref name="restarted"/>: Der Host zählt wieder von vorn.</summary>
    public bool Accept(uint hostTick, byte round, out bool restarted)
    {
        // Abstand mit Vorzeichen, damit nach Runde 255 die 0 als neuer gilt.
        int newer = Round is { } r ? unchecked((sbyte)(round - r)) : 0;
        restarted = false;
        if (newer < 0) return false;
        Round = round;
        restarted = newer > 0 || hostTick + RemoteInputBuffer.RestartThreshold < Latest;
        if (hostTick <= Latest && !restarted) return false;
        Latest = hostTick;
        return true;
    }
}
