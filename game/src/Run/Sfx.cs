using System;
using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Audio;
using ZweiAmSteuer.Core.Audio;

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
    /// <summary>Druckwelle ohne Feuer: Lautsprecher, Stampfer, Schreck (30.12.2026).</summary>
    Shockwave,
    /// <summary>Eis oder Keramik zerspringt.</summary>
    Shatter,
    /// <summary>Etwas Nasses klatscht auf: Schaum, Schwall, Fisch, Möwenkot.</summary>
    Splash,
    /// <summary>Bimmel-Melodie des Eiswagens (eigenes Motiv, lockt Kunden und Gegner).</summary>
    Chime,
    /// <summary>Mutanten-Möwe setzt zum Sturzflug an: schrilles, abfallendes Kreischen (Testrunde 07.12.2026).</summary>
    GullScreech,
    /// <summary>Der Schlusskunde ruft: Fanfare zum Final-Sprint (Gutachten 11.12.2026, Punkt 31).</summary>
    Fanfare,
    /// <summary>Waffen-Evolution genommen: aufsteigender Jubel (Gutachten 11.12.2026, Punkt 20).</summary>
    Evolution,
    /// <summary>Leitmotiv als Spieluhr, wenn das Hauptmenü aufgeht (Gutachten 18.12.2026, Punkt 24).</summary>
    MotifMenu,
    /// <summary>Leitmotiv verzerrt in Moll, wenn ein Boss erscheint.</summary>
    MotifBoss,
    /// <summary>Leitmotiv als Blech mit Dreiklang, wenn die Schicht geschafft ist.</summary>
    MotifVictory,
    /// <summary>Leitmotiv als ablaufende Spieluhr beim Wrack.</summary>
    MotifWreck,
    /// <summary>Lockvogel-Bimmel im Duell: Leitmotiv schneller und schief.</summary>
    Decoy,
}

/// <summary>
/// Retro-SFX (Aufgabe 3.13): lädt die per <c>tools/sfx/sfx.py</c> erzeugten WAVs aus <c>res://assets/sfx/</c>
/// (Name = SfxId in snake_case). Fehlt eine Datei, spielt ein im Code erzeugter Platzhalter-Ton (Aufgabe 1.17). Läuft auch auf dem Gast, weil die Auslöser aus dem gemeinsamen Zustand kommen.
/// </summary>
public partial class Sfx : Node
{
    private const int Rate = 22050;
    private readonly Dictionary<SfxId, AudioStream> _streams = new();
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
        _streams[SfxId.Shockwave] = Tones((150, 0.05f), (90, 0.08f), (55, 0.16f));
        _streams[SfxId.Shatter] = Tones((2600, 0.03f), (3300, 0.03f), (2100, 0.05f));
        _streams[SfxId.Splash] = Tones((500, 0.04f), (260, 0.06f), (140, 0.08f));
        // Bimmel und ihre Varianten kommen aus dem Leitmotiv (core/Audio/Leitmotiv.cs), nicht aus Dateien.
        if (!_motifKeySet) SetMotifKey(null);
        _streams[SfxId.GullScreech] = Tones((2400, 0.04f), (2100, 0.04f), (2600, 0.05f), (1900, 0.06f), (1500, 0.08f));
        _streams[SfxId.Fanfare] = Tones((523, 0.1f), (0, 0.03f), (523, 0.1f), (0, 0.03f), (523, 0.1f), (659, 0.14f), (784, 0.14f), (0, 0.05f), (659, 0.1f), (784, 0.1f), (1047, 0.5f));
        _streams[SfxId.Evolution] = Tones((392, 0.06f), (523, 0.06f), (659, 0.06f), (784, 0.06f), (1047, 0.06f), (1319, 0.06f), (1568, 0.08f), (0, 0.04f), (1568, 0.08f), (2093, 0.45f));
        BuildVoices();
        LoadLayers();

        foreach (SfxId id in Enum.GetValues<SfxId>())
        {
            if (MotifOf(id) != null) continue;
            string path = $"res://assets/sfx/{SnakeCase(id.ToString())}.wav";
            if (ResourceLoader.Exists(path) && GD.Load<AudioStream>(path) is AudioStreamWav wav) { _streams[id] = wav; LoadedFiles++; }
        }
        // Häufige Töne bekommen eigene Spieler, damit sie die Melodien nicht abschneiden.
        _shotPlayer = new AudioStreamPlayer { VolumeDb = -24f, Bus = AudioSettings.SfxBus, Stream = _streams[SfxId.SoftServe] };
        _ramPlayer = new AudioStreamPlayer { VolumeDb = -14f, Bus = AudioSettings.SfxBus, Stream = _streams[SfxId.RamHit] };
        _popPlayer = new AudioStreamPlayer { VolumeDb = -20f, Bus = AudioSettings.SfxBus, Stream = _streams[SfxId.Pop] };
        _motifPlayer = new AudioStreamPlayer { VolumeDb = MotifDb, Bus = AudioSettings.SfxBus };
        AddChild(_motifPlayer);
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
        or SfxId.RunDone or SfxId.StopOpen or SfxId.PerfectReload or SfxId.Fanfare or SfxId.Evolution;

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
        if (_layers.TryGetValue(id, out var layer)) PlayStream(layer, LayerDb);
        if (id == SfxId.SoftServe) { _shotPlayer.Play(); return; }
        if (id == SfxId.RamHit) { if (!_ramPlayer.Playing || _ramPlayer.GetPlaybackPosition() > 0.06f) { _ramPlayer.PitchScale = RamPitch; _ramPlayer.Play(); } return; }
        if (id == SfxId.Pop) { _popPlayer.PitchScale = 0.85f + _rng.Randf() * 0.4f; _popPlayer.Play(); return; }
        if (!_streams.TryGetValue(id, out var s)) return;
        if (id != SfxId.Decoy && MotifOf(id) != null)
        {
            // Eigener Spieler: Das Motiv wird nicht von anderen Tönen abgeschnitten, und die Musik duckt sich darunter.
            _motifPlayer.Stream = s;
            _motifPlayer.Play();
            MotifsPlayed++;
            LastMotif = id;
            return;
        }
        var p = _players[_next];
        _next = (_next + 1) % _players.Length;
        p.Stream = s;
        p.Play();
    }

    // ---------- Eiswagen-Leitmotiv in Varianten (Gutachten 18.12.2026, Punkt 24) ----------

    /// <summary>Lautstärke des Leitmotivs (dB), wie die übrigen Töne.</summary>
    private const float MotifDb = -12f;

    /// <summary>Abtastrate des Motivs: hoch genug für die Obertöne des Glockenspiels (bis gut 12 kHz).</summary>
    private const int MotifRate = 32000;

    private AudioStreamPlayer _motifPlayer = null!;

    /// <summary>Bereits gerechnete Motive je Variante und Grundton, über Runden hinweg.</summary>
    private static readonly Dictionary<(MotifVariant, int), AudioStreamWav> s_motifs = new();

    /// <summary>Gespielte Leitmotive (ohne Lockvogel) und das letzte davon (für Tests).</summary>
    public int MotifsPlayed { get; private set; }
    public SfxId? LastMotif { get; private set; }

    /// <summary>Ein Leitmotiv klingt gerade: Die Musik duckt sich wie beim Funk.</summary>
    public bool MotifPlaying => _motifPlayer is { Playing: true };

    /// <summary>Welche Variante des Leitmotivs ein Ton ist; <c>null</c> für alle anderen.</summary>
    public static MotifVariant? MotifOf(SfxId id) => id switch
    {
        SfxId.Chime => MotifVariant.Bimmel,
        SfxId.MotifMenu => MotifVariant.Menu,
        SfxId.MotifBoss => MotifVariant.Boss,
        SfxId.MotifVictory => MotifVariant.Victory,
        SfxId.MotifWreck => MotifVariant.Wreck,
        SfxId.Decoy => MotifVariant.Decoy,
        _ => null,
    };

    /// <summary>
    /// Setzt das Leitmotiv in die Tonart der Biom-Musik (<c>null</c>: C-Dur wie bisher). Das Menü bleibt in der Tonart
    /// des Menü-Titels, weil es vor der Runde läuft. Vor dem Einhängen aufrufen, dann rechnet <c>_Ready</c> nichts doppelt.
    /// </summary>
    public void SetMotifKey(MusicSet? set)
    {
        foreach (SfxId id in Enum.GetValues<SfxId>())
        {
            if (MotifOf(id) is not { } v) continue;
            float tonic = v == MotifVariant.Menu ? Leitmotiv.TonicFor(v, MusicCatalog.Menu.RootHz, MusicCatalog.Menu.Minor)
                : set != null ? Leitmotiv.TonicFor(v, set.RootHz, set.Minor) : Leitmotiv.DefaultTonic;
            _streams[id] = Motif(v, tonic);
            if (v == MotifVariant.Bimmel) ChimeTonic = tonic;
        }
        _motifKeySet = true;
    }

    private bool _motifKeySet;

    /// <summary>Grundton der Bimmel in der gesetzten Tonart (Hz, für Tests).</summary>
    public float ChimeTonic { get; private set; } = Leitmotiv.DefaultTonic;

    private static AudioStreamWav Motif(MotifVariant v, float tonic)
    {
        var key = (v, (int)MathF.Round(tonic));
        if (s_motifs.TryGetValue(key, out var s)) return s;
        s = new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = MotifRate, Stereo = false,
            Data = MotifSynth.ToPcm16(MotifSynth.Render(v, tonic, MotifRate)),
        };
        s_motifs[key] = s;
        return s;
    }

    // ---------- Geräusche aus dem SFX-Modell (Stable Audio 3 Small SFX, tools/sfx/ki_geraeusche.json) ----------

    /// <summary>Ordner der KI-Geräusche. Fehlt eine Datei, bleibt es beim Retro-Ton.</summary>
    public const string KiDir = "res://assets/sfx/ki/";

    /// <summary>Lautstärke der Zusatz-Schichten (dB); die Retro-Töne bleiben vorn, die Schicht gibt Körper.</summary>
    private const float LayerDb = -16f;

    /// <summary>Lautstärke der Umgebung je Biom (dB): leise, die Musik soll vorn bleiben.</summary>
    private const float AmbienceDb = -22f;

    /// <summary>Retro-Ton plus Schicht aus dem SFX-Modell: Kasse zur Lieferung, Trillerpfeife zum verpassten Kunden.</summary>
    private static readonly (SfxId id, string file)[] LayerFiles = { (SfxId.Delivered, "ka_ching"), (SfxId.Missed, "whistle") };

    private readonly Dictionary<SfxId, AudioStream> _layers = new();
    private AudioStreamPlayer? _ambience;

    /// <summary>Wie viele Geräusche aus dem SFX-Modell geladen sind (für Tests).</summary>
    public int KiFilesLoaded { get; private set; }

    /// <summary>Lädt ein KI-Geräusch (<c>res://assets/sfx/ki/&lt;name&gt;.ogg</c>), auch frisch kopiert ohne Import.</summary>
    public static AudioStream? LoadKi(string name, bool loop = false)
    {
        string path = $"{KiDir}{name}.ogg";
        AudioStreamOggVorbis? ogg = null;
        if (ResourceLoader.Exists(path)) ogg = GD.Load<AudioStream>(path) as AudioStreamOggVorbis;
        else if (FileAccess.FileExists(path)) ogg = AudioStreamOggVorbis.LoadFromFile(path);
        if (ogg != null) ogg.Loop = loop;
        return ogg;
    }

    private void LoadLayers()
    {
        foreach (var (id, file) in LayerFiles)
            if (LoadKi(file) is { } s) { _layers[id] = s; KiFilesLoaded++; }
    }

    /// <summary>Hupe des gewählten Wagens (<c>horn_&lt;wagen&gt;.ogg</c>), sonst die Retro-Hupe.</summary>
    public void SetVehicle(ZweiAmSteuer.Core.Vehicle.VehicleKind kind)
    {
        if (LoadKi("horn_" + SnakeCase(kind.ToString())) is { } horn) { _streams[SfxId.Horn] = horn; KiFilesLoaded++; }
    }

    /// <summary>Umgebung des Bioms als leise Schleife (<c>ambience_&lt;biom&gt;.ogg</c>); ohne Datei still.</summary>
    public void StartAmbience(ZweiAmSteuer.Core.World.BiomeId biome)
    {
        if (LoadKi("ambience_" + SnakeCase(biome.ToString()), loop: true) is not { } s) return;
        _ambience ??= new AudioStreamPlayer { VolumeDb = AmbienceDb, Bus = AudioSettings.SfxBus };
        if (_ambience.GetParent() == null) AddChild(_ambience);
        _ambience.Stream = s;
        _ambience.Play();
        KiFilesLoaded++;
    }

    /// <summary>Umgebung läuft (für Tests).</summary>
    public bool AmbiencePlaying => _ambience is { Playing: true };

    /// <summary>Einmaliges KI-Geräusch ohne eigene SfxId, z. B. Blech-Crash beim Wrack.</summary>
    public void PlayKi(string name, float db = -10f)
    {
        if (LoadKi(name) is { } s) PlayStream(s, db);
    }

    private void PlayStream(AudioStream s, float db)
    {
        var p = new AudioStreamPlayer { VolumeDb = db, Bus = AudioSettings.SfxBus, Stream = s };
        AddChild(p);
        p.Finished += p.QueueFree;
        p.Play();
    }

    // ---------- Platzhalter-Stimme der Chefin (bis Sprachaufnahmen da sind, GDD 17.2 „Chefin-Sprecherin“) ----------

    private readonly Dictionary<ZweiAmSteuer.Core.Run.ChefMood, AudioStreamWav[]> _voices = new();
    private AudioStreamPlayer? _voicePlayer;
    private int _voiceNext;

    /// <summary>Geplapper wie durchs Funkgerät: Silben um eine Grundtonhöhe; Lob höher und langsamer, Ärger tiefer und schneller.</summary>
    private void BuildVoices()
    {
        var rng = new Random(7);
        foreach (var mood in Enum.GetValues<ZweiAmSteuer.Core.Run.ChefMood>())
        {
            (float baseHz, float syl, float spread) = mood switch
            {
                ZweiAmSteuer.Core.Run.ChefMood.Pleased => (330f, 0.085f, 0.35f),
                ZweiAmSteuer.Core.Run.ChefMood.Angry => (210f, 0.06f, 0.5f),
                _ => (260f, 0.075f, 0.25f),
            };
            var set = new AudioStreamWav[4];
            for (int v = 0; v < set.Length; v++)
            {
                int syllables = v < 2 ? 9 : 16;
                var notes = new List<(float, float)> { (0, 0.12f) }; // nach dem Funk-Klick
                for (int k = 0; k < syllables; k++)
                {
                    float hz = baseHz * (1f + spread * ((float)rng.NextDouble() - 0.5f));
                    // Satzmelodie: Lob steigt am Ende, Ärger bleibt hart.
                    if (k == syllables - 1 && mood == ZweiAmSteuer.Core.Run.ChefMood.Pleased) hz *= 1.3f;
                    notes.Add((hz, syl * (0.7f + 0.6f * (float)rng.NextDouble())));
                    notes.Add((0, k % 4 == 3 ? 0.07f : 0.02f));
                }
                set[v] = Tones(notes.ToArray());
            }
            _voices[mood] = set;
        }
        _voicePlayer = new AudioStreamPlayer { VolumeDb = -16f, Bus = AudioSettings.SfxBus };
        AddChild(_voicePlayer);
    }

    /// <summary>Zählt gespielte Stimm-Platzhalter (für Tests).</summary>
    public int VoicesPlayed { get; private set; }

    /// <summary>Ordner der Sprachaufnahmen der Chefin, je Sprache ein Unterordner (Aufgaben 3.15, 5.12).</summary>
    public const string VoiceDir = "res://audio/voice/";

    /// <summary>Gespielte echte Sprachaufnahmen (für Tests).</summary>
    public int VoiceFilesPlayed { get; private set; }

    /// <summary>Die Chefin funkt gerade hörbar (Aufnahme oder Platzhalter): Musik duckt sich.</summary>
    public bool ChefTalking => _voicePlayer is { Playing: true };

    /// <summary>
    /// Stimme zum Funkspruch: die erste vorhandene Aufnahme aus <paramref name="voiceIds"/> in der Spielsprache, sonst
    /// das Platzhalter-Geplapper, kurz oder lang je nach Textlänge. Eine deutsche Aufnahme läuft nicht unter einem
    /// englischen Text: Ohne Aufnahme in der Spielsprache bleibt es beim Geplapper.
    /// </summary>
    public void ChefVoice(ZweiAmSteuer.Core.Run.ChefMood mood, int textLength, IReadOnlyList<string>? voiceIds = null)
    {
        if (_voicePlayer == null) return;
        if (voiceIds != null && LoadVoice(voiceIds) is { } file)
        {
            _voicePlayer.Stream = file;
            _voicePlayer.PitchScale = 1f;
            _voicePlayer.VolumeDb = VoiceFileDb;
            _voicePlayer.Play();
            VoiceFilesPlayed++;
            VoicesPlayed++;
            return;
        }
        if (!_voices.TryGetValue(mood, out var set)) return;
        int v = (textLength > 70 ? 2 : 0) + (_voiceNext++ & 1);
        _voicePlayer.Stream = set[v];
        _voicePlayer.PitchScale = 0.95f + 0.1f * _rng.Randf();
        _voicePlayer.VolumeDb = -16f;
        _voicePlayer.Play();
        VoicesPlayed++;
    }

    /// <summary>Lautstärke der Aufnahmen (dB): sie sind auf −16 LUFS gebracht und sollen über der Musik liegen.</summary>
    private const float VoiceFileDb = -2f;

    private static AudioStream? LoadVoice(IReadOnlyList<string> ids)
    {
        string lang = ZweiAmSteuer.UI.Loc.Current;
        foreach (var id in ids)
        {
            string path = $"{VoiceDir}{lang}/{id}.ogg";
            if (ResourceLoader.Exists(path)) return GD.Load<AudioStream>(path);
            if (FileAccess.FileExists(path)) return AudioStreamOggVorbis.LoadFromFile(path);
        }
        return null;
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
