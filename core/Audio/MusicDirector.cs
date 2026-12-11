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
    bool Paused = false,
    float Danger = 0f,
    bool ChefTalking = false,
    bool FinalCall = false);

/// <summary>
/// Reine Musik-Regeln ohne Godot: welcher Cue zu welchem Zustand gehört, wie gewechselt wird und wann die Musik
/// gedämpft klingt (Kartenwahl und Pause: Tiefpass und etwas langsamer, MUSIKLISTE Kapitel 7).
/// </summary>
public static class MusicDirector
{
    /// <summary>Wiedergabetempo während Kartenwahl und Pause.</summary>
    public const float MuffledPitch = 0.85f;
    /// <summary>
    /// Der Schlusskunde wartet: Die Musik läuft etwas schneller (Gutachten 11.12.2026, Punkt 31: Final-Sprint inszenieren).
    /// </summary>
    public const float FinalCallTempo = 1.08f;

    /// <summary>Grundtempo der Musik (vor dem Dämpfen): schneller, solange der Schlusskunde wartet.</summary>
    public static float Tempo(in MusicState s) => s.FinalCall && !s.Finished && !s.Wrecked && !s.InMenu ? FinalCallTempo : 1f;

    /// <summary>Grenzfrequenz des Tiefpasses während Kartenwahl und Pause (Hz); sonst offen.</summary>
    public const float MuffledCutoff = 800f;
    public const float OpenCutoff = 20500f;

    /// <summary>Dämpfung, solange die Chefin funkt (dB).</summary>
    public const float DuckDb = -6f;

    /// <summary>So viel lauter wird die Musik bei voller Gefahr (dB, MUSIKLISTE 7: „lauter mit der Gefahr“).</summary>
    public const float DangerBoostDb = 2f;

    /// <summary>Ab so vielen Gegnern im <see cref="DangerRadius"/> gilt die Lage als voll gefährlich.</summary>
    public const int DangerCrowd = 40;

    /// <summary>Umkreis (m), in dem Gegner zur Gefahr zählen: etwa der sichtbare Ausschnitt um den Wagen.</summary>
    public const float DangerRadius = 18f;

    /// <summary>Unter diesem Anteil der Haltbarkeit steigt die Gefahr bis 1 (bei 0 %).</summary>
    public const float DangerLowHp = 0.35f;

    /// <summary>Mindest-Gefahr, solange ein Boss lebt.</summary>
    public const float DangerBoss = 0.6f;

    /// <summary>
    /// Gefahr 0 bis 1 aus der Lage: Gedränge um den Wagen, wenig Haltbarkeit, lebender Boss. Es zählt der höchste Wert,
    /// damit sich nichts aufaddiert und die Musik nicht ständig am Anschlag ist.
    /// </summary>
    public static float Danger(int enemiesNear, float hpFraction, bool bossAlive)
    {
        float crowd = Math.Clamp(enemiesNear / (float)DangerCrowd, 0f, 1f);
        float hurt = Math.Clamp((DangerLowHp - hpFraction) / DangerLowHp, 0f, 1f);
        float boss = bossAlive ? DangerBoss : 0f;
        return Math.Max(crowd, Math.Max(hurt, boss));
    }

    /// <summary>
    /// Zusätzliche Lautstärke der Musik (dB): Gefahr hebt an, Funk der Chefin senkt ab. Im Menü, im Hof, nach dem Ende
    /// und während Kartenwahl oder Pause zählt die Gefahr nicht; der Funk duckt immer.
    /// </summary>
    public static float GainDb(in MusicState s)
    {
        bool calm = s.InMenu || s.InHof || s.Finished || s.Wrecked || s.DraftActive || s.Paused;
        float gain = calm ? 0f : DangerBoostDb * Math.Clamp(s.Danger, 0f, 1f);
        if (s.ChefTalking) gain += DuckDb;
        return gain;
    }

    /// <summary>Wie schnell die Zusatz-Lautstärke dem Ziel folgt (dB je Sekunde): Ducken schnell, Gefahr gemächlich.</summary>
    public static float GainRate(float current, float target) => target < current ? 24f : 3f;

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
