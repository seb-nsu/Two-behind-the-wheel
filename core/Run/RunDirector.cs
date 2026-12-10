using System;
using System.Numerics;
using ZweiAmSteuer.Core.Combat;

namespace ZweiAmSteuer.Core.Run;

public enum StopPhase : byte
{
    /// <summary>Kein Lieferstopp offen.</summary>
    None,
    /// <summary>Zone ist auf der Karte, Pfeil zeigt hin.</summary>
    Open,
    Completed,
    Missed,
}

/// <summary>Schlusslieferung im Final-Sprint (GDD 11.2): die letzte Fahrt zum Kunden.</summary>
public enum FinalPhase : byte
{
    /// <summary>Noch nicht dran (vor Minute 14).</summary>
    None,
    /// <summary>Der Kunde wartet, Pfeil zeigt hin.</summary>
    Open,
    /// <summary>Ausgeliefert: Die Runde endet mit der Schlusswertung.</summary>
    Delivered,
    /// <summary>Nachspielzeit abgelaufen: Der Kunde ist weg.</summary>
    Missed,
    /// <summary>Finalboss „Der Kunde“ ist da (Vulkan, 10.12.2026): Die Runde endet, wenn er satt ist.</summary>
    Boss,
}

/// <summary>
/// Ablauf einer Runde (GDD 11.2, Aufgabe 1.17): 15-Minuten-Timer, drei Lieferetappen à 4 Minuten mit je einem
/// Lieferstopp (GDD 5.3), danach Final-Sprint. Die Zone öffnet 75 s vor
/// Etappenende an einer zufälligen Stelle 60–110 m vom Fahrzeug. Einfahren tauscht sofort die Rollen,
/// 15 s darin halten erfüllt die Lieferung. Läuft die Etappe ab, gilt der Stopp als ignoriert (Ordnungsamt-Inspektor).
/// <para>
/// Final-Sprint (Spielgefühl Maßnahme 4, 07.12.2026): Mit dem zweiten Boss in Minute 14 ruft der Kunde. Sein Ziel liegt
/// 120–180 m entfernt. Wer dort <see cref="FinalHoldTime"/> Sekunden hält, liefert aus, und die Runde endet sofort mit der
/// Schlusswertung. Ab 15:00 läuft eine Nachspielzeit von <see cref="OvertimeLength"/> s, in der die Wertung schmilzt;
/// danach ist der Kunde weg. Die Runde endet also mit der Auslieferung, dem Wrack oder dem verpassten Kunden.
/// </para>
/// <para>
/// Finalboss (Plan 7.2, 10.12.2026): Mit <see cref="CustomerBoss"/> (Vulkan-Freizeitpark) ruft am Ziel nicht ein normaler
/// Schlusskunde, sondern „Der Kunde“ selbst erscheint. Ankommen reicht statt Halten; ausgeliefert ist, wenn er satt ist
/// (<see cref="SatisfyCustomer"/>). Gewertet wird die Ankunftszeit, damit der Kampf die Schlusswertung nicht wegschmelzen
/// lässt. Er wartet höchstens <see cref="CustomerPatience"/> s, dann geht er ungefüttert.
/// </para>
/// </summary>
public sealed class RunDirector
{
    public const float RunLength = 15f * 60f;
    public const float StageLength = 4f * 60f;
    public const int DeliveryStops = 3;
    public const float StopWindow = 75f;
    public const float HoldTime = 15f;
    public const float ZoneRadius = 9f;
    public const float RepairOnDelivery = 0.25f;
    /// <summary>Bosse in Minute 7 und 14 (GDD 10.3).</summary>
    public static readonly float[] BossTimes = { 7f * 60f, 14f * 60f };
    /// <summary>Der Kunde ruft zusammen mit dem zweiten Boss.</summary>
    public const float FinalOpensAt = 14f * 60f;
    public const float FinalHoldTime = 10f;
    public const float FinalZoneRadius = 12f;
    public const float FinalMinDistance = 120f;
    public const float FinalMaxDistance = 180f;
    /// <summary>So lange wartet der Kunde nach 15:00 noch.</summary>
    public const float OvertimeLength = 60f;
    public const int TipsFinalDelivery = 30;
    /// <summary>Extra-Trinkgeld, wenn der Finalboss „Der Kunde“ satt ist.</summary>
    public const int TipsCustomerBoss = 50;
    /// <summary>So lange lässt sich der Finalboss füttern, bevor er ungefüttert geht.</summary>
    public const float CustomerPatience = 240f;

    public float Time { get; private set; }
    /// <summary>Nummer des aktuellen oder letzten Lieferstopps (1–3), 0 = noch keiner.</summary>
    public int Stop { get; private set; }
    public StopPhase Phase { get; private set; }
    public Vector2 ZonePos { get; private set; }
    public float HoldProgress { get; private set; }
    public bool InsideZone { get; private set; }
    /// <summary>Rollen beim Einfahren schon getauscht (einmal pro Stopp).</summary>
    public bool SwappedThisStop { get; private set; }
    public bool Finished { get; private set; }
    public int Delivered { get; private set; }
    /// <summary>Trinkgeld-Scheine (Meta-Währung; im Prototyp nur gezählt).</summary>
    public int Tips { get; set; }
    /// <summary>Onboarding im Hof vor der Runde (Aufgabe 3.12). Solange es läuft, steht die Uhr.</summary>
    public Courtyard Hof { get; } = new();

    /// <summary>Orte, an die kein Lieferziel soll (Wasser des Bioms). Ohne Angabe ist überall erlaubt.</summary>
    public Func<Vector2, bool>? Avoid { get; set; }

    public FinalPhase Final { get; private set; }
    public Vector2 FinalPos { get; private set; }
    public float FinalHold { get; private set; }
    public bool InsideFinal { get; private set; }
    /// <summary>Rundenzeit beim Ausliefern (für die Schlusswertung), sonst 0.</summary>
    public float DeliveredAt { get; private set; }
    /// <summary>Schlussbestellung ist der Finalboss „Der Kunde“ (nur Host; Vulkan-Freizeitpark).</summary>
    public bool CustomerBoss { get; set; }
    /// <summary>Ankunft beim Finalboss (Wertung), 0 = noch nicht.</summary>
    public float CustomerArrivedAt { get; private set; }
    /// <summary>Der Finalboss ist da und will gefüttert werden.</summary>
    public bool CustomerBossActive => Final == FinalPhase.Boss;

    /// <summary>Nach 15:00, der Kunde wartet noch.</summary>
    public bool InOvertime => Final == FinalPhase.Open && Time >= RunLength;
    /// <summary>Restzeit bis 15:00; in der Nachspielzeit die Restzeit bis der Kunde geht.</summary>
    public float TimeLeft => InOvertime ? Math.Max(0f, RunLength + OvertimeLength - Time)
        : CustomerBossActive ? Math.Max(0f, CustomerArrivedAt + CustomerPatience - Time)
        : Math.Max(0f, RunLength - Time);
    /// <summary>Etappe 1–3, 4 = Final-Sprint.</summary>
    public int Stage => Math.Min(DeliveryStops + 1, 1 + (int)(Time / StageLength));
    public bool FinalSprint => Stage > DeliveryStops;
    public float StopTimeLeft => Phase == StopPhase.Open ? Math.Max(0f, Stop * StageLength - Time) : 0f;

    public event Action<int>? StopOpened;
    /// <summary>Fahrzeug fährt erstmals in die Zone: Rollen tauschen (mit Dachsprung, ohne Abklingzeit).</summary>
    public event Action<int>? StopEntered;
    public event Action<int>? StopCompleted;
    /// <summary>Stopp ignoriert: Ordnungsamt-Inspektor erscheint.</summary>
    public event Action<int>? StopMissed;
    public event Action? FinalSprintStarted;
    public event Action? RunCompleted;
    /// <summary>Der Kunde ruft: Ziel der Schlusslieferung steht.</summary>
    public event Action? FinalOpened;
    public event Action? OvertimeStarted;
    /// <summary>Ausgeliefert; Argument ist die Rundenzeit beim Ausliefern.</summary>
    public event Action<float>? FinalDelivered;
    /// <summary>Nachspielzeit vorbei, der Kunde ist weg.</summary>
    public event Action? FinalMissed;
    /// <summary>Der Wagen ist am Ziel, der Finalboss „Der Kunde“ erscheint dort.</summary>
    public event Action? CustomerArrived;
    /// <summary>Boss Nummer n ist dran (1 oder 2).</summary>
    public event Action<int>? BossDue;
    public int BossesDue { get; private set; }

    public void Tick(float dt, Vector2 vehiclePos, DeterministicRandom rng, float arenaHalf)
    {
        if (Finished || dt <= 0f || Hof.Active) return;
        int stageBefore = Stage;
        Time += dt;

        if (Phase == StopPhase.Open)
        {
            InsideZone = Vector2.Distance(vehiclePos, ZonePos) <= ZoneRadius;
            if (InsideZone)
            {
                if (!SwappedThisStop)
                {
                    SwappedThisStop = true;
                    StopEntered?.Invoke(Stop);
                }
                HoldProgress += dt;
                if (HoldProgress >= HoldTime)
                {
                    Phase = StopPhase.Completed;
                    InsideZone = false;
                    Delivered++;
                    Tips += 10;
                    StopCompleted?.Invoke(Stop);
                }
            }
            if (Phase == StopPhase.Open && Time >= Stop * StageLength)
            {
                Phase = StopPhase.Missed;
                InsideZone = false;
                StopMissed?.Invoke(Stop);
            }
        }

        int next = Stop + 1;
        if (next <= DeliveryStops && Phase != StopPhase.Open && Time >= next * StageLength - StopWindow)
            Open(next, vehiclePos, rng, arenaHalf);

        if (BossesDue < BossTimes.Length && Time >= BossTimes[BossesDue])
        {
            BossesDue++;
            BossDue?.Invoke(BossesDue);
        }

        if (stageBefore <= DeliveryStops && FinalSprint) FinalSprintStarted?.Invoke();
        TickFinal(dt, vehiclePos, rng, arenaHalf);
    }

    private void TickFinal(float dt, Vector2 vehiclePos, DeterministicRandom rng, float arenaHalf)
    {
        if (Final == FinalPhase.None && Time >= FinalOpensAt)
        {
            Final = FinalPhase.Open;
            FinalPos = PickFinalPos(vehiclePos, rng, arenaHalf, Avoid);
            FinalHold = 0f;
            FinalOpened?.Invoke();
        }
        if (Final == FinalPhase.Boss)
        {
            if (Time >= CustomerArrivedAt + CustomerPatience)
            {
                Final = FinalPhase.Missed;
                FinalMissed?.Invoke();
                Complete();
            }
            return;
        }
        if (Final != FinalPhase.Open)
        {
            // Sicherheitsnetz: Ohne Kunden endet die Runde wie früher mit 15:00.
            if (Final == FinalPhase.None && Time >= RunLength) Complete();
            return;
        }

        InsideFinal = Vector2.Distance(vehiclePos, FinalPos) <= FinalZoneRadius;
        if (InsideFinal && CustomerBoss)
        {
            // Ankommen reicht: Der Kunde kommt selbst.
            Final = FinalPhase.Boss;
            InsideFinal = false;
            CustomerArrivedAt = Time;
            CustomerArrived?.Invoke();
            return;
        }
        if (InsideFinal)
        {
            FinalHold += dt;
            if (FinalHold >= FinalHoldTime)
            {
                Final = FinalPhase.Delivered;
                InsideFinal = false;
                DeliveredAt = Time;
                Tips += TipsFinalDelivery;
                FinalDelivered?.Invoke(Time);
                Complete();
                return;
            }
        }
        if (Time - dt < RunLength && Time >= RunLength) OvertimeStarted?.Invoke();
        if (Time >= RunLength + OvertimeLength)
        {
            Final = FinalPhase.Missed;
            InsideFinal = false;
            FinalMissed?.Invoke();
            Complete();
        }
    }

    /// <summary>Der Finalboss ist satt: Schlussbestellung ausgeliefert, gewertet zur Ankunftszeit.</summary>
    public void SatisfyCustomer()
    {
        if (Final != FinalPhase.Boss || Finished) return;
        Final = FinalPhase.Delivered;
        DeliveredAt = Time;
        Tips += TipsFinalDelivery + TipsCustomerBoss;
        FinalDelivered?.Invoke(CustomerArrivedAt);
        Complete();
    }

    private void Complete()
    {
        Finished = true;
        RunCompleted?.Invoke();
    }

    /// <summary>Ziel weit weg, aber nicht in den Katapult-Zonen am Rand: Richtung mit dem meisten Platz wählen.</summary>
    private static Vector2 PickFinalPos(Vector2 vehiclePos, DeterministicRandom rng, float arenaHalf, Func<Vector2, bool>? avoid)
    {
        float lim = arenaHalf - 25f;
        float r = rng.Range(FinalMinDistance, FinalMaxDistance);
        float a0 = rng.Range(0f, MathF.Tau);
        Vector2 best = vehiclePos;
        float bestDist = -1f;
        for (int k = 0; k < 8; k++)
        {
            float a = a0 + k * MathF.Tau / 8f;
            var p = Vector2.Clamp(vehiclePos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r, new Vector2(-lim), new Vector2(lim));
            float d = Vector2.Distance(p, vehiclePos);
            if (Wet(p, FinalZoneRadius, avoid)) continue;
            if (d >= r - 0.5f) return p;
            if (d > bestDist) { bestDist = d; best = p; }
        }
        return bestDist < 0f ? Vector2.Clamp(vehiclePos, new Vector2(-lim), new Vector2(lim)) : best;
    }

    /// <summary>Mitte oder Rand der Zone liegt im Wasser.</summary>
    private static bool Wet(Vector2 p, float r, Func<Vector2, bool>? avoid) =>
        avoid != null && (avoid(p) || avoid(p + new Vector2(r, 0)) || avoid(p - new Vector2(r, 0)) || avoid(p + new Vector2(0, r)) || avoid(p - new Vector2(0, r)));

    private void Open(int stop, Vector2 vehiclePos, DeterministicRandom rng, float arenaHalf)
    {
        Stop = stop;
        Phase = StopPhase.Open;
        HoldProgress = 0f;
        SwappedThisStop = false;
        InsideZone = false;
        float lim = arenaHalf - 25f; // nicht in die Katapult-Zonen am Rand
        Vector2 p = vehiclePos;
        // Bis zu acht Versuche, damit die Zone nicht im Wasser liegt (07.12.2026).
        for (int k = 0; k < 8; k++)
        {
            float a = rng.Range(0f, MathF.Tau);
            float r = rng.Range(60f, 110f);
            p = Vector2.Clamp(vehiclePos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r, new Vector2(-lim), new Vector2(lim));
            if (!Wet(p, ZoneRadius, Avoid)) break;
        }
        ZonePos = p;
        StopOpened?.Invoke(stop);
    }

    /// <summary>Test- und Debug-Sprung (F7): Zeit vorspulen, ohne Etappen-Ereignisse zu überspringen.</summary>
    public void SkipAhead(float seconds, Vector2 vehiclePos, DeterministicRandom rng, float arenaHalf)
    {
        const float step = 0.5f;
        for (float t = 0f; t < seconds && !Finished; t += step) Tick(step, vehiclePos, rng, arenaHalf);
    }

    public void Write(Net.ByteWriter w)
    {
        w.Float(Time);
        w.Byte((byte)(Stop | (byte)Phase << 4));
        w.Pos(ZonePos);
        w.Half(HoldProgress);
        w.Byte((byte)((InsideZone ? 1 : 0) | (SwappedThisStop ? 2 : 0) | (Finished ? 4 : 0) | Delivered << 4));
        w.UShort((ushort)Tips);
        w.Byte(Hof.Flags);
        w.Byte((byte)((byte)Final | (InsideFinal ? 0x10 : 0)));
        w.Pos(FinalPos);
        w.Half(FinalHold);
        w.Float(DeliveredAt);
        w.Float(CustomerArrivedAt);
    }

    public void Read(ref Net.ByteReader r)
    {
        Time = r.Float();
        byte b = r.Byte();
        Stop = b & 0x0F;
        Phase = (StopPhase)(b >> 4);
        ZonePos = r.Pos();
        HoldProgress = r.Half();
        byte f = r.Byte();
        InsideZone = (f & 1) != 0;
        SwappedThisStop = (f & 2) != 0;
        Finished = (f & 4) != 0;
        Delivered = f >> 4;
        Tips = r.UShort();
        Hof.LoadFlags(r.Byte());
        byte fin = r.Byte();
        Final = (FinalPhase)(fin & 0x0F);
        InsideFinal = (fin & 0x10) != 0;
        FinalPos = r.Pos();
        FinalHold = r.Half();
        DeliveredAt = r.Float();
        CustomerArrivedAt = r.Float();
    }
}
