using System;

namespace ZweiAmSteuer.Core.Combat;

public enum HookTargetKind
{
    None,
    /// <summary>Fass, Kanister, Kühlbox, Wasserball: packen, auf einen Platz am Dach, schleudern oder an die Stoßstange.</summary>
    Throwable,
    /// <summary>Gegner: packen und als Abrissbirne schleudern.</summary>
    Enemy,
    /// <summary>Unbeweglicher Anker (Poller, Fels): Anker-Schwung.</summary>
    Anchor,
}

public enum HookState
{
    Idle,
    /// <summary>Taste gedrückt ohne Ziel und ohne Ladung: kurzes Antippen wird zum XP-Staubsauger.</summary>
    Tapping,
    /// <summary>Magnet zieht ein Objekt auf einen freien Platz am Dach.</summary>
    Pulling,
    /// <summary>Taste gedrückt, während etwas am Dach hängt: loslassen wirft, halten heftet an die Stoßstange.</summary>
    Charging,
    /// <summary>Nach dem Packen weiter gedrückt: loslassen lässt das Stück am Dach, lange halten heftet es an die Stoßstange.</summary>
    HoldingGrab,
    /// <summary>Anker-Schwung um einen festen Punkt.</summary>
    Swinging,
}

public enum HookAction
{
    None,
    Vacuum,
    /// <summary>Das herangezogene Objekt sitzt jetzt auf seinem Platz am Dach.</summary>
    Grabbed,
    Throw,
    AttachBumper,
    EndSwing,
}

/// <summary>
/// Zeitablauf des Magnet-Greifhakens (GDD 6, Aufgabe 1.9) ohne Physik. Überarbeitet am 06.12.2026 nach Sebastians
/// Testlauf: Greifen und Werfen sind zwei getrennte Drücke, damit nichts mehr ungewollt an der Stoßstange klebt.
/// <list type="bullet">
/// <item>Drücken auf ein Objekt oder einen Gegner, solange nichts am Wagen hängt: heranziehen, es hängt danach seitlich
/// oder hinten am Wagen (Plätze rundum, seit 06.12.2026 nicht mehr auf dem Dach) und explodiert bei Feindkontakt.</item>
/// <item>Drücken, während etwas am Wagen hängt (Werfen hat Vorrang, auch mit neuem Ziel im Visier): kurz loslassen wirft das älteste
/// Stück im Bogen genau auf den Zielpunkt; gedrückt halten (<see cref="BumperHoldTime"/>) heftet ein Fass an die Stoßstange.</item>
/// <item>Beim Packen durchgehend halten (<see cref="GrabToBumperTime"/>): das Fass klebt an der Stoßstange. Früher loslassen: es bleibt am Dach.</item>
/// <item>Antippen ohne Ziel und ohne Ladung: XP-Staubsauger. Anker: Schwung, solange gedrückt (max. <see cref="MaxSwingTime"/>).</item>
/// </list>
/// </summary>
public sealed class HookController
{
    public const float Range = 18f;
    public const float TapTime = 0.3f;
    public const float PullTime = 0.25f;
    /// <summary>So lange mit Ladung halten, bis ein Fass an die Stoßstange wandert. Länger als ein normaler Wurf-Druck.</summary>
    public const float BumperHoldTime = 0.7f;
    /// <summary>
    /// Beim Packen durchgehend gedrückt halten: ab dieser Zeit (ab Druck) klebt das Fass an der Stoßstange.
    /// Sebastian 06.12.2026: Das Kleben bleibt, aber mit mehr Zeit; vorher waren es 0,6 s und der Wurf ging beim Loslassen.
    /// </summary>
    public const float GrabToBumperTime = 1.5f;
    public const float MaxSwingTime = 1.6f;
    public const float VacuumRange = 12f;
    /// <summary>Plätze am Dach (links, rechts, oben).</summary>
    public const int MaxSlots = 3;

    /// <summary>Wurfweite: Der Wurf landet auf dem Zielpunkt, höchstens so weit vom Wagen.</summary>
    public const float MaxThrowRange = 32f;
    public const float MinThrowRange = 4f;

    private bool _releasedDuringGrab;

    public HookState State { get; private set; } = HookState.Idle;
    /// <summary>Eine Stoßstangen-Bombe klebt vorne und wartet auf den nächsten Ramm-Treffer.</summary>
    public bool HasBumperBomb { get; private set; }
    public HookTargetKind TargetKind { get; private set; }
    public float StateTime { get; private set; }
    /// <summary>Belegte Plätze am Dach (inklusive des Objekts, das gerade herangezogen wird).</summary>
    public int Carried { get; private set; }
    /// <summary>Das älteste Stück am Dach ist ein Wurfobjekt (kein Gegner) und taugt als Stoßstangen-Bombe.</summary>
    public bool OldestIsThrowable { get; set; } = true;

    public bool HasFreeSlot => Carried < MaxSlots;

    /// <summary>
    /// Würde ein Druck auf dieses Ziel greifen (statt zu werfen)? Sebastian 06.12.2026: Werfen hat Vorrang. Hängt etwas
    /// am Wagen, wirft der nächste Druck immer, auch wenn ein neues Ziel im Visier ist.
    /// </summary>
    public bool WouldGrab(HookTargetKind target) =>
        target is HookTargetKind.Throwable or HookTargetKind.Enemy && Carried == 0;

    public void Press(HookTargetKind target)
    {
        if (State != HookState.Idle) return;
        StateTime = 0f;
        if (WouldGrab(target))
        {
            _releasedDuringGrab = false;
            TargetKind = target;
            Carried++;
            State = HookState.Pulling;
            return;
        }
        if (Carried > 0)
        {
            TargetKind = HookTargetKind.None;
            State = HookState.Charging;
            return;
        }
        TargetKind = target;
        State = target == HookTargetKind.Anchor ? HookState.Swinging : HookState.Tapping;
    }

    public HookAction Release()
    {
        switch (State)
        {
            case HookState.Tapping:
                State = HookState.Idle;
                return StateTime <= TapTime ? HookAction.Vacuum : HookAction.None;
            case HookState.Charging:
                State = HookState.Idle;
                if (Carried <= 0) return HookAction.None;
                Carried--;
                return HookAction.Throw;
            case HookState.Swinging:
                State = HookState.Idle;
                return HookAction.EndSwing;
            case HookState.Pulling:
                // Ziehen läuft auch ohne gedrückte Taste zu Ende; das Stück bleibt danach am Dach.
                _releasedDuringGrab = true;
                return HookAction.None;
            case HookState.HoldingGrab:
                State = HookState.Idle;
                return HookAction.None;
            default:
                return HookAction.None;
        }
    }

    public HookAction Update(float dt)
    {
        StateTime += dt;
        switch (State)
        {
            case HookState.Pulling when StateTime >= PullTime:
                // Taste noch gedrückt: weiter zählen, ob es an die Stoßstange soll.
                State = _releasedDuringGrab ? HookState.Idle : HookState.HoldingGrab;
                if (_releasedDuringGrab) StateTime = 0f;
                return HookAction.Grabbed;
            case HookState.HoldingGrab when StateTime >= GrabToBumperTime && !HasBumperBomb && TargetKind == HookTargetKind.Throwable && Carried > 0:
                State = HookState.Idle;
                StateTime = 0f;
                HasBumperBomb = true;
                Carried--;
                return HookAction.AttachBumper;
            case HookState.Charging when StateTime >= BumperHoldTime && !HasBumperBomb && OldestIsThrowable && Carried > 0:
                State = HookState.Idle;
                StateTime = 0f;
                HasBumperBomb = true;
                Carried--;
                return HookAction.AttachBumper;
            case HookState.Swinging when StateTime >= MaxSwingTime:
                State = HookState.Idle;
                return HookAction.EndSwing;
        }
        return HookAction.None;
    }

    /// <summary>
    /// Der Fahrer hat ein Wurfobjekt überfahren und damit auf einen freien Platz geladen (Sebastian 06.12.2026).
    /// Gibt false zurück, wenn alle Plätze belegt sind; dann zerbricht das Objekt wie bisher.
    /// </summary>
    public bool LoadByDriving()
    {
        if (!HasFreeSlot) return false;
        Carried++;
        return true;
    }

    /// <summary>Stoßstangen-Bombe ist beim Rammen detoniert.</summary>
    public void BumperDetonated()
    {
        HasBumperBomb = false;
    }

    /// <summary>Ein Stück am Dach ist ohne Wurf verloren gegangen (z. B. Runde neu, Gegner gestorben).</summary>
    public void Dropped()
    {
        if (Carried > 0) Carried--;
    }

    public void Cancel()
    {
        if (State == HookState.Pulling && Carried > 0) Carried--;
        State = HookState.Idle;
    }

    /// <summary>
    /// Flugbahn eines Wurfs, der genau auf dem Zielpunkt landet (GDD 6, 06.12.2026): Weite auf
    /// <see cref="MinThrowRange"/>–<see cref="MaxThrowRange"/> begrenzt, Flugzeit wächst mit der Weite
    /// (10 m ≈ 0,65 s, 30 m ≈ 1 s), damit man den Bogen sieht. Liefert die Landestelle und die Startgeschwindigkeit.
    /// </summary>
    public static (System.Numerics.Vector2 Landing, System.Numerics.Vector3 Velocity, float FlightTime) Lob(
        System.Numerics.Vector2 vehicle, System.Numerics.Vector3 start, System.Numerics.Vector2 aim, float gravity, float landHeight = 0.4f)
    {
        var fromCar = aim - vehicle;
        float len = fromCar.Length();
        System.Numerics.Vector2 dir = len > 1e-3f ? fromCar / len : new System.Numerics.Vector2(0f, -1f);
        var landing = vehicle + dir * Math.Clamp(len, MinThrowRange, MaxThrowRange);
        var flat = landing - new System.Numerics.Vector2(start.X, start.Z);
        float t = FlightTime(flat.Length());
        float vy = (landHeight - start.Y + 0.5f * gravity * t * t) / t;
        return (landing, new System.Numerics.Vector3(flat.X / t, vy, flat.Y / t), t);
    }

    public static float FlightTime(float distance) => 0.45f + 0.018f * Math.Max(0f, distance);
}
