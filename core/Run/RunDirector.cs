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

/// <summary>
/// Art eines Lieferstopps (Gutachten 11.12.2026, Punkt 19: Stopps werden Routine). Der erste Stopp ist immer der
/// gewohnte Boxenstopp; die beiden anderen sind in zufälliger Reihenfolge eine Durchfahrt und eine Wahl.
/// </summary>
public enum StopKind : byte
{
    /// <summary>Boxenstopp: in der Zone <see cref="RunDirector.HoldTime"/> Sekunden halten.</summary>
    Hold,
    /// <summary>Drive-Thru: drei Tore nacheinander durchfahren, ohne anzuhalten.</summary>
    DriveThru,
    /// <summary>Zwei Zonen mit verschiedener Belohnung; die erste, in die der Wagen fährt, gilt.</summary>
    Choice,
}

/// <summary>Belohnung eines Lieferstopps.</summary>
public enum StopReward : byte
{
    /// <summary>Tank voll, ein Viertel Reparatur, eine Kartenwahl.</summary>
    Standard,
    /// <summary>Werkstatt (Wahl): Tank voll, mehr Reparatur, keine Kartenwahl.</summary>
    Workshop,
    /// <summary>Großbestellung (Wahl): Tank voll, keine Reparatur, zwei Kartenwahlen und Trinkgeld.</summary>
    BigOrder,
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
    /// <summary>Werkstatt-Zone der Wahl: so viel Reparatur statt <see cref="RepairOnDelivery"/>.</summary>
    public const float RepairWorkshop = 0.6f;
    /// <summary>Großbestellung der Wahl: Trinkgeld zusätzlich zu den 10 eines Stopps.</summary>
    public const int TipsBigOrder = 15;
    public const int DriveThruGates = 3;
    public const float GateRadius = 6f;
    /// <summary>Abstand der Tore entlang der Durchfahrt.</summary>
    public const float GateSpacing = 22f;
    /// <summary>Seitlicher Versatz der Tore (Slalom).</summary>
    public const float GateWeave = 7f;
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
    public StopKind Kind { get; private set; }
    public StopReward Reward { get; private set; }
    /// <summary>Drive-Thru: Nummer des nächsten Tors (0–2); <see cref="ZonePos"/> ist dieses Tor.</summary>
    public int Gate { get; private set; }
    /// <summary>Wahl: Die zweite Zone (Großbestellung) steht noch; <see cref="ZonePos"/> ist die Werkstatt.</summary>
    public bool SecondOpen { get; private set; }
    public Vector2 SecondPos { get; private set; }
    /// <summary>Radius der aktuellen Zone (Tore sind kleiner).</summary>
    public float ZoneRadiusNow => Kind == StopKind.DriveThru ? GateRadius : ZoneRadius;
    /// <summary>Fortschritt des offenen Stopps 0..1 (Halten oder Tore).</summary>
    public float StopProgress => Kind == StopKind.DriveThru ? (float)Gate / DriveThruGates : HoldProgress / HoldTime;
    private readonly Vector2[] _gates = new Vector2[DriveThruGates];
    /// <summary>Reihenfolge der Stopps 2 und 3: true = erst Durchfahrt, dann Wahl.</summary>
    private bool? _driveThruFirst;
    /// <summary>Alle Stopps als Boxenstopp (Tests, Bot-Vergleich).</summary>
    public bool VariedStops { get; set; } = true;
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

    /// <summary>
    /// Einstiegsstufe der Runde (<see cref="OnboardingRules.ToByte"/>). Der Host setzt sie, der Gast übernimmt sie aus
    /// dem Snapshot (seit Protokoll 31), damit sie auch nach einem Neustart zur Stufe des Hosts passt.
    /// </summary>
    public byte Onboarding { get; set; } = OnboardingRules.Full.ToByte();

    /// <summary>Orte, an die kein Lieferziel soll (Wasser des Bioms). Ohne Angabe ist überall erlaubt.</summary>
    public Func<Vector2, bool>? Avoid { get; set; }

    public FinalPhase Final { get; private set; }
    public Vector2 FinalPos { get; private set; }

    /// <summary>Wohin der Wagen gerade soll (offener Stopp oder wartender Schlusskunde), sonst null. Für die Baustelle.</summary>
    public Vector2? RouteGoal => Phase == StopPhase.Open ? ZonePos : Final == FinalPhase.Open ? FinalPos : null;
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
    /// <summary>Fahrzeug fährt erstmals in die Zone, bei der Durchfahrt nach dem letzten Tor: Rollen tauschen (mit Dachsprung, ohne Abklingzeit).</summary>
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
            if (SecondOpen && Vector2.Distance(vehiclePos, SecondPos) <= ZoneRadius)
            {
                // Wahl: Großbestellung gewählt, die Werkstatt verschwindet.
                ZonePos = SecondPos;
                Reward = StopReward.BigOrder;
                SecondOpen = false;
            }
            InsideZone = Vector2.Distance(vehiclePos, ZonePos) <= ZoneRadiusNow;
            if (InsideZone)
            {
                if (SecondOpen) SecondOpen = false; // Wahl: Werkstatt gewählt
                // Durchfahrt: erst nach dem letzten Tor tauschen, nicht mitten im Slalom (KI-Gutachten 18.12.2026, Punkt 2).
                if (Kind != StopKind.DriveThru) EnterOnce();
                if (Kind == StopKind.DriveThru)
                {
                    // Tor durchfahren: das nächste steht schon.
                    Gate++;
                    HoldProgress = (float)Gate / DriveThruGates * HoldTime;
                    if (Gate < DriveThruGates)
                    {
                        ZonePos = _gates[Gate];
                        InsideZone = false;
                    }
                    else CompleteStop();
                }
                else
                {
                    HoldProgress += dt;
                    if (HoldProgress >= HoldTime) CompleteStop();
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

    private void EnterOnce()
    {
        if (SwappedThisStop) return;
        SwappedThisStop = true;
        StopEntered?.Invoke(Stop);
    }

    private void CompleteStop()
    {
        EnterOnce();
        Phase = StopPhase.Completed;
        InsideZone = false;
        SecondOpen = false;
        Delivered++;
        Tips += 10 + (Reward == StopReward.BigOrder ? TipsBigOrder : 0);
        StopCompleted?.Invoke(Stop);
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
        Gate = 0;
        SecondOpen = false;
        Reward = StopReward.Standard;
        Kind = KindFor(stop, rng);
        float lim = arenaHalf - 25f; // nicht in die Katapult-Zonen am Rand
        Vector2 p = PickZone(vehiclePos, rng, lim, float.NaN);
        ZonePos = p;
        if (Kind == StopKind.Choice)
        {
            // Zweite Zone in eine andere Richtung, damit die Wahl auch eine Wahl der Route ist.
            Reward = StopReward.Workshop;
            float away = MathF.Atan2(p.Y - vehiclePos.Y, p.X - vehiclePos.X);
            SecondPos = PickZone(vehiclePos, rng, lim, away);
            SecondOpen = true;
        }
        else if (Kind == StopKind.DriveThru)
        {
            // Slalom aus drei Toren, weiter vom Wagen weg.
            Vector2 dir = p - vehiclePos;
            dir = dir.LengthSquared() > 1f ? Vector2.Normalize(dir) : new Vector2(1f, 0f);
            var across = new Vector2(-dir.Y, dir.X);
            for (int g = 0; g < DriveThruGates; g++)
            {
                var gp = p + dir * (g * GateSpacing) + across * (g % 2 == 1 ? GateWeave : 0f);
                _gates[g] = Vector2.Clamp(gp, new Vector2(-lim), new Vector2(lim));
            }
            ZonePos = _gates[0];
        }
        StopOpened?.Invoke(stop);
    }

    private StopKind KindFor(int stop, DeterministicRandom rng)
    {
        if (!VariedStops || stop <= 1) return StopKind.Hold;
        _driveThruFirst ??= rng.NextFloat() < 0.5f;
        return (stop == 2) == _driveThruFirst.Value ? StopKind.DriveThru : StopKind.Choice;
    }

    /// <summary>
    /// Ort 60–110 m vom Wagen, nicht im Wasser (bis zu acht Versuche, 07.12.2026). Mit <paramref name="avoidAngle"/> (nicht NaN)
    /// liegt er mindestens 90° von dieser Richtung weg (zweite Zone der Wahl).
    /// </summary>
    private Vector2 PickZone(Vector2 vehiclePos, DeterministicRandom rng, float lim, float avoidAngle)
    {
        Vector2 p = vehiclePos;
        bool spread = !float.IsNaN(avoidAngle);
        for (int k = 0; k < 8; k++)
        {
            float a = spread ? avoidAngle + MathF.PI + rng.Range(-MathF.PI / 2f, MathF.PI / 2f) : rng.Range(0f, MathF.Tau);
            float r = rng.Range(60f, 110f);
            p = Vector2.Clamp(vehiclePos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r, new Vector2(-lim), new Vector2(lim));
            if (!Wet(p, ZoneRadius, Avoid)) break;
        }
        return p;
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
        w.Byte((byte)((byte)Kind | (byte)Reward << 2 | Gate << 4 | (SecondOpen ? 0x80 : 0)));
        w.Pos(SecondPos);
        w.Byte(Onboarding);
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
        byte k = r.Byte();
        Kind = (StopKind)(k & 3);
        Reward = (StopReward)(k >> 2 & 3);
        Gate = k >> 4 & 7;
        SecondOpen = (k & 0x80) != 0;
        SecondPos = r.Pos();
        Onboarding = r.Byte();
    }
}
