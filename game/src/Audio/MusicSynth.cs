using System;
using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Core.Audio;

namespace ZweiAmSteuer.Audio;

/// <summary>
/// Platzhalter-Musik aus dem Code (Aufgabe 3.14): vier Takte im Tempo und in der Tonart des Tracks, je Cue anders
/// dicht (Stufe 1 nur Bass und Kick, Stufe 3 mit Arpeggio, Boss mit Achtel-Bass). Läuft, solange für einen Cue
/// keine Datei unter <c>res://audio/music/</c> liegt, und hält damit Takt-Sync und Übergänge testbar.
/// </summary>
public static class MusicSynth
{
    private const int Rate = 22050;
    private static readonly Dictionary<string, AudioStreamWav> s_cache = new();

    public static AudioStreamWav For(MusicTrack track, MusicCue cue)
    {
        string key = $"{track.Id}:{cue}";
        if (s_cache.TryGetValue(key, out var s)) return s;
        s = Build(track, cue);
        s_cache[key] = s;
        return s;
    }

    private static AudioStreamWav Build(MusicTrack track, MusicCue cue)
    {
        var clock = track.Clock;
        int bars = 4;
        int total = (int)(clock.SecondsPerBar * bars * Rate);
        var buf = new float[total];
        double beat = clock.SecondsPerBeat;
        // Akkordfolge: Moll i–VI–III–VII, Dur I–V–vi–IV (Halbtöne über dem Grundton).
        int[] prog = track.Minor ? new[] { 0, 8, 3, 10 } : new[] { 0, 7, 9, 5 };
        int[] chord = track.Minor ? new[] { 0, 3, 7 } : new[] { 0, 4, 7 };
        bool calm = cue is MusicCue.Menu or MusicCue.DeliveryStop or MusicCue.ResultWreck;

        for (int bar = 0; bar < bars; bar++)
        {
            float root = track.RootHz * Semi(prog[bar]);
            for (int b = 0; b < track.BeatsPerBar; b++)
            {
                double t0 = (bar * track.BeatsPerBar + b) * beat;
                // Schlagzeug
                if (!calm && (b % 2 == 0 || cue == MusicCue.Boss)) Kick(buf, t0);
                if (cue is MusicCue.Stage2 or MusicCue.Stage3 or MusicCue.Boss or MusicCue.Hof or MusicCue.ResultDelivered && b % 2 == 1) Snare(buf, t0);
                if (cue is MusicCue.Stage2 or MusicCue.Stage3 or MusicCue.Hof or MusicCue.Menu)
                    for (int h = 0; h < (cue == MusicCue.Stage3 ? 4 : 2); h++) Hat(buf, t0 + h * beat / (cue == MusicCue.Stage3 ? 4 : 2));
                // Bass
                if (cue == MusicCue.Boss) { Tone(buf, t0, beat * 0.45, root, 0.30f, square: true); Tone(buf, t0 + beat / 2, beat * 0.45, root, 0.30f, square: true); }
                else if (calm) { if (b % 2 == 0) Tone(buf, t0, beat * 1.8, root, 0.22f, square: false); }
                else Tone(buf, t0, beat * 0.8, b == 2 ? root * 1.5f : root, 0.26f, square: false);
                // Akkord bzw. Arpeggio (Glockenspiel-artig, eine Oktave höher)
                if (cue is MusicCue.Stage3 or MusicCue.ResultDelivered or MusicCue.Menu or MusicCue.DeliveryStop)
                    for (int n = 0; n < 2; n++)
                        Tone(buf, t0 + n * beat / 2, beat * 0.4, root * 4f * Semi(chord[(b * 2 + n) % 3]), 0.10f, square: false);
                if (cue == MusicCue.Boss && b == 0) Tone(buf, t0, beat * 2, root * 2f * Semi(6), 0.10f, square: true); // Tritonus: bedrohlich, aber albern
            }
        }

        var data = new byte[total * 2];
        for (int i = 0; i < total; i++)
        {
            short v = (short)(Math.Clamp(buf[i], -1f, 1f) * 12000);
            data[i * 2] = (byte)(v & 0xFF);
            data[i * 2 + 1] = (byte)((v >> 8) & 0xFF);
        }
        return new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Rate, Stereo = false, Data = data,
            LoopMode = AudioStreamWav.LoopModeEnum.Forward, LoopBegin = 0, LoopEnd = total,
        };
    }

    private static float Semi(int n) => MathF.Pow(2f, n / 12f);

    private static void Tone(float[] buf, double start, double len, float hz, float amp, bool square)
    {
        int s0 = (int)(start * Rate), n = (int)(len * Rate);
        for (int k = 0; k < n && s0 + k < buf.Length; k++)
        {
            float t = k / (float)Rate;
            float env = Math.Min(1f, k / 80f) * MathF.Exp(-3f * k / n);
            float w = square ? MathF.Sign(MathF.Sin(MathF.Tau * hz * t)) * 0.6f : MathF.Sin(MathF.Tau * hz * t);
            buf[s0 + k] += w * env * amp;
        }
    }

    private static void Kick(float[] buf, double start)
    {
        int s0 = (int)(start * Rate), n = Rate / 8;
        for (int k = 0; k < n && s0 + k < buf.Length; k++)
        {
            float t = k / (float)Rate;
            float hz = 110f * MathF.Exp(-t * 30f) + 45f;
            buf[s0 + k] += MathF.Sin(MathF.Tau * hz * t) * MathF.Exp(-t * 18f) * 0.5f;
        }
    }

    private static void Snare(float[] buf, double start) => Noise(buf, start, Rate / 10, 0.22f, 22f, (int)(start * 1000));

    private static void Hat(float[] buf, double start) => Noise(buf, start, Rate / 40, 0.07f, 90f, (int)(start * 977));

    private static void Noise(float[] buf, double start, int n, float amp, float decay, int seed)
    {
        var rng = new Random(seed);
        int s0 = (int)(start * Rate);
        for (int k = 0; k < n && s0 + k < buf.Length; k++)
            buf[s0 + k] += ((float)rng.NextDouble() * 2f - 1f) * MathF.Exp(-k / (float)Rate * decay) * amp;
    }
}
