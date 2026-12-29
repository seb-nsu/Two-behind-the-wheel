using System.Linq;
using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Net;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Zombiemeister online (Protokoll 27, 10.12.2026) mit zwei Prozessen über ENet:
/// <c>--zm-netz-host --zombiemeister --host --port=P</c> und <c>--zm-netz-gast --join=127.0.0.1 --port=P</c>.
/// Runde 1: Host fährt, Gast ist Meister und kauft Trupps; der Gast sieht Zeiger, Budget und Käufe im Snapshot.
/// Der Host setzt den Wagen zum Wrack und startet neu (Seitentausch). Runde 2: Gast fährt (Vorhersage), Host kauft.
/// Jeder Prozess prüft seine Seite und endet mit „NET-ZM OK“ oder „NET-ZM FEHLER“.
/// </summary>
internal sealed class NetZombieMasterSmoke : RunScript
{
    private const uint RoundEnd = 420, RestartAt = 480, LobbyTimeoutTicks = 60 * 40;
    private readonly bool _host;
    private static uint s_lobbyTicks;
    // Über den Neustart (Seitentausch) hinweg: Ergebnis der ersten Runde.
    private static bool s_round1Ok;
    private static string s_round1 = "";
    private bool _finished;
    private int _purchasesSeen;
    private bool _sawMasterBlock;
    private Vector3 _start;
    private float _distance;
    private bool _restartSent;

    /// <summary>Statisch: überlebt den Neustart zwischen den Runden.</summary>
    private static NetCompare? s_compare;
    private NetCompare Compare => s_compare ??= new NetCompare(_host, int.TryParse(Arg("--port="), out int p) ? p : EnetTransport.DefaultPort);

    public override void SnapshotSent(uint t, in VehicleNetState v)
    {
        var s = Main.SyncStateForTest(v);
        NetCompare.AddProps(s);
        Compare.Write($"{Round}.{t}", s);
    }

    public override void SnapshotApplied(uint t, in VehicleNetState v)
    {
        Compare.Step($"Runde {Round}, {(t <= RoundEnd ? "Fahren und Kaufen" : "Endbildschirm")}");
        var s = Main.SyncStateForTest(v);
        NetCompare.AddProps(s);
        Compare.Compare($"{Round}.{t}", s);
    }

    private NetZombieMasterSmoke(Main main, bool host) : base(main) => _host = host;

    public static NetZombieMasterSmoke? Create(Main main, string[] args)
    {
        if (args.Contains("--zm-netz-host")) return new NetZombieMasterSmoke(main, true);
        if (args.Contains("--zm-netz-gast")) return new NetZombieMasterSmoke(main, false);
        return null;
    }

    public override void Lobby()
    {
        if (Main.Mode != SessionMode.Local) return;
        s_lobbyTicks++;
        if (!_host && NetSession.Transport == null && s_lobbyTicks % 60 == 0)
            NetSession.JoinEnet(Arg("--join=") ?? "127.0.0.1", int.TryParse(Arg("--port="), out int p) ? p : EnetTransport.DefaultPort);
        if (s_lobbyTicks > LobbyTimeoutTicks) Finish("keine Verbindung", false);
    }

    private static string? Arg(string prefix) =>
        OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(prefix))?.Substring(prefix.Length);

    private int Round => Main.ZombieMasterRoundForTest;

    /// <summary>Wer fährt, gibt Gas und schießt; wer Meister ist, zeigt mit der Maus 25 m voraus und kauft alle halbe Sekunde.</summary>
    public override PlayerInputPacket? LocalPacket(uint t)
    {
        var v = Main.Vehicle.GlobalPosition;
        bool drives = _host == (Round != 2);
        var p = new PlayerInputPacket { Tick = t };
        if (drives)
        {
            p.Primary = 1f;
            p.StickLeft = new System.Numerics.Vector2(0.25f, 0f);
            p.AimWorldXZ = new System.Numerics.Vector2(v.X + 8f, v.Z);
        }
        else
        {
            p.Buttons = InputButtons.KeyboardMouse;
            p.AimWorldXZ = new System.Numerics.Vector2(v.X, v.Z - 25f);
            if (t > 60 && t % 30 < 3) p.Primary = 1f;
        }
        return p;
    }

    public override void Check(uint t)
    {
        if (_finished || Main.Mode == SessionMode.Local) return;
        var m = Main;
        Compare.Watch();
        m.Combat.GodMode = !m.EndAnnounced && t < RoundEnd; // Runde nicht vorzeitig verlieren
        if (m.Master != null)
        {
            _sawMasterBlock |= !_host && m.Master.Time > 0f;
            _purchasesSeen = System.Math.Max(_purchasesSeen, m.Master.Purchases);
        }
        if (t == 30) _start = m.Vehicle.GlobalPosition;
        if (t > 30) _distance = Mathf.Max(_distance, (m.Vehicle.GlobalPosition - _start).Length());
        if (t % 60 == 0)
            GD.Print($"  [{(_host ? "Host" : "Gast")}] t={t} runde={Round} fahrer=P{m.Seats.DriverPeer} pos={m.Vehicle.GlobalPosition.Round()} " +
                     $"meister={(m.Master != null ? $"budget {m.Master.Budget:0} kaeufe {m.Master.Purchases}" : "fehlt")} {m.NetHudTextForTest().Replace('\n', ' ')}");

        int expectedDriver = Round == 2 ? 2 : 1;
        string state = $"runde={Round} fahrer=P{m.Seats.DriverPeer} meister={m.Master != null} kaeufe={_purchasesSeen} strecke={_distance:0.0} m";
        bool ok = m.Master != null && m.Seats.DriverPeer == expectedDriver && _purchasesSeen > 0 && _distance > 10f && (_host || _sawMasterBlock);
        if (Round != 2)
        {
            if (_host && t == RoundEnd) m.Combat.Resources.TakeDamage(99999f);
            if (t == RoundEnd + 10)
            {
                s_round1Ok = ok && m.EndAnnounced;
                s_round1 = state + $" ende={m.EndAnnounced}";
                GD.Print($"  [{(_host ? "Host" : "Gast")}] Runde 1: {s_round1}");
            }
            if (_host && t >= RestartAt && !_restartSent) { _restartSent = true; m.RestartOnlineForTest(); }
            return;
        }
        if (t >= RoundEnd) Finish("Ende", s_round1Ok && ok, state);
    }

    public override void PeerGone(string why)
    {
        var m = Main;
        bool ok = Round == 2 && m.Master != null && _purchasesSeen > 0 && _distance > 10f;
        Finish(why, s_round1Ok && ok, $"runde={Round} kaeufe={_purchasesSeen} strecke={_distance:0.0} m");
    }

    private void Finish(string why, bool ok, string state = "")
    {
        if (_finished) return;
        _finished = true;
        ok &= Compare.Finish(atLeast: 300);
        if (!_host) state += " " + Compare.Summary;
        string report = $"[{(_host ? "Host" : "Gast")}] grund={why} runde1=({s_round1}) runde2=({state})";
        if (ok) GD.Print($"NET-ZM OK {report}");
        else GD.PrintErr($"NET-ZM FEHLER {report}");
        NetSession.Close(silent: true);
        Main.GetTree().Quit(ok ? 0 : 1);
    }
}
