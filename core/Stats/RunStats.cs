using System;

namespace ZweiAmSteuer.Core.Stats;

/// <summary>
/// Werte einer Runde, die Karten verändern (GDD 7.3, 15.3). Faktoren haben den Basiswert 1,
/// Anzahlen und Chancen ihren echten Startwert.
/// </summary>
public enum StatId : byte
{
    /// <summary>Höchstgeschwindigkeit (Faktor).</summary>
    MoveSpeed,
    /// <summary>Bremskraft (Faktor, kleiner = längerer Bremsweg).</summary>
    BrakePower,
    /// <summary>Dauer des Drift-Turbos (Faktor).</summary>
    TurboDuration,
    SoftServeDamage,
    SoftServeFireRate,
    /// <summary>Krit-Chance des Softeis-Werfers (Anteil, Start 5 %).</summary>
    CritChance,
    /// <summary>Krit-Schaden (Faktor auf den Treffer, Start ×2).</summary>
    CritDamage,
    /// <summary>Zusätzlicher Krit-Schaden, solange der Fahrer driftet (Duo-Karte Drift-Scharfschütze).</summary>
    DriftCritDamage,
    /// <summary>Erlittener Kollisions- und Kontaktschaden (Faktor).</summary>
    CollisionDamageTaken,
    RamDamage,
    FuelConsumption,
    WheelDamage,
    WheelCount,
    SprinkleFireRate,
    SprinkleCount,
    /// <summary>Treibstoff pro Streusel-Salve (Anteil des Tanks).</summary>
    SprinkleFuelCost,
    /// <summary>1 = Streuselkanone montiert, 0 = Halterung belegt (Zweiter Tank).</summary>
    SprinkleMounted,
    /// <summary>Magnet-Radius für Drops (Faktor).</summary>
    PickupRadius,
    MaxHp,
    XpGain,
    /// <summary>Wie viele Gegner gleichzeitig unterwegs sind (Faktor).</summary>
    EnemySpawnRate,
}

/// <summary>Alle <see cref="StatId"/>-Werte einer Runde als <see cref="ModifiableStat"/>.</summary>
public sealed class RunStats
{
    public static readonly int Count = Enum.GetValues<StatId>().Length;

    private readonly ModifiableStat[] _stats = new ModifiableStat[Count];

    public RunStats()
    {
        for (int i = 0; i < Count; i++)
        {
            _stats[i] = new ModifiableStat(BaseValue((StatId)i), minValue: 0f);
            _stats[i].Changed += _ => Version++;
        }
    }

    /// <summary>Zählt jede Änderung hoch, damit abhängige Werte (Fahrwerte) nur bei Bedarf neu berechnet werden.</summary>
    public int Version { get; private set; }

    public float this[StatId id] => _stats[(int)id].Value;

    public ModifiableStat Stat(StatId id) => _stats[(int)id];

    public void Add(StatId id, StatModifier modifier) => _stats[(int)id].AddModifier(modifier);

    public void RemoveSource(string source)
    {
        foreach (var s in _stats) s.RemoveModifiersFromSource(source);
    }

    public static float BaseValue(StatId id) => id switch
    {
        StatId.CritChance => 0.05f,
        StatId.CritDamage => 2f,
        StatId.DriftCritDamage => 0f,
        StatId.WheelCount => 2f,
        StatId.SprinkleCount => 7f,
        StatId.SprinkleFuelCost => 0f,
        StatId.MaxHp => 100f,
        _ => 1f,
    };
}
