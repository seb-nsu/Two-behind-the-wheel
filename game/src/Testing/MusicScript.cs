using Godot;
using ZweiAmSteuer.Audio;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Audio;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Run;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Musik-Test (<c>--musik-test</c>, Aufgabe 3.14): ersetzt den Zustand des Runs durch einen gesteuerten und prüft
/// den Musik-Spieler in <c>Game</c>: Start mit Stufe 1, Stufe 2 erst am nächsten Takt, Boss am nächsten Schlag,
/// dumpf in der Kartenwahl, Wrack sofort, Schläge werden gezählt, musikalische Töne fallen auf den Takt, Lautstärke
/// wirkt auf den Bus, das Leitmotiv steht in der Tonart des Bioms und spielt auf eigenem Spieler. Ohne Musikdateien läuft der Code-Platzhalter, mit Dateien dieselben Prüfungen.
/// </summary>
internal sealed class MusicScript : RunScript
{
    private MusicState _state = new(Stage: 1);
    private int _frame;
    private string _error = "";
    private int _stage2Asked = -1, _stage2Started = -1, _bossAsked = -1, _bossStarted = -1;
    private long _beatsAtStart;
    private int _quantizedBefore;
    private bool _stage1File;
    private int _motifsBefore;

    public MusicScript(Main main) : base(main) { }

    public override bool Fill(uint t, PlayerInputPacket[] packets)
    {
        packets[0] = new PlayerInputPacket { Tick = t };
        packets[1] = new PlayerInputPacket { Tick = t };
        return true;
    }

    private void Fail(string why) => _error = _error.Length == 0 ? why : _error;

    public override void Frame()
    {
        var music = Game.Current?.Music;
        if (music == null) { Finish("kein Game/Musik"); return; }
        _frame++;
        if (_frame == 1) { music.Source = () => _state; Main.Combat.GodMode = true; }
        switch (_frame)
        {
            case 10:
                if (music.Playing != MusicCue.Stage1) Fail($"Start {music.Playing} statt Stufe 1");
                if (music.Track?.Bpm != 168) Fail($"Tempo {music.Track?.Bpm} statt 168");
                _beatsAtStart = music.BeatsSeen;
                _stage1File = music.FromFile;
                break;
            case 150:
                if (music.BeatsSeen <= _beatsAtStart) Fail("keine Schläge gezählt (Wiedergabe steht?)");
                _state = _state with { Stage = 2 };
                _stage2Asked = _frame;
                break;
            case 160:
                // Leitmotiv (Gutachten 18.12.2026, Punkt 24): Bimmel in der Tonart des Bioms, Boss-Variante auf eigenem Spieler.
                var set = MusicCatalog.ForBiome((int)ZweiAmSteuer.Net.NetSession.Biome);
                float tonic = Leitmotiv.TonicFor(MotifVariant.Bimmel, set.RootHz, set.Minor);
                if (Mathf.Abs(Main.Sounds.ChimeTonic - tonic) > 0.5f) Fail($"Bimmel auf {Main.Sounds.ChimeTonic:0} Hz statt {tonic:0} Hz");
                _motifsBefore = Main.Sounds.MotifsPlayed;
                Main.Sounds.Play(SfxId.MotifBoss);
                break;
            case 162:
                if (!Main.Sounds.MotifPlaying || Main.Sounds.MotifsPlayed != _motifsBefore + 1 || Main.Sounds.LastMotif != SfxId.MotifBoss)
                    Fail("Boss-Motiv spielt nicht");
                Main.Sounds.Play(SfxId.Decoy);
                if (Main.Sounds.MotifsPlayed != _motifsBefore + 1) Fail("Lockvogel läuft über den Motiv-Spieler");
                break;
            case 400:
                _state = _state with { BossAlive = true };
                _bossAsked = _frame;
                break;
            case 600:
                _state = _state with { DraftActive = true };
                break;
            case 660:
                if (!music.IsMuffled) Fail("Kartenwahl nicht dumpf");
                _state = _state with { DraftActive = false };
                _quantizedBefore = Main.Sounds.Quantized;
                AudioSettings.ChangeMusic(-1);
                if (AudioServer.GetBusVolumeDb(AudioServer.GetBusIndex(AudioSettings.MusicBus)) > MusicDirector.PercentToDb(AudioSettings.MusicPercent) + 0.01f)
                    Fail("Musik-Lautstärke nicht auf dem Bus");
                AudioSettings.ChangeMusic(1);
                break;
            case 700:
                if (Main.Sounds.Quantized == _quantizedBefore) Fail("kein Ton auf den Takt verschoben");
                break;
            case 720:
                if (music.IsMuffled) Fail("nach der Kartenwahl noch dumpf");
                _state = _state with { Wrecked = true };
                break;
            case 722:
                if (music.Playing != MusicCue.ResultWreck) Fail($"Wrack nicht sofort ({music.Playing})");
                Finish(null);
                break;
        }
        // Ein Level-up-Ton je Bild an verschiedenen Stellen im Takt: die meisten müssen auf das nächste Sechzehntel warten.
        if (_frame > 660 && _frame <= 680) Main.Sounds.Play(SfxId.LevelUp);
        if (_stage2Asked >= 0 && _stage2Started < 0 && music.Playing == MusicCue.Stage2) _stage2Started = _frame;
        if (_bossAsked >= 0 && _bossStarted < 0 && music.Playing == MusicCue.Boss) _bossStarted = _frame;
    }

    private void Finish(string? hard)
    {
        if (hard != null) Fail(hard);
        var music = Game.Current?.Music;
        // Stufe 2 wartet auf den Takt (168 BPM: bis 1,43 s = 86 Bilder), Boss auf den Schlag (bis 0,36 s = 22 Bilder).
        int s2 = _stage2Started - _stage2Asked, boss = _bossStarted - _bossAsked;
        if (_stage2Started < 0 || s2 > 90) Fail($"Stufe 2 nach {s2} Bildern");
        if (_bossStarted < 0 || boss > 26) Fail($"Boss nach {boss} Bildern");
        string report = $"stufe1-aus-datei={_stage1File} schlaege={music?.BeatsSeen} stufe2-wartete={s2} boss-wartete={boss} takt-toene={Main.Sounds.Quantized}";
        if (_error.Length == 0) GD.Print($"MUSIK-TEST OK: {report}");
        else GD.PrintErr($"MUSIK-TEST FEHLER: {_error}. {report}");
        Main.GetTree().Quit(_error.Length == 0 ? 0 : 1);
    }
}
