using System.Collections.Generic;
using System.Linq;
using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Race;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Race;

/// <summary>
/// Rennen online (Protokoll 36, 30.12.2026). Der Host wählt „online“ mit einem oder zwei Wagen und wartet (Steam, sonst
/// LAN); der Gast tritt wie im Koop bei. Das Welcome nennt Modus Rennen, den Wagen des Hosts und als Zusatz
/// <see cref="RaceNetSetup"/>. Der Host rechnet das ganze Rennen. In zwei Wagen fährt der Host Wagen 1, der Gast Wagen 2;
/// in einem Wagen fährt der Host und der Gast schießt und wirft.
/// <para>Der Gast rechnet seinen eigenen Wagen voraus, sonst käme jede Lenkbewegung erst nach einem Umlauf an: Jeder
/// Zustand vom Host nennt die letzte verbrauchte Eingabe, alle späteren rechnet der Gast neu darauf. Den Sprung gegen
/// das bisherige Bild gleicht ein kurz ausklingender Versatz aus.</para>
/// </summary>
public partial class RaceMain
{
    private enum NetRole { None, Host, Guest }

    private NetRole _net;
    private bool _wasHost;
    private bool _hosting;
    private uint _netTick;
    private SnapshotOrder _order = new();
    private byte[]? _latestState;
    private readonly RemoteInputBuffer _remote = new();
    private RaceControls _remoteControls;
    private readonly ByteWriter _netWriter = new(4096);
    private readonly List<byte[]> _netInbox = new();
    private readonly List<RaceEvent> _netEvents = new();
    private readonly List<RaceEvent> _eventScratch = new();
    private readonly List<PlayerInputPacket> _netSent = new();
    private readonly PlayerInputPacket[] _netScratch = new PlayerInputPacket[Protocol.InputRedundancy];
    /// <summary>Gast: eigene Eingaben, die der Host noch nicht bestätigt hat.</summary>
    private readonly List<(uint Tick, RaceControls Controls)> _pending = new();
    private VehicleKind? _vehicleBefore;

    /// <summary>Beim Start der Szene: Ist schon eine Verbindung da (Gast aus dem Hauptmenü), gleich ins Rennen.</summary>
    private bool NetReady()
    {
        if (NetSession.Mode == SessionMode.Guest && NetSession.GameMode == NetGameMode.Race) { StartGuestRace(); return true; }
        return false;
    }

    private RaceNetSetup Setup(RaceTrackId track) => new(track, s_carB, s_cup, s_party == RaceParty.OnlineShared);

    private void PutSetup(RaceTrackId track)
    {
        _vehicleBefore ??= NetSession.Vehicle;
        NetSession.GameMode = NetGameMode.Race;
        NetSession.ModeArg = Setup(track).ToByte();
        NetSession.Vehicle = RaceVehicles.KindOf(s_carA);
    }

    /// <summary>Auswahl „online“ und Start: lauschen und warten (Steam, sonst LAN-Port).</summary>
    private void StartHosting()
    {
        PutSetup(s_track);
        string? error = SteamTransport.Available ? NetSession.HostSteam() : NetSession.HostEnet();
        if (error != null) { _select.Notice(error); return; }
        _hosting = true;
        ShowWaiting();
    }

    private void ShowWaiting() => _select.Notice(Loc.F("NET_WAITING", NetSession.Status) + "\n" + Loc.T("RACE_ONLINE_CANCEL"));

    /// <summary>
    /// Jedes Physik-Bild vor dem Rennablauf. True = dieses Bild ist erledigt (Lobby, Gast). Der Host läuft danach durch
    /// den normalen Ablauf; seine Eingänge sind dann schon abgeholt.
    /// </summary>
    private bool NetFrame(float dt)
    {
        SteamTransport.RunCallbacks();
        if (NetSession.Mode == SessionMode.Local && NetSession.Transport != null)
        {
            if (_hosting) ShowWaiting();
            if (!NetSession.PumpLobby()) return _hosting;
            _hosting = false;
            if (NetSession.Mode == SessionMode.Host)
            {
                _net = NetRole.Host;
                _wasHost = true;
                _cup = null;
                StartRace();
                return true;
            }
            if (NetSession.GameMode == NetGameMode.Race) { StartGuestRace(); return true; }
            // Der Host spielt etwas anderes: dorthin wechseln, der Gast startet dort.
            Game.RaceMode = false;
            Game.DuelMode = NetSession.GameMode == NetGameMode.Duel;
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
                        if (_netScratch[i].ViewTick <= _netTick + 30) _remote.Add(_netScratch[i]); // Nachzügler des alten Rennens
                    break;
                case NetMessage.Snapshot when _net == NetRole.Guest && m.Length > Protocol.SnapshotHeadSize:
                    var head = new ByteReader(m);
                    var (tick, round) = Protocol.ReadSnapshotHead(ref head);
                    if (_order.Accept(tick, round, out _)) _latestState = m;
                    break;
                case NetMessage.Events when _net == NetRole.Guest:
                    var er = new ByteReader(m);
                    er.Byte();
                    _eventScratch.Clear();
                    RaceSimulation.ReadEvents(ref er, _eventScratch);
                    foreach (var e in _eventScratch) OnRaceEvent(e);
                    break;
                case NetMessage.Restart:
                    NetSession.ReceiveRestart(m);
                    if (_net == NetRole.Host) StartRace(); else StartGuestRace(again: true);
                    return true;
                case NetMessage.Bye:
                    NetLost();
                    return true;
                case NetMessage.Hello when _net == NetRole.Host && _sim != null:
                    // Gast kam zurück: nochmal begrüßen, mit der Strecke, die gerade läuft.
                    Protocol.WriteWelcome(_netWriter, NetSession.Seed, (byte)NetSession.Biome, (byte)NetSession.Vehicle, 0, NetGameMode.Race, Setup(_sim.Track.Id).ToByte());
                    t.Send(_netWriter.Written, reliable: true);
                    _remote.Reset();
                    break;
            }
        }
        if (_net == NetRole.Guest) { GuestFrame(dt, t); return true; }
        return false;
    }

    // ---------- Gast ----------

    /// <summary>Der Wagen, den der Gast vorausrechnet; −1, solange er am Turm sitzt oder im Ziel ist.</summary>
    private int Predicted => Shared || _sim!.Racers[1].Finished ? -1 : 1;

    /// <summary>Gast: eigene Steuerung schicken, neuesten Zustand übernehmen, eigenen Wagen vorausrechnen, anzeigen.</summary>
    private void GuestFrame(float dt, INetTransport t)
    {
        var sim = _sim;
        if (sim == null) return;
        _netTick++;
        int car = _views[0].Car;
        var c = GuestControls(sim, car);
        _controls[car] = c;
        var packet = RaceSimulation.Pack(c, _netTick);
        packet.ViewTick = _order.Latest;
        _netSent.Add(packet);
        if (_netSent.Count > Protocol.InputRedundancy) _netSent.RemoveAt(0);
        for (int i = 0; i < _netSent.Count; i++) _netScratch[i] = _netSent[i];
        Protocol.WriteInputs(_netWriter, System.MemoryExtensions.AsSpan(_netScratch, 0, _netSent.Count));
        t.Send(_netWriter.Written, reliable: false);

        // Dieselbe gepackte Steuerung wie der Host, sonst läuft die Vorhersage durch das Runden auseinander.
        _pending.Add((_netTick, RaceSimulation.Unpack(packet)));
        if (_pending.Count > 120) _pending.RemoveAt(0);

        for (int i = 0; i < _offsets.Length; i++) _offsets[i] *= Mathf.Exp(-9f * dt);
        // Immer erst selbst einen Schritt weiter: Der Zustand vom Host wird mit demselben Augenblick verglichen. Sonst
        // zählte ein Bild Fahrt (40 cm bei Vollgas) jedes Mal als Fehler und der Wagen ruckelte hinterher.
        if (Predicted >= 0) sim.PredictOwn(Predicted, _pending[^1].Controls, dt);
        sim.Extrapolate(Predicted, dt);
        if (_latestState != null)
        {
            var r = new ByteReader(_latestState);
            Protocol.ReadSnapshotHead(ref r);
            _latestState = null;
            uint ack = r.UInt();
            var track = (RaceTrackId)r.Byte();
            if (track != sim.Track.Id)
            {
                // Der Host ist im Großen Preis schon eine Strecke weiter (oder wir kamen mittendrin zurück).
                uint tick = _netTick;
                StartRace(track);
                _netTick = tick; // der Host zählt unsere Eingaben weiter
                return;
            }
            ApplyState(sim, ref r, ack);
        }

        if (sim.Phase == RacePhase.Finished) FinishSoon(sim);
        AimTurrets(sim);
        SyncViews(dt, snap: false);
        foreach (var v in _views) v.Hud.Update(sim, sim.Racers[v.Car], dt);
        if (_netTest) NetTestCheck(sim);
    }

    private readonly Vector3[] _shown = new Vector3[Cars];

    private void ApplyState(RaceSimulation sim, ref ByteReader r, uint ack)
    {
        static Vector3 Place(Racer c) => new(c.Position.X, c.Height, c.Position.Y);
        for (int i = 0; i < Cars; i++) _shown[i] = Place(sim.Racers[i]) + _offsets[i];
        if (r.Byte() != 0) _cup?.ReadState(ref r);
        sim.ReadState(ref r);
        StatesReceived++;
        NetTestApplied(sim);
        _pending.RemoveAll(p => p.Tick <= ack);
        if (Predicted is >= 0 and var own)
            foreach (var (_, c) in _pending) sim.PredictOwn(own, c, Dt);
        for (int i = 0; i < Cars; i++)
        {
            var before = _offsets[i];
            var off = _shown[i] - Place(sim.Racers[i]);
            // Weite Sprünge (herausgefischt, erster Zustand) nicht verschleifen.
            _offsets[i] = off.Length() > 6f ? Vector3.Zero : off;
            if (i == Predicted && off.Length() <= 6f)
            {
                // Gemessen wird der frische Fehler, ohne den Rest des ausklingenden Versatzes.
                float fresh = (off - before).Length();
                _worstCorrection = Mathf.Max(_worstCorrection, fresh);
                _sumCorrection += fresh;
                _corrections++;
            }
        }
    }

    private RaceControls GuestControls(RaceSimulation sim, int car)
    {
        var me = sim.Racers[car];
        if (Autopilot) return _bots[car].Decide(sim, car, Dt);
        if (_screen != Screen.Race || _paused) return default;
        var view = _views[0];
        var gun = ReadGunner(view.Gunner!.Value, view, me);
        if (view.Driver is not { } d) return gun;
        var drive = ReadDriver(d, view.Alone);
        return gun with { Drive = drive, Perk = drive.Horn };
    }

    /// <summary>Gast: Kopie des Rennens mit den Wagen aus dem Welcome; sie rechnet nur den eigenen Wagen voraus.</summary>
    /// <param name="again">Nächstes Rennen derselben Verbindung (Großer Preis läuft weiter).</param>
    private void StartGuestRace(bool again = false)
    {
        _net = NetRole.Guest;
        if (!again)
        {
            var setup = RaceNetSetup.Parse(NetSession.ModeArg);
            s_carA = RaceVehicles.IdOf(NetSession.Vehicle);
            s_carB = setup.GuestCar;
            s_track = setup.Track;
            s_cup = setup.Cup;
            s_party = setup.SameCar ? RaceParty.OnlineShared : RaceParty.OnlineTwoCars;
            _cup = null;
        }
        _order = new SnapshotOrder(NetSession.FirstRound);
        StartRace();
    }

    // ---------- Host ----------

    /// <summary>Host: Steuerung des Gasts, eine je Simulationsschritt.</summary>
    private void TakeRemoteControls()
    {
        if (_net == NetRole.Host) _remoteControls = RaceSimulation.Unpack(_remote.Next());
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
            RaceSimulation.WriteEvents(_netWriter, _netEvents);
            t.Send(_netWriter.Written, reliable: true);
            _netEvents.Clear();
        }
        if (_netTick % Protocol.SnapshotEveryTicks != 0) return;
        Protocol.WriteSnapshotHead(_netWriter, _netTick, NetSession.Round);
        _netWriter.UInt(_remote.LastConsumedTick);
        _netWriter.Byte((byte)_sim.Track.Id);
        _netWriter.Byte(_cup != null ? (byte)1 : (byte)0);
        _cup?.WriteState(_netWriter);
        _sim.WriteState(_netWriter);
        NetTestSent(_sim);
        t.Send(_netWriter.Written, reliable: false);
    }

    // ---------- Start, Nochmal, Ende ----------

    /// <summary>Aus <see cref="StartRace"/>: Zähler und Puffer für das neue Rennen.</summary>
    private void NetRaceStarted()
    {
        _netTick = 0;
        _remote.Reset();
        _remoteControls = default;
        _netEvents.Clear();
        _netSent.Clear();
        _pending.Clear();
        _latestState = null;
    }

    /// <summary>„Nochmal“ oder nächstes Rennen online: beide Seiten starten neu, die Gegenseite per Restart-Nachricht.</summary>
    private void NetRematch()
    {
        if (NetSession.Transport is { } t) NetSession.SendRestart(t, _order);
        if (_net == NetRole.Host) StartRace(); else StartGuestRace(again: true);
    }

    /// <summary>Verbindung absichtlich beenden (Auswahl, Hauptmenü) oder Warten abbrechen.</summary>
    private void NetLeave()
    {
        if (!_hosting && _net == NetRole.None) return;
        _hosting = false;
        _net = NetRole.None;
        if (NetSession.Transport != null) NetSession.Close(silent: true);
        NetSession.GameMode = NetGameMode.Coop;
        if (_vehicleBefore is { } v) NetSession.Vehicle = v;
        _vehicleBefore = null;
    }

    /// <summary>Gegenseite weg: zurück in die Auswahl, lokal weiter.</summary>
    private void NetLost()
    {
        if (_netTest) { NetTestCheck(_sim, gone: true); return; }
        NetLeave();
        s_party = _devices.Count > 1 && Choice.TwoCars ? RaceParty.TwoCars : RaceParty.Solo;
        ShowSelect();
        _select.Notice(Loc.T("NET_LOST"));
    }

    // ---------- Netztest (--renn-netz-host / --renn-netz-gast, dazu --ein-wagen) ----------

    private bool _netTest;
    private bool _netTestDone;
    private bool _netTestShared;
    private float _worstCorrection;
    private float _sumCorrection;
    private int _corrections;
    /// <summary>Mittlerer Fehler der Vorhersage je Zustand. Der größte Einzelfehler ist unvermeidbar: Ein Treffer bei vollem Tempo kommt erst nach einem Umlauf an.</summary>
    private float MeanCorrection => _corrections > 0 ? _sumCorrection / _corrections : 0f;
    private float _netProgress;
    private const uint NetTestTicks = 60 * 25;

    internal bool NetHost => _net == NetRole.Host || _wasHost;
    internal int StatesReceived { get; private set; }

#if TESTSKRIPTE
    /// <summary>Vergleich Host gegen Gast nach jedem Snapshot, nur im Netztest.</summary>
    private Testing.NetCompare? _compare;

    private void NetTestSent(RaceSimulation sim)
    {
        if (_netTest) _compare?.Write(NetSession.Round + "/" + _netTick, SyncState.Of(sim));
    }

    private void NetTestApplied(RaceSimulation sim)
    {
        if (!_netTest || _compare == null) return;
        _compare.Step(sim.Phase.ToString());
        _compare.Compare(_order.Round + "/" + _order.Latest, SyncState.Of(sim));
    }

    private void NetTestWatch() => _compare?.Watch();
    private bool NetTestSame() => _compare == null || _compare.Finish(atLeast: 250);
    private string NetTestSummary() => NetHost || _compare == null ? "" : " " + _compare.Summary;
#else
    private void NetTestSent(RaceSimulation sim) { }
    private void NetTestApplied(RaceSimulation sim) { }
    private void NetTestWatch() { }
    private bool NetTestSame() => true;
    private string NetTestSummary() => "";
#endif

    /// <summary>Zwei Prozesse über ENet, Bots an beiden Steuern. Der Host startet nach 6 s einmal neu (nächstes Rennen im Großen Preis geht denselben Weg).</summary>
    private void StartNetTest(string[] args)
    {
        string? portArg = args.FirstOrDefault(a => a.StartsWith("--port="));
        int port = portArg != null && int.TryParse(portArg["--port=".Length..], out int p) ? p : EnetTransport.DefaultPort;
        string? lat = args.FirstOrDefault(a => a.StartsWith("--net-latency="));
        if (lat != null && double.TryParse(lat["--net-latency=".Length..], out double ms)) NetSession.SimulatedLatencyMs = ms;
        _netTestShared = args.Contains("--ein-wagen");
        bool host = args.Contains("--renn-netz-host");
#if TESTSKRIPTE
        _compare = new Testing.NetCompare(host, port);
#endif
        if (host)
        {
            s_track = RaceTrackId.Harbour;
            s_carA = RaceVehicleId.FireEngine;
            s_carB = RaceVehicleId.Mower;
            s_cup = true;
            s_party = _netTestShared ? RaceParty.OnlineShared : RaceParty.OnlineTwoCars;
            PutSetup(s_track);
            string? error = NetSession.HostEnet(port);
            if (error != null) { GD.PrintErr("RENN-NETZ FEHLER [Host] " + error); GetTree().Quit(1); return; }
            _hosting = true;
        }
        else NetSession.JoinEnet(args.FirstOrDefault(a => a.StartsWith("--join="))?.Substring("--join=".Length) ?? "127.0.0.1", port);
        GetTree().CreateTimer(40.0).Timeout += () => { if (!_netTestDone && _net == NetRole.None) NetTestFinish(false, "keine Verbindung"); };
    }

    private bool _netTestRestarted;

    private void NetTestCheck(RaceSimulation? sim, bool gone = false)
    {
        if (!_netTest || _netTestDone || sim == null) return;
        NetTestWatch();
        if (_net == NetRole.Host && !_netTestRestarted && _netTick == 360)
        {
            // Erstes Rennen gilt als gefahren: Punkte buchen und zur nächsten Strecke, wie „weiter“ im Großen Preis.
            _netTestRestarted = true;
            _cup!.Add(sim.Order.Select(r => r.Index).ToArray());
            for (int i = 0; i < 4; i++) { _netTick++; HostSend(); }
            NetRematch();
            return;
        }
        var guest = sim.Racers[_netTestShared ? 0 : 1];
        if (sim.Phase == RacePhase.Running) _netProgress = Mathf.Max(_netProgress, guest.Progress);
        if (_netTick % 240 == 0)
            GD.Print($"  [{(NetHost ? "Host" : "Gast")}] t={_netTick} {sim.Track.Id} phase={sim.Phase} weg={guest.Progress:0} schuesse={_testShots} eingaben={_remote.Received} zustaende={StatesReceived} korrektur={_worstCorrection:0.00}");
        if (!gone && _netTick < NetTestTicks) return;
        bool setup = s_cup && Shared == _netTestShared && _cup is { Done: 1 } && sim.Track.Id == _cup.Current && sim.Racers[0].Spec.Id == RaceVehicleId.FireEngine
                     && (_netTestShared || sim.Racers[1].Spec.Id == RaceVehicleId.Mower);
        bool ok = setup && sim.Phase == RacePhase.Running && _netProgress > 150f && (!_netTestShared || _testShots > 10)
                  && (NetHost ? _remote.Received > 1200 : StatesReceived > 600 && MeanCorrection < 0.2f);
        NetTestFinish(ok, $"{(gone ? "Gegenseite weg" : "Ende")} t={_netTick} strecke={sim.Track.Id} rennen={_cup?.Done + 1} besetzung={_party} weg={_netProgress:0} m " +
                          $"schuesse={_testShots} eingaben={_remote.Received} zustaende={StatesReceived} korrektur-mittel={MeanCorrection:0.000} m korrektur-max={_worstCorrection:0.00} m");
    }

    private void NetTestFinish(bool ok, string report)
    {
        string side = NetHost ? "Host" : "Gast";
        _netTestDone = true;
        ok &= NetTestSame();
        report += NetTestSummary();
        if (ok) GD.Print($"RENN-NETZ OK [{side}] {report}");
        else GD.PrintErr($"RENN-NETZ FEHLER [{side}] {report}");
        NetSession.Close(silent: true);
        GetTree().Quit(ok ? 0 : 1);
    }
}
