using System;
using ZweiAmSteuer.Core.Combat;

namespace ZweiAmSteuer.Core.Run;

/// <summary>
/// Schichtereignisse (ChatGPT-Gutachten 18.12.2026, Punkt 27: „Schichten mit neuen Regeln statt nur mehr HP“): Ab der
/// Spätschicht passiert in jeder Runde etwas, das den Weg oder die Aufgaben verändert, nicht nur die Zahlen. Welche
/// Ereignisse kommen und wann, steht beim Rundenstart fest (aus dem Seed, gleich auf Host und Gast) und das Briefing
/// nennt sie. Der Kampf führt sie aus (<see cref="CombatWorld"/>, Teil ShiftEvents).
/// </summary>
public enum ShiftEvent : byte
{
    None,
    /// <summary>Baustelle: Eine Absperrung steht quer auf dem Weg zum nächsten Ziel und zieht zweimal um. Darin Schritttempo.</summary>
    Roadworks,
    /// <summary>VIP-Kunde: will drei Gänge in wechselnden Sorten, zahlt dafür groß. Geht er leer aus, schimpft die Chefin.</summary>
    Vip,
    /// <summary>Feierabendwelle: Kurz kommen Kunden im Sekundentakt, bis zu vier gleichzeitig, mit Zuschlag je Kunde.</summary>
    RushHour,
    /// <summary>Kühlungsdefekt: Die Kette schmilzt doppelt so schnell, der Werfer kühlt langsamer. Ein Werkzeugkasten repariert.</summary>
    CoolingFault,
}

/// <summary>Ein geplantes Ereignis: was und ab welcher Rundensekunde.</summary>
public readonly record struct PlannedShiftEvent(ShiftEvent Event, float StartAt);

/// <summary>Die Schichtereignisse einer Runde (höchstens <see cref="MaxEvents"/>), nach Startzeit sortiert.</summary>
public readonly struct ShiftEventPlan
{
    public const int MaxEvents = 3;
    /// <summary>
    /// Mögliche Startzeiten (Rundensekunden), jeweils mit etwas Zufall. Sie liegen vor den Lieferstopps (die öffnen 75 s
    /// vor Etappenende bei 4, 8, 12 Minuten) und weg von den Bossen (7 und 14 Minuten), damit sich Ereignis, Stopp und
    /// Boss überlagern dürfen, aber nicht alle drei auf einmal kommen.
    /// </summary>
    public static readonly float[] Slots = { 95f, 270f, 500f, 735f };
    public const float SlotJitter = 15f;

    private readonly PlannedShiftEvent[]? _items;

    private ShiftEventPlan(PlannedShiftEvent[] items) => _items = items;

    public static ShiftEventPlan Empty => default;

    /// <summary>Fester Plan (Tests, Spieltests): Ereignisse in der angegebenen Reihenfolge.</summary>
    public static ShiftEventPlan Of(params PlannedShiftEvent[] items) => new((PlannedShiftEvent[])items.Clone());
    public ReadOnlySpan<PlannedShiftEvent> Items => _items ?? ReadOnlySpan<PlannedShiftEvent>.Empty;
    public int Count => _items?.Length ?? 0;

    /// <summary>
    /// Plan für eine Schicht. Gleicher Seed, gleiche Schicht, gleicher Wagen = gleicher Plan. Ereignisse ohne Kunden
    /// (VIP, Feierabendwelle) fallen weg, wenn der Wagen keine Kunden hat (Fahrschulwagen).
    /// </summary>
    public static ShiftEventPlan For(ShiftLevel level, uint seed, bool customers = true)
    {
        int n = new ShiftRules(level).EventCount;
        if (n <= 0) return Empty;
        var rng = new DeterministicRandom(seed ^ 0x5C1F7E5u);
        Span<ShiftEvent> pool = stackalloc ShiftEvent[4];
        int poolCount = 0;
        pool[poolCount++] = ShiftEvent.Roadworks;
        if (customers) pool[poolCount++] = ShiftEvent.Vip;
        if (customers) pool[poolCount++] = ShiftEvent.RushHour;
        pool[poolCount++] = ShiftEvent.CoolingFault;
        // Mischen (Fisher-Yates), dann die ersten n nehmen: jedes Ereignis höchstens einmal pro Runde.
        for (int i = poolCount - 1; i > 0; i--)
        {
            int j = rng.NextInt(i + 1);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }
        n = Math.Min(n, poolCount);
        Span<int> slots = stackalloc int[Slots.Length];
        for (int i = 0; i < slots.Length; i++) slots[i] = i;
        for (int i = slots.Length - 1; i > 0; i--)
        {
            int j = rng.NextInt(i + 1);
            (slots[i], slots[j]) = (slots[j], slots[i]);
        }
        slots[..n].Sort();
        var items = new PlannedShiftEvent[n];
        for (int i = 0; i < n; i++)
            items[i] = new PlannedShiftEvent(pool[i], Slots[slots[i]] + rng.Range(-SlotJitter, SlotJitter));
        return new ShiftEventPlan(items);
    }
}
