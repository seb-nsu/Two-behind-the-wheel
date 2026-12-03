using System;

namespace ZweiAmSteuer.Core.Combat;

public enum HookTargetKind
{
    None,
    /// <summary>Explosives Fass, Kanister, Requisite: ziehen, schleudern oder an die Stoßstange.</summary>
    Throwable,
    /// <summary>Gegner: ziehen und als Abrissbirne schleudern.</summary>
    Enemy,
    /// <summary>Unbeweglicher Anker (Poller, Fels): Anker-Schwung.</summary>
    Anchor,
}

public enum HookState
{
    Idle,
    /// <summary>Taste gedrückt ohne Ziel: kurzes Antippen wird zum XP-Staubsauger.</summary>
    Tapping,
    /// <summary>Magnet zieht das Objekt heran.</summary>
    Pulling,
    /// <summary>Objekt hängt am Magneten über dem Fahrzeug.</summary>
    Holding,
    /// <summary>Anker-Schwung um einen festen Punkt.</summary>
    Swinging,
}

public enum HookAction
{
    None,
    Vacuum,
    Throw,
    AttachBumper,
    EndSwing,
}

/// <summary>
/// Zeitablauf des Magnet-Greifhakens (GDD 6, Aufgabe 1.9) ohne Physik:
/// Antippen ohne Ziel = XP-Staubsauger; Objekt/Gegner: heranziehen, sofort loslassen = schleudern,
/// gedrückt halten = Stoßstangen-Bombe; Anker: Schwung, solange gedrückt (max. <see cref="MaxSwingTime"/>).
/// </summary>
public sealed class HookController
{
    public const float Range = 18f;
    public const float TapTime = 0.3f;
    public const float PullTime = 0.2f;
    public const float BumperHoldTime = 0.6f;
    public const float MaxSwingTime = 1.6f;
    public const float VacuumRange = 12f;

    private bool _releasedWhilePulling;

    public HookState State { get; private set; } = HookState.Idle;
    /// <summary>Eine Stoßstangen-Bombe klebt vorne und wartet auf den nächsten Ramm-Treffer.</summary>
    public bool HasBumperBomb { get; private set; }
    public HookTargetKind TargetKind { get; private set; }
    public float StateTime { get; private set; }

    public void Press(HookTargetKind target)
    {
        if (State != HookState.Idle) return;
        TargetKind = target;
        StateTime = 0f;
        _releasedWhilePulling = false;
        State = target switch
        {
            HookTargetKind.None => HookState.Tapping,
            HookTargetKind.Anchor => HookState.Swinging,
            _ => HookState.Pulling,
        };
    }

    public HookAction Release()
    {
        switch (State)
        {
            case HookState.Tapping:
                State = HookState.Idle;
                return StateTime <= TapTime ? HookAction.Vacuum : HookAction.None;
            case HookState.Pulling:
                _releasedWhilePulling = true;
                return HookAction.None;
            case HookState.Holding:
                State = HookState.Idle;
                return HookAction.Throw;
            case HookState.Swinging:
                State = HookState.Idle;
                return HookAction.EndSwing;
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
                State = HookState.Holding;
                StateTime = 0f;
                if (_releasedWhilePulling)
                {
                    State = HookState.Idle;
                    return HookAction.Throw;
                }
                break;
            case HookState.Holding when StateTime >= BumperHoldTime && TargetKind == HookTargetKind.Throwable && !HasBumperBomb:
                State = HookState.Idle;
                StateTime = 0f;
                HasBumperBomb = true;
                return HookAction.AttachBumper;
            case HookState.Swinging when StateTime >= MaxSwingTime:
                State = HookState.Idle;
                return HookAction.EndSwing;
        }
        return HookAction.None;
    }

    /// <summary>Stoßstangen-Bombe ist beim Rammen detoniert.</summary>
    public void BumperDetonated()
    {
        HasBumperBomb = false;
    }

    public void Cancel() => State = HookState.Idle;
}
