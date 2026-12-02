namespace ZweiAmSteuer.Core.Stats;

/// <summary>Art, wie ein Modifikator auf einen Wert wirkt (GDD 15.3).</summary>
public enum StatModifierKind
{
    /// <summary>Wird zum Basiswert addiert, z. B. +5 Rammschaden.</summary>
    Flat,

    /// <summary>Prozentwerte werden zuerst summiert, dann einmal angewendet, z. B. +10 % und +15 % = +25 %.</summary>
    PercentAdditive,

    /// <summary>Jeder Wert multipliziert einzeln, z. B. ×1,5 und ×1,2 = ×1,8.</summary>
    PercentMultiplicative,
}

/// <summary>Ein einzelner Modifikator. <paramref name="Source"/> identifiziert die Herkunft (Karte, Passiv-Modul, Werkstatt), damit er gezielt entfernt werden kann.</summary>
/// <param name="Value">Bei Flat ein absoluter Wert, bei Prozent-Arten ein Anteil (0,25 = +25 %).</param>
public readonly record struct StatModifier(StatModifierKind Kind, float Value, string Source);
