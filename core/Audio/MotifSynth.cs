using System;

namespace ZweiAmSteuer.Core.Audio;

/// <summary>
/// Klang des Leitmotivs ohne Godot: rechnet die Töne einer <see cref="MotifVariant"/> in Abtastwerte (Mono, −1 bis 1).
/// Glockenspiel und Spieluhr mit unharmonischen Obertönen und Ausklang, der Boss mit verstimmtem Rechteck und
/// Sägezahn, Übersteuerung, Tiefpass und grober Auflösung, der Sieg mit Glockenspiel über einer weichen Fläche. <c>Sfx</c> macht daraus WAV-Ströme,
/// <c>tools/Leitmotiv</c> Hörproben.
/// </summary>
public static class MotifSynth
{
    /// <summary>Nachklang nach dem letzten Ton (s).</summary>
    public const float Tail = 0.8f;

    /// <summary>Lautester Wert nach dem Angleichen.</summary>
    public const float Peak = 0.9f;

    public static float[] Render(MotifVariant v, float tonicHz = Leitmotiv.DefaultTonic, int rate = 22050)
    {
        var notes = Leitmotiv.Notes(v, tonicHz);
        float end = 0f;
        foreach (var n in notes) end = MathF.Max(end, n.Start + n.Duration);
        var buf = new float[(int)((end + Tail) * rate)];
        foreach (var n in notes) AddNote(buf, n, rate);
        if (v == MotifVariant.Boss)
        {
            // Dunkel statt kreischend: Tiefpass vor der groben Auflösung.
            LowPass(buf, 900f, rate);
            LowPass(buf, 900f, rate);
            Crush(buf, 32f);
        }
        Normalize(buf, Peak * Leitmotiv.Spec(v).Level);
        return buf;
    }

    /// <summary>Wie lange ein Ton nach seinem Ende noch klingt (s).</summary>
    private static float Ring(MotifTimbre t) => t switch
    {
        MotifTimbre.Bell => 0.7f,
        MotifTimbre.MusicBox => 0.6f,
        MotifTimbre.Pad => 0.4f,
        _ => 0.08f,
    };

    private static void AddNote(float[] buf, MotifNote n, int rate)
    {
        int start = (int)(n.Start * rate);
        int len = (int)((n.Duration + Ring(n.Timbre) / Math.Max(0.1f, n.Decay)) * rate);
        for (int k = 0; k < len; k++)
        {
            int i = start + k;
            if (i >= buf.Length) break;
            float t = k / (float)rate;
            // Phase mit Gleiten: f(t) = f0 · (1 − g·t) → Phase = 2π f0 (t − g t²/2).
            float tg = t - n.Glide * t * t * 0.5f;
            float ph = MathF.Tau * n.Hz * tg;
            buf[i] += n.Gain * Voice(n.Timbre, ph, t * n.Decay, t, n.Duration);
        }
    }

    /// <summary>Abtastwert einer Stimme; <paramref name="t"/> ist die Zeit für den Ausklang (mit Decay gestreckt), <paramref name="tr"/> die echte.</summary>
    private static float Voice(MotifTimbre timbre, float ph, float t, float tr, float dur)
    {
        switch (timbre)
        {
            case MotifTimbre.Bell:
            {
                // Glockenspiel: Teiltöne bei 1, 2,76 und 5,40 (Metallstab), höhere klingen schneller ab.
                float a = Attack(t, 0.002f);
                return a * (MathF.Sin(ph) * MathF.Exp(-3.2f * t)
                    + 0.35f * MathF.Sin(2.76f * ph) * MathF.Exp(-7f * t)
                    + 0.12f * MathF.Sin(5.40f * ph) * MathF.Exp(-12f * t));
            }
            case MotifTimbre.MusicBox:
            {
                // Spieluhr-Zunge: kurzer Anschlag mit drittem Teilton, dann reiner Ausklang.
                float a = Attack(t, 0.001f);
                return a * (MathF.Sin(ph) * MathF.Exp(-2.6f * t)
                    + 0.28f * MathF.Sin(3f * ph) * MathF.Exp(-9f * t)
                    + 0.1f * MathF.Sin(4.2f * ph) * MathF.Exp(-16f * t));
            }
            case MotifTimbre.Distorted:
            {
                // Grundton mit etwas Rechteck und Sägezahn und Unteroktave, übersteuert, mit langsamem Pulsieren.
                float vib = 1f + 0.003f * MathF.Sin(MathF.Tau * 4f * tr);
                float p = ph * vib;
                float sq = MathF.Sin(p) >= 0f ? 1f : -1f;
                float saw = 2f * Frac(p / MathF.Tau) - 1f;
                float x = 0.7f * MathF.Sin(p) + 0.3f * sq + 0.25f * saw + 0.5f * MathF.Sin(0.5f * p);
                float throb = 0.85f + 0.15f * MathF.Sin(MathF.Tau * 3f * tr);
                return Sustain(tr, dur, 0.02f, 0.12f) * throb * MathF.Tanh(2.2f * x) * 0.6f;
            }
            default:
            {
                // Fläche: Sinus mit zwei leisen Obertönen, weicher Einsatz und langer Ausklang.
                float x = MathF.Sin(ph) + 0.25f * MathF.Sin(2f * ph) + 0.08f * MathF.Sin(3f * ph);
                return Sustain(tr, dur, 0.06f, 0.4f) * x * 0.6f;
            }
        }
    }

    private static float Attack(float t, float a) => t < a ? t / a : 1f;

    /// <summary>Hüllkurve mit Einsatz <paramref name="a"/>, Haltephase bis zum Ende des Tons und Ausklang <paramref name="r"/>.</summary>
    private static float Sustain(float t, float dur, float a, float r)
    {
        if (t < a) return t / a;
        if (t <= dur) return 1f;
        return MathF.Max(0f, 1f - (t - dur) / r);
    }

    private static float Frac(float x) => x - MathF.Floor(x);

    /// <summary>Einfacher Tiefpass erster Ordnung.</summary>
    private static void LowPass(float[] buf, float cutoff, int rate)
    {
        float a = 1f - MathF.Exp(-MathF.Tau * cutoff / rate);
        float y = 0f;
        for (int i = 0; i < buf.Length; i++) { y += a * (buf[i] - y); buf[i] = y; }
    }

    /// <summary>Grobe Auflösung (Bitcrusher) für den verzerrten Boss-Klang.</summary>
    private static void Crush(float[] buf, float levels)
    {
        float max = MaxAbs(buf);
        if (max <= 0f) return;
        for (int i = 0; i < buf.Length; i++) buf[i] = MathF.Round(buf[i] / max * levels) / levels * max;
    }

    public static float MaxAbs(float[] buf)
    {
        float m = 0f;
        foreach (float x in buf) m = MathF.Max(m, MathF.Abs(x));
        return m;
    }

    private static void Normalize(float[] buf, float peak)
    {
        float m = MaxAbs(buf);
        if (m <= 0f) return;
        float g = peak / m;
        for (int i = 0; i < buf.Length; i++) buf[i] *= g;
    }

    /// <summary>16-Bit-PCM (Little Endian) für Godot-WAV-Ströme und Hörproben, mit Lautstärke <paramref name="gain"/>.</summary>
    public static byte[] ToPcm16(float[] buf, float gain = 1f)
    {
        var data = new byte[buf.Length * 2];
        for (int i = 0; i < buf.Length; i++)
        {
            short s = (short)Math.Clamp((int)MathF.Round(buf[i] * gain * 32767f), short.MinValue, short.MaxValue);
            data[i * 2] = (byte)(s & 0xFF);
            data[i * 2 + 1] = (byte)((s >> 8) & 0xFF);
        }
        return data;
    }

    /// <summary>Vollständige WAV-Datei (Mono, 16 Bit) für Hörproben.</summary>
    public static byte[] ToWav(float[] buf, int rate, float gain = 1f)
    {
        var pcm = ToPcm16(buf, gain);
        var wav = new byte[44 + pcm.Length];
        void Str(int at, string s) { for (int i = 0; i < s.Length; i++) wav[at + i] = (byte)s[i]; }
        void I32(int at, int v) => BitConverter.GetBytes(v).CopyTo(wav, at);
        void I16(int at, short v) => BitConverter.GetBytes(v).CopyTo(wav, at);
        Str(0, "RIFF"); I32(4, 36 + pcm.Length); Str(8, "WAVE");
        Str(12, "fmt "); I32(16, 16); I16(20, 1); I16(22, 1); I32(24, rate); I32(28, rate * 2); I16(32, 2); I16(34, 16);
        Str(36, "data"); I32(40, pcm.Length);
        pcm.CopyTo(wav, 44);
        return wav;
    }
}
