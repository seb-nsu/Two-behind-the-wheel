using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.CameraRig;
using ZweiAmSteuer.Core.Clips;
using ZweiAmSteuer.Core.Input;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Fotomodus-Test (Plan 3.23, 10.12.2026): <c>--foto-test</c>. P schaltet ein, das Spiel steht, die eigene Kamera ist
/// aktiv und das HUD aus. Die freie Kamera fliegt, jede Kamerafahrt bewegt die Kamera und schaut auf den Wagen, T lässt
/// das Spiel weiterlaufen, Z bremst die Zeit, P schaltet aus und stellt Spielkamera, HUD und Zeit wieder her.
/// </summary>
internal sealed class FotoScript : RunScript
{
    private const uint Start = 20, FrozenUntil = 80, MovesFrom = 90, FramesPerMove = 20, Limit = 600;
    private float _timeAtEnter;
    private bool _enterOk, _frozenOk, _freeOk, _liveOk, _slowOk, _exitOk, _keyOk;
    private readonly bool[] _moveOk = new bool[CameraMoves.All.Length];
    private Vector3 _moveStart;
    private int _move = -1;
    private float _liveTime;

    public FotoScript(Main main) : base(main) { }

    public override bool Fill(uint t, PlayerInputPacket[] packets)
    {
        // Wagen fährt im Kreis, damit Verfolger und Vorbeiflug etwas zu tun haben.
        var p = new PlayerInputPacket { Tick = t, StickLeft = new System.Numerics.Vector2(0.4f, 0f), Primary = 0.8f };
        packets[0] = p;
        packets[1] = p;
        return true;
    }

    private void PressKey(Key k, Node target)
    {
        var e = new InputEventKey { PhysicalKeycode = k, Pressed = true };
        if (target is Main m) m._UnhandledInput(e);
        else target._UnhandledInput(e);
    }

    public override void Frame()
    {
        // Frame läuft jedes Physik-Bild, auch wenn die Simulation im Fotomodus steht (Check dann nicht).
        var m = Main;
        var photo = m.Photo;
        uint t = (uint)Engine.GetPhysicsFrames();
        if (t == Start)
        {
            m.Combat.GodMode = true;
            PressKey(Key.P, m);
            _timeAtEnter = m.Director.Time;
            _enterOk = photo.Active && photo.Camera.Current && !m.Hud.Visible && !photo.Live;
        }
        if (t == FrozenUntil)
        {
            _frozenOk = photo.Active && m.Director.Time == _timeAtEnter;
            // Freie Kamera: eine Sekunde geradeaus fliegen = 14 m.
            var before = photo.Camera.GlobalPosition;
            photo.FlyFree(new System.Numerics.Vector2(0f, 1f), 0f, System.Numerics.Vector2.Zero, false, 1f);
            _freeOk = Mathf.Abs(before.DistanceTo(photo.Camera.GlobalPosition) - FreeCamera.Speed) < 0.5f;
        }
        if (t >= MovesFrom && _move < CameraMoves.All.Length)
        {
            uint step = (t - MovesFrom) % FramesPerMove;
            if (step == 0)
            {
                _move++;
                if (_move < CameraMoves.All.Length)
                {
                    // Taste 1–6 wählt die Fahrt.
                    PressKey(Key.Key1 + _move, photo);
                    _moveStart = photo.Camera.GlobalPosition;
                }
            }
            else if (step == FramesPerMove - 1 && _move < CameraMoves.All.Length)
            {
                var cam = photo.Camera;
                var toCar = (m.Vehicle.GlobalPosition - cam.GlobalPosition).Normalized();
                bool looks = -cam.GlobalTransform.Basis.Z.Dot(toCar) > 0.8f;
                bool moved = cam.GlobalPosition.DistanceTo(_moveStart) > 0.01f;
                var move = CameraMoves.All[_move];
                // Frei bleibt stehen und muss nicht auf den Wagen schauen; Kran, Kreis und Vorbeiflug bewegen sich.
                _moveOk[_move] = photo.Move == move && (move switch
                {
                    CameraMove.Free => true,
                    CameraMove.Chase or CameraMove.TopDown => looks,
                    _ => looks && moved,
                });
            }
        }
        uint liveAt = MovesFrom + FramesPerMove * (uint)CameraMoves.All.Length + 5;
        if (t == liveAt)
        {
            PressKey(Key.T, photo);
            _liveTime = m.Director.Time;
        }
        if (t == liveAt + 40)
        {
            _liveOk = photo.Live && m.Director.Time > _liveTime + 0.3f;
            PressKey(Key.Z, photo);
            _slowOk = Mathf.IsEqualApprox((float)Engine.TimeScale, PhotoMode.SlowSteps[1]);
            PressKey(Key.P, photo);
            _exitOk = !photo.Active && Engine.TimeScale == 1.0 && m.Hud.Visible && !photo.Camera.Current
                      && m.GetNode<Camera3D>("CameraRig/Camera3D").Current;
            _keyOk = PhotoMode.UpscaleFactor(960, 540) == 2 && PhotoMode.UpscaleFactor(1920, 1080) == 1 && PhotoMode.UpscaleFactor(800, 600) == 3;
            bool movesOk = System.Array.TrueForAll(_moveOk, x => x);
            bool ok = _enterOk && _frozenOk && _freeOk && movesOk && _liveOk && _slowOk && _exitOk && _keyOk;
            string report = $"an={_enterOk} steht={_frozenOk} frei={_freeOk} fahrten={string.Join("", System.Array.ConvertAll(_moveOk, x => x ? "1" : "0"))} " +
                            $"laeuft={_liveOk} zeitlupe={_slowOk} aus={_exitOk} foto-faktor={_keyOk}";
            if (ok) GD.Print($"FOTO-TEST OK: {t} Bilder. {report}");
            else GD.PrintErr($"FOTO-TEST FEHLER: {report}");
            m.GetTree().Quit(ok ? 0 : 1);
        }
        if (t > Limit)
        {
            GD.PrintErr("FOTO-TEST FEHLER: Zeitlimit");
            m.GetTree().Quit(1);
        }
    }
}
