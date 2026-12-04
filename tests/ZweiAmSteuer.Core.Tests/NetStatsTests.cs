using Xunit;
using ZweiAmSteuer.Core.Net;

namespace ZweiAmSteuer.Core.Tests;

public class NetStatsTests
{
    [Fact]
    public void Verlust_aus_Luecken_in_der_Tick_Folge()
    {
        var s = new NetStats();
        // Snapshots alle 2 Ticks: 2, 4, (6 fehlt), 8, (10, 12 fehlen), 14
        foreach (uint t in new uint[] { 2, 4, 8, 14 }) s.SnapshotReceived(t, 500, 2);
        var sample = s.Close(1, 0, 0, 0, 0);
        Assert.Equal(4, sample.Snapshots);
        Assert.Equal(3, s.TotalSnapshotsLost);
        Assert.Equal(100f * 3 / 7, sample.SnapshotLossPercent, 3);
    }

    [Fact]
    public void Verspaeteter_Snapshot_zaehlt_nicht_als_Verlust()
    {
        var s = new NetStats();
        foreach (uint t in new uint[] { 2, 4, 8, 6, 10 }) s.SnapshotReceived(t, 100, 2);
        Assert.Equal(1, s.TotalSnapshotsLost); // 6 kam zu spät: im Spiel verworfen, also wie verloren
    }

    [Fact]
    public void Zerlegte_Pakete_und_Fenster_zuruecksetzen()
    {
        var s = new NetStats();
        s.SnapshotSent(800);
        s.SnapshotSent(2000);
        s.Sent(800);
        s.Sent(2000);
        var a = s.Close(1, 42, 0.1f, 300, 50);
        Assert.Equal(50f, a.FragmentedPercent);
        Assert.Equal(1400, a.SnapshotAvgBytes);
        Assert.Equal(2000, a.SnapshotMaxBytes);
        Assert.Equal(2800, a.SentBytes);
        var b = s.Close(2, 42, 0.1f, 300, 50);
        Assert.Equal(0, b.Snapshots);
        Assert.Equal(2000, s.MaxSnapshotBytes);
        Assert.Equal(NetStats.CsvHeader.Split(',').Length, NetStats.ToCsv(a).Split(',').Length);
    }
}
