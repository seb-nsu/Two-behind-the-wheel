using System.Collections.Generic;
using System.Linq;
using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Controls;
using ZweiAmSteuer.Core.Audio;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Race;
using ZweiAmSteuer.Run;
using ZweiAmSteuer.UI;
using NVec2 = System.Numerics.Vector2;

namespace ZweiAmSteuer.Race;

/// <summary>
/// Rennmodus (GDD 12.2): Auswahl, Rennen mit sechs Wagen, Ergebnis; einzeln oder als Großer Preis über alle Strecken.
/// Die ganze Spiellogik steckt in <see cref="RaceSimulation"/> (core); dieser Knoten liest die Geräte, treibt Computer
/// und Simulation mit 60 Hz und zeigt alles an. Besetzung (<see cref="RaceParty"/>): allein, zu zweit in einem Wagen
/// (Spieler 2 schießt und wirft), zu zweit in zwei Wagen (geteilter Bildschirm), beides auch online
/// (<c>RaceMain.Net.cs</c>). <see cref="Game"/> hängt diesen Knoten statt <c>Main.tscn</c> ein.
/// </summary>
public partial class RaceMain : Node3D
{
    private const float Dt = 1f / 60f;
    private const int Cars = 6;

    private enum Screen { Select, Race, Results }

    // Statisch: Die Wahl übersteht „Nochmal“ und den Weg über das Hauptmenü.
    private static RaceVehicleId s_carA = RaceVehicleId.IceCream;
    private static RaceVehicleId s_carB = RaceVehicleId.PizzaScooter;
    private static RaceTrackId s_track = RaceTrackId.Promenade;
    private static RaceParty? s_party;
    private static bool s_cup;

    private Screen _screen = Screen.Select;
    private RaceRow _row = RaceRow.Start;
    private bool _paused;
    private readonly List<InputDevice> _devices = new();
    private Sfx _sfx = null!;
    private Godot.Environment _env = null!;
    private DirectionalLight3D _sun = null!;
    private CanvasLayer _back = null!, _front = null!;
    private RaceSelect _select = null!;
    private RaceResults _results = null!;
    private Panel _pausePlate = null!;
    private Label _pauseText = null!;
    private Node3D? _world;
    private RaceSimulation? _sim;
    private RaceTrackView? _trackView;
    private GrandPrix? _cup;
    private readonly List<RaceCarView> _cars = new();
    private readonly List<RaceView> _views = new();
    private RaceBot[] _bots = System.Array.Empty<RaceBot>();
    private readonly RaceControls[] _controls = new RaceControls[Cars];
    private readonly Vector3[] _offsets = new Vector3[Cars];
    private RaceParty _party;
    private int _humans;
    private bool _finishBooked;
    private RaceOutcome _outcome;

    public static RaceVehicleId SelectedVehicle => s_carA;
    public RaceSimulation? Simulation => _sim;

    private bool Shared => _party is RaceParty.SharedCar or RaceParty.OnlineShared;
    /// <summary>Tests und Bilder: alle Wagen fährt der Computer.</summary>
    private bool Autopilot => _test || _netTest || _shotDir != null;

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        InputActions.Register(args.Contains("--testtasten"));
        ReadTestArgs(args);

        _env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky,
            Sky = new Sky { SkyMaterial = new ProceduralSkyMaterial { SunAngleMax = 20f } },
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
        };
        World.LightEffects.ApplyEnvironment(_env);
        AddChild(new WorldEnvironment { Environment = _env });
        _sun = new DirectionalLight3D { RotationDegrees = new Vector3(-50, 30, 0), ShadowEnabled = true, DirectionalShadowMaxDistance = 110f };
        AddChild(_sun);

        // Teilbilder liegen unter dem PS1-Filter (Ebene 0), Anzeigen darüber.
        _back = new CanvasLayer { Name = "Bilder", Layer = -1 };
        AddChild(_back);
        _front = new CanvasLayer { Name = "RennHud", Layer = 5 };
        AddChild(_front);
        var top = new CanvasLayer { Name = "Schirme", Layer = 6 };
        AddChild(top);
        _select = new RaceSelect { Name = "Auswahl", Visible = false };
        top.AddChild(_select);
        _results = new RaceResults { Name = "Ergebnis", Visible = false };
        top.AddChild(_results);
        _pausePlate = new Panel { Name = "Pause", Position = new Vector2(220, 170), Size = new Vector2(520, 200), Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _pausePlate.AddThemeStyleboxOverride("panel", HudStyle.PlateBox());
        top.AddChild(_pausePlate);
        _pauseText = HudStyle.Label(_pausePlate, new Vector2(16, 10), new Vector2(488, 180), 15, HudStyle.Cream, HorizontalAlignment.Center);
        _pauseText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _sfx = new Sfx { Name = "Sfx" };
        AddChild(_sfx);

        AssignDevices();
        s_party ??= Main.SoloForced || _devices.Count < 2 ? RaceParty.Solo : RaceParty.SharedCar;
        Input.JoyConnectionChanged += OnJoyChanged;
        if (Game.Current?.Music is { } music) music.Source = MusicNow;

        ApplyMood(s_track);
        if (_test) StartRace();
        else if (!NetReady())
        {
            ShowSelect();
            if (_netTest) StartNetTest(args);
        }
    }

    public override void _ExitTree()
    {
        Input.JoyConnectionChanged -= OnJoyChanged;
        GetViewport().Disable3D = false;
        if (Game.Current?.Music is { } music && music.Source == MusicNow) music.Source = null;
    }

    /// <summary>Der eigene Wagen, bei zwei an einem Rechner der bessere (Musik, Ton).</summary>
    private Racer? Lead
    {
        get
        {
            Racer? best = null;
            foreach (var v in _views)
            {
                var r = _sim?.Racers[v.Car];
                if (r != null && (best == null || r.Place < best.Place)) best = r;
            }
            return best;
        }
    }

    private MusicState MusicNow()
    {
        var me = Lead;
        return new MusicState(
            InMenu: _screen == Screen.Select,
            Stage: me == null ? 1 : Mathf.Clamp(me.Lap, 1, 3),
            FinalSprint: me != null && me.Lap >= _sim!.Laps && !me.Finished,
            Finished: _screen == Screen.Results,
            Paused: _paused && _net == NetRole.None);
    }

    // ---------- Geräte ----------

    private void AssignDevices()
    {
        _devices.Clear();
        foreach (int pad in Pads.Source.Connected()) _devices.Add(InputDevice.Pad(pad));
        _devices.Add(InputDevice.KeyboardMouse);
        if (_screen == Screen.Select) RefreshSelect();
    }

    private void OnJoyChanged(long device, bool connected) => AssignDevices();

    // ---------- Auswahl ----------

    private RaceChoice Choice => new(s_cup, s_party ?? RaceParty.Solo, s_track, s_carA, s_carB, _row, _devices.Count);

    private void ShowSelect()
    {
        _screen = Screen.Select;
        _cup = null;
        ClearWorld();
        ApplyMood(s_track);
        ShowScreen(_select);
        _select.Notice(null);
        RefreshSelect();
    }

    private void RefreshSelect()
    {
        if (_select != null && _select.IsNodeReady()) _select.Refresh(Choice);
    }

    private void ShowScreen(Control? screen)
    {
        _select.Visible = screen == _select;
        _results.Visible = screen == _results;
        _pausePlate.Visible = screen == _pausePlate;
        foreach (var v in _views) v.Hud.Visible = screen == null || screen == _pausePlate;
    }

    private void ChangeRow(int dir)
    {
        switch (_row)
        {
            case RaceRow.Mode: s_cup = !s_cup; break;
            case RaceRow.Party:
                int n = System.Enum.GetValues<RaceParty>().Length;
                s_party = (RaceParty)(((int)Choice.Party + dir + n) % n);
                if (Choice.TwoCars) s_carB = Skip(s_carB, s_carA, 1);
                break;
            case RaceRow.Track: s_track = RaceTracks.Next(s_track, dir); ApplyMood(s_track); break;
            case RaceRow.CarA: s_carA = NextCar(s_carA, dir); if (Choice.TwoCars) s_carA = Skip(s_carA, s_carB, dir); break;
            case RaceRow.CarB: s_carB = Skip(NextCar(s_carB, dir), s_carA, dir); break;
        }
        _select.Notice(null);
        _sfx.Play(SfxId.CardLock);
        RefreshSelect();
    }

    private static RaceVehicleId NextCar(RaceVehicleId id, int dir) => (RaceVehicleId)(((int)id + dir + Cars) % Cars);
    /// <summary>Jeder Wagen fährt nur einmal mit: vergebenen überspringen.</summary>
    private static RaceVehicleId Skip(RaceVehicleId id, RaceVehicleId taken, int dir) => id == taken ? NextCar(id, dir) : id;

    private void MoveRow(int dir)
    {
        int n = System.Enum.GetValues<RaceRow>().Length;
        do _row = (RaceRow)(((int)_row + dir + n) % n); while (_row == RaceRow.CarB && !Choice.TwoCars);
        _sfx.Play(SfxId.Swap);
        RefreshSelect();
    }

    private void StartOrHost()
    {
        var c = Choice;
        if (c.NeedsDevice) { _select.Notice(Loc.T("RACE_NEEDS_DEVICE")); _sfx.Play(SfxId.Jam); return; }
        _cup = null;
        if (c.Online) StartHosting();
        else StartRace();
    }

    // ---------- Rennen aufbauen ----------

    /// <summary>Startliste: die gewählten Wagen zuerst, dann der Rest in fester Reihenfolge (im Großen Preis immer gleich).</summary>
    private static List<RaceVehicleId> Lineup(RaceVehicleId a, RaceVehicleId? b)
    {
        var ids = new List<RaceVehicleId> { a };
        if (b is { } second) ids.Add(second);
        ids.AddRange(RaceVehicles.All.Select(v => v.Id).Where(id => !ids.Contains(id)));
        return ids;
    }

    /// <param name="track">Strecke vorgeben (Gast, wenn der Host schon weiter ist), sonst nach Auswahl oder Großem Preis.</param>
    private void StartRace(RaceTrackId? track = null)
    {
        ClearWorld();
        _screen = Screen.Race;
        _finishBooked = false;
        _outcome = default;
        _paused = false;
        _testShortcuts = 0;
        _party = Choice.Party;
        bool two = Choice.TwoCars;
        _humans = two ? 2 : 1;
        if (!s_cup) _cup = null;
        else if (_cup == null || _cup.Finished) _cup = GrandPrix.StartingAt(s_track, Cars);
        var trackId = track ?? _cup?.Current ?? s_track;
        ApplyMood(trackId);

        var ids = Lineup(s_carA, two ? s_carB : null);
        uint seed = Autopilot ? 42u : (uint)(Time.GetTicksUsec() & 0xFFFFFF) | 1u;
        var sim = new RaceSimulation(RaceTracks.Create(trackId), ids, humans: _humans, laps: 3, seed: seed) { ShotsEnabled = Shared };
        _sim = sim;
        sim.Event += OnSimEvent;
        _bots = ids.Select((_, i) => new RaceBot(seed * 31u + (uint)i, i < _humans ? 1f : 0.85f + 0.05f * (i % 3))).ToArray();

        _world = new Node3D { Name = "Welt" };
        AddChild(_world);
        _trackView = new RaceTrackView { Name = "Strecke" };
        _world.AddChild(_trackView);
        _trackView.Build(sim);
        for (int i = 0; i < sim.Racers.Count; i++)
        {
            var spec = sim.Racers[i].Spec;
            // Der eigene Wagen braucht im ganzen Bild kein Schild; mit zwei Wagen steht der Spieler dran.
            string tag = i >= _humans ? Loc.T(spec.NameKey) : TagOf(i);
            var view = RaceCarView.Create(spec, tag, i >= _humans ? RaceCarView.ColorOf(spec.Id).Lightened(0.35f) : i == 0 ? HudStyle.Gold : HudStyle.P2);
            _world.AddChild(view);
            _cars.Add(view);
        }
        BuildViews();
        foreach (var v in _views)
        {
            v.Hud.InitMap(sim);
            v.Hud.SetHelp(HelpText(v));
        }
        ShowScreen(null);
        NetRaceStarted();
        SyncViews(0f, snap: true);
    }

    /// <summary>Name am Wagen und im Ergebnis; leer, wenn klar ist, wer das ist.</summary>
    private string TagOf(int car)
    {
        if (car >= _humans) return "";
        if (_humans == 2)
            return _net == NetRole.None ? Loc.F("PLAYER_N", car + 1) : Loc.T((car == 0) == (_net == NetRole.Host) ? "RACE_TAG_YOU" : "RACE_TAG_PARTNER");
        return "";
    }

    /// <summary>Zusatz im Ergebnis: dort steht der eigene Wagen immer dabei.</summary>
    private string ResultTag(int car) => car >= _humans ? "" : _humans == 2 ? TagOf(car) : Loc.T(Shared ? "RACE_TAG_YOU_TWO" : "RACE_TAG_YOU");

    private void BuildViews()
    {
        InputDevice? Dev(int i) => Autopilot || i >= _devices.Count ? null : _devices[i];
        void Add(int car, InputDevice? driver, InputDevice? gunner, int slot = -1) =>
            _views.Add(new RaceView(_world!, _back, _front, car, driver, gunner, slot, Shared));
        switch (_party)
        {
            case RaceParty.Solo: Add(0, Dev(0), Dev(0)); break;
            case RaceParty.SharedCar: Add(0, Dev(0), Dev(1)); break;
            case RaceParty.TwoCars: Add(0, Dev(0), Dev(0), 0); Add(1, Dev(1), Dev(1), 1); break;
            case RaceParty.OnlineShared: Add(0, _net == NetRole.Guest ? null : Dev(0), _net == NetRole.Guest ? Dev(0) : null); break;
            default: Add(_net == NetRole.Guest ? 1 : 0, Dev(0), Dev(0)); break;
        }
        // Zwei Teilbilder zeigen die Welt schon, das Hauptbild dahinter muss sie nicht noch einmal rechnen.
        GetViewport().Disable3D = _views.Count > 1;
    }

    private string HelpText(RaceView v) => Loc.T(
        v.Alone || Autopilot && !Shared ? "RACE_HELP_SOLO" : v.Driver == null && _net == NetRole.Guest ? "RACE_HELP_GUNNER" : v.Gunner == null && _net == NetRole.Host ? "RACE_HELP_DRIVER" : "RACE_HELP_DUO");

    private void ClearWorld()
    {
        if (_sim != null) _sim.Event -= OnSimEvent;
        _sim = null;
        _cars.Clear();
        foreach (var v in _views) v.Free();
        _views.Clear();
        System.Array.Clear(_offsets);
        _trackView = null;
        GetViewport().Disable3D = false;
        if (_world == null) return;
        RemoveChild(_world);
        _world.QueueFree();
        _world = null;
    }

    /// <summary>Himmel, Licht, Nebel und Musik zur Strecke.</summary>
    private void ApplyMood(RaceTrackId track)
    {
        RaceTheme.ApplyLight(_env, _sun, track);
        if (Game.Current?.Music is { } music) music.Biome = MusicCatalog.ForBiome(RaceTheme.For(track).MusicBiome);
    }

    // ---------- Ende ----------

    /// <summary>Alle im Ziel: Punkte, Bestzeiten und Trinkgeld einmal verbuchen.</summary>
    private void BookFinish()
    {
        if (_finishBooked || _sim == null) return;
        _finishBooked = true;
        var sim = _sim;
        if (_cup != null && _net != NetRole.Guest) _cup.Add(sim.Order.Select(r => r.Index).ToArray());
        if (Autopilot) return;
        bool race = false, lap = false;
        int place = Cars;
        foreach (var v in _views)
        {
            var r = sim.Racers[v.Car];
            place = System.Math.Min(place, r.Place);
            var (better, betterLap) = RaceRecordStore.Records.Submit(sim.Track.Id, r.Spec.Id, r.FinishTime, r.BestLap);
            race |= better;
            lap |= betterLap;
        }
        int tips = RaceTips.ForRace(place) + (race ? RaceTips.Record : 0) + (lap ? RaceTips.Record : 0);
        if (_cup is { } cup && (_net != NetRole.Guest ? cup.Finished : cup.Done >= cup.Tracks.Count - 1 && sim.Track.Id == cup.Tracks[^1]))
        {
            // Der Gast zählt den Pokal erst, wenn der Stand des Hosts da ist (ShowResults).
            if (_net != NetRole.Guest) tips += CupTips(cup);
        }
        _outcome = new RaceOutcome(tips, tips > 0 ? Main.BookRaceTips(tips) : 0, race, lap);
        RaceRecordStore.Save();
    }

    private int CupTips(GrandPrix cup)
    {
        int place = _views.Min(v => cup.PlaceOf(v.Car));
        if (place == 1) RaceRecordStore.Records.AddCup();
        return RaceTips.ForGrandPrix(place);
    }

    private void ShowResults()
    {
        var sim = _sim!;
        if (_net == NetRole.Guest && _cup is { Finished: true } cup && !Autopilot && _screen != Screen.Results)
        {
            int extra = CupTips(cup);
            RaceRecordStore.Save();
            if (extra > 0) _outcome = _outcome with { Tips = _outcome.Tips + extra, Account = Main.BookRaceTips(extra) };
        }
        _screen = Screen.Results;
        ShowScreen(_results);
        _results.Show(sim, _views.Select(v => v.Car).ToArray(), Enumerable.Range(0, Cars).Select(ResultTag).ToArray(), _cup, _outcome, false);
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
        switch (_screen)
        {
            case Screen.Select:
                // Beim Warten auf die Gegenseite steht die Wahl fest (das Welcome ist schon gepackt).
                if (_hosting) { if (e.IsActionPressed("ui_cancel")) { Handled(); NetLeave(); ShowSelect(); } break; }
                if (e.IsActionPressed("ui_up")) { Handled(); MoveRow(-1); }
                else if (e.IsActionPressed("ui_down")) { Handled(); MoveRow(1); }
                else if (e.IsActionPressed("ui_left")) { Handled(); ChangeRow(-1); }
                else if (e.IsActionPressed("ui_right")) { Handled(); ChangeRow(1); }
                else if (e.IsActionPressed("ui_accept")) { Handled(); if (_row == RaceRow.Start) StartOrHost(); else ChangeRow(1); }
                else if (e.IsActionPressed("ui_cancel")) { Handled(); BackToMenu(); }
                break;
            case Screen.Results:
                if (e.IsActionPressed("ui_accept")) { Handled(); if (_net != NetRole.None) NetRematch(); else StartRace(); }
                else if (InputActions.Pressed(e, InputActions.ToMenu)) { Handled(); NetLeave(); BackToMenu(); }
                else if (e.IsActionPressed("ui_cancel")) { Handled(); NetLeave(); ShowSelect(); }
                break;
            case Screen.Race:
                if (InputActions.Pressed(e, InputActions.Pause)) { Handled(); SetPause(!_paused); }
                else if (_paused && InputActions.Pressed(e, InputActions.ToMenu)) { Handled(); NetLeave(); BackToMenu(); }
                else if (_paused && _net == NetRole.None && InputActions.Pressed(e, InputActions.Restart)) { Handled(); StartRace(); }
                else if (_paused && e.IsActionPressed("ui_cancel")) { Handled(); NetLeave(); ShowSelect(); }
                break;
        }
    }

    /// <summary>Pause; online läuft das Rennen dahinter weiter, die Tafel bietet nur das Verlassen an.</summary>
    private void SetPause(bool on)
    {
        _paused = on;
        _pauseText.Text = Loc.T(_net == NetRole.None ? "RACE_PAUSE" : "RACE_PAUSE_ONLINE");
        ShowScreen(on ? _pausePlate : null);
    }

    private void Handled() => GetViewport().SetInputAsHandled();

    // ---------- Ablauf ----------

    public override void _PhysicsProcess(double delta)
    {
        if (_shotDir != null) Shots();
        if (_sweep != null) SweepFrame();
        if (NetFrame((float)delta)) return;
        if (_screen == Screen.Select || _sim == null) return;
        var sim = _sim;
        if ((!_paused || _net != NetRole.None) && _screen == Screen.Race)
        {
            for (int k = 0; k < _stepsPerFrame && sim.Phase != RacePhase.Finished; k++)
            {
                TakeRemoteControls();
                for (int i = 0; i < sim.Racers.Count; i++) _controls[i] = ControlsFor(sim, i);
                sim.Step(new System.ReadOnlySpan<RaceControls>(_controls, 0, sim.Racers.Count), Dt);
            }
            if (sim.Phase == RacePhase.Finished) FinishSoon(sim);
        }
        AimTurrets(sim);
        SyncViews((float)delta, snap: false);
        foreach (var v in _views) v.Hud.Update(sim, sim.Racers[v.Car], delta);
        if (_net == NetRole.Host) { _netTick++; HostSend(); if (_netTest) NetTestCheck(sim); }
        if (_test) TestCheck(sim);
    }

    /// <summary>Verbuchen und nach einer kurzen Zielrunde das Ergebnis zeigen.</summary>
    private void FinishSoon(RaceSimulation sim)
    {
        if (_finishBooked) return;
        BookFinish();
        GetTree().CreateTimer(_test ? 0.1 : 2.5).Timeout += () => { if (IsInsideTree() && _sim == sim) ShowResults(); };
    }

    private void SyncViews(float delta, bool snap)
    {
        if (_sim == null || _trackView == null) return;
        float t = _sim.Time;
        _trackView.Sync(t);
        for (int i = 0; i < _cars.Count; i++)
        {
            _cars[i].Offset = _offsets[i];
            _cars[i].Sync(_sim.Racers[i], t);
        }
        if (_overviewFrames > 0) return;
        foreach (var v in _views) v.Sync(_sim, _offsets[v.Car], _controls[v.Car].Aim, delta, snap);
    }

    /// <summary>Türme drehen: eigener Wagen nach der Eingabe, fremde nach ihrem letzten Schuss.</summary>
    private void AimTurrets(RaceSimulation sim)
    {
        if (!sim.ShotsEnabled) return;
        foreach (var s in sim.Shots) if (s.Owner < _cars.Count) _cars[s.Owner].Aim(s.Velocity - sim.Racers[s.Owner].Velocity);
        foreach (var v in _views) _cars[v.Car].Aim(_controls[v.Car].Aim);
    }

    // ---------- Steuerung ----------

    private RaceControls ControlsFor(RaceSimulation sim, int i)
    {
        var me = sim.Racers[i];
        if (i >= _humans || me.Finished) return _bots[i].Decide(sim, i, Dt);
        if (_net == NetRole.Host && i == 1) return _remoteControls;
        RaceControls own;
        if (Autopilot) own = _bots[i].Decide(sim, i, Dt);
        else
        {
            var view = _views[0];
            foreach (var v in _views) if (v.Car == i) view = v;
            var drive = ReadDriver(view.Driver!.Value, view.Alone);
            own = view.Gunner is { } g ? ReadGunner(g, view, me) with { Drive = drive, Perk = drive.Horn } : new RaceControls(drive, default, false, false, drive.Horn);
        }
        // Online in einem Wagen: Der Host fährt, alles andere macht der Gast am Turm.
        if (_net == NetRole.Host && Shared) own = _remoteControls with { Drive = own.Drive, Perk = own.Perk };
        return own;
    }

    private static DriverControls ReadDriver(InputDevice d, bool alone)
    {
        if (d.Kind == InputDeviceKind.Gamepad)
        {
            int id = d.JoyId;
            float steer = Pads.Source.Axis(id, JoyAxis.LeftX);
            if (Mathf.Abs(steer) < 0.15f) steer = 0f;
            bool drift = Pads.Source.Button(id, JoyButton.A) || Pads.Source.Button(id, JoyButton.LeftShoulder) || (!alone && Pads.Source.Button(id, JoyButton.RightShoulder));
            return new DriverControls(steer, Pads.Source.Axis(id, JoyAxis.TriggerRight), Pads.Source.Axis(id, JoyAxis.TriggerLeft), drift,
                Pads.Source.Button(id, JoyButton.X));
        }
        float x = Key(Godot.Key.D) - Key(Godot.Key.A);
        bool kDrift = Input.IsPhysicalKeyPressed(Godot.Key.Space) || Input.IsPhysicalKeyPressed(Godot.Key.Shift);
        return new DriverControls(x, Key(Godot.Key.W), Key(Godot.Key.S), kDrift, Input.IsPhysicalKeyPressed(Godot.Key.H));
    }

    /// <summary>
    /// Schützenplatz: zielen, schießen (nur zu zweit in einem Wagen), Sonderkarte, Sonderwaffe. Gamepad: rechter Stick
    /// zielt (als reiner Schütze auch der linke), RT schießt, RB wirft, Y Sonderwaffe. Maus: links schießt, E wirft zum
    /// Zeiger, rechts wirft nach hinten; ohne Schüsse wirft auch die linke Taste.
    /// </summary>
    private RaceControls ReadGunner(InputDevice d, RaceView view, Racer me)
    {
        var fwd = me.Forward;
        var right = new NVec2(-fwd.Y, fwd.X);
        if (d.Kind == InputDeviceKind.Gamepad)
        {
            int id = d.JoyId;
            var stick = new Vector2(Pads.Source.Axis(id, JoyAxis.RightX), Pads.Source.Axis(id, JoyAxis.RightY));
            if (!view.Alone && stick.Length() < 0.3f)
                stick = new Vector2(Pads.Source.Axis(id, JoyAxis.LeftX), Pads.Source.Axis(id, JoyAxis.LeftY));
            var aim = stick.Length() < 0.3f ? NVec2.Zero : fwd * -stick.Y + right * stick.X;
            bool fire = Shared && Pads.Source.Axis(id, JoyAxis.TriggerRight) > 0.5f;
            return new RaceControls(default, aim, Pads.Source.Button(id, JoyButton.RightShoulder), Pads.Source.Button(id, JoyButton.Y), false, fire);
        }
        bool item = Input.IsPhysicalKeyPressed(Godot.Key.E), back = Input.IsMouseButtonPressed(MouseButton.Right), left = Input.IsMouseButtonPressed(MouseButton.Left);
        bool special = Input.IsPhysicalKeyPressed(Godot.Key.Q);
        // Im geteilten Bild gibt es kein Zielen mit der Maus: nach vorn, rechte Taste nach hinten.
        var mAim = view.Container != null ? NVec2.Zero : MouseAim(view.Camera, me, fwd, right);
        if (back) mAim = -fwd;
        return new RaceControls(default, mAim, item || back || (left && !Shared), special, false, left && Shared && !back);
    }

    /// <summary>Punkt unter dem Mauszeiger auf Höhe des Wagens, als Richtung.</summary>
    private NVec2 MouseAim(Camera3D camera, Racer me, NVec2 fwd, NVec2 right)
    {
        var mouse = GetViewport().GetMousePosition();
        var origin = camera.ProjectRayOrigin(mouse);
        var dir = camera.ProjectRayNormal(mouse);
        if (dir.Y >= -0.01f)
        {
            // Über dem Horizont: Richtung des Strahls genügt.
            var flat = new NVec2(dir.X, dir.Z);
            return flat.LengthSquared() > 1e-4f ? NVec2.Normalize(flat) : NVec2.Zero;
        }
        var hit = origin + dir * ((me.Height + 1.2f - origin.Y) / dir.Y);
        var aim = new NVec2(hit.X, hit.Z) - me.Position;
        // Ohne Schüsse zählt ein Klick vor dem Wagen als „nach vorn“, damit Würfe nicht in die Bande gehen.
        if (!Shared && NVec2.Dot(aim, fwd) > 0f) aim = fwd * aim.Length() + right * NVec2.Dot(aim, right) * 0.3f;
        return aim;
    }

    private static float Key(Godot.Key k) => Input.IsPhysicalKeyPressed(k) ? 1f : 0f;
}
