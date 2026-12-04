using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Run;

namespace ZweiAmSteuer.Core.Tests;

public class RunDirectorTests
{
    private const float Dt = 1f / 60f;

    [Fact]
    public void Lieferstopp_oeffnet_tauscht_und_wird_erfuellt()
    {
        var d = new RunDirector();
        var rng = new DeterministicRandom(1);
        int entered = 0, completed = 0;
        d.StopEntered += _ => entered++;
        d.StopCompleted += _ => completed++;

        d.SkipAhead(RunDirector.StageLength - RunDirector.StopWindow - 1f, Vector2.Zero, rng, 175f);
        Assert.Equal(StopPhase.None, d.Phase);
        d.SkipAhead(2f, Vector2.Zero, rng, 175f);
        Assert.Equal(StopPhase.Open, d.Phase);
        Assert.Equal(1, d.Stop);
        float dist = d.ZonePos.Length();
        Assert.InRange(dist, 30f, 115f);

        // In die Zone fahren: einmal tauschen, dann 20 s halten.
        for (int t = 0; t < 21 * 60; t++) d.Tick(Dt, d.ZonePos, rng, 175f);
        Assert.Equal(1, entered);
        Assert.Equal(1, completed);
        Assert.Equal(StopPhase.Completed, d.Phase);
        Assert.Equal(1, d.Delivered);
    }

    [Fact]
    public void Ignorierter_Stopp_ruft_den_Inspektor_und_Runde_endet_nach_15_Minuten()
    {
        var d = new RunDirector();
        var rng = new DeterministicRandom(2);
        int missed = 0, finals = 0, done = 0, opened = 0;
        d.StopMissed += _ => missed++;
        d.StopOpened += _ => opened++;
        d.FinalSprintStarted += () => finals++;
        d.RunCompleted += () => done++;
        var far = new Vector2(1000f, 1000f);
        d.SkipAhead(RunDirector.RunLength + 1f, far, rng, 175f);
        Assert.Equal(3, opened);
        Assert.Equal(3, missed);
        Assert.Equal(1, finals);
        Assert.Equal(1, done);
        Assert.True(d.Finished);
        Assert.Equal(0f, d.TimeLeft);
        Assert.Equal(4, d.Stage);
    }

    [Fact]
    public void Halten_muss_vor_Etappenende_fertig_sein()
    {
        var d = new RunDirector();
        var rng = new DeterministicRandom(3);
        d.SkipAhead(RunDirector.StageLength - 10f, Vector2.Zero, rng, 175f);
        Assert.Equal(StopPhase.Open, d.Phase);
        for (int t = 0; t < 12 * 60; t++) d.Tick(Dt, d.ZonePos, rng, 175f); // nur 10 s bis Etappenende
        Assert.Equal(StopPhase.Missed, d.Phase);
    }

    [Fact]
    public void Inspektor_ist_zaeh_und_hat_feste_Id()
    {
        var w = new CombatWorld();
        var v = new VehicleSnapshot(Vector2.Zero, 0f, Vector2.Zero, 2f, false, false, false, 0f);
        w.SpawnInspector(v);
        Assert.Equal(1, w.Enemies.Count);
        Assert.True(w.Enemies[0].Inspector);
        Assert.Equal(900f, w.Enemies[0].Hp);
        Assert.Equal(0, w.Enemies.IndexOfId(w.Enemies[0].Id));
    }

    [Fact]
    public void Zustand_uebersteht_Netz()
    {
        var d = new RunDirector();
        var rng = new DeterministicRandom(4);
        d.SkipAhead(200f, Vector2.Zero, rng, 175f);
        d.Tick(Dt, d.ZonePos, rng, 175f);
        var w = new Net.ByteWriter();
        d.Write(w);
        var copy = new RunDirector();
        var r = new Net.ByteReader(w.Written);
        copy.Read(ref r);
        Assert.Equal(d.Time, copy.Time, 3);
        Assert.Equal(d.Stop, copy.Stop);
        Assert.Equal(d.Phase, copy.Phase);
        Assert.Equal(d.ZonePos.X, copy.ZonePos.X, 1);
        Assert.Equal(d.InsideZone, copy.InsideZone);
        Assert.Equal(d.SwappedThisStop, copy.SwappedThisStop);
    }
}
