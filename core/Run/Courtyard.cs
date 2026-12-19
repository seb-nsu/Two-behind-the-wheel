using System;
using System.Numerics;

namespace ZweiAmSteuer.Core.Run;

/// <summary>
/// Diegetisches Onboarding im Innenhof von Speedy Späti (GDD 11.3, Aufgabe 3.12). Vier Aufgaben öffnen das Ausfahrtstor:
/// Der Fahrer driftet durch die Pappkarton-Barriere, der Schütze schleudert per Greifhaken ein Fass auf den Tor-Schalter,
/// beide bedienen die erste Bestellung (ein Kunde vor dem Tor, seit 11.12.2026: der Hof lehrte vorher keine Lieferung),
/// danach hupen beide fast gleichzeitig. Wagen ohne Kunden-Wurf (Traktor, Pizza, Feuerwehr, Fahrschule) haben
/// keine Hof-Bestellung. Wer durchs offene Tor fährt, landet am Start der Arena und die Runde beginnt.
/// Kein Text-Tutorial: Die Welt zeigt alles (Schilder, drei Lampen über dem Tor).
/// </summary>
public sealed class Courtyard
{
    /// <summary>Der Hof liegt außerhalb der Arena (Mitte), Tor nach −Z.</summary>
    public static readonly Vector2 Center = new(0f, 420f);
    public const float HalfSize = 28f;
    public static readonly Vector2 StartPos = Center + new Vector2(0f, 18f);
    /// <summary>Pappkarton-Barriere quer durch den Hof (Rechteck in X und Z).</summary>
    public static readonly Vector2 BarrierMin = Center + new Vector2(-HalfSize, 1f);
    public static readonly Vector2 BarrierMax = Center + new Vector2(HalfSize, 4f);
    public static readonly Vector2 SwitchPos = Center + new Vector2(17f, -HalfSize + 1.5f);
    public const float SwitchRadius = 4.5f;
    public const float GateHalfWidth = 7f;
    public static float GateZ => Center.Y - HalfSize;
    /// <summary>Hinter dem Tor: ab hier geht es in die Arena.</summary>
    public static float ExitZ => GateZ - 4f;
    /// <summary>Hier wartet der erste Kunde: zwischen Barriere und Tor, rechts, abseits der Fässer.</summary>
    public static readonly Vector2 CustomerPos = Center + new Vector2(16f, -12f);
    /// <summary>Der Hof-Kunde wartet, bis er bedient ist.</summary>
    public const float CustomerPatience = 1e6f;
    /// <summary>So nah beieinander müssen beide Hupen gedrückt werden.</summary>
    public const float HornWindow = 0.6f;

    public bool Active { get; private set; }
    public bool Drifted { get; private set; }
    public bool SwitchHit { get; private set; }
    public bool Honked { get; private set; }
    /// <summary>Gibt es in diesem Hof eine Bestellung (abhängig vom Wagen)?</summary>
    public bool HasOrder { get; private set; }
    /// <summary>Die erste Bestellung ist bedient (oder es gibt keine).</summary>
    public bool Served { get; private set; }
    public bool GateOpen => Honked;
    /// <summary>Zahl der Aufgaben in diesem Hof (Lampen über dem Tor).</summary>
    public int Tasks => HasOrder ? 4 : 3;
    public int Done => (Drifted ? 1 : 0) + (SwitchHit ? 1 : 0) + (HasOrder && Served ? 1 : 0) + (Honked ? 1 : 0);
    /// <summary>Alle Vorbedingungen fürs Hupen erfüllt.</summary>
    public bool ReadyToHonk => Drifted && SwitchHit && (Served || !HasOrder);

    private readonly float[] _hornAt = { -99f, -99f };
    private float _time;

    public event Action? DriftDone;
    public event Action? SwitchDone;
    public event Action? OrderDone;
    public event Action? GateOpened;
    /// <summary>
    /// Durch die Pappkarton-Wand gefahren, ohne zu driften: zählt nicht, das Spiel sagt es (KI-Gutachten 18.12.2026,
    /// Punkt 8: die Wand war passierbar, ohne dass klar wurde, warum die Aufgabe offen bleibt).
    /// </summary>
    public event Action? BarrierWithoutDrift;
    private bool _inBarrier;
    /// <summary>Durchs Tor gefahren: Runde starten.</summary>
    public event Action? Left;

    /// <param name="withOrder">Mit Hof-Bestellung (Wagen, die Kunden per Wurf bedienen).</param>
    public void Begin(bool withOrder = false)
    {
        Active = true;
        HasOrder = withOrder;
        Drifted = SwitchHit = Honked = Served = _inBarrier = false;
        _hornAt[0] = _hornAt[1] = -99f;
        _time = 0f;
    }

    /// <summary>Überspringen (Tests, Debug): sofort fertig, ohne Ereignis.</summary>
    public void Skip() => Active = false;

    public static bool InBarrier(Vector2 p) =>
        p.X >= BarrierMin.X && p.X <= BarrierMax.X && p.Y >= BarrierMin.Y && p.Y <= BarrierMax.Y;

    public void Update(Vector2 vehiclePos, bool drifting, float dt)
    {
        if (!Active) return;
        _time += dt;
        bool inBarrier = InBarrier(vehiclePos);
        if (!Drifted && drifting && inBarrier)
        {
            Drifted = true;
            DriftDone?.Invoke();
        }
        if (_inBarrier && !inBarrier && !Drifted) BarrierWithoutDrift?.Invoke();
        _inBarrier = inBarrier;
        if (GateOpen && vehiclePos.Y < ExitZ)
        {
            Active = false;
            Left?.Invoke();
        }
    }

    /// <summary>Ein geschleudertes Fass ist explodiert.</summary>
    public void OnBlast(Vector2 pos)
    {
        if (!Active || SwitchHit || Vector2.Distance(pos, SwitchPos) > SwitchRadius) return;
        SwitchHit = true;
        SwitchDone?.Invoke();
    }

    /// <summary>Der Hof-Kunde hat seine Bestellung bekommen.</summary>
    public void OnServed()
    {
        if (!Active || !HasOrder || Served) return;
        Served = true;
        OrderDone?.Invoke();
    }

    /// <summary>Hupe von Spieler 0 oder 1. Solo reicht eine Hupe.</summary>
    public void Horn(int player, bool solo)
    {
        if (!Active || Honked || !ReadyToHonk) return;
        _hornAt[Math.Clamp(player, 0, 1)] = _time;
        if (solo || MathF.Abs(_hornAt[0] - _hornAt[1]) <= HornWindow)
        {
            Honked = true;
            GateOpened?.Invoke();
        }
    }

    public byte Flags => (byte)((Active ? 1 : 0) | (Drifted ? 2 : 0) | (SwitchHit ? 4 : 0) | (Honked ? 8 : 0)
        | (HasOrder ? 16 : 0) | (Served ? 32 : 0));

    /// <summary>Gast: Anzeige-Stand vom Host.</summary>
    public void LoadFlags(byte f)
    {
        Active = (f & 1) != 0;
        Drifted = (f & 2) != 0;
        SwitchHit = (f & 4) != 0;
        Honked = (f & 8) != 0;
        HasOrder = (f & 16) != 0;
        Served = (f & 32) != 0;
    }
}
