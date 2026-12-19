using System;
using System.Collections.Generic;
using System.Globalization;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Cards;

/// <summary>Kartentypen nach GDD 7.3 (Farbe in Klammern).</summary>
public enum CardKind : byte
{
    /// <summary>Standard-Modul (Weiß/Blau): kein Nachteil, dafür schwächer, stapelbar.</summary>
    Standard,
    /// <summary>Kompromiss-Karte (Gelb/Schwarz): Machtspitze gegen taktisches Risiko.</summary>
    Compromise,
    /// <summary>Duo-Synergie (Grün): belohnt Zusammenspiel.</summary>
    Duo,
    /// <summary>Chaotische Sonderkarte (Gold/Lila): landet im Spezial-Slot, zündet mit Doppel-Hupe.</summary>
    Special,
    /// <summary>Waffen-Evolution (GDD 7.1): erscheint garantiert, sobald Waffe auf Stufe 5 und Passiv-Modul vorhanden sind.</summary>
    Evolution,
}

/// <summary>
/// Build-Richtung einer Karte (Kartenfamilie, Gutachten 18.12.2026 Punkt 16, GDD 7.4). Karten einer Familie greifen
/// ineinander; wer schon welche hat, bekommt die übrigen öfter angeboten (<see cref="CardPool.FamilyBoost"/>).
/// </summary>
public enum CardFamily : byte
{
    None,
    /// <summary>Drift: Streusel, Turbo, Drift-Krits, Regenbogen-Spur.</summary>
    Drift,
    /// <summary>Frost und Rammen: Kühlbox, Hirnfrost, Frontschild, Zersplittern.</summary>
    FrostRam,
    /// <summary>Greifhaken: Würfe, Katapult, Abrissbirne.</summary>
    Hook,
    /// <summary>Bimmel: Lockvogel, Lautsprecher, Bimmel-Bass, Stammkundschaft.</summary>
    Chime,
    /// <summary>Explosionen: Sahne-Mörser, Fettbrand, Knallzucker, Kettenreaktion.</summary>
    Blast,
}

/// <summary>Wirkung einer Sonderkarte (GDD 7.3).</summary>
public enum SpecialEffect : byte
{
    None,
    /// <summary>Die Heilige Handgranate von Speedy Späti: 3 s unverwundbar, alle sichtbaren Gegner werden zu XP.</summary>
    HolyGrenade,
    /// <summary>Zuckerschock-Overdrive: 10 s unendlich Treibstoff, +80 % Feuerrate, doppeltes Tempo, danach 3 s Fresskoma.</summary>
    SugarRush,
    /// <summary>Geister-Abschleppwagen: verhindert einmalig 0 HP, 5 s unverwundbar mit doppeltem Tempo, repariert 40 %. Zündet von selbst.</summary>
    GhostTow,
    /// <summary>Finanzamt-Luftschlag: Kassenbon-Stempel trifft den stärksten Gegner, es regnet XP.</summary>
    TaxStrike,
    /// <summary>Pannendienst: der Abschlepper bringt Werkzeug, repariert sofort die Hälfte und macht 2 s unverwundbar (Testrunde 07.12.2026).</summary>
    PitCrew,
}

/// <summary>Ein Wert, den eine Karte verändert.</summary>
public readonly record struct CardEffect(StatId Stat, StatModifierKind Kind, float Value)
{
    /// <summary>
    /// Liest die Kurzform aus den <c>.tres</c>-Dateien: <c>Stat:art:wert</c>, z. B. <c>MoveSpeed:pct:0.35</c>.
    /// Arten: <c>flat</c> (addieren), <c>pct</c> (Prozent, summiert), <c>mul</c> (Prozent, multipliziert).
    /// </summary>
    public static CardEffect Parse(string text)
    {
        var parts = text.Split(':', StringSplitOptions.TrimEntries);
        if (parts.Length != 3) throw new FormatException($"Karten-Effekt '{text}': erwartet Stat:art:wert");
        if (!Enum.TryParse<StatId>(parts[0], out var stat)) throw new FormatException($"Unbekannter Wert '{parts[0]}' in '{text}'");
        var kind = parts[1] switch
        {
            "flat" => StatModifierKind.Flat,
            "pct" => StatModifierKind.PercentAdditive,
            "mul" => StatModifierKind.PercentMultiplicative,
            _ => throw new FormatException($"Unbekannte Art '{parts[1]}' in '{text}' (flat, pct, mul)"),
        };
        float value = float.Parse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture);
        return new CardEffect(stat, kind, value);
    }

    public override string ToString() =>
        $"{Stat}:{Kind switch { StatModifierKind.Flat => "flat", StatModifierKind.PercentAdditive => "pct", _ => "mul" }}:{Value.ToString(CultureInfo.InvariantCulture)}";
}

/// <summary>
/// Eine Karte ohne Godot (im Spiel aus <c>res://data/cards/*.tres</c> geladen).
/// Texte stehen nicht hier, sondern unter <see cref="NameKey"/>/<see cref="TextKey"/> in <c>locale/texte.csv</c> (DE/EN).
/// </summary>
public sealed record CardDefinition
{
    public required string Id { get; init; }
    public CardKind Kind { get; init; }
    public IReadOnlyList<CardEffect> Effects { get; init; } = Array.Empty<CardEffect>();
    public SpecialEffect Special { get; init; }
    /// <summary>Wie oft die Karte genommen werden kann (Standard-Module: Stufen, sonst 1).</summary>
    public int MaxStacks { get; init; } = 1;
    /// <summary>Relative Ziehwahrscheinlichkeit innerhalb ihres Typs.</summary>
    public float Weight { get; init; } = 1f;
    /// <summary>Voraussetzungen: Karten-Ids, optional mit Mindestanzahl (<c>waffelrad_plus:4</c>). Erst dann wird die Karte angeboten.</summary>
    public IReadOnlyList<string> Requires { get; init; } = Array.Empty<string>();
    /// <summary>Build-Richtung (Kartenfamilie); <see cref="CardFamily.None"/> für allgemeine Karten.</summary>
    public CardFamily Family { get; init; }
    /// <summary>Wirkt nur mit der Bimmel (Eiswagen, ab der zweiten Runde); sonst wird die Karte nicht angeboten.</summary>
    public bool NeedsChime { get; init; }

    public string NameKey => $"CARD_{Id.ToUpperInvariant()}_NAME";
    public string TextKey => $"CARD_{Id.ToUpperInvariant()}_TEXT";
}
