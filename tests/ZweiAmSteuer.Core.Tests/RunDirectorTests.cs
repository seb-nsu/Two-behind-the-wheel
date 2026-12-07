using System;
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
    public void Ignorierter_Stopp_ruft_den_Inspektor_und_ohne_Auslieferung_endet_die_Runde_nach_der_Nachspielzeit()
    {
        var d = new RunDirector();
        var rng = new DeterministicRandom(2);
        int missed = 0, finals = 0, done = 0, opened = 0, finalOpened = 0, overtime = 0, finalMissed = 0;
        d.StopMissed += _ => missed++;
        d.StopOpened += _ => opened++;
        d.FinalSprintStarted += () => finals++;
        d.RunCompleted += () => done++;
        d.FinalOpened += () => finalOpened++;
        d.OvertimeStarted += () => overtime++;
        d.FinalMissed += () => finalMissed++;
        var far = new Vector2(1000f, 1000f);
        d.SkipAhead(RunDirector.RunLength + 1f, far, rng, 175f);
        Assert.Equal(3, opened);
        Assert.Equal(3, missed);
        Assert.Equal(1, finals);
        Assert.Equal(1, finalOpened);
        Assert.Equal(1, overtime);
        Assert.False(d.Finished); // der Kunde wartet noch
        Assert.True(d.InOvertime);
        Assert.InRange(d.TimeLeft, RunDirector.OvertimeLength - 2f, RunDirector.OvertimeLength);

        d.SkipAhead(RunDirector.OvertimeLength, far, rng, 175f);
        Assert.Equal(1, finalMissed);
        Assert.Equal(1, done);
        Assert.True(d.Finished);
        Assert.Equal(FinalPhase.Missed, d.Final);
        Assert.Equal(0f, d.TimeLeft);
        Assert.Equal(4, d.Stage);
    }

    [Fact]
    public void Kunde_ruft_mit_dem_zweiten_Boss_weit_weg_und_Ausliefern_beendet_die_Runde()
    {
        var d = new RunDirector();
        var rng = new DeterministicRandom(5);
        float at = -1f;
        int done = 0;
        d.FinalDelivered += t => at = t;
        d.RunCompleted += () => done++;
        d.SkipAhead(RunDirector.FinalOpensAt - 1f, Vector2.Zero, rng, 175f);
        Assert.Equal(FinalPhase.None, d.Final);
        d.SkipAhead(1.5f, Vector2.Zero, rng, 175f);
        Assert.Equal(FinalPhase.Open, d.Final);
        float dist = d.FinalPos.Length();
        Assert.InRange(dist, RunDirector.FinalMinDistance - 1f, RunDirector.FinalMaxDistance + 1f);
        Assert.InRange(MathF.Abs(d.FinalPos.X), 0f, 150.01f);
        Assert.InRange(MathF.Abs(d.FinalPos.Y), 0f, 150.01f);

        int tips = d.Tips;
        for (int t = 0; t < (RunDirector.FinalHoldTime + 0.5f) * 60; t++) d.Tick(Dt, d.FinalPos, rng, 175f);
        Assert.Equal(FinalPhase.Delivered, d.Final);
        Assert.True(d.Finished);
        Assert.Equal(1, done);
        Assert.InRange(at, RunDirector.FinalOpensAt, RunDirector.RunLength);
        Assert.Equal(at, d.DeliveredAt);
        Assert.Equal(tips + RunDirector.TipsFinalDelivery, d.Tips);
    }

    [Fact]
    public void Schlussziel_am_Rand_zeigt_ins_Innere()
    {
        var d = new RunDirector();
        var rng = new DeterministicRandom(6);
        var edge = new Vector2(140f, -140f);
        d.SkipAhead(RunDirector.FinalOpensAt + 1f, edge, rng, 175f);
        Assert.Equal(FinalPhase.Open, d.Final);
        Assert.True(Vector2.Distance(d.FinalPos, edge) >= RunDirector.FinalMinDistance - 1f);
    }

    [Theory]
    [InlineData(ZweiAmSteuer.Core.World.BiomeId.Beach)]
    [InlineData(ZweiAmSteuer.Core.World.BiomeId.Camping)]
    public void Lieferziele_liegen_nie_im_Wasser(ZweiAmSteuer.Core.World.BiomeId biome)
    {
        for (uint seed = 1; seed <= 40; seed++)
        {
            var d = new RunDirector { Avoid = p => ZweiAmSteuer.Core.World.Biomes.IsWater(biome, p) };
            var rng = new DeterministicRandom(seed);
            // Wagen nah am Wasser: am Strand die Wasserkante, am Campingplatz der Badesee.
            var pos = biome == ZweiAmSteuer.Core.World.BiomeId.Beach ? new Vector2(110f, (seed % 7) * 20f - 60f) : new Vector2(100f, 55f);
            d.SkipAhead(RunDirector.StageLength - RunDirector.StopWindow + 1f, pos, rng, 175f);
            Assert.False(ZweiAmSteuer.Core.World.Biomes.IsWater(biome, d.ZonePos), $"Stopp im Wasser, Seed {seed}");
            d.SkipAhead(RunDirector.FinalOpensAt + 1f - d.Time, pos, rng, 175f);
            Assert.Equal(FinalPhase.Open, d.Final);
            Assert.False(ZweiAmSteuer.Core.World.Biomes.IsWater(biome, d.FinalPos), $"Kunde im Wasser, Seed {seed}");
        }
    }

    [Fact]
    public void Ausliefern_in_der_Nachspielzeit_geht_noch()
    {
        var d = new RunDirector();
        var rng = new DeterministicRandom(7);
        var far = new Vector2(1000f, 1000f);
        d.SkipAhead(RunDirector.RunLength + 20f, far, rng, 175f);
        Assert.True(d.InOvertime);
        for (int t = 0; t < (RunDirector.FinalHoldTime + 0.5f) * 60; t++) d.Tick(Dt, d.FinalPos, rng, 175f);
        Assert.Equal(FinalPhase.Delivered, d.Final);
        Assert.True(d.DeliveredAt > RunDirector.RunLength);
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

    [Fact]
    public void Schlusslieferung_uebersteht_Netz()
    {
        var d = new RunDirector();
        var rng = new DeterministicRandom(8);
        d.SkipAhead(RunDirector.FinalOpensAt + 2f, Vector2.Zero, rng, 175f);
        for (int t = 0; t < 60; t++) d.Tick(Dt, d.FinalPos, rng, 175f);
        var w = new Net.ByteWriter();
        d.Write(w);
        var copy = new RunDirector();
        var r = new Net.ByteReader(w.Written);
        copy.Read(ref r);
        Assert.Equal(FinalPhase.Open, copy.Final);
        Assert.True(copy.InsideFinal);
        Assert.Equal(d.FinalPos.X, copy.FinalPos.X, 1);
        Assert.Equal(d.FinalHold, copy.FinalHold, 1);
    }
}
