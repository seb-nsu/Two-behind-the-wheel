using System;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Net;

namespace ZweiAmSteuer.Core.Run;

/// <summary>Zusatzaufträge der Chefin (GDD 11.2): zweimal pro Runde, jeweils mit Zeitlimit.</summary>
public enum ChefOrder : byte
{
    None,
    /// <summary>„Fahrt über 20 Gartenzwerge.“ Ramm-Kills.</summary>
    RunOverGnomes,
    /// <summary>„Keine Bremse für 30 Sekunden.“</summary>
    NoBrake,
    /// <summary>„Tauscht jetzt die Plätze.“ Dachsprung mit Rollentausch.</summary>
    SwapNow,
    /// <summary>„Driftet 8 Sekunden lang.“</summary>
    DriftTime,
    /// <summary>„Werft drei Sachen mit dem Greifhaken.“</summary>
    HookThrows,
}

/// <summary>Was die Chefin über Funk sagt. Texte stehen unter <c>CHEF_&lt;Name&gt;</c> in <c>texte.csv</c>.</summary>
public enum ChefLine : byte
{
    None,
    OrderGiven,
    OrderDone,
    OrderFailed,
    StopMissed,
    Delivered,
    ReserveFuel,
    HeavyDamage,
    Veto,
    CaptainOverride,
    TeamSpirit,
    GhostTow,
    // Ab 07.12.2026 (Spielgefühl Maßnahme 5): Chefin reagiert auf Kette, Aufträge, Bimmel und Schlusskunde.
    /// <summary>Kette erreicht 10, 20, 30 … (<see cref="ChefRadio.LineValue"/> = Länge).</summary>
    ChainMilestone,
    /// <summary>Kette ab 10 gerissen (<see cref="ChefRadio.LineValue"/> = verlorene Länge).</summary>
    ChainBroken,
    GoalDone,
    ChimeCustomer,
    ChimeWasted,
    /// <summary>Hupe gedrückt, während die Bimmel noch Pause hat (mehrmals).</summary>
    Honking,
    CustomerLost,
    BossDown,
    Trophy,
    FinalDelivered,
    FinalMissed,
    /// <summary>Eine Weile Funkstille: die Chefin erzählt aus ihrem Leben (<see cref="ChefRadio.LineValue"/> = Nummer).</summary>
    Smalltalk,
}

/// <summary>Stimmung eines Funkspruchs: färbt den Text und die Platzhalter-Stimme (bis Sprachaufnahmen da sind).</summary>
public enum ChefMood : byte { Neutral, Pleased, Angry }

/// <summary>Was in diesem Tick passiert ist. Zähler sind Gesamtstände seit Rundenbeginn.</summary>
public struct ChefSignals
{
    public int RamKills;
    public int Swaps;
    public int HookThrows;
    public bool Braking;
    public bool Drifting;
    public bool Reserve;
    /// <summary>Peer (1/2), der gerade fährt: dem wird Schaden und leerer Tank angelastet.</summary>
    public int DriverPeer;
    public float DamageTaken;
    // Ab 07.12.2026: für die Reaktionen auf Kette, Aufträge und Bimmel (alles Gesamtstände seit Rundenbeginn).
    public int Chain;
    public int Stars;
    public int Trophies;
    public int Bosses;
    public int CustomersLost;
    public int ChimeServes;
    public int ChimesWasted;
    /// <summary>Hupen, während die Bimmel Pause hatte.</summary>
    public int Honks;
    /// <summary>
    /// Entscheidender Moment (Prüfpaket 11.12.2026, Punkt 21): Anfahrt auf Lieferstopp oder Schlusskunde, Halten in der
    /// Zone, Bosswarnung. Dann schweigt die Chefin (nur Nebensprüche; Antworten auf Lieferung bleiben) und hält neue Aufträge zurück.
    /// </summary>
    public bool Busy;
}

/// <summary>
/// Chefin am Funkgerät + Blame-Tracker (GDD 5, 15.3; Aufgabe 3.11). Vergibt zwei Zusatzaufträge pro Runde,
/// zählt Missgeschicke pro Spieler und wählt daraus Funksprüche. Rechnet nur auf dem Host.
/// </summary>
public sealed class ChefRadio
{
    public static readonly float[] OrderTimes = { 100f, 520f };
    public const float LineCooldown = 10f;
    public const float LineShowTime = 4.5f;
    public const int TipsPerOrder = 15;
    public const float HeavyDamageWindow = 3f;
    public const float HeavyDamage = 20f;
    /// <summary>Ab dieser Länge kommentiert die Chefin das Reißen der Kette.</summary>
    public const int ChainBrokenFrom = 10;
    /// <summary>So viele Hupen in <see cref="HonkWindow"/> Sekunden während der Bimmel-Pause, dann meckert sie.</summary>
    public const int HonksToNag = 4;
    public const float HonkWindow = 6f;
    /// <summary>Nach so viel Funkstille erzählt sie etwas (frühestens ab <see cref="SmalltalkFrom"/>).</summary>
    public const float SmalltalkAfter = 75f;
    public const float SmalltalkFrom = 120f;
    public const int SmalltalkCount = 10;

    private static readonly ChefOrder[] DuoOrders =
        { ChefOrder.RunOverGnomes, ChefOrder.NoBrake, ChefOrder.SwapNow, ChefOrder.DriftTime, ChefOrder.HookThrows };
    private static readonly ChefOrder[] SoloOrders =
        { ChefOrder.RunOverGnomes, ChefOrder.NoBrake, ChefOrder.DriftTime, ChefOrder.HookThrows };

    private int _nextOrder;
    private ChefSignals _start, _last;
    private bool _hasLast;
    private float _cooldown;
    private float _damageWindowStart, _damageWindowTime;
    private float _quiet;
    private int _smalltalk;
    private int _smalltalkOffset = -1;
    private int _honksAtWindow;
    private float _honkWindowTime;

    private bool _busy;
    public ChefOrder Order { get; private set; }
    public float OrderTimeLeft { get; private set; }
    /// <summary>Fortschritt des Auftrags (Anzahl, Sekunden).</summary>
    public float Progress { get; private set; }
    public int OrdersDone { get; private set; }
    public int OrdersFailed { get; private set; }

    // Blame-Tracker (pro Peer 1/2, Index 0 unbenutzt).
    public float[] DamageWhileDriving { get; } = new float[3];
    public int[] ReserveWhileDriving { get; } = new int[3];
    public int[] Vetos { get; } = new int[3];
    public int[] CaptainOverrides { get; } = new int[3];
    public int StopsMissed { get; private set; }

    /// <summary>Aktueller Funkspruch; <see cref="LineSeq"/> zählt hoch, wenn ein neuer kommt.</summary>
    public ChefLine Line { get; private set; }
    public byte LineSeq { get; private set; }
    /// <summary>Spieler, über den die Chefin gerade spricht (0 = beide).</summary>
    public int LinePeer { get; private set; }
    public ChefOrder LineOrder { get; private set; }
    /// <summary>Zahl zum Funkspruch (Kettenlänge, Smalltalk-Nummer), sonst 0.</summary>
    public int LineValue { get; private set; }

    /// <summary>Wie viele Textvarianten es pro Funkspruch gibt (<c>CHEF_…_1</c> bis <c>_n</c>).</summary>
    public static int Variants(ChefLine line) => line switch
    {
        ChefLine.OrderGiven => 1,
        ChefLine.GhostTow => 1,
        ChefLine.Smalltalk => SmalltalkCount,
        ChefLine.None => 0,
        _ => 3,
    };

    /// <summary>Text-Schlüssel in <c>texte.csv</c>. Die Variante kommt aus der Laufnummer, gleich auf Host und Gast.</summary>
    public static string TextKey(ChefLine line, int seq, int value, ChefOrder order)
    {
        int n = Variants(line);
        if (n == 0) return "";
        int v = 1 + (line == ChefLine.Smalltalk ? value : seq) % n;
        return line switch
        {
            ChefLine.OrderGiven => $"CHEF_ORDER_{(int)order}",
            ChefLine.OrderDone => $"CHEF_DONE_{v}",
            ChefLine.OrderFailed => $"CHEF_FAILED_{v}",
            ChefLine.StopMissed => $"CHEF_STOP_MISSED_{v}",
            ChefLine.Delivered => $"CHEF_DELIVERED_{v}",
            ChefLine.ReserveFuel => $"CHEF_RESERVE_{v}",
            ChefLine.HeavyDamage => $"CHEF_DAMAGE_{v}",
            ChefLine.Veto => $"CHEF_VETO_{v}",
            ChefLine.CaptainOverride => $"CHEF_CAPTAIN_{v}",
            ChefLine.TeamSpirit => $"CHEF_TEAMSPIRIT_{v}",
            ChefLine.GhostTow => "CHEF_GHOSTTOW_1",
            ChefLine.ChainMilestone => $"CHEF_CHAIN_{v}",
            ChefLine.ChainBroken => $"CHEF_CHAIN_BROKEN_{v}",
            ChefLine.GoalDone => $"CHEF_GOAL_{v}",
            ChefLine.ChimeCustomer => $"CHEF_CHIME_{v}",
            ChefLine.ChimeWasted => $"CHEF_CHIME_WASTED_{v}",
            ChefLine.Honking => $"CHEF_HONKING_{v}",
            ChefLine.CustomerLost => $"CHEF_CUSTOMER_LOST_{v}",
            ChefLine.BossDown => $"CHEF_BOSS_{v}",
            ChefLine.Trophy => $"CHEF_TROPHY_{v}",
            ChefLine.FinalDelivered => $"CHEF_FINAL_DONE_{v}",
            ChefLine.FinalMissed => $"CHEF_FINAL_MISSED_{v}",
            ChefLine.Smalltalk => $"CHEF_SMALLTALK_{v}",
            _ => "",
        };
    }

    /// <summary>Sprachaufnahme zur Tagesziel-Ansage (ohne die drei Ziele, die nur im Text stehen).</summary>
    public const string GoalsVoiceId = "chef_goals_x";

    /// <summary>Sprachaufnahme zum Aufruf der Schlussbestellung.</summary>
    public const string FinalCallVoiceId = "chef_final_call";

    /// <summary>
    /// Dateinamen der Sprachaufnahmen zu einem Funkspruch (Aufgaben 3.15 und 5.12), passendste zuerst. Eine Aufnahme
    /// kennt keinen Platzhalter, deshalb gibt es Sprüche mit Spieler oder Kettenlänge mehrfach: <c>_p1</c>/<c>_p2</c>
    /// nennen den Spieler, <c>_10</c>/<c>_20</c>/<c>_30</c> die Kette, <c>_x</c> kommt ohne Namen und Zahl aus (Solo,
    /// gerissene Kette, Ketten über 30). Muss zu <c>tools/funk/skript.py</c> passen (Test prüft das).
    /// </summary>
    public static string[] VoiceIds(ChefLine line, int seq, int value, ChefOrder order, int peer)
    {
        string key = TextKey(line, seq, value, order);
        if (key.Length == 0) return Array.Empty<string>();
        string id = key.ToLowerInvariant();
        switch (line)
        {
            case ChefLine.ReserveFuel or ChefLine.HeavyDamage or ChefLine.Veto or ChefLine.CaptainOverride or ChefLine.GhostTow:
                return peer is 1 or 2 ? new[] { $"{id}_p{peer}", $"{id}_x" } : new[] { $"{id}_x" };
            case ChefLine.ChainMilestone:
                return value is 10 or 20 or 30 ? new[] { $"{id}_{value}", $"{id}_x" } : new[] { $"{id}_x" };
            case ChefLine.ChainBroken:
                return new[] { $"{id}_x" };
            default:
                return new[] { id };
        }
    }

    /// <summary>Stimmung: Lob klingt höher und freundlicher, Ärger tiefer und schneller.</summary>
    public static ChefMood Mood(ChefLine line) => line switch
    {
        ChefLine.OrderDone or ChefLine.Delivered or ChefLine.TeamSpirit or ChefLine.ChainMilestone or ChefLine.GoalDone
            or ChefLine.ChimeCustomer or ChefLine.BossDown or ChefLine.Trophy or ChefLine.FinalDelivered => ChefMood.Pleased,
        ChefLine.OrderFailed or ChefLine.StopMissed or ChefLine.ReserveFuel or ChefLine.HeavyDamage or ChefLine.GhostTow
            or ChefLine.ChainBroken or ChefLine.ChimeWasted or ChefLine.Honking or ChefLine.CustomerLost or ChefLine.FinalMissed => ChefMood.Angry,
        _ => ChefMood.Neutral,
    };

    /// <summary>Auftrag erfüllt: Belohnung (Trinkgeld, Bonus-Kartenwahl) vergibt der Aufrufer.</summary>
    public event Action<ChefOrder>? OrderCompleted;

    public static float Goal(ChefOrder o) => o switch
    {
        ChefOrder.RunOverGnomes => 20f,
        ChefOrder.NoBrake => 30f,
        ChefOrder.SwapNow => 1f,
        ChefOrder.DriftTime => 8f,
        ChefOrder.HookThrows => 3f,
        _ => 0f,
    };

    public static float Limit(ChefOrder o) => o switch
    {
        ChefOrder.RunOverGnomes => 60f,
        ChefOrder.NoBrake => 30f,
        ChefOrder.SwapNow => 25f,
        ChefOrder.DriftTime => 45f,
        ChefOrder.HookThrows => 50f,
        _ => 0f,
    };

    /// <summary>Zeitaufträge per Funk (Einstieg über drei Schichten, 11.12.2026: erst ab der zweiten Runde im Profil).</summary>
    public bool OrdersEnabled { get; set; } = true;

    public void Tick(float dt, float runTime, in ChefSignals s, DeterministicRandom rng, bool solo)
    {
        if (!_hasLast) { _last = s; _hasLast = true; }
        _busy = s.Busy;
        _cooldown = MathF.Max(0f, _cooldown - dt);

        // Blame: wer fährt, bekommt Schaden und leeren Tank angerechnet.
        int d = Math.Clamp(s.DriverPeer, 1, 2);
        float dmg = s.DamageTaken - _last.DamageTaken;
        if (dmg > 0f) DamageWhileDriving[d] += dmg;
        if (s.Reserve && !_last.Reserve)
        {
            ReserveWhileDriving[d]++;
            Say(ChefLine.ReserveFuel, d);
        }
        _damageWindowTime += dt;
        if (_damageWindowTime > HeavyDamageWindow) { _damageWindowTime = 0f; _damageWindowStart = s.DamageTaken; }
        if (s.DamageTaken - _damageWindowStart >= HeavyDamage)
        {
            _damageWindowStart = s.DamageTaken;
            Say(ChefLine.HeavyDamage, d);
        }

        if (OrdersEnabled && !_busy && Order == ChefOrder.None && _nextOrder < OrderTimes.Length && runTime >= OrderTimes[_nextOrder])
            StartOrder(rng, solo, s);
        if (Order != ChefOrder.None) TickOrder(dt, s);

        React(dt, runTime, s, rng);
        _last = s;
    }

    /// <summary>Reaktionen auf Kette, Tagesaufträge, Bimmel, Kunden, Bosse und Funkstille (Charakter statt nur Aufträge).</summary>
    private void React(float dt, float runTime, in ChefSignals s, DeterministicRandom rng)
    {
        // Wichtiges zuerst: Say lässt nur einen Spruch je Abklingzeit durch.
        if (s.Bosses > _last.Bosses) Say(ChefLine.BossDown, 0);
        if (s.Stars > _last.Stars) Say(ChefLine.GoalDone, 0);
        if (s.Chain == 0 && _last.Chain >= ChainBrokenFrom) Say(ChefLine.ChainBroken, 0, _last.Chain);
        else if (s.Chain / 10 > _last.Chain / 10 && s.Chain >= 10) Say(ChefLine.ChainMilestone, 0, s.Chain / 10 * 10);
        if (s.Trophies > _last.Trophies) Say(ChefLine.Trophy, 0);
        if (s.ChimeServes > _last.ChimeServes) Say(ChefLine.ChimeCustomer, 0);
        if (s.ChimesWasted > _last.ChimesWasted) Say(ChefLine.ChimeWasted, 0);
        if (s.CustomersLost > _last.CustomersLost) Say(ChefLine.CustomerLost, 0);

        _honkWindowTime += dt;
        if (_honkWindowTime > HonkWindow) { _honkWindowTime = 0f; _honksAtWindow = s.Honks; }
        if (s.Honks - _honksAtWindow >= HonksToNag)
        {
            _honksAtWindow = s.Honks;
            Say(ChefLine.Honking, 0);
        }

        if (!s.Busy) _quiet += dt;
        if (_quiet >= SmalltalkAfter && runTime >= SmalltalkFrom)
        {
            // Reihenfolge je Runde verschieden, aber ohne Wiederholung, bis alle durch sind.
            if (_smalltalkOffset < 0) _smalltalkOffset = (int)(rng.NextFloat() * SmalltalkCount) % SmalltalkCount;
            Say(ChefLine.Smalltalk, 0, (_smalltalkOffset + _smalltalk++) % SmalltalkCount);
            _quiet = 0f;
        }
    }

    private void StartOrder(DeterministicRandom rng, bool solo, in ChefSignals s)
    {
        _nextOrder++;
        // Solo gibt es keinen Platztausch-Auftrag.
        var options = solo ? SoloOrders : DuoOrders;
        var order = options[(int)(rng.NextFloat() * options.Length) % options.Length];
        Order = order;
        OrderTimeLeft = Limit(order);
        Progress = 0f;
        _start = s;
        ForceSay(ChefLine.OrderGiven, 0, order);
    }

    private void TickOrder(float dt, in ChefSignals s)
    {
        OrderTimeLeft -= dt;
        switch (Order)
        {
            case ChefOrder.RunOverGnomes: Progress = s.RamKills - _start.RamKills; break;
            case ChefOrder.SwapNow: Progress = s.Swaps - _start.Swaps; break;
            case ChefOrder.HookThrows: Progress = s.HookThrows - _start.HookThrows; break;
            case ChefOrder.DriftTime: if (s.Drifting) Progress += dt; break;
            case ChefOrder.NoBrake:
                if (s.Braking) { Fail(); return; }
                Progress += dt;
                break;
        }
        if (Progress >= Goal(Order)) { Complete(); return; }
        if (OrderTimeLeft <= 0f) Fail();
    }

    private void Complete()
    {
        var o = Order;
        Order = ChefOrder.None;
        OrdersDone++;
        ForceSay(ChefLine.OrderDone, 0, o);
        OrderCompleted?.Invoke(o);
    }

    private void Fail()
    {
        var o = Order;
        Order = ChefOrder.None;
        OrdersFailed++;
        ForceSay(ChefLine.OrderFailed, 0, o);
    }

    // ---------- Ereignisse von außen ----------

    public void OnStopMissed() { StopsMissed++; ForceSay(ChefLine.StopMissed, 0); }
    public void OnDelivered() => ForceSay(ChefLine.Delivered, 0);
    public void OnVeto(int peer) { Vetos[Math.Clamp(peer, 1, 2)]++; Say(ChefLine.Veto, peer); }
    public void OnCaptainOverride(int peer) { CaptainOverrides[Math.Clamp(peer, 1, 2)]++; Say(ChefLine.CaptainOverride, peer); }
    public void OnTeamSpirit() => Say(ChefLine.TeamSpirit, 0);
    public void OnGhostTow(int driverPeer) => ForceSay(ChefLine.GhostTow, driverPeer);
    /// <summary>Schlusskunde beliefert bzw. verpasst (Final-Sprint).</summary>
    public void OnFinal(bool delivered) => ForceSay(delivered ? ChefLine.FinalDelivered : ChefLine.FinalMissed, 0);

    /// <summary>Wer hat am meisten Schaden eingefahren? 0 = gleich viel.</summary>
    public int WorstDriver => DamageWhileDriving[1] > DamageWhileDriving[2] + 1f ? 1 : DamageWhileDriving[2] > DamageWhileDriving[1] + 1f ? 2 : 0;

    private void Say(ChefLine line, int peer, int value = 0)
    {
        if (_cooldown > 0f || _busy) return;
        ForceSay(line, peer, ChefOrder.None, value);
    }

    private void ForceSay(ChefLine line, int peer, ChefOrder order = ChefOrder.None, int value = 0)
    {
        Line = line;
        LinePeer = peer;
        LineOrder = order;
        LineValue = value;
        LineSeq++;
        _cooldown = LineCooldown;
        _quiet = 0f;
    }

    // ---------- Netz (Gast zeigt Auftrag und Funkspruch an) ----------

    public void Write(ByteWriter w)
    {
        w.Byte((byte)Order);
        w.Half(OrderTimeLeft);
        w.Half(Progress);
        w.Byte((byte)Line);
        w.Byte(LineSeq);
        w.Byte((byte)(LinePeer | ((int)LineOrder << 2)));
        w.UShort((ushort)Math.Clamp(LineValue, 0, ushort.MaxValue));
        w.Byte((byte)Math.Min(OrdersDone, 255));
        w.Byte((byte)Math.Min(OrdersFailed, 255));
        w.UShort((ushort)Math.Min(DamageWhileDriving[1], ushort.MaxValue));
        w.UShort((ushort)Math.Min(DamageWhileDriving[2], ushort.MaxValue));
    }

    public void Read(ref ByteReader r)
    {
        Order = (ChefOrder)r.Byte();
        OrderTimeLeft = r.Half();
        Progress = r.Half();
        Line = (ChefLine)r.Byte();
        LineSeq = r.Byte();
        byte b = r.Byte();
        LinePeer = b & 3;
        LineOrder = (ChefOrder)(b >> 2);
        LineValue = r.UShort();
        OrdersDone = r.Byte();
        OrdersFailed = r.Byte();
        DamageWhileDriving[1] = r.UShort();
        DamageWhileDriving[2] = r.UShort();
    }
}
