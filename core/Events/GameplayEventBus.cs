using System;

namespace ZweiAmSteuer.Core.Events;

/// <summary>Rollen im Fahrzeug (GDD 4).</summary>
public enum SeatRole
{
    Driver,
    Gunner,
}

/// <summary>
/// Zentraler Gameplay-Event-Bus (GDD 15.3). Systeme wie Blame-Tracker, Chefin-Funk,
/// Duo-Statistik und Karten-Synergien hören hier mit, ohne die Auslöser zu kennen.
/// Eine Instanz pro Run; wird beim Run-Ende verworfen, damit keine Abonnements hängen bleiben.
/// </summary>
public sealed class GameplayEventBus
{
    public event Action? DriftStarted;
    public event Action<float>? DriftEnded;               // Driftdauer in Sekunden
    public event Action<int>? EnemyRammed;                // Gegner-Index im Gegner-Array
    public event Action<int>? PropHooked;                 // Prop-Id
    public event Action<int, int>? RoleSwapped;           // PeerId neuer Fahrer, PeerId neuer Schütze
    public event Action<int>? DeliveryCompleted;          // Nummer des Lieferstopps (1–3)

    public void RaiseDriftStarted() => DriftStarted?.Invoke();
    public void RaiseDriftEnded(float seconds) => DriftEnded?.Invoke(seconds);
    public void RaiseEnemyRammed(int enemyIndex) => EnemyRammed?.Invoke(enemyIndex);
    public void RaisePropHooked(int propId) => PropHooked?.Invoke(propId);
    public void RaiseRoleSwapped(int driverPeer, int gunnerPeer) => RoleSwapped?.Invoke(driverPeer, gunnerPeer);
    public void RaiseDeliveryCompleted(int stop) => DeliveryCompleted?.Invoke(stop);
}
