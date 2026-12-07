using System;
using ZweiAmSteuer.Core.Combat;

namespace ZweiAmSteuer.Core.Race;

/// <summary>
/// Sonderkarten im Rennen (GDD 12.2). Liegen in Kühlboxen auf der Strecke. Eigene Ideen aus dem Setting statt
/// Kart-Racer-Standard: Ware aus dem Eiswagen, Gegner aus der Kampagne und die Chefin.
/// </summary>
public enum RaceItem : byte
{
    None = 0,
    /// <summary>Doppelter Espresso der Chefin: drei kurze Turbos, einzeln gezündet.</summary>
    Espresso,
    /// <summary>Sprühsahne-Klecks: liegt auf der Strecke, wer drüberfährt, schlittert und dreht sich.</summary>
    Cream,
    /// <summary>Brausebombe: fliegt gerade in Zielrichtung, prallt zweimal von der Bande ab, dreht den ersten Wagen.</summary>
    FizzBomb,
    /// <summary>Möwenschwarm: jagt den Wagen direkt vor einem, klaut seine Sonderkarte und nimmt ihm kurz die Sicht.</summary>
    Gulls,
    /// <summary>Zwergen-Baustelle: ein Trupp Gartenzwerge blockiert ein Stück Strecke; durchfahren bremst stark, Turbo walzt sie um.</summary>
    GnomeCrew,
    /// <summary>Knöllchen vom Ordnungsamt: der Führende muss kurz anhalten. Nur hinten im Feld.</summary>
    Ticket,
    /// <summary>Lichtschutzfaktor 50: kurz unverwundbar und schneller, wer gerammt wird, dreht sich.</summary>
    Sunscreen,
}

/// <summary>
/// Glücksrad der Kühlbox: Vorne gibt es eher Verteidigung und Fallen, hinten eher Aufholer (GDD 12.2).
/// <c>place</c> zählt ab 1, <c>racers</c> ist die Feldgröße.
/// </summary>
public static class ItemRoulette
{
    // Gewichte je Gegenstand für Platz vorne (Anteil 0) und hinten (Anteil 1), dazwischen linear.
    private static readonly (RaceItem Item, float Front, float Back)[] Table =
    {
        (RaceItem.Cream, 30f, 6f),
        (RaceItem.FizzBomb, 30f, 14f),
        (RaceItem.GnomeCrew, 22f, 6f),
        (RaceItem.Espresso, 12f, 24f),
        (RaceItem.Gulls, 6f, 18f),
        (RaceItem.Sunscreen, 0f, 14f),
        (RaceItem.Ticket, 0f, 10f),
    };

    public static float Weight(RaceItem item, int place, int racers)
    {
        float f = racers <= 1 ? 0f : Math.Clamp((place - 1) / (float)(racers - 1), 0f, 1f);
        foreach (var (it, front, back) in Table)
            if (it == item) return front + (back - front) * f;
        return 0f;
    }

    public static RaceItem Roll(DeterministicRandom rng, int place, int racers)
    {
        float total = 0f;
        foreach (var (it, _, _) in Table) total += Weight(it, place, racers);
        float r = rng.NextFloat() * total;
        foreach (var (it, _, _) in Table)
        {
            r -= Weight(it, place, racers);
            if (r < 0f) return it;
        }
        return RaceItem.Cream;
    }

    /// <summary>Textschlüssel in <c>texte.csv</c>.</summary>
    public static string NameKey(RaceItem item) => "RACE_ITEM_" + item.ToString().ToUpperInvariant();
}
