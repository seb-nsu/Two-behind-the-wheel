using Godot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.Run;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Drei Pings (Lesbarkeit 11.12.2026, GDD 4 „Kommunikation“): Steuerkreuz links/unten/oben bzw. 1/2/3. Host und lokal
/// werten die Tasten beider Spieler aus, der Gast bekommt jeden Ping als Ereignis (Protokoll 29).
/// </summary>
public partial class Main
{
    private readonly PingBoard _pings = new();
    private PingView _pingView = null!;
    private int _pingSeqSeen;

    /// <summary>Für Tests: Pings der Runde.</summary>
    internal PingBoard Pings => _pings;
    internal PingView PingView => _pingView;

    private void SetUpPings()
    {
        _pingView = new PingView();
        AddChild(_pingView);
        _miniMap.Pings = _pings;
    }

    /// <summary>Host und lokal: neue Ping-Tasten beider Spieler auswerten.</summary>
    private void HandlePings()
    {
        int players = _seats.IsSolo ? 1 : 2;
        var car = new System.Numerics.Vector2(_vehicle.GlobalPosition.X, _vehicle.GlobalPosition.Z);
        for (int p = 0; p < players; p++)
        {
            var kind = PingInput.Pressed(_packets[p].Buttons, _prevPackets[p].Buttons);
            if (kind == PingKind.None) continue;
            bool gunner = _seats.IsSolo || _seats.GunnerPeer == p + 1;
            var target = PingBoard.Target(kind, gunner, _packets[p].AimWorldXZ, car, _vehicle.Model.Forward, NearestFuel(car));
            if (!_pings.Add(p, kind, target)) continue;
            if (_mode == SessionMode.Host) QueuePingEvent(p, kind, target);
        }
    }

    /// <summary>Nächster Kanister in 150 m, sonst null (für „Tanken!“).</summary>
    private System.Numerics.Vector2? NearestFuel(System.Numerics.Vector2 car)
    {
        float best = 150f * 150f;
        System.Numerics.Vector2? found = null;
        foreach (ref readonly var d in _combat.Drops.Items)
        {
            if (d.Kind is not (DropKind.Fuel or DropKind.ReserveFuel)) continue;
            float q = System.Numerics.Vector2.DistanceSquared(d.Pos, car);
            if (q < best) { best = q; found = d.Pos; }
        }
        return found;
    }

    private void QueuePingEvent(int player, PingKind kind, System.Numerics.Vector2 pos)
    {
        _events.Byte((byte)NetEvent.Ping);
        _events.Byte((byte)player);
        _events.Byte((byte)kind);
        _events.Pos(pos);
        _eventCount++;
    }

    /// <summary>Pings altern lassen und zeichnen; neuer Ping: kurzer Ton.</summary>
    private void ShowPings(float dt)
    {
        _pings.Tick(dt);
        if (_pings.Seq != _pingSeqSeen)
        {
            _pingSeqSeen = _pings.Seq;
            _sfx.Play(SfxId.Radio);
        }
        _pingView.Show(_pings, _vehicle.GlobalPosition, 3.4f, dt);
    }
}
