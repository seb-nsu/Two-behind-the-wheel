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

    // ---- Phase 3 (Aufgabe 3.9): neue Waffen, Passiv-Module, Evolutionen ----
    /// <summary>Verlangsamungsdauer des Softeis (Faktor; Passiv-Modul Kühlbox).</summary>
    SoftServeSlowTime,
    /// <summary>1 = Sahne-Mörser montiert (Sonderwaffe des Schützen, GDD 7.1).</summary>
    MortarMounted,
    MortarDamage,
    /// <summary>Ladetempo des Sahne-Mörsers (Faktor; Überladener Kondensator ×2).</summary>
    MortarChargeRate,
    /// <summary>Treibstoff pro Mörser-Schuss (Anteil des Tanks).</summary>
    MortarFuelCost,
    /// <summary>1 = Lautsprecher montiert: Schockwelle im Takt, betäubt.</summary>
    SpeakerMounted,
    SpeakerDamage,
    /// <summary>Explosionsradius geschleuderter Objekte (Faktor; Duo-Karte Greifhaken-Katapult ×2).</summary>
    HookBlastRadius,
    /// <summary>1 = brennbare Ölspur hinter dem Fahrzeug (Frittenfett-Einspritzung).</summary>
    OilTrail,
    /// <summary>1 = alle 12 Ramm-Kills laden den Sahne-Mörser sofort (Duo-Karte Rammbock-Nachlader).</summary>
    RamReload,
    /// <summary>1 = Evolution Flammenwaffel: Waffelräder ziehen eine Feuerspur.</summary>
    FlameWaffle,
    /// <summary>1 = Evolution Hirnfrost-Kanone: Softeis friert ein, Rammen zersplittert.</summary>
    BrainFreeze,
    /// <summary>Abkühltempo des Softeis-Werfers (Faktor; Kühlbox).</summary>
    SoftServeCooling,
    /// <summary>
    /// 1 = Softeis-Werfer überhitzt bei Dauerfeuer, mit aktivem Nachladen (Kompromiss-Karte Überdruck-Ventil).
    /// Seit dem Gutachten vom 18.12.2026 (Punkt 10) ist die Überhitzung sonst aus.
    /// </summary>
    SoftServeOverheat,

    // ---- Evolutionen und Kartenfamilien (Gutachten 18.12.2026, Punkt 16) ----
    /// <summary>Erlittener Kontakt- und Rückstoßschaden, solange der Fahrer driftet (Faktor; Driftreifen).</summary>
    DriftDamageTaken,
    /// <summary>Streusel-Schaden (Faktor; Evolution Regenbogen-Spur).</summary>
    SprinkleDamage,
    /// <summary>1 = Evolution Regenbogen-Spur: Driften hinterlässt eine Streusel-Spur, die Gegner bremst und verletzt.</summary>
    RainbowTrail,
    /// <summary>1 = Duo-Karte Eisbrecher: Gerammte, die überleben, frieren ein; Splitter frieren Umstehende ein.</summary>
    FrostRam,
    /// <summary>1 = Schrottsammler: Jeder Greifhaken-Wurf lädt Sonderwaffe und Sahne-Mörser.</summary>
    HookCharge,
    /// <summary>1 = Evolution Abrissbirne: Geworfenes prallt einmal weiter und schlägt ein zweites Mal ein.</summary>
    WreckingBall,
    /// <summary>Pause der Bimmel (Faktor; Glockenspiel).</summary>
    ChimeCooldown,
    /// <summary>1 = Evolution Bimmel-Bass: Der Lautsprecher knallt im Takt der Bimmel-Melodie.</summary>
    ChimeBass,
    /// <summary>1 = Duo-Karte Stammkundschaft: Bimmel-Kunden laden die Sonderwaffe.</summary>
    ChimeRegulars,
    /// <summary>Radius eigener Explosionen: Mörser, Fettbrand, Würfe (Faktor; Knallzucker).</summary>
    BlastRadius,
    /// <summary>1 = Evolution Sahne-Streubombe: Mörser-Granaten zerplatzen in vier Nachzügler.</summary>
    ClusterMortar,
    /// <summary>1 = Kompromiss-Karte Kettenreaktion: Gegner, die durch Explosionen sterben, explodieren selbst.</summary>
    ChainReaction,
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
        StatId.MortarMounted or StatId.MortarFuelCost or StatId.SpeakerMounted or StatId.OilTrail
            or StatId.RamReload or StatId.FlameWaffle or StatId.BrainFreeze or StatId.SoftServeOverheat
            or StatId.RainbowTrail or StatId.FrostRam or StatId.HookCharge or StatId.WreckingBall
            or StatId.ChimeBass or StatId.ChimeRegulars or StatId.ClusterMortar or StatId.ChainReaction => 0f,
        _ => 1f,
    };
}
