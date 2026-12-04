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
/// Ablauf einer Runde (GDD 11.2, Aufgabe 1.17): 15-Minuten-Timer, drei Lieferetappen à 4 Minuten mit je einem
/// Lieferstopp (GDD 5.3), danach Final-Sprint. Platzhalter-Fassung für den Prototyp: Die Zone öffnet 75 s vor
/// Etappenende an einer zufälligen Stelle 60–110 m vom Fahrzeug. Einfahren tauscht sofort die Rollen,
/// 20 s darin halten erfüllt die Lieferung. Läuft die Etappe ab, gilt der Stopp als ignoriert (Ordnungsamt-Inspektor).
/// </summary>
public sealed class RunDirector
{
    public const float RunLength = 15f * 60f;
    public const float StageLength = 4f * 60f;
    public const int DeliveryStops = 3;
    public const float StopWindow = 75f;
    public const float HoldTime = 20f;
    public const float ZoneRadius = 9f;
    public const float RepairOnDelivery = 0.25f;
    /// <summary>Bosse in Minute 7 und 14 (GDD 10.3).</summary>
    public static readonly float[] BossTimes = { 7f * 60f, 14f * 60f };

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

    public float TimeLeft => Math.Max(0f, RunLength - Time);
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
        if (Time >= RunLength)
        {
            Finished = true;
            RunCompleted?.Invoke();
        }
    }

    private void Open(int stop, Vector2 vehiclePos, DeterministicRandom rng, float arenaHalf)
    {
        Stop = stop;
        Phase = StopPhase.Open;
        HoldProgress = 0f;
        SwappedThisStop = false;
        InsideZone = false;
        float a = rng.Range(0f, MathF.Tau);
        float r = rng.Range(60f, 110f);
        var p = vehiclePos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r;
        float lim = arenaHalf - 25f; // nicht in die Katapult-Zonen am Rand
        ZonePos = Vector2.Clamp(p, new Vector2(-lim), new Vector2(lim));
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
    }
}
