using System;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Net;

namespace ZweiAmSteuer.Core.Run;

/// <summary>
/// Endstatistik eines Laufs (Playtest 1.19): wer wie viele Gegner erledigt hat, Lieferungen, Rollentausche, Kartenwahl.
/// Nur der Host zählt; der Gast bekommt die Werte über den Snapshot.
/// </summary>
public sealed class RunReport
{
    public static readonly int SourceCount = Enum.GetValues<DamageSource>().Length;

    private readonly int[] _kills = new int[SourceCount];
    public int KillsBy(DamageSource s) => _kills[(int)s];
    public void AddKill(DamageSource s) => _kills[(int)s]++;

    private readonly float[] _harm = new float[WreckAdvice.SourceCount];
    /// <summary>Schaden am Wagen aus dieser Quelle (Endbildschirm „Daran ist es gescheitert“).</summary>
    public float HarmBy(HarmSource s) => _harm[(int)s];
    public void AddHarm(HarmSource s, float amount) => _harm[(int)s] += amount;

    public int Delivered { get; set; }
    public int Missed { get; set; }
    public int Swaps { get; set; }
    public int TeamSpirit { get; set; }
    public int CaptainDecisions { get; set; }
    public int Vetos { get; set; }
    public int SpecialsFired { get; set; }
    public int BossesDefeated { get; set; }
    public int OrdersServed { get; set; }
    public int OrdersMissed { get; set; }
    public int WrongOrders { get; set; }
    /// <summary>Bimmel angestimmt / Bimmel-Kunden bedient / Bimmel ohne Bimmel-Kunden.</summary>
    public int Chimes { get; set; }
    public int ChimeServes { get; set; }
    public int ChimesWasted { get; set; }
    public float DamageTaken { get; set; }
    public float Seconds { get; set; }

    public int TotalKills
    {
        get { int n = 0; foreach (int k in _kills) n += k; return n; }
    }

    /// <summary>Anteil der Kills durch Rammen (0..1). Kennzahl für die Balance Fahrer gegen Schütze.</summary>
    public float RamShare => TotalKills == 0 ? 0f : (float)KillsBy(DamageSource.Ram) / TotalKills;

    public void Write(ByteWriter w)
    {
        foreach (int k in _kills) w.UShort((ushort)Math.Min(k, ushort.MaxValue));
        w.Byte((byte)Math.Min(Delivered, 255));
        w.Byte((byte)Math.Min(Missed, 255));
        w.UShort((ushort)Math.Min(Swaps, ushort.MaxValue));
        w.Byte((byte)Math.Min(TeamSpirit, 255));
        w.Byte((byte)Math.Min(CaptainDecisions, 255));
        w.Byte((byte)Math.Min(Vetos, 255));
        w.Byte((byte)Math.Min(SpecialsFired, 255));
        w.Byte((byte)Math.Min(BossesDefeated, 255));
        w.Byte((byte)Math.Min(OrdersServed, 255));
        w.Byte((byte)Math.Min(OrdersMissed, 255));
        w.Byte((byte)Math.Min(WrongOrders, 255));
        w.Byte((byte)Math.Min(Chimes, 255));
        w.Byte((byte)Math.Min(ChimeServes, 255));
        w.Byte((byte)Math.Min(ChimesWasted, 255));
        w.UShort((ushort)Math.Min(DamageTaken, ushort.MaxValue));
        w.UShort((ushort)Math.Min(Seconds, ushort.MaxValue));
        foreach (float h in _harm) w.UShort((ushort)Math.Clamp(h, 0f, ushort.MaxValue));
    }

    public void Read(ref ByteReader r)
    {
        for (int i = 0; i < _kills.Length; i++) _kills[i] = r.UShort();
        Delivered = r.Byte();
        Missed = r.Byte();
        Swaps = r.UShort();
        TeamSpirit = r.Byte();
        CaptainDecisions = r.Byte();
        Vetos = r.Byte();
        SpecialsFired = r.Byte();
        BossesDefeated = r.Byte();
        OrdersServed = r.Byte();
        OrdersMissed = r.Byte();
        WrongOrders = r.Byte();
        Chimes = r.Byte();
        ChimeServes = r.Byte();
        ChimesWasted = r.Byte();
        DamageTaken = r.UShort();
        Seconds = r.UShort();
        for (int i = 0; i < _harm.Length; i++) _harm[i] = r.UShort();
    }
}
