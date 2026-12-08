using System;
using ZweiAmSteuer.Core.Events;

namespace ZweiAmSteuer.Core.Vehicle;

public enum RoofJumpState
{
    Ready,
    /// <summary>Ein Spieler hat angefragt, das Signal-Icon steht 1,5 s über dem Fahrzeug.</summary>
    Requested,
    Jumping,
    Cooldown,
}

/// <summary>
/// Dachsprung-Dodge mit Rollentausch (GDD 5.2): Anfrage → Bestätigung durch den Partner →
/// 0,8 s Fassrollen-Sprung (+35 % Tempo, 0,6 s unverwundbar) → Druckwelle 5 m beim Aufsetzen.
/// Abklingzeit 12 s ab Sprungbeginn. Solo: die Taste löst den Sprung sofort aus, ohne Tausch (GDD 12).
/// </summary>
public sealed class RoofJumpController
{
    public const float RequestWindow = 1.5f;
    public const float JumpDuration = 0.8f;
    public const float InvulnerableDuration = 0.6f;
    public const float Cooldown = 12f;
    public const float SpeedBoost = 1.35f;
    public const float ShockwaveRadius = 5f;

    private readonly GameplayEventBus? _bus;

    public RoofJumpController(GameplayEventBus? bus = null) => _bus = bus;

    /// <summary>Abklingzeit dieses Wagens (Fahrschulwagen kürzer: „Der Lehrer greift ein“, <see cref="Vehicles.SwapCooldown"/>).</summary>
    public float CooldownSeconds { get; init; } = Cooldown;

    public RoofJumpState State { get; private set; } = RoofJumpState.Ready;
    public SeatRole? Requester { get; private set; }
    public float RequestTimeLeft { get; private set; }
    public float JumpTime { get; private set; }
    public float CooldownLeft { get; private set; }
    /// <summary>Ob der laufende Sprung beim Aufsetzen die Rollen tauscht.</summary>
    public bool SwapsRoles { get; private set; }

    public bool IsJumping => State == RoofJumpState.Jumping;
    public bool IsInvulnerable => IsJumping && JumpTime < InvulnerableDuration;
    /// <summary>Fortschritt 0–1 für die Fassrolle.</summary>
    public float JumpProgress => IsJumping ? Math.Clamp(JumpTime / JumpDuration, 0f, 1f) : 0f;

    /// <summary>Sprung startet (Spiel: Schub, Drehung, Animation).</summary>
    public event Action? JumpStarted;
    /// <summary>Aufgesetzt (Spiel: Druckwelle). Argument: ob die Rollen jetzt getauscht werden.</summary>
    public event Action<bool>? Landed;
    public event Action? RequestExpired;

    /// <summary>
    /// Ein Spieler drückt die Tausch-Taste. Gibt true zurück, wenn die Eingabe etwas bewirkt hat.
    /// Drückt der Partner während einer offenen Anfrage, gilt das als Bestätigung.
    /// </summary>
    public bool Press(SeatRole seat, bool solo)
    {
        switch (State)
        {
            case RoofJumpState.Ready when solo:
                Begin(swap: false);
                return true;
            case RoofJumpState.Ready:
                State = RoofJumpState.Requested;
                Requester = seat;
                RequestTimeLeft = RequestWindow;
                return true;
            case RoofJumpState.Requested when Requester != seat:
                Begin(swap: true);
                return true;
            default:
                return false;
        }
    }

    /// <summary>Erzwungener Tausch ohne Abklingzeit (Lieferstopp, GDD 5.3).</summary>
    public void ForceSwapJump()
    {
        if (IsJumping) return;
        float keepCooldown = State == RoofJumpState.Cooldown ? CooldownLeft : 0f;
        Begin(swap: true);
        CooldownLeft = keepCooldown;
    }

    private void Begin(bool swap)
    {
        State = RoofJumpState.Jumping;
        Requester = null;
        RequestTimeLeft = 0f;
        JumpTime = 0f;
        SwapsRoles = swap;
        CooldownLeft = CooldownSeconds;
        JumpStarted?.Invoke();
    }

    /// <summary>Gast: Anzeige-Zustand vom Host übernehmen (keine Ereignisse).</summary>
    public void LoadReplica(RoofJumpState state, SeatRole? requester, float jumpTime, float cooldown)
    {
        State = state;
        Requester = requester;
        JumpTime = jumpTime;
        CooldownLeft = cooldown;
        RequestTimeLeft = state == RoofJumpState.Requested ? RequestTimeLeft : 0f;
    }

    public void Update(float dt)
    {
        if (dt <= 0f) return;
        switch (State)
        {
            case RoofJumpState.Requested:
                RequestTimeLeft -= dt;
                if (RequestTimeLeft <= 0f)
                {
                    State = RoofJumpState.Ready;
                    Requester = null;
                    RequestTimeLeft = 0f;
                    RequestExpired?.Invoke();
                }
                break;
            case RoofJumpState.Jumping:
                JumpTime += dt;
                CooldownLeft = Math.Max(0f, CooldownLeft - dt);
                if (JumpTime >= JumpDuration)
                {
                    bool swap = SwapsRoles;
                    State = CooldownLeft > 0f ? RoofJumpState.Cooldown : RoofJumpState.Ready;
                    SwapsRoles = false;
                    Landed?.Invoke(swap);
                }
                break;
            case RoofJumpState.Cooldown:
                CooldownLeft -= dt;
                if (CooldownLeft <= 0f)
                {
                    CooldownLeft = 0f;
                    State = RoofJumpState.Ready;
                }
                break;
        }
    }
}
