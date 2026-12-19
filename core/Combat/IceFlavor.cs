namespace ZweiAmSteuer.Core.Combat;

/// <summary>
/// Eissorten des Softeis-Werfers und Mützenfarben der Zwerge (Entscheidung 04.12.2026): Der Schütze wechselt die Sorte.
/// Bei Bossen trifft die passende Sorte doppelt, eine falsche nur halb. Normale Gegner reagieren milder (×1,5 / ×0,75,
/// KI-Gutachten 18.12.2026, Punkt 11: der alte Faktor 4 zwischen richtig und falsch zwang zum Dauerwechseln).
/// Kunden wollen eine bestimmte Sorte.
/// </summary>
public enum IceFlavor : byte
{
    /// <summary>Zwerg ohne Lieblingsfeind (graue Mütze): jede Sorte trifft normal.</summary>
    None,
    Strawberry,
    Pistachio,
    Blueberry,
}

public static class IceFlavors
{
    public const int Count = 3;
    public const float MatchMultiplier = 2f;
    public const float WrongMultiplier = 0.5f;
    /// <summary>Normale Gegner: richtige Sorte +50 %, falsche −25 % (Faktor 2 statt 4).</summary>
    public const float MildMatchMultiplier = 1.5f;
    public const float MildWrongMultiplier = 0.75f;

    public static IceFlavor Next(IceFlavor f) => f switch
    {
        IceFlavor.Strawberry => IceFlavor.Pistachio,
        IceFlavor.Pistachio => IceFlavor.Blueberry,
        _ => IceFlavor.Strawberry,
    };

    /// <summary>Schadensfaktor einer Sorte gegen eine Mützenfarbe.</summary>
    public static float Multiplier(IceFlavor shot, IceFlavor cap, bool strict = true) =>
        cap == IceFlavor.None || shot == IceFlavor.None ? 1f
        : shot == cap ? (strict ? MatchMultiplier : MildMatchMultiplier)
        : strict ? WrongMultiplier : MildWrongMultiplier;

    public static IceFlavor FromIndex(int i) => (IceFlavor)(1 + (i % Count + Count) % Count);
}
