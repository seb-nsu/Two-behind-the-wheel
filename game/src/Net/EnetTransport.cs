using System;
using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Core.Net;

namespace ZweiAmSteuer.Net;

/// <summary>
/// Direkte Verbindung über ENet (in Godot eingebaut), ohne Steam: für zwei Fenster auf einem Rechner, LAN und
/// die automatischen Netz-Tests. Kanal 0 verlässlich, Kanal 1 unverlässlich.
/// </summary>
public sealed class EnetTransport : INetTransport
{
    public const int DefaultPort = 24680;

    private readonly ENetConnection _host = new();
    private ENetPacketPeer? _peer;
    private readonly bool _isHost;
    private readonly string _endpoint;

    private EnetTransport(bool isHost, string endpoint)
    {
        _isHost = isHost;
        _endpoint = endpoint;
    }

    public static EnetTransport Listen(int port)
    {
        var t = new EnetTransport(true, $"Port {port}");
        var err = t._host.CreateHostBound("*", port, 1, 2);
        if (err != Error.Ok) throw new InvalidOperationException($"ENet: Port {port} nicht verfügbar ({err})");
        t.State = TransportState.Connecting;
        return t;
    }

    public static EnetTransport Connect(string address, int port)
    {
        var t = new EnetTransport(false, $"{address}:{port}");
        var err = t._host.CreateHost(1, 2);
        if (err != Error.Ok) throw new InvalidOperationException($"ENet: kein Host ({err})");
        t._peer = t._host.ConnectToHost(address, port, 2);
        if (t._peer == null) throw new InvalidOperationException($"ENet: Verbindung zu {address}:{port} fehlgeschlagen");
        t.State = TransportState.Connecting;
        return t;
    }

    public TransportState State { get; private set; } = TransportState.Idle;
    public string Description => $"ENet {(_isHost ? "Host" : "Gast")} {_endpoint}";

    public void Send(ReadOnlySpan<byte> message, bool reliable)
    {
        if (State != TransportState.Connected || _peer == null) return;
        int flags = (int)(reliable ? ENetPacketPeer.FlagReliable : ENetPacketPeer.FlagUnreliableFragment);
        _peer.Send(reliable ? 0 : 1, message.ToArray(), flags);
    }

    public void Poll(List<byte[]> received)
    {
        if (State is TransportState.Idle or TransportState.Disconnected) return;
        for (int guard = 0; guard < 256; guard++)
        {
            var ev = _host.Service(0);
            var type = (ENetConnection.EventType)(int)ev[0];
            if (type == ENetConnection.EventType.None) break;
            var peer = ev[1].As<ENetPacketPeer>();
            switch (type)
            {
                case ENetConnection.EventType.Connect:
                    if (_isHost && _peer != null && _peer != peer) { peer.PeerDisconnect(); break; } // nur ein Gast
                    _peer = peer;
                    State = TransportState.Connected;
                    break;
                case ENetConnection.EventType.Disconnect:
                    if (peer == _peer)
                    {
                        _peer = null;
                        State = _isHost ? TransportState.Connecting : TransportState.Disconnected;
                        if (_isHost) LostPeer = true;
                    }
                    break;
                case ENetConnection.EventType.Receive:
                    received.Add(peer.GetPacket());
                    break;
                case ENetConnection.EventType.Error:
                    State = TransportState.Disconnected;
                    return;
            }
        }
    }

    /// <summary>Host: der Gast war verbunden und ist weg (Host wartet weiter).</summary>
    public bool LostPeer { get; set; }

    private bool _disposed;

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_peer != null)
        {
            // Sanft trennen: ENet schickt zuerst alles Ausstehende (z. B. Bye), dann die Trennung. Höchstens 200 ms warten.
            _peer.PeerDisconnectLater();
            for (int i = 0; i < 20; i++)
            {
                var ev = _host.Service(10);
                if ((ENetConnection.EventType)(int)ev[0] == ENetConnection.EventType.Disconnect) break;
            }
            _peer = null;
        }
        _host.Flush();
        _host.Destroy();
        State = TransportState.Disconnected;
    }
}
