namespace ZweiAmSteuer.Core.Combat;

/// <summary>
/// Eissorten des Softeis-Werfers und Mützenfarben der Zwerge (Entscheidung 04.12.2026): Der Schütze wechselt die Sorte.
/// Die passende Sorte trifft eine gleichfarbige Mütze doppelt, eine falsche nur halb. Kunden wollen eine bestimmte Sorte.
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

    public static IceFlavor Next(IceFlavor f) => f switch
    {
        IceFlavor.Strawberry => IceFlavor.Pistachio,
        IceFlavor.Pistachio => IceFlavor.Blueberry,
        _ => IceFlavor.Strawberry,
    };

    /// <summary>Schadensfaktor einer Sorte gegen eine Mützenfarbe.</summary>
    public static float Multiplier(IceFlavor shot, IceFlavor cap) =>
        cap == IceFlavor.None || shot == IceFlavor.None ? 1f : shot == cap ? MatchMultiplier : WrongMultiplier;

    public static IceFlavor FromIndex(int i) => (IceFlavor)(1 + (i % Count + Count) % Count);
}
