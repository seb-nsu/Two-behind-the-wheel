using System.Collections.Generic;
using System.Linq;
using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Controls;
using ZweiAmSteuer.Core.Audio;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Duel;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Race;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.Race;
using ZweiAmSteuer.Run;
using ZweiAmSteuer.UI;
using NVec2 = System.Numerics.Vector2;

namespace ZweiAmSteuer.Duel;

/// <summary>
/// Duell und Wettkampf (GDD 12.1, 07.12.2026): Auswahl (1:1 oder 2:2, Wagen je Team, Gegner Mensch oder Computer),
/// Duell auf dem Strandparkplatz, Ergebnis. Die Spiellogik steckt in <see cref="DuelSimulation"/> (core); dieser Knoten
/// liest die Geräte, verteilt die Plätze und zeigt alles an. Plätze ohne Gerät übernimmt ein Computer.
/// <para>1:1: Gerät 1 steuert Team A allein, Gerät 2 Team B allein (Solo-Doppelsteuerung). 2:2: Geräte 1 und 2 sind
/// Fahrer und Schütze von Team A, Geräte 3 und 4 von Team B. Mit nur zwei Geräten spielt das Koop-Paar gegen ein
/// Computer-Team. Online (1:1 und 2:2, je Rechner ein Team) siehe <c>DuelMain.Net.cs</c>.</para>
/// </summary>
public partial class DuelMain : Node3D
{
    private const float Dt = 1f / 60f;

    private enum Screen { Select, Duel, Results }
    private enum Row { Format, Opponent, CarA, CarB, Start }

    // Statisch: Die Wahl übersteht „Nochmal“ und den Weg über das Hauptmenü.
    private static DuelFormat s_format = DuelFormat.OneVsOne;
    private static bool s_vsComputer;
    private static VehicleKind s_carA = VehicleKind.IceCreamTruck;
    private static VehicleKind s_carB = VehicleKind.GarbageTruck;

    private Screen _screen = Screen.Select;
    private Row _row = Row.Start;
    private bool _paused;
    private readonly List<InputDevice> _devices = new();
    private Camera3D _camera = null!;
    private Sfx _sfx = null!;
    private Node3D? _world;
    private DuelArenaView? _arena;
    private DuelSimulation? _sim;
    private readonly RaceCarView[] _cars = new RaceCarView[2];
    private readonly DuelBot[] _bots = new DuelBot[2];
    private readonly bool[] _botDrives = new bool[2];
    private readonly bool[] _botShoots = new bool[2];
    /// <summary>Gerät je Platz: [Team, 0 = Fahrer / 1 = Schütze], null = Computer. Im 1:1 macht der Fahrer beides.</summary>
    private readonly InputDevice?[,] _seats = new InputDevice?[2, 2];
    private readonly DuelControls[] _controls = new DuelControls[2];
    private float _shake;
    private bool _resultShown;

    // HUD
    private CanvasLayer _hud = null!;
    private Label _score = null!;
    private Label _teamA = null!;
    private Label _teamB = null!;
    private Label _banner = null!;
    private Label _help = null!;
    private Label _screenText = null!;
    private ColorRect _dim = null!;
    private double _bannerTime;

    // Testlauf (--duell-test) und Bilder (--duell-bilder=ordner)
    private bool _test;
    private int _stepsPerFrame = 1;
    private readonly Dictionary<DuelEventKind, int> _eventCounts = new();
    private string? _shotDir;
    private int _shotIndex;
    private static readonly float[] ShotTimes = { 2f, 20f, 45f, 75f };

    public DuelSimulation? Simulation => _sim;

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        InputActions.Register(args.Contains("--testtasten"));
        _test = args.Contains("--duell-test");
        _texte = _test && args.Contains("--texte");
        // --wagen=NAME und --wagen-b=NAME wählen die Wagen für Test und Bilder (sonst Eiswagen gegen Müllwagen).
        if (args.FirstOrDefault(a => a.StartsWith("--wagen=")) is { } wa) s_carA = Vehicles.Parse(wa["--wagen=".Length..]);
        if (args.FirstOrDefault(a => a.StartsWith("--wagen-b=")) is { } wb) s_carB = Vehicles.Parse(wb["--wagen-b=".Length..]);
        _netTest = args.Any(a => a.StartsWith("--duell-netz"));
        if (_test || _netTest || args.Any(a => a.StartsWith("--duell-bilder")))
            Loc.Init(args.FirstOrDefault(a => a.StartsWith("--lang="))?.Substring("--lang=".Length) ?? "de");
        if (_test)
        {
            _stepsPerFrame = 8;
            s_format = args.Contains("--zwei-gegen-zwei") ? DuelFormat.TwoVsTwo : DuelFormat.OneVsOne;
        }

        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky,
            Sky = new Sky { SkyMaterial = new ProceduralSkyMaterial { SkyTopColor = new Color(0.35f, 0.65f, 0.95f), SkyHorizonColor = new Color(0.8f, 0.9f, 0.98f), GroundHorizonColor = new Color(0.8f, 0.9f, 0.98f) } },
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.72f, 0.75f, 0.85f),
            AmbientLightEnergy = 0.65f,
        };
        AddChild(new WorldEnvironment { Environment = env });
        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-55, 25, 0), LightEnergy = 0.95f, ShadowEnabled = true, DirectionalShadowMaxDistance = 160f });
        _camera = new Camera3D { Name = "Kamera", Fov = 55f, Far = 600f, Current = true, Position = new Vector3(0, 70, 45) };
        AddChild(_camera);
        _camera.LookAt(Vector3.Zero);
        _sfx = new Sfx { Name = "Sfx" };
        AddChild(_sfx);
        BuildHud();

        AssignDevices();
        Input.JoyConnectionChanged += OnJoyChanged;
        if (Game.Current?.Music is { } music)
        {
            music.Biome = MusicCatalog.Duel;
            music.Source = MusicNow;
        }

        if (args.FirstOrDefault(a => a.StartsWith("--duell-bilder")) is { } b)
        {
            _shotDir = ProjectSettings.GlobalizePath(b.Contains('=') ? b[(b.IndexOf('=') + 1)..] : "user://duell-bilder");
            DirAccess.MakeDirRecursiveAbsolute(_shotDir);
            _stepsPerFrame = 2;
        }
        if (_test) StartDuel();
        else if (!NetReady())
        {
            ShowSelect();
            if (_netTest) StartNetTest(args);
        }
    }

    public override void _ExitTree()
    {
        Input.JoyConnectionChanged -= OnJoyChanged;
        if (Game.Current?.Music is { } music && music.Source == MusicNow) music.Source = null;
    }

    private MusicState MusicNow() => new(
        InMenu: _screen == Screen.Select,
        Stage: _sim == null ? 1 : Mathf.Clamp(1 + (int)((DuelSimulation.MatchLength - _sim.TimeLeft) / 80f), 1, 3),
        FinalSprint: _sim != null && _sim.TimeLeft < 60f && _sim.Phase == DuelPhase.Running,
        Finished: _screen == Screen.Results,
        Paused: _paused);

    // ---------- Geräte und Plätze ----------

    private void AssignDevices()
    {
        _devices.Clear();
        foreach (int pad in Pads.Source.Connected()) _devices.Add(InputDevice.Pad(pad));
        _devices.Add(InputDevice.KeyboardMouse);
        if (_screen == Screen.Select) RefreshSelect();
    }

    private void OnJoyChanged(long device, bool connected) => AssignDevices();

    /// <summary>Plätze nach Format und Geräten verteilen; fehlende übernimmt der Computer.</summary>
    private void AssignSeats()
    {
        for (int t = 0; t < 2; t++) for (int r = 0; r < 2; r++) _seats[t, r] = null;
        bool test = _test || _netTest || _shotDir != null;
        if (test) return;
        InputDevice? Dev(int i) => i < _devices.Count ? _devices[i] : null;
        if (s_format == DuelFormat.OneVsOne)
        {
            _seats[0, 0] = Dev(0);
            if (!s_vsComputer && !s_online) _seats[1, 0] = Dev(1);
        }
        else
        {
            _seats[0, 0] = Dev(0);
            _seats[0, 1] = Dev(1);
            if (!s_vsComputer && !s_online)
            {
                _seats[1, 0] = Dev(2);
                _seats[1, 1] = Dev(3);
            }
        }
    }

    /// <summary>Menschen an diesem Rechner; online sitzt die Gegenseite am anderen Rechner.</summary>
    private int HumansNeeded => s_format == DuelFormat.OneVsOne ? (s_vsComputer || s_online ? 1 : 2) : (s_vsComputer || s_online ? 2 : 4);

    // ---------- Bildschirme ----------

    private void ShowSelect()
    {
        _screen = Screen.Select;
        ClearWorld();
        RefreshSelect();
    }

    private void RefreshSelect()
    {
        if (_screenText == null) return;
        string Mark(Row r) => r == _row ? "▶  " : "     ";
        var sb = new System.Text.StringBuilder();
        sb.Append(Loc.T("DUEL_SELECT_TITLE")).Append("\n\n");
        sb.Append(Mark(Row.Format)).Append(Loc.F("DUEL_ROW_FORMAT", Loc.T(s_format == DuelFormat.OneVsOne ? "DUEL_FORMAT_1V1" : "DUEL_FORMAT_2V2"))).Append('\n');
        sb.Append(Mark(Row.Opponent)).Append(Loc.F("DUEL_ROW_OPPONENT", Loc.T(s_online ? "DUEL_OPP_ONLINE" : s_vsComputer ? "DUEL_OPP_COMPUTER" : "DUEL_OPP_HUMAN"))).Append('\n');
        sb.Append(Mark(Row.CarA)).Append(Loc.F("DUEL_ROW_CAR_A", Loc.T(Vehicles.NameKey(s_carA)))).Append('\n');
        sb.Append(Mark(Row.CarB)).Append(Loc.F("DUEL_ROW_CAR_B", Loc.T(Vehicles.NameKey(s_carB)))).Append('\n');
        sb.Append(Mark(Row.Start)).Append(Loc.T("DUEL_ROW_START")).Append("\n\n");
        int humans = System.Math.Min(HumansNeeded, _devices.Count);
        sb.Append(Loc.F("DUEL_DEVICES", _devices.Count, HumansNeeded)).Append('\n');
        if (humans < HumansNeeded) sb.Append(Loc.T("DUEL_BOTS_FILL")).Append('\n');
        string rules = s_format == DuelFormat.OneVsOne ? "DUEL_RULES_1V1" : s_online ? "DUEL_RULES_2V2_ONLINE" : "DUEL_RULES_2V2";
        sb.Append('\n').Append(Loc.T(rules)).Append('\n');
        sb.Append(Loc.T("DUEL_RULES")).Append("\n\n");
        sb.Append(Loc.T("DUEL_SELECT_KEYS"));
        ShowScreen(sb.ToString());
    }

    /// <summary>Alle sieben Wagen (10.12.2026), Links/Rechts blättert in beide Richtungen.</summary>
    private static VehicleKind NextDuelCar(VehicleKind k, int dir)
    {
        int i = System.Array.IndexOf(Vehicles.All, k);
        int n = Vehicles.All.Length;
        return Vehicles.All[((i < 0 ? 0 : i) + (dir < 0 ? -1 : 1) + n) % n];
    }

    private void ChangeRow(int dir)
    {
        switch (_row)
        {
            case Row.Format: s_format = s_format == DuelFormat.OneVsOne ? DuelFormat.TwoVsTwo : DuelFormat.OneVsOne; break;
            // Computer → Mensch (am selben Rechner) → online (dieser Rechner hostet; 2:2 je Rechner ein Team) → Computer.
            case Row.Opponent:
                if (s_online) { s_online = false; s_vsComputer = true; }
                else if (s_vsComputer) s_vsComputer = false;
                else s_online = true;
                break;
            case Row.CarA: s_carA = NextDuelCar(s_carA, dir); break;
            case Row.CarB: s_carB = NextDuelCar(s_carB, dir); break;
            case Row.Start: if (dir == 0) { StartOrHost(); return; } break;
        }
        _sfx.Play(SfxId.CardLock);
        RefreshSelect();
    }

    private void StartDuel()
    {
        ClearWorld();
        _screen = Screen.Duel;
        _paused = false;
        _resultShown = false;
        _eventCounts.Clear();
        if (_net == NetRole.Host) { _netTick = 0; _remote.Reset(); _netEvents.Clear(); }
        AssignSeats();
        uint seed = _test || _shotDir != null ? 42u : (uint)(Time.GetTicksUsec() & 0xFFFFFF) | 1u;
        var sim = new DuelSimulation(s_format, s_carA, s_carB, seed);
        _sim = sim;
        sim.Event += OnDuelEvent;
        for (int t = 0; t < 2; t++)
        {
            var driver = _seats[t, 0];
            var gunner = s_format == DuelFormat.OneVsOne ? driver : _seats[t, 1];
            // Online steuert das Team am anderen Rechner kein Computer von hier (der Gast rechnet ohnehin nicht).
            bool remote = _net == NetRole.Guest || (_net == NetRole.Host && t == 1);
            _botDrives[t] = driver == null && !remote;
            _botShoots[t] = gunner == null && !remote;
            _bots[t] = new DuelBot(seed * 7u + (uint)t, 0.95f) { Drives = _botDrives[t], Shoots = _botShoots[t] };
            // Solo (1:1) und Computer-Schützen wechseln die Sorte von selbst; der Mensch kann trotzdem von Hand wählen.
            sim.Cars[t].AutoFlavor = s_format == DuelFormat.OneVsOne || gunner == null;
        }

        _world = new Node3D { Name = "Welt" };
        AddChild(_world);
        _arena = new DuelArenaView { Name = "Arena" };
        _world.AddChild(_arena);
        _arena.Build(sim);
        for (int t = 0; t < 2; t++)
        {
            var kind = sim.Cars[t].Kind;
            var spec = RaceVehicles.Get(RaceIdOf(kind));
            var (body, turret, pivot) = ZweiAmSteuer.Vehicle.VehicleController.ModelFiles(kind);
            _cars[t] = RaceCarView.CreateWithModel(spec, TeamTag(t), t == 0 ? DuelArenaView.TeamA : DuelArenaView.TeamB, body, turret, pivot);
            _world.AddChild(_cars[t]);
        }
        ShowScreen(null);
        _help.Text = Loc.T(s_format == DuelFormat.OneVsOne ? "DUEL_HELP_1V1" : "DUEL_HELP_2V2");
        SyncViews(0f, snap: true);
    }

    /// <summary>Rennwerte nur für Radius, Schild und Greybox-Rückfall; der Fahrschulwagen nimmt die des Eiswagens.</summary>
    private static RaceVehicleId RaceIdOf(VehicleKind k) => k switch
    {
        VehicleKind.GarbageTruck => RaceVehicleId.GarbageTruck,
        VehicleKind.LawnTractor => RaceVehicleId.Mower,
        VehicleKind.WeddingLimo => RaceVehicleId.Limousine,
        VehicleKind.PizzaScooter => RaceVehicleId.PizzaScooter,
        VehicleKind.FireEngine => RaceVehicleId.FireEngine,
        _ => RaceVehicleId.IceCream,
    };

    private string TeamTag(int t)
    {
        bool bot = _botDrives[t] && _botShoots[t];
        string team = Loc.T(t == 0 ? "DUEL_TEAM_A" : "DUEL_TEAM_B");
        return bot ? $"{team} ({Loc.T("DUEL_OPP_COMPUTER")})" : team;
    }

    private void ClearWorld()
    {
        if (_sim != null) _sim.Event -= OnDuelEvent;
        _sim = null;
        _arena = null;
        if (_world == null) return;
        RemoveChild(_world);
        _world.QueueFree();
        _world = null;
    }

    private void ShowResults()
    {
        _screen = Screen.Results;
        var sim = _sim!;
        var sb = new System.Text.StringBuilder();
        string head = sim.Winner < 0 ? Loc.T("DUEL_RESULT_DRAW")
            : Loc.F(sim.EndedByWreck ? "DUEL_RESULT_WRECK" : "DUEL_RESULT_POINTS", Loc.T(sim.Winner == 0 ? "DUEL_TEAM_A" : "DUEL_TEAM_B"));
        sb.Append(head).Append("\n\n");
        for (int t = 0; t < 2; t++)
        {
            var c = sim.Cars[t];
            sb.Append(TeamTag(t)).Append(" · ").Append(Loc.T(Vehicles.NameKey(c.Kind))).Append('\n');
            sb.Append(Loc.F("DUEL_RESULT_LINE", c.Score, c.Kills, c.Served, c.Delivered, (int)c.DamageDealt, c.Steals, c.OilDrops, c.Bells)).Append("\n\n");
        }
        sb.Append(Loc.T("DUEL_RESULT_KEYS"));
        ShowScreen(sb.ToString());
        _sfx.Play(SfxId.RunDone);
    }

    private void BackToMenu()
    {
        Game.DuelMode = false;
        Game.Restart(this);
    }

    // ---------- Menü-Eingaben ----------

    public override void _UnhandledInput(InputEvent e)
    {
        switch (_screen)
        {
            case Screen.Select:
                // Beim Warten auf die Gegenseite steht die Wahl fest (das Welcome ist schon gepackt).
                if (_hosting) { if (e.IsActionPressed("ui_cancel")) { Handled(); NetLeave(); RefreshSelect(); } break; }
                if (e.IsActionPressed("ui_up")) { _row = (Row)(((int)_row + 4) % 5); RefreshSelect(); Handled(); }
                else if (e.IsActionPressed("ui_down")) { _row = (Row)(((int)_row + 1) % 5); RefreshSelect(); Handled(); }
                else if (e.IsActionPressed("ui_left") || e.IsActionPressed("ui_right")) { Handled(); ChangeRow(e.IsActionPressed("ui_left") ? -1 : 1); }
                else if (e.IsActionPressed("ui_accept")) { Handled(); if (_row == Row.Start) StartOrHost(); else ChangeRow(1); }
                else if (e.IsActionPressed("ui_cancel")) { Handled(); BackToMenu(); }
                break;
            case Screen.Results:
                if (e.IsActionPressed("ui_accept")) { Handled(); if (_net != NetRole.None) NetRematch(); else StartDuel(); }
                else if (InputActions.Pressed(e, InputActions.ToMenu)) { Handled(); NetLeave(); BackToMenu(); }
                else if (e.IsActionPressed("ui_cancel")) { Handled(); NetLeave(); ShowSelect(); }
                break;
            case Screen.Duel:
                // Online steht das Duell nicht still: Esc beendet die Verbindung und führt zur Auswahl.
                if (_net != NetRole.None && e.IsActionPressed("ui_cancel")) { Handled(); NetLeave(); ShowSelect(); }
                else if (_net != NetRole.None) break;
                else if (InputActions.Pressed(e, InputActions.Pause))
                {
                    Handled();
                    _paused = !_paused;
                    ShowScreen(_paused ? Loc.T("DUEL_PAUSE") : null);
                }
                else if (_paused && InputActions.Pressed(e, InputActions.ToMenu)) { Handled(); BackToMenu(); }
                else if (_paused && InputActions.Pressed(e, InputActions.Restart)) { Handled(); StartDuel(); }
                else if (_paused && e.IsActionPressed("ui_cancel")) { Handled(); ShowSelect(); }
                break;
        }
    }

    private void Handled() => GetViewport().SetInputAsHandled();

    // ---------- Duell ----------

    public override void _PhysicsProcess(double delta)
    {
        if (_shotDir != null) Shots();
        if (_sweep != null) SweepFrame();
        if (NetFrame((float)delta)) return;
        if (_screen == Screen.Select || _sim == null) return;
        var sim = _sim;
        if (!_paused && _screen == Screen.Duel)
        {
            for (int k = 0; k < _stepsPerFrame && sim.Phase != DuelPhase.Finished; k++)
            {
                for (int t = 0; t < 2; t++) _controls[t] = ControlsFor(sim, t);
                sim.Step(_controls, Dt);
            }
            if (sim.Phase == DuelPhase.Finished && !_resultShown)
            {
                _resultShown = true;
                GetTree().CreateTimer(_test ? 0.1 : 2.0).Timeout += () => { if (IsInsideTree() && _sim == sim) ShowResults(); };
            }
        }
        SyncViews((float)delta, snap: false);
        UpdateHud(sim, delta);
        if (_net == NetRole.Host) { _netTick++; HostSend(); if (_netTest) NetTestCheck(sim); }
        if (_test) TestCheck(sim);
    }

    /// <summary>Steuerung eines Teams: Mensch-Plätze vom Gerät, der Rest vom Computer (2:2 auch gemischt).</summary>
    private DuelControls ControlsFor(DuelSimulation sim, int t)
    {
        if (_net == NetRole.Host && t == 1) return RemoteControls(sim.Cars[t]);
        var bot = _botDrives[t] || _botShoots[t] ? _bots[t].Decide(sim, t, Dt) : default;
        var car = sim.Cars[t];
        bool solo = s_format == DuelFormat.OneVsOne;
        var drive = _botDrives[t] ? bot.Drive : ReadDriver(_seats[t, 0]!.Value, solo);
        if (_botShoots[t]) return bot with { Drive = drive };
        var gunDev = solo ? _seats[t, 0]!.Value : _seats[t, 1]!.Value;
        return ReadGunner(gunDev, car, solo) with { Drive = drive };
    }

    private static DriverControls ReadDriver(InputDevice d, bool solo)
    {
        if (d.Kind == InputDeviceKind.Gamepad)
        {
            int id = d.JoyId;
            float steer = Pads.Source.Axis(id, JoyAxis.LeftX);
            if (Mathf.Abs(steer) < 0.15f) steer = 0f;
            float brake = Pads.Source.Axis(id, JoyAxis.TriggerLeft);
            // Solo (GDD 12): Auto-Gas wie in der Schicht (LT lupft erst, dann bremst er), der rechte Trigger feuert.
            float gas = Pads.Source.Axis(id, JoyAxis.TriggerRight);
            if (solo) (gas, brake) = ZweiAmSteuer.Core.Input.ControlInterpreter.AutoThrottle(brake);
            bool drift = Pads.Source.Button(id, JoyButton.LeftShoulder) || (!solo && Pads.Source.Button(id, JoyButton.A));
            return new DriverControls(steer, gas, brake, drift, false);
        }
        float x = Key(Godot.Key.D) - Key(Godot.Key.A);
        bool kDrift = Input.IsPhysicalKeyPressed(Godot.Key.Space) || Input.IsPhysicalKeyPressed(Godot.Key.Shift);
        return new DriverControls(x, Key(Godot.Key.W), Key(Godot.Key.S), kDrift, false);
    }

    /// <summary>Schütze: zielen, feuern, Haken, Ölspur, Lockvogel-Bimmel, Sorte. Gamepad zielt mit dem rechten Stick (2:2 auch links).</summary>
    private DuelControls ReadGunner(InputDevice d, DuelCar car, bool solo)
    {
        if (d.Kind == InputDeviceKind.Gamepad)
        {
            int id = d.JoyId;
            var stick = new Vector2(Pads.Source.Axis(id, JoyAxis.RightX), Pads.Source.Axis(id, JoyAxis.RightY));
            if (!solo && stick.Length() < 0.3f) stick = new Vector2(Pads.Source.Axis(id, JoyAxis.LeftX), Pads.Source.Axis(id, JoyAxis.LeftY));
            // Kamera schaut von Süden: Stick nach oben = −Z in der Welt.
            var aim = stick.Length() < 0.3f ? car.Position + car.Forward * 10f : car.Position + new NVec2(stick.X, stick.Y) * 14f;
            bool fire = Pads.Source.Axis(id, JoyAxis.TriggerRight) > 0.5f;
            return new DuelControls(default, aim, fire, Pads.Source.Button(id, JoyButton.RightShoulder), Pads.Source.Button(id, JoyButton.Y),
                Pads.Source.Button(id, JoyButton.X), Pads.Source.Button(id, JoyButton.DpadRight) || Pads.Source.Button(id, JoyButton.DpadUp),
                Pads.Source.Button(id, JoyButton.B));
        }
        var mouse = GetViewport().GetMousePosition();
        var origin = _camera.ProjectRayOrigin(mouse);
        var dir = _camera.ProjectRayNormal(mouse);
        NVec2 mAim = car.Position + car.Forward * 10f;
        if (dir.Y < -0.01f)
        {
            var hit = origin + dir * (-origin.Y / dir.Y);
            mAim = new NVec2(hit.X, hit.Z);
        }
        return new DuelControls(default, mAim, Input.IsMouseButtonPressed(MouseButton.Left), Input.IsMouseButtonPressed(MouseButton.Right),
            Input.IsPhysicalKeyPressed(Godot.Key.Q), Input.IsPhysicalKeyPressed(Godot.Key.H), Input.IsPhysicalKeyPressed(Godot.Key.E),
            Input.IsPhysicalKeyPressed(Godot.Key.F));
    }

    private static float Key(Godot.Key k) => Input.IsPhysicalKeyPressed(k) ? 1f : 0f;

    private void SyncViews(float delta, bool snap)
    {
        if (_sim == null || _arena == null) return;
        for (int t = 0; t < 2; t++)
        {
            var c = _sim.Cars[t];
            var view = _cars[t];
            view.Position = new Vector3(c.Position.X, c.Wrecked ? -0.3f : 0f, c.Position.Y);
            view.Rotation = new Vector3(c.Wrecked ? 0.25f : 0f, c.Heading + (c.SlipTime > 0f ? 0.3f * Mathf.Sin(_sim.Time * 25f) : 0f), c.Wrecked ? 0.3f : 0f);
        }
        _arena.Sync(_sim, delta, ZoneText(_sim));

        // Gemeinsame Kamera über beiden Wagen, zoomt mit dem Abstand.
        var a = _sim.Cars[0].Position;
        var b = _sim.Cars[1].Position;
        var mid = (a + b) * 0.5f;
        float spread = (a - b).Length();
        float dist = Mathf.Clamp(spread * 0.85f + 22f, 32f, 92f);
        var want = new Vector3(mid.X, dist * 0.82f, mid.Y + dist * 0.55f);
        _camera.Position = snap ? want : _camera.Position.Lerp(want, 1f - Mathf.Exp(-3f * delta));
        _shake = Mathf.Max(0f, _shake - delta * 2f);
        var jitter = new Vector3((float)GD.RandRange(-1, 1), 0, (float)GD.RandRange(-1, 1)) * _shake * 0.5f;
        _camera.LookAt(new Vector3(_camera.Position.X, 0, _camera.Position.Z - dist * 0.55f) + jitter, Vector3.Up);
    }

    private static string ZoneText(DuelSimulation sim)
    {
        if (sim.ZoneBlocked) return Loc.T("DUEL_ZONE_BLOCKED");
        int lead = sim.ZoneProgress[0] >= sim.ZoneProgress[1] ? 0 : 1;
        float p = sim.ZoneProgress[lead];
        return p > 0f ? $"{Loc.T(lead == 0 ? "DUEL_TEAM_A" : "DUEL_TEAM_B")} {Mathf.CeilToInt(DuelSimulation.ZoneHold - p)}" : $"{Loc.T("DUEL_ZONE")} {Mathf.CeilToInt(sim.ZoneTimeLeft)}";
    }

    private void OnDuelEvent(DuelEvent e)
    {
        if (_net == NetRole.Host) _netEvents.Add(e);
        _eventCounts[e.Kind] = _eventCounts.GetValueOrDefault(e.Kind) + 1;
        string Team(int t) => Loc.T(t == 0 ? "DUEL_TEAM_A" : "DUEL_TEAM_B");
        switch (e.Kind)
        {
            case DuelEventKind.CountdownTick: Flash(e.Other.ToString(), 0.9); _sfx.Play(SfxId.TimerTick); break;
            case DuelEventKind.Go: Flash(Loc.T("DUEL_GO"), 1.0); _sfx.Play(SfxId.Horn); break;
            case DuelEventKind.Kill: _sfx.Play(SfxId.Pop); break;
            case DuelEventKind.Served: Flash(Loc.F("DUEL_SERVED", Team(e.Team)), 1.0); _sfx.Play(SfxId.CardLock); break;
            case DuelEventKind.RamHit: _shake = 1f; _sfx.Play(SfxId.RamHit); break;
            case DuelEventKind.ShotHit: _shake = Mathf.Max(_shake, 0.15f); break;
            case DuelEventKind.OilDropped: _sfx.Play(SfxId.Jam); break;
            case DuelEventKind.OilSlip: Flash(Loc.F("DUEL_SLIP", Team(e.Team)), 1.0); break;
            case DuelEventKind.BellRung: _sfx.Play(SfxId.Chime); break;
            case DuelEventKind.Lured: Flash(Loc.F("DUEL_LURED", e.Points, Team(e.Team)), 1.5); break;
            case DuelEventKind.CanisterStolen: Flash(Loc.F("DUEL_STOLEN", Team(e.Team)), 1.2); _sfx.Play(SfxId.Swap); break;
            case DuelEventKind.ZoneOpened: Flash(Loc.T("DUEL_ZONE_OPEN"), 2.0); _sfx.Play(SfxId.StopOpen); break;
            case DuelEventKind.ZoneBlocked: Flash(Loc.T("DUEL_ZONE_BLOCKED"), 1.2); break;
            case DuelEventKind.Delivered: Flash(Loc.F("DUEL_DELIVERED", Team(e.Team)), 2.0); _sfx.Play(SfxId.Delivered); break;
            case DuelEventKind.Wrecked: Flash(Loc.F("DUEL_WRECKED", Team(e.Team)), 3.0); _sfx.Play(SfxId.Explosion); _shake = 1.5f; break;
            case DuelEventKind.FinalMinute: Flash(Loc.T("DUEL_FINAL_MINUTE"), 2.0); break;
            case DuelEventKind.TimeUp: Flash(Loc.T("DUEL_TIME_UP"), 2.0); break;
            case DuelEventKind.SpecialFired: Flash(Loc.F("DUEL_SPECIAL_FIRED", Team(e.Team)), 1.2); _sfx.Play(SfxId.Special); break;
            case DuelEventKind.SpecialHit: Flash(Loc.F("DUEL_SPECIAL_HIT", Team(e.Team)), 1.2); _sfx.Play(SfxId.Explosion); _shake = Mathf.Max(_shake, 0.8f); break;
        }
    }

    // ---------- HUD ----------

    private void BuildHud()
    {
        _hud = new CanvasLayer { Name = "DuellHud", Layer = 5 };
        AddChild(_hud);
        _score = MakeLabel(new Vector2(0, 6), 30, new Color(1f, 0.97f, 0.85f), HorizontalAlignment.Center, 960f);
        _teamA = MakeLabel(new Vector2(14, 8), 13, DuelArenaView.TeamA, HorizontalAlignment.Left, 320f);
        _teamB = MakeLabel(new Vector2(626, 8), 13, DuelArenaView.TeamB, HorizontalAlignment.Right, 320f);
        _banner = MakeLabel(new Vector2(0, 170), 30, new Color(1f, 0.95f, 0.5f), HorizontalAlignment.Center, 960f);
        _help = MakeLabel(new Vector2(20, 512), 11, new Color(0.9f, 0.9f, 0.9f), HorizontalAlignment.Center, 920f);
        _help.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _dim = new ColorRect { Color = new Color(0.08f, 0.06f, 0.12f, 0.82f), Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _dim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _hud.AddChild(_dim);
        _screenText = MakeLabel(new Vector2(40, 50), 15, Colors.White, HorizontalAlignment.Center, 880f);
        _screenText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _screenText.MoveToFront();
    }

    private Label MakeLabel(Vector2 pos, int size, Color color, HorizontalAlignment align, float width)
    {
        var l = new Label { Position = pos, Size = new Vector2(width, 0), HorizontalAlignment = align, MouseFilter = Control.MouseFilterEnum.Ignore };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", color);
        l.AddThemeColorOverride("font_outline_color", new Color(0.08f, 0.06f, 0.12f));
        l.AddThemeConstantOverride("outline_size", 5);
        _hud.AddChild(l);
        return l;
    }

    private void ShowScreen(string? text)
    {
        _dim.Visible = text != null;
        _screenText.Visible = text != null;
        _screenText.Text = text ?? "";
        bool playing = text == null && _screen == Screen.Duel;
        _score.Visible = _teamA.Visible = _teamB.Visible = _help.Visible = playing || _paused;
    }

    private void Flash(string text, double seconds)
    {
        _banner.Text = text;
        _bannerTime = seconds;
    }

    private void UpdateHud(DuelSimulation sim, double delta)
    {
        int left = Mathf.CeilToInt(sim.Phase == DuelPhase.Countdown ? DuelSimulation.MatchLength : sim.TimeLeft);
        _score.Text = $"{sim.Cars[0].Score}  :  {sim.Cars[1].Score}\n{left / 60}:{left % 60:00}";
        _teamA.Text = TeamText(sim, 0);
        _teamB.Text = TeamText(sim, 1);
        if (_bannerTime > 0) { _bannerTime -= delta; if (_bannerTime <= 0) _banner.Text = ""; }
    }

    private string TeamText(DuelSimulation sim, int t)
    {
        var c = sim.Cars[t];
        string Cd(float v) => v <= 0f ? "✓" : $"{Mathf.CeilToInt(v)}";
        return $"{TeamTag(t)}\n{Loc.T(Vehicles.NameKey(c.Kind))}\n" +
               Loc.F("DUEL_HUD_CAR", Mathf.CeilToInt(c.Hp), Mathf.RoundToInt(c.Fuel * 100f), Loc.T(HudPresenter.FlavorKey(c.Flavor))) + "\n" +
               Loc.F("DUEL_HUD_TOOLS", Cd(c.OilCooldown), Cd(c.BellCooldown), Cd(c.HookCooldown)) + "\n" +
               Loc.F("HUD_" + SpecialId(c.Special), c.SpecialReady ? Loc.T("DUEL_SPECIAL_READY") : $"{c.SpecialCharge * 100f:0} %");
    }

    /// <summary>Textschlüssel-Teil der Sonderwaffe (wie in der Schicht: HUD_PRESS, HUD_CONES …).</summary>
    private static string SpecialId(VehicleSpecialWeapon w) => w switch
    {
        VehicleSpecialWeapon.Press => "PRESS",
        VehicleSpecialWeapon.HayBale => "HAYBALE",
        VehicleSpecialWeapon.Bouquet => "BOUQUET",
        VehicleSpecialWeapon.FamilyPizza => "FAMILYPIZZA",
        VehicleSpecialWeapon.Foam => "FOAM",
        VehicleSpecialWeapon.Cones => "CONES",
        _ => "ICEBALL",
    };

    // ---------- Testlauf und Bilder ----------

    private void TestCheck(DuelSimulation sim)
    {
        if (_screen != Screen.Results) return;
        var missing = TextKeys().Where(k => !Loc.Has(k)).ToList();
        var errors = new List<string>();
        if (missing.Count > 0) errors.Add("Texte fehlen: " + string.Join(", ", missing));
        if (_eventCounts.GetValueOrDefault(DuelEventKind.Go) != 1) errors.Add("kein Start");
        if (_eventCounts.GetValueOrDefault(DuelEventKind.Kill) < 5) errors.Add("kaum Zwerge erledigt");
        if (_eventCounts.GetValueOrDefault(DuelEventKind.ShotHit) == 0) errors.Add("kein Treffer am Gegner");
        if (_eventCounts.GetValueOrDefault(DuelEventKind.SpecialFired) == 0) errors.Add("keine Sonderwaffe gezündet");
        if (sim.Cars.Sum(c => c.Served) == 0) errors.Add("kein Kunde bedient");
        if (_cars.Any(c => c == null || !c.IsInsideTree())) errors.Add("Wagen fehlen im Bild");
        string summary = $"{s_format}, {(sim.EndedByWreck ? "Wrack" : "Zeit")}, Sieger {sim.Winner}, Punkte {sim.Cars[0].Score}:{sim.Cars[1].Score}, " +
                         $"Dauer {sim.Time - DuelSimulation.CountdownLength:0} s, Zwerge {sim.TotalKills}, Kunden {sim.Cars.Sum(c => c.Served)}, " +
                         $"Öl {sim.Cars.Sum(c => c.OilDrops)}, Bimmel {sim.Cars.Sum(c => c.Bells)}, geklaut {sim.Cars.Sum(c => c.Steals)}, " +
                         $"Wagen {sim.Cars[0].Kind}/{sim.Cars[1].Kind}, Sonderwaffen {sim.Cars.Sum(c => c.Specials)}";
        if (errors.Count == 0 && _texte) { _test = false; StartTextSweep(summary); return; }
        if (errors.Count == 0) GD.Print("DUELL-TEST OK: " + summary);
        else GD.PrintErr("DUELL-TEST FEHLER: " + string.Join("; ", errors) + " (" + summary + ")");
        GetTree().Quit(errors.Count == 0 ? 0 : 1);
        _test = false;
    }

    private void Shots()
    {
        void Save(string name) => GetViewport().GetTexture().GetImage().SavePng($"{_shotDir}/{_shotIndex++:00}_{name}.png");
        if (_screen == Screen.Select)
        {
            if (_shotIndex == 0 && Engine.GetPhysicsFrames() > 20) { Save("auswahl"); StartDuel(); }
            return;
        }
        if (_sim == null) return;
        int k = _shotIndex - 1;
        if (k < ShotTimes.Length && _sim.Time >= ShotTimes[k] + DuelSimulation.CountdownLength) Save($"duell_{ShotTimes[k]:00}s");
        if (_shotIndex - 1 >= ShotTimes.Length || _screen == Screen.Results) { Save("ende"); GetTree().Quit(); _shotDir = null; }
    }

    /// <summary>Alle Textschlüssel des Duells (für Test und <c>TextTests</c>).</summary>
    public static IEnumerable<string> TextKeys() => new[]
    {
        "MENU_DUEL", "DUEL_SELECT_TITLE", "DUEL_ROW_FORMAT", "DUEL_FORMAT_1V1", "DUEL_FORMAT_2V2", "DUEL_ROW_OPPONENT", "DUEL_OPP_COMPUTER",
        "DUEL_OPP_HUMAN", "DUEL_ROW_CAR_A", "DUEL_ROW_CAR_B", "DUEL_ROW_START", "DUEL_DEVICES", "DUEL_BOTS_FILL", "DUEL_RULES_1V1",
        "DUEL_RULES_2V2", "DUEL_RULES", "DUEL_SELECT_KEYS", "DUEL_HELP_1V1", "DUEL_HELP_2V2", "DUEL_TEAM_A", "DUEL_TEAM_B",
        "DUEL_RESULT_DRAW", "DUEL_RESULT_WRECK", "DUEL_RESULT_POINTS", "DUEL_RESULT_LINE", "DUEL_RESULT_KEYS", "DUEL_PAUSE",
        "DUEL_ZONE", "DUEL_ZONE_BLOCKED", "DUEL_ZONE_OPEN", "DUEL_GO", "DUEL_SERVED", "DUEL_SLIP", "DUEL_LURED", "DUEL_STOLEN",
        "DUEL_DELIVERED", "DUEL_WRECKED", "DUEL_FINAL_MINUTE", "DUEL_TIME_UP", "DUEL_HUD_CAR", "DUEL_HUD_TOOLS",
        "DUEL_SPECIAL_READY", "DUEL_SPECIAL_FIRED", "DUEL_SPECIAL_HIT", "DUEL_OPP_ONLINE", "DUEL_ONLINE_CANCEL", "DUEL_RULES_2V2_ONLINE",
    };
}
