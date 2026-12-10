using Godot;
using ZweiAmSteuer.Core.Audio;

namespace ZweiAmSteuer.Audio;

/// <summary>
/// Lautstärke-Einstellungen (Aufgabe 3.14) und die Audio-Busse. Busse: <c>Musik</c> (mit Tiefpass für Kartenwahl
/// und Pause) und <c>Effekte</c>, beide auf <c>Master</c>. Werte in Prozent, gespeichert in
/// <c>user://einstellungen.cfg</c>. Tests speichern nicht (<see cref="Persist"/>).
/// </summary>
public static class AudioSettings
{
    public const string MusicBus = "Musik";
    public const string SfxBus = "Effekte";
    public const int Step = 10;
    private const string File = "user://einstellungen.cfg";

    public static int MusicPercent { get; private set; } = 80;
    public static int SfxPercent { get; private set; } = 100;

    /// <summary>Aus: Änderungen gelten, werden aber nicht gespeichert (Spieltests).</summary>
    public static bool Persist { get; set; } = true;

    private static bool s_loaded;

    /// <summary>Busse anlegen (einmal je Programmstart) und gespeicherte Werte anwenden.</summary>
    public static void Init()
    {
        EnsureBus(MusicBus, withLowPass: true);
        EnsureBus(SfxBus, withLowPass: false);
        if (!s_loaded)
        {
            s_loaded = true;
            var cfg = new ConfigFile();
            if (cfg.Load(File) == Error.Ok)
            {
                MusicPercent = Clamp((int)cfg.GetValue("audio", "musik", MusicPercent));
                SfxPercent = Clamp((int)cfg.GetValue("audio", "effekte", SfxPercent));
            }
        }
        Apply();
    }

    /// <summary>Musik lauter/leiser in 10er-Schritten; <paramref name="dir"/> 0 heißt „weiter im Kreis“ (100 → 0).</summary>
    public static void ChangeMusic(int dir) { MusicPercent = Next(MusicPercent, dir); Apply(); Save(); }

    public static void ChangeSfx(int dir) { SfxPercent = Next(SfxPercent, dir); Apply(); Save(); }

    public static int Next(int value, int dir)
    {
        if (dir == 0) return value >= 100 ? 0 : Clamp(value + Step);
        return Clamp(value + Mathf.Sign(dir) * Step);
    }

    private static int Clamp(int v) => Mathf.Clamp(v / Step * Step, 0, 100);

    private static void Apply()
    {
        SetBus(MusicBus, MusicPercent);
        SetBus(SfxBus, SfxPercent);
    }

    private static void SetBus(string name, int percent)
    {
        int i = AudioServer.GetBusIndex(name);
        if (i < 0) return;
        AudioServer.SetBusVolumeDb(i, MusicDirector.PercentToDb(percent));
        AudioServer.SetBusMute(i, percent <= 0);
    }

    private static void Save()
    {
        if (!Persist) return;
        var cfg = new ConfigFile();
        cfg.Load(File);
        cfg.SetValue("audio", "musik", MusicPercent);
        cfg.SetValue("audio", "effekte", SfxPercent);
        cfg.Save(File);
    }

    private static void EnsureBus(string name, bool withLowPass)
    {
        if (AudioServer.GetBusIndex(name) >= 0) return;
        AudioServer.AddBus();
        int i = AudioServer.BusCount - 1;
        AudioServer.SetBusName(i, name);
        AudioServer.SetBusSend(i, "Master");
        if (withLowPass)
        {
            AudioServer.AddBusEffect(i, new AudioEffectLowPassFilter { CutoffHz = MusicDirector.OpenCutoff });
            AudioServer.SetBusEffectEnabled(i, 0, false);
            // Gefahr und Funk-Ducking (MusicPlayer.GainDb), dahinter ein Limiter gegen Übersteuern bei +2 dB.
            AudioServer.AddBusEffect(i, new AudioEffectAmplify { VolumeDb = 0f });
            AudioServer.AddBusEffect(i, new AudioEffectHardLimiter { CeilingDb = -0.5f });
        }
    }

    /// <summary>Verstärker des Musik-Busses für Gefahr und Funk-Ducking; null ohne Bus.</summary>
    public static AudioEffectAmplify? MusicGain()
    {
        int i = AudioServer.GetBusIndex(MusicBus);
        return i >= 0 && AudioServer.GetBusEffectCount(i) > 1 ? AudioServer.GetBusEffect(i, 1) as AudioEffectAmplify : null;
    }

    /// <summary>Tiefpass des Musik-Busses (Kartenwahl, Pause); null ohne Bus.</summary>
    public static AudioEffectLowPassFilter? MusicLowPass()
    {
        int i = AudioServer.GetBusIndex(MusicBus);
        return i >= 0 && AudioServer.GetBusEffectCount(i) > 0 ? AudioServer.GetBusEffect(i, 0) as AudioEffectLowPassFilter : null;
    }

    public static void SetLowPassEnabled(bool on)
    {
        int i = AudioServer.GetBusIndex(MusicBus);
        if (i >= 0 && AudioServer.GetBusEffectCount(i) > 0) AudioServer.SetBusEffectEnabled(i, 0, on);
    }
}
