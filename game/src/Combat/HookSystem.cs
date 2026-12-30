using System;
using Godot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Vehicle;
using ZweiAmSteuer.UI;
using ZweiAmSteuer.World;
using CVec2 = System.Numerics.Vector2;

namespace ZweiAmSteuer.Combat;

/// <summary>
/// Magnet-Greifhaken in der Szene (GDD 6, Aufgabe 1.9). Den Zeitablauf entscheidet <see cref="HookController"/>,
/// dieser Node sucht Ziele (großzügiger Soft-Lock um den Zielpunkt), zeigt Seil, Ladung und Landepunkt und führt aus:
/// packen (bis zu drei Stück, jedes auf eigenem Platz rund um den Wagen), im Bogen auf den Zielpunkt werfen, Stoßstangen-Bombe,
/// Anker-Schwung, XP-Staubsauger und Tank anzapfen. Überarbeitet 06.12.2026 nach Sebastians Testlauf.
/// </summary>
public partial class HookSystem : Node3D
{
    public const float SoftLockRadius = 5f;
    public const float Gravity = 20f;

    /// <summary>
    /// Plätze rund um den Wagen (links, rechts, hinten; vorn sitzt die Stoßstangen-Bombe), in Fahrzeug-Koordinaten ab
    /// Wagenmitte. Sebastian 06.12.2026: nicht mehr auf dem Dach, sondern außen am Wagen, und bei Feindkontakt explodieren.
    /// </summary>
    private static readonly Vector3[] SlotOffsets = { new(-1.75f, 0.8f, 0.3f), new(1.75f, 0.8f, 0.3f), new(0f, 0.8f, 2.8f) };
    /// <summary>So nah muss ein Gegner an ein angehängtes Stück kommen, damit es explodiert.</summary>
    private const float ContactRadius = 1.4f;
    /// <summary>Schonfrist nach dem Anhängen: so lange explodiert nichts, damit man im dichten Mob noch werfen kann.</summary>
    public const float ArmDelay = 1.0f;

    /// <summary>Angehängte Stücke, die bei Feindkontakt explodiert sind (Smoke-Test).</summary>
    public int ContactBlasts { get; private set; }

    /// <summary>Duo-Karte Greifhaken-Katapult: herangezogene/geschleuderte Objekte explodieren größer.</summary>
    private float BlastScale => _combat.Stats[ZweiAmSteuer.Core.Stats.StatId.HookBlastRadius];

    private sealed class Carried
    {
        public ThrowableKind Kind;
        public bool Elite;
        public EnemyArchetype Type;
        public Node3D Visual = null!;
        public Vector3 Pos;
        public int Slot;
        public bool Pulling = true;
        /// <summary>Sekunden seit dem Anhängen; ab <see cref="ArmDelay"/> scharf (blinkt).</summary>
        public float Attached;
    }

    private sealed class Flying
    {
        public ThrowableKind Kind;
        public bool Elite;
        public EnemyArchetype Type;
        public Node3D Visual = null!;
        public Vector3 Vel;
        public float Time;
        public float FlightTime;
        public Vector2 Dir;
    }

    private readonly HookController _hook = new();
    private VehicleController _vehicle = null!;
    private CombatWorld _combat = null!;

    private bool _held;
    private bool _bumperFromGrab;
    private bool _padAim;

    /// <summary>Optional: Wurfziel, das die Pad-Zielhilfe bevorzugt (z. B. der Hof-Schalter), wenn es in Wurfrichtung liegt.</summary>
    public Func<Vector3?>? ThrowHint { get; set; }
    private readonly System.Collections.Generic.List<Carried> _carried = new();
    private readonly System.Collections.Generic.List<Flying> _flying = new();
    private Node3D? _anchor;
    private float _ropeLength;
    private Node3D? _bumperVisual;

    private MeshInstance3D _rope = null!;
    private MeshInstance3D _lockMarker = null!;
    private MeshInstance3D _landMarker = null!;

    /// <summary>Explosion zum Anzeigen: Mitte und Radius.</summary>
    public event Action<Vector3, float>? Exploded;
    public event Action<string>? Message;
    /// <summary>Ein geworfenes Fass ist gelandet und explodiert (Hof-Schalter, Aufgabe 3.12).</summary>
    public event Action<Vector3>? BarrelLanded;
    /// <summary>Eine geworfene Gasflasche ist gelandet: Flaschen in der Nähe zünden (Campingplatz).</summary>
    public event Action<Vector3>? PropaneLanded;
    /// <summary>Optional: Flugobjekt trifft hier etwas und landet sofort (z. B. der Hof-Schalter).</summary>
    public Func<Vector3, bool>? FlyingHit { get; set; }
    /// <summary>Optional: Stoßstangen-Bombe zündet hier auch ohne Ramm-Treffer (Hof-Schalter anfahren, 05.12.2026).</summary>
    public Func<Vector3, bool>? BumperHit { get; set; }

    public HookController Controller => _hook;
    public int Vacuums { get; private set; }
    public int Throws { get; private set; }
    /// <summary>Stück am Wagen (inklusive eines, das gerade herangezogen wird).</summary>
    public int CarriedCount => _carried.Count;
    /// <summary>Größte Zahl gleichzeitig getragener Stücke in diesem Run (Tests).</summary>
    public int MaxCarried { get; private set; }

    public void Init(VehicleController vehicle, CombatWorld combat)
    {
        _vehicle = vehicle;
        _combat = combat;
    }

    public override void _Ready()
    {
        _rope = Greybox.Box(new Vector3(0.12f, 0.12f, 1f), new Color(0.3f, 0.3f, 0.35f));
        _rope.Visible = false;
        AddChild(_rope);
        _lockMarker = new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = 0.9f, OuterRadius = 1.2f, Material = Greybox.Mat(new Color(1f, 0.85f, 0.1f), unshaded: true) },
            Visible = false,
        };
        AddChild(_lockMarker);
        // Landepunkt des nächsten Wurfs: roter Ring, solange etwas am Wagen hängt.
        _landMarker = new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = 1.6f, OuterRadius = 1.9f, Material = Greybox.Mat(new Color(1f, 0.3f, 0.2f), unshaded: true) },
            Scale = new Vector3(1f, 0.3f, 1f),
            Visible = false,
        };
        AddChild(_landMarker);
    }

    /// <summary>Ein Tick: Hakentaste, Zielpunkt des Schützen.</summary>
    /// <param name="padAim">Schütze zielt mit dem Stick: der gibt nur die Richtung, die Weite sucht die Zielhilfe.</param>
    public void Tick(bool hookHeld, Vector3 aim, float dt, bool padAim = false)
    {
        _padAim = padAim;
        var (kind, node, enemyIndex) = FindTarget(aim);
        bool grabbable = _hook.WouldGrab(kind) || kind == HookTargetKind.Anchor && _carried.Count == 0;
        _lockMarker.Visible = !_held && _hook.State == HookState.Idle && kind != HookTargetKind.None && grabbable;
        if (_lockMarker.Visible) _lockMarker.GlobalPosition = TargetPosition(kind, node, enemyIndex) with { Y = 0.15f };

        bool wasHeld = _held;
        _held = hookHeld;
        if (hookHeld && !wasHeld) OnPress(kind, node, enemyIndex);
        if (!hookHeld && wasHeld) Execute(_hook.Release(), aim);
        _bumperFromGrab = _hook.State == HookState.HoldingGrab;
        Execute(_hook.Update(dt), aim);

        UpdateCarried(dt);
        UpdateLandMarker(aim);
        UpdateSwing(dt);
        UpdateFlying(dt);
        UpdateBumper();
        UpdateRope();
    }

    private (HookTargetKind, Node3D?, int) FindTarget(Vector3 aim)
    {
        Vector3 vpos = _vehicle.GlobalPosition;
        float best = SoftLockRadius;
        HookTargetKind kind = HookTargetKind.None;
        Node3D? node = null;
        int enemy = -1;

        void Consider(Node3D n, HookTargetKind k)
        {
            float toVehicle = (n.GlobalPosition - vpos).Length();
            if (toVehicle > HookController.Range) return;
            float d = (n.GlobalPosition - aim).Length();
            if (d < best) { best = d; kind = k; node = n; }
        }

        foreach (var n in GetTree().GetNodesInGroup(BreakableProp.HookableGroup))
            if (n is BreakableProp { IsBroken: false } p) Consider(p, HookTargetKind.Throwable);
        foreach (var n in GetTree().GetNodesInGroup(BreakableProp.AnchorGroup))
            if (n is Node3D a) Consider(a, HookTargetKind.Anchor);

        int e = _combat.NearestEnemy(new CVec2(aim.X, aim.Z), SoftLockRadius);
        if (e >= 0)
        {
            var ep = _combat.Enemies[e].Pos;
            float d = new Vector2(ep.X - aim.X, ep.Y - aim.Z).Length();
            float toVehicle = new Vector2(ep.X - vpos.X, ep.Y - vpos.Z).Length();
            if (d < best && toVehicle <= HookController.Range) { kind = HookTargetKind.Enemy; node = null; enemy = e; }
        }
        return (kind, node, enemy);
    }

    private Vector3 TargetPosition(HookTargetKind kind, Node3D? node, int enemy) => kind == HookTargetKind.Enemy
        ? new Vector3(_combat.Enemies[enemy].Pos.X, 0.8f, _combat.Enemies[enemy].Pos.Y)
        : node?.GlobalPosition ?? Vector3.Zero;

    private int FreeSlot()
    {
        for (int s = 0; s < HookController.MaxSlots; s++)
        {
            bool used = false;
            foreach (var c in _carried) if (c.Slot == s) used = true;
            if (!used) return s;
        }
        return 0;
    }

    /// <summary>Angehängte Stücke, die der Fahrer durch Drüberfahren geladen hat.</summary>
    public int LoadedByDriving { get; private set; }

    /// <summary>
    /// Fahrer überfährt ein Wurfobjekt (Sebastian 06.12.2026): Ist ein Platz frei, wandert es an den Wagen,
    /// sonst zerbricht es wie bisher. Nicht während ein Stück herangezogen wird, damit die Plätze stimmen.
    /// </summary>
    public bool LoadByDriving(BreakableProp prop)
    {
        if (prop.IsBroken || _hook.State == HookState.Pulling || !_hook.LoadByDriving()) return false;
        var c = new Carried { Kind = prop.ThrowKind, Pos = prop.GlobalPosition + Vector3.Up * 0.65f, Visual = CopyVisual(prop), Pulling = false };
        prop.TakeByHook();
        c.Slot = FreeSlot();
        AddChild(c.Visual);
        c.Visual.GlobalPosition = c.Pos;
        _carried.Add(c);
        MaxCarried = Math.Max(MaxCarried, _carried.Count);
        LoadedByDriving++;
        return true;
    }

    /// <summary>Smoke-Test: Schonfrist überspringen (im Test läuft dort gerade eine Kartenwahl mit Zeitlupe).</summary>
    internal void ArmForTest()
    {
        foreach (var c in _carried) if (!c.Pulling) c.Attached = ArmDelay;
    }

    /// <summary>Smoke-Test: ein Fass packen wie per Tastendruck, Taste sofort loslassen (bleibt am Wagen).</summary>
    internal bool GrabForTest(BreakableProp prop)
    {
        if (_held) return false;
        if (_carried.Count > 0) return _carried.Exists(c => c.Kind != ThrowableKind.Enemy); // schon geladen (z. B. überfahren)
        OnPress(HookTargetKind.Throwable, prop, -1);
        _hook.Release();
        return _carried.Count > 0;
    }

    private void OnPress(HookTargetKind kind, Node3D? node, int enemyIndex)
    {
        if (_hook.State != HookState.Idle) return;
        // Krabben und Boss sind zu schwer: der Haken dreht sie um (GDD 10.3), statt sie zu packen.
        if (kind == HookTargetKind.Enemy && _hook.WouldGrab(kind)
            && (_combat.Enemies[enemyIndex].Boss || _combat.Enemies[enemyIndex].Has(EnemyTraits.FrontArmor)))
        {
            var hooked = _combat.Enemies[enemyIndex];
            if (_combat.FlipBoss(enemyIndex))
                Message?.Invoke(Loc.T(hooked.Boss && !hooked.CrabBoss ? $"{hooked.Def.NameKey}_HOOKED" : "BOSS_FLIPPED"));
            return;
        }
        _hook.OldestIsThrowable = _carried.Count == 0 || _carried[0].Kind != ThrowableKind.Enemy;
        _hook.Press(kind);
        if (_hook.State != HookState.Pulling) 
        {
            if (_hook.State == HookState.Swinging && node != null)
            {
                _anchor = node;
                _ropeLength = Mathf.Clamp((node.GlobalPosition - _vehicle.GlobalPosition).Length(), 4f, HookController.Range);
            }
            return;
        }

        Carried? c = null;
        switch (kind)
        {
            case HookTargetKind.Throwable when node is BreakableProp prop:
                c = new Carried { Kind = prop.ThrowKind, Pos = prop.GlobalPosition + Vector3.Up * 0.65f, Visual = CopyVisual(prop) };
                prop.TakeByHook();
                break;
            case HookTargetKind.Enemy:
                var e = _combat.Enemies.Take(enemyIndex);
                c = new Carried { Kind = ThrowableKind.Enemy, Elite = e.Elite, Type = e.Type, Pos = new Vector3(e.Pos.X, 0.8f, e.Pos.Y), Visual = MakeEnemyVisual(e.Type, e.Elite) };
                // Tank anzapfen (GDD 6/8.1): unter 15 % gibt ein gepackter Elite-Gegner +15 %.
                if (e.Elite && _combat.Resources.IsLowFuel)
                {
                    _combat.Resources.AddFuel(0.15f);
                    Message?.Invoke(Loc.T("HOOK_FUEL_TAP"));
                }
                break;
        }
        if (c == null)
        {
            _hook.Cancel();
            return;
        }
        c.Slot = FreeSlot();
        AddChild(c.Visual);
        c.Visual.GlobalPosition = c.Pos;
        _carried.Add(c);
        MaxCarried = Math.Max(MaxCarried, _carried.Count);
    }

    private void Execute(HookAction action, Vector3 aim)
    {
        switch (action)
        {
            case HookAction.Vacuum:
            {
                var vp = _vehicle.GlobalPosition;
                Vector3 dir = (aim - vp) with { Y = 0 };
                if (dir.LengthSquared() < 0.01f) dir = -_vehicle.GlobalTransform.Basis.Z;
                dir = dir.Normalized();
                int n = _combat.Drops.Vacuum(new CVec2(vp.X, vp.Z), new CVec2(dir.X, dir.Z), HookController.VacuumRange, 0.6f);
                Vacuums++;
                if (n > 0) Message?.Invoke(Loc.F("HOOK_VACUUM", n));
                break;
            }
            case HookAction.Grabbed:
                foreach (var c in _carried) c.Pulling = false;
                break;
            case HookAction.Throw:
                Throw(aim);
                break;
            case HookAction.AttachBumper:
            {
                // Beim Packen gehalten: das gerade gepackte Stück; sonst das älteste Wurfobjekt.
                int i = _bumperFromGrab ? _carried.FindLastIndex(c => c.Kind != ThrowableKind.Enemy) : _carried.FindIndex(c => c.Kind != ThrowableKind.Enemy);
                if (i < 0) { _hook.BumperDetonated(); break; }
                _bumperVisual?.QueueFree();
                _bumperVisual = _carried[i].Visual;
                _carried.RemoveAt(i);
                Message?.Invoke(Loc.T("HOOK_BUMPER"));
                break;
            }
            case HookAction.EndSwing:
                _anchor = null;
                break;
        }
    }

    /// <summary>Zielpunkt eines Wurfs: Maus genau dort, Gamepad mit Zielhilfe in Stick-Richtung.</summary>
    private Vector3 ThrowAim(Vector3 aim)
    {
        if (!_padAim) return aim;
        var vp = _vehicle.GlobalPosition;
        var dir = new CVec2(aim.X - vp.X, aim.Z - vp.Z);
        if (ThrowHint?.Invoke() is { } hint)
        {
            var toHint = new CVec2(hint.X - vp.X, hint.Z - vp.Z);
            float len = toHint.Length();
            if (len > 1f && len <= HookController.MaxThrowRange && dir.LengthSquared() > 1e-4f
                && System.Numerics.Vector2.Dot(toHint / len, System.Numerics.Vector2.Normalize(dir)) > Mathf.Cos(Mathf.DegToRad(CombatWorld.PadThrowConeDeg)))
                return hint;
        }
        var t = _combat.PadThrowTarget(new CVec2(vp.X, vp.Z), dir);
        return new Vector3(t.X, aim.Y, t.Y);
    }

    /// <summary>Landepunkt des nächsten Wurfs (auf Wurfweite begrenzt).</summary>
    private Vector3 Landing(Vector3 aim, Vector3 from)
    {
        aim = ThrowAim(aim);
        var vp = _vehicle.GlobalPosition;
        var lob = HookController.Lob(new CVec2(vp.X, vp.Z), new System.Numerics.Vector3(from.X, from.Y, from.Z), new CVec2(aim.X, aim.Z), Gravity);
        return new Vector3(lob.Landing.X, 0.1f, lob.Landing.Y);
    }

    private void Throw(Vector3 aim)
    {
        if (_carried.Count == 0) return;
        var c = _carried[0];
        _carried.RemoveAt(0);
        aim = ThrowAim(aim);
        var vp = _vehicle.GlobalPosition;
        var lob = HookController.Lob(new CVec2(vp.X, vp.Z), new System.Numerics.Vector3(c.Pos.X, c.Pos.Y, c.Pos.Z), new CVec2(aim.X, aim.Z), Gravity);
        var flat = new Vector2(lob.Velocity.X, lob.Velocity.Z);
        _flying.Add(new Flying
        {
            Kind = c.Kind, Elite = c.Elite, Type = c.Type, Visual = c.Visual,
            Vel = new Vector3(lob.Velocity.X, lob.Velocity.Y, lob.Velocity.Z),
            FlightTime = lob.FlightTime,
            Dir = flat.LengthSquared() > 0.01f ? flat.Normalized() : Vector2.Zero,
        });
        Throws++;
    }

    private Vector3 SlotPosition(int slot)
    {
        var b = _vehicle.GlobalTransform.Basis;
        var o = SlotOffsets[Math.Clamp(slot, 0, SlotOffsets.Length - 1)];
        return _vehicle.GlobalPosition + b.X * o.X + Vector3.Up * o.Y + b.Z * o.Z;
    }

    private void UpdateCarried(float dt)
    {
        for (int i = _carried.Count - 1; i >= 0; i--)
        {
            var c = _carried[i];
            // Heranziehen, dann fest auf dem eigenen Platz am Wagen.
            Vector3 target = SlotPosition(c.Slot);
            float k = c.Pulling ? 12f : 30f;
            c.Pos = c.Pos.Lerp(target, Mathf.Min(1f, k * dt));
            c.Visual.GlobalPosition = c.Pos;
            // Angehängte Gegenstände sind Kontaktminen: Läuft ein Gegner dagegen, gehen sie hoch.
            // Gepackte Gegner bleiben hängen, bis sie geworfen werden.
            if (c.Pulling || c.Kind == ThrowableKind.Enemy) continue;
            c.Attached += dt;
            bool armed = c.Attached >= ArmDelay;
            // Scharf: pulsiert im Takt einer Zündschnur, damit Fahrer und Schütze es sehen.
            float pulse = armed ? 1f + 0.12f * Mathf.Max(0f, Mathf.Sin(c.Attached * 14f)) : 1f;
            c.Visual.Scale = Vector3.One * pulse;
            if (!armed) continue;
            var p2 = new CVec2(c.Pos.X, c.Pos.Z);
            if (_combat.NearestEnemy(p2, ContactRadius) < 0) continue;
            _carried.RemoveAt(i);
            _hook.Dropped();
            var away = new Vector2(c.Pos.X - _vehicle.GlobalPosition.X, c.Pos.Z - _vehicle.GlobalPosition.Z);
            float r = _combat.ThrowImpact(c.Kind, p2, away.LengthSquared() > 0.01f ? new CVec2(away.Normalized().X, away.Normalized().Y) : CVec2.Zero, BlastScale);
            _combat.FlushDeaths();
            Exploded?.Invoke(c.Pos, r);
            if (c.Kind is ThrowableKind.Barrel or ThrowableKind.Propane) BarrelLanded?.Invoke(c.Pos);
            if (c.Kind == ThrowableKind.Propane) PropaneLanded?.Invoke(c.Pos);
            c.Visual.QueueFree();
            ContactBlasts++;
        }
    }

    private void UpdateLandMarker(Vector3 aim)
    {
        bool show = _carried.Count > 0 && _hook.State != HookState.Pulling && !_lockMarker.Visible;
        _landMarker.Visible = show;
        if (show) _landMarker.GlobalPosition = Landing(aim, _carried[0].Pos);
    }

    private void UpdateSwing(float dt)
    {
        if (_hook.State != HookState.Swinging || _anchor == null || !IsInstanceValid(_anchor))
        {
            _anchor = null;
            return;
        }
        _vehicle.ApplyRope(_anchor.GlobalPosition, _ropeLength, dt);
    }

    private void UpdateFlying(float dt)
    {
        for (int i = _flying.Count - 1; i >= 0; i--)
        {
            var f = _flying[i];
            f.Time += dt;
            f.Vel += Vector3.Down * Gravity * dt;
            f.Visual.GlobalPosition += f.Vel * dt;
            f.Visual.Rotation += new Vector3(6f, 2.5f, 0f) * dt;
            Vector3 p = f.Visual.GlobalPosition;
            bool hitEnemy = p.Y < 2.2f && _combat.NearestEnemy(new CVec2(p.X, p.Z), 1.2f) >= 0;
            bool hitThing = FlyingHit?.Invoke(p) ?? false;
            bool landed = f.Time >= f.FlightTime || p.Y <= 0.4f && f.Vel.Y < 0f;
            if (!hitEnemy && !hitThing && !landed && f.Time < 3f) continue;
            Land(f, p);
            _flying.RemoveAt(i);
        }
    }

    private void Land(Flying f, Vector3 p)
    {
        var pos = new CVec2(p.X, p.Z);
        float r = _combat.ThrowImpact(f.Kind, pos, new CVec2(f.Dir.X, f.Dir.Y), BlastScale);
        if (f.Kind == ThrowableKind.Enemy)
            _combat.OnEnemyDied(new EnemyDeath(pos, f.Elite, DamageSource.Hook, Type: f.Type)); // ein geworfener Böller-Zwerg explodiert am Ziel
        _combat.FlushDeaths();
        Exploded?.Invoke(p, r);
        if (f.Kind is ThrowableKind.Barrel or ThrowableKind.Propane) BarrelLanded?.Invoke(p);
        if (f.Kind == ThrowableKind.Propane) PropaneLanded?.Invoke(p);
        f.Visual.QueueFree();
    }

    private void UpdateBumper()
    {
        if (_bumperVisual == null) return;
        _bumperVisual.GlobalPosition = _vehicle.BumperPosition;
        Vector3 p = _vehicle.BumperPosition;
        bool hitThing = BumperHit?.Invoke(p) ?? false;
        if (_combat.RamHitsThisTick <= 0 && !hitThing) return;
        // Detonation beim Ramm-Treffer: doppelter Flächenschaden, kein Selbstschaden (GDD 6).
        float r = 6.5f * BlastScale;
        _combat.Explode(new CVec2(p.X, p.Z), r, 80f, 22f);
        _combat.FlushDeaths();
        Exploded?.Invoke(p, r);
        if (hitThing) BarrelLanded?.Invoke(p);
        _hook.BumperDetonated();
        _bumperVisual.QueueFree();
        _bumperVisual = null;
    }

    private Carried? Pulling()
    {
        foreach (var c in _carried) if (c.Pulling) return c;
        return null;
    }

    private void UpdateRope()
    {
        Vector3? end = _hook.State switch
        {
            HookState.Swinging when _anchor != null && IsInstanceValid(_anchor) => _anchor.GlobalPosition + Vector3.Up * 0.8f,
            HookState.Pulling when Pulling() is { } c => c.Pos,
            _ => null,
        };
        _rope.Visible = end.HasValue;
        if (!end.HasValue) return;
        PlaceRope(_vehicle.MagnetPosition, end.Value);
    }

    private void PlaceRope(Vector3 start, Vector3 end)
    {
        Vector3 d = end - start;
        float len = d.Length();
        if (len < 0.1f) { _rope.Visible = false; return; }
        _rope.GlobalPosition = start + d / 2f;
        _rope.LookAt(end, Mathf.Abs(d.Normalized().Dot(Vector3.Up)) > 0.95f ? Vector3.Right : Vector3.Up);
        _rope.Scale = new Vector3(1f, 1f, len);
    }

    // ---------- Netz: Anzeige für den Gast ----------

    /// <summary>Was der Gast vom Greifhaken sehen soll (der Host rechnet ihn). Seit Protokoll 13 mehrere Stück am Dach und in der Luft.</summary>
    public readonly struct View
    {
        public const byte Rope = 1, Bumper = 8, LockOn = 16, Land = 32;
        public const int MaxHeld = HookController.MaxSlots, MaxFlying = 6;

        public readonly byte Flags;
        public readonly Vector3 RopeEnd, BumperPos, Lock, LandPos;
        public readonly Vector3[] Held, InAir;

        public View(byte flags, Vector3 rope, Vector3 bumper, Vector3 lockPos, Vector3 land, Vector3[] held, Vector3[] inAir)
        {
            Flags = flags; RopeEnd = rope; BumperPos = bumper; Lock = lockPos; LandPos = land; Held = held; InAir = inAir;
        }

        public void Write(ZweiAmSteuer.Core.Net.ByteWriter w)
        {
            w.Byte(Flags);
            if ((Flags & Rope) != 0) WriteV(w, RopeEnd);
            if ((Flags & Bumper) != 0) WriteV(w, BumperPos);
            if ((Flags & LockOn) != 0) WriteV(w, Lock);
            if ((Flags & Land) != 0) WriteV(w, LandPos);
            int nh = Math.Min(Held?.Length ?? 0, MaxHeld), nf = Math.Min(InAir?.Length ?? 0, MaxFlying);
            w.Byte((byte)(nh | nf << 4));
            for (int i = 0; i < nh; i++) WriteV(w, Held![i]);
            for (int i = 0; i < nf; i++) WriteV(w, InAir![i]);
        }

        public static View Read(ref ZweiAmSteuer.Core.Net.ByteReader r)
        {
            byte f = r.Byte();
            Vector3 rope = default, bumper = default, lockPos = default, land = default;
            if ((f & Rope) != 0) rope = ReadV(ref r);
            if ((f & Bumper) != 0) bumper = ReadV(ref r);
            if ((f & LockOn) != 0) lockPos = ReadV(ref r);
            if ((f & Land) != 0) land = ReadV(ref r);
            byte n = r.Byte();
            var held = new Vector3[Math.Min(n & 15, MaxHeld)];
            var air = new Vector3[Math.Min(n >> 4, MaxFlying)];
            for (int i = 0; i < held.Length; i++) held[i] = ReadV(ref r);
            for (int i = 0; i < air.Length; i++) air[i] = ReadV(ref r);
            return new View(f, rope, bumper, lockPos, land, held, air);
        }

        private static void WriteV(ZweiAmSteuer.Core.Net.ByteWriter w, Vector3 v)
        {
            w.Pos(new CVec2(v.X, v.Z));
            w.Half(v.Y);
        }

        private static Vector3 ReadV(ref ZweiAmSteuer.Core.Net.ByteReader r)
        {
            var p = r.Pos();
            return new Vector3(p.X, r.Half(), p.Y);
        }
    }

    public View CaptureView()
    {
        byte f = 0;
        Vector3 rope = default, bumper = default, lockPos = default, land = default;
        if (_rope.Visible) { f |= View.Rope; rope = RopeEndPosition(); }
        if (_bumperVisual != null) { f |= View.Bumper; bumper = _bumperVisual.GlobalPosition; }
        if (_lockMarker.Visible) { f |= View.LockOn; lockPos = _lockMarker.GlobalPosition; }
        if (_landMarker.Visible) { f |= View.Land; land = _landMarker.GlobalPosition; }
        var held = new Vector3[Math.Min(_carried.Count, View.MaxHeld)];
        for (int i = 0; i < held.Length; i++) held[i] = _carried[i].Pos;
        var air = new Vector3[Math.Min(_flying.Count, View.MaxFlying)];
        for (int i = 0; i < air.Length; i++) air[i] = _flying[i].Visual.GlobalPosition;
        return new View(f, rope, bumper, lockPos, land, held, air);
    }

    private Vector3 RopeEndPosition() => _hook.State switch
    {
        HookState.Swinging when _anchor != null && IsInstanceValid(_anchor) => _anchor.GlobalPosition + Vector3.Up * 0.8f,
        _ => Pulling()?.Pos ?? _vehicle.MagnetPosition,
    };

    private readonly System.Collections.Generic.List<MeshInstance3D> _ghosts = new();

    /// <summary>Gast: Greifhaken nur anzeigen (Seil, Ladung am Dach, Flugobjekte, Soft-Lock- und Landering).</summary>
    public void ShowView(in View v)
    {
        int need = (v.Held?.Length ?? 0) + (v.InAir?.Length ?? 0) + 1;
        while (_ghosts.Count < need) _ghosts.Add(MakeGhost());
        int g = 0;
        if (v.Held != null) foreach (var p in v.Held) Ghost(g++, p);
        if (v.InAir != null) foreach (var p in v.InAir) Ghost(g++, p);
        if ((v.Flags & View.Bumper) != 0) Ghost(g++, _vehicle.BumperPosition);
        for (; g < _ghosts.Count; g++) _ghosts[g].Visible = false;
        _lockMarker.Visible = (v.Flags & View.LockOn) != 0;
        if (_lockMarker.Visible) _lockMarker.GlobalPosition = v.Lock;
        _landMarker.Visible = (v.Flags & View.Land) != 0;
        if (_landMarker.Visible) _landMarker.GlobalPosition = v.LandPos;
        _rope.Visible = (v.Flags & View.Rope) != 0;
        if (_rope.Visible) PlaceRope(_vehicle.MagnetPosition, v.RopeEnd);
    }

    private void Ghost(int i, Vector3 p)
    {
        _ghosts[i].Visible = true;
        _ghosts[i].GlobalPosition = p;
    }

    private MeshInstance3D MakeGhost()
    {
        var m = Greybox.Cylinder(0.5f, 1.3f, new Color(0.85f, 0.15f, 0.15f));
        m.Visible = false;
        AddChild(m);
        return m;
    }

    /// <summary>Fass vom Rammen oder einer Druckwelle gezündet.</summary>
    public void OnBarrelExploded(Vector3 pos)
    {
        _combat.Explode(new CVec2(pos.X, pos.Z), CombatWorld.BarrelBlastRadius, 40f, 16f);
        _combat.FlushDeaths();
        Exploded?.Invoke(pos, CombatWorld.BarrelBlastRadius);
    }

    /// <summary>Aussehen des gepackten Props übernehmen (Fass, Kühlbox, Wasserball …), Mitte auf Höhe null.</summary>
    private static Node3D CopyVisual(BreakableProp prop)
    {
        var root = new Node3D();
        float mid = prop.Size.Y / 2f;
        foreach (var child in prop.GetChildren())
        {
            if (child is not MeshInstance3D { Visible: true } m) continue;
            var copy = (MeshInstance3D)m.Duplicate();
            copy.Position = m.Position - new Vector3(0, mid, 0);
            root.AddChild(copy);
        }
        if (root.GetChildCount() == 0) root.AddChild(Greybox.Cylinder(0.5f, 1.3f, new Color(0.85f, 0.15f, 0.1f)));
        return root;
    }

    /// <summary>Gepackter Gegner als dasselbe Modell wie auf dem Boden (Elite größer und violett); ohne Modell eine Kapsel.</summary>
    private static Node3D MakeEnemyVisual(EnemyArchetype type, bool elite)
    {
        float s = elite ? 0.8f / 0.45f : 1f;
        if (EnemyModels.MakeNode(type, s, elite ? CombatRenderer.EliteViolet.Lerp(Colors.White, 0.3f) : Colors.White) is { } model) return model;
        return new MeshInstance3D
        {
            Mesh = new CapsuleMesh { Radius = 0.45f * s, Height = 1.5f * s, RadialSegments = 12, Rings = 2, Material = Greybox.Mat(elite ? new Color(0.55f, 0.2f, 0.8f) : new Color(0.25f, 0.45f, 0.85f)) },
        };
    }
}
