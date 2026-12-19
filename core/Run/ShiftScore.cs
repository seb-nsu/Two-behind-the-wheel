using System;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Net;

namespace ZweiAmSteuer.Core.Run;

/// <summary>Tagesaufträge der Chefin (Richtung A, entschieden 06.12.2026): drei pro Runde, gelten die ganze Schicht.</summary>
public enum DailyGoal : byte
{
    None,
    /// <summary>Eine Kette von mindestens N Gliedern schaffen.</summary>
    ChainLength,
    /// <summary>N Kunden bedienen.</summary>
    ServeCustomers,
    /// <summary>N Gegner überfahren.</summary>
    RamKills,
    /// <summary>N Drift-Turbos zünden.</summary>
    DriftTurbos,
    /// <summary>N Lieferstopps schaffen.</summary>
    Deliveries,
    /// <summary>N Sachen mit dem Greifhaken werfen.</summary>
    HookThrows,
    /// <summary>Einen Boss besiegen.</summary>
    Boss,
    /// <summary>N Punkte Schicht-Wertung.</summary>
    Score,
}

/// <summary>
/// Trophäen am Wagen (Richtung C als zweite Schicht, 07.12.2026): Wer etwas Besonderes schafft, sieht es danach am
/// eigenen Eiswagen. Jede Runde baut so einen anderen Wagen. Nur Optik und Anerkennung, keine Werte.
/// </summary>
[Flags]
public enum TruckTrophy : byte
{
    None = 0,
    /// <summary>Gartenzwerg als Kühlerfigur: viele Gegner überfahren.</summary>
    GnomeOrnament = 1,
    /// <summary>Riesenwaffel aufs Dach: lange Kette.</summary>
    GiantWaffle = 2,
    /// <summary>Krabbenschere an der Stoßstange: einen Boss besiegt.</summary>
    CrabClaw = 4,
    /// <summary>Trinkgeldglas auf der Theke: viele Kunden bedient.</summary>
    TipJar = 8,
    /// <summary>Flammen-Aufkleber an den Seiten: viele Drift-Turbos.</summary>
    FlameDecals = 16,
    /// <summary>Möwenfeder-Wimpel am Heck: viele Würfe mit dem Greifhaken.</summary>
    HookPennant = 32,
}

/// <summary>Zählerstände seit Rundenbeginn. Die Wertung bildet die Differenzen selbst.</summary>
public struct ShiftSignals
{
    public int Served;
    public int RamKills;
    public int DriftTurbos;
    public int Delivered;
    public int HookThrows;
    public int Bosses;
    public float DamageTaken;
    /// <summary>Bimmel-Kunden (haben die Bimmel gehört, dann bedient); zählen zusätzlich zu <see cref="Served"/>.</summary>
    public int ChimeServes;
}

/// <summary>
/// Schicht-Wertung (Richtung A „Lieferdienst mit Ketten“, docs/review/SPIELGEFUEHL-2026-12.md):
/// <list type="bullet">
/// <item><b>Trinkgeld-Kette:</b> Kunden, Lieferstopps und Bosse sind Glieder. Drift-Turbos, Würfe und Ramm-Kills geben Punkte und
/// kühlen nach, halten die Kette aber nicht allein (KI-Gutachten 11.12.2026: sonst lohnt es, am Kunden vorbeizufahren).
/// Jedes Glied füllt die Kühlung wieder auf; danach schmilzt sie. Schaden am Wagen lässt sie schneller schmelzen.
/// Ist sie leer, reißt die Kette. Je länger die Kette, desto höher der Multiplikator (bis ×5) und desto kürzer das Fenster.</item>
/// <item><b>Tagesaufträge:</b> drei feste Ziele pro Runde, jedes gibt einen Stern und Trinkgeld.</item>
/// <item><b>Rang:</b> S bis D aus Punkten, Sternen und Lieferungen.</item>
/// </list>
/// Rechnet nur auf dem Host; der Gast bekommt den Stand über den Snapshot.
/// </summary>
public sealed class ShiftScore
{
    public const int GoalCount = 3;
    /// <summary>Kühlung nach einem Glied bei Kette 0; sinkt pro Glied, nie unter <see cref="MinWindow"/>.</summary>
    public const float BaseWindow = 20f;
    public const float MinWindow = 10f;
    public const float WindowPerLink = 0.2f;
    /// <summary>Sekunden Kühlung, die ein Schadenspunkt kostet.</summary>
    public const float MeltPerDamage = 0.3f;
    /// <summary>Sekunden Kühlung pro Ramm-Kill während einer Kette (höchstens bis zum vollen Fenster).</summary>
    public const float CoolingPerRamKill = 0.15f;
    /// <summary>Sekunden Kühlung pro Drift-Turbo oder Wurf während einer Kette. Ein Turbo braucht mindestens 1,5 s Drift,
    /// Dauer-Drift hält die Kühlung also höchstens auf der Stelle: Nur Kunden, Lieferstopps und Bosse füllen sie ganz.
    /// Fenster 20 → 10 s (11.12.2026), weil Kunden nur alle 14–22 s kommen.</summary>
    public const float CoolingPerManeuver = 1.5f;
    public const float MaxMultiplier = 5f;
    public const int TipsPerStar = 20;

    // Punkte pro Ereignis, vor Multiplikator.
    public const int PointsCustomer = 100;
    /// <summary>Zusatz für einen Bimmel-Kunden (kein eigenes Glied, das Glied gibt schon der Kunde).</summary>
    public const int PointsChimeCustomer = 50;
    public const int PointsDriftTurbo = 30;
    public const int PointsRamKill = 2;
    public const int PointsHookThrow = 40;
    public const int PointsDelivery = 300;
    public const int PointsBoss = 500;
    /// <summary>
    /// Glieder für einen besiegten Boss (vorher 3): Die Kühlung ist danach voll, der Multiplikator steigt um 0,5.
    /// Damit lohnt sich der zweite Boss vor der Schlusslieferung (Gutachten 11.12.2026, Punkt 19).
    /// </summary>
    public const int BossLinks = 5;
    public const int PointsPerStar = 500;
    public const int PointsPerDelivery = 300;
    /// <summary>Schlusslieferung (Final-Sprint): Grundwert vor Multiplikator.</summary>
    public const int PointsFinal = 1500;
    /// <summary>Pünktlichkeit: Punkte pro Sekunde, die vor 15:00 übrig sind.</summary>
    public const int PointsPerSecondEarly = 10;
    /// <summary>Am Ende der Nachspielzeit ist nur noch dieser Anteil übrig (das Eis ist halb geschmolzen).</summary>
    public const float LateMinFactor = 0.4f;

    /// <summary>Lieferaufträge: der erste Tagesauftrag kommt immer von hier, damit die Schicht ums Liefern geht (11.12.2026).</summary>
    private static readonly DailyGoal[] DeliveryPool =
    {
        DailyGoal.ServeCustomers, DailyGoal.ChainLength, DailyGoal.Deliveries,
    };

    private static readonly DailyGoal[] Pool =
    {
        DailyGoal.ChainLength, DailyGoal.ServeCustomers, DailyGoal.RamKills, DailyGoal.DriftTurbos,
        DailyGoal.Deliveries, DailyGoal.HookThrows, DailyGoal.Boss, DailyGoal.Score,
    };

    /// <summary>Gehört der Auftrag zum Liefern (Kunden, Kette, Lieferstopps)?</summary>
    public static bool IsDeliveryGoal(DailyGoal g) => Array.IndexOf(DeliveryPool, g) >= 0;

    private ShiftSignals _last;
    private bool _hasLast;

    public int Chain { get; private set; }
    public int BestChain { get; private set; }
    /// <summary>Restliche Kühlung in Sekunden; 0 = keine Kette.</summary>
    public float Cooling { get; private set; }
    /// <summary>Kühlung, auf die das letzte Glied aufgefüllt hat (für die Anzeige als Anteil).</summary>
    public float CoolingMax { get; private set; } = BaseWindow;
    public int Score { get; private set; }
    /// <summary>Zusätzliches Trinkgeld aus Kunden, die während einer Kette bedient wurden; der Aufrufer bucht es.</summary>
    public int BonusTips { get; private set; }
    public int ChainsBroken { get; private set; }
    /// <summary>Punkte der Schlusslieferung (eigene Zeile auf dem Endbildschirm), 0 = nicht ausgeliefert.</summary>
    public int FinalBonus { get; private set; }

    public DailyGoal[] Goals { get; } = new DailyGoal[GoalCount];
    public bool[] GoalDone { get; } = new bool[GoalCount];
    public int Stars { get; private set; }
    /// <summary>Zählt hoch, wenn ein Auftrag erfüllt wurde (Banner und Ton auf beiden Seiten).</summary>
    public byte GoalSeq { get; private set; }
    public DailyGoal LastGoalDone { get; private set; }

    public event Action<DailyGoal>? GoalCompleted;

    /// <summary>Zusätzliche Sekunden Kühlung pro Glied aus der Werkstatt (Kühltruhe, <see cref="MetaProfile"/>).</summary>
    public float WindowBonus { get; set; }

    /// <summary>Trophäen, die schon am Wagen hängen.</summary>
    public TruckTrophy Trophies { get; private set; }
    /// <summary>Zählt hoch, wenn eine Trophäe dazukommt (Banner und Ton auf beiden Seiten).</summary>
    public byte TrophySeq { get; private set; }
    public TruckTrophy LastTrophy { get; private set; }
    public event Action<TruckTrophy>? TrophyEarned;

    /// <summary>Reihenfolge für Anzeige und Endbildschirm.</summary>
    public static readonly TruckTrophy[] AllTrophies =
    {
        TruckTrophy.GnomeOrnament, TruckTrophy.GiantWaffle, TruckTrophy.CrabClaw,
        TruckTrophy.TipJar, TruckTrophy.FlameDecals, TruckTrophy.HookPennant,
    };

    /// <summary>
    /// Schwelle je Trophäe. Geschätzt aus der Bot-Simulation 07.12.2026: Gute Bots (sterben nach rund 7 min) schaffen ein bis zwei pro Runde,
    /// alle sechs nur eine sehr gute volle Schicht.
    /// </summary>
    public static int TrophyTarget(TruckTrophy t) => t switch
    {
        TruckTrophy.GnomeOrnament => 1000,
        TruckTrophy.GiantWaffle => 20,
        TruckTrophy.CrabClaw => 1,
        TruckTrophy.TipJar => 14,
        TruckTrophy.FlameDecals => 20,
        TruckTrophy.HookPennant => 8,
        _ => int.MaxValue,
    };

    public int TrophyProgress(TruckTrophy t, in ShiftSignals s) => t switch
    {
        TruckTrophy.GnomeOrnament => s.RamKills,
        TruckTrophy.GiantWaffle => BestChain,
        TruckTrophy.CrabClaw => s.Bosses,
        TruckTrophy.TipJar => s.Served,
        TruckTrophy.FlameDecals => s.DriftTurbos,
        TruckTrophy.HookPennant => s.HookThrows,
        _ => 0,
    };

    public int TrophyCount
    {
        get
        {
            int n = 0;
            foreach (var t in AllTrophies) if ((Trophies & t) != 0) n++;
            return n;
        }
    }

    public float Multiplier => 1f + MathF.Min(Chain, 40) / 10f;

    public static int Target(DailyGoal g) => g switch
    {
        DailyGoal.ChainLength => 12,
        DailyGoal.ServeCustomers => 8,
        DailyGoal.RamKills => 120,
        DailyGoal.DriftTurbos => 12,
        DailyGoal.Deliveries => 2,
        DailyGoal.HookThrows => 6,
        DailyGoal.Boss => 1,
        DailyGoal.Score => 6000,
        _ => 0,
    };

    /// <summary>
    /// Drei verschiedene Aufträge ziehen (zu Rundenbeginn, gleich auf Host und lokal). Der erste ist immer ein Lieferauftrag,
    /// die beiden anderen kommen aus dem ganzen Pool.
    /// </summary>
    public void PickGoals(DeterministicRandom rng)
    {
        Goals[0] = DeliveryPool[(int)(rng.NextFloat() * DeliveryPool.Length) % DeliveryPool.Length];
        Span<int> idx = stackalloc int[Pool.Length];
        for (int i = 0; i < idx.Length; i++) idx[i] = i;
        for (int i = idx.Length - 1; i > 0; i--)
        {
            int j = (int)(rng.NextFloat() * (i + 1)) % (i + 1);
            (idx[i], idx[j]) = (idx[j], idx[i]);
        }
        int k = 1;
        for (int i = 0; i < idx.Length && k < GoalCount; i++)
        {
            if (Pool[idx[i]] == Goals[0]) continue;
            Goals[k++] = Pool[idx[i]];
        }
        Array.Clear(GoalDone);
    }

    /// <summary>Fortschritt eines Auftrags (für die Anzeige).</summary>
    public int Progress(DailyGoal g, in ShiftSignals s) => g switch
    {
        DailyGoal.ChainLength => BestChain,
        DailyGoal.ServeCustomers => s.Served,
        DailyGoal.RamKills => s.RamKills,
        DailyGoal.DriftTurbos => s.DriftTurbos,
        DailyGoal.Deliveries => s.Delivered,
        DailyGoal.HookThrows => s.HookThrows,
        DailyGoal.Boss => s.Bosses,
        DailyGoal.Score => Score,
        _ => 0,
    };

    /// <summary>So schnell schmilzt die Kette (Schichtereignis Kühlungsdefekt: doppelt). 1 = normal.</summary>
    public float MeltFactor { get; set; } = 1f;

    public void Tick(float dt, in ShiftSignals s)
    {
        if (!_hasLast) { _last = s; _hasLast = true; }

        float damage = s.DamageTaken - _last.DamageTaken;
        if (Chain > 0)
        {
            Cooling -= dt * MeltFactor + MathF.Max(0f, damage) * MeltPerDamage;
            if (Cooling <= 0f) Break();
        }

        int served = s.Served - _last.Served;
        for (int i = 0; i < served; i++)
        {
            Link(1, PointsCustomer);
            // Kunden in der Kette zahlen mehr: ab ×2 ein Schein extra pro vollem Multiplikator.
            BonusTips += (int)(CombatWorld.CustomerTips * (Multiplier - 1f));
        }
        int chimed = s.ChimeServes - _last.ChimeServes;
        if (chimed > 0) Score += (int)(chimed * PointsChimeCustomer * Multiplier);
        // Drift-Turbos und Würfe: Punkte und etwas Kühlung, aber kein Glied (KI-Gutachten 11.12.2026).
        for (int i = 0; i < s.DriftTurbos - _last.DriftTurbos; i++) Maneuver(PointsDriftTurbo);
        for (int i = 0; i < s.HookThrows - _last.HookThrows; i++) Maneuver(PointsHookThrow);
        for (int i = 0; i < s.Delivered - _last.Delivered; i++) Link(2, PointsDelivery);
        for (int i = 0; i < s.Bosses - _last.Bosses; i++) Link(BossLinks, PointsBoss);

        // Rammen zählt nicht als Glied (sonst hält Dauerrammen jede Kette, Bot-Test 06.12.2026), kühlt aber etwas nach.
        int rams = s.RamKills - _last.RamKills;
        if (rams > 0)
        {
            Score += (int)(rams * PointsRamKill * Multiplier);
            if (Chain > 0) Cooling = MathF.Min(CoolingMax, Cooling + rams * CoolingPerRamKill);
        }

        for (int k = 0; k < GoalCount; k++)
        {
            if (GoalDone[k] || Goals[k] == DailyGoal.None) continue;
            if (Progress(Goals[k], s) < Target(Goals[k])) continue;
            GoalDone[k] = true;
            Stars++;
            LastGoalDone = Goals[k];
            GoalSeq++;
            GoalCompleted?.Invoke(Goals[k]);
        }

        foreach (var t in AllTrophies)
        {
            if ((Trophies & t) != 0 || TrophyProgress(t, s) < TrophyTarget(t)) continue;
            Trophies |= t;
            LastTrophy = t;
            TrophySeq++;
            TrophyEarned?.Invoke(t);
        }

        _last = s;
    }

    private void Link(int links, int points)
    {
        // Punkte mit dem Multiplikator vor dem Glied: das erste Glied zählt einfach.
        Score += (int)(points * Multiplier);
        Chain += links;
        BestChain = Math.Max(BestChain, Chain);
        CoolingMax = MathF.Max(MinWindow, BaseWindow - Chain * WindowPerLink) + WindowBonus;
        Cooling = CoolingMax;
    }

    private void Maneuver(int points)
    {
        Score += (int)(points * Multiplier);
        if (Chain > 0) Cooling = MathF.Min(CoolingMax, Cooling + CoolingPerManeuver);
    }

    private void Break()
    {
        if (Chain >= 3) ChainsBroken++;
        Chain = 0;
        Cooling = 0f;
    }

    /// <summary>
    /// Schlusswertung beim Ausliefern im Final-Sprint: Grundwert plus Pünktlichkeit, mal Ketten-Multiplikator.
    /// In der Nachspielzeit schmilzt der Wert linear bis auf <see cref="LateMinFactor"/>. Wer die Kette bis zum Kunden hält,
    /// bekommt am meisten: Das verbindet den Final-Sprint mit der Signatur.
    /// </summary>
    public static int FinalDeliveryPoints(float deliveredAt, float multiplier)
    {
        float early = MathF.Max(0f, RunDirector.RunLength - deliveredAt);
        float late = Math.Clamp((deliveredAt - RunDirector.RunLength) / RunDirector.OvertimeLength, 0f, 1f);
        float factor = 1f - late * (1f - LateMinFactor);
        return (int)MathF.Round((PointsFinal + early * PointsPerSecondEarly) * multiplier * factor);
    }

    /// <summary>Schlusslieferung buchen (einmal pro Runde).</summary>
    public int DeliverFinal(float deliveredAt)
    {
        if (FinalBonus > 0) return 0;
        FinalBonus = FinalDeliveryPoints(deliveredAt, Multiplier);
        Score += FinalBonus;
        return FinalBonus;
    }

    /// <summary>Gesamtpunkte für den Rang: Wertung plus Sterne plus Lieferungen.</summary>
    public int FinalPoints(int delivered) => Score + Stars * PointsPerStar + delivered * PointsPerDelivery;

    /// <summary>
    /// Rang S bis D. Bot-Test 06.12.2026: gute Bots sterben nach etwa 7 Minuten und landen bei B/C; S braucht eine
    /// volle Schicht mit langen Ketten. Nach Playtests mit Menschen justieren.
    /// </summary>
    public static char Rank(int finalPoints) => finalPoints switch
    {
        >= 25000 => 'S',
        >= 15000 => 'A',
        >= 8000 => 'B',
        >= 3500 => 'C',
        _ => 'D',
    };

    // ---------- Netz ----------

    public void Write(ByteWriter w)
    {
        w.UShort((ushort)Math.Min(Chain, ushort.MaxValue));
        w.UShort((ushort)Math.Min(BestChain, ushort.MaxValue));
        w.Half(Cooling);
        w.Half(CoolingMax);
        w.UInt((uint)Score);
        w.UShort((ushort)Math.Min(BonusTips, ushort.MaxValue));
        int done = 0;
        for (int k = 0; k < GoalCount; k++)
        {
            w.Byte((byte)Goals[k]);
            if (GoalDone[k]) done |= 1 << k;
        }
        w.Byte((byte)done);
        w.Byte(GoalSeq);
        w.Byte((byte)LastGoalDone);
        w.UShort((ushort)Math.Min(FinalBonus, ushort.MaxValue));
        w.Byte((byte)Trophies);
        w.Byte(TrophySeq);
        w.Byte((byte)LastTrophy);
    }

    public void Read(ref ByteReader r)
    {
        Chain = r.UShort();
        BestChain = r.UShort();
        Cooling = r.Half();
        CoolingMax = r.Half();
        Score = (int)r.UInt();
        BonusTips = r.UShort();
        int stars = 0;
        for (int k = 0; k < GoalCount; k++) Goals[k] = (DailyGoal)r.Byte();
        int done = r.Byte();
        for (int k = 0; k < GoalCount; k++)
        {
            GoalDone[k] = (done & (1 << k)) != 0;
            if (GoalDone[k]) stars++;
        }
        Stars = stars;
        GoalSeq = r.Byte();
        LastGoalDone = (DailyGoal)r.Byte();
        FinalBonus = r.UShort();
        Trophies = (TruckTrophy)r.Byte();
        TrophySeq = r.Byte();
        LastTrophy = (TruckTrophy)r.Byte();
    }
}
