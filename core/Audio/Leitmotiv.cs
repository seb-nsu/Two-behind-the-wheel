using System;
using System.Collections.Generic;

namespace ZweiAmSteuer.Core.Audio;

/// <summary>Wo das Eiswagen-Leitmotiv erklingt (Gutachten 18.12.2026, Punkt 24).</summary>
public enum MotifVariant : byte
{
    /// <summary>Bimmel des Eiswagens: Glockenspiel, leicht verstimmt, in der Tonart des Bioms.</summary>
    Bimmel,
    /// <summary>Hauptmenü: leise Spieluhr eine Oktave tiefer, langsam, am Ende verzögert.</summary>
    Menu,
    /// <summary>Abschlussboss erscheint: Moll, zwei Oktaven tiefer, langsam, dunkel verzerrt, über einem schweren Bordun.</summary>
    Boss,
    /// <summary>Schicht geschafft: Glockenspiel über weichen Terzen, endet mit Lauf und gehaltenem Dur-Akkord.</summary>
    Victory,
    /// <summary>Wrack: Spieluhr in Moll, die träge abläuft (immer langsamer und tiefer), lange nachklingt und vor dem Grundton stehen bleibt.</summary>
    Wreck,
    /// <summary>Lockvogel-Bimmel im Duell: schneller und schief (MUSIKLISTE 6).</summary>
    Decoy,
}

/// <summary>Klangfarbe einer Stimme des Leitmotivs.</summary>
public enum MotifTimbre : byte
{
    Bell,
    MusicBox,
    Distorted,
    /// <summary>Weiche Fläche aus Sinustönen (Begleitung und Schlussakkord des Siegs).</summary>
    Pad,
}

/// <summary>
/// Ein Ton des Leitmotivs: Frequenz, Beginn und Länge (s), Klangfarbe, Lautstärke, Abwärtsgleiten (Anteil je Sekunde)
/// und Ausklang (1 = normal, kleiner = klingt länger nach).
/// </summary>
public readonly record struct MotifNote(float Hz, float Start, float Duration, MotifTimbre Timbre, float Gain = 1f, float Glide = 0f, float Decay = 1f);

/// <summary>Einstellungen einer Variante.</summary>
public sealed record MotifSpec(
    MotifTimbre Timbre,
    float Sixteenth,
    int Octave,
    bool Minor,
    float Ritardando = 1f,
    float SagCents = 0f,
    float DetuneCents = 0f,
    int Notes = int.MaxValue,
    bool Harmony = false,
    bool Drone = false,
    bool TriadEnding = false,
    float WobbleCents = 0f,
    float SlowEnding = 1f,
    float Level = 1f,
    float Decay = 1f,
    float LastHold = 3f,
    MotifTimbre? HarmonyTimbre = null);

/// <summary>
/// Das Eiswagen-Leitmotiv (Gutachten 18.12.2026, Punkt 24; MUSIKLISTE 6 „bimmel_eiswagen“): eine eigene Melodie,
/// die als Bimmel, im Menü, verzerrt beim Boss, als Sieg und als ablaufende Spieluhr beim Wrack wiederkehrt.
/// Die Noten stehen hier genau einmal, jede Variante formt sie um (Tonart, Tempo, Moll, Klang). Bewusst im Code statt
/// mit ACE-Step: Ein Wiedererkennungs-Motiv muss Ton für Ton gleich bleiben, und kurze Klänge erzeugt ACE-Step schlecht.
/// </summary>
public static class Leitmotiv
{
    /// <summary>Pause im Notentext.</summary>
    public const int Rest = int.MinValue;

    /// <summary>
    /// Melodie in Halbtönen über dem Grundton und Länge in Sechzehnteln (Dur): hüpft über den Dreiklang hoch, fällt zurück,
    /// dreht sich um den Grundton und landet nach kurzem Atmen darauf. 36 Sechzehntel, gut zwei Takte.
    /// </summary>
    public static IReadOnlyList<(int Semi, int Sixteenths)> Score { get; } = new[]
    {
        (-5, 2), (0, 2), (4, 2), (7, 3), (4, 2), (0, 2),
        (2, 2), (-1, 3), (0, 2), (4, 2), (2, 2), (0, 2),
        (-5, 3), (Rest, 1), (0, 6),
    };

    /// <summary>Grundton der Bimmel ohne Biom (C6): so klang die Bimmel seit dem 07.12.2026.</summary>
    public const float DefaultTonic = 1046.5f;

    /// <summary>Unter- und Obergrenze, in die der Grundton einer Tonart oktaviert wird (Glockenspiel-Lage).</summary>
    public const float BandLow = 740f, BandHigh = 1480f;

    public static MotifSpec Spec(MotifVariant v) => v switch
    {
        // Rückmeldung Sebastian 19.12.2026: Menü nicht so nervig, Boss langsamer und bedrohlicher, Sieg neu, Wrack träger.
        MotifVariant.Menu => new(MotifTimbre.MusicBox, 0.115f, -12, false, SlowEnding: 1.5f, Level: 0.6f, Decay: 0.8f),
        MotifVariant.Boss => new(MotifTimbre.Distorted, 0.11f, -24, true, DetuneCents: 14f, Drone: true, SlowEnding: 1.3f),
        MotifVariant.Victory => new(MotifTimbre.Bell, 0.058f, 0, false, Harmony: true, TriadEnding: true, HarmonyTimbre: MotifTimbre.Pad),
        MotifVariant.Wreck => new(MotifTimbre.MusicBox, 0.095f, 0, true, Ritardando: 1.12f, SagCents: 35f, DetuneCents: 10f, Notes: 11,
            Decay: 0.45f, LastHold: 5f),
        MotifVariant.Decoy => new(MotifTimbre.Bell, 0.045f, 0, false, DetuneCents: 35f, WobbleCents: 45f),
        _ => new(MotifTimbre.Bell, 0.06f, 0, false, DetuneCents: 8f),
    };

    /// <summary>
    /// Grundton der Variante für eine Musik-Tonart (Grundton in Hz und Moll ja/nein), in die Glockenspiel-Lage oktaviert.
    /// Die Dur-Varianten spielen in Moll-Bioms in der parallelen Dur-Tonart, die Moll-Varianten (Boss, Wrack) in Dur-Bioms
    /// in der parallelen Moll-Tonart: beide passen zu denselben Akkorden wie die Musik.
    /// </summary>
    public static float TonicFor(MotifVariant v, float rootHz, bool minor)
    {
        if (rootHz <= 0f) return DefaultTonic;
        bool wantsMinor = Spec(v).Minor;
        float hz = rootHz;
        if (minor && !wantsMinor) hz *= Semitone(3);       // Moll → parallele Dur-Tonart
        else if (!minor && wantsMinor) hz *= Semitone(-3); // Dur → parallele Moll-Tonart
        return IntoBand(hz);
    }

    /// <summary>Oktaviert eine Frequenz in [<see cref="BandLow"/>, <see cref="BandHigh"/>).</summary>
    public static float IntoBand(float hz)
    {
        if (hz <= 0f) return DefaultTonic;
        while (hz < BandLow) hz *= 2f;
        while (hz >= BandHigh) hz *= 0.5f;
        return hz;
    }

    public static float Semitone(float semis) => MathF.Pow(2f, semis / 12f);

    /// <summary>Dur-Tonleiter in Halbtönen über dem Grundton.</summary>
    private static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11 };

    /// <summary>Melodieton für Moll umgedeutet: Terz und Sexte klein, Sekunde phrygisch klein, Leitton bleibt (harmonisch Moll).</summary>
    public static int ToMinor(int semi)
    {
        int oct = (int)Math.Floor(semi / 12.0);
        int pc = semi - oct * 12;
        pc = pc switch { 2 => 1, 4 => 3, 9 => 8, _ => pc };
        return oct * 12 + pc;
    }

    /// <summary>Ton zwei Tonleiterstufen tiefer in Dur (diatonische Terz darunter) für die Begleitstimme.</summary>
    public static int ThirdBelow(int semi)
    {
        int oct = (int)Math.Floor(semi / 12.0);
        int pc = semi - oct * 12;
        int deg = Array.IndexOf(Major, pc);
        if (deg < 0) return semi - 3;
        int d = deg - 2;
        int o = oct;
        if (d < 0) { d += 7; o--; }
        return o * 12 + Major[d];
    }

    /// <summary>Alle Töne der Variante, auf den Grundton <paramref name="tonicHz"/> gesetzt.</summary>
    public static IReadOnlyList<MotifNote> Notes(MotifVariant v, float tonicHz = DefaultTonic)
    {
        var s = Spec(v);
        var list = new List<MotifNote>();
        float t = 0f;
        float stretch = 1f;
        int count = Math.Min(s.Notes, Score.Count);
        float baseHz = tonicHz * Semitone(s.Octave);
        for (int i = 0; i < count; i++)
        {
            var (semi, six) = Score[i];
            float len = six * s.Sixteenth * stretch;
            if (s.SlowEnding > 1f && i >= count - 3) len *= s.SlowEnding;
            if (semi != Rest)
            {
                bool last = i == count - 1;
                int m = s.Minor ? ToMinor(semi) : semi;
                float cents = -s.SagCents * i + (s.WobbleCents > 0f && i % 2 == 1 ? s.WobbleCents : 0f);
                float hz = baseHz * Semitone(m + cents / 100f);
                // Wrack: Der letzte Ton der ablaufenden Spieluhr klingt lang aus und sackt weiter ab.
                float glide = s.SagCents > 0f && last ? 0.12f : 0f;
                float dur = s.SagCents > 0f && last ? len * s.LastHold : len;
                if (s.TriadEnding && last) AddTriad(list, baseHz, t, s.Timbre, s.HarmonyTimbre ?? s.Timbre);
                else list.Add(new MotifNote(hz, t, dur, s.Timbre, 1f, glide, s.Decay));
                if (s.DetuneCents > 0f && !(s.TriadEnding && last))
                    list.Add(new MotifNote(hz * Semitone(s.DetuneCents / 100f), t, dur, s.Timbre, 0.45f, glide, s.Decay));
                // Begleitung eine Oktave unter der Melodie, als Terz darunter.
                if (s.Harmony && !last)
                    list.Add(new MotifNote(baseHz * 0.5f * Semitone(ThirdBelow(m)), t, len, s.HarmonyTimbre ?? s.Timbre, 0.35f));
            }
            t += len;
            stretch *= s.Ritardando;
        }
        if (s.Drone)
        {
            // Bordun: Grundton eine und zwei Oktaven unter der Melodie über die ganze Länge, dazu leise die kleine Sekunde (reibt).
            list.Add(new MotifNote(baseHz * 0.5f, 0f, t, MotifTimbre.Distorted, 0.5f));
            list.Add(new MotifNote(baseHz * 0.25f, 0f, t, MotifTimbre.Distorted, 0.6f));
            list.Add(new MotifNote(baseHz * 0.5f * Semitone(1), 0f, t, MotifTimbre.Distorted, 0.12f));
        }
        return list;
    }

    private static void AddTriad(List<MotifNote> list, float baseHz, float t, MotifTimbre timbre, MotifTimbre pad)
    {
        // Sieg: Glockenspiel-Lauf über den Dreiklang, oben die Oktave lang; darunter der Dur-Akkord als weiche Fläche.
        int[] run = { 0, 4, 7 };
        float step = 0.08f;
        for (int k = 0; k < run.Length; k++)
            list.Add(new MotifNote(baseHz * Semitone(run[k]), t + k * step, step, timbre, 0.8f));
        float hold = t + run.Length * step;
        list.Add(new MotifNote(baseHz * 2f, hold, 0.9f, timbre, 1f, 0f, 0.6f));
        foreach (int semi in new[] { 0, 4, 7 })
            list.Add(new MotifNote(baseHz * 0.5f * Semitone(semi), t, 1.4f, pad, 0.4f));
    }

    /// <summary>Gesamtlänge der Variante in Sekunden (bis der letzte Ton endet, ohne Nachklang).</summary>
    public static float Length(MotifVariant v, float tonicHz = DefaultTonic)
    {
        float end = 0f;
        foreach (var n in Notes(v, tonicHz)) end = MathF.Max(end, n.Start + n.Duration);
        return end;
    }
}
