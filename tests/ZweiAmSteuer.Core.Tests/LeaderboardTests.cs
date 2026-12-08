using System.Collections.Generic;
using System.Linq;
using Xunit;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.Core.Tests;

public class LeaderboardTests
{
    private static readonly LeaderboardBoard SoloBeach = new(true, BiomeId.Beach);

    private static LeaderboardEntry Run(int points, BiomeId biome = BiomeId.Beach, VehicleKind v = VehicleKind.IceCreamTruck, long time = 1_765_000_000) =>
        new(points, ShiftScore.Rank(points), biome, v, 840, 5, 23, 3, 1200, true, time);

    [Fact]
    public void Eintrag_wird_nach_Punkten_einsortiert_und_meldet_den_Platz()
    {
        var lb = new LocalLeaderboard();
        Assert.Equal(new LeaderboardResult(SoloBeach, 1, true), lb.Submit(SoloBeach, Run(5000)));
        Assert.Equal(new LeaderboardResult(SoloBeach, 2, false), lb.Submit(SoloBeach, Run(3000)));
        Assert.Equal(new LeaderboardResult(SoloBeach, 1, true), lb.Submit(SoloBeach, Run(9000)));
        Assert.Equal(new[] { 9000, 5000, 3000 }, lb.Top(SoloBeach).Select(e => e.Points));
    }

    [Fact]
    public void Nur_zehn_Plaetze_und_Gleichstand_laesst_den_aelteren_vorn()
    {
        var lb = new LocalLeaderboard();
        for (int k = 1; k <= LocalLeaderboard.Places; k++) lb.Submit(SoloBeach, Run(k * 1000, time: k));
        Assert.Equal(0, lb.Submit(SoloBeach, Run(500)).Place);
        var tie = lb.Submit(SoloBeach, Run(5000, time: 99));
        Assert.Equal(7, tie.Place);
        Assert.Equal(5, lb.Top(SoloBeach)[5].UnixTime);
        Assert.Equal(LocalLeaderboard.Places, lb.Top(SoloBeach).Count);
    }

    [Fact]
    public void Runde_ohne_Punkte_zaehlt_nicht()
    {
        var lb = new LocalLeaderboard();
        Assert.Equal(0, lb.Submit(SoloBeach, Run(0)).Place);
        Assert.True(lb.IsEmpty);
    }

    [Fact]
    public void Solo_Duo_und_Biome_sind_getrennte_Tafeln()
    {
        var lb = new LocalLeaderboard();
        lb.Submit(SoloBeach, Run(4000));
        var duoGarden = new LeaderboardBoard(false, BiomeId.Garden);
        lb.Submit(duoGarden, Run(2000, BiomeId.Garden));
        Assert.Single(lb.Top(SoloBeach));
        Assert.Single(lb.Top(duoGarden));
        Assert.Empty(lb.Top(new LeaderboardBoard(false, BiomeId.Beach)));
        Assert.Equal(new[] { SoloBeach, duoGarden }, lb.Filled());
    }

    [Fact]
    public void Tafelname_geht_hin_und_zurueck()
    {
        foreach (var b in LeaderboardBoard.All())
        {
            Assert.True(LeaderboardBoard.TryParse(b.Id, out var back));
            Assert.Equal(b, back);
        }
        Assert.Equal("solo_beach", SoloBeach.Id);
        Assert.False(LeaderboardBoard.TryParse("trio_beach", out _));
        Assert.False(LeaderboardBoard.TryParse("solo_mond", out _));
        Assert.False(LeaderboardBoard.TryParse("solo", out _));
        Assert.Equal(2 * Biomes.Playable.Length, LeaderboardBoard.All().Count());
    }

    [Fact]
    public void Speicherformat_uebersteht_Hin_und_Rueckweg()
    {
        var lb = new LocalLeaderboard();
        lb.Submit(SoloBeach, Run(7000, v: VehicleKind.WeddingLimo, time: 1_800_000_000_123));
        lb.Submit(new LeaderboardBoard(false, BiomeId.Volcano), Run(26000, BiomeId.Volcano, VehicleKind.LawnTractor));
        var back = LocalLeaderboard.Parse(lb.Serialize());
        Assert.Equal(lb.Serialize(), back.Serialize());
        Assert.Equal(lb.Top(SoloBeach)[0], back.Top(SoloBeach)[0]);
        Assert.Equal('S', back.Top(new LeaderboardBoard(false, BiomeId.Volcano))[0].Rank);
    }

    [Fact]
    public void Kaputte_Datei_verwirft_nur_kaputte_Zeilen()
    {
        Assert.True(LocalLeaderboard.Parse(null).IsEmpty);
        Assert.True(LocalLeaderboard.Parse("irgendwas\nsolo_beach;1").IsEmpty);
        string text = "bestenliste v1\r\n"
                      + "solo_beach;4000;C;1;600;3;10;2;800;0;123\n"
                      + "solo_beach;abc;C;1;600;3;10;2;800;0;123\n"
                      + "solo_mond;4000;C;1;600;3;10;2;800;0;123\n"
                      + "solo_beach;4000;C;77;600;3;10;2;800;0;123\n"
                      + "solo_beach;4000;CC;1;600;3;10;2;800;0;123\n"
                      + "solo_beach;4000;C;1;600;3;10;2;800;0;nie\n"
                      + "solo_beach;4000\n";
        var lb = LocalLeaderboard.Parse(text);
        Assert.Single(lb.Top(SoloBeach));
    }

    [Fact]
    public void Alte_Liste_landet_beim_Strand()
    {
        var lb = new LocalLeaderboard();
        lb.ImportLegacy(true, new[] { 3000, 0, 9000 });
        lb.ImportLegacy(false, new[] { 26000 });
        Assert.Equal(new[] { 9000, 3000 }, lb.Top(SoloBeach).Select(e => e.Points));
        Assert.Equal('S', lb.Top(new LeaderboardBoard(false, BiomeId.Beach))[0].Rank);
    }

    [Fact]
    public void Details_fuer_Steam_gehen_hin_und_zurueck()
    {
        var e = Run(12345, BiomeId.Harbour, VehicleKind.GarbageTruck, 5_000_000_000);
        var d = e.ToDetails();
        Assert.True(d.Length <= 64);
        Assert.Equal(e, LeaderboardEntry.FromDetails(12345, d));
        Assert.Null(LeaderboardEntry.FromDetails(1, new[] { 99 }));
        d[0] = 2;
        Assert.Null(LeaderboardEntry.FromDetails(1, d));
    }

    private sealed class FakeBackend : ILeaderboardBackend
    {
        public bool Available { get; set; } = true;
        public List<(LeaderboardBoard, LeaderboardEntry)> Sent { get; } = new();
        public void Submit(LeaderboardBoard board, LeaderboardEntry entry) => Sent.Add((board, entry));
    }

    [Fact]
    public void Online_Anschluss_bekommt_jeden_Lauf_wenn_bereit()
    {
        var lb = new LocalLeaderboard();
        var steam = new FakeBackend();
        lb.Backends.Add(steam);
        for (int k = 1; k <= 12; k++) lb.Submit(SoloBeach, Run(k * 100));
        lb.Submit(SoloBeach, Run(0));
        Assert.Equal(12, steam.Sent.Count);
        steam.Available = false;
        lb.Submit(SoloBeach, Run(5000));
        Assert.Equal(12, steam.Sent.Count);
    }

    [Theory]
    [InlineData(0f, 1f, 0f)]
    [InlineData(0.05f, 1f, 0f)]
    [InlineData(0.2f, 0.5f, 0f)]
    [InlineData(0.35f, 0f, 0f)]
    [InlineData(0.675f, 0f, 0.5f)]
    [InlineData(1f, 0f, 1f)]
    [InlineData(2f, 0f, 1f)]
    public void Auto_Gas_lupft_erst_und_bremst_dann(float trigger, float throttle, float brake)
    {
        var (t, b) = ControlInterpreter.AutoThrottle(trigger);
        Assert.Equal(throttle, t, 3);
        Assert.Equal(brake, b, 3);
    }

    [Fact]
    public void Solo_Gamepad_lupft_mit_leichtem_Trigger_ohne_zu_bremsen()
    {
        var p = new PlayerInputPacket { Buttons = InputButtons.Solo, Secondary = 0.2f };
        var d = ControlInterpreter.AsDriver(p);
        Assert.InRange(d.Throttle, 0.1f, 0.9f);
        Assert.Equal(0f, d.Brake);
    }
}
