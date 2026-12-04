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
}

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

    private static readonly ChefOrder[] DuoOrders =
        { ChefOrder.RunOverGnomes, ChefOrder.NoBrake, ChefOrder.SwapNow, ChefOrder.DriftTime, ChefOrder.HookThrows };
    private static readonly ChefOrder[] SoloOrders =
        { ChefOrder.RunOverGnomes, ChefOrder.NoBrake, ChefOrder.DriftTime, ChefOrder.HookThrows };

    private int _nextOrder;
    private ChefSignals _start, _last;
    private bool _hasLast;
    private float _cooldown;
    private float _damageWindowStart, _damageWindowTime;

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

    public void Tick(float dt, float runTime, in ChefSignals s, DeterministicRandom rng, bool solo)
    {
        if (!_hasLast) { _last = s; _hasLast = true; }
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

        if (Order == ChefOrder.None && _nextOrder < OrderTimes.Length && runTime >= OrderTimes[_nextOrder])
            StartOrder(rng, solo, s);
        if (Order != ChefOrder.None) TickOrder(dt, s);

        _last = s;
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

    /// <summary>Wer hat am meisten Schaden eingefahren? 0 = gleich viel.</summary>
    public int WorstDriver => DamageWhileDriving[1] > DamageWhileDriving[2] + 1f ? 1 : DamageWhileDriving[2] > DamageWhileDriving[1] + 1f ? 2 : 0;

    private void Say(ChefLine line, int peer)
    {
        if (_cooldown > 0f) return;
        ForceSay(line, peer);
    }

    private void ForceSay(ChefLine line, int peer, ChefOrder order = ChefOrder.None)
    {
        Line = line;
        LinePeer = peer;
        LineOrder = order;
        LineSeq++;
        _cooldown = LineCooldown;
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
        OrdersDone = r.Byte();
        OrdersFailed = r.Byte();
        DamageWhileDriving[1] = r.UShort();
        DamageWhileDriving[2] = r.UShort();
    }
}
