using ZweiAmSteuer.Core.Audio;
using Xunit;

namespace ZweiAmSteuer.Core.Tests;

public class MusicTests
{
    [Theory]
    [InlineData(1, false, false, MusicCue.Stage1)]
    [InlineData(2, false, false, MusicCue.Stage2)]
    [InlineData(3, false, false, MusicCue.Stage2)]
    [InlineData(4, true, false, MusicCue.Stage3)]
    [InlineData(2, false, true, MusicCue.DeliveryStop)]
    public void Stufe_folgt_der_Etappe(int stage, bool sprint, bool zone, MusicCue expected)
    {
        Assert.Equal(expected, MusicDirector.Pick(new MusicState(Stage: stage, FinalSprint: sprint, InsideDeliveryZone: zone)));
    }

    [Fact]
    public void Vorrang_Menue_Ende_Hof_Boss()
    {
        Assert.Equal(MusicCue.Menu, MusicDirector.Pick(new MusicState(InMenu: true, BossAlive: true, Wrecked: true)));
        Assert.Equal(MusicCue.ResultWreck, MusicDirector.Pick(new MusicState(Wrecked: true, Finished: true)));
        Assert.Equal(MusicCue.ResultDelivered, MusicDirector.Pick(new MusicState(Finished: true, BossAlive: true)));
        Assert.Equal(MusicCue.Hof, MusicDirector.Pick(new MusicState(InHof: true)));
        Assert.Equal(MusicCue.Boss, MusicDirector.Pick(new MusicState(BossAlive: true, InsideDeliveryZone: true, FinalSprint: true)));
    }

    [Fact]
    public void Kartenwahl_und_Pause_daempfen_nur_im_Run()
    {
        Assert.True(MusicDirector.Muffled(new MusicState(DraftActive: true)));
        Assert.True(MusicDirector.Muffled(new MusicState(Paused: true)));
        Assert.False(MusicDirector.Muffled(new MusicState()));
        Assert.False(MusicDirector.Muffled(new MusicState(Paused: true, InMenu: true)));
        Assert.False(MusicDirector.Muffled(new MusicState(DraftActive: true, Finished: true)));
    }

    [Fact]
    public void Wechselarten()
    {
        Assert.Equal(MusicSwitch.Immediate, MusicDirector.SwitchFor(MusicCue.None, MusicCue.Stage1));
        Assert.Equal(MusicSwitch.Immediate, MusicDirector.SwitchFor(MusicCue.Hof, MusicCue.Stage1));
        Assert.Equal(MusicSwitch.NextBar, MusicDirector.SwitchFor(MusicCue.Stage1, MusicCue.Stage2));
        Assert.Equal(MusicSwitch.NextBar, MusicDirector.SwitchFor(MusicCue.Stage2, MusicCue.DeliveryStop));
        Assert.Equal(MusicSwitch.NextBeat, MusicDirector.SwitchFor(MusicCue.Stage2, MusicCue.Boss));
        Assert.Equal(MusicSwitch.Immediate, MusicDirector.SwitchFor(MusicCue.Boss, MusicCue.ResultWreck));
        Assert.Equal(MusicSwitch.Immediate, MusicDirector.SwitchFor(MusicCue.Stage3, MusicCue.Menu));
        Assert.Equal(4.0, MusicDirector.FadeBeats(MusicSwitch.NextBar, 4));
        Assert.Equal(2.0, MusicDirector.FadeBeats(MusicSwitch.NextBeat, 4));
        Assert.Equal(0.0, MusicDirector.FadeBeats(MusicSwitch.Immediate, 4));
    }

    [Fact]
    public void Lautstaerke_in_Dezibel()
    {
        Assert.Equal(0f, MusicDirector.PercentToDb(100));
        Assert.Equal(0f, MusicDirector.PercentToDb(150));
        Assert.Equal(-80f, MusicDirector.PercentToDb(0));
        Assert.InRange(MusicDirector.PercentToDb(50), -6.1f, -5.9f);
    }

    [Fact]
    public void Taktuhr_rechnet_Schlaege_und_Grenzen()
    {
        var c = new BeatClock(120); // 0,5 s pro Schlag, 2 s pro Takt
        Assert.Equal(0.5, c.SecondsPerBeat, 6);
        Assert.Equal(2.0, c.SecondsPerBar, 6);
        Assert.Equal(3, c.BeatIndex(1.6));
        Assert.Equal(0.2, c.Phase(1.6), 6);
        Assert.Equal(0.4, c.UntilNextBeat(1.6), 6);
        Assert.Equal(0.4, c.UntilNextBar(1.6), 6);
        Assert.Equal(1.9, c.UntilNextBar(2.1), 6);
        Assert.Equal(0.0, c.UntilNextBeat(1.5));
        Assert.Equal(0.0, c.BeatIndex(-1));
        Assert.Equal(1f, c.Pulse(1.0), 3);
        Assert.True(c.Pulse(1.4) < 0.1f);
    }

    [Fact]
    public void Quantisieren_nur_bei_kurzer_Wartezeit()
    {
        var c = new BeatClock(168);
        double sixteenth = c.SecondsPerBeat / 4;
        double d = c.QuantizeDelay(0.01, 0.25, sixteenth);
        Assert.InRange(d, 0.0, sixteenth);
        Assert.Equal(0.0, c.QuantizeDelay(0.01, 4, 0.1)); // Takt zu weit weg: sofort
    }

    [Fact]
    public void Katalog_mit_Rueckfallkette()
    {
        var set = MusicCatalog.Beach;
        var s3 = MusicCatalog.Track(MusicCue.Stage3, set)!;
        Assert.Equal("b1_strand_stufe3", s3.Id);
        var s2 = MusicCatalog.FallbackOf(s3, set)!;
        Assert.Equal("b1_strand_stufe2", s2.Id);
        var s1 = MusicCatalog.FallbackOf(s2, set)!;
        Assert.Equal("b1_strand_stufe1", s1.Id);
        Assert.Null(MusicCatalog.FallbackOf(s1, set));

        var boss = MusicCatalog.Track(MusicCue.Boss, set)!;
        Assert.Equal("boss_krabbe", boss.Id);
        Assert.Equal(168, boss.Bpm);
        Assert.Equal("b1_strand_stufe3", MusicCatalog.FallbackOf(boss, set)!.Id);
        Assert.Equal("b1_strand_stufe1", MusicCatalog.FallbackOf(MusicCatalog.Track(MusicCue.DeliveryStop, set)!, set)!.Id);
        Assert.Equal("menu_titel", MusicCatalog.FallbackOf(MusicCatalog.Track(MusicCue.Hof, set)!, set)!.Id);
        Assert.Null(MusicCatalog.Track(MusicCue.None, set));
        Assert.Equal(84, MusicCatalog.Track(MusicCue.ResultWreck, set)!.Bpm);
        Assert.NotNull(MusicCatalog.Track(MusicCue.ResultDelivered, set));
        Assert.Equal(60.0 / 168 * 4, s1.Clock.SecondsPerBar, 6);
    }

    [Fact]
    public void Biome_haben_eigenen_Rahmen()
    {
        Assert.Equal(132, MusicCatalog.ForBiome(2).Bpm);
        Assert.Equal("b2_camping_stufe1", MusicCatalog.Track(MusicCue.Stage1, MusicCatalog.ForBiome(2))!.Id);
        Assert.Same(MusicCatalog.Beach, MusicCatalog.ForBiome(99));
        Assert.Equal(5, MusicCatalog.Sets.Count);
        foreach (var (probe, id) in MusicCatalog.Probes) Assert.Equal("probe_" + id, probe);
    }

    [Fact]
    public void Gefahr_aus_Gedraenge_Haltbarkeit_und_Boss()
    {
        Assert.Equal(0f, MusicDirector.Danger(0, 1f, false));
        Assert.Equal(0.5f, MusicDirector.Danger(MusicDirector.DangerCrowd / 2, 1f, false), 3);
        Assert.Equal(1f, MusicDirector.Danger(MusicDirector.DangerCrowd * 3, 1f, false));
        Assert.Equal(1f, MusicDirector.Danger(0, 0f, false));
        Assert.Equal(0f, MusicDirector.Danger(0, MusicDirector.DangerLowHp, false));
        Assert.Equal(MusicDirector.DangerBoss, MusicDirector.Danger(0, 1f, true));
        Assert.Equal(1f, MusicDirector.Danger(MusicDirector.DangerCrowd, 1f, true)); // höchster Wert, keine Summe
    }

    [Fact]
    public void Gefahr_hebt_Funk_duckt()
    {
        Assert.Equal(0f, MusicDirector.GainDb(new MusicState()));
        Assert.Equal(MusicDirector.DangerBoostDb, MusicDirector.GainDb(new MusicState(Danger: 1f)));
        Assert.Equal(MusicDirector.DangerBoostDb + MusicDirector.DuckDb, MusicDirector.GainDb(new MusicState(Danger: 1f, ChefTalking: true)));
        Assert.Equal(0f, MusicDirector.GainDb(new MusicState(Danger: 1f, Paused: true)));
        Assert.Equal(0f, MusicDirector.GainDb(new MusicState(Danger: 1f, InMenu: true)));
        Assert.Equal(MusicDirector.DuckDb, MusicDirector.GainDb(new MusicState(InHof: true, ChefTalking: true)));
        Assert.True(MusicDirector.GainRate(0f, -6f) > MusicDirector.GainRate(0f, 2f)); // ducken schnell, anheben langsam
    }

    [Fact]
    public void Duell_hat_eigene_Stuecke_und_faellt_auf_den_Strand_zurueck()
    {
        var set = MusicCatalog.Duel;
        var kampf = MusicCatalog.Track(MusicCue.Stage1, set)!;
        Assert.Equal("duell_kampf", kampf.Id);
        Assert.Equal(156, kampf.Bpm);
        Assert.Equal("b1_strand_stufe1", MusicCatalog.FallbackOf(kampf, set)!.Id);
        Assert.Equal("duell_lobby", MusicCatalog.Track(MusicCue.Menu, set)!.Id);
        Assert.Equal("menu_titel", MusicCatalog.FallbackOf(MusicCatalog.Track(MusicCue.Menu, set)!, set)!.Id);
        var schluss = MusicCatalog.Track(MusicCue.Stage3, set)!;
        Assert.Equal("duell_schlussminute", schluss.Id);
        var s3 = MusicCatalog.FallbackOf(schluss, set)!;
        Assert.Equal("b1_strand_stufe3", s3.Id);
        Assert.Equal("b1_strand_stufe2", MusicCatalog.FallbackOf(s3, set)!.Id);
        Assert.Equal("duell_sieg", MusicCatalog.Track(MusicCue.ResultDelivered, set)!.Id);
        // Ohne eigenes Stück: der Cue des Strands.
        Assert.Equal("boss_krabbe", MusicCatalog.Track(MusicCue.Boss, set)!.Id);
    }

    [Fact]
    public void Zombiemeister_legt_Schurkenmusik_ueber_das_Biom()
    {
        var set = MusicCatalog.ZombieMaster(MusicCatalog.ForBiome(3));
        Assert.Equal("zm_meister_planung", MusicCatalog.Track(MusicCue.Stage1, set)!.Id);
        Assert.Equal("zm_meister_angriff", MusicCatalog.Track(MusicCue.Boss, set)!.Id);
        Assert.Equal("b3_garten_stufe1", MusicCatalog.FallbackOf(MusicCatalog.Track(MusicCue.Stage1, set)!, set)!.Id);
        Assert.Equal("boss_b3", MusicCatalog.FallbackOf(MusicCatalog.Track(MusicCue.Boss, set)!, set)!.Id);
        Assert.Equal("b3_garten_lieferstopp", MusicCatalog.Track(MusicCue.DeliveryStop, set)!.Id);
    }
}
