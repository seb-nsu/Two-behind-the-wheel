using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Combat;
using ZweiAmSteuer.Controls;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.UI;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Online-Koop (Aufgaben 1.13, 1.14): Host-autoritative Simulation mit Peer-zu-Rolle-Zuordnung, Snapshots mit 30 Hz,
/// Client-Side Prediction beim Gast (Zurücksetzen und Nachrechnen), 150 ms Rewind-Toleranz für Schüsse und Haken.
/// </summary>
public partial class Main
{
    // Host
    private readonly RemoteInputBuffer _remote = new();
    private readonly LagCompensation _lag = new();
    private readonly ByteWriter _writer = new(8192);
    private readonly ByteWriter _events = new(256);
    private int _eventCount;
    private readonly List<byte[]> _inbox = new();

    // Gast
    private readonly CombatReplica _replica = new();
    private readonly ClientPrediction _prediction = new();
    private readonly DriverControls[] _replay = new DriverControls[ClientPrediction.HistorySize];
    private readonly List<PlayerInputPacket> _sent = new();
    private byte[]? _latestSnapshot;
    private readonly SnapshotOrder _order = new(NetSession.FirstRound);
    private bool _haveSnapshot;
    private VehicleNetState _remoteState;
    private float _remoteAge;
    private HookSystem.View _hookView;
    private int _snapshotsReceived;
    private double _pingMs;
    private readonly Dictionary<uint, ulong> _sendTimeUsec = new();
    private float _correctionAvg;

    // Netz-Messung (Review-Paket C-04): CSV pro Sitzung, Detailanzeige mit Taste N.
    private readonly NetMeter _meter = new();
    private bool _netDetails;

    public int SnapshotsReceived => _snapshotsReceived;
    public float CorrectionAverage => _correctionAvg;
    public RemoteInputBuffer Remote => _remote;

    // ---------- Host ----------

    /// <summary>Eingaben des Gasts abholen. False = Verbindung weg (Szene lädt neu).</summary>
    private bool HostReceive()
    {
        var t = NetSession.Transport;
        if (t == null || t.State == TransportState.Disconnected)
        {
            _script?.PeerGone("Gast getrennt");
            NetSession.Close(silent: false);
            ReloadRun();
            return false;
        }
        if (NetSession.PeerLost && !HostWaitForGuest(t)) return false;
        _inbox.Clear();
        t.Poll(_inbox);
        foreach (var m in _inbox)
        {
            if (m.Length == 0) continue;
            _meter.Stats.Received(m.Length);
            switch ((NetMessage)m[0])
            {
                case NetMessage.Inputs:
                    var r = new ByteReader(m);
                    r.Byte();
                    int n = Protocol.ReadInputs(ref r, _inputScratch);
                    // Nachzügler aus der vorigen Runde (nach einem Neustart) zeigen auf Host-Ticks, die es hier noch
                    // nicht gab. Sie würden den Puffer auf alte Tick-Nummern festlegen und neue Eingaben verwerfen.
                    for (int i = 0; i < n; i++)
                        if (_inputScratch[i].ViewTick <= _tick + StaleInputMargin) _remote.Add(_inputScratch[i]);
                    break;
                case NetMessage.Restart:
                    NetSession.ReceiveRestart(m);
                    ReloadRun();
                    return false;
                case NetMessage.Bye:
                    _script?.PeerGone("Gast beendet");
                    NetSession.Close(silent: false);
                    ReloadRun();
                    return false;
                case NetMessage.Hello:
                    // Gast hat neu verbunden (z. B. nach Neustart): nochmal begrüßen.
                    GreetReturningGuest(t);
                    break;
            }
        }
        return true;
    }

    // ---------- Wiederverbinden (Review-Paket C-15) ----------

    private bool _waitingForGuest;
    private float _reconnectLeft;
    private int _reconnectShown = -1;
    private int _reconnects;

    /// <summary>
    /// Host: Gast ist weg. Runde steht still, bis er sich innerhalb von <see cref="NetSession.ReconnectSeconds"/>
    /// mit Hello zurückmeldet. True = Gast ist wieder da, die Runde läuft in diesem Tick weiter.
    /// </summary>
    private bool HostWaitForGuest(INetTransport t)
    {
        if (!_waitingForGuest)
        {
            _waitingForGuest = true;
            _reconnectLeft = NetSession.ReconnectSeconds;
            _reconnectShown = -1;
            _remote.Reset();
        }
        _reconnectLeft -= Dt;
        if (_reconnectLeft <= 0f)
        {
            _waitingForGuest = false;
            _script?.PeerGone("Gast getrennt");
            NetSession.Close(silent: false);
            ReloadRun();
            return false;
        }
        ShowReconnectCountdown("NET_WAIT_GUEST");
        _inbox.Clear();
        t.Poll(_inbox);
        foreach (var m in _inbox)
        {
            if (m.Length >= 3 && (NetMessage)m[0] == NetMessage.Hello)
            {
                GreetReturningGuest(t);
                return true;
            }
        }
        return false;
    }

    private void GreetReturningGuest(INetTransport t)
    {
        Protocol.WriteWelcome(_writer, NetSession.Seed, (byte)NetSession.Biome, (byte)NetSession.Vehicle, (byte)NetSession.Shift, NetSession.GameMode, NetSession.ModeArg, NetSession.Onboarding);
        t.Send(_writer.Written, reliable: true);
        _remote.Reset();
        NetSession.PeerBack();
        if (_waitingForGuest)
        {
            _waitingForGuest = false;
            _reconnects++;
            _hud.Flash(Loc.T("NET_BACK"), 2.0, MessagePriority.System);
        }
    }

    /// <summary>Gast: Verbindung zum Host weg. Bis zu 60 s neu verbinden, solange steht die Anzeige.</summary>
    private bool _guestReconnecting;
    private float _retryIn;

    /// <summary>True = wieder verbunden, GuestTick läuft in diesem Tick weiter.</summary>
    private bool GuestReconnect(float dt)
    {
        if (!_guestReconnecting)
        {
            _guestReconnecting = true;
            _reconnectLeft = NetSession.ReconnectSeconds;
            _reconnectShown = -1;
            _retryIn = 0.5f;
            _sent.Clear();
        }
        _reconnectLeft -= dt;
        if (_reconnectLeft <= 0f || !NetSession.CanRejoin)
        {
            _guestReconnecting = false;
            _script?.PeerGone("Host getrennt");
            NetSession.Close(silent: false);
            ReloadRun();
            return false;
        }
        ShowReconnectCountdown("NET_RECONNECTING");
        var t = NetSession.Transport;
        if (t == null || t.State == TransportState.Disconnected)
        {
            _retryIn -= dt;
            if (_retryIn <= 0f)
            {
                NetSession.Rejoin();
                _retryIn = 2f;
            }
            return false;
        }
        switch (NetSession.PumpRejoin())
        {
            case NetSession.RejoinResult.SameRun:
                _guestReconnecting = false;
                _reconnects++;
                _hud.Flash(Loc.T("NET_BACK"), 2.0, MessagePriority.System);
                return true;
            case NetSession.RejoinResult.NewRun:
                // Host hat inzwischen eine neue Runde: als Gast neu laden.
                NetSession.PendingBanner = "NET_CONNECTED";
                ReloadRun();
                return false;
            case NetSession.RejoinResult.WrongVersion:
                NetSession.Close(silent: true);
                NetSession.PendingBanner = "NET_VERSION";
                ReloadRun();
                return false;
        }
        return false;
    }

    private void ShowReconnectCountdown(string key)
    {
        int left = Mathf.CeilToInt(_reconnectLeft);
        if (left == _reconnectShown) return;
        _reconnectShown = left;
        _hud.Flash(Loc.F(key, left), 1.5, MessagePriority.System);
    }

    private readonly PlayerInputPacket[] _inputScratch = new PlayerInputPacket[Protocol.InputRedundancy];
    /// <summary>So weit darf die vom Gast gesehene Host-Zeit vorauslaufen (Schwankung), sonst ist das Paket von vorher.</summary>
    private const uint StaleInputMargin = 30;

    private void HostSend()
    {
        var t = NetSession.Transport;
        if (t == null) return;
        _meter.Start("host");
        _meter.Tick(Dt, 0, 0f, _combat.Enemies.Count, _combat.Projectiles.Count);
        if (_eventCount > 0)
        {
            var w = new ByteWriter(_events.Length + 4);
            w.Byte((byte)NetMessage.Events);
            w.UShort((ushort)_eventCount);
            w.Bytes(_events.Written);
            t.Send(w.Written, reliable: true);
            _meter.Stats.Sent(w.Length);
            _events.Clear();
            _eventCount = 0;
        }
        if (_tick % Protocol.SnapshotEveryTicks != 0) return;
        var vs = _vehicle.CaptureNetState(_lastAim);
        SessionSnapshot.Write(_writer, _tick, _remote.LastConsumedTick, _remote.RepeatsSinceConsume, vs, _parts, NetSession.Round);
        _hookSystem.CaptureView().Write(_writer);
        WriteMasterBlock(_writer);
        _script?.SnapshotSent(_tick, vs);
        t.Send(_writer.Written, reliable: false);
        _meter.Stats.Sent(_writer.Length);
        _meter.Stats.SnapshotSent(_writer.Length);
    }

    private void OnPropRemoved(BreakableProp prop)
    {
        ForgetFlowObstacle(prop);
        if (_mode != SessionMode.Host || prop.PropId < 0) return;
        _events.Byte((byte)NetEvent.PropBroken);
        _events.UShort((ushort)prop.PropId);
        _eventCount++;
    }

    private void QueueExplosionEvent(Vector3 center, float r)
    {
        _events.Byte((byte)NetEvent.Explosion);
        _events.Pos(new System.Numerics.Vector2(center.X, center.Z));
        _events.Half(center.Y);
        _events.Half(r);
        _eventCount++;
    }

    private void QueueBlastEvent(BlastEvent b)
    {
        _events.Byte((byte)NetEvent.Blast);
        _events.Pos(b.Pos);
        _events.Half(b.Radius);
        _events.Byte((byte)b.Kind);
        _eventCount++;
    }

    private void QueueIceBallEvent(System.Numerics.Vector2 target)
    {
        _events.Byte((byte)NetEvent.IceBallLaunch);
        _events.Pos(target);
        _eventCount++;
    }

    private void QueueBouquetEvent(System.Numerics.Vector2 target)
    {
        _events.Byte((byte)NetEvent.BouquetLaunch);
        _events.Pos(target);
        _eventCount++;
    }

    /// <summary>Familienpizza oder Löschschaum: Start und Richtung (Protokoll 22).</summary>
    private void QueueLaunchEvent(NetEvent kind, System.Numerics.Vector2 from, System.Numerics.Vector2 dir)
    {
        _events.Byte((byte)kind);
        _events.Pos(from);
        _events.Half(dir.X);
        _events.Half(dir.Y);
        _eventCount++;
    }

    private void QueuePressEvent(PressLaunch p)
    {
        _events.Byte((byte)(p.Kind switch { RollKind.HayBale => NetEvent.HayBaleLaunch, RollKind.Bale => NetEvent.BaleLaunch, _ => NetEvent.PressLaunch }));
        _events.Pos(p.From);
        _events.Half(p.Dir.X);
        _events.Half(p.Dir.Y);
        _eventCount++;
    }

    // ---------- Gast ----------

    private void InitGuest()
    {
        _combat.SpawningEnabled = false;
        _combat.Drops.LoadReplica(System.ReadOnlySpan<Core.Combat.Drop>.Empty);
        _seats.Set(PeerOne, PeerTwo);
        InitGuestOnboarding();
        _hud.Flash(Loc.F("NET_CONNECTING", NetSession.Status), 2.0, MessagePriority.System);
    }

    private void GuestTick(float realDt)
    {
        var t = NetSession.Transport;
        if (_guestReconnecting || t == null || t.State == TransportState.Disconnected)
        {
            if (!GuestReconnect(realDt)) return;
            t = NetSession.Transport!;
        }
        _script?.BeforeGuestReceive(_tick);
        if (!GuestReceive(t)) return;
        _meter.Start("gast");

        _tick++;
        _prevPackets[0] = _packets[0];
        var packet = _script?.LocalPacket(_tick)
            ?? LocalInputReader.Read(_devices[0], _zm != null && _seats.DriverPeer == PeerTwo, _rig, GetViewport(), _tick);
        packet.Tick = _tick;
        packet.ViewTick = _replica.ViewTick;
        _packets[0] = packet;
        _sent.Add(packet);
        if (_sent.Count > Protocol.InputRedundancy) _sent.RemoveAt(0);
        for (int i = 0; i < _sent.Count; i++) _sentScratch[i] = _sent[i];
        Protocol.WriteInputs(_writer, System.MemoryExtensions.AsSpan(_sentScratch, 0, _sent.Count));
        t.Send(_writer.Written, reliable: false);
        _meter.Stats.Sent(_writer.Length);
        _sendTimeUsec[_tick] = Time.GetTicksUsec();
        _sendTimeUsec.Remove(_tick - 600);

        bool fresh = _latestSnapshot != null;
        if (fresh) ApplyLatestSnapshot();
        if (!_haveSnapshot) { _script?.Check(_tick); return; }

        _timeScale = _draft.Active ? _draft.CurrentTimeScale : 1f;
        float dt = realDt * _timeScale;
        bool guestDrives = _seats.DriverPeer == PeerTwo && _vehicle.RoofJump.State != RoofJumpState.Jumping;
        ApplyStatsToTuning();
        Vector3 smoothing;
        if (guestDrives)
        {
            // Client-Side Prediction: eigene Eingabe wirkt sofort.
            var controls = _draft.Active ? default : ControlInterpreter.AsDriver(packet);
            _prediction.Record(_tick, controls);
            ApplyCombatToDriving(_combat.Resources.IsReserve);
            _vehicle.PredictStep(controls, dt, _timeScale);
            smoothing = ToGodot(_prediction.StepSmoothing());
        }
        else
        {
            // Host fährt: Lage aus dem Snapshot fortschreiben (Dead Reckoning), Sprünge weich glätten.
            _remoteAge += dt;
            var p = _remoteState.Position;
            var v = _remoteState.Velocity;
            _vehicle.GlobalPosition = new Vector3(p.X + v.X * _remoteAge, p.Y, p.Z + v.Y * _remoteAge);
            smoothing = ToGodot(_prediction.StepSmoothing());
        }

        // Zielpunkt: eigener, wenn der Gast schießt, sonst der des Hosts.
        var gunnerAim = _seats.GunnerPeer == PeerTwo ? packet.AimWorldXZ : _remoteState.Aim;
        var aim = new Vector3(gunnerAim.X, 1f, gunnerAim.Y);
        _vehicle.RefreshVisual(aim, realDt, smoothing);
        _replica.Advance(_combat, realDt);
        _hookSystem.ShowView(_hookView);
        _renderer.Render(_combat, _vehicle.GlobalPosition, realDt);
        _hatch.Show(_combat, realDt);
        ShowPings(realDt);
        _rig.SetGunnerAimWorld(aim);
        _rig.TurboActive = _vehicle.Model.IsTurbo;
        _aimMarker.GlobalPosition = aim with { Y = 0.1f };

        if ((_combat.Resources.IsWrecked || (_zm != null && _director.Finished)) && !_endAnnounced)
        {
            MarkEnd();
            _hud.ShowEnd(_zm != null ? ZombieMasterEnd() + "\n\n" + EndText() : EndText());
            _endAnnounced = true;
        }
        if (_zm != null) UpdateZombieMasterView(default);
        WatchState();
        UpdateHud();
        _meter.Tick(Dt, _pingMs, _correctionAvg, _combat.Enemies.Count, _combat.Projectiles.Count);
        _script?.Check(_tick);
    }

    private readonly PlayerInputPacket[] _sentScratch = new PlayerInputPacket[Protocol.InputRedundancy];

    /// <summary>Nachrichten vom Host. Nur der neueste Snapshot zählt. False = Szene lädt neu.</summary>
    private bool GuestReceive(INetTransport t)
    {
        _inbox.Clear();
        t.Poll(_inbox);
        foreach (var m in _inbox)
        {
            if (m.Length == 0) continue;
            _meter.Stats.Received(m.Length);
            switch ((NetMessage)m[0])
            {
                case NetMessage.Snapshot when m.Length >= Protocol.SnapshotHeadSize:
                    var head = new ByteReader(m);
                    var (hostTick, round) = Protocol.ReadSnapshotHead(ref head);
                    bool take = _order.Accept(hostTick, round, out bool restarted);
                    if (restarted) _meter.Stats.ResetSequence();
                    _meter.Stats.SnapshotReceived(hostTick, m.Length, Protocol.SnapshotEveryTicks);
                    if (take) _latestSnapshot = m;
                    break;
                case NetMessage.Events:
                    ApplyEvents(m);
                    break;
                case NetMessage.Restart:
                    NetSession.ReceiveRestart(m);
                    ReloadRun();
                    return false;
                case NetMessage.Bye:
                    _script?.PeerGone("Host beendet");
                    NetSession.Close(silent: false);
                    ReloadRun();
                    return false;
            }
        }
        return true;
    }

    private void ApplyLatestSnapshot()
    {
        var msg = _latestSnapshot!;
        _latestSnapshot = null;
        var displayedBefore = _vehicle.GlobalPosition;
        var header = SessionSnapshot.Read(msg, out var vs, _parts, _replica, out int extra);
        var er = new ByteReader(System.MemoryExtensions.AsSpan(msg, extra));
        _hookView = er.Remaining > 0 ? HookSystem.View.Read(ref er) : default;
        if (er.Remaining > 0) ReadMasterBlock(ref er);
        _snapshotsReceived++;
        _haveSnapshot = true;
        SyncGuestOnboarding();
        _script?.SnapshotApplied(header.HostTick, vs);
        _remoteState = vs;
        _remoteAge = 0f;
        if (_sendTimeUsec.TryGetValue(header.AckGuestTick, out var sentAt))
            _pingMs = _pingMs * 0.8 + (Time.GetTicksUsec() - sentAt) / 1000.0 * 0.2;

        bool guestDrives = _seats.DriverPeer == PeerTwo && vs.RoofJumpState != (byte)RoofJumpState.Jumping;
        _vehicle.ApplyNetState(vs);
        if (guestDrives)
        {
            // Zurücksetzen auf den Host-Stand nach Gast-Eingabe „ack“, dann alles Neuere nachrechnen.
            int n = _prediction.ReplayTicks(header.AckGuestTick, header.HostRepeats, _tick, _replay);
            float scale = _draft.Active ? _draft.CurrentTimeScale : 1f;
            for (int k = 0; k < n; k++) _vehicle.PredictStep(_replay[k], Dt * scale, scale);
        }
        _prediction.AddCorrection(ToNum(displayedBefore), ToNum(_vehicle.GlobalPosition));
        _correctionAvg = _correctionAvg * 0.9f + _prediction.LastCorrection * 0.1f;
    }

    private static System.Numerics.Vector3 ToNum(Vector3 v) => new(v.X, v.Y, v.Z);
    private static Vector3 ToGodot(System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);

    private void ApplyEvents(byte[] m)
    {
        var r = new ByteReader(m);
        r.Byte();
        int n = r.UShort();
        for (int i = 0; i < n; i++)
        {
            var ev = (NetEvent)r.Byte();
            switch (ev)
            {
                case NetEvent.PropBroken:
                    int id = r.UShort();
                    if (ArenaBuilder.PropById(id) is { IsBroken: false } prop)
                    {
                        prop.SuppressExplosion = true;
                        prop.Break(Vector3.Zero);
                    }
                    break;
                case NetEvent.Explosion:
                    var p = r.Pos();
                    float y = r.Half(), radius = r.Half();
                    SpawnExplosion(new Vector3(p.X, y, p.Y), radius);
                    break;
                case NetEvent.Blast:
                    var bp = r.Pos();
                    float br = r.Half();
                    SpawnBlast(bp, br, (BlastKind)r.Byte());
                    break;
                case NetEvent.SupplyDrop:
                    var sp = r.Pos();
                    var sk = (ZweiAmSteuer.Core.World.DepotKind)r.Byte();
                    GuestSupplyDrop(sp, sk, r.Byte());
                    break;
                case NetEvent.DepotRefill:
                    GuestDepotRefill(r.Byte());
                    break;
                case NetEvent.IceBallLaunch:
                    SpawnIceBallFlight(r.Pos());
                    break;
                case NetEvent.PressLaunch:
                case NetEvent.HayBaleLaunch:
                case NetEvent.BaleLaunch:
                    var pf = r.Pos();
                    float dx = r.Half();
                    var roll = ev switch { NetEvent.HayBaleLaunch => RollKind.HayBale, NetEvent.BaleLaunch => RollKind.Bale, _ => RollKind.Press };
                    SpawnPressBlock(new PressLaunch(pf, new System.Numerics.Vector2(dx, r.Half()), roll));
                    break;
                case NetEvent.BouquetLaunch:
                    SpawnBouquetFlight(r.Pos());
                    break;
                case NetEvent.FamilyPizzaLaunch:
                case NetEvent.FoamLaunch:
                    var lf = r.Pos();
                    float lx = r.Half();
                    var ld = new System.Numerics.Vector2(lx, r.Half());
                    if (ev == NetEvent.FoamLaunch) SpawnFoam(lf, ld);
                    else SpawnFamilyPizza(lf, ld);
                    break;
                case NetEvent.Ping:
                    int pp = r.Byte();
                    var pk = (PingKind)r.Byte();
                    _pings.Apply(pp, pk, r.Pos());
                    break;
                default:
                    return;
            }
        }
    }

    private string NetHudText()
    {
        if (_mode == SessionMode.Local)
            return NetSession.InLobby ? Loc.F("NET_WAITING", NetSession.Status) : "";
        string details = _netDetails ? "\n" + NetStats.ToHud(_meter.Stats.Last) : "";
        if (_mode == SessionMode.Host)
            return Loc.F("HUD_NET_HOST", NetSession.Status) + $"\nEingaben {_remote.Received} · Puffer {_remote.Buffered} · Rewind {_lag.Compensated}" + details;
        return Loc.F("HUD_NET_GUEST", _pingMs.ToString("0"), _correctionAvg.ToString("0.00")) + $"\nSnapshots {_snapshotsReceived}" + details;
    }
}
