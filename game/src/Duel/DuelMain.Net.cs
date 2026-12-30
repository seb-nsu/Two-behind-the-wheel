using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Controls;
using ZweiAmSteuer.Core.Duel;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.UI;
using NVec2 = System.Numerics.Vector2;

namespace ZweiAmSteuer.Duel;

/// <summary>
/// Duell online, 1:1 (Protokoll 27) und 2:2 (Protokoll 28, 10.12.2026). Der Host wählt in der Duell-Auswahl „Gegner:
/// online“, Format und beide Wagen und wartet dann auf die Gegenseite (Steam, sonst LAN). Der Gast tritt wie im Koop bei
/// (Steam-Einladung oder „Beitreten“ im Online-Menü). Das Welcome nennt Modus Duell, Wagen A und als Zusatz Wagen B samt
/// Format; beide starten das Duell. Der Host spielt Team Rosa und rechnet alles, der Gast spielt Team Blau: Er schickt
/// die Steuerung seines Wagens jeden Tick (wie im Koop mit den letzten vier Paketen), bekommt 30-mal je Sekunde den
/// Zustand und die Ereignisse verlässlich.
/// <para>2:2 online heißt: An jedem Rechner sitzt ein Koop-Paar, Gerät 1 fährt, Gerät 2 schießt. Der Gast setzt beide
/// Hälften zu einem Paket zusammen, der Host braucht also nichts Neues. Fehlt am Gast das zweite Gerät, schießt dort der
/// Computer, und das Paket bittet um automatischen Sortenwechsel (wie lokal bei Computer-Schützen).</para>
/// </summary>
public partial class DuelMain
{
    private enum NetRole { None, Host, Guest }

    private static bool s_online;
    private NetRole _net;
    private bool _hosting;
    private uint _netTick;
    private SnapshotOrder _order = new();
    private byte[]? _latestState;
    private readonly RemoteInputBuffer _remote = new();
    private readonly ByteWriter _netWriter = new(4096);
    private readonly List<byte[]> _netInbox = new();
    private readonly List<DuelEvent> _netEvents = new();
    private readonly List<DuelEvent> _eventScratch = new();
    private readonly List<PlayerInputPacket> _netSent = new();
    private readonly PlayerInputPacket[] _netScratch = new PlayerInputPacket[Protocol.InputRedundancy];

    /// <summary>Für Tests: Rolle im Netz und empfangene Zustände.</summary>
    internal bool NetHost => _net == NetRole.Host || _wasHost;
    private bool _wasHost;
    private DuelBot? _netBot;
    internal bool NetGuest => _net == NetRole.Guest;
    internal int StatesReceived { get; private set; }
    internal int InputsReceived => _remote.Received;

    /// <summary>Beim Start der Szene: Ist schon eine Verbindung da (Gast aus dem Hauptmenü), gleich ins Duell.</summary>
    private bool NetReady()
    {
        if (NetSession.Mode == SessionMode.Guest && NetSession.GameMode == NetGameMode.Duel) { StartGuestDuel(); return true; }
        return false;
    }

    private void StartOrHost()
    {
        if (s_online && NetSession.Mode == SessionMode.Local) StartHosting();
        else StartDuel();
    }

    /// <summary>Auswahl „online“ und Start: lauschen und warten (Steam, sonst LAN-Port).</summary>
    private void StartHosting()
    {
        NetSession.GameMode = NetGameMode.Duel;
        NetSession.ModeArg = DuelSimulation.NetArg(s_format, s_carB);
        NetSession.Vehicle = s_carA;
        string? error = SteamTransport.Available ? NetSession.HostSteam() : NetSession.HostEnet();
        if (error != null) { Flash(error, 3.0); return; }
        _hosting = true;
        _screen = Screen.Select;
        ShowScreen(Loc.F("NET_WAITING", NetSession.Status) + "\n\n" + Loc.T("DUEL_ONLINE_CANCEL"));
    }

    /// <summary>
    /// Jedes Physik-Bild vor dem Duell-Ablauf. True = dieses Bild ist erledigt (Lobby, Gast). Der Host läuft weiter
    /// durch den normalen Ablauf; seine Eingänge sind dann schon abgeholt.
    /// </summary>
    private bool NetFrame(float dt)
    {
        SteamTransport.RunCallbacks();
        if (NetSession.Mode == SessionMode.Local && NetSession.Transport != null)
        {
            if (_hosting) ShowScreen(Loc.F("NET_WAITING", NetSession.Status) + "\n\n" + Loc.T("DUEL_ONLINE_CANCEL"));
            if (!NetSession.PumpLobby()) return _hosting;
            _hosting = false;
            if (NetSession.Mode == SessionMode.Host) { _net = NetRole.Host; _wasHost = true; StartDuel(); return true; }
            if (NetSession.GameMode == NetGameMode.Duel) { StartGuestDuel(); return true; }
            // Der Host spielt etwas anderes: dorthin wechseln, der Gast startet dort.
            Game.DuelMode = false;
            Game.RaceMode = NetSession.GameMode == NetGameMode.Race;
            Game.Restart(this);
            return true;
        }
        if (_net == NetRole.None) return false;
        var t = NetSession.Transport;
        if (t == null || t.State == TransportState.Disconnected) { NetLost(); return true; }
        _netInbox.Clear();
        t.Poll(_netInbox);
        foreach (var m in _netInbox)
        {
            if (m.Length == 0) continue;
            switch ((NetMessage)m[0])
            {
                case NetMessage.Inputs when _net == NetRole.Host:
                    var r = new ByteReader(m);
                    r.Byte();
                    int n = Protocol.ReadInputs(ref r, _netScratch);
                    for (int i = 0; i < n; i++)
                        if (_netScratch[i].ViewTick <= _netTick + 30) _remote.Add(_netScratch[i]); // Nachzügler der alten Runde
                    break;
                case NetMessage.Snapshot when _net == NetRole.Guest && m.Length >= Protocol.SnapshotHeadSize:
                    var head = new ByteReader(m);
                    var (tick, round) = Protocol.ReadSnapshotHead(ref head);
                    if (_order.Accept(tick, round, out _)) _latestState = m;
                    break;
                case NetMessage.Events when _net == NetRole.Guest:
                    var er = new ByteReader(m);
                    er.Byte();
                    _eventScratch.Clear();
                    DuelSimulation.ReadEvents(ref er, _eventScratch);
                    foreach (var e in _eventScratch) OnDuelEvent(e);
                    break;
                case NetMessage.Restart:
                    NetSession.ReceiveRestart(m);
                    if (_net == NetRole.Host) StartDuel(); else StartGuestDuel();
                    return true;
                case NetMessage.Bye:
                    NetLost();
                    return true;
                case NetMessage.Hello when _net == NetRole.Host:
                    // Gast kam zurück: nochmal begrüßen, er baut die Runde neu auf.
                    Protocol.WriteWelcome(_netWriter, NetSession.Seed, (byte)NetSession.Biome, (byte)s_carA, 0, NetGameMode.Duel,
                        DuelSimulation.NetArg(s_format, s_carB));
                    t.Send(_netWriter.Written, reliable: true);
                    _remote.Reset();
                    break;
            }
        }
        if (_net == NetRole.Guest) { GuestFrame(dt, t); return true; }
        return false;
    }

    /// <summary>Gast: eigene Steuerung schicken, neuesten Zustand übernehmen, anzeigen.</summary>
    private void GuestFrame(float dt, INetTransport t)
    {
        var sim = _sim;
        if (sim == null) return;
        _netTick++;
        var (controls, autoFlavor) = GuestControls(sim);
        var packet = DuelSimulation.Pack(controls, _netTick, autoFlavor);
        packet.ViewTick = _order.Latest;
        _netSent.Add(packet);
        if (_netSent.Count > Protocol.InputRedundancy) _netSent.RemoveAt(0);
        for (int i = 0; i < _netSent.Count; i++) _netScratch[i] = _netSent[i];
        Protocol.WriteInputs(_netWriter, System.MemoryExtensions.AsSpan(_netScratch, 0, _netSent.Count));
        t.Send(_netWriter.Written, reliable: false);

        if (_latestState != null)
        {
            var r = new ByteReader(_latestState);
            Protocol.ReadSnapshotHead(ref r);
            sim.ReadState(ref r);
            _latestState = null;
            StatesReceived++;
            NetTestApplied(sim);
        }
        else sim.ExtrapolateCars(dt);

        if (sim.Phase == DuelPhase.Finished && !_resultShown)
        {
            _resultShown = true;
            ShowResults();
        }
        SyncViews(dt, snap: false);
        UpdateHud(sim, dt);
        if (_netTest) NetTestCheck(sim);
    }

    /// <summary>
    /// Gast: Steuerung für Team Blau. 1:1 macht Gerät 1 alles (Solo). 2:2: Gerät 1 fährt, Gerät 2 schießt; ohne zweites
    /// Gerät schießt der Computer (dann mit automatischem Sortenwechsel). Im Netztest fährt der Computer.
    /// </summary>
    private (DuelControls Controls, bool AutoFlavor) GuestControls(DuelSimulation sim)
    {
        var car = sim.Cars[1];
        if (_netTest) return ((_netBot ??= new DuelBot(77)).Decide(sim, 1, Dt), true);
        var first = _devices.Count > 0 ? _devices[0] : InputDevice.KeyboardMouse;
        if (s_format == DuelFormat.OneVsOne) return (ReadGunner(first, car, true) with { Drive = ReadDriver(first, true) }, true);
        var drive = ReadDriver(first, false);
        if (_devices.Count > 1) return (ReadGunner(_devices[1], car, false) with { Drive = drive }, false);
        _netBot ??= new DuelBot(77) { Drives = false };
        return (_netBot.Decide(sim, 1, Dt) with { Drive = drive }, true);
    }

    /// <summary>Host: Steuerung des Gasts für Team Blau (eine je Simulationsschritt), samt Wunsch nach Sortenautomatik.</summary>
    private DuelControls RemoteControls(DuelCar car)
    {
        var packet = _remote.Next();
        car.AutoFlavor = s_format == DuelFormat.OneVsOne || DuelSimulation.WantsAutoFlavor(packet);
        return DuelSimulation.Unpack(packet);
    }

    /// <summary>Host nach den Simulationsschritten: Ereignisse verlässlich, jedes zweite Bild den Zustand.</summary>
    private void HostSend()
    {
        var t = NetSession.Transport;
        if (t == null || _sim == null) return;
        if (_netEvents.Count > 0)
        {
            _netWriter.Clear();
            _netWriter.Byte((byte)NetMessage.Events);
            DuelSimulation.WriteEvents(_netWriter, _netEvents);
            t.Send(_netWriter.Written, reliable: true);
            _netEvents.Clear();
        }
        if (_netTick % Protocol.SnapshotEveryTicks != 0) return;
        Protocol.WriteSnapshotHead(_netWriter, _netTick, NetSession.Round);
        _sim.WriteState(_netWriter);
        NetTestSent(_sim);
        t.Send(_netWriter.Written, reliable: false);
    }

    /// <summary>Gast: Kopie des Duells mit den Wagen aus dem Welcome; sie rechnet nicht selbst.</summary>
    private void StartGuestDuel()
    {
        (s_format, s_carB) = DuelSimulation.ParseNetArg(NetSession.ModeArg);
        s_carA = NetSession.Vehicle;
        _net = NetRole.Guest;
        _netBot = null;
        _netSent.Clear();
        _latestState = null;
        _order = new SnapshotOrder(NetSession.FirstRound);
        _netTick = 0;
        StartDuel();
    }

    /// <summary>„Nochmal“ online: beide Seiten starten neu, die Gegenseite per Restart-Nachricht.</summary>
    private void NetRematch()
    {
        if (NetSession.Transport is { } t) NetSession.SendRestart(t, _order);
        if (_net == NetRole.Host) StartDuel(); else StartGuestDuel();
    }

    /// <summary>Verbindung absichtlich beenden (Auswahl, Hauptmenü) oder Warten abbrechen.</summary>
    private void NetLeave()
    {
        _hosting = false;
        _net = NetRole.None;
        if (NetSession.Transport != null) NetSession.Close(silent: true);
        NetSession.GameMode = NetGameMode.Coop;
    }

    /// <summary>Gegenseite weg: zurück in die Auswahl, lokal weiter.</summary>
    private void NetLost()
    {
        if (_netTest) { NetTestCheck(_sim, gone: true); return; }
        NetLeave();
        ShowSelect();
        Flash(Loc.T("NET_LOST"), 3.0);
    }

    // ---------- Netztest (--duell-netz-host / --duell-netz-gast) ----------

    private bool _netTest;
    private bool _netTestDone;
    private NVec2 _netStartB;
    private float _netMovedB;
    private const uint NetTestTicks = 60 * 20;
    private DuelFormat _netTestFormat;

#if TESTSKRIPTE
    /// <summary>Vergleich Host gegen Gast nach jedem Snapshot, nur im Netztest.</summary>
    private Testing.NetCompare? _compare;

    private void NetTestSent(DuelSimulation sim)
    {
        if (_netTest) _compare?.Write(_netTick.ToString(), Core.Net.SyncState.Of(sim));
    }

    private void NetTestApplied(DuelSimulation sim)
    {
        if (!_netTest || _compare == null) return;
        _compare.Step(sim.Phase.ToString());
        _compare.Compare(_order.Latest.ToString(), Core.Net.SyncState.Of(sim));
    }

    private void NetTestWatch() => _compare?.Watch();
    private bool NetTestSame() => _compare == null || _compare.Finish(atLeast: 250);
    private string NetTestSummary() => NetHost || _compare == null ? "" : " " + _compare.Summary;
#else
    private void NetTestSent(DuelSimulation sim) { }
    private void NetTestApplied(DuelSimulation sim) { }
    private void NetTestWatch() { }
    private bool NetTestSame() => true;
    private string NetTestSummary() => "";
#endif

    /// <summary>
    /// Zwei Prozesse über ENet: Host wählt online und lauscht, der Gast verbindet. Beide Wagen fährt ein Bot. Mit
    /// <c>--zwei-gegen-zwei</c> läuft 2:2: Der Host wählt es, der Gast erwartet es und muss es aus dem Welcome übernehmen.
    /// </summary>
    private void StartNetTest(string[] args)
    {
        string? portArg = System.Linq.Enumerable.FirstOrDefault(args, a => a.StartsWith("--port="));
        int port = portArg != null && int.TryParse(portArg["--port=".Length..], out int p) ? p : EnetTransport.DefaultPort;
        string? lat = System.Linq.Enumerable.FirstOrDefault(args, a => a.StartsWith("--net-latency="));
        if (lat != null && double.TryParse(lat["--net-latency=".Length..], out double ms)) NetSession.SimulatedLatencyMs = ms;
#if TESTSKRIPTE
        _compare = new Testing.NetCompare(System.Linq.Enumerable.Contains(args, "--duell-netz-host"), port);
#endif
        _netTestFormat = System.Linq.Enumerable.Contains(args, "--zwei-gegen-zwei") ? DuelFormat.TwoVsTwo : DuelFormat.OneVsOne;
        if (System.Linq.Enumerable.Contains(args, "--duell-netz-host"))
        {
            s_online = true;
            s_carA = VehicleKind.FireEngine;
            s_carB = VehicleKind.LawnTractor;
            s_format = _netTestFormat;
            // Reihenfolge wie in StartHosting: erst der Modus, dann lauschen.
            NetSession.GameMode = NetGameMode.Duel;
            NetSession.ModeArg = DuelSimulation.NetArg(s_format, s_carB);
            NetSession.Vehicle = s_carA;
            string? error = NetSession.HostEnet(port);
            if (error != null) { GD.PrintErr("DUELL-NETZ FEHLER [Host] " + error); GetTree().Quit(1); return; }
            _hosting = true;
        }
        else
        {
            string join = System.Linq.Enumerable.FirstOrDefault(args, a => a.StartsWith("--join="))?.Substring("--join=".Length) ?? "127.0.0.1";
            NetSession.JoinEnet(join, port);
        }
        GetTree().CreateTimer(40.0).Timeout += () => { if (!_netTestDone && _net == NetRole.None) NetTestFinish(false, "keine Verbindung"); };
    }

    private void NetTestCheck(DuelSimulation? sim, bool gone = false)
    {
        if (!_netTest || _netTestDone || sim == null) return;
        NetTestWatch();
        var b = sim.Cars[1].Position;
        if (_netTick == 30) _netStartB = b;
        if (_netTick > 30) _netMovedB = Mathf.Max(_netMovedB, (b - _netStartB).Length());
        if (_netTick % 120 == 0)
            GD.Print($"  [{(NetHost ? "Host" : "Gast")}] t={_netTick} phase={sim.Phase} punkte={sim.Cars[0].Score}:{sim.Cars[1].Score} " +
                     $"blau={b.X:0},{b.Y:0} eingaben={InputsReceived} zustaende={StatesReceived} go={_eventCounts.GetValueOrDefault(DuelEventKind.Go)}");
        if (!gone && _netTick < NetTestTicks) return;
        // Gast-Bot schießt selbst, also muss der Host für Team Blau die Sortenautomatik eingeschaltet haben.
        bool flavorOk = !NetHost || sim.Cars[1].AutoFlavor;
        bool ok = sim.Phase == DuelPhase.Running && _netMovedB > 10f && sim.Format == _netTestFormat && s_format == _netTestFormat && sim.Cars[1].Kind == VehicleKind.LawnTractor
                  && _eventCounts.GetValueOrDefault(DuelEventKind.Go) == 1 && flavorOk
                  && (NetHost ? InputsReceived > 600 : StatesReceived > 250);
        NetTestFinish(ok, $"{(gone ? "Gegenseite weg" : "Ende")} t={_netTick} format={s_format} blau-faehrt={_netMovedB:0.0} m wagen={sim.Cars[0].Kind}/{sim.Cars[1].Kind} " +
                          $"eingaben={InputsReceived} zustaende={StatesReceived} go={_eventCounts.GetValueOrDefault(DuelEventKind.Go)} punkte={sim.Cars[0].Score}:{sim.Cars[1].Score}");
    }

    private void NetTestFinish(bool ok, string report)
    {
        string side = NetHost ? "Host" : "Gast";
        _netTestDone = true;
        ok &= NetTestSame();
        report += NetTestSummary();
        if (ok) GD.Print($"DUELL-NETZ OK [{side}] {report}");
        else GD.PrintErr($"DUELL-NETZ FEHLER [{side}] {report}");
        NetSession.Close(silent: true);
        GetTree().Quit(ok ? 0 : 1);
    }
}
