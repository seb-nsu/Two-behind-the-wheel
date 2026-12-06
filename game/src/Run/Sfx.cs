using System;
using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Audio;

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
    RamHit,
    SoftServe,
    /// <summary>Gegner platzt (Schuss, Explosion, Haken).</summary>
    Pop,
}

/// <summary>
/// Retro-SFX (Aufgabe 3.13): lädt die per <c>tools/sfx/sfx.py</c> erzeugten WAVs aus <c>res://assets/sfx/</c>
/// (Name = SfxId in snake_case). Fehlt eine Datei, spielt ein im Code erzeugter Platzhalter-Ton (Aufgabe 1.17). Läuft auch auf dem Gast, weil die Auslöser aus dem gemeinsamen Zustand kommen.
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
            _players[i] = new AudioStreamPlayer { VolumeDb = -12f, Bus = AudioSettings.SfxBus };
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
        _streams[SfxId.RamHit] = Tones((120, 0.06f));
        _streams[SfxId.SoftServe] = Tones((700, 0.03f));
        _streams[SfxId.Pop] = Tones((1300, 0.018f), (1900, 0.03f));

        foreach (SfxId id in Enum.GetValues<SfxId>())
        {
            string path = $"res://assets/sfx/{SnakeCase(id.ToString())}.wav";
            if (ResourceLoader.Exists(path) && GD.Load<AudioStream>(path) is AudioStreamWav wav) { _streams[id] = wav; LoadedFiles++; }
        }
        // Häufige Töne bekommen eigene Spieler, damit sie die Melodien nicht abschneiden.
        _shotPlayer = new AudioStreamPlayer { VolumeDb = -24f, Bus = AudioSettings.SfxBus, Stream = _streams[SfxId.SoftServe] };
        _ramPlayer = new AudioStreamPlayer { VolumeDb = -14f, Bus = AudioSettings.SfxBus, Stream = _streams[SfxId.RamHit] };
        _popPlayer = new AudioStreamPlayer { VolumeDb = -20f, Bus = AudioSettings.SfxBus, Stream = _streams[SfxId.Pop] };
        AddChild(_popPlayer);
        AddChild(_shotPlayer);
        AddChild(_ramPlayer);
    }

    private AudioStreamPlayer _shotPlayer = null!, _ramPlayer = null!, _popPlayer = null!;
    private readonly RandomNumberGenerator _rng = new() { Seed = 11 };

    /// <summary>Tonhöhe des Ramm-Tons; steigt während einer Ramm-Kette (Main.Feel).</summary>
    public float RamPitch { get; set; } = 1f;

    /// <summary>Wie viele Töne aus WAV-Dateien kommen (Rest: Platzhalter).</summary>
    public int LoadedFiles { get; private set; }

    public static string SnakeCase(string name)
    {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < name.Length; i++)
        {
            if (i > 0 && char.IsUpper(name[i])) sb.Append('_');
            sb.Append(char.ToLowerInvariant(name[i]));
        }
        return sb.ToString();
    }

    /// <summary>
    /// Musikalische Töne (Fanfaren, Level-up) fallen auf das nächste Sechzehntel der Musik (Aufgabe 3.14, Takt-Sync);
    /// die Wartezeit ist höchstens ein Sechzehntel (bei 168 BPM 89 ms). Treffer, Schüsse und Warnungen kommen sofort.
    /// </summary>
    public static bool IsMusical(SfxId id) => id is SfxId.LevelUp or SfxId.TeamSpirit or SfxId.Delivered or SfxId.Special
        or SfxId.RunDone or SfxId.StopOpen or SfxId.PerfectReload;

    private readonly List<(double at, SfxId id)> _queued = new();
    private double _clock;

    /// <summary>Wie viele Töne auf den Takt verschoben wurden (für Tests).</summary>
    public int Quantized { get; private set; }

    public override void _Process(double delta)
    {
        _clock += delta;
        for (int i = _queued.Count - 1; i >= 0; i--)
        {
            if (_queued[i].at > _clock) continue;
            var id = _queued[i].id;
            _queued.RemoveAt(i);
            PlayNow(id);
        }
    }

    public void Play(SfxId id)
    {
        if (IsMusical(id) && MusicPlayer.Current is { } music)
        {
            double wait = music.QuantizeDelay();
            if (wait > 0.005)
            {
                _queued.Add((_clock + wait, id));
                Quantized++;
                return;
            }
        }
        PlayNow(id);
    }

    private void PlayNow(SfxId id)
    {
        if (id == SfxId.SoftServe) { _shotPlayer.Play(); return; }
        if (id == SfxId.RamHit) { if (!_ramPlayer.Playing || _ramPlayer.GetPlaybackPosition() > 0.06f) { _ramPlayer.PitchScale = RamPitch; _ramPlayer.Play(); } return; }
        if (id == SfxId.Pop) { _popPlayer.PitchScale = 0.85f + _rng.Randf() * 0.4f; _popPlayer.Play(); return; }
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
