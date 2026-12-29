using System.Linq;
using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Controls;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Stats;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Netz-Smoke-Test (Aufgaben 1.13–1.15) mit zwei Prozessen über ENet auf localhost:
/// <c>godot --headless --path game -- --net-smoke-host --host --port=24690</c> und
/// <c>godot --headless --path game -- --net-smoke-guest --join=127.0.0.1 --port=24690</c>, optional mit
/// <c>--net-latency=100</c>. Ablauf: Host fährt, Gast schießt; Gast fragt Tausch an, Host bestätigt; Gast fährt
/// (Vorhersage); erzwungenes Level-up, beide wählen dieselbe Karte (Teamgeist über das Netz).
/// Nach jedem Snapshot vergleicht der Gast seinen Zustand mit dem des Hosts (<see cref="NetCompare"/>).
/// Mit <c>--einstieg=N</c> (nur beim Host wirksam) muss der Gast die Stufe N im Welcome und im Spiel haben (Protokoll 31).
/// Jeder Prozess prüft seine Seite und endet mit 0 (OK) oder 1.
/// </summary>
internal sealed class NetSmoke : RunScript
{
    private const uint End = 560;
    private const uint LobbyTimeoutTicks = 60 * 40;
    private readonly bool _host;
    private static uint s_lobbyTicks;
    private bool _finished;
    private bool _sawGuestDriver, _sawDraft, _teamSpirit;
    private Vector3 _posAtGuestStart;
    private float _guestDriveDistance;
    private int _maxReceived;

    /// <summary><c>--net-drop=T</c>: der Gast kappt bei Tick T die Verbindung und muss zurückfinden (C-15).</summary>
    private readonly uint _dropAt;
    private bool _dropped;

    /// <summary><c>--net-neustart=T</c>: der Gast (mit <c>--net-neustart-host</c> der Host) startet die Runde bei Tick T neu,
    /// danach läuft der ganze Test noch einmal.</summary>
    private readonly uint _restartAt;
    private readonly bool _iRestart;
    private static bool s_restarted;

    /// <summary>Statisch, weil der Gast beim Wiederverbinden die Szene neu lädt.</summary>
    private static NetCompare? s_compare;
    private NetCompare Compare => s_compare ??= new NetCompare(_host, PortArg());

    /// <summary><c>--bewegung</c>: beim Gast die gezeichneten Gegner auf Rutschen und Zittern prüfen, Liste am Ende.</summary>
    private readonly MovementTrace? _movement = OS.GetCmdlineUserArgs().Contains("--bewegung") ? new MovementTrace() : null;

    public override void Prepare() => _movement?.Attach(Main);

    public override void SnapshotSent(uint t, in VehicleNetState v)
    {
        var s = Main.SyncStateForTest(v);
        NetCompare.AddProps(s);
        Compare.Write(t.ToString(), s);
    }

    public override void SnapshotApplied(uint t, in VehicleNetState v)
    {
        Compare.Step(StepName(t));
        var s = Main.SyncStateForTest(v);
        NetCompare.AddProps(s);
        Compare.Compare(t.ToString(), s);
    }

    /// <summary>Abschnitte des Ablaufs nach Host-Tick, für die Ausgabe des Vergleichs.</summary>
    private static string StepName(uint t) => t switch
    {
        < 140 => "Host fährt, Gast schießt",
        < 230 => "Sitztausch",
        < 440 => "Gast fährt, Host schießt",
        < 480 => "Level-up und Kartenwahl",
        _ => "Karte wirkt",
    };

    private NetSmoke(Main main, bool host) : base(main)
    {
        _host = host;
        string? a = OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--net-drop="));
        if (a != null) uint.TryParse(a["--net-drop=".Length..], out _dropAt);
        a = OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--net-neustart="));
        if (a != null) uint.TryParse(a["--net-neustart=".Length..], out _restartAt);
        _iRestart = _host == OS.GetCmdlineUserArgs().Contains("--net-neustart-host");
    }

    public override void BeforeGuestReceive(uint t)
    {
        if (_host || _dropAt == 0 || _dropped || t < _dropAt) return;
        _dropped = true;
        GD.Print($"  [Gast] t={t} kappt die Verbindung (Test Wiederverbinden)");
        NetSession.DropForTest();
    }

    public static NetSmoke? Create(Main main, string[] args)
    {
        if (args.Contains("--net-smoke-host")) return new NetSmoke(main, true);
        if (args.Contains("--net-smoke-guest")) return new NetSmoke(main, false);
        return null;
    }

    /// <summary>Vor dem Handshake (lokaler Modus): Gast verbindet erneut, falls der Host noch nicht lauscht.</summary>
    public override void Lobby()
    {
        if (Main.Mode != SessionMode.Local) return;
        s_lobbyTicks++;
        if (!_host && NetSession.Transport == null && s_lobbyTicks % 60 == 0)
            NetSession.JoinEnet(JoinAddress(), PortArg());
        if (s_lobbyTicks > LobbyTimeoutTicks) Finish("keine Verbindung");
    }

    private static string JoinAddress() =>
        OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--join="))?.Substring("--join=".Length) ?? "127.0.0.1";

    private static int PortArg()
    {
        string? a = OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--port="));
        return a != null && int.TryParse(a["--port=".Length..], out int p) ? p : EnetTransport.DefaultPort;
    }

    public override PlayerInputPacket? LocalPacket(uint t)
    {
        var p = new PlayerInputPacket { Tick = t };
        if (_host)
        {
            if (t < 120) p.Primary = 1f;                            // Host fährt
            if (t is >= 170 and < 174) p.Buttons |= InputButtons.Swap; // bestätigt den Tausch
            if (t >= 230) p.Primary = 1f;                           // jetzt Schütze: feuern
            if (t == 470) p.Buttons |= InputButtons.Drift;          // Karte 1 wählen
        }
        else
        {
            if (t < 120) p.Primary = 1f;                            // Gast schießt
            if (t is >= 140 and < 144) p.Buttons |= InputButtons.Swap; // fragt Tausch an
            if (t is >= 230 and < 430) { p.Primary = 1f; p.StickLeft = new System.Numerics.Vector2(0.3f, 0f); } // Gast fährt
            if (t == 470) p.Buttons |= InputButtons.Drift;          // Karte 1 wählen
        }
        p.AimWorldXZ = new System.Numerics.Vector2(Main.Vehicle.GlobalPosition.X + 8f, Main.Vehicle.GlobalPosition.Z);
        return p;
    }

    public override void Check(uint t)
    {
        if (_finished || Main.Mode == SessionMode.Local) return;
        var m = Main;
        Compare.Watch();
        if (_iRestart && _restartAt > 0 && !s_restarted && t >= _restartAt)
        {
            s_restarted = true;
            GD.Print($"  [{(_host ? "Host" : "Gast")}] t={t} startet die Runde neu");
            m.RestartOnlineForTest();
            return;
        }
        if (m.Seats.DriverPeer == 2)
        {
            if (!_sawGuestDriver) _posAtGuestStart = m.Vehicle.GlobalPosition;
            _sawGuestDriver = true;
            _guestDriveDistance = Mathf.Max(_guestDriveDistance, (m.Vehicle.GlobalPosition - _posAtGuestStart).Length());
        }
        if (m.Draft.Active) _sawDraft = true;
        if (m.Draft.Round > 0 && m.Draft.LastResolution == DraftResolution.TeamSpirit) _teamSpirit = true;
        _maxReceived = System.Math.Max(_maxReceived, _host ? m.Remote.Received : m.SnapshotsReceived);
        if (_host && t == 440) m.Combat.Resources.AddXp(m.Combat.Resources.XpToNext); // Level-up erzwingen
        if (t % 60 == 0)
            GD.Print($"  [{(_host ? "Host" : "Gast")}] t={t} fahrer=P{m.Seats.DriverPeer} pos={m.Vehicle.GlobalPosition.Round()} " +
                     $"empfangen={_maxReceived} kartenwahl={m.Draft.Active} {m.NetHudTextForTest().Replace('\n', ' ')}");
        if (t >= End) Finish("Ende");
    }

    /// <summary><c>--einstieg=N</c> beim Host, sonst gilt im Test alles.</summary>
    private static int ExpectedStage()
    {
        string? a = OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--einstieg="));
        return a != null && int.TryParse(a["--einstieg=".Length..], out int n) ? System.Math.Clamp(n, 1, OnboardingRules.FullStage) : OnboardingRules.FullStage;
    }

    /// <summary>Auswerten und beenden (am Ende oder wenn die Gegenseite schon fertig ist).</summary>
    public override void PeerGone(string why) => Finish(why);

    private void Finish(string why)
    {
        if (_finished) return;
        _finished = true;
        var m = Main;
        bool receivedOk = _maxReceived > (_host ? 250 : 120);
        bool drove = _sawGuestDriver && _guestDriveDistance > 10f;
        bool predictionOk = _host || m.CorrectionAvg < 1.0f;
        bool reconnectOk = _dropAt == 0 || m.Reconnects == 1;
        _movement?.Print(_host ? "Host" : "Gast");
        bool syncOk = Compare.Finish(atLeast: 200);
        int stage = ExpectedStage();
        bool onboardingOk = m.Onboarding.Stage == stage
            && (_host || OnboardingRules.FromByte(NetSession.Onboarding).Stage == stage);
        bool ok = receivedOk && drove && _sawDraft && _teamSpirit && predictionOk && reconnectOk && onboardingOk && syncOk;
        string report = $"[{(_host ? "Host" : "Gast")}] grund={why} empfangen={_maxReceived} gast-faehrt={_sawGuestDriver} " +
                        $"strecke-gast={_guestDriveDistance:0.0} m kartenwahl={_sawDraft} teamgeist={_teamSpirit} " +
                        $"korrektur-schnitt={m.CorrectionAvg:0.000} m rewind={m.LagCompensated} wiederverbunden={m.Reconnects} " +
                        $"einstieg={m.Onboarding.Stage} welcome={(_host ? "-" : OnboardingRules.FromByte(NetSession.Onboarding).Stage.ToString())} erwartet={stage} {(_host ? "" : Compare.Summary)}";
        if (ok) GD.Print($"NET-SMOKE OK {report}");
        else GD.PrintErr($"NET-SMOKE FEHLER {report}");
        NetSession.Close(silent: true);
        m.GetTree().Quit(ok ? 0 : 1);
    }
}
