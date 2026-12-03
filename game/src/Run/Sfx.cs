using System;
using System.Collections.Generic;
using Godot;

namespace ZweiAmSteuer.Run;

public enum SfxId
{
    LevelUp,
    CardLock,
    TeamSpirit,
    Veto,
    StopOpen,
    Delivered,
    Missed,
    Special,
    Swap,
    Horn,
    TimerTick,
    RunDone,
    Explosion,
    Radio,
    Overheat,
    ReloadWindow,
    PerfectReload,
    Jam,
}

/// <summary>
/// Platzhalter-Töne (Aufgabe 1.17): kurze Rechteck-/Sinus-Melodien, im Code erzeugt. Echte SFX kommen später
/// per Skript (GDD 15.5). Läuft auch auf dem Gast, weil die Auslöser aus dem gemeinsamen Zustand kommen.
/// </summary>
public partial class Sfx : Node
{
    private const int Rate = 22050;
    private readonly Dictionary<SfxId, AudioStreamWav> _streams = new();
    private readonly AudioStreamPlayer[] _players = new AudioStreamPlayer[6];
    private int _next;

    public override void _Ready()
    {
        for (int i = 0; i < _players.Length; i++)
        {
            _players[i] = new AudioStreamPlayer { VolumeDb = -12f };
            AddChild(_players[i]);
        }
        _streams[SfxId.LevelUp] = Tones((523, 0.08f), (659, 0.08f), (784, 0.12f));
        _streams[SfxId.CardLock] = Tones((392, 0.06f), (784, 0.1f));
        _streams[SfxId.TeamSpirit] = Tones((523, 0.07f), (659, 0.07f), (784, 0.07f), (1047, 0.2f));
        _streams[SfxId.Veto] = Tones((220, 0.08f), (165, 0.15f));
        _streams[SfxId.StopOpen] = Tones((880, 0.06f), (0, 0.04f), (880, 0.06f));
        _streams[SfxId.Delivered] = Tones((659, 0.08f), (784, 0.08f), (988, 0.08f), (1319, 0.25f));
        _streams[SfxId.Missed] = Tones((330, 0.15f), (247, 0.15f), (196, 0.3f));
        _streams[SfxId.Special] = Tones((1047, 0.05f), (1319, 0.05f), (1568, 0.05f), (2093, 0.3f));
        _streams[SfxId.Swap] = Tones((440, 0.05f), (660, 0.08f));
        _streams[SfxId.Horn] = Tones((587, 0.12f), (494, 0.16f));
        _streams[SfxId.TimerTick] = Tones((1200, 0.03f));
        _streams[SfxId.RunDone] = Tones((523, 0.12f), (523, 0.12f), (784, 0.4f));
        _streams[SfxId.Radio] = Tones((1400, 0.03f), (0, 0.02f), (1400, 0.03f), (0, 0.02f), (1700, 0.05f));
        _streams[SfxId.Explosion] = Tones((110, 0.06f), (82, 0.08f), (62, 0.14f));
        _streams[SfxId.Overheat] = Tones((600, 0.05f), (420, 0.07f), (300, 0.12f));
        _streams[SfxId.ReloadWindow] = Tones((1800, 0.04f));
        _streams[SfxId.PerfectReload] = Tones((880, 0.04f), (1320, 0.06f));
        _streams[SfxId.Jam] = Tones((160, 0.08f), (0, 0.03f), (160, 0.1f));
    }

    public void Play(SfxId id)
    {
        if (!_streams.TryGetValue(id, out var s)) return;
        var p = _players[_next];
        _next = (_next + 1) % _players.Length;
        p.Stream = s;
        p.Play();
    }

    private static AudioStreamWav Tones(params (float hz, float sec)[] notes)
    {
        int total = 0;
        foreach (var n in notes) total += (int)(n.sec * Rate);
        var data = new byte[total * 2];
        int i = 0;
        foreach (var (hz, sec) in notes)
        {
            int len = (int)(sec * Rate);
            for (int k = 0; k < len; k++, i++)
            {
                float env = Math.Min(1f, Math.Min(k / 200f, (len - k) / 400f));
                float t = k / (float)Rate;
                // Rechteck mit etwas Sinus: klingt nach Eiswagen-Bimmel aus dem Spielzeugladen.
                float v = hz <= 0 ? 0f : 0.6f * MathF.Sign(MathF.Sin(MathF.Tau * hz * t)) * 0.4f + 0.6f * MathF.Sin(MathF.Tau * hz * t);
                short sample = (short)(v * env * 9000);
                data[i * 2] = (byte)(sample & 0xFF);
                data[i * 2 + 1] = (byte)((sample >> 8) & 0xFF);
            }
        }
        return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Rate, Stereo = false, Data = data };
    }
}
