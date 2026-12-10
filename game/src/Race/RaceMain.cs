using System.Collections.Generic;
using System.Linq;
using Godot;
using ZweiAmSteuer.Audio;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Controls;
using ZweiAmSteuer.Core.Audio;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Race;
using ZweiAmSteuer.Run;
using ZweiAmSteuer.UI;
using ZweiAmSteuer.World;
using NVec2 = System.Numerics.Vector2;

namespace ZweiAmSteuer.Race;

/// <summary>
/// Rennmodus (GDD 12.2): Wagenwahl, Rennen gegen fünf Computer-Wagen, Ergebnis. Die ganze Spiellogik steckt in
/// <see cref="RaceSimulation"/> (core); dieser Knoten liest die Geräte, treibt Bots und Simulation mit 60 Hz und zeigt
/// alles an. Zu zweit sitzen beide im selben Wagen wie im Koop: Spieler 1 fährt, Spieler 2 wirft Sonderkarten und
/// feuert die Sonderwaffe. Allein macht einer beides. <see cref="Game"/> hängt diesen Knoten statt <c>Main.tscn</c> ein.
/// </summary>
public partial class RaceMain : Node3D
{
    private const float Dt = 1f / 60f;

    private enum Screen { Select, Race, Results }

    // Statisch: Die Wahl übersteht „Nochmal“ und den Weg über das Hauptmenü.
    private static RaceVehicleId s_vehicle = RaceVehicleId.IceCream;
    private static RaceTrackId s_track = RaceTrackId.Promenade;

    private Screen _screen = Screen.Select;
    private bool _paused;
    private bool _solo;
    private readonly InputDevice[] _devices = new InputDevice[2];
    private RaceHud _hud = null!;
    private Sfx _sfx = null!;
    private Camera3D _camera = null!;
    private ProceduralSkyMaterial _sky = null!;
    private Node3D? _world;
    private RaceSimulation? _sim;
    private RaceTrackView? _trackView;
    private readonly List<RaceCarView> _cars = new();
    private RaceBot[] _bots = System.Array.Empty<RaceBot>();
    private readonly RaceControls[] _controls = new RaceControls[6];
    private float _shake;
    private float _camYaw;
    private float _camHeight;
    private float _camTunnel;
    private bool _resultShown;

    // Testlauf (--renn-test): Autopilot, mehrere Schritte je Bild.
    private bool _test;
    private int _stepsPerFrame = 1;
    private int _testHits;
    private int _testItems;
    private int _testSpecials;
    private int _testShortcuts;
    // Bilder (--renn-bilder=ordner): Wagenwahl und Szenen aus dem Rennen speichern (braucht ein Fenster).
    private string? _shotDir;
    private int _shotFrame;
    private int _shotIndex;
    private int _overviewFrames;
    private static readonly float[] ShotTimes = { 0.5f, 9f, 24f, 41f, 63f };

    public static RaceVehicleId SelectedVehicle => s_vehicle;
    public RaceSimulation? Simulation => _sim;

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        InputActions.Register(args.Contains("--testtasten"));
        _test = args.Contains("--renn-test");
        _texte = _test && args.Contains("--texte");
        if (_test)
        {
            Loc.Init(args.FirstOrDefault(a => a.StartsWith("--lang="))?.Substring("--lang=".Length) ?? "de");
            _stepsPerFrame = 8;
            if (args.FirstOrDefault(a => a.StartsWith("--wagen=")) is { } w && int.TryParse(w["--wagen=".Length..], out int id) && id is >= 0 and < 6)
                s_vehicle = (RaceVehicleId)id;
        }
        // --strecke=NAME (z. B. Harbour, WeddingAvenue) für Spieltest und Bilder.
        if (args.FirstOrDefault(a => a.StartsWith("--strecke=")) is { } tr && System.Enum.TryParse<RaceTrackId>(tr["--strecke=".Length..], true, out var tid) && RaceTracks.IsPlayable(tid))
            s_track = tid;

        _sky = new ProceduralSkyMaterial { SkyTopColor = new Color(0.35f, 0.65f, 0.95f), SkyHorizonColor = new Color(0.75f, 0.88f, 0.98f), GroundHorizonColor = new Color(0.75f, 0.88f, 0.98f) };
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky,
            Sky = new Sky { SkyMaterial = _sky },
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.7f, 0.75f, 0.85f),
            AmbientLightEnergy = 0.6f,
        };
        AddChild(new WorldEnvironment { Environment = env });
        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-50, 30, 0), LightEnergy = 0.95f, ShadowEnabled = true, DirectionalShadowMaxDistance = 120f });
        _camera = new Camera3D { Name = "Kamera", Fov = 62f, Far = 900f, Current = true, Position = new Vector3(0, 40, 40) };
        AddChild(_camera);
        _camera.LookAt(Vector3.Zero);

        _hud = new RaceHud { Name = "RennHud" };
        AddChild(_hud);
        _sfx = new Sfx { Name = "Sfx" };
        AddChild(_sfx);

        AssignDevices();
        Input.JoyConnectionChanged += OnJoyChanged;
        if (Game.Current?.Music is { } music)
        {
            music.Biome = MusicCatalog.ForBiome(1);
            music.Source = MusicNow;
        }

        if (args.FirstOrDefault(a => a.StartsWith("--renn-bilder")) is { } b)
        {
            _shotDir = ProjectSettings.GlobalizePath(b.Contains('=') ? b[(b.IndexOf('=') + 1)..] : "user://renn-bilder");
            DirAccess.MakeDirRecursiveAbsolute(_shotDir);
            _test = false;
            _stepsPerFrame = 2;
        }
        UpdateTrackMood();
        if (_test) StartRace();
        else ShowSelect();
    }

    public override void _ExitTree()
    {
        Input.JoyConnectionChanged -= OnJoyChanged;
        if (Game.Current?.Music is { } music && music.Source == MusicNow) music.Source = null;
    }

    private MusicState MusicNow() => new(
        InMenu: _screen == Screen.Select,
        Stage: _sim == null ? 1 : Mathf.Clamp(_sim.Racers[0].Lap, 1, 3),
        FinalSprint: _sim != null && _sim.Racers[0].Lap >= _sim.Laps && !_sim.Racers[0].Finished,
        Finished: _screen == Screen.Results,
        Paused: _paused);

    // ---------- Geräte ----------

    private void AssignDevices()
    {
        var pads = Pads.Source.Connected();
        if (pads.Length >= 2) { _devices[0] = InputDevice.Pad(pads[0]); _devices[1] = InputDevice.Pad(pads[1]); }
        else if (pads.Length == 1) { _devices[0] = InputDevice.Pad(pads[0]); _devices[1] = InputDevice.KeyboardMouse; }
        else { _devices[0] = InputDevice.KeyboardMouse; _devices[1] = InputDevice.KeyboardMouse; }
        _solo = Main.SoloForced || _devices[0] == _devices[1];
        _hud?.SetHelp(HelpText());
    }

    private void OnJoyChanged(long device, bool connected) => AssignDevices();

    private string HelpText() => Loc.T(_solo ? "RACE_HELP_SOLO" : "RACE_HELP_DUO");

    // ---------- Bildschirme ----------

    private void ShowSelect()
    {
        _screen = Screen.Select;
        ClearWorld();
        _hud.ShowScreen(SelectText());
    }

    private string SelectText()
    {
        var sb = new System.Text.StringBuilder();
        sb.Append(Loc.T("RACE_SELECT_TITLE")).Append("\n");
        sb.Append(Loc.F("RACE_SELECT_TRACK", Loc.T(RaceTracks.NameKey(s_track)))).Append('\n');
        sb.Append(Loc.T(RaceTracks.NameKey(s_track) + "_TEXT")).Append("\n\n");
        foreach (var v in RaceVehicles.All)
        {
            bool sel = v.Id == s_vehicle;
            sb.Append(sel ? "▶  " : "     ").Append(Loc.T(v.NameKey));
            if (v.HomeTrack == s_track) sb.Append("  ★ ").Append(Loc.T("RACE_HOME_HERE"));
            sb.Append('\n');
        }
        var spec = RaceVehicles.Get(s_vehicle);
        sb.Append('\n').Append(Loc.T("RACE_FEEL_" + spec.Key)).Append('\n');
        sb.Append(Loc.T("RACE_LABEL_PERK")).Append(Loc.T(spec.PerkKey)).Append(" – ").Append(Loc.T(spec.PerkKey + "_TEXT")).Append('\n');
        sb.Append(Loc.T("RACE_LABEL_SPECIAL")).Append(Loc.T(spec.SpecialKey)).Append(" – ").Append(Loc.T(spec.SpecialKey + "_TEXT")).Append('\n');
        string home = spec.HomeTrack is { } h ? Loc.T(RaceTracks.NameKey(h)) + (RaceTracks.IsPlayable(h) ? "" : " " + Loc.T("RACE_SOON")) : Loc.T("RACE_HOME_OPEN");
        sb.Append(Loc.T("RACE_LABEL_HOME")).Append(home).Append("\n\n");
        sb.Append(Loc.T(_solo ? "RACE_SEATS_SOLO" : "RACE_SEATS_DUO")).Append('\n');
        sb.Append(Loc.T("RACE_SELECT_KEYS"));
        return sb.ToString();
    }

    private void StartRace()
    {
        ClearWorld();
        _screen = Screen.Race;
        _resultShown = false;
        _paused = false;
        _testShortcuts = 0;
        UpdateTrackMood();
        var ids = new List<RaceVehicleId> { s_vehicle };
        ids.AddRange(RaceVehicles.All.Select(v => v.Id).Where(id => id != s_vehicle));
        uint seed = (uint)(Time.GetTicksUsec() & 0xFFFFFF) | 1u;
        if (_test) seed = 42;
        var sim = new RaceSimulation(RaceTracks.Create(s_track), ids, humans: 1, laps: 3, seed: seed);
        _sim = sim;
        sim.Event += OnRaceEvent;
        _bots = ids.Select((_, i) => new RaceBot(seed * 31u + (uint)i, i == 0 ? 1f : 0.85f + 0.05f * (i % 3))).ToArray();

        _world = new Node3D { Name = "Welt" };
        AddChild(_world);
        _trackView = new RaceTrackView { Name = "Strecke" };
        _world.AddChild(_trackView);
        _trackView.Build(sim);
        _cars.Clear();
        for (int i = 0; i < sim.Racers.Count; i++)
        {
            var r = sim.Racers[i];
            var view = RaceCarView.Create(r.Spec, i == 0 ? Loc.T(_solo ? "RACE_TAG_YOU" : "RACE_TAG_YOU_TWO") : Loc.T(r.Spec.NameKey),
                i == 0 ? new Color(1f, 0.95f, 0.3f) : RaceCarView.ColorOf(r.Spec.Id).Lightened(0.3f));
            _world.AddChild(view);
            _cars.Add(view);
        }
        _hud.InitMap(sim);
        _hud.ShowScreen(null);
        _hud.SetHelp(HelpText());
        _camYaw = sim.Racers[0].Heading;
        SyncViews(0f, snap: true);
    }

    private void ClearWorld()
    {
        if (_sim != null) _sim.Event -= OnRaceEvent;
        _sim = null;
        _cars.Clear();
        _trackView = null;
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
        var me = sim.Racers[0];
        sb.Append(Loc.F("RACE_RESULT_TITLE", me.Place)).Append("\n\n");
        foreach (var r in sim.Order)
        {
            sb.Append(r.Place).Append(".  ").Append(Loc.T(r.Spec.NameKey));
            if (r == me) sb.Append("  ◀");
            sb.Append("   ").Append(RaceHud.FormatTime(r.FinishTime));
            if (r.BestLap > 0f) sb.Append("   ").Append(Loc.F("RACE_BEST_LAP", RaceHud.FormatTime(r.BestLap)));
            sb.Append('\n');
        }
        sb.Append('\n').Append(Loc.T("RACE_RESULT_KEYS"));
        _hud.ShowScreen(sb.ToString());
        _sfx.Play(SfxId.RunDone);
    }

    private void BackToMenu()
    {
        Game.RaceMode = false;
        Game.Restart(this);
    }

    // ---------- Eingaben für Menüs ----------

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, PhysicalKeycode: Godot.Key.F2 } && _screen == Screen.Select)
        {
            Main.SoloForced = !Main.SoloForced;
            AssignDevices();
            _hud.ShowScreen(SelectText());
            return;
        }
        switch (_screen)
        {
            case Screen.Select:
                if (e.IsActionPressed("ui_left")) { Cycle(-1); Handled(); }
                else if (e.IsActionPressed("ui_right")) { Cycle(1); Handled(); }
                else if (e.IsActionPressed("ui_up")) { CycleTrack(-1); Handled(); }
                else if (e.IsActionPressed("ui_down")) { CycleTrack(1); Handled(); }
                else if (e.IsActionPressed("ui_accept")) { Handled(); StartRace(); }
                else if (e.IsActionPressed("ui_cancel")) { Handled(); BackToMenu(); }
                break;
            case Screen.Results:
                if (e.IsActionPressed("ui_accept")) { Handled(); StartRace(); }
                else if (InputActions.Pressed(e, InputActions.ToMenu)) { Handled(); BackToMenu(); }
                else if (e.IsActionPressed("ui_cancel")) { Handled(); ShowSelect(); }
                break;
            case Screen.Race:
                if (InputActions.Pressed(e, InputActions.Pause))
                {
                    Handled();
                    _paused = !_paused;
                    _hud.ShowScreen(_paused ? Loc.T("RACE_PAUSE") : null);
                }
                else if (_paused && InputActions.Pressed(e, InputActions.ToMenu)) { Handled(); BackToMenu(); }
                else if (_paused && InputActions.Pressed(e, InputActions.Restart)) { Handled(); StartRace(); }
                else if (_paused && e.IsActionPressed("ui_cancel")) { Handled(); ShowSelect(); }
                break;
        }
    }

    private void Handled() => GetViewport().SetInputAsHandled();

    private void Cycle(int dir)
    {
        int n = RaceVehicles.All.Length;
        s_vehicle = (RaceVehicleId)(((int)s_vehicle + dir + n) % n);
        _sfx.Play(SfxId.CardLock);
        _hud.ShowScreen(SelectText());
    }

    private void CycleTrack(int dir)
    {
        s_track = RaceTracks.Next(s_track, dir);
        _sfx.Play(SfxId.CardLock);
        _hud.ShowScreen(SelectText());
        UpdateTrackMood();
    }

    /// <summary>Himmel und Musik zur gewählten Strecke.</summary>
    private void UpdateTrackMood()
    {
        var theme = RaceTheme.For(s_track);
        _sky.SkyTopColor = theme.SkyTop;
        _sky.SkyHorizonColor = theme.SkyHorizon;
        _sky.GroundHorizonColor = theme.SkyHorizon;
        if (Game.Current?.Music is { } music) music.Biome = MusicCatalog.ForBiome(theme.MusicBiome);
    }

    // ---------- Rennen ----------

    public override void _PhysicsProcess(double delta)
    {
        if (_shotDir != null) Shots();
        if (_sweep != null) SweepFrame();
        if (_screen == Screen.Select || _sim == null) return;
        var sim = _sim;
        if (!_paused && _screen == Screen.Race)
        {
            for (int k = 0; k < _stepsPerFrame && sim.Phase != RacePhase.Finished; k++)
            {
                for (int i = 0; i < sim.Racers.Count; i++)
                {
                    bool autopilot = i > 0 || _test || _shotDir != null || sim.Racers[0].Finished;
                    _controls[i] = autopilot ? _bots[i].Decide(sim, i, Dt) : ReadPlayer(sim.Racers[0]);
                }
                sim.Step(new System.ReadOnlySpan<RaceControls>(_controls, 0, sim.Racers.Count), Dt);
            }
            if (sim.Phase == RacePhase.Finished && !_resultShown)
            {
                _resultShown = true;
                GetTree().CreateTimer(_test ? 0.1 : 2.5).Timeout += () => { if (IsInsideTree() && _sim == sim) ShowResults(); };
            }
        }
        SyncViews((float)delta, snap: false);
        _hud.Update(sim, sim.Racers[0], delta);
        if (_test) TestCheck(sim);
    }

    private void SyncViews(float delta, bool snap)
    {
        if (_sim == null || _trackView == null) return;
        if (_overviewFrames > 0) { _trackView.Sync(_sim.Time); return; }
        float t = _sim.Time;
        for (int i = 0; i < _cars.Count; i++) _cars[i].Sync(_sim.Racers[i], t);
        _trackView.Sync(t);

        // Verfolgerkamera hinter dem eigenen Wagen, dreht weich mit; Dreher drehen die Kamera nicht mit.
        var me = _sim.Racers[0];
        float target = me.Heading;
        _camYaw = snap ? target : Mathf.LerpAngle(_camYaw, target, 1f - Mathf.Exp(-5f * delta));
        var fwd = new Vector3(-Mathf.Sin(_camYaw), 0, -Mathf.Cos(_camYaw));
        // Kamera folgt der Höhe (Hügel, Brücken, Sprünge) etwas gedämpft; im Tunnel tiefer und näher, damit sie unter der Decke bleibt.
        _camHeight = snap ? me.Height : Mathf.Lerp(_camHeight, me.Height, 1f - Mathf.Exp(-6f * delta));
        var pos = new Vector3(me.Position.X, _camHeight, me.Position.Y);
        float speedPull = Mathf.Clamp(me.Model.Speed / 30f, 0f, 1f);
        bool tunnel = !me.OnShortcut && _sim.Track.IsTunnel(me.S);
        _camTunnel = Mathf.Lerp(_camTunnel, tunnel ? 1f : 0f, 1f - Mathf.Exp(-6f * delta));
        float back = Mathf.Lerp(11f + 3f * speedPull, 7.5f, _camTunnel);
        float up = Mathf.Lerp(6.5f + speedPull, 3.2f, _camTunnel);
        var want = pos - fwd * back + Vector3.Up * up;
        _camera.Position = snap ? want : _camera.Position.Lerp(want, 1f - Mathf.Exp(-8f * delta));
        _shake = Mathf.Max(0f, _shake - delta * 2f);
        var jitter = new Vector3((float)GD.RandRange(-1, 1), (float)GD.RandRange(-1, 1), 0) * _shake * 0.4f;
        _camera.LookAt(pos + fwd * 8f + Vector3.Up * 1.5f + jitter, Vector3.Up);
        _camera.Fov = Mathf.Lerp(_camera.Fov, me.Model.IsTurbo ? 72f : 62f, 1f - Mathf.Exp(-6f * delta));
    }

    /// <summary>Fahrer von Gerät 1; Sonderkarte, Sonderwaffe und Zielen vom Schützen (Gerät 2), solo alles von Gerät 1.</summary>
    private RaceControls ReadPlayer(Racer me)
    {
        var driverDev = _devices[0];
        var gunnerDev = _solo ? _devices[0] : _devices[1];
        var drive = ReadDriver(driverDev);
        var (item, special, aim) = ReadGunner(gunnerDev, me, _solo);
        return new RaceControls(drive, aim, item, special, drive.Horn);
    }

    private static DriverControls ReadDriver(InputDevice d)
    {
        if (d.Kind == InputDeviceKind.Gamepad)
        {
            int id = d.JoyId;
            float steer = Pads.Source.Axis(id, JoyAxis.LeftX);
            if (Mathf.Abs(steer) < 0.15f) steer = 0f;
            bool drift = Pads.Source.Button(id, JoyButton.A) || Pads.Source.Button(id, JoyButton.LeftShoulder);
            return new DriverControls(steer, Pads.Source.Axis(id, JoyAxis.TriggerRight), Pads.Source.Axis(id, JoyAxis.TriggerLeft), drift,
                Pads.Source.Button(id, JoyButton.X));
        }
        float x = Key(Godot.Key.D) - Key(Godot.Key.A);
        bool kDrift = Input.IsPhysicalKeyPressed(Godot.Key.Space) || Input.IsPhysicalKeyPressed(Godot.Key.Shift);
        return new DriverControls(x, Key(Godot.Key.W), Key(Godot.Key.S), kDrift, Input.IsPhysicalKeyPressed(Godot.Key.H));
    }

    private (bool Item, bool Special, NVec2 Aim) ReadGunner(InputDevice d, Racer me, bool solo)
    {
        var fwd = me.Forward;
        var right = new NVec2(-fwd.Y, fwd.X);
        if (d.Kind == InputDeviceKind.Gamepad)
        {
            int id = d.JoyId;
            var stick = new Vector2(Pads.Source.Axis(id, JoyAxis.RightX), Pads.Source.Axis(id, JoyAxis.RightY));
            if (!solo && stick.Length() < 0.3f)
                stick = new Vector2(Pads.Source.Axis(id, JoyAxis.LeftX), Pads.Source.Axis(id, JoyAxis.LeftY));
            var aim = stick.Length() < 0.3f ? NVec2.Zero : fwd * -stick.Y + right * stick.X;
            bool item = solo ? Pads.Source.Button(id, JoyButton.RightShoulder) : Pads.Source.Axis(id, JoyAxis.TriggerRight) > 0.5f || Pads.Source.Button(id, JoyButton.RightShoulder);
            return (item, Pads.Source.Button(id, JoyButton.Y), aim);
        }
        // Maus zielt auf den Boden; ohne Bewegung nach vorn.
        var mouse = GetViewport().GetMousePosition();
        var origin = _camera.ProjectRayOrigin(mouse);
        var dir = _camera.ProjectRayNormal(mouse);
        NVec2 mAim = NVec2.Zero;
        if (dir.Y < -0.01f)
        {
            var hit = origin + dir * (-origin.Y / dir.Y);
            mAim = new NVec2(hit.X, hit.Z) - me.Position;
            // Klick vor dem Wagen zählt als „nach vorn“, damit Würfe nicht in die Bande gehen.
            if (NVec2.Dot(mAim, fwd) > 0f) mAim = fwd * mAim.Length() + right * NVec2.Dot(mAim, right) * 0.3f;
        }
        bool kItem = Input.IsMouseButtonPressed(MouseButton.Left) || Input.IsPhysicalKeyPressed(Godot.Key.E);
        bool kBack = Input.IsMouseButtonPressed(MouseButton.Right);
        if (kBack) { kItem = true; mAim = -fwd; }
        return (kItem, Input.IsPhysicalKeyPressed(Godot.Key.Q), mAim);
    }

    private static float Key(Godot.Key k) => Input.IsPhysicalKeyPressed(k) ? 1f : 0f;

    private void OnRaceEvent(RaceEvent e)
    {
        var sim = _sim;
        if (sim == null) return;
        bool me = e.Racer == 0;
        string Name(int i) => i >= 0 && i < sim.Racers.Count ? Loc.T(sim.Racers[i].Spec.NameKey) : "";
        switch (e.Kind)
        {
            case RaceEventKind.CountdownTick: _sfx.Play(SfxId.TimerTick); break;
            case RaceEventKind.Go: _sfx.Play(SfxId.Horn); break;
            case RaceEventKind.StartBoost when me: _hud.Flash(Loc.T("RACE_START_BOOST")); _sfx.Play(SfxId.PerfectReload); break;
            case RaceEventKind.Stalled when me: _hud.Flash(Loc.T("RACE_STALLED")); _sfx.Play(SfxId.Jam); break;
            case RaceEventKind.ItemGot when me: _sfx.Play(SfxId.CardLock); break;
            case RaceEventKind.ItemUsed:
                _testItems++;
                if (me) _sfx.Play(SfxId.SoftServe);
                if (e.Item == RaceItem.Ticket) _hud.Flash(Loc.F("RACE_TICKET_FOR", Name(sim.Order[0].Index)));
                break;
            case RaceEventKind.Hit:
                _testHits++;
                if (me)
                {
                    _hud.Flash(Loc.T("RACE_HIT_" + e.Hit.ToString().ToUpperInvariant()));
                    _shake = 1f;
                    _sfx.Play(SfxId.RamHit);
                }
                else if (e.Other == 0)
                {
                    _hud.Flash(Loc.F("RACE_YOU_HIT", Name(e.Racer)), 1.0);
                    _sfx.Play(SfxId.Pop);
                }
                break;
            case RaceEventKind.Blocked when me || e.Other == 0: _hud.Flash(Loc.T("RACE_BLOCKED"), 1.0); break;
            case RaceEventKind.LapDone when me: _hud.Flash(Loc.F("RACE_LAP", sim.Racers[0].Lap, sim.Laps)); _sfx.Play(SfxId.LevelUp); break;
            case RaceEventKind.FinalLap when me: _hud.Flash(Loc.T("RACE_FINAL_LAP"), 2.0); break;
            case RaceEventKind.Finished when me: _hud.Flash(Loc.F("RACE_FINISHED", sim.Racers[0].Place), 3.0); _sfx.Play(SfxId.Delivered); break;
            case RaceEventKind.PerkFull when me: _hud.Flash(Loc.T(sim.Racers[0].Spec.PerkKey + "_FULL")); _sfx.Play(SfxId.TeamSpirit); break;
            case RaceEventKind.PerkUsed when me: _sfx.Play(SfxId.Swap); break;
            case RaceEventKind.SpecialReady when me: _hud.Flash(Loc.T("RACE_SPECIAL_READY"), 1.0); _sfx.Play(SfxId.Special); break;
            case RaceEventKind.SpecialFired:
                _testSpecials++;
                if (me) _sfx.Play(SfxId.Explosion);
                break;
            case RaceEventKind.AreaLanded:
            case RaceEventKind.Foam:
                if (_sim != null && (new NVec2(e.Position.X, e.Position.Y) - _sim.Racers[0].Position).Length() < 30f) _shake = Mathf.Max(_shake, 0.5f);
                break;
            case RaceEventKind.BoostPad when me: _sfx.Play(SfxId.Swap); break;
            case RaceEventKind.CastleBroken when me: _sfx.Play(SfxId.Pop); _shake = Mathf.Max(_shake, 0.4f); break;
            case RaceEventKind.DriftTurbo when me: _hud.Flash(Loc.T("DRIFT_TURBO"), 0.8); break;
            case RaceEventKind.Shortcut:
                _testShortcuts++;
                if (me) { _hud.Flash(Loc.T("RACE_SHORTCUT_" + sim.Track.Shortcuts[sim.Racers[0].Shortcut].Key), 1.2); _sfx.Play(SfxId.Swap); }
                break;
            // Strecken mit Höhe und lustige Streckendinge (10.12.2026)
            case RaceEventKind.Trick when me: _hud.Flash(Loc.T("RACE_TRICK"), 0.6); _sfx.Play(SfxId.Swap); break;
            case RaceEventKind.TrickLanded when me: _hud.Flash(Loc.T("RACE_TRICK_LANDED"), 0.8); _sfx.Play(SfxId.PerfectReload); break;
            case RaceEventKind.Landed when me: _shake = Mathf.Max(_shake, 0.35f); break;
            case RaceEventKind.Launched:
                if (me) { _hud.Flash(Loc.T("RACE_LAUNCHED"), 0.9); _shake = Mathf.Max(_shake, 0.5f); }
                break;
            case RaceEventKind.Bounce when me: _hud.Flash(Loc.T("RACE_BOUNCE"), 0.6); _sfx.Play(SfxId.Pop); break;
            case RaceEventKind.Splash when me: _hud.Flash(Loc.T("RACE_SPLASH"), 1.4); _sfx.Play(SfxId.Missed); _shake = Mathf.Max(_shake, 0.6f); break;
            case RaceEventKind.GeyserBurst:
                if ((new NVec2(e.Position.X, e.Position.Y) - sim.Racers[0].Position).Length() < 40f) _sfx.Play(SfxId.Explosion);
                break;
            case RaceEventKind.BridgeOpening:
                // Nur warnen, wer gerade auf die Klappbrücke zufährt.
                foreach (var o in sim.Objects)
                {
                    if (o.Kind != TrackFeatureKind.Drawbridge) continue;
                    float ahead = sim.Track.Delta(sim.Racers[0].S, o.S);
                    if (ahead > 0f && ahead < 120f) { _hud.Flash(Loc.T("RACE_BRIDGE_OPENING"), 1.2); _sfx.Play(SfxId.Chime); }
                }
                break;
        }
    }

    // ---------- Testlauf ----------

    private void TestCheck(RaceSimulation sim)
    {
        if (_screen != Screen.Results) return;
        var missing = TextKeys().Where(k => !Loc.Has(k)).ToList();
        var errors = new List<string>();
        if (missing.Count > 0) errors.Add("Texte fehlen: " + string.Join(", ", missing));
        if (_cars.Count != 6) errors.Add($"{_cars.Count} Wagen statt 6");
        if (!sim.Racers.All(r => r.Finished)) errors.Add("nicht alle im Ziel");
        if (_testItems == 0) errors.Add("keine Sonderkarte benutzt");
        if (_testHits == 0) errors.Add("keine Treffer");
        if (sim.Track.Shortcuts.Count > 0 && _testShortcuts == 0) errors.Add("niemand hat eine Abkürzung genommen");
        string summary = $"Wagen {Loc.T(sim.Racers[0].Spec.NameKey)}, Platz {sim.Racers[0].Place}, Zeit {RaceHud.FormatTime(sim.Racers[0].FinishTime)}, " +
                         $"Karten {_testItems}, Treffer {_testHits}, Sonderwaffen {_testSpecials}, Abkürzungen {_testShortcuts}, Strecke {sim.Track.Id}";
        if (errors.Count == 0 && _texte) { _test = false; StartTextSweep(summary); return; }
        if (errors.Count == 0) GD.Print("RENN-TEST OK: " + summary);
        else GD.PrintErr("RENN-TEST FEHLER: " + string.Join("; ", errors) + " (" + summary + ")");
        GetTree().Quit(errors.Count == 0 ? 0 : 1);
        _test = false;
    }

    private void Shots()
    {
        _shotFrame++;
        void Save(string name) => GetViewport().GetTexture().GetImage().SavePng($"{_shotDir}/{_shotIndex++:00}_{name}.png");
        if (_screen == Screen.Select)
        {
            if (_shotFrame == 20) Save("wagenwahl");
            if (_shotFrame == 22) { Cycle(1); }
            if (_shotFrame == 30) { StartRace(); }
            return;
        }
        if (_sim == null) return;
        // Bilder vom Autopiloten: Rennen fährt der Bot, damit es reproduzierbar bleibt.
        if (_shotIndex - 1 < ShotTimes.Length && _sim.Time >= ShotTimes[_shotIndex - 1] && _screen == Screen.Race)
            Save($"rennen_{_sim.Time:00}s");
        if (_shotIndex - 1 < ShotTimes.Length) return;
        if (SpotShots()) return;
        // Zum Schluss die ganze Strecke von schräg oben.
        if (_overviewFrames == 0)
        {
            var t = _sim.Track;
            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            for (int i = 0; i < t.SampleCount; i++)
            {
                var p = t.Sample(i);
                minX = Mathf.Min(minX, p.X); maxX = Mathf.Max(maxX, p.X); minZ = Mathf.Min(minZ, p.Y); maxZ = Mathf.Max(maxZ, p.Y);
            }
            var c = new Vector3((minX + maxX) / 2f, 0f, (minZ + maxZ) / 2f);
            float size = Mathf.Max(maxX - minX, maxZ - minZ);
            _camera.Fov = 60f;
            _camera.Position = c + new Vector3(0f, size * 0.6f, size * 0.55f);
            _camera.LookAt(c, Vector3.Up);
            _paused = true;
            _hud.Visible = false;
        }
        if (++_overviewFrames < 20) return;
        Save("uebersicht");
        GetTree().Quit();
        _shotDir = null;
    }

    // Bilder der Bauwerke und Streckendinge (Brücke, Tunnel, Schanze, Klappbrücke …): Wagen davor setzen und durchfahren lassen.
    private List<(string Name, float S, bool WaitBridge)>? _spots;
    private int _spot;
    private float _spotStart = -1f;

    private bool SpotShots()
    {
        var t = _sim!.Track;
        if (_spots == null)
        {
            _spots = new();
            foreach (var st in t.Structures)
                _spots.Add((st.Kind == TrackStructureKind.Bridge ? "bruecke" : "tunnel", st.From * t.Length - 30f, false));
            foreach (var o in _sim.Objects)
            {
                if (_spots.Exists(x => x.Name == o.Kind.ToString().ToLowerInvariant())) continue;
                if (o.Kind is TrackFeatureKind.Ramp or TrackFeatureKind.Bumper or TrackFeatureKind.Geyser or TrackFeatureKind.Sweeper or TrackFeatureKind.Drawbridge)
                    _spots.Add((o.Kind.ToString().ToLowerInvariant(), o.S - (o.Kind == TrackFeatureKind.Drawbridge ? 62f : 26f), o.Kind == TrackFeatureKind.Drawbridge));
            }
        }
        if (_spot >= _spots.Count) return false;
        var (name, s, wait) = _spots[_spot];
        if (_spotStart < 0f)
        {
            if (wait)
            {
                // Klappbrücke: warten, bis sie sich gerade hebt.
                bool rising = false;
                foreach (var o in _sim.Objects) if (o.Kind == TrackFeatureKind.Drawbridge && o.Warning > 0f) rising = true;
                if (!rising) return true;
            }
            _sim.Teleport(0, s, name == "ramp" ? NearestRampLateral(s + 26f) : 0f);
            _sim.Racers[0].Model.Velocity = _sim.Racers[0].Forward * 24f;
            _spotStart = _sim.Time;
            SyncViews(0f, snap: true);
            return true;
        }
        if (_sim.Time - _spotStart < (name is "tunnel" ? 2.2f : name is "bruecke" ? 2.4f : name is "drawbridge" ? 2.4f : 1.15f)) return true;
        var me = _sim.Racers[0];
        GD.Print($"Bild {name}: S {me.S:0} m, seitlich {me.Lateral:0.0}, Höhe {me.Height:0.0} m, Luft {me.Airborne}, Tempo {me.Model.Speed:0}");
        GetViewport().GetTexture().GetImage().SavePng($"{_shotDir}/{_shotIndex++:00}_{name}.png");
        _spot++;
        _spotStart = -1f;
        return true;
    }

    private float NearestRampLateral(float s)
    {
        foreach (var o in _sim!.Objects)
            if (o.Kind == TrackFeatureKind.Ramp && Mathf.Abs(_sim.Track.Delta(o.S, s)) < 2f) return o.Lateral;
        return 0f;
    }

    /// <summary>Alle Textschlüssel des Rennmodus (für den Test und <c>TextTests</c>).</summary>
    public static IEnumerable<string> TextKeys()
    {
        foreach (var v in RaceVehicles.All)
        {
            yield return v.NameKey;
            yield return v.PerkKey;
            yield return v.PerkKey + "_TEXT";
            yield return v.SpecialKey;
            yield return v.SpecialKey + "_TEXT";
            yield return "RACE_FEEL_" + v.Key;
        }
        foreach (var it in System.Enum.GetValues<RaceItem>())
            if (it != RaceItem.None) yield return ItemRoulette.NameKey(it);
        foreach (var t in System.Enum.GetValues<RaceTrackId>()) yield return RaceTracks.NameKey(t);
        foreach (var t in RaceTracks.Playable)
        {
            yield return RaceTracks.NameKey(t) + "_TEXT";
            foreach (var sc in RaceTracks.Create(t).Shortcuts) yield return "RACE_SHORTCUT_" + sc.Key;
        }
        foreach (var h in System.Enum.GetValues<RaceHit>()) yield return "RACE_HIT_" + h.ToString().ToUpperInvariant();
        foreach (var k in new[]
                 {
                     "RACE_GO", "RACE_LAP", "RACE_ITEM_EMPTY", "RACE_SPECIAL_READY", "RACE_HELP_SOLO", "RACE_HELP_DUO",
                     "RACE_SELECT_TITLE", "RACE_SELECT_TRACK", "RACE_HOME_HERE", "RACE_LABEL_PERK", "RACE_LABEL_SPECIAL",
                     "RACE_LABEL_HOME", "RACE_SOON", "RACE_HOME_OPEN", "RACE_SEATS_SOLO", "RACE_SEATS_DUO", "RACE_SELECT_KEYS",
                     "RACE_TAG_YOU", "RACE_TAG_YOU_TWO", "RACE_RESULT_TITLE", "RACE_BEST_LAP", "RACE_RESULT_KEYS", "RACE_PAUSE",
                     "RACE_START_BOOST", "RACE_STALLED", "RACE_TICKET_FOR", "RACE_YOU_HIT", "RACE_BLOCKED", "RACE_FINAL_LAP",
                     "RACE_FINISHED", "RACE_PERK_MOWER_FULL", "MENU_RACE",
                     "RACE_TRICK", "RACE_TRICK_LANDED", "RACE_LAUNCHED", "RACE_BOUNCE", "RACE_SPLASH", "RACE_BRIDGE_OPENING",
                 })
            yield return k;
    }
}
