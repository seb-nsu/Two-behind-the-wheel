using System;
using ZweiAmSteuer.Core.Events;

namespace ZweiAmSteuer.Core.Input;

/// <summary>
/// Ordnet die beiden Spieler (Peer-Ids) dynamisch dem Fahrer- und Schützen-Sitz zu (GDD 15.2).
/// Im Solo-Modus sitzt derselbe Peer auf beiden Plätzen; Tauschen ändert dann nichts.
/// </summary>
public sealed class SeatAssignment
{
    private readonly GameplayEventBus? _bus;

    public SeatAssignment(int driverPeer, int gunnerPeer, GameplayEventBus? bus = null)
    {
        DriverPeer = driverPeer;
        GunnerPeer = gunnerPeer;
        _bus = bus;
    }

    public int DriverPeer { get; private set; }
    public int GunnerPeer { get; private set; }
    public bool IsSolo => DriverPeer == GunnerPeer;

    public SeatRole RoleOf(int peer)
    {
        if (peer == DriverPeer) return SeatRole.Driver;
        if (peer == GunnerPeer) return SeatRole.Gunner;
        throw new ArgumentOutOfRangeException(nameof(peer), peer, "Peer sitzt nicht im Fahrzeug");
    }

    public int PeerIn(SeatRole role) => role == SeatRole.Driver ? DriverPeer : GunnerPeer;

    public void Swap()
    {
        if (IsSolo) return;
        (DriverPeer, GunnerPeer) = (GunnerPeer, DriverPeer);
        _bus?.RaiseRoleSwapped(DriverPeer, GunnerPeer);
    }

    public void Set(int driverPeer, int gunnerPeer)
    {
        DriverPeer = driverPeer;
        GunnerPeer = gunnerPeer;
    }
}
