using System;
using System.Collections.Generic;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Run;

/// <summary>
/// Schwierigkeitsstufen „Schichten“ (GDD 11.4, Plan 7.3, 10.12.2026), angelehnt an die Hitze-Stufen in Hades: Jede Stufe
/// bringt genau eine neue Regel und behält die der Stufen darunter. Die Frühschicht ist das normale Spiel. Die nächste
/// Stufe öffnet, sobald auf der höchsten offenen Stufe die Schlusslieferung geklappt hat (Solo oder zu zweit, jedes Biom).
/// Als Ausgleich gibt es Schichtzulage auf das Trinkgeld der Runde.
/// </summary>
public enum ShiftLevel : byte
{
    /// <summary>Normales Spiel, keine Zusatzregel.</summary>
    Early,
    /// <summary>Feierabendverkehr: mehr Gegner, die zusammen nicht mehr Erfahrung bringen als sonst.</summary>
    Late,
    /// <summary>Halbe Sicht: Dunkelheit außerhalb der Scheinwerfer (nur Darstellung, der Kern rechnet gleich).</summary>
    Night,
    /// <summary>Müde Beine, zähe Gegner: mehr Lebenspunkte bei allen Gegnern und Bossen.</summary>
    Double,
    /// <summary>Wochenendkundschaft: Kunden warten kürzer.</summary>
    Weekend,
    /// <summary>Feiertag, Werkstatt zu: der Wagen nimmt mehr Schaden, Lieferstopps reparieren nur halb so viel.</summary>
    Holiday,
}

/// <summary>Regeln einer Schicht. Alle Werte gelten ab ihrer Stufe für alle höheren mit.</summary>
public readonly record struct ShiftRules(ShiftLevel Level)
{
    public const ShiftLevel Max = ShiftLevel.Holiday;
    public const int Count = (int)Max + 1;
    public const string Source = "schicht";

    /// <summary>Spätschicht: so viel mehr Gegner auf dem Feld (bis zur gemessenen Obergrenze).</summary>
    public const float LateEnemyFactor = 1.25f;
    /// <summary>
    /// Spätschicht: Erfahrung je Gegner, damit die zusätzlichen Gegner nicht schneller hochleveln. Ohne den Ausgleich
    /// hielten die Bots (Werkstatt 3) in der Spätschicht länger durch als in der Frühschicht (8,8 gegen 8,0 min).
    /// </summary>
    public const float LateXpFactor = 1f / LateEnemyFactor;
    /// <summary>Doppelschicht: Lebenspunkte aller Gegner und Bosse.</summary>
    public const float DoubleEnemyHpFactor = 1.3f;
    /// <summary>Wochenendschicht: Geduld der Kunden (25 s → 16 s).</summary>
    public const float WeekendPatienceFactor = 0.65f;
    /// <summary>Feiertagsschicht: Schaden am Wagen und Anteil der Reparatur am Lieferstopp.</summary>
    public const float HolidayDamageFactor = 1.25f;
    public const float HolidayRepairFactor = 0.5f;
    /// <summary>Schichtzulage je Stufe auf das Trinkgeld der Runde.</summary>
    public const float TipBonusPerLevel = 0.15f;

    public int Index => (int)Level;

    public float EnemyCountFactor => Level >= ShiftLevel.Late ? LateEnemyFactor : 1f;
    public bool Dark => Level >= ShiftLevel.Night;
    public float EnemyHpFactor => Level >= ShiftLevel.Double ? DoubleEnemyHpFactor : 1f;
    public float PatienceFactor => Level >= ShiftLevel.Weekend ? WeekendPatienceFactor : 1f;
    public float DamageTakenFactor => Level >= ShiftLevel.Holiday ? HolidayDamageFactor : 1f;
    public float RepairFactor => Level >= ShiftLevel.Holiday ? HolidayRepairFactor : 1f;

    /// <summary>
    /// Schichtereignisse pro Runde (<see cref="ShiftEvent"/>, Gutachten 18.12.2026, Punkt 27): Früh keine, Spät und
    /// Nacht eins, Doppel und Wochenende zwei, Feiertag drei.
    /// </summary>
    public int EventCount => Level switch
    {
        ShiftLevel.Early => 0,
        ShiftLevel.Late or ShiftLevel.Night => 1,
        ShiftLevel.Double or ShiftLevel.Weekend => 2,
        _ => 3,
    };

    /// <summary>Reparatur am Lieferstopp als Anteil der Höchst-HP.</summary>
    public float RepairOnDelivery => RunDirector.RepairOnDelivery * RepairFactor;

    /// <summary>Reparatur je nach Belohnung des Stopps (Wahl: Werkstatt mehr, Großbestellung keine).</summary>
    public float RepairFor(StopReward reward) => reward switch
    {
        StopReward.Workshop => RunDirector.RepairWorkshop * RepairFactor,
        StopReward.BigOrder => 0f,
        _ => RepairOnDelivery,
    };

    /// <summary>Kartenwahlen, die ein Stopp gibt (Werkstatt keine, Großbestellung zwei).</summary>
    public static int DraftsFor(StopReward reward) => reward switch
    {
        StopReward.Workshop => 0,
        StopReward.BigOrder => 2,
        _ => 1,
    };

    /// <summary>Schichtzulage in Prozent (für Menü und Endbildschirm).</summary>
    public int TipBonusPercent => (int)MathF.Round(Index * TipBonusPerLevel * 100f);

    /// <summary>Trinkgeld der Runde mit Schichtzulage (aufgerundet, damit jede Zulage spürbar ist).</summary>
    public int TipsWithBonus(int tips) => tips <= 0 ? Math.Max(0, tips) : (int)MathF.Ceiling(tips * (1f + Index * TipBonusPerLevel) - 0.001f);

    /// <summary>Die Stufen, deren Regel in dieser Schicht gilt (ohne Frühschicht), aufsteigend.</summary>
    public IEnumerable<ShiftLevel> ActiveRules()
    {
        for (var l = ShiftLevel.Late; l <= Level; l++) yield return l;
    }

    public static ShiftLevel Clamp(int level) => (ShiftLevel)Math.Clamp(level, 0, (int)Max);

    /// <summary>
    /// Regeln auf den Kampf legen (Host und lokal, einmal zu Rundenbeginn nach Wagen und Werkstatt). Ruft man es mit der
    /// Frühschicht auf, nimmt es frühere Schicht-Regeln wieder heraus.
    /// </summary>
    public void Apply(CombatWorld w)
    {
        w.Stats.RemoveSource(Source);
        if (EnemyCountFactor != 1f)
            w.Stats.Add(StatId.EnemySpawnRate, new StatModifier(StatModifierKind.PercentMultiplicative, EnemyCountFactor - 1f, Source));
        if (Level >= ShiftLevel.Late)
            w.Stats.Add(StatId.XpGain, new StatModifier(StatModifierKind.PercentMultiplicative, LateXpFactor - 1f, Source));
        if (DamageTakenFactor != 1f)
            w.Stats.Add(StatId.CollisionDamageTaken, new StatModifier(StatModifierKind.PercentMultiplicative, DamageTakenFactor - 1f, Source));
        w.Enemies.HpScale = EnemyHpFactor;
        w.Customers.PatienceScale = PatienceFactor;
        w.EventPlan = ShiftEventPlan.For(Level, w.Seed, !w.IsDrivingSchool);
    }
}

/// <summary>Freischalten und Auswahl der Schichten im Profil (Firmenzentrale).</summary>
public sealed partial class MetaProfile
{
    /// <summary>Höchste Schicht mit geschaffter Schlusslieferung, -1 = noch keine.</summary>
    public int ShiftCleared { get; private set; } = -1;
    private ShiftLevel _shiftChosen;

    /// <summary>Höchste spielbare Schicht: eine über der höchsten geschafften.</summary>
    public ShiftLevel MaxShiftUnlocked => ShiftRules.Clamp(ShiftCleared + 1);

    public bool IsShiftUnlocked(ShiftLevel l) => l <= MaxShiftUnlocked;

    /// <summary>Zuletzt gewählte Schicht (bleibt über Neustarts), nie über der höchsten offenen.</summary>
    public ShiftLevel ChosenShift
    {
        get => _shiftChosen <= MaxShiftUnlocked ? _shiftChosen : MaxShiftUnlocked;
        set => _shiftChosen = ShiftRules.Clamp((int)value);
    }

    /// <summary>Nächste offene Schicht im Kreis (nach der höchsten offenen wieder die Frühschicht).</summary>
    public ShiftLevel NextShift(ShiftLevel current) => current >= MaxShiftUnlocked ? ShiftLevel.Early : current + 1;

    /// <summary>Die zuletzt gebuchte Runde (<see cref="BookRun"/>) hat eine neue Schicht geöffnet.</summary>
    public bool ShiftUnlockedByLastRun { get; private set; }

    /// <summary>
    /// Runde auf dieser Schicht geschafft? Gibt true zurück, wenn dadurch eine neue Schicht öffnet. Höchstens eine Stufe
    /// pro Runde: Wer online in der hohen Schicht eines Gastgebers mitfährt, überspringt damit nicht die eigenen.
    /// </summary>
    public bool BookShift(ShiftLevel level, bool finalDelivered)
    {
        int cleared = Math.Min((int)level, (int)MaxShiftUnlocked);
        if (!finalDelivered || cleared <= ShiftCleared) return false;
        var before = MaxShiftUnlocked;
        ShiftCleared = cleared;
        return MaxShiftUnlocked > before;
    }

    private void AddShiftValues(Dictionary<string, int> v)
    {
        // +1, weil gespeicherte Werte nie negativ sind (0 = noch keine Schicht geschafft).
        v["schicht_geschafft"] = ShiftCleared + 1;
        v["schicht_wahl"] = (int)_shiftChosen;
    }

    private void ReadShiftValues(Func<string, int> get)
    {
        ShiftCleared = Math.Min((int)ShiftRules.Max, get("schicht_geschafft") - 1);
        _shiftChosen = ShiftRules.Clamp(get("schicht_wahl"));
    }
}
