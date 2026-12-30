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
using ZweiAmSteuer.Core.Release;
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
/// <para>Testläufe (<c>--smoke-test</c>, <c>--benchmark</c>, <c>--hof-test</c> …) liegen als <see cref="RunScript"/> in
/// <c>game/src/Testing/</c> und werden nur mit dem Build-Schalter <c>TESTSKRIPTE</c> mitgebaut.</para>
/// </summary>
public partial class Main : Node3D
{
    private const int PeerOne = 1;
    private const int PeerTwo = 2;
    private const float Dt = 1f / 60f;

    /// <summary>Laufender Testlauf (C-06), sonst null.</summary>
    private RunScript? _script;

#if TESTSKRIPTE
    private RunScript? CreateScript(string[] args) => ZweiAmSteuer.Testing.RunScripts.Create(this, args);
#else
    private RunScript? CreateScript(string[] args) => null;
#endif
    private bool _joyHooked;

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
    private HatchMarker _hatch = null!;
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
    /// <summary>Zweite Zone eines Wahl-Stopps (Großbestellung).</summary>
    private DeliveryZoneView _zoneView2 = null!;
    private HudPresenter _hudPresenter = null!;
    private MiniMap _miniMap = null!;
    private Sfx _sfx = null!;
    private SessionParts _parts = null!;
    private DriveTuning _baseTuning = null!;
    private int _statsVersion = -1;
    /// <summary>Gesammelte Aufwertungen und Takt der Kartenwahl (Gutachten 18.12.2026, Punkt 17).</summary>
    private readonly DraftPacer _drafts = new();
    /// <summary>Wie oft die Karte der laufenden Wahl zählt (Doppel-Aufwertung).</summary>
    private int _draftTimes = 1;
    private int _pendingCrates;
    private bool _crateDraft;

    private readonly InputDevice[] _devices = new InputDevice[2];
    private readonly PlayerInputPacket[] _packets = new PlayerInputPacket[2];
    private readonly PlayerInputPacket[] _prevPackets = new PlayerInputPacket[2];
    private readonly bool[] _swapHeld = new bool[2];
    // Statisch, damit F2 (Solo) und F4 (Geräte tauschen) einen Neustart per Szenen-Neuladen überstehen (Codex-Prüfung T4).
    private static bool s_soloForced;
    private bool _solo;
    private static bool s_devicesSwapped;
    // Statisch wie Solo und Geräte: Die Sprache aus Menü oder F8 übersteht den Neustart.
    private static string? s_language;
    private uint _tick;
    private float _timeScale = 1f;

    public SeatAssignment Seats => _seats;
    public VehicleController Vehicle => _vehicle;

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        InputActions.Register(args.Contains("--testtasten"));
        LocalInputReader.Reset();
        _script = CreateScript(args);
        if (_script != null) ZweiAmSteuer.Audio.AudioSettings.Persist = false; // Tests ändern die Lautstärke, speichern sie aber nicht.
        string? lang = args.FirstOrDefault(a => a.StartsWith("--lang="))?.Substring("--lang=".Length);
        Loc.Init(lang ?? s_language ?? _script?.DefaultLanguage);
        s_language = Loc.Current;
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
        // Physik-Interpolation (Review-Paket C-11): Die Simulation läuft mit 60 Hz, Fahrzeug und Kamera werden für
        // Bildschirme mit 90/120/144 Hz und das Steam Deck (40/45 Hz) zwischen zwei Ticks geglättet. Alles andere
        // (Gegner als MultiMesh, Effekte mit Tweens, Hof-Tor) bewegt sich teils außerhalb des Physik-Takts und bleibt aus.
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        _vehicle.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.On;
        _rig.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.On;
        if (args.Contains("--ohne-interpolation")) GetTree().PhysicsInterpolation = false;
        _rig.Attach(_vehicle, GetNode<Camera3D>("CameraRig/Camera3D"));
        // Der Hochformat-Clip der Replay-Taste folgt dem Wagen.
        Clips.ReplayRecorder.FocusTarget = _vehicle;
        _hud = GetNode<PrototypeHud>("Hud");
        // Retro-Look gehört zum bleibenden Teil (Game); ohne Game (Main.tscn direkt gestartet) eine eigene Ebene.
        if (Game.Current is { } game) _ps1 = game.Ps1;
        else
        {
            _ps1 = new Ps1Look { Name = "Ps1Look" };
            AddChild(_ps1);
        }

        // Woche 2: Kampf (Gegner, Waffen, Drops) und Greifhaken
        _combat = new CombatWorld(NetSession.Seed) { Biome = NetSession.Biome, Vehicle = NetSession.Vehicle };
        // Überhitzung ist seit dem Gutachten vom 18.12.2026 (Punkt 10) aus und kommt nur mit dem Überdruck-Ventil.
        // Duo-Vergleich: --mit-hitze spielt den Softeis-Werfer wie früher immer mit Überhitzung (Host rechnet).
        _combat.HeatAlways = args.Contains("--mit-hitze");
        Vehicles.Apply(NetSession.Vehicle, _combat.Stats);
        _combat.Resources.SetMaxHp(_combat.Stats[StatId.MaxHp]);
        _combat.ScatterFuelCanisters(25);
        _combat.SortingInspector += () => _hud.Flash(Loc.T("SORT_INSPECTOR"), 2.5, MessagePriority.Order);
        _renderer = new CombatRenderer { Name = "CombatRenderer" };
        AddChild(_renderer);
        // Sorte über der Klappe bzw. leuchtende Tonne am Müllwagen (Lesbarkeit 11.12.2026).
        _hatch = new HatchMarker { Kind = NetSession.Vehicle };
        _vehicle.AddChild(_hatch);
        _hookSystem = new HookSystem { Name = "HookSystem" };
        _hookSystem.Init(_vehicle, _combat);
        if (_mode != SessionMode.Guest) _vehicle.TryLoad = _hookSystem.LoadByDriving; // Sebastian 06.12.2026: Drüberfahren lädt
        AddChild(_hookSystem);
        _hookSystem.Exploded += OnExplosion;
        _hookSystem.Message += m => _hud.Flash(m, 1.0);
        _hookSystem.PropaneLanded += p => GetTree().CreateTimer(PropaneChainDelay).Timeout += () => IgniteAround(p, PropaneChainRadius);
        BreakableProp.Exploded += OnBarrelExploded;
        BreakableProp.Broke += OnBeachPropBroke;
        BreakableProp.Removed += OnPropRemoved;

        // Woche 3: Karten, Lieferstopp, Timer
        _pool = new CardPool(CardLibrary.LoadAll());
        _draft = new CardDraft { Limit = Profile.CardTimeSeconds, FirstWithoutTimer = _script == null };
        _special = new SpecialSlot();
        _director = new RunDirector { Avoid = p => ZweiAmSteuer.Core.World.Biomes.IsWater(NetSession.Biome, p) };
        _chef = new ChefRadio();
        _runRng = new DeterministicRandom(NetSession.Seed ^ 0x5EED);
        InitSupply();
        InitShift();
        if (_mode != SessionMode.Guest) ApplyProfile();
        _parts = new SessionParts { Seats = _seats, Combat = _combat, Director = _director, Draft = _draft, Special = _special, Pool = _pool, Chef = _chef, Shift = _shift };
        _draftView = new CardDraftView { Name = "CardDraftView" };
        AddChild(_draftView);
        _zoneView = new DeliveryZoneView { Name = "Lieferstopp" };
        AddChild(_zoneView);
        _zoneView2 = new DeliveryZoneView { Name = "Lieferstopp-Wahl", Secondary = true };
        AddChild(_zoneView2);
        _hudPresenter = new HudPresenter
        {
            Hud = _hud, Vehicle = _vehicle, Combat = _combat, Director = _director, Special = _special, Pool = _pool,
            Draft = _draft, Rig = _rig, DraftView = _draftView, ZoneView = _zoneView, ZoneView2 = _zoneView2,
            EnemySeen = OnEnemySeen,
        };
        // Minikarte unten rechts (06.12.2026).
        _miniMap = new MiniMap { Name = "Minikarte", Position = new Vector2(960f - MiniMap.MapSize - 10f, 540f - MiniMap.MapSize - 10f) };
        _miniMap.Init(_combat, _director, () => (_vehicle.GlobalPosition, _vehicle.Model.Heading), NetSession.Biome);
        _miniMap.Supply = _supply;
        SetUpPings();
        _hud.AddChild(_miniMap);
        _sfx = new Sfx { Name = "Sfx" };
        _sfx.SetMotifKey(ZweiAmSteuer.Core.Audio.MusicCatalog.ForBiome((int)NetSession.Biome));
        AddChild(_sfx);
        _sfx.SetVehicle(NetSession.Vehicle);
        _sfx.StartAmbience(NetSession.Biome);
        if (_mode != SessionMode.Guest) HookRunEvents();

        _aimMarker = new MeshInstance3D
        {
            Name = "AimMarker",
            Mesh = new TorusMesh { InnerRadius = 0.5f, OuterRadius = 0.8f, Material = Greybox.Mat(new Color(1f, 0.2f, 0.4f), unshaded: true) },
        };
        AddChild(_aimMarker);

        InitRelease();

        _vehicle.RoofJump.Landed += OnRoofJumpLanded;
        _vehicle.RoofJump.RequestExpired += () => _hud.Flash(Loc.T("SWAP_DECLINED"), 1.0);
        _vehicle.Shockwave += OnShockwave;
        _bus.DriftEnded += t => { if (t >= _vehicle.Model.Tuning.DriftChargeTime) _hud.Flash(Loc.T("DRIFT_TURBO"), 1.0); };

        if (_script is { FixedPads: true })
        {
            _devices[0] = InputDevice.Pad(0);
            _devices[1] = InputDevice.Pad(1);
        }
        else
        {
            AssignDevices();
            Input.JoyConnectionChanged += OnJoyConnectionChanged;
            _joyHooked = true;
        }
        InitZombieMaster(args.Any(a => a.StartsWith("--zombiemeister")));
        InitShiftLevel();
        InitHints();
        _script?.Prepare();
        if (_mode != SessionMode.Local) { _solo = false; _seats.Set(PeerOne, PeerTwo); }
        if (_zm != null && _mode != SessionMode.Local) UpdateZombieMasterSeats();
        if (_mode == SessionMode.Guest) InitGuest();

        // Onboarding im Hof (Aufgabe 3.12). Tests und Benchmark starten direkt in der Arena.
        _hofView = new CourtyardBuilder { Name = "Hof" };
        _hofView.Init(_director.Hof);
        AddChild(_hofView);
        // Schatten nach Einstellung (Leistungsrunde 10.12.2026): erst jetzt, wenn Arena und Hof stehen.
        World.GraphicsSettings.ApplyShadows(this);
        // Zombiemeister startet direkt in der Arena: der Hof ist ein Koop-Tutorial.
        bool skipHof = _script is { SkipsHof: true } || args.Contains("--ohne-hof") || _zm != null;
        bool showMenu = _mode == SessionMode.Local && !skipHof && !s_menuDone && NetSession.Transport == null;
        if (showMenu) OpenMenu();
        else if (_mode != SessionMode.Guest && !skipHof) StartHof();
        // Ohne Hof (Tests, --ohne-hof) gilt die Einstiegsstufe trotzdem, online geht sie an den Gast.
        else if (_mode != SessionMode.Guest) ApplyOnboarding();

        HookMusic();

        if (NetSession.PendingText is { } text)
        {
            _hud.Flash(text, 5.0, MessagePriority.System);
            NetSession.PendingText = null;
        }
        if (NetSession.PendingBanner is { } banner)
        {
            var parts = banner.Split('|');
            _hud.Flash(parts.Length > 1 ? Loc.F(parts[0], parts[1]) : Loc.T(parts[0]), 3.0, MessagePriority.System);
            NetSession.PendingBanner = null;
        }
    }

    public override void _ExitTree()
    {
        UnhookMusic();
        _meter.Dispose();
        if (_joyHooked) Input.JoyConnectionChanged -= OnJoyConnectionChanged;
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
        ApplyOnboarding();
        // Erste Bestellung im Hof (Gutachten 11.12.2026): ein Kunde, der bis zum Bedienen wartet.
        bool order = _combat.HasPracticeOrder;
        hof.Begin(order);
        if (order) _combat.SpawnPracticeCustomer(Courtyard.CustomerPos, Courtyard.CustomerPatience);
        _combat.PracticeServed += hof.OnServed;
        _vehicle.Teleport(new Vector3(Courtyard.StartPos.X, 0.3f, Courtyard.StartPos.Y), 0f, 0f);
        _rig.Snap();
        hof.DriftDone += () => _sfx.Play(SfxId.CardLock);
        hof.BarrierWithoutDrift += () => _hud.Flash(Loc.T("HOF_NO_DRIFT"), 1.8);
        hof.SwitchDone += () => _sfx.Play(SfxId.CardLock);
        hof.OrderDone += () => { _sfx.Play(SfxId.Delivered); _hud.Flash(Loc.T("HOF_ORDER_DONE"), 1.5, MessagePriority.Order); };
        hof.GateOpened += () => { _sfx.Play(SfxId.TeamSpirit); _hud.Flash(Loc.T("HOF_GO"), 2.0, MessagePriority.Order); };
        hof.Left += () =>
        {
            // Durchs Tor: an den Start der Arena, mit dem Tempo von eben.
            _vehicle.Teleport(ArenaStart, 0f, Mathf.Max(0f, _vehicle.Model.ForwardSpeed));
            _rig.Snap();
            _sfx.Play(SfxId.StopOpen);
            _combat.Customers.Clear();
            AnnounceShift();
            AnnounceOnboarding();
        };
        _hookSystem.BarrelLanded += p => hof.OnBlast(new System.Numerics.Vector2(p.X, p.Z));
        // Ein Fass, das am Schalter vorbeifliegt, prallt dort ab und zündet (Mauern bremsen Flugobjekte sonst nicht).
        _hookSystem.FlyingHit = p => hof.Active && !hof.SwitchHit && p.Y < 4f
            && new Vector2(p.X - Courtyard.SwitchPos.X, p.Z - Courtyard.SwitchPos.Y).Length() < 2.5f;
        // Gamepad-Wurf: zeigt der Stick ungefähr zum Schalter, landet das Fass dort.
        _hookSystem.ThrowHint = () => hof.Active && !hof.SwitchHit ? new Vector3(Courtyard.SwitchPos.X, 1f, Courtyard.SwitchPos.Y) : null;
        // Mit dem Fass an der Stoßstange auf den Schalter fahren zählt auch (Sebastian, 05.12.2026).
        _hookSystem.BumperHit = p => hof.Active && !hof.SwitchHit
            && new Vector2(p.X - Courtyard.SwitchPos.X, p.Z - Courtyard.SwitchPos.Y).Length() < Courtyard.SwitchRadius;
    }

    /// <summary>Start der Arena nach dem Hof (Strand an der Wasserkante, Gutachten 18.12.2026, Punkt 25).</summary>
    private static Vector3 ArenaStart
    {
        get
        {
            var p = ZweiAmSteuer.Core.World.Biomes.ArenaStart(NetSession.Biome);
            return new Vector3(p.X, 0.3f, p.Y);
        }
    }

    /// <summary>Hof überspringen (Enter): direkt an den Start der Arena, die Runde beginnt.</summary>
    private void SkipHof()
    {
        var hof = _director.Hof;
        if (!hof.Active) return;
        hof.Skip();
        _combat.Customers.Clear();
        _vehicle.Teleport(ArenaStart, 0f, 0f);
        _rig.Snap();
        _sfx.Play(SfxId.StopOpen);
        AnnounceOnboarding();
    }

    /// <summary>Strandpromenade (Aufgabe 3.8): Schirm-Speer, Sonnencreme-Spur, Sandburg-Trinkgeld. Campingplatz (C-38): Stinkwolke, Gas-Kettenreaktion. Kleingarten: Zwergen-Splitter, Dünger-Wolke, Fontäne. Nur der Host rechnet.</summary>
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
            case PropKind.Toilet:
                _combat.StinkCloud(p);
                _hud.Flash(Loc.T("STINK_CLOUD"), 1.2);
                break;
            case PropKind.GnomeStatue:
                _combat.GnomeShrapnel(p);
                GnomeStatuesBroken++;
                break;
            case PropKind.Fertilizer:
                _combat.AcidCloud(p);
                _hud.Flash(Loc.T("ACID_CLOUD"), 1.2);
                break;
            case PropKind.Sprinkler:
            case PropKind.Hydrant:
                _combat.Spray(p, kind == PropKind.Hydrant);
                if (kind == PropKind.Hydrant) _hud.Flash(Loc.T("HYDRANT_SPRAY"), 1.2);
                break;
            case PropKind.FishBarrel:
                _combat.FishBait(p);
                _hud.Flash(Loc.T("FISH_BAIT"), 1.2);
                break;
            case PropKind.MagmaBarrel:
                _combat.MagmaBarrel(p);
                _hud.Flash(Loc.T("MAGMA_RAM"), 1.2);
                _sfx.Play(SfxId.CardLock);
                break;
            case PropKind.Pinata:
                BreakPinata();
                break;
            case PropKind.Propane:
                // Kettenreaktion (GDD 10.2): Flaschen und Fässer in der Nähe gehen kurz danach hoch.
                GetTree().CreateTimer(PropaneChainDelay).Timeout += () => IgniteAround(pos, PropaneChainRadius);
                break;
        }
    }

    /// <summary>Geplatzte Piñatas (für Tests).</summary>
    internal int PinatasBroken { get; private set; }

    /// <summary>Piñata (Vulkan-Freizeitpark, GDD 10.2): Chaotische Sonderkarte in den Spezial-Slot; ist er voll, gibt es XP.</summary>
    private void BreakPinata()
    {
        PinatasBroken++;
        int card = _special.CardIndex < 0 ? _pool.RandomSpecial(_runRng) : -1;
        if (card >= 0)
        {
            _pool.Take(card, _combat.Stats);
            _special.Load(card, _pool[card].Special);
            _hud.Flash(Loc.T("PINATA_SPECIAL"), 1.6);
        }
        else
        {
            _combat.Resources.AddXp(Mathf.CeilToInt(_combat.Resources.XpToNext * 0.5f));
            _hud.Flash(Loc.T("PINATA_XP"), 1.2);
        }
        _sfx.Play(SfxId.CardLock);
    }

    /// <summary>Zersprungene Gartenzwerg-Statuen (für Tests).</summary>
    internal int GnomeStatuesBroken { get; private set; }

    private const float PropaneChainRadius = 6f;
    private const double PropaneChainDelay = 0.18;

    /// <summary>Zahl der Gasflaschen, die eine andere gezündet hat (für Tests).</summary>
    internal int PropaneChained { get; private set; }

    private void IgniteAround(Vector3 pos, float radius)
    {
        if (_restarting || !IsInsideTree()) return;
        foreach (var prop in ArenaBuilder.Props)
        {
            if (!IsInstanceValid(prop) || prop.IsBroken || !prop.Explosive) continue;
            if ((prop.GlobalPosition - pos).Length() > radius) continue;
            if (prop.Kind == PropKind.Propane) PropaneChained++;
            prop.Break(((prop.GlobalPosition - pos) with { Y = 0 }).Normalized() * 10f);
        }
    }

    /// <summary>
    /// Was der Kampf mit dem Fahren macht: leerer Tank = 50 % Tempo ohne Drift-Turbo (GDD 8.1), Untergrund, Klammer-Kraken
    /// bremsen, Quallen-Glibber nimmt die Haftung. Host und fahrender Gast rechnen gleich (der Gast aus dem Snapshot).
    /// </summary>
    private void ApplyCombatToDriving(bool reserve)
    {
        var m = _vehicle.Model;
        m.ExternalSpeedMultiplier = (reserve ? 0.5f : SurfaceSpeed()) * _combat.ClingSpeedFactor;
        var here = new System.Numerics.Vector2(_vehicle.GlobalPosition.X, _vehicle.GlobalPosition.Z);
        m.ExternalSpeedMultiplier *= _combat.TrapSpeedFactor(here);
        m.ExternalGripMultiplier = _combat.VehicleGripFactor(here) * _combat.TrapGripFactor(here);
        m.DriftTurboEnabled = !reserve;
    }

    /// <summary>Untergrund-Tempo: Sonnencreme schneller, flaches Wasser langsamer, Rasen am Campingplatz etwas langsamer als Kies, im Badesee wie im Meer; im Kleingarten bremsen Rasen leicht und Beete deutlich.</summary>
    private float SurfaceSpeed()
    {
        var p = new System.Numerics.Vector2(_vehicle.GlobalPosition.X, _vehicle.GlobalPosition.Z);
        if (NetSession.Biome == ZweiAmSteuer.Core.World.BiomeId.Camping)
        {
            bool lake = ZweiAmSteuer.Core.World.CampingLayout.InLake(p);
            bool firm = lake || ZweiAmSteuer.Core.World.CampingLayout.OnLane(p) || ZweiAmSteuer.Core.World.CampingLayout.OnJetty(p);
            return _combat.SurfaceSpeedFactor(p, lake) * (firm ? 1f : ZweiAmSteuer.Core.World.CampingLayout.GrassSpeedFactor);
        }
        if (NetSession.Biome == ZweiAmSteuer.Core.World.BiomeId.Harbour) return _combat.SurfaceSpeedFactor(p, false);
        if (NetSession.Biome == ZweiAmSteuer.Core.World.BiomeId.Volcano) return _combat.SurfaceSpeedFactor(p, false) * ZweiAmSteuer.Core.World.VolcanoLayout.GroundSpeed(p);
        if (NetSession.Biome == ZweiAmSteuer.Core.World.BiomeId.Garden)
        {
            bool pond = ZweiAmSteuer.Core.World.GardenLayout.InPond(p);
            return _combat.SurfaceSpeedFactor(p, pond) * ZweiAmSteuer.Core.World.GardenLayout.GroundSpeed(p);
        }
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

    /// <summary>
    /// Gamepad an- oder abgesteckt: Geräte neu zuordnen und lokal pausieren, damit niemand mitten im Kampf
    /// unbemerkt die Steuerung verliert oder bekommt. Mit Start/Esc geht es mit der angezeigten Zuordnung weiter
    /// (Codex-Prüfung T4).
    /// </summary>
    private void OnJoyConnectionChanged(long device, bool connected)
    {
        LocalInputReader.Reset();
        AssignDevices();
        if (InMenu) { _menu!.Refresh(); return; }
        string head = Loc.F(connected ? "PAD_CONNECTED" : "PAD_DISCONNECTED", device + 1);
        if (_mode == SessionMode.Local && !_endAnnounced)
        {
            _paused = true;
            _hud.Flash($"{head}\n{Loc.F("DEVICES_CHANGED", _devices[0], _devices[1])}", 999, MessagePriority.System);
        }
        else _hud.Flash(head, 1.5, MessagePriority.System);
    }

    /// <summary>
    /// Zwei Gamepads: je eins pro Spieler. Ein Gamepad: Spieler 1 Gamepad, Spieler 2 Maus + Tastatur.
    /// Kein Gamepad: Solo-Doppelsteuerung auf Maus + Tastatur. F4 tauscht die Geräte.
    /// Online braucht jeder Rechner nur ein Gerät (das erste).
    /// </summary>
    private void AssignDevices()
    {
        var pads = Pads.Source.Connected();
        if (pads.Length >= 2) { _devices[0] = InputDevice.Pad(pads[0]); _devices[1] = InputDevice.Pad(pads[1]); }
        else if (pads.Length == 1) { _devices[0] = InputDevice.Pad(pads[0]); _devices[1] = InputDevice.KeyboardMouse; }
        else { _devices[0] = InputDevice.KeyboardMouse; _devices[1] = InputDevice.KeyboardMouse; }
        if (s_devicesSwapped) (_devices[0], _devices[1]) = (_devices[1], _devices[0]);
        if (ZombieMasterSwapsDevices && _mode == SessionMode.Local) (_devices[0], _devices[1]) = (_devices[1], _devices[0]);
        UpdateSolo();
    }

    private void UpdateSolo()
    {
        if (_mode != SessionMode.Local) return;
        if (_zm != null) { UpdateZombieMasterSeats(); return; }
        bool solo = s_soloForced || _devices[0] == _devices[1];
        if (solo == _solo && _seats.IsSolo == solo) return;
        _solo = solo;
        _combat.AutoFlavor = solo;
        if (solo) _seats.Set(PeerOne, PeerOne);
        else _seats.Set(PeerOne, PeerTwo);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (_restarting) return;
        if (e is InputEventMouseButton { Pressed: true } wheel && wheel.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
        {
            LocalInputReader.WheelFlavor();
            return;
        }
        // Pad-Tasten nur von zugeordneten Geräten (Codex-Prüfung T2): ein drittes Pad auf dem Tisch pausiert nichts.
        if (e is InputEventJoypadButton jb && !IsAssignedPad(jb.Device)) return;
        bool test = InputActions.TestKeys;
        if (InPauseMenu)
        {
            // Pausenmenü: Kurztasten wie bisher (M/Y Hauptmenü, Rücktaste/Select neu); den Rest erledigt das Menü.
            if (InputActions.Pressed(e, InputActions.Pause)) ClosePause();
            else if (InputActions.Pressed(e, InputActions.ToMenu)) { ClosePause(); BackToMenu(); }
            else if (InputActions.Pressed(e, InputActions.Restart)) { ClosePause(); Restart(notifyPeer: true); }
            return;
        }
        if (InMenu) return; // Das Menü bedient sich über die UI-Aktionen selbst.
        if (HandleReleaseInput(e)) return;
        if (InputActions.Pressed(e, InputActions.ToMenu) && _paused && _mode == SessionMode.Local) BackToMenu();
        else if (InputActions.Pressed(e, InputActions.Pause)) TogglePause();
        else if (InputActions.Pressed(e, InputActions.Help)) ShowHelp();
        else if (InputActions.Pressed(e, InputActions.Restart)) RequestRestart();
        else if (InputActions.Pressed(e, InputActions.SkipHof) && _mode != SessionMode.Guest) SkipHof();
        else if (InputActions.Pressed(e, InputActions.ToggleSolo) && _mode == SessionMode.Local)
        {
            s_soloForced = !s_soloForced;
            UpdateSolo();
            _hud.Flash(Loc.T(!_solo ? "SOLO_OFF" : SoloRelaxed ? "SOLO_ON_RELAXED" : "SOLO_ON"), 1.5, MessagePriority.System);
        }
        else if (InputActions.Pressed(e, InputActions.TogglePs1))
        {
            _ps1.Toggle();
            _hud.Flash(Loc.T(_ps1.Enabled ? "PS1_ON" : "PS1_OFF"), 1.5, MessagePriority.System);
        }
        else if (InputActions.Pressed(e, InputActions.ToggleLanguage))
        {
            Loc.Toggle();
            s_language = Loc.Current;
            _hud.RefreshHelp();
            _hud.Flash(Loc.T("LANGUAGE"), 1.5, MessagePriority.System);
        }
        else if (InputActions.Pressed(e, InputActions.HostSteam) && _mode == SessionMode.Local && BuildInfo.Allows(PlayMode.OnlineHost))
            _hud.Flash(HostSteamMessage(), 4.0, MessagePriority.System);
        else if (InputActions.Pressed(e, InputActions.HostLan) && _mode == SessionMode.Local && BuildInfo.Allows(PlayMode.OnlineHost))
            _hud.Flash(HostLanMessage(), 4.0, MessagePriority.System);
        else if (InputActions.Pressed(e, InputActions.JoinLan) && _mode == SessionMode.Local)
            _hud.Flash(JoinLanMessage(), 4.0, MessagePriority.System);
        else if (InputActions.Pressed(e, InputActions.LeaveSession) && NetSession.Transport != null)
        {
            NetSession.Close(silent: false);
            ReloadRun();
        }
        else if (InputActions.Pressed(e, InputActions.NetDetails) && _mode != SessionMode.Local)
            _netDetails = !_netDetails;
        // Testtasten: nur Debug-Build oder --testtasten
        else if (test && InputActions.Pressed(e, InputActions.DebugTuning)) ReloadTuning();
        else if (test && InputActions.Pressed(e, InputActions.DebugDevices))
        {
            s_devicesSwapped = !s_devicesSwapped;
            AssignDevices();
            _hud.Flash($"Spieler 1: {_devices[0]} · Spieler 2: {_devices[1]}", 1.5, MessagePriority.System);
        }
        else if (test && InputActions.Pressed(e, InputActions.DebugStress) && _mode != SessionMode.Guest)
        {
            _combat.StressTest = !_combat.StressTest;
            _hud.Flash(_combat.StressTest ? "Stresstest: 300 Gegner" : "Stresstest aus", 1.5, MessagePriority.System);
        }
        else if (test && InputActions.Pressed(e, InputActions.DebugSkipMinute) && _mode != SessionMode.Guest && !_endAnnounced)
            SkipMinute();
    }

    /// <summary>
    /// Pause (Esc / Start), nur lokal. Nach Rundenende startet Start neu (so steht es auf dem Endbildschirm).
    /// Online gibt es keine Pause, Start startet dort aber auch nicht mehr beide Rechner neu (Codex-Prüfung T2).
    /// </summary>
    private void TogglePause()
    {
        if (_endAnnounced)
        {
            Restart(notifyPeer: true);
            return;
        }
        if (_mode != SessionMode.Local)
        {
            _hud.Flash(Loc.T("NET_NO_PAUSE"), 2.5, MessagePriority.System);
            return;
        }
        // Gamepad-Wechsel pausiert ohne Menü (Hinweis im Banner); Start geht dann direkt weiter.
        if (_paused)
        {
            _paused = false;
            _hud.Flash("", 0.01);
            return;
        }
        OpenPause();
    }

    /// <summary>
    /// Hilfe (F1, Testrunde 07.12.2026): lokal die Pause mit der Steuerungs-Seite; online gibt es keine Pause,
    /// dort steht die Steuerung ein paar Sekunden im Banner.
    /// </summary>
    private void ShowHelp()
    {
        if (_endAnnounced) return;
        if (_mode == SessionMode.Local) OpenPause(help: true);
        else _hud.Flash($"{Loc.T("HELP_1")}\n{Loc.T("HELP_2")}", 8.0, MessagePriority.System);
    }

    private bool _paused;
    private int _repairKitsSeen;
    private ulong _restartArmedUntilMs;
    private const ulong RestartConfirmMs = 3000;

    /// <summary>
    /// Rücktaste / Select: nach Rundenende oder aus der Pause sofort neu, sonst erst beim zweiten Druck innerhalb
    /// von drei Sekunden, damit ein Versehen nicht den Run verwirft (online auf beiden Rechnern).
    /// </summary>
    private void RequestRestart()
    {
        ulong now = Time.GetTicksMsec();
        if (_endAnnounced || _paused || now < _restartArmedUntilMs)
        {
            _restartArmedUntilMs = 0;
            Restart(notifyPeer: true);
            return;
        }
        _restartArmedUntilMs = now + RestartConfirmMs;
        _hud.Flash(Loc.T("RESTART_CONFIRM"), RestartConfirmMs / 1000.0, MessagePriority.System);
    }

    private bool IsAssignedPad(int joyId)
    {
        foreach (var d in _devices)
            if (d.Kind == InputDeviceKind.Gamepad && d.JoyId == joyId) return true;
        return false;
    }

    private static string JoinAddress() =>
        OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--join="))?.Substring("--join=".Length) ?? "127.0.0.1";

    private void Restart(bool notifyPeer)
    {
        if (notifyPeer && _mode != SessionMode.Local && NetSession.Transport is { } t)
        {
            NetSession.SendRestart(t, _order);
        }
        ReloadRun();
    }

    private bool _restarting;

    /// <summary>Run neu beginnen: <see cref="Game"/> tauscht den Run aus (C-06), ohne Game wird die Szene neu geladen.</summary>
    private void ReloadRun()
    {
        _restarting = true;
        Game.Restart(this);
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
        long tMain = Stopwatch.GetTimestamp();
        PhysicsProcessInner(delta);
        MainMs = Stopwatch.GetElapsedTime(tMain).TotalMilliseconds;
    }

    /// <summary>Rechenzeit des ganzen Main-Ticks (Benchmark): Rest vom Physik-Frame sind Engine-Physik und andere Nodes.</summary>
    public double MainMs { get; private set; }

    private void PhysicsProcessInner(double delta)
    {
        if (_restarting) return;
        SteamTransport.RunCallbacks();
        if (_mode == SessionMode.Guest)
        {
            GuestTick((float)delta);
            return;
        }
        if (_mode == SessionMode.Local && NetSession.Transport != null) PrepareWelcomeOnboarding();
        if (_mode == SessionMode.Local && NetSession.PumpLobby())
        {
            // Der Host hat ein Duell gewählt: der Gast wechselt in die Duell-Szene (Protokoll 27).
            if (NetSession.Mode == SessionMode.Guest && NetSession.GameMode == Core.Net.NetGameMode.Duel) Game.DuelMode = true;
            // Ebenso ins Rennen (Protokoll 36).
            if (NetSession.Mode == SessionMode.Guest && NetSession.GameMode == Core.Net.NetGameMode.Race) Game.RaceMode = true;
            ReloadRun();
            return;
        }
        _script?.Frame();
        if (_restarting) return; // Neustart ist angefordert, dieser Run endet mit dem Bild.
        if (InMenu) return; // Simulation steht, solange das Hauptmenü offen ist.
        if (_script != null && _mode == SessionMode.Local) _script.Lobby();
        if (_mode == SessionMode.Host && !HostReceive()) return;

        if (_paused || PhotoFrozen) return;
        float realDt = (float)delta;
        _tick++;

        bool ended = _combat.Resources.IsWrecked || _director.Finished;
        if (ended)
        {
            if (!_endAnnounced)
            {
                MarkEnd();
                _hud.ShowEnd(_zm != null ? ZombieMasterEnd() : EndText());
                if (_director.Finished) _sfx.Play(SfxId.MotifVictory);
            }
            _endAnnounced = true;
            if (_mode == SessionMode.Host) HostSend();
            WatchState();
            UpdateHud();
            _script?.Check(_tick);
            return;
        }

        ReadPackets();

        // Kartenwahl (Aufgabe 1.16): Eingaben gehen an die Wahl, das Spiel läuft in 90 % Zeitlupe.
        if (!_draft.Active) TryBeginDraft();
        if (_draft.Active) DraftTick(realDt);
        _timeScale = TickTimeScale();
        float dt = realDt * _timeScale;
        _drafts.Tick(dt);

        HandleHorns(dt);
        HandlePings();
        if (!_draft.Active) HandleSwapButtons();

        ref readonly var driverPacket = ref _packets[_seats.DriverPeer - 1];
        ref readonly var gunnerPacket = ref _packets[_seats.GunnerPeer - 1];
        var driver = _draft.Active ? default : ControlInterpreter.AsDriver(driverPacket);
        var gunner = SoloRelaxed ? RelaxedGunner(gunnerPacket, dt) : ControlInterpreter.AsGunner(gunnerPacket);
        // 150 ms Rewind-Toleranz (GDD 15.2): Zielt der Gast, wird sein Zielpunkt auf die heutige Lage umgerechnet.
        if (_mode == SessionMode.Host && _seats.GunnerPeer == PeerTwo)
            gunner = gunner with { AimWorldXZ = _lag.CompensateAim(gunner.AimWorldXZ, gunnerPacket.ViewTick, _tick, _combat.Enemies) };
        var aim = new Vector3(gunner.AimWorldXZ.X, 1f, gunner.AimWorldXZ.Y);
        if (_script is { AimsAhead: true })
        {
            aim = _vehicle.GlobalPosition + new Vector3(10f, 1f, 0f);
            gunner = gunner with { AimWorldXZ = new System.Numerics.Vector2(aim.X, aim.Z) };
        }
        // Solo entspannt: Der Haken zielt dorthin, wohin der Spieler zeigt (rechter Stick · Maus), nicht auf das Ziel des Automaten.
        var hookAim = SoloRelaxed ? new Vector3(gunnerPacket.AimWorldXZ.X, 1f, gunnerPacket.AimWorldXZ.Y) : aim;

        // Doppelpedal (Fahrschulwagen): der Fahrlehrer bremst mit; ein Stopp unter seiner Bremse zählt nicht als Ansage.
        bool teacherBrakes = !_seats.IsSolo && !_draft.Active && gunner.Brake && Vehicles.HasDualBrake(VehicleController.Kind);
        driver = ControlInterpreter.WithTeacherBrake(driver, teacherBrakes, _vehicle.Model.ForwardSpeed);
        _combat.TeacherBraking = teacherBrakes;

        // Reserve-Stottern (GDD 8.1): leerer Tank = 50 % Tempo, kein Drift-Turbo.
        ApplyStatsToTuning();
        bool reserve = _combat.Resources.IsReserve;
        ApplyCombatToDriving(reserve);

        _vehicle.Simulate(driver, aim, dt, _timeScale);
        if (!_director.Hof.Active) TickWaterRescue(dt);

        // Im Hof steht die Runde: kein Kampf, keine Chefin, nur die drei Hof-Aufgaben.
        bool inHof = _director.Hof.Active;
        if (inHof)
            _director.Hof.Update(new System.Numerics.Vector2(_vehicle.GlobalPosition.X, _vehicle.GlobalPosition.Z), _vehicle.Model.IsDrifting, dt);

        _combatWatch.Restart();
        var snap = VehicleSnap(driver.Throttle);
        if (!inHof)
        {
            TickZombieMaster(dt, snap);
            _combat.SpeakerBeatWait = (float)(Game.Current?.Music?.UntilEighth() ?? 0.0);
            _combat.RouteGoal = _director.RouteGoal;
            _combat.Tick(snap, gunner.AimWorldXZ, gunner.Fire && !_draft.Active, dt, gunner.Special && !_draft.Active, gunner.Flavor && !_draft.Active);
            if (_combat.VehiclePush != System.Numerics.Vector2.Zero) _vehicle.Shove(_combat.VehiclePush * dt * 6f);
            if (_combat.VehicleKick != System.Numerics.Vector2.Zero) _vehicle.Shove(_combat.VehicleKick); // Schockwelle, Tentakel, Gasflasche
            _vehicle.Bump(_combat.RamHitsThisTick);
        }
        else _combat.PracticeTick(snap, gunner.AimWorldXZ, gunner.Fire && !_draft.Active, dt, gunner.Flavor && !_draft.Active);
        _hookSystem.Tick(gunner.Hook && !_draft.Active, hookAim, dt, padAim: !gunnerPacket.Has(InputButtons.KeyboardMouse) && _script == null);
        _special.Tick(dt, _combat.Stats, _combat, snap.Pos);
        if (_combat.RepairKitsPicked != _repairKitsSeen)
        {
            _repairKitsSeen = _combat.RepairKitsPicked;
            _hud.Flash(Loc.F("REPAIR_KIT_PICKED", (int)(ZweiAmSteuer.Core.Combat.CombatWorld.RepairKitFraction * 100f)), 1.8);
            _sfx.Play(SfxId.CardLock);
        }
        DrainBlasts();
        _director.Tick(dt, snap.Pos, _runRng, _combat.ArenaHalfExtent);
        if (!inHof)
        {
            _combat.Report.Seconds += dt;
            TickChef(dt, driver);
            TickShift(dt);
            TickSupply(dt, snap.Pos);
        }
        _combatWatch.Stop();
        double ms = _combatWatch.Elapsed.TotalMilliseconds;
        _combatMsAvg = _combatMsAvg * 0.95 + ms * 0.05;
        _script?.Record(ms);
        if (_mode == SessionMode.Host) _lag.Record(_tick, _combat.Enemies);
        long t0 = Stopwatch.GetTimestamp();
        _renderer.Render(_combat, _vehicle.GlobalPosition, delta);
        _hatch.Show(_combat, (float)delta);
        ShowPings((float)delta);
        RenderMs = Stopwatch.GetElapsedTime(t0).TotalMilliseconds;

        _rig.SetGunnerAimWorld(aim);
        _rig.TurboActive = _vehicle.Model.IsTurbo;
        _aimMarker.GlobalPosition = aim with { Y = 0.1f };
        float s = (gunner.Fire ? 1.4f : (gunner.Hook ? 0.7f : 1f)) * BeatScale();
        _aimMarker.Scale = new Vector3(s, 1f, s);
        _lastAim = gunner.AimWorldXZ;

        t0 = Stopwatch.GetTimestamp();
        if (_mode == SessionMode.Host) HostSend();
        WatchState();
        UpdateHud();
        HudMs = Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
        _script?.Check(_tick);
    }

    /// <summary>Rechenzeit fürs Zeichnen der Gegner und Effekte im letzten Tick (Benchmark, Leistungsrunde 10.12.2026).</summary>
    public double RenderMs { get; private set; }
    /// <summary>Rechenzeit für Netz-Senden, Zustandswechsel und HUD im letzten Tick (Benchmark).</summary>
    public double HudMs { get; private set; }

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
        // Testlauf: beide Eingaben vom Skript, online nur die eigene. Sonst die echten Geräte.
        bool scripted = _script?.Fill(_tick, _packets) ?? false;
        if (!scripted && _script?.LocalPacket(_tick) is { } own)
        {
            _packets[0] = own;
            scripted = true;
        }
        if (!scripted)
        {
            var viewport = GetViewport();
            // Solo entspannt: normale Fahrer-Belegung (RT Gas, LT Bremse), kein Auto-Gas.
            _packets[0] = LocalInputReader.Read(_devices[0], _solo && !SoloRelaxed, _rig, viewport, _tick);
            if (_mode == SessionMode.Local)
                _packets[1] = _solo ? _packets[0] : LocalInputReader.Read(_devices[1], false, _rig, viewport, _tick);
        }
        ReadMasterPacket(scripted);
        if (_mode == SessionMode.Host) HostPackets(scripted);
    }

    private string _swapRequestText = "";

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
                _swapRequestText = Loc.F("SWAP_REQUEST", peer, partner);
                _hud.Flash(_swapRequestText, RoofJumpController.RequestWindow, MessagePriority.Danger);
            }
            // Bestätigt: Die Anfrage hat sich erledigt, die Mitte ist frei für die Rollenkarte nach der Landung.
            else if (before == RoofJumpState.Requested && _vehicle.RoofJump.IsJumping) _hud.Withdraw(_swapRequestText);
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
        foreach (var target in _combat.IceBallLaunches)
        {
            SpawnIceBallFlight(target);
            if (_mode == SessionMode.Host) QueueIceBallEvent(target);
        }
        _combat.IceBallLaunches.Clear();
        foreach (var p in _combat.PressLaunches)
        {
            SpawnPressBlock(p);
            if (_mode == SessionMode.Host) QueuePressEvent(p);
        }
        _combat.PressLaunches.Clear();
        foreach (var target in _combat.BouquetLaunches)
        {
            SpawnBouquetFlight(target);
            if (_mode == SessionMode.Host) QueueBouquetEvent(target);
        }
        _combat.BouquetLaunches.Clear();
        foreach (var (from, dir) in _combat.FamilyPizzaLaunches)
        {
            SpawnFamilyPizza(from, dir);
            if (_mode == SessionMode.Host) QueueLaunchEvent(NetEvent.FamilyPizzaLaunch, from, dir);
        }
        _combat.FamilyPizzaLaunches.Clear();
        foreach (var (from, dir) in _combat.FoamLaunches)
        {
            SpawnFoam(from, dir);
            if (_mode == SessionMode.Host) QueueLaunchEvent(NetEvent.FoamLaunch, from, dir);
        }
        _combat.FoamLaunches.Clear();
        DrainSigns();
        _combat.ClippingClouds.Clear(); // kommen als Blast (Clippings) zur Optik
        if (_combat.ClogStarted)
        {
            _combat.ClogStarted = false;
            _hud.Flash(Loc.T("MOWER_CLOGGED_FLASH"), 2.5);
        }
        foreach (bool ok in _combat.SortEvents) _sfx.Play(ok ? SfxId.Pop : SfxId.Jam);
        _combat.SortEvents.Clear();
        foreach (var b in _combat.Blasts)
        {
            SpawnBlast(b.Pos, b.Radius, b.Kind);
            if (_mode == SessionMode.Host) QueueBlastEvent(b);
        }
        _combat.Blasts.Clear();
    }

    private Node3D? _familyPizza;
    private Tween? _familyPizzaTween;

    /// <summary>Familienpizza fliegt zur Seite los (nur Optik). Jeder Abpraller kommt als Blast und lenkt sie dorthin um.</summary>
    private void SpawnFamilyPizza(System.Numerics.Vector2 from, System.Numerics.Vector2 dir)
    {
        if (_familyPizza != null && IsInstanceValid(_familyPizza)) _familyPizza.QueueFree();
        var pizza = new Node3D { Name = "Familienpizza" };
        pizza.AddChild(Greybox.Cylinder(1.3f, 0.18f, new Color(0.98f, 0.72f, 0.3f), Vector3.Zero));
        pizza.AddChild(Greybox.Cylinder(1.1f, 0.2f, new Color(0.85f, 0.22f, 0.15f), new Vector3(0, 0.02f, 0)));
        foreach (var (x, z) in new[] { (0.5f, 0.2f), (-0.4f, 0.45f), (-0.2f, -0.5f), (0.35f, -0.35f) })
            pizza.AddChild(Greybox.Cylinder(0.18f, 0.22f, new Color(0.6f, 0.1f, 0.08f), new Vector3(x, 0.04f, z)));
        AddChild(pizza);
        var start = new Vector3(from.X, 1.2f, from.Y);
        pizza.GlobalPosition = start;
        _familyPizza = pizza;
        MoveFamilyPizza(start + new Vector3(dir.X, 0f, dir.Y) * CombatWorld.FamilyPizzaRange, CombatWorld.FamilyPizzaRange / CombatWorld.FamilyPizzaSpeed);
        _sfx.Play(SfxId.Special);
    }

    /// <summary>Familienpizza zur Stelle gleiten lassen und danach verschwinden, falls kein weiterer Abpraller kommt.</summary>
    private void MoveFamilyPizza(Vector3 to, float seconds)
    {
        if (_familyPizza == null || !IsInstanceValid(_familyPizza)) return;
        var pizza = _familyPizza;
        _familyPizzaTween?.Kill();
        var tween = pizza.CreateTween();
        tween.SetParallel(false);
        tween.TweenProperty(pizza, "global_position", to, seconds);
        tween.Parallel().TweenProperty(pizza, "rotation:y", pizza.Rotation.Y + seconds * 25f, seconds);
        tween.TweenInterval(0.6f);
        tween.TweenCallback(Callable.From(pizza.QueueFree));
        _familyPizzaTween = tween;
    }

    /// <summary>Löschschaum-Flut: weiße Schaumballen quellen im Kegel auf und zerfallen (nur Optik; Wirkung rechnet der Kampf).</summary>
    private void SpawnFoam(System.Numerics.Vector2 from, System.Numerics.Vector2 dir)
    {
        var side = new System.Numerics.Vector2(-dir.Y, dir.X);
        for (int k = 0; k < 12; k++)
        {
            float along = 3f + (k / 11f) * (CombatWorld.FoamRange - 3f);
            float spread = ((k % 3) - 1) * along * 0.45f;
            var p = from + dir * along + side * spread;
            float size = 0.8f + along * 0.12f;
            var puff = new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = 1f, Height = 1.2f, RadialSegments = 10, Rings = 5, Material = Greybox.Mat(new Color(0.96f, 0.98f, 1f)) },
                Scale = Vector3.One * 0.2f,
            };
            AddChild(puff);
            puff.GlobalPosition = new Vector3(p.X, 0.4f, p.Y);
            var tween = puff.CreateTween();
            tween.TweenProperty(puff, "scale", Vector3.One * size, 0.15f + k * 0.02f);
            tween.TweenInterval(0.9f);
            tween.TweenProperty(puff, "scale", Vector3.One * 0.05f, 0.5f);
            tween.TweenCallback(Callable.From(puff.QueueFree));
        }
        _sfx.Play(SfxId.Special);
    }

    /// <summary>Brautstrauß fliegt im hohen Bogen aus dem Schiebedach zur Zielstelle (nur Optik; das Balgen kommt als Blast).</summary>
    private void SpawnBouquetFlight(System.Numerics.Vector2 target)
    {
        var bouquet = new Node3D { Name = "Brautstrauss" };
        bouquet.AddChild(Greybox.Box(new Vector3(0.25f, 0.7f, 0.25f), new Color(0.3f, 0.6f, 0.25f), new Vector3(0, -0.35f, 0)));
        bouquet.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.45f, Height = 0.7f, RadialSegments = 10, Rings = 5, Material = Greybox.Mat(new Color(1f, 0.62f, 0.72f)) } });
        AddChild(bouquet);
        Vector3 from = _vehicle.GlobalPosition + new Vector3(0f, 2.2f, 0f);
        var to = new Vector3(target.X, 0.5f, target.Y);
        bouquet.GlobalPosition = from;
        float height = 6f + from.DistanceTo(to) * 0.3f;
        var tween = bouquet.CreateTween();
        tween.TweenMethod(Callable.From<float>(t =>
        {
            if (!IsInstanceValid(bouquet)) return;
            bouquet.GlobalPosition = from.Lerp(to, t) + Vector3.Up * (4f * height * t * (1f - t));
            bouquet.RotationDegrees = new Vector3(0, 0, t * 540f);
        }), 0f, 1f, CombatWorld.BouquetFlightSeconds);
        tween.TweenCallback(Callable.From(bouquet.QueueFree));
        _sfx.Play(SfxId.Special);
    }

    /// <summary>Eiskugel fliegt im Bogen vom Dach zur Zielstelle (nur Optik; der Treffer kommt als Blast).</summary>
    private void SpawnIceBallFlight(System.Numerics.Vector2 target)
    {
        var ball = new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 0.9f, Height = 1.8f, RadialSegments = 12, Rings = 6, Material = Greybox.Mat(new Color(0.75f, 0.95f, 1f)) },
        };
        AddChild(ball);
        Vector3 from = _vehicle.GlobalPosition + new Vector3(0f, 2.6f, 0f);
        var to = new Vector3(target.X, 0.5f, target.Y);
        ball.GlobalPosition = from;
        float height = 4f + from.DistanceTo(to) * 0.25f;
        var tween = ball.CreateTween();
        tween.TweenMethod(Callable.From<float>(t =>
        {
            if (!IsInstanceValid(ball)) return;
            ball.GlobalPosition = from.Lerp(to, t) + new Vector3(0f, 4f * height * t * (1f - t), 0f);
        }), 0f, 1f, CombatWorld.IceBallFlightSeconds);
        tween.TweenCallback(Callable.From(ball.QueueFree));
        _sfx.Play(SfxId.Special);
    }

    /// <summary>
    /// Pressladung (Müllblock), Heuballen-Walze oder kleiner Heuballen aus dem Korb rollt vom Wagen los (nur Optik;
    /// Treffer rechnet der Kampf).
    /// </summary>
    private void SpawnPressBlock(PressLaunch p)
    {
        bool small = p.Kind == RollKind.Bale;
        bool hay = p.Kind == RollKind.HayBale || small;
        var block = new Node3D { Name = small ? "Heuballen_klein" : hay ? "Heuballen" : "Pressblock" };
        AddChild(block);
        if (small)
        {
            // Kleiner Ballen: halb so groß wie die Walze, eine Schnur.
            var bale = Greybox.Cylinder(0.85f, 1.9f, new Color(0.9f, 0.8f, 0.4f), Vector3.Zero);
            bale.RotationDegrees = new Vector3(0, 0, 90);
            block.AddChild(bale);
            block.AddChild(Greybox.Box(new Vector3(0.1f, 1.75f, 1.75f), new Color(0.55f, 0.36f, 0.24f), Vector3.Zero));
        }
        else if (hay)
        {
            // Runder Heuballen: liegender Zylinder mit Schnur.
            var bale = Greybox.Cylinder(1.5f, 3.2f, new Color(0.96f, 0.84f, 0.42f), Vector3.Zero);
            bale.RotationDegrees = new Vector3(0, 0, 90);
            block.AddChild(bale);
            block.AddChild(Greybox.Box(new Vector3(0.12f, 3.05f, 3.05f), new Color(0.55f, 0.36f, 0.24f), new Vector3(0.7f, 0f, 0f)));
            block.AddChild(Greybox.Box(new Vector3(0.12f, 3.05f, 3.05f), new Color(0.55f, 0.36f, 0.24f), new Vector3(-0.7f, 0f, 0f)));
        }
        else
        {
            block.AddChild(Greybox.Box(new Vector3(3.4f, 2f, 2f), new Color(0.42f, 0.4f, 0.32f), Vector3.Zero));
            // Bunte Reste im Block: gelb, grün, blau.
            block.AddChild(Greybox.Box(new Vector3(0.7f, 0.5f, 2.05f), new Color(1f, 0.85f, 0.15f), new Vector3(-0.9f, 0.4f, 0f)));
            block.AddChild(Greybox.Box(new Vector3(0.6f, 0.6f, 2.05f), new Color(0.3f, 0.75f, 0.3f), new Vector3(0.6f, -0.3f, 0f)));
            block.AddChild(Greybox.Box(new Vector3(2.0f, 0.3f, 2.05f), new Color(0.3f, 0.45f, 1f), new Vector3(0.2f, 0.75f, 0f)));
        }
        float range = small ? CombatWorld.BaleRange : hay ? CombatWorld.HayBaleRange : CombatWorld.PressRange;
        float speed = small ? CombatWorld.BaleSpeed : hay ? CombatWorld.HayBaleSpeed : CombatWorld.PressSpeed;
        var from = new Vector3(p.From.X, small ? 0.6f : 1f, p.From.Y);
        var dir = new Vector3(p.Dir.X, 0f, p.Dir.Y);
        float seconds = range / speed;
        block.GlobalPosition = from;
        block.LookAt(from + dir, Vector3.Up);
        var facing = block.Basis;
        var tween = block.CreateTween();
        tween.TweenMethod(Callable.From<float>(t =>
        {
            if (!IsInstanceValid(block)) return;
            block.GlobalPosition = from + dir * range * t;
            // Rollt: eine Umdrehung je 6 m Weg.
            block.Basis = facing * new Basis(Vector3.Right, -range * t / 6f * Mathf.Tau);
        }), 0f, 1f, seconds);
        tween.TweenCallback(Callable.From(block.QueueFree));
        _sfx.Play(SfxId.Special);
    }

    private void SpawnBlast(System.Numerics.Vector2 p, float r, BlastKind kind)
    {
        Color c = kind switch
        {
            BlastKind.Mortar => new Color(1f, 0.97f, 0.85f, 0.85f),
            BlastKind.GreaseFire => new Color(1f, 0.45f, 0.05f, 0.85f),
            BlastKind.Speaker => new Color(1f, 0.9f, 0.2f, 0.6f),
            BlastKind.Shatter => new Color(0.6f, 0.95f, 1f, 0.85f),
            BlastKind.IceBall => new Color(0.7f, 0.95f, 1f, 0.9f),
            BlastKind.Press => new Color(0.6f, 0.55f, 0.35f, 0.9f),
            BlastKind.HayBale => new Color(0.96f, 0.84f, 0.42f, 0.85f),
            BlastKind.Clippings => new Color(0.55f, 0.85f, 0.35f, 0.55f),
            BlastKind.Bouquet => new Color(1f, 0.62f, 0.72f, 0.7f),
            BlastKind.Pizza => new Color(0.98f, 0.72f, 0.3f, 0.8f),
            BlastKind.Foam => new Color(0.95f, 0.98f, 1f, 0.6f),
            BlastKind.Fire => new Color(1f, 0.45f, 0.08f, 0.85f),
            BlastKind.Extinguish => new Color(0.8f, 0.85f, 0.9f, 0.6f),
            BlastKind.Cones => new Color(1f, 0.5f, 0.1f, 0.7f),
            BlastKind.WaterSurge => new Color(0.45f, 0.75f, 1f, 0.7f),
            BlastKind.Bale => new Color(0.9f, 0.8f, 0.4f, 0.8f),
            BlastKind.Splat => new Color(0.93f, 0.95f, 0.85f, 0.8f),
            BlastKind.Thorns => new Color(0.35f, 0.6f, 0.2f, 0.8f),
            BlastKind.Magma => new Color(1f, 0.4f, 0.05f, 0.9f),
            BlastKind.Net => new Color(0.75f, 0.65f, 0.45f, 0.7f),
            BlastKind.Boo => new Color(0.7f, 0.85f, 1f, 0.6f),
            _ => new Color(1f, 1f, 1f, 0.7f),
        };
        // Familienpizza: jeder Abpraller lenkt die fliegende Pizza zur Trefferstelle.
        if (kind == BlastKind.Pizza) MoveFamilyPizza(new Vector3(p.X, 1.2f, p.Y), 0.08f);
        var at = new Vector3(p.X, 0.3f, p.Y);
        // Boss-Angriffe ohne Feuer (Kot, Fisch, Dornen, Netz, Schreck): Brocken in ihrer Farbe statt Blitz und Rauch.
        bool debris = kind is BlastKind.Splat or BlastKind.Thorns or BlastKind.Net or BlastKind.Boo;
        SpawnExplosion(at, r, c, punch: !debris);
        if (debris || kind == BlastKind.Magma) World.LightEffects.AddDebris(this, at, r, c, spikes: kind == BlastKind.Thorns);
        PlayBlast(SoundOf(kind));
    }

    /// <summary>Ton je Einschlag. Jede Art hat einen (30.12.2026); vorher blieben einfache Explosion, Schockwelle, Splittern und Schaum stumm.</summary>
    internal static SfxId SoundOf(BlastKind kind) => kind switch
    {
        BlastKind.Speaker or BlastKind.Boo => SfxId.Shockwave,
        BlastKind.Shatter => SfxId.Shatter,
        BlastKind.Foam or BlastKind.Splat or BlastKind.WaterSurge => SfxId.Splash,
        BlastKind.Clippings or BlastKind.Bouquet or BlastKind.Pizza or BlastKind.Extinguish or BlastKind.Cones or BlastKind.Bale
            or BlastKind.Thorns or BlastKind.Net => SfxId.Pop,
        _ => SfxId.Explosion,
    };

    private readonly Dictionary<SfxId, ulong> _blastSoundAt = new();

    /// <summary>Gleiche Einschläge kurz hintereinander (Kettenreaktion, acht Dornen auf einmal) klingen wie einer.</summary>
    private void PlayBlast(SfxId id)
    {
        ulong now = Time.GetTicksMsec();
        if (_blastSoundAt.TryGetValue(id, out ulong last) && now - last < 90) return;
        _blastSoundAt[id] = now;
        _sfx.Play(id);
    }

    /// <summary>Fass, Granate oder geworfene Beute: weißer Ring mit Ton.</summary>
    private void SpawnExplosion(Vector3 center, float r)
    {
        SpawnExplosion(center, r, new Color(1f, 1f, 1f, 0.7f));
        PlayBlast(SfxId.Explosion);
    }

    private void SpawnExplosion(Vector3 center, float r, Color color, bool punch = true)
    {
        FeelExplosion(center, r);
        var ring = new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = 0.85f, OuterRadius = 1f, Material = Greybox.Mat(color, unshaded: true) },
        };
        AddChild(ring);
        ring.GlobalPosition = center with { Y = 0.3f };
        var tween = ring.CreateTween();
        tween.TweenProperty(ring, "scale", new Vector3(r, 1f, r), 0.25).From(new Vector3(0.5f, 1f, 0.5f));
        tween.TweenCallback(Callable.From(ring.QueueFree));
        if (punch) World.LightEffects.AddPunch(this, center, r, color);
    }

    private void UpdateHud()
    {
        _hudPresenter.Update(SeatsText, NetHudText, _combatMsAvg, Dt);
        _vehicle.TickRoleMarkers(Dt, _seats.DriverPeer, _solo || _zm != null || InMenu);
        UpdateFireRam();
        TickHints();
    }

    private HudPresenter.Seats SeatsText()
    {
        string Device(int peer) => _mode switch
        {
            SessionMode.Local => _devices[peer - 1].ToString(),
            _ => (peer == PeerOne) == (_mode == SessionMode.Host) ? _devices[0].ToString() : "online",
        };
        return new HudPresenter.Seats(_seats.DriverPeer, Device(_seats.DriverPeer), _seats.GunnerPeer, Device(_seats.GunnerPeer), _solo, SoloRelaxed);
    }

    public static string FlavorKey(IceFlavor f) => HudPresenter.FlavorKey(f);

    private string SpecialName(SpecialEffect e) => _hudPresenter.SpecialName(e);
}
