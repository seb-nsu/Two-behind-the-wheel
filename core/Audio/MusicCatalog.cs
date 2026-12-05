using System.Collections.Generic;

namespace ZweiAmSteuer.Core.Audio;

/// <summary>Ein Musikstück: Track-ID wie in MUSIKLISTE (zugleich Dateiname unter <c>game/audio/music/</c>), Tempo, Takt und Tonart.</summary>
public sealed record MusicTrack(string Id, double Bpm, int BeatsPerBar, float RootHz, bool Minor, string? Fallback)
{
    public BeatClock Clock => new(Bpm, BeatsPerBar);
}

/// <summary>Musikrahmen eines Bioms (MUSIKLISTE Kapitel 4): Präfix der Track-IDs, Tempo, Tonart und Boss-Track.</summary>
public sealed record MusicSet(int Biome, string Prefix, double Bpm, float RootHz, bool Minor, string BossId);

/// <summary>
/// Welche Track-ID zu welchem Cue gehört, mit Rückfall-Kette: Fehlt eine Datei, nimmt das Spiel das nächste Stück
/// der Kette (z. B. Stufe 3 → Stufe 2 → Stufe 1); fehlt die ganze Kette, spielt ein im Code erzeugter Platzhalter
/// im selben Tempo. So läuft das Spiel mit 0, 3 oder allen 13 Demo-Stücken.
/// </summary>
public static class MusicCatalog
{
    // Grundtöne (Hz, tiefe Lage) der Biom-Tonarten.
    private const float E2 = 82.41f, G2 = 98.00f, Bb1 = 58.27f, D2 = 73.42f, C2 = 65.41f;

    public static readonly MusicSet Beach = new(1, "b1_strand", 168, E2, true, "boss_krabbe");
    public static readonly MusicSet Camping = new(2, "b2_camping", 132, G2, false, "boss_krabbe_b2");
    public static readonly MusicSet Garden = new(3, "b3_garten", 140, Bb1, false, "boss_b3");
    public static readonly MusicSet Harbour = new(4, "b4_hafen", 150, D2, true, "boss_b4");
    public static readonly MusicSet Volcano = new(5, "b5_vulkan", 176, C2, true, "boss_b5");

    public static IReadOnlyList<MusicSet> Sets { get; } = new[] { Beach, Camping, Garden, Harbour, Volcano };

    /// <summary>Rahmen für ein Biom (1–5); unbekannte Zahlen ergeben den Strand.</summary>
    public static MusicSet ForBiome(int biome)
    {
        foreach (var s in Sets)
            if (s.Biome == biome) return s;
        return Beach;
    }

    // Menü-Titel und Hof laufen laut Prompt in 140 BPM Bb-Dur, die übrigen Menüs im Lounge-Rahmen (104 BPM F-Dur).
    public static readonly MusicTrack Menu = new("menu_titel", 140, 4, Bb1 * 2f, false, null);
    public static readonly MusicTrack Hof = new("hof_onboarding", 140, 4, Bb1 * 2f, false, "menu_titel");

    /// <summary>Track für einen Cue im gegebenen Biom; <c>null</c> bei <see cref="MusicCue.None"/>.</summary>
    public static MusicTrack? Track(MusicCue cue, MusicSet set)
    {
        string stage1 = set.Prefix + "_stufe1";
        string stage2 = set.Prefix + "_stufe2";
        return cue switch
        {
            MusicCue.Menu => Menu,
            MusicCue.Hof => Hof,
            MusicCue.Stage1 => Biome(stage1, set, null),
            MusicCue.Stage2 => Biome(stage2, set, stage1),
            MusicCue.Stage3 => Biome(set.Prefix + "_stufe3", set, stage2),
            MusicCue.DeliveryStop => Biome(set.Prefix + "_lieferstopp", set, stage1),
            MusicCue.Boss => Biome(set.BossId, set, set.Prefix + "_stufe3"),
            MusicCue.ResultDelivered => new MusicTrack("ergebnis_lieferung", set.Bpm, 4, set.RootHz, false, null),
            MusicCue.ResultWreck => new MusicTrack("ergebnis_wrack", set.Bpm / 2, 4, set.RootHz, true, null),
            _ => null,
        };
    }

    /// <summary>Track-ID der nächsten Stufe in der Rückfall-Kette; <c>null</c> am Ende.</summary>
    public static MusicTrack? FallbackOf(MusicTrack track, MusicSet set)
    {
        if (track.Fallback == null) return null;
        if (track.Fallback == Menu.Id) return Menu;
        string stage1 = set.Prefix + "_stufe1", stage2 = set.Prefix + "_stufe2";
        string? next = track.Fallback == stage2 ? stage1 : track.Fallback == set.Prefix + "_stufe3" ? stage2 : null;
        return Biome(track.Fallback, set, next);
    }

    private static MusicTrack Biome(string id, MusicSet set, string? fallback) => new(id, set.Bpm, 4, set.RootHz, set.Minor, fallback);

    /// <summary>Drei ACE-Step-Proben vom 05.12.2026 (C-20) und unter welchem Namen sie als Platzhalter dienen.</summary>
    public static IReadOnlyDictionary<string, string> Probes { get; } = new Dictionary<string, string>
    {
        ["probe_menu_titel"] = "menu_titel",
        ["probe_b1_strand_stufe1"] = "b1_strand_stufe1",
        ["probe_boss_krabbe"] = "boss_krabbe",
    };
}
