using System;
using Godot;
using ZweiAmSteuer.Core.Audio;

namespace ZweiAmSteuer.Audio;

/// <summary>
/// Musik-Spieler (Aufgabe 3.14). Hängt an der bleibenden Hauptszene <c>Game</c> und läuft über Neustarts weiter.
/// Jedes Bild fragt er den laufenden Run nach dem Zustand (<see cref="Source"/>), wählt per
/// <see cref="MusicDirector"/> den Cue und blendet über zwei Spieler über: Stufen und Lieferstopp am nächsten Takt,
/// Boss am nächsten Schlag, Menü, Hof und Rundenende sofort. Kartenwahl und Pause klingen dumpf (Tiefpass, 85 %
/// Tempo). Die Takt-Uhr (<see cref="Clock"/>, <see cref="Position"/>) dient Effekten im Takt.
/// <para>Dateien: <c>res://audio/music/&lt;track-id&gt;.ogg</c> wie in MUSIKLISTE; fehlt eine, greift die
/// Rückfall-Kette aus <see cref="MusicCatalog"/>, am Ende der Code-Platzhalter aus <see cref="MusicSynth"/>.</para>
/// </summary>
public partial class MusicPlayer : Node
{
    public const string MusicDir = "res://audio/music/";
    private const float Silent = -60f;

    private readonly AudioStreamPlayer[] _players = new AudioStreamPlayer[2];
    private int _active;
    private Tween? _fade;
    private double _pendingIn = -1;
    private MusicCue _pendingCue;
    private float _muffle; // 0 offen, 1 dumpf

    public static MusicPlayer? Current { get; private set; }

    /// <summary>Liefert den Zustand des laufenden Runs; ohne Run bleibt die Musik, wie sie ist.</summary>
    public Func<MusicState>? Source { get; set; }

    /// <summary>Musikrahmen des aktuellen Bioms.</summary>
    public MusicSet Biome { get; set; } = MusicCatalog.Beach;

    /// <summary>Cue, der gerade zu hören ist (bzw. in den gerade geblendet wird).</summary>
    public MusicCue Playing { get; private set; }

    /// <summary>Cue, den der Zustand verlangt (kann noch auf den nächsten Takt warten).</summary>
    public MusicCue Wanted { get; private set; }

    /// <summary>Track, der gerade läuft, und ob er aus einer Datei kommt.</summary>
    public MusicTrack? Track { get; private set; }
    public bool FromFile { get; private set; }

    /// <summary>Takt-Uhr des laufenden Tracks.</summary>
    public BeatClock Clock => Track?.Clock ?? new BeatClock(120);

    /// <summary>Wiedergabeposition des aktiven Spielers (s), um die Ausgabe-Latenz bereinigt.</summary>
    public double Position
    {
        get
        {
            var p = _players[_active];
            if (!p.Playing) return 0;
            double pos = p.GetPlaybackPosition() + AudioServer.GetTimeSinceLastMix() - AudioServer.GetOutputLatency();
            return Math.Max(0, pos);
        }
    }

    /// <summary>Puls im Takt (1 auf dem Schlag, fällt bis zum nächsten ab); 0 ohne Musik.</summary>
    public static float Pulse => Current is { Track: not null } m && m._players[m._active].Playing ? m.Clock.Pulse(m.Position) : 0f;

    /// <summary>Wie viele Schläge seit dem Programmstart gezählt wurden (für Tests und Effekte).</summary>
    public long BeatsSeen { get; private set; }
    private long _lastBeat = -1;

    /// <summary>Feuert auf jedem Schlag der laufenden Musik.</summary>
    public event Action<long>? Beat;

    public override void _EnterTree() => Current = this;

    public override void _ExitTree()
    {
        if (Current == this) Current = null;
    }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; // auch während einer Engine-Pause weiter
        for (int i = 0; i < 2; i++)
        {
            _players[i] = new AudioStreamPlayer { Bus = AudioSettings.MusicBus, VolumeDb = Silent, Name = $"Musik{i}" };
            AddChild(_players[i]);
        }
    }

    public override void _Process(double delta)
    {
        if (Source == null) return;
        var state = Source();
        var cue = MusicDirector.Pick(state);
        Wanted = cue;
        UpdateMuffle(MusicDirector.Muffled(state), MusicDirector.Tempo(state), delta);
        UpdateGain(MusicDirector.GainDb(state), delta);
        CountBeats();

        if (cue == Playing && _pendingIn < 0) return;
        if (_pendingIn >= 0)
        {
            if (cue != _pendingCue) Schedule(cue); // Zustand hat sich in der Wartezeit erneut geändert
            _pendingIn -= delta * _players[_active].PitchScale;
            if (_pendingIn <= 0) StartCue(_pendingCue);
            return;
        }
        Schedule(cue);
    }

    /// <summary>Wechsel sofort ausführen (Tests, Szenenwechsel).</summary>
    public void Jump(MusicCue cue) => StartCue(cue);

    /// <summary>
    /// Verzögerung für einen musikalischen Effekt, damit er auf das nächste Sechzehntel fällt (höchstens ein
    /// Sechzehntel, Reaktion geht vor). 0 ohne Musik.
    /// </summary>
    public double QuantizeDelay()
    {
        if (Track == null || !_players[_active].Playing) return 0;
        var c = Clock;
        return c.QuantizeDelay(Position, 0.25, c.SecondsPerBeat / 4) / Math.Max(0.1f, _players[_active].PitchScale);
    }

    private void Schedule(MusicCue cue)
    {
        var kind = MusicDirector.SwitchFor(Playing, cue);
        double wait = kind switch
        {
            MusicSwitch.NextBar => Clock.UntilNextBar(Position),
            MusicSwitch.NextBeat => Clock.UntilNextBeat(Position),
            _ => 0,
        };
        if (Track == null || !_players[_active].Playing) wait = 0;
        _pendingCue = cue;
        _pendingIn = wait;
        if (wait <= 0) StartCue(cue);
    }

    private void StartCue(MusicCue cue)
    {
        _pendingIn = -1;
        var from = Playing;
        var kind = MusicDirector.SwitchFor(from, cue);
        Playing = cue;
        var track = MusicCatalog.Track(cue, Biome);
        var oldPlayer = _players[_active];
        double fade = kind == MusicSwitch.Immediate ? MusicDirector.ImmediateFade : MusicDirector.FadeBeats(kind, Clock.BeatsPerBar) * Clock.SecondsPerBeat;
        _fade?.Kill();
        _fade = CreateTween().SetParallel();

        if (track == null)
        {
            Track = null;
            _fade.TweenProperty(oldPlayer, "volume_db", Silent, fade);
            _fade.Chain().TweenCallback(Callable.From(oldPlayer.Stop));
            return;
        }

        var (stream, used, file) = Load(track, cue);
        // Stufen eines Bioms teilen Form und Takt: an derselben Stelle weiter, damit der Wechsel nahtlos wirkt.
        bool sameForm = IsStage(from) && IsStage(cue) && oldPlayer.Playing;
        double startAt = sameForm ? oldPlayer.GetPlaybackPosition() % Math.Max(0.01, stream.GetLength()) : 0;
        Track = used;
        FromFile = file;
        _lastBeat = -1;

        _active = 1 - _active;
        var p = _players[_active];
        p.Stream = stream;
        p.VolumeDb = Silent;
        p.PitchScale = oldPlayer.PitchScale;
        p.Play((float)startAt);
        _fade.TweenProperty(p, "volume_db", 0f, Math.Max(0.05, fade));
        if (oldPlayer.Playing)
        {
            _fade.TweenProperty(oldPlayer, "volume_db", Silent, Math.Max(0.05, fade));
            _fade.Chain().TweenCallback(Callable.From(oldPlayer.Stop));
        }
    }

    private static bool IsStage(MusicCue c) => c is MusicCue.Stage1 or MusicCue.Stage2 or MusicCue.Stage3 or MusicCue.DeliveryStop;

    /// <summary>Datei zum Track laden, sonst die Rückfall-Kette, sonst den Platzhalter im Tempo des gewünschten Tracks.</summary>
    private (AudioStream stream, MusicTrack used, bool file) Load(MusicTrack wanted, MusicCue cue)
    {
        for (var t = wanted; t != null; t = MusicCatalog.FallbackOf(t, Biome))
            if (LoadFile(t) is { } s) return (s, t, true);
        return (MusicSynth.For(wanted, cue), wanted, false);
    }

    /// <summary>OGG laden: importiert über den ResourceLoader, sonst direkt von der Platte (frisch kopierte Datei ohne Import).</summary>
    public static AudioStream? LoadFile(MusicTrack t)
    {
        string path = MusicDir + t.Id + ".ogg";
        AudioStreamOggVorbis? ogg = null;
        if (ResourceLoader.Exists(path)) ogg = GD.Load<AudioStream>(path) as AudioStreamOggVorbis;
        else if (FileAccess.FileExists(path)) ogg = AudioStreamOggVorbis.LoadFromFile(path);
        if (ogg == null) return null;
        ogg.Loop = true;
        ogg.Bpm = t.Bpm;
        ogg.BarBeats = t.BeatsPerBar;
        return ogg;
    }

    private float _tempo = 1f;

    private void UpdateMuffle(bool muffled, float tempo, double delta)
    {
        float target = muffled ? 1f : 0f;
        _muffle = Mathf.MoveToward(_muffle, target, (float)delta * 4f);
        _tempo = Mathf.MoveToward(_tempo, tempo, (float)delta * 0.1f); // in knapp einer Sekunde, ohne Ruck
        float pitch = Mathf.Lerp(_tempo, MusicDirector.MuffledPitch, _muffle);
        foreach (var p in _players) p.PitchScale = pitch;
        AudioSettings.SetLowPassEnabled(_muffle > 0.001f);
        if (AudioSettings.MusicLowPass() is { } lp)
            lp.CutoffHz = Mathf.Exp(Mathf.Lerp(Mathf.Log(MusicDirector.OpenCutoff), Mathf.Log(MusicDirector.MuffledCutoff), _muffle));
    }

    /// <summary>Zusatz-Lautstärke (dB) aus Gefahr und Funk-Ducking, wie sie gerade anliegt.</summary>
    public float GainDb { get; private set; }

    private void UpdateGain(float target, double delta)
    {
        GainDb = Mathf.MoveToward(GainDb, target, (float)delta * MusicDirector.GainRate(GainDb, target));
        if (AudioSettings.MusicGain() is { } amp) amp.VolumeDb = GainDb;
    }

    /// <summary>
    /// Wartezeit bis zur nächsten Achtel der Musik (s), für die Lautsprecher-Welle im Takt. 0 ohne Musik.
    /// </summary>
    public double UntilEighth()
    {
        if (Track == null || !_players[_active].Playing) return 0;
        return Clock.UntilNext(Position, 0.5) / Math.Max(0.1f, _players[_active].PitchScale);
    }

    /// <summary>Gerade dumpf (Kartenwahl, Pause)?</summary>
    public bool IsMuffled => _muffle > 0.5f;

    private void CountBeats()
    {
        if (Track == null || !_players[_active].Playing) return;
        long b = Clock.BeatIndex(Position);
        if (b == _lastBeat) return;
        _lastBeat = b;
        BeatsSeen++;
        Beat?.Invoke(b);
    }
}
