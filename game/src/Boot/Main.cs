using System.Linq;
using Godot;
using ZweiAmSteuer.CameraRig;
using ZweiAmSteuer.Core.Events;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Stats;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.Controls;
using ZweiAmSteuer.UI;
using ZweiAmSteuer.Vehicle;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Prototyp-Szene Woche 1 (Phase 1, Aufgaben 1.1–1.5): Eiswagen in der Greybox-Strand-Arena,
/// zwei lokale Spieler, Kamera, Dachsprung. Läuft wie ein Host: pro Physik-Tick werden die Geräte zu
/// neutralen <see cref="PlayerInputPacket"/>s, danach entscheidet die Sitzzuordnung, wer fährt und wer zielt.
/// <para>Mit <c>--smoke-test</c> fährt ein Skript Drift, Turbo, Dachsprung mit Tausch und Katapult ab,
/// prüft die Ergebnisse und beendet sich mit Exit-Code 0 oder 1 (CI).
/// Aufruf: <c>godot --headless --path game -- --smoke-test</c></para>
/// </summary>
public partial class Main : Node3D
{
    private const int PeerOne = 1;
    private const int PeerTwo = 2;

    private bool _smokeTest;
    private SmokeScript? _smoke;

    private GameplayEventBus _bus = null!;
    private SeatAssignment _seats = null!;
    private VehicleController _vehicle = null!;
    private KoopCameraRig _rig = null!;
    private PrototypeHud _hud = null!;
    private MeshInstance3D _aimMarker = null!;

    private readonly InputDevice[] _devices = new InputDevice[2];
    private readonly PlayerInputPacket[] _packets = new PlayerInputPacket[2];
    private readonly bool[] _swapHeld = new bool[2];
    private bool _soloForced;
    private bool _solo;
    private bool _devicesSwapped;
    private uint _tick;

    public SeatAssignment Seats => _seats;
    public VehicleController Vehicle => _vehicle;

    public override void _Ready()
    {
        _smokeTest = OS.GetCmdlineUserArgs().Contains("--smoke-test");
        var info = Engine.GetVersionInfo();
        GD.Print($"Zwei am Steuer startet. Godot {info["string"]}, Physik {Engine.PhysicsTicksPerSecond} Hz.");

        _bus = new GameplayEventBus();
        _seats = new SeatAssignment(PeerOne, PeerTwo, _bus);
        _vehicle = GetNode<VehicleController>("Vehicle");
        _vehicle.Init(_bus);
        _rig = GetNode<KoopCameraRig>("CameraRig");
        _rig.Attach(_vehicle, GetNode<Camera3D>("CameraRig/Camera3D"));
        _hud = GetNode<PrototypeHud>("Hud");

        _aimMarker = new MeshInstance3D
        {
            Name = "AimMarker",
            Mesh = new TorusMesh { InnerRadius = 0.5f, OuterRadius = 0.8f, Material = Greybox.Mat(new Color(1f, 0.2f, 0.4f), unshaded: true) },
        };
        AddChild(_aimMarker);

        _vehicle.RoofJump.Landed += OnRoofJumpLanded;
        _vehicle.RoofJump.RequestExpired += () => _hud.Flash("Tausch abgelehnt (keine Bestätigung)", 1.0);
        _vehicle.Shockwave += SpawnShockwave;
        _bus.DriftEnded += t => { if (t >= _vehicle.Model.Tuning.DriftChargeTime) _hud.Flash("DRIFT-TURBO!", 1.0); };

        if (_smokeTest)
        {
            _smoke = new SmokeScript(this);
            _devices[0] = InputDevice.Pad(0);
            _devices[1] = InputDevice.Pad(1);
        }
        else
        {
            AssignDevices();
            Input.JoyConnectionChanged += OnJoyConnectionChanged;
        }
    }

    public override void _ExitTree()
    {
        if (!_smokeTest) Input.JoyConnectionChanged -= OnJoyConnectionChanged;
    }

    private void OnJoyConnectionChanged(long device, bool connected)
    {
        AssignDevices();
        _hud.Flash(connected ? $"Gamepad {device + 1} verbunden" : $"Gamepad {device + 1} getrennt");
    }

    /// <summary>
    /// Zwei Gamepads: je eins pro Spieler. Ein Gamepad: Spieler 1 Gamepad, Spieler 2 Maus + Tastatur.
    /// Kein Gamepad: Solo-Doppelsteuerung auf Maus + Tastatur. F4 tauscht die Geräte.
    /// </summary>
    private void AssignDevices()
    {
        var pads = Input.GetConnectedJoypads().Select(i => (int)i).OrderBy(i => i).ToArray();
        if (pads.Length >= 2) { _devices[0] = InputDevice.Pad(pads[0]); _devices[1] = InputDevice.Pad(pads[1]); }
        else if (pads.Length == 1) { _devices[0] = InputDevice.Pad(pads[0]); _devices[1] = InputDevice.KeyboardMouse; }
        else { _devices[0] = InputDevice.KeyboardMouse; _devices[1] = InputDevice.KeyboardMouse; }
        if (_devicesSwapped) (_devices[0], _devices[1]) = (_devices[1], _devices[0]);
        UpdateSolo();
    }

    private void UpdateSolo()
    {
        bool solo = _soloForced || _devices[0] == _devices[1];
        if (solo == _solo && _seats.IsSolo == solo) return;
        _solo = solo;
        if (solo) _seats.Set(PeerOne, PeerOne);
        else _seats.Set(PeerOne, PeerTwo);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false } key)
        {
            switch (key.Keycode)
            {
                case Key.F2:
                    _soloForced = !_soloForced;
                    UpdateSolo();
                    _hud.Flash(_solo ? "Solo-Doppelsteuerung AN" : "Koop (zwei Spieler)");
                    break;
                case Key.F3:
                    ReloadTuning();
                    break;
                case Key.F4:
                    _devicesSwapped = !_devicesSwapped;
                    AssignDevices();
                    _hud.Flash($"Spieler 1: {_devices[0]} · Spieler 2: {_devices[1]}");
                    break;
                case Key.Backspace:
                    GetTree().ReloadCurrentScene();
                    break;
            }
        }
        else if (e is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.Start })
        {
            GetTree().ReloadCurrentScene();
        }
    }

    private void ReloadTuning()
    {
        string path = _vehicle.Tuning?.ResourcePath ?? "";
        if (string.IsNullOrEmpty(path)) return;
        var fresh = ResourceLoader.Load<VehicleTuning>(path, cacheMode: ResourceLoader.CacheMode.Replace);
        if (fresh == null) return;
        _vehicle.ApplyTuning(fresh);
        _hud.Flash("Fahrwerte neu geladen");
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _tick++;

        if (_smoke != null)
        {
            _smoke.Fill(_tick, _packets);
        }
        else
        {
            var viewport = GetViewport();
            _packets[0] = LocalInputReader.Read(_devices[0], _solo, _rig, viewport, _tick);
            _packets[1] = _solo ? _packets[0] : LocalInputReader.Read(_devices[1], false, _rig, viewport, _tick);
        }

        HandleSwapButtons();

        ref readonly var driverPacket = ref _packets[_seats.DriverPeer - 1];
        ref readonly var gunnerPacket = ref _packets[_seats.GunnerPeer - 1];
        var driver = ControlInterpreter.AsDriver(driverPacket);
        var gunner = ControlInterpreter.AsGunner(gunnerPacket);
        var aim = new Vector3(gunner.AimWorldXZ.X, 1f, gunner.AimWorldXZ.Y);
        if (_smoke != null) aim = _vehicle.GlobalPosition + new Vector3(10f, 1f, 0f);

        _vehicle.Simulate(driver, aim, dt);
        _rig.SetGunnerAimWorld(aim);
        _rig.TurboActive = _vehicle.Model.IsTurbo;
        _aimMarker.GlobalPosition = aim with { Y = 0.1f };
        float s = gunner.Fire ? 1.4f : (gunner.Hook ? 0.7f : 1f);
        _aimMarker.Scale = new Vector3(s, 1f, s);

        UpdateHud();
        _smoke?.Check(_tick);
    }

    private void HandleSwapButtons()
    {
        int peers = _solo ? 1 : 2;
        for (int i = 0; i < peers; i++)
        {
            bool held = _packets[i].Has(InputButtons.Swap);
            bool pressed = held && !_swapHeld[i];
            _swapHeld[i] = held;
            if (!pressed) continue;

            int peer = i + 1;
            var role = _seats.RoleOf(peer);
            var before = _vehicle.RoofJump.State;
            if (!_vehicle.RoofJump.Press(role, _seats.IsSolo)) continue;
            if (before == RoofJumpState.Ready && _vehicle.RoofJump.State == RoofJumpState.Requested)
            {
                string partner = role == SeatRole.Driver ? "Schütze" : "Fahrer";
                _hud.Flash($"Spieler {peer} will tauschen – {partner}: Tausch-Taste!", RoofJumpController.RequestWindow);
            }
        }
    }

    private void OnRoofJumpLanded(bool swap)
    {
        if (!swap) return;
        _seats.Swap();
        _hud.Flash($"Rollentausch! Jetzt fährt Spieler {_seats.DriverPeer}");
    }

    private void SpawnShockwave(Vector3 center)
    {
        var ring = new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = 0.85f, OuterRadius = 1f, Material = Greybox.Mat(new Color(1f, 1f, 1f, 0.7f), unshaded: true) },
        };
        AddChild(ring);
        ring.GlobalPosition = center with { Y = 0.3f };
        float r = RoofJumpController.ShockwaveRadius;
        var tween = ring.CreateTween();
        tween.TweenProperty(ring, "scale", new Vector3(r, 1f, r), 0.25).From(new Vector3(0.5f, 1f, 0.5f));
        tween.TweenCallback(Callable.From(ring.QueueFree));
    }

    private void UpdateHud()
    {
        var m = _vehicle.Model;
        var jump = _vehicle.RoofJump;
        string Device(int peer) => _devices[peer - 1].ToString();
        string seats = _solo
            ? $"SOLO-Doppelsteuerung: Spieler 1 ({Device(PeerOne)})"
            : $"Fahrer: Spieler {_seats.DriverPeer} ({Device(_seats.DriverPeer)}) · Schütze: Spieler {_seats.GunnerPeer} ({Device(_seats.GunnerPeer)})";
        string drift = m.IsDrifting
            ? $"DRIFT {m.DriftTime:0.0} s {(m.DriftCharged ? "– loslassen für Turbo!" : "")}"
            : "kein Drift";
        string turbo = m.IsTurbo ? $"TURBO {m.TurboTimeLeft:0.0} s" : "";
        string jumpText = jump.State switch
        {
            RoofJumpState.Ready => "bereit",
            RoofJumpState.Requested => $"Anfrage {jump.RequestTimeLeft:0.0} s",
            RoofJumpState.Jumping => "SPRUNG",
            _ => $"Abklingzeit {jump.CooldownLeft:0} s",
        };
        _hud.SetStatus(
            $"{seats}\n" +
            $"Tempo {m.Speed * 3.6f:0} km/h · {drift} {turbo}\n" +
            $"Dachsprung: {jumpText} · Kamera: {(_rig.UseSteepAngle ? "steil −70°" : "schräg −52°")}\n" +
            $"Zerlegt: {_vehicle.PropsBroken} · Gerammt: {_vehicle.DummiesRammed} · Katapulte: {_vehicle.Launches}");
    }

    /// <summary>
    /// Fahrskript für den headless Smoke-Test: Gas durch einen Zaun, Drift mit Turbo, Dachsprung mit
    /// Bestätigung durch Spieler 2 (Rollentausch), Fahrt in eine Katapult-Zone und zurück durch eine Puppengruppe. Prüft außerdem Core-Bibliothek und 60-Hz-Takt.
    /// </summary>
    private sealed class SmokeScript
    {
        private const uint End = 720;
        private readonly Main _main;
        private Vector3 _start;
        private bool _turboOk, _jumpOk, _swapOk, _launchOk, _movedOk;
        private float _maxDistance;

        private readonly string? _captureDir;

        public SmokeScript(Main main)
        {
            _main = main;
            // Optional: --capture=<Ordner> speichert Bildschirmfotos (nur mit Grafik, nicht headless).
            string? arg = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--capture="));
            _captureDir = arg?.Substring("--capture=".Length);
        }

        public void Fill(uint t, PlayerInputPacket[] packets)
        {
            var p1 = new PlayerInputPacket { Tick = t };
            var p2 = new PlayerInputPacket { Tick = t };
            if (t == 1) _start = _main.Vehicle.GlobalPosition;

            if (t < 180) p1.Primary = 1f;
            else if (t < 290) { p1.Primary = 1f; p1.StickLeft = new System.Numerics.Vector2(0.7f, 0f); p1.Buttons |= InputButtons.Drift; }
            else if (t < 330) p1.Primary = 1f;
            else if (t < 335) { p1.Primary = 1f; p1.Buttons |= InputButtons.Swap; }
            else if (t >= 340 && t < 345) { p1.Primary = 1f; p2.Buttons |= InputButtons.Swap; }
            else if (t < 400) p1.Primary = 1f;
            else if (t == 420) _main.Vehicle.Teleport(new Vector3(0f, 0.1f, -150f), 0f, 18f);
            if (t >= 400) p2.Primary = 1f; // Spieler 2 fährt jetzt

            packets[0] = p1;
            packets[1] = p2;
        }

        public void Check(uint t)
        {
            var v = _main.Vehicle;
            if (t % 60 == 0)
                GD.Print($"  t={t} pos={v.GlobalPosition.Round()} tempo={v.Model.Speed * 3.6f:0} km/h drift={v.Model.IsDrifting} turbo={v.Model.IsTurbo} sprung={v.RoofJump.State}");
            if (_captureDir != null && t is 150 or 250 or 300 or 360 or 470 or 520)
                _main.GetViewport().GetTexture().GetImage().SavePng($"{_captureDir}/smoke_{t:000}.png");
            if (t is >= 292 and <= 300 && v.Model.IsTurbo) _turboOk = true;
            if (t is >= 341 and <= 345 && v.RoofJump.IsJumping) _jumpOk = true;
            if (t < 420) _maxDistance = Mathf.Max(_maxDistance, (v.GlobalPosition - _start).Length());
            if (t == 400)
            {
                _swapOk = _main.Seats.DriverPeer == PeerTwo;
                _movedOk = _maxDistance > 30f;
            }
            if (t > 420 && v.Launches > 0) _launchOk = true;
            if (t < End) return;

            var stat = new ModifiableStat(10f);
            stat.AddModifier(new StatModifier(StatModifierKind.PercentAdditive, 1f, "smoke"));
            bool coreOk = Mathf.IsEqualApprox(stat.Value, 20f);
            // GDD 15.1: fester 60-Hz-Takt. Godot-Standard, steht daher nicht in project.godot.
            bool tickOk = Engine.PhysicsTicksPerSecond == 60;

            bool smashOk = v.PropsBroken > 0;
            bool ramOk = v.DummiesRammed > 0;
            bool ok = coreOk && tickOk && _turboOk && _jumpOk && _swapOk && _launchOk && _movedOk && smashOk && ramOk;
            string report = $"core={coreOk} takt60={tickOk} turbo={_turboOk} dachsprung={_jumpOk} tausch={_swapOk} " +
                            $"katapult={_launchOk} gefahren={_movedOk} zerlegt={v.PropsBroken} gerammt={v.DummiesRammed}";
            if (ok) GD.Print($"SMOKE-TEST OK: {t} Physik-Frames. {report}");
            else GD.PrintErr($"SMOKE-TEST FEHLER: {report}");
            _main.GetTree().Quit(ok ? 0 : 1);
        }
    }
}
