using System;
using System.Collections.Generic;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Run;

/// <summary>
/// Dauerhafte Verbesserungen der Werkstatt (GDD 11.4, Plan 5.5, erste Stufe 07.12.2026). Wenige, spürbare Stufen statt
/// vieler kleiner Prozente. Die Kühltruhe zahlt auf die Signatur ein (längeres Ketten-Fenster).
/// </summary>
public enum WorkshopUpgrade : byte
{
    /// <summary>Verstärkte Stoßstange: mehr Lebenspunkte.</summary>
    Bumper,
    /// <summary>Sparsamer Motor: weniger Spritverbrauch.</summary>
    Engine,
    /// <summary>Bessere Kühltruhe: die Trinkgeld-Kette schmilzt langsamer.</summary>
    Cooler,
    /// <summary>Stärkerer Magnet: Drops aus größerer Entfernung einsammeln.</summary>
    Magnet,
}

/// <summary>Was eine Runde zum Profil beiträgt.</summary>
public readonly record struct RunSummary(
    bool Solo, int Tips, int Stops, bool FinalDelivered, bool Wrecked, int Points, char Rank, TruckTrophy Trophies, float Seconds,
    float DriveSecondsP1 = 0f, float DriveSecondsP2 = 0f, int WreckDriver = 0, int Swaps = 0, ShiftLevel Shift = ShiftLevel.Early);

/// <summary>
/// Firmenzentrale, erste Stufe (Plan 5.5): Trinkgeld-Konto über Runden, Werkstatt mit vier Verbesserungen zu je drei
/// Stufen, Duo-Statistik und Trophäen-Vitrine (jede Trophäe, die je am Wagen hing). Enginefrei; das Spiel speichert die
/// Werte über <see cref="ToValues"/> und lädt sie mit <see cref="FromValues"/>.
/// </summary>
public sealed partial class MetaProfile
{
    public const int MaxLevel = 3;
    /// <summary>Preis der Stufen 1, 2, 3 in Trinkgeld. Eine gute Runde bringt grob 80–150 (Schätzung 07.12.2026).</summary>
    public static readonly int[] Costs = { 50, 120, 250 };
    public static readonly WorkshopUpgrade[] All = { WorkshopUpgrade.Bumper, WorkshopUpgrade.Engine, WorkshopUpgrade.Cooler, WorkshopUpgrade.Magnet };
    public const string Source = "werkstatt";

    // Wirkung je Stufe.
    public const float HpPerLevel = 10f;
    public const float FuelSavingPerLevel = 0.1f;
    public const float CoolingPerLevel = 1f;
    public const float MagnetPerLevel = 0.2f;

    private readonly int[] _levels = new int[All.Length];

    /// <summary>Trinkgeld auf dem Konto (verdient minus ausgegeben).</summary>
    public int Tips { get; set; }
    public int TipsEarned { get; private set; }

    /// <summary>Trinkgeld außerhalb einer Schicht (Rennmodus, 30.12.2026).</summary>
    public void EarnTips(int tips)
    {
        Tips += Math.Max(0, tips);
        TipsEarned += Math.Max(0, tips);
    }

    public int RunsSolo { get; private set; }
    public int RunsDuo { get; private set; }
    public int Stops { get; private set; }
    public int FinalDeliveries { get; private set; }
    public int Wrecks { get; private set; }
    public int BestSolo { get; private set; }
    public int BestDuo { get; private set; }
    public int Minutes { get; private set; }
    /// <summary>Jede Trophäe, die je am Wagen hing.</summary>
    public TruckTrophy TrophiesEver { get; private set; }

    public int Runs => RunsSolo + RunsDuo;

    public int Level(WorkshopUpgrade u) => _levels[(int)u];

    /// <summary>Preis der nächsten Stufe, oder null, wenn schon voll ausgebaut.</summary>
    public int? NextCost(WorkshopUpgrade u) => Level(u) >= MaxLevel ? null : Costs[Level(u)];

    public bool CanBuy(WorkshopUpgrade u) => NextCost(u) is { } c && Tips >= c;

    public bool TryBuy(WorkshopUpgrade u)
    {
        if (NextCost(u) is not { } cost || Tips < cost) return false;
        Tips -= cost;
        _levels[(int)u]++;
        return true;
    }

    /// <summary>Kette: zusätzliche Sekunden Kühlung pro Glied (für <see cref="ShiftScore.WindowBonus"/>).</summary>
    public float CoolingBonus => Level(WorkshopUpgrade.Cooler) * CoolingPerLevel;

    /// <summary>Werkstatt-Stufen als Modifikatoren auf die Werte der Runde legen (einmal zu Rundenbeginn).</summary>
    public void Apply(RunStats stats)
    {
        stats.RemoveSource(Source);
        if (Level(WorkshopUpgrade.Bumper) > 0)
            stats.Add(StatId.MaxHp, new StatModifier(StatModifierKind.Flat, Level(WorkshopUpgrade.Bumper) * HpPerLevel, Source));
        if (Level(WorkshopUpgrade.Engine) > 0)
            stats.Add(StatId.FuelConsumption, new StatModifier(StatModifierKind.PercentAdditive, -Level(WorkshopUpgrade.Engine) * FuelSavingPerLevel, Source));
        if (Level(WorkshopUpgrade.Magnet) > 0)
            stats.Add(StatId.PickupRadius, new StatModifier(StatModifierKind.PercentAdditive, Level(WorkshopUpgrade.Magnet) * MagnetPerLevel, Source));
    }

    /// <summary>Runde buchen: Trinkgeld aufs Konto, Statistik, Vitrine. Gibt true zurück, wenn es ein neuer Bestwert ist.</summary>
    public bool BookRun(in RunSummary s)
    {
        bool giftBefore = IsVehicleUnlocked(GiftVehicle);
        int tips = Math.Max(0, s.Tips);
        Tips += tips;
        TipsEarned += tips;
        if (s.Solo) RunsSolo++; else RunsDuo++;
        Stops += Math.Max(0, s.Stops);
        if (s.FinalDelivered) FinalDeliveries++;
        BookGift(giftBefore);
        if (s.Wrecked) Wrecks++;
        Minutes += (int)(s.Seconds / 60f);
        TrophiesEver |= s.Trophies;
        if (!s.Solo) BookDuo(s);
        ShiftUnlockedByLastRun = BookShift(s.Shift, s.FinalDelivered);
        bool best = s.Points > (s.Solo ? BestSolo : BestDuo);
        if (s.Solo) BestSolo = Math.Max(BestSolo, s.Points);
        else BestDuo = Math.Max(BestDuo, s.Points);
        return best && s.Points > 0;
    }

    public int TrophiesEverCount
    {
        get
        {
            int n = 0;
            foreach (var t in ShiftScore.AllTrophies) if ((TrophiesEver & t) != 0) n++;
            return n;
        }
    }

    // ---------- Speichern ----------

    public Dictionary<string, int> ToValues()
    {
        var v = new Dictionary<string, int>
        {
            ["trinkgeld"] = Tips,
            ["trinkgeld_verdient"] = TipsEarned,
            ["runden_solo"] = RunsSolo,
            ["runden_duo"] = RunsDuo,
            ["lieferstopps"] = Stops,
            ["schlusslieferungen"] = FinalDeliveries,
            ["wracks"] = Wrecks,
            ["bestwert_solo"] = BestSolo,
            ["bestwert_duo"] = BestDuo,
            ["minuten"] = Minutes,
            ["trophaeen"] = (int)TrophiesEver,
        };
        foreach (var u in All) v["stufe_" + u.ToString().ToLowerInvariant()] = Level(u);
        AddDuoValues(v);
        AddFleetValues(v);
        WriteCodex(v);
        WriteHints(v);
        WriteSoloStyle(v);
        AddShiftValues(v);
        return v;
    }

    /// <summary>Aus gespeicherten Werten; Fehlendes bleibt 0, Unsinniges wird begrenzt.</summary>
    public static MetaProfile FromValues(IReadOnlyDictionary<string, int> v)
    {
        int Get(string k) => v.TryGetValue(k, out int x) ? Math.Max(0, x) : 0;
        var p = new MetaProfile
        {
            Tips = Get("trinkgeld"),
            TipsEarned = Get("trinkgeld_verdient"),
            RunsSolo = Get("runden_solo"),
            RunsDuo = Get("runden_duo"),
            Stops = Get("lieferstopps"),
            FinalDeliveries = Get("schlusslieferungen"),
            Wrecks = Get("wracks"),
            BestSolo = Get("bestwert_solo"),
            BestDuo = Get("bestwert_duo"),
            Minutes = Get("minuten"),
            TrophiesEver = (TruckTrophy)(Get("trophaeen") & 0xFF),
        };
        foreach (var u in All) p._levels[(int)u] = Math.Min(MaxLevel, Get("stufe_" + u.ToString().ToLowerInvariant()));
        p.ReadDuoValues(Get);
        p.ReadFleetValues(Get);
        p.ReadCodex(Get);
        p.ReadHints(Get);
        p.ReadSoloStyle(Get);
        p.ReadShiftValues(Get);
        return p;
    }
}
