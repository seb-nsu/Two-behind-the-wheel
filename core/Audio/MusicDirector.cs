using System;

namespace ZweiAmSteuer.Core.Audio;

/// <summary>Welche Musik gerade laufen soll (Aufgabe 3.14, MUSIKLISTE Kapitel 5 und 7).</summary>
public enum MusicCue : byte
{
    None,
    Menu,
    Hof,
    Stage1,
    Stage2,
    Stage3,
    DeliveryStop,
    Boss,
    ResultDelivered,
    ResultWreck,
}

/// <summary>Wie der Wechsel zur neuen Musik klingt.</summary>
public enum MusicSwitch : byte
{
    /// <summary>Sofort mit kurzer Blende (Menü, Hof, Rundenende).</summary>
    Immediate,
    /// <summary>Am nächsten Schlag mit einem halben Takt Überblendung (Boss erscheint).</summary>
    NextBeat,
    /// <summary>Am nächsten Takt mit einem Takt Überblendung (Stufen, Lieferstopp).</summary>
    NextBar,
}

/// <summary>Spielzustand, aus dem die Musik gewählt wird. Kommt jedes Bild aus <c>Main</c>, auf Host und Gast gleich.</summary>
public readonly record struct MusicState(
    bool InMenu = false,
    bool InHof = false,
    int Stage = 1,
    bool FinalSprint = false,
    bool InsideDeliveryZone = false,
    bool BossAlive = false,
    bool Finished = false,
    bool Wrecked = false,
    bool DraftActive = false,
    bool Paused = false);

/// <summary>
/// Reine Musik-Regeln ohne Godot: welcher Cue zu welchem Zustand gehört, wie gewechselt wird und wann die Musik
/// gedämpft klingt (Kartenwahl und Pause: Tiefpass und etwas langsamer, MUSIKLISTE Kapitel 7).
/// </summary>
public static class MusicDirector
{
    /// <summary>Wiedergabetempo während Kartenwahl und Pause.</summary>
    public const float MuffledPitch = 0.85f;

    /// <summary>Grenzfrequenz des Tiefpasses während Kartenwahl und Pause (Hz); sonst offen.</summary>
    public const float MuffledCutoff = 800f;
    public const float OpenCutoff = 20500f;

    /// <summary>Dämpfung, solange die Chefin funkt (dB).</summary>
    public const float DuckDb = -6f;

    public static MusicCue Pick(in MusicState s)
    {
        if (s.InMenu) return MusicCue.Menu;
        if (s.Wrecked) return MusicCue.ResultWreck;
        if (s.Finished) return MusicCue.ResultDelivered;
        if (s.InHof) return MusicCue.Hof;
        if (s.BossAlive) return MusicCue.Boss;
        if (s.InsideDeliveryZone) return MusicCue.DeliveryStop;
        if (s.FinalSprint) return MusicCue.Stage3;
        return s.Stage >= 2 ? MusicCue.Stage2 : MusicCue.Stage1;
    }

    /// <summary>Kartenwahl und Pause klingen dumpf; im Menü und nach dem Ende nicht.</summary>
    public static bool Muffled(in MusicState s) => !s.InMenu && !s.Finished && !s.Wrecked && (s.DraftActive || s.Paused);

    public static MusicSwitch SwitchFor(MusicCue from, MusicCue to)
    {
        if (from == MusicCue.None) return MusicSwitch.Immediate;
        return to switch
        {
            MusicCue.Menu or MusicCue.Hof or MusicCue.ResultDelivered or MusicCue.ResultWreck => MusicSwitch.Immediate,
            MusicCue.Boss => MusicSwitch.NextBeat,
            _ => from is MusicCue.Menu or MusicCue.Hof ? MusicSwitch.Immediate : MusicSwitch.NextBar,
        };
    }

    /// <summary>Überblendung in Schlägen für einen Wechsel (sofort: feste kurze Blende in Sekunden über <see cref="ImmediateFade"/>).</summary>
    public static double FadeBeats(MusicSwitch kind, int beatsPerBar) => kind switch
    {
        MusicSwitch.NextBar => beatsPerBar,
        MusicSwitch.NextBeat => beatsPerBar / 2.0,
        _ => 0.0,
    };

    /// <summary>Blende bei sofortigem Wechsel (s).</summary>
    public const double ImmediateFade = 0.4;

    /// <summary>Lautstärke in Prozent (0–100) als Dezibel für den Bus. 0 % ist stumm.</summary>
    public static float PercentToDb(int percent)
    {
        if (percent <= 0) return -80f;
        return 20f * MathF.Log10(Math.Min(percent, 100) / 100f);
    }
}
