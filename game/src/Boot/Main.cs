using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;
using ZweiAmSteuer.CameraRig;
using ZweiAmSteuer.Cards;
using ZweiAmSteuer.Combat;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Events;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Stats;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.Controls;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.Run;
using ZweiAmSteuer.UI;
using ZweiAmSteuer.Vehicle;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Prototyp-Szene (Phase 1): Eiswagen in der Greybox-Strand-Arena. Pro Physik-Tick werden die Geräte zu neutralen
/// <see cref="PlayerInputPacket"/>s, die Sitzzuordnung entscheidet, wer fährt und wer zielt.
/// <para>Drei Modi (<see cref="SessionMode"/>): lokal (Couch/Solo), Online-Host (rechnet alles, Peer 1 lokal,
/// Peer 2 übers Netz) und Online-Gast (zeigt an, sagt das Fahrzeug voraus, wenn er fährt). Woche 3 bringt dazu
/// Kartenwahl, Sonderkarten, 15-Minuten-Timer und Lieferstopps.</para>
/// <para>Testmodi: <c>--smoke-test</c>, <c>--benchmark</c>, <c>--net-smoke-host</c>/<c>--net-smoke-guest</c>.</para>
/// </summary>
public partial class Main : Node3D
{
    private const int PeerOne = 1;
    private const int PeerTwo = 2;
    private const float Dt = 1f / 60f;

    private bool _smokeTest;
    private SmokeScript? _smoke;
    private HofScript? _hofScript;
    private bool _benchmark;
    private Benchmark? _bench;
    private NetSmoke? _netSmoke;

    private SessionMode _mode;
    private GameplayEventBus _bus = null!;
    private SeatAssignment _seats = null!;
    private VehicleController _vehicle = null!;
    private KoopCameraRig _rig = null!;
    private PrototypeHud _hud = null!;
    private Ps1Look _ps1 = null!;
    private CourtyardBuilder _hofView = null!;
    private MeshInstance3D _aimMarker = null!;
    private CombatWorld _combat = null!;
    private CombatRenderer _renderer = null!;
    private HookSystem _hookSystem = null!;
    private readonly Stopwatch _combatWatch = new();
    private double _combatMsAvg;
    private bool _endAnnounced;

    // Woche 3: Karten, Lieferstopp, Timer
    private CardPool _pool = null!;
    private CardDraft _draft = null!;
    private SpecialSlot _special = null!;
    private RunDirector _director = null!;
    private ChefRadio _chef = null!;
    private DeterministicRandom _runRng = null!;
    private CardDraftView _draftView = null!;
    private DeliveryZoneView _zoneView = null!;
    private Sfx _sfx = null!;
    private SessionParts _parts = null!;
    private DriveTuning _baseTuning = null!;
    private int _statsVersion = -1;
    private int _pendingLevelUps;
    private int _pendingCrates;
    private bool _crateDraft;

    private readonly InputDevice[] _devices = new InputDevice[2];
    private readonly PlayerInputPacket[] _packets = new PlayerInputPacket[2];
    private readonly PlayerInputPacket[] _prevPackets = new PlayerInputPacket[2];
    private readonly bool[] _swapHeld = new bool[2];
    private bool _soloForced;
    private bool _solo;
    private bool _devicesSwapped;
    private uint _tick;
    private float _timeScale = 1f;

    public SeatAssignment Seats => _seats;
    public VehicleController Vehicle => _vehicle;

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        _smokeTest = args.Contains("--smoke-test");
        _benchmark = args.Contains("--benchmark");
        string? lang = args.FirstOrDefault(a => a.StartsWith("--lang="))?.Substring("--lang=".Length);
        Loc.Init(lang ?? (_smokeTest || _benchmark ? "de" : null));
        NetSession.Boot();
        _mode = NetSession.Mode;

        var info = Engine.GetVersionInfo();
        GD.Print($"Zwei am Steuer startet. Godot {info["string"]}, Physik {Engine.PhysicsTicksPerSecond} Hz " +
                 $"({ProjectSettings.GetSetting("physics/3d/physics_engine")}), Modus {_mode}.");

        _bus = new GameplayEventBus();
        _seats = new SeatAssignment(PeerOne, PeerTwo, _bus);
        _vehicle = GetNode<VehicleController>("Vehicle");
        _vehicle.Init(_bus);
        _baseTuning = _vehicle.Model.Tuning;
        _rig = GetNode<KoopCameraRig>("CameraRig");
        _rig.Attach(_vehicle, GetNode<Camera3D>("CameraRig/Camera3D"));
        _hud = GetNode<PrototypeHud>("Hud");
        _ps1 = new Ps1Look { Name = "Ps1Look" };
        AddChild(_ps1);

        // Woche 2: Kampf (Gegner, Waffen, Drops) und Greifhaken
        _combat = new CombatWorld(NetSession.Seed);
        _combat.ScatterFuelCanisters(25);
        _renderer = new CombatRenderer { Name = "CombatRenderer" };
        AddChild(_renderer);
        _hookSystem = new HookSystem { Name = "HookSystem" };
        _hookSystem.Init(_vehicle, _combat);
        AddChild(_hookSystem);
        _hookSystem.Exploded += OnExplosion;
        _hookSystem.Message += m => _hud.Flash(m, 1.0);
        BreakableProp.Exploded += OnBarrelExploded;
        BreakableProp.Broke += OnBeachPropBroke;
        BreakableProp.Removed += OnPropRemoved;

        // Woche 3: Karten, Lieferstopp, Timer
        _pool = new CardPool(CardLibrary.LoadAll());
        _draft = new CardDraft();
        _special = new SpecialSlot();
        _director = new RunDirector();
        _chef = new ChefRadio();
        _runRng = new DeterministicRandom(NetSession.Seed ^ 0x5EED);
        _parts = new SessionParts { Seats = _seats, Combat = _combat, Director = _director, Draft = _draft, Special = _special, Pool = _pool, Chef = _chef };
        _draftView = new CardDraftView { Name = "CardDraftView" };
        AddChild(_draftView);
        _zoneView = new DeliveryZoneView { Name = "Lieferstopp" };
        AddChild(_zoneView);
        _sfx = new Sfx { Name = "Sfx" };
        AddChild(_sfx);
        if (_mode != SessionMode.Guest) HookRunEvents();

        _aimMarker = new MeshInstance3D
        {
            Name = "AimMarker",
            Mesh = new TorusMesh { InnerRadius = 0.5f, OuterRadius = 0.8f, Material = Greybox.Mat(new Color(1f, 0.2f, 0.4f), unshaded: true) },
        };
        AddChild(_aimMarker);

        _vehicle.RoofJump.Landed += OnRoofJumpLanded;
        _vehicle.RoofJump.RequestExpired += () => _hud.Flash(Loc.T("SWAP_DECLINED"), 1.0);
        _vehicle.Shockwave += OnShockwave;
        _bus.DriftEnded += t => { if (t >= _vehicle.Model.Tuning.DriftChargeTime) _hud.Flash(Loc.T("DRIFT_TURBO"), 1.0); };

        if (_benchmark)
        {
            _bench = new Benchmark(this);
            _combat.StressTest = true;
            _combat.GodMode = true;
            _devices[0] = InputDevice.Pad(0);
            _devices[1] = InputDevice.Pad(1);
        }
        else if (_smokeTest)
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
        _netSmoke = NetSmoke.Create(this, args);
        if (args.Contains("--hof-test"))
        {
            _hofScript = new HofScript(this);
            _devices[0] = InputDevice.Pad(0);
            _devices[1] = InputDevice.Pad(1);
        }
        if (_netSmoke != null)
        {
            _devices[0] = InputDevice.Pad(0);
            _devices[1] = InputDevice.Pad(1);
        }
        if (_mode != SessionMode.Local) { _solo = false; _seats.Set(PeerOne, PeerTwo); }
        if (_mode == SessionMode.Guest) InitGuest();

        // Onboarding im Hof (Aufgabe 3.12). Tests und Benchmark starten direkt in der Arena.
        _hofView = new CourtyardBuilder { Name = "Hof" };
        _hofView.Init(_director.Hof);
        AddChild(_hofView);
        bool skipHof = _smoke != null || _bench != null || _netSmoke != null || _hofScript != null || args.Contains("--ohne-hof");
        if (_mode != SessionMode.Guest && !skipHof) StartHof();

        if (NetSession.PendingBanner is { } banner)
        {
            var parts = banner.Split('|');
            _hud.Flash(parts.Length > 1 ? Loc.F(parts[0], parts[1]) : Loc.T(parts[0]), 3.0);
            NetSession.PendingBanner = null;
        }
    }

    public override void _ExitTree()
    {
        _meter.Dispose();
        if (!_smokeTest && !_benchmark && _netSmoke == null) Input.JoyConnectionChanged -= OnJoyConnectionChanged;
        BreakableProp.Exploded -= OnBarrelExploded;
        BreakableProp.Broke -= OnBeachPropBroke;
        BreakableProp.Removed -= OnPropRemoved;
    }

    private void OnBarrelExploded(Vector3 pos)
    {
        if (_mode == SessionMode.Guest) return;
        _hookSystem.OnBarrelExploded(pos);
    }

    /// <summary>Runde im Hof beginnen: Fahrzeug vor die Barriere, Uhr steht, keine Gegner.</summary>
    private void StartHof()
    {
        var hof = _director.Hof;
        hof.Begin();
        _vehicle.Teleport(new Vector3(Courtyard.StartPos.X, 0.3f, Courtyard.StartPos.Y), 0f, 0f);
        _rig.Snap();
        hof.DriftDone += () => _sfx.Play(SfxId.CardLock);
        hof.SwitchDone += () => _sfx.Play(SfxId.CardLock);
        hof.GateOpened += () => { _sfx.Play(SfxId.TeamSpirit); _hud.Flash(Loc.T("HOF_GO"), 2.0); };
        hof.Left += () =>
        {
            // Durchs Tor: an den Start der Arena, mit dem Tempo von eben.
            _vehicle.Teleport(new Vector3(0f, 0.3f, 0f), 0f, Mathf.Max(0f, _vehicle.Model.ForwardSpeed));
            _rig.Snap();
            _sfx.Play(SfxId.StopOpen);
        };
        _hookSystem.BarrelLanded += p => hof.OnBlast(new System.Numerics.Vector2(p.X, p.Z));
        // Ein Fass, das am Schalter vorbeifliegt, prallt dort ab und zündet (Mauern bremsen Flugobjekte sonst nicht).
        _hookSystem.FlyingHit = p => hof.Active && !hof.SwitchHit && p.Y < 4f
            && new Vector2(p.X - Courtyard.SwitchPos.X, p.Z - Courtyard.SwitchPos.Y).Length() < 2.5f;
    }

    /// <summary>Strandpromenade (Aufgabe 3.8): Schirm-Speer, Sonnencreme-Spur, Sandburg-Trinkgeld. Nur der Host rechnet.</summary>
    private void OnBeachPropBroke(PropKind kind, Vector3 pos, Vector3 push)
    {
        if (_mode == SessionMode.Guest) return;
        var p = new System.Numerics.Vector2(pos.X, pos.Z);
        var dir = new System.Numerics.Vector2(push.X, push.Z);
        switch (kind)
        {
            case PropKind.Umbrella:
                if (dir.LengthSquared() > 16f) _combat.ThrowUmbrella(p, dir);
                break;
            case PropKind.Sunscreen:
                _combat.SpillSunscreen(p, dir);
                break;
            case PropKind.Sandcastle:
                int tips = _combat.CrackSandcastle(p);
                _director.Tips += tips;
                _hud.Flash(Loc.F("SANDCASTLE_TIPS", tips), 1.2);
                _sfx.Play(SfxId.CardLock);
                break;
        }
    }

    /// <summary>Untergrund-Tempo: Sonnencreme schneller, flaches Wasser langsamer.</summary>
    private float SurfaceSpeed()
    {
        var p = new System.Numerics.Vector2(_vehicle.GlobalPosition.X, _vehicle.GlobalPosition.Z);
        return _combat.SurfaceSpeedFactor(p, ZweiAmSteuer.Core.World.BeachLayout.IsInWater(p));
    }

    private void OnExplosion(Vector3 center, float r)
    {
        SpawnExplosion(center, r);
        if (_mode == SessionMode.Host) QueueExplosionEvent(center, r);
    }

    private void OnShockwave(Vector3 center)
    {
        // Dachsprung-Druckwelle (GDD 5.2): Kleingegner wegsprengen.
        if (_mode == SessionMode.Guest) return;
        _combat.Explode(new System.Numerics.Vector2(center.X, center.Z), RoofJumpController.ShockwaveRadius, 15f, 18f);
        _combat.FlushDeaths();
        OnExplosion(center, RoofJumpController.ShockwaveRadius);
    }

    private void OnJoyConnectionChanged(long device, bool connected)
    {
        AssignDevices();
        _hud.Flash(connected ? $"Gamepad {device + 1} verbunden" : $"Gamepad {device + 1} getrennt");
    }

    /// <summary>
    /// Zwei Gamepads: je eins pro Spieler. Ein Gamepad: Spieler 1 Gamepad, Spieler 2 Maus + Tastatur.
    /// Kein Gamepad: Solo-Doppelsteuerung auf Maus + Tastatur. F4 tauscht die Geräte.
    /// Online braucht jeder Rechner nur ein Gerät (das erste).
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
        if (_mode != SessionMode.Local) return;
        bool solo = _soloForced || _devices[0] == _devices[1];
        if (solo == _solo && _seats.IsSolo == solo) return;
        _solo = solo;
        _combat.AutoFlavor = solo;
        if (solo) _seats.Set(PeerOne, PeerOne);
        else _seats.Set(PeerOne, PeerTwo);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true } wheel && wheel.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
            LocalInputReader.WheelFlavor();
        if (e is InputEventKey { Pressed: true, Echo: false } key)
        {
            switch (key.Keycode)
            {
                case Key.F2 when _mode == SessionMode.Local:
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
                case Key.F5:
                    _ps1.Toggle();
                    _hud.Flash(Loc.T(_ps1.Enabled ? "PS1_ON" : "PS1_OFF"));
                    break;
                case Key.F6 when _mode != SessionMode.Guest:
                    _combat.StressTest = !_combat.StressTest;
                    _hud.Flash(_combat.StressTest ? "Stresstest: 300 Gegner" : "Stresstest aus");
                    break;
                case Key.F7 when _mode != SessionMode.Guest:
                    SkipMinute();
                    break;
                case Key.F8:
                    Loc.Toggle();
                    _hud.RefreshHelp();
                    _hud.Flash(Loc.T("LANGUAGE"));
                    break;
                case Key.F9 when _mode == SessionMode.Local:
                    _hud.Flash(NetSession.HostSteam() is { } err ? Loc.F("NET_STEAM_OFF", err) : Loc.F("NET_WAITING", "Steam"), 4.0);
                    break;
                case Key.F10 when _mode == SessionMode.Local:
                    _hud.Flash(NetSession.HostEnet() ?? Loc.F("NET_WAITING", $"LAN, Port {EnetTransport.DefaultPort}"), 4.0);
                    break;
                case Key.F11 when _mode == SessionMode.Local:
                    _hud.Flash(NetSession.JoinEnet(JoinAddress()) ?? Loc.F("NET_CONNECTING", JoinAddress()), 4.0);
                    break;
                case Key.F12 when NetSession.Transport != null:
                    NetSession.Close(silent: false);
                    GetTree().ReloadCurrentScene();
                    break;
                case Key.N when _mode != SessionMode.Local:
                    _netDetails = !_netDetails;
                    break;
                case Key.Backspace:
                    Restart(notifyPeer: true);
                    break;
            }
        }
        else if (e is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.Start })
        {
            Restart(notifyPeer: true);
        }
    }

    private static string JoinAddress() =>
        OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--join="))?.Substring("--join=".Length) ?? "127.0.0.1";

    private void Restart(bool notifyPeer)
    {
        if (notifyPeer && _mode != SessionMode.Local && NetSession.Transport is { } t)
        {
            t.Send(new[] { (byte)NetMessage.Restart }, reliable: true);
            if (t is LatencyTransport lt) lt.Flush();
        }
        GetTree().ReloadCurrentScene();
    }

    private void ReloadTuning()
    {
        string path = _vehicle.Tuning?.ResourcePath ?? "";
        if (string.IsNullOrEmpty(path)) return;
        var fresh = ResourceLoader.Load<VehicleTuning>(path, cacheMode: ResourceLoader.CacheMode.Replace);
        if (fresh == null) return;
        _vehicle.ApplyTuning(fresh);
        _baseTuning = _vehicle.Model.Tuning;
        _statsVersion = -1;
        _hud.Flash("Fahrwerte neu geladen");
    }

    /// <summary>Kartenwerte, die das Fahren betreffen (Tempo, Bremse, Turbo), auf die Fahrwerte rechnen.</summary>
    private void ApplyStatsToTuning()
    {
        var st = _combat.Stats;
        if (st.Version == _statsVersion) return;
        _statsVersion = st.Version;
        float speed = st[StatId.MoveSpeed], brake = st[StatId.BrakePower];
        _vehicle.Model.Tuning = _baseTuning with
        {
            MaxSpeed = _baseTuning.MaxSpeed * speed,
            MaxReverseSpeed = _baseTuning.MaxReverseSpeed * System.Math.Min(1f, speed),
            Acceleration = _baseTuning.Acceleration * System.Math.Max(1f, speed),
            BrakeDeceleration = _baseTuning.BrakeDeceleration * brake,
            TurboDuration = _baseTuning.TurboDuration * st[StatId.TurboDuration],
        };
    }

    public override void _PhysicsProcess(double delta)
    {
        SteamTransport.RunCallbacks();
        if (_mode == SessionMode.Guest)
        {
            GuestTick((float)delta);
            return;
        }
        if (_mode == SessionMode.Local && NetSession.PumpLobby())
        {
            GetTree().ReloadCurrentScene();
            return;
        }
        _netSmoke?.Lobby(_tick);
        if (_mode == SessionMode.Host && !HostReceive()) return;

        float realDt = (float)delta;
        _tick++;

        bool ended = _combat.Resources.IsWrecked || _director.Finished;
        if (ended)
        {
            if (!_endAnnounced)
            {
                _hud.Flash(EndText(), 999);
                if (_director.Finished) _sfx.Play(SfxId.RunDone);
            }
            _endAnnounced = true;
            if (_mode == SessionMode.Host) HostSend();
            WatchState();
            UpdateHud();
            _smoke?.Check(_tick);
            _hofScript?.Check(_tick);
            _netSmoke?.Check(_tick);
            return;
        }

        ReadPackets();

        // Kartenwahl (Aufgabe 1.16): Eingaben gehen an die Wahl, das Spiel läuft in 90 % Zeitlupe.
        if (!_draft.Active) TryBeginDraft();
        if (_draft.Active) DraftTick(realDt);
        _timeScale = _draft.Active ? CardDraft.TimeScale : 1f;
        float dt = realDt * _timeScale;

        HandleHorns(dt);
        if (!_draft.Active) HandleSwapButtons();

        ref readonly var driverPacket = ref _packets[_seats.DriverPeer - 1];
        ref readonly var gunnerPacket = ref _packets[_seats.GunnerPeer - 1];
        var driver = _draft.Active ? default : ControlInterpreter.AsDriver(driverPacket);
        var gunner = ControlInterpreter.AsGunner(gunnerPacket);
        // 150 ms Rewind-Toleranz (GDD 15.2): Zielt der Gast, wird sein Zielpunkt auf die heutige Lage umgerechnet.
        if (_mode == SessionMode.Host && _seats.GunnerPeer == PeerTwo)
            gunner = gunner with { AimWorldXZ = _lag.CompensateAim(gunner.AimWorldXZ, gunnerPacket.ViewTick, _tick, _combat.Enemies) };
        var aim = new Vector3(gunner.AimWorldXZ.X, 1f, gunner.AimWorldXZ.Y);
        if (_smoke != null || _bench != null)
        {
            aim = _vehicle.GlobalPosition + new Vector3(10f, 1f, 0f);
            gunner = gunner with { AimWorldXZ = new System.Numerics.Vector2(aim.X, aim.Z) };
        }

        // Reserve-Stottern (GDD 8.1): leerer Tank = 50 % Tempo, kein Drift-Turbo.
        ApplyStatsToTuning();
        bool reserve = _combat.Resources.IsReserve;
        _vehicle.Model.ExternalSpeedMultiplier = reserve ? 0.5f : SurfaceSpeed();
        _vehicle.Model.DriftTurboEnabled = !reserve;

        _vehicle.Simulate(driver, aim, dt, _timeScale);

        // Im Hof steht die Runde: kein Kampf, keine Chefin, nur die drei Hof-Aufgaben.
        bool inHof = _director.Hof.Active;
        if (inHof)
            _director.Hof.Update(new System.Numerics.Vector2(_vehicle.GlobalPosition.X, _vehicle.GlobalPosition.Z), _vehicle.Model.IsDrifting, dt);

        _combatWatch.Restart();
        var snap = VehicleSnap(driver.Throttle);
        if (!inHof)
        {
            _combat.Tick(snap, gunner.AimWorldXZ, gunner.Fire && !_draft.Active, dt, gunner.Special && !_draft.Active, gunner.Flavor && !_draft.Active);
            if (_combat.VehiclePush != System.Numerics.Vector2.Zero) _vehicle.Shove(_combat.VehiclePush * dt * 6f);
            _vehicle.Bump(_combat.RamHitsThisTick);
        }
        _hookSystem.Tick(gunner.Hook && !_draft.Active, aim, dt);
        _special.Tick(dt, _combat.Stats, _combat, snap.Pos);
        DrainBlasts();
        _director.Tick(dt, snap.Pos, _runRng, _combat.ArenaHalfExtent);
        if (!inHof)
        {
            _combat.Report.Seconds += dt;
            TickChef(dt, driver);
        }
        _combatWatch.Stop();
        double ms = _combatWatch.Elapsed.TotalMilliseconds;
        _combatMsAvg = _combatMsAvg * 0.95 + ms * 0.05;
        _bench?.Record(ms);
        if (_mode == SessionMode.Host) _lag.Record(_tick, _combat.Enemies);
        _renderer.Render(_combat, _vehicle.GlobalPosition, delta);

        _rig.SetGunnerAimWorld(aim);
        _rig.TurboActive = _vehicle.Model.IsTurbo;
        _aimMarker.GlobalPosition = aim with { Y = 0.1f };
        float s = gunner.Fire ? 1.4f : (gunner.Hook ? 0.7f : 1f);
        _aimMarker.Scale = new Vector3(s, 1f, s);
        _lastAim = gunner.AimWorldXZ;

        if (_mode == SessionMode.Host) HostSend();
        WatchState();
        UpdateHud();
        _smoke?.Check(_tick);
        _hofScript?.Check(_tick);
        _bench?.Check(_tick);
        _netSmoke?.Check(_tick);
    }

    private System.Numerics.Vector2 _lastAim;

    private VehicleSnapshot VehicleSnap(float throttle)
    {
        var m = _vehicle.Model;
        return new VehicleSnapshot(
            new System.Numerics.Vector2(_vehicle.GlobalPosition.X, _vehicle.GlobalPosition.Z), m.Heading, m.Velocity,
            m.RamWidth, m.IsDrifting, _vehicle.RoofJump.IsInvulnerable || _combat.InvulnerableTime > 0f, _vehicle.Airborne, throttle, m.IsTurbo);
    }

    private void ReadPackets()
    {
        _prevPackets[0] = _packets[0];
        _prevPackets[1] = _packets[1];
        if (_bench != null) _bench.Fill(_tick, _packets);
        else if (_smoke != null) _smoke.Fill(_tick, _packets);
        else if (_hofScript != null) _hofScript.Fill(_tick, _packets);
        else if (_netSmoke != null) _packets[0] = _netSmoke.Local(_tick);
        else
        {
            var viewport = GetViewport();
            _packets[0] = LocalInputReader.Read(_devices[0], _solo, _rig, viewport, _tick);
            if (_mode == SessionMode.Local)
                _packets[1] = _solo ? _packets[0] : LocalInputReader.Read(_devices[1], false, _rig, viewport, _tick);
        }
        if (_mode == SessionMode.Host) _packets[1] = _remote.Next();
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
                string partner = Loc.T(role == SeatRole.Driver ? "ROLE_GUNNER" : "ROLE_DRIVER");
                _hud.Flash(Loc.F("SWAP_REQUEST", peer, partner), RoofJumpController.RequestWindow);
            }
        }
    }

    private void OnRoofJumpLanded(bool swap)
    {
        if (!swap || _mode == SessionMode.Guest) return;
        _seats.Swap();
        _combat.Report.Swaps++;
    }

    private void DrainBlasts()
    {
        foreach (var b in _combat.Blasts)
        {
            SpawnBlast(b.Pos, b.Radius, b.Kind);
            if (_mode == SessionMode.Host) QueueBlastEvent(b);
        }
        _combat.Blasts.Clear();
    }

    private void SpawnBlast(System.Numerics.Vector2 p, float r, BlastKind kind)
    {
        Color c = kind switch
        {
            BlastKind.Mortar => new Color(1f, 0.97f, 0.85f, 0.85f),
            BlastKind.GreaseFire => new Color(1f, 0.45f, 0.05f, 0.85f),
            BlastKind.Speaker => new Color(1f, 0.9f, 0.2f, 0.6f),
            BlastKind.Shatter => new Color(0.6f, 0.95f, 1f, 0.85f),
            _ => new Color(1f, 1f, 1f, 0.7f),
        };
        SpawnExplosion(new Vector3(p.X, 0.3f, p.Y), r, c);
        if (kind is BlastKind.Mortar or BlastKind.GreaseFire) _sfx.Play(SfxId.Explosion);
    }

    private void SpawnExplosion(Vector3 center, float r) => SpawnExplosion(center, r, new Color(1f, 1f, 1f, 0.7f));

    private void SpawnExplosion(Vector3 center, float r, Color color)
    {
        var ring = new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = 0.85f, OuterRadius = 1f, Material = Greybox.Mat(color, unshaded: true) },
        };
        AddChild(ring);
        ring.GlobalPosition = center with { Y = 0.3f };
        var tween = ring.CreateTween();
        tween.TweenProperty(ring, "scale", new Vector3(r, 1f, r), 0.25).From(new Vector3(0.5f, 1f, 0.5f));
        tween.TweenCallback(Callable.From(ring.QueueFree));
    }

    private void UpdateHud()
    {
        var m = _vehicle.Model;
        var r = _combat.Resources;
        var jump = _vehicle.RoofJump;
        string Device(int peer) => _mode switch
        {
            SessionMode.Local => _devices[peer - 1].ToString(),
            _ => (peer == PeerOne) == (_mode == SessionMode.Host) ? _devices[0].ToString() : "online",
        };
        string seats = _solo
            ? Loc.F("HUD_SOLO", Device(PeerOne))
            : Loc.F("HUD_SEATS", _seats.DriverPeer, Device(_seats.DriverPeer), _seats.GunnerPeer, Device(_seats.GunnerPeer));
        string drift = m.IsDrifting ? Loc.F("HUD_DRIFT", m.DriftTime.ToString("0.0")) + (m.DriftCharged ? " " + Loc.T("HUD_DRIFT_READY") : "") : "";
        string turbo = m.IsTurbo ? Loc.F("HUD_TURBO", m.TurboTimeLeft.ToString("0.0")) : "";
        string jumpText = jump.State switch
        {
            RoofJumpState.Ready => Loc.T("JUMP_READY"),
            RoofJumpState.Requested => Loc.F("JUMP_REQUEST", jump.RequestTimeLeft.ToString("0.0")),
            RoofJumpState.Jumping => Loc.T("JUMP_JUMPING"),
            _ => Loc.F("JUMP_COOLDOWN", jump.CooldownLeft.ToString("0")),
        };
        string fuelNote = r.IsReserve ? " " + Loc.T("HUD_RESERVE") : r.IsLowFuel ? " " + Loc.T("HUD_LOWFUEL") : "";
        var taken = Enumerable.Range(0, _pool.Count)
            .Where(i => _pool[i].Kind != CardKind.Special && _pool.TakenCount(i) > 0)
            .Select(i => _pool.TakenCount(i) > 1 ? $"{Loc.T(_pool[i].NameKey)} ×{_pool.TakenCount(i)}" : Loc.T(_pool[i].NameKey));
        string cards = string.Join(", ", taken);
        _hud.SetStatus(
            $"{seats}\n" +
            $"{Loc.F("HUD_SPEED", (m.Speed * 3.6f).ToString("0"))} {drift} {turbo}\n" +
            $"{Loc.F("HUD_JUMP", jumpText)} · F1 {(_rig.UseSteepAngle ? "−70°" : "−52°")}\n" +
            Loc.F("HUD_RES", r.Hp.ToString("0"), r.MaxHp.ToString("0"), (r.Fuel * 100f).ToString("0"), r.Level, r.Xp, r.XpToNext, r.Kills) + fuelNote + "\n" +
            Loc.F("HUD_TECH", _combat.Enemies.Count, _combat.Projectiles.Count, Engine.GetFramesPerSecond().ToString("0"), _combatMsAvg.ToString("0.00")) +
            (cards.Length > 0 ? "\n" + Loc.F("HUD_CARDS", cards) : ""));

        float left = _director.TimeLeft;
        string time = $"{(int)left / 60}:{(int)left % 60:00}";
        string stage = _director.FinalSprint ? Loc.T("FINAL_SPRINT") : Loc.F("STAGE", _director.Stage);
        _hud.SetTimer(time, stage, left <= 30f);

        string special = "";
        if (_special.Running != SpecialEffect.None)
            special = _special.FoodComa ? Loc.T("FOOD_COMA") : $"{Loc.T(SpecialName(_special.Running))} {_special.RunningTimeLeft:0.0} s";
        else if (_special.CardIndex >= 0 && _special.CardIndex < _pool.Count)
            special = (_special.WaitingForPartner || _special.RemoteWaiting) ? Loc.T("SPECIAL_WAIT") : Loc.F("SPECIAL_READY", Loc.T(_pool[_special.CardIndex].NameKey));
        string heat = HeatText();
        if (heat.Length > 0) special = special.Length > 0 ? special + "\n" + heat : heat;
        string orders = OrdersText();
        special = special.Length > 0 ? special + "\n" + orders : orders;
        if (_combat.MortarMounted)
        {
            string mortar = Loc.F("HUD_MORTAR", _combat.MortarCharge >= 1f ? Loc.T("MORTAR_READY") : $"{_combat.MortarCharge * 100f:0} %");
            special = special.Length > 0 ? special + "\n" + mortar : mortar;
        }
        _hud.SetSpecial(special);
        _hud.SetNet(NetHudText());

        _draftView.Show(_draft, _pool);
        _zoneView.Show(_director, _rig.GetNode<Camera3D>("Camera3D"), _vehicle.GlobalPosition, Dt);
    }

    /// <summary>Hitzebalken des Softeis-Werfers, mit grünem Bereich fürs aktive Nachladen.</summary>
    private string HeatText()
    {
        var c = _combat;
        if (c.HotStreak > 0f) return Loc.T("HEAT_STREAK");
        if (!c.Overheated) return c.Heat < 0.05f ? "" : Loc.F("HUD_HEAT", HeatBar(c.Heat));
        if (c.Jammed) return Loc.F("HEAT_OVER", HeatBar(c.Heat)) + " " + Loc.T("HEAT_JAMMED");
        bool window = c.Heat <= CombatWorld.ReloadWindowHigh && c.Heat >= CombatWorld.ReloadWindowLow;
        return Loc.F("HEAT_OVER", HeatBar(c.Heat)) + (window ? " " + Loc.T("HEAT_NOW") : "");
    }

    /// <summary>Aktuelle Eissorte und die nächste offene Bestellung mit Entfernung.</summary>
    private string OrdersText()
    {
        var c = _combat;
        string text = Loc.F("HUD_FLAVOR", Loc.T(FlavorKey(c.Flavor)));
        var pos = new System.Numerics.Vector2(_vehicle.GlobalPosition.X, _vehicle.GlobalPosition.Z);
        float best = float.MaxValue;
        IceFlavor wants = IceFlavor.None;
        foreach (var k in c.Customers.Items)
        {
            if (k.State != CustomerState.Waiting) continue;
            float d = System.Numerics.Vector2.Distance(k.Pos, pos);
            if (d < best) { best = d; wants = k.Wants; }
        }
        if (wants != IceFlavor.None) text += "\n" + Loc.F("HUD_ORDER", Loc.T(FlavorKey(wants)), best.ToString("0"));
        return text;
    }

    public static string FlavorKey(IceFlavor f) => f switch
    {
        IceFlavor.Strawberry => "FLAVOR_STRAWBERRY",
        IceFlavor.Pistachio => "FLAVOR_PISTACHIO",
        IceFlavor.Blueberry => "FLAVOR_BLUEBERRY",
        _ => "FLAVOR_NONE",
    };

    private static string HeatBar(float heat)
    {
        const int cells = 10;
        int full = (int)System.MathF.Round(heat * cells);
        var sb = new System.Text.StringBuilder("[");
        for (int i = 0; i < cells; i++)
        {
            bool green = i >= (int)(CombatWorld.ReloadWindowLow * cells) && i < (int)System.MathF.Ceiling(CombatWorld.ReloadWindowHigh * cells);
            sb.Append(i < full ? (green ? '▓' : '█') : (green ? '▒' : '·'));
        }
        return sb.Append(']').ToString();
    }

    private string SpecialName(SpecialEffect e)
    {
        for (int i = 0; i < _pool.Count; i++) if (_pool[i].Special == e) return _pool[i].NameKey;
        return e.ToString();
    }
}
