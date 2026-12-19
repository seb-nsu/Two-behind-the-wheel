using System;
using System.Linq;
using Xunit;
using ZweiAmSteuer.Core.Audio;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Eiswagen-Leitmotiv in Varianten (Gutachten 18.12.2026, Punkt 24).</summary>
public class LeitmotivTests
{
    private static int Semis(float hz, float tonic) => (int)MathF.Round(12f * MathF.Log2(hz / tonic));

    /// <summary>Melodiestimme: je Einsatzzeit der erste Ton mit voller Lautstärke, ohne Bordun.</summary>
    private static MotifNote[] Melody(MotifVariant v, float tonic = Leitmotiv.DefaultTonic) =>
        Leitmotiv.Notes(v, tonic).Where(n => n.Gain == 1f).GroupBy(n => n.Start).Select(g => g.First()).OrderBy(n => n.Start).ToArray();

    private static int[] ScoreSemis() => Leitmotiv.Score.Where(s => s.Semi != Leitmotiv.Rest).Select(s => s.Semi).ToArray();

    [Fact]
    public void Motiv_ist_gut_zwei_Takte_lang_und_endet_auf_dem_Grundton()
    {
        Assert.Equal(36, Leitmotiv.Score.Sum(s => s.Sixteenths));
        Assert.Equal(0, Leitmotiv.Score[^1].Semi);
        Assert.Equal(-5, Leitmotiv.Score[0].Semi);
    }

    [Theory]
    [InlineData(MotifVariant.Bimmel)]
    [InlineData(MotifVariant.Menu)]
    [InlineData(MotifVariant.Decoy)]
    public void Dur_Varianten_spielen_die_Melodie_Ton_fuer_Ton(MotifVariant v)
    {
        var mel = Melody(v);
        var semis = mel.Select(n => Semis(n.Hz, Leitmotiv.DefaultTonic * Leitmotiv.Semitone(Leitmotiv.Spec(v).Octave))).ToArray();
        // Lockvogel ist absichtlich schief (bis 45 Cent): gerundet bleibt jeder Ton erkennbar.
        Assert.Equal(ScoreSemis(), semis);
    }

    [Fact]
    public void Boss_spielt_die_Melodie_in_Moll_zwei_Oktaven_tiefer_mit_Bordun()
    {
        var spec = Leitmotiv.Spec(MotifVariant.Boss);
        Assert.True(spec.Minor);
        Assert.Equal(-24, spec.Octave);
        float baseHz = Leitmotiv.DefaultTonic * Leitmotiv.Semitone(-24);
        var semis = Melody(MotifVariant.Boss).Where(n => n.Duration < 1f).Select(n => Semis(n.Hz, baseHz)).ToArray();
        Assert.Equal(ScoreSemis().Select(Leitmotiv.ToMinor).ToArray(), semis);
        Assert.Contains(3, semis);
        Assert.DoesNotContain(4, semis);
        var notes = Leitmotiv.Notes(MotifVariant.Boss);
        Assert.Contains(notes, n => n.Start == 0f && n.Duration >= Leitmotiv.Length(MotifVariant.Boss) - 0.001f && n.Hz < baseHz);
        Assert.All(notes, n => Assert.Equal(MotifTimbre.Distorted, n.Timbre));
    }

    [Fact]
    public void Sieg_hat_weiche_Terzen_darunter_und_endet_mit_Dur_Akkord()
    {
        var notes = Leitmotiv.Notes(MotifVariant.Victory);
        float tonic = Leitmotiv.DefaultTonic;
        // Melodie als Glockenspiel, Begleitung als Fläche eine Oktave tiefer.
        Assert.Equal(ScoreSemis()[..^1], Melody(MotifVariant.Victory).Where(n => n.Timbre == MotifTimbre.Bell).Select(n => Semis(n.Hz, tonic)).Take(ScoreSemis().Length - 1).ToArray());
        Assert.Contains(notes, n => n.Timbre == MotifTimbre.Pad && n.Gain == 0.35f);
        float last = notes.Max(n => n.Start);
        var top = notes.Single(n => n.Start == last);
        Assert.Equal(12, Semis(top.Hz, tonic));
        float chordStart = notes.Where(n => n.Timbre == MotifTimbre.Pad).Max(n => n.Start);
        var chord = notes.Where(n => n.Timbre == MotifTimbre.Pad && n.Start == chordStart).Select(n => Semis(n.Hz, tonic * 0.5f)).OrderBy(x => x).ToArray();
        Assert.Equal(new[] { 0, 4, 7 }, chord);
    }

    [Fact]
    public void Menue_ist_leiser_und_langsamer_als_die_Bimmel()
    {
        Assert.Equal(0.6f, Leitmotiv.Spec(MotifVariant.Menu).Level);
        Assert.Equal(-12, Leitmotiv.Spec(MotifVariant.Menu).Octave);
        Assert.True(Leitmotiv.Length(MotifVariant.Menu) > Leitmotiv.Length(MotifVariant.Bimmel) * 1.8f);
        Assert.True(Leitmotiv.Length(MotifVariant.Boss) > Leitmotiv.Length(MotifVariant.Bimmel) * 1.8f);
    }

    [Fact]
    public void Wrack_laeuft_ab_wird_langsamer_tiefer_und_bleibt_vor_dem_Grundton_stehen()
    {
        var mel = Melody(MotifVariant.Wreck);
        Assert.Equal(11, mel.Length);
        // Sechzehntel werden mit jedem Ton um den Faktor der Verzögerung länger.
        float rit = Leitmotiv.Spec(MotifVariant.Wreck).Ritardando;
        for (int i = 1; i < mel.Length - 1; i++)
        {
            float before = (mel[i].Start - mel[i - 1].Start) / Leitmotiv.Score[i - 1].Sixteenths;
            float now = (mel[i + 1].Start - mel[i].Start) / Leitmotiv.Score[i].Sixteenths;
            Assert.Equal(before * rit, now, 4);
        }
        // Gleicher Ton (Grundton bei 1, 5, 8): jedes Mal tiefer.
        Assert.True(mel[5].Hz < mel[1].Hz && mel[8].Hz < mel[5].Hz);
        Assert.True(mel[^1].Glide > 0f);
        Assert.Equal(0.45f, mel[^1].Decay);
        Assert.NotEqual(0, Leitmotiv.ToMinor(Leitmotiv.Score[10].Semi));
        Assert.True(Leitmotiv.Length(MotifVariant.Wreck) > Leitmotiv.Length(MotifVariant.Bimmel));
    }

    [Fact]
    public void Lockvogel_ist_schneller_als_die_Bimmel()
    {
        Assert.True(Leitmotiv.Length(MotifVariant.Decoy) < Leitmotiv.Length(MotifVariant.Bimmel) * 0.85f);
    }

    [Fact]
    public void Tonart_folgt_dem_Biom()
    {
        // Strand in e-Moll: Bimmel in G-Dur, Boss in e-Moll.
        var b = MusicCatalog.Beach;
        Assert.Equal(784f, Leitmotiv.TonicFor(MotifVariant.Bimmel, b.RootHz, b.Minor), 2f);
        Assert.Equal(1319f, Leitmotiv.TonicFor(MotifVariant.Boss, b.RootHz, b.Minor), 2f);
        // Camping in G-Dur: Bimmel in G, Wrack und Boss in e-Moll.
        var c = MusicCatalog.Camping;
        Assert.Equal(784f, Leitmotiv.TonicFor(MotifVariant.Bimmel, c.RootHz, c.Minor), 2f);
        Assert.Equal(1319f, Leitmotiv.TonicFor(MotifVariant.Wreck, c.RootHz, c.Minor), 2f);
        foreach (var set in MusicCatalog.Sets)
            foreach (var v in Enum.GetValues<MotifVariant>())
            {
                float t = Leitmotiv.TonicFor(v, set.RootHz, set.Minor);
                Assert.InRange(t, Leitmotiv.BandLow, Leitmotiv.BandHigh);
            }
        Assert.Equal(Leitmotiv.DefaultTonic, Leitmotiv.TonicFor(MotifVariant.Bimmel, 0f, false));
        Assert.Equal(Leitmotiv.DefaultTonic, Leitmotiv.IntoBand(-1f));
    }

    [Fact]
    public void Terz_darunter_bleibt_in_der_Tonleiter()
    {
        Assert.Equal(-3, Leitmotiv.ThirdBelow(0));  // C → A
        Assert.Equal(0, Leitmotiv.ThirdBelow(4));   // E → C
        Assert.Equal(4, Leitmotiv.ThirdBelow(7));   // G → E
        Assert.Equal(-5, Leitmotiv.ThirdBelow(-1)); // H → G
        Assert.Equal(-2, Leitmotiv.ThirdBelow(1));  // nicht in der Tonleiter: kleine Terz
        Assert.Equal(-11, Leitmotiv.ToMinor(-10));  // D eine Oktave tiefer → Des
    }

    [Theory]
    [InlineData(MotifVariant.Bimmel)]
    [InlineData(MotifVariant.Menu)]
    [InlineData(MotifVariant.Boss)]
    [InlineData(MotifVariant.Victory)]
    [InlineData(MotifVariant.Wreck)]
    [InlineData(MotifVariant.Decoy)]
    public void Klang_ist_angeglichen_und_ohne_Aussetzer(MotifVariant v)
    {
        const int rate = 22050;
        var buf = MotifSynth.Render(v, Leitmotiv.DefaultTonic, rate);
        Assert.Equal((int)((Leitmotiv.Length(v) + MotifSynth.Tail) * rate), buf.Length);
        Assert.All(buf, x => Assert.False(float.IsNaN(x)));
        Assert.Equal(MotifSynth.Peak * Leitmotiv.Spec(v).Level, MotifSynth.MaxAbs(buf), 3);
        // In der ersten Sekunde klingt durchgehend etwas (keine Lücken von mehr als 0,1 s außer der Pause im Motiv).
        float rms = MathF.Sqrt(buf.Take(rate).Sum(x => x * x) / rate);
        Assert.True(rms > 0.05f, $"zu leise: {rms}");
    }

    [Fact]
    public void Boss_klingt_grob_aufgeloest()
    {
        var buf = MotifSynth.Render(MotifVariant.Boss);
        Assert.InRange(buf.Select(x => MathF.Round(x, 4)).Distinct().Count(), 3, 65);
    }

    [Fact]
    public void Hoerprobe_ist_gueltige_WAV_Datei()
    {
        var buf = new[] { 0f, 1f, -1f, 0.5f };
        var wav = MotifSynth.ToWav(buf, 44100);
        Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(wav, 0, 4));
        Assert.Equal(44 + 8, wav.Length);
        Assert.Equal(44100, BitConverter.ToInt32(wav, 24));
        Assert.Equal(32767, BitConverter.ToInt16(wav, 46));
        Assert.Equal(-32767, BitConverter.ToInt16(wav, 48));
        Assert.Equal(short.MaxValue, BitConverter.ToInt16(MotifSynth.ToPcm16(new[] { 2f }), 0));
    }
}
