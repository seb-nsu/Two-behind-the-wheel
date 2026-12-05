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
/// dieser Node sucht Ziele (großzügiger Soft-Lock um den Zielpunkt), zeigt Seil und Objekt und führt aus:
/// Fass/Gegner schleudern, Stoßstangen-Bombe, Anker-Schwung, XP-Staubsauger und Tank anzapfen.
/// </summary>
public partial class HookSystem : Node3D
{
    public const float SoftLockRadius = 5f;
    /// <summary>Wurftempo beim Schleudern. 03.12.: von 30 auf 20 gesenkt, der Wurf ging zu weit (ca. 24 m → 14 m).</summary>
    public const float ThrowSpeed = 20f;

    private enum HeldKind { None, Barrel, Enemy }

    /// <summary>Duo-Karte Greifhaken-Katapult: herangezogene/geschleuderte Objekte explodieren größer.</summary>
    private float BlastScale => _combat.Stats[ZweiAmSteuer.Core.Stats.StatId.HookBlastRadius];

    private readonly HookController _hook = new();
    private VehicleController _vehicle = null!;
    private CombatWorld _combat = null!;

    private bool _held;
    private HeldKind _heldKind;
    private bool _heldElite;
    private EnemyArchetype _heldType;
    private Vector3 _heldPos;
    private Node3D? _heldVisual;
    private Node3D? _anchor;
    private float _ropeLength;
    private Node3D? _bumperVisual;

    private Node3D? _flying;
    private HeldKind _flyingKind;
    private bool _flyingElite;
    private EnemyArchetype _flyingType;
    private Vector3 _flyVel;
    private float _flyTime;

    private MeshInstance3D _rope = null!;
    private MeshInstance3D _lockMarker = null!;

    /// <summary>Explosion zum Anzeigen: Mitte und Radius.</summary>
    public event Action<Vector3, float>? Exploded;
    public event Action<string>? Message;
    /// <summary>Ein geschleudertes Fass ist gelandet und explodiert (Hof-Schalter, Aufgabe 3.12).</summary>
    public event Action<Vector3>? BarrelLanded;
    /// <summary>Optional: Flugobjekt trifft hier etwas und landet sofort (z. B. der Hof-Schalter).</summary>
    public Func<Vector3, bool>? FlyingHit { get; set; }
    /// <summary>Optional: Stoßstangen-Bombe zündet hier auch ohne Ramm-Treffer (Hof-Schalter anfahren, 05.12.2026).</summary>
    public Func<Vector3, bool>? BumperHit { get; set; }

    public HookController Controller => _hook;
    public int Vacuums { get; private set; }
    public int Throws { get; private set; }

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
    }

    /// <summary>Ein Tick: Hakentaste, Zielpunkt des Schützen.</summary>
    public void Tick(bool hookHeld, Vector3 aim, float dt)
    {
        var (kind, node, enemyIndex) = FindTarget(aim);
        _lockMarker.Visible = !_held && _hook.State == HookState.Idle && kind != HookTargetKind.None;
        if (_lockMarker.Visible) _lockMarker.GlobalPosition = TargetPosition(kind, node, enemyIndex) with { Y = 0.15f };

        bool wasHeld = _held;
        _held = hookHeld;
        if (hookHeld && !wasHeld) OnPress(kind, node, enemyIndex);
        if (!hookHeld && wasHeld) Execute(_hook.Release(), aim);
        Execute(_hook.Update(dt), aim);

        UpdateHeld(dt);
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

    private void OnPress(HookTargetKind kind, Node3D? node, int enemyIndex)
    {
        if (_hook.State != HookState.Idle) return;
        _hook.Press(kind);
        if (_hook.State == HookState.Idle) return;
        switch (kind)
        {
            case HookTargetKind.Throwable when node is BreakableProp barrel:
                _heldPos = barrel.GlobalPosition + Vector3.Up * 0.65f;
                barrel.TakeByHook();
                _heldKind = HeldKind.Barrel;
                _heldVisual = MakeBarrelVisual();
                break;
            case HookTargetKind.Enemy when _combat.Enemies[enemyIndex].Boss || _combat.Enemies[enemyIndex].Has(EnemyTraits.FrontArmor):
                // Boss ist zu schwer: der Haken dreht die Krabbe auf den Rücken (GDD 10.3).
                if (_combat.FlipBoss(enemyIndex)) Message?.Invoke(Loc.T("BOSS_FLIPPED"));
                _hook.Cancel();
                break;
            case HookTargetKind.Enemy:
                var e = _combat.Enemies.Take(enemyIndex);
                _heldPos = new Vector3(e.Pos.X, 0.8f, e.Pos.Y);
                _heldKind = HeldKind.Enemy;
                _heldElite = e.Elite;
                _heldType = e.Type;
                _heldVisual = MakeEnemyVisual(e.Elite);
                // Tank anzapfen (GDD 6/8.1): unter 15 % gibt ein gepackter Elite-Gegner +15 %.
                if (e.Elite && _combat.Resources.IsLowFuel)
                {
                    _combat.Resources.AddFuel(0.15f);
                    Message?.Invoke("Tank angezapft! +15 %");
                }
                break;
            case HookTargetKind.Anchor when node != null:
                _anchor = node;
                _ropeLength = Mathf.Clamp((node.GlobalPosition - _vehicle.GlobalPosition).Length(), 4f, HookController.Range);
                break;
        }
        if (_heldVisual != null)
        {
            AddChild(_heldVisual);
            _heldVisual.GlobalPosition = _heldPos;
        }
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
                if (n > 0) Message?.Invoke($"Staubsauger: {n} XP");
                break;
            }
            case HookAction.Throw:
                Throw(aim);
                break;
            case HookAction.AttachBumper:
                if (_heldVisual != null)
                {
                    _bumperVisual = _heldVisual;
                    _heldVisual = null;
                    _heldKind = HeldKind.None;
                    Message?.Invoke("Stoßstangen-Bombe scharf!");
                }
                break;
            case HookAction.EndSwing:
                _anchor = null;
                break;
        }
    }

    private void Throw(Vector3 aim)
    {
        if (_heldVisual == null) return;
        Vector3 dir = (aim - _heldPos) with { Y = 0 };
        if (dir.LengthSquared() < 0.01f) dir = -_vehicle.GlobalTransform.Basis.Z;
        _flying?.QueueFree();
        _flying = _heldVisual;
        _flyingKind = _heldKind;
        _flyingElite = _heldElite;
        _flyingType = _heldType; // ein geschleuderter Böller-Zwerg explodiert am Ziel
        _flyVel = dir.Normalized() * ThrowSpeed + Vector3.Up * 4f + (_vehicle.Velocity with { Y = 0 }) * 0.5f;
        _flyTime = 0f;
        _heldVisual = null;
        _heldKind = HeldKind.None;
        Throws++;
    }

    private void UpdateHeld(float dt)
    {
        if (_heldVisual == null) return;
        // Heranziehen, dann am Magneten über dem Fahrzeug halten.
        Vector3 target = _vehicle.MagnetPosition;
        float k = _hook.State == HookState.Pulling ? 12f : 25f;
        _heldPos = _heldPos.Lerp(target, Mathf.Min(1f, k * dt));
        _heldVisual.GlobalPosition = _heldPos;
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
        if (_flying == null) return;
        _flyTime += dt;
        _flyVel += Vector3.Down * 20f * dt;
        _flying.GlobalPosition += _flyVel * dt;
        _flying.Rotation += new Vector3(8f, 3f, 0f) * dt;
        Vector3 p = _flying.GlobalPosition;
        bool hitEnemy = _combat.NearestEnemy(new CVec2(p.X, p.Z), 1.2f) >= 0 && p.Y < 2.5f;
        bool hitThing = FlyingHit?.Invoke(p) ?? false;
        if (!hitEnemy && !hitThing && p.Y > 0.4f && _flyTime < 2f) return;

        if (_flyingKind == HeldKind.Barrel)
        {
            float br = 4.5f * BlastScale;
            _combat.Explode(new CVec2(p.X, p.Z), br, 40f, 16f);
            Exploded?.Invoke(p, br);
            BarrelLanded?.Invoke(p);
        }
        else
        {
            // Abrissbirne: der geschleuderte Gegner schadet seiner Umgebung und stirbt selbst.
            float er = 2.8f * BlastScale;
            _combat.Explode(new CVec2(p.X, p.Z), er, 25f, 12f, DamageSource.Hook);
            _combat.OnEnemyDied(new EnemyDeath(new CVec2(p.X, p.Z), _flyingElite, DamageSource.Hook, Type: _flyingType));
            Exploded?.Invoke(p, er);
        }
        _combat.FlushDeaths();
        _flying.QueueFree();
        _flying = null;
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

    private void UpdateRope()
    {
        Vector3? end = _hook.State switch
        {
            HookState.Swinging when _anchor != null => _anchor.GlobalPosition + Vector3.Up * 0.8f,
            HookState.Pulling or HookState.Holding when _heldVisual != null => _heldPos,
            _ => null,
        };
        _rope.Visible = end.HasValue;
        if (!end.HasValue) return;
        Vector3 start = _vehicle.MagnetPosition;
        Vector3 d = end.Value - start;
        float len = d.Length();
        if (len < 0.1f) { _rope.Visible = false; return; }
        _rope.GlobalPosition = start + d / 2f;
        _rope.LookAt(end.Value, Mathf.Abs(d.Normalized().Dot(Vector3.Up)) > 0.95f ? Vector3.Right : Vector3.Up);
        _rope.Scale = new Vector3(1f, 1f, len);
    }

    // ---------- Netz: Anzeige für den Gast ----------

    /// <summary>Was der Gast vom Greifhaken sehen soll (der Host rechnet ihn).</summary>
    public readonly record struct View(byte Flags, Vector3 RopeEnd, Vector3 Held, Vector3 Flying, Vector3 Lock)
    {
        public const byte Rope = 1, HeldObj = 2, FlyingObj = 4, Bumper = 8, LockOn = 16;

        public void Write(ZweiAmSteuer.Core.Net.ByteWriter w)
        {
            w.Byte(Flags);
            if ((Flags & Rope) != 0) WriteV(w, RopeEnd);
            if ((Flags & (HeldObj | Bumper)) != 0) WriteV(w, Held);
            if ((Flags & FlyingObj) != 0) WriteV(w, Flying);
            if ((Flags & LockOn) != 0) WriteV(w, Lock);
        }

        public static View Read(ref ZweiAmSteuer.Core.Net.ByteReader r)
        {
            byte f = r.Byte();
            Vector3 rope = default, held = default, fly = default, lockPos = default;
            if ((f & Rope) != 0) rope = ReadV(ref r);
            if ((f & (HeldObj | Bumper)) != 0) held = ReadV(ref r);
            if ((f & FlyingObj) != 0) fly = ReadV(ref r);
            if ((f & LockOn) != 0) lockPos = ReadV(ref r);
            return new View(f, rope, held, fly, lockPos);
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
        Vector3 rope = default, held = default, fly = default, lockPos = default;
        if (_rope.Visible) { f |= View.Rope; rope = RopeEndPosition(); }
        if (_heldVisual != null) { f |= View.HeldObj; held = _heldPos; }
        else if (_bumperVisual != null) { f |= View.Bumper; held = _bumperVisual.GlobalPosition; }
        if (_flying != null) { f |= View.FlyingObj; fly = _flying.GlobalPosition; }
        if (_lockMarker.Visible) { f |= View.LockOn; lockPos = _lockMarker.GlobalPosition; }
        return new View(f, rope, held, fly, lockPos);
    }

    private Vector3 RopeEndPosition() => _hook.State switch
    {
        HookState.Swinging when _anchor != null && IsInstanceValid(_anchor) => _anchor.GlobalPosition + Vector3.Up * 0.8f,
        _ => _heldPos,
    };

    private MeshInstance3D? _ghostHeld, _ghostFlying;

    /// <summary>Gast: Greifhaken nur anzeigen (Seil, gepacktes und fliegendes Objekt, Soft-Lock-Ring).</summary>
    public void ShowView(in View v)
    {
        _ghostHeld ??= MakeGhost();
        _ghostFlying ??= MakeGhost();
        _ghostHeld.Visible = (v.Flags & (View.HeldObj | View.Bumper)) != 0;
        if (_ghostHeld.Visible) _ghostHeld.GlobalPosition = (v.Flags & View.Bumper) != 0 ? _vehicle.BumperPosition : v.Held;
        _ghostFlying.Visible = (v.Flags & View.FlyingObj) != 0;
        if (_ghostFlying.Visible) _ghostFlying.GlobalPosition = v.Flying;
        _lockMarker.Visible = (v.Flags & View.LockOn) != 0;
        if (_lockMarker.Visible) _lockMarker.GlobalPosition = v.Lock;
        _rope.Visible = (v.Flags & View.Rope) != 0;
        if (!_rope.Visible) return;
        Vector3 start = _vehicle.MagnetPosition;
        Vector3 d = v.RopeEnd - start;
        float len = d.Length();
        if (len < 0.1f) { _rope.Visible = false; return; }
        _rope.GlobalPosition = start + d / 2f;
        _rope.LookAt(v.RopeEnd, Mathf.Abs(d.Normalized().Dot(Vector3.Up)) > 0.95f ? Vector3.Right : Vector3.Up);
        _rope.Scale = new Vector3(1f, 1f, len);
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
        _combat.Explode(new CVec2(pos.X, pos.Z), 4.5f, 40f, 16f);
        _combat.FlushDeaths();
        Exploded?.Invoke(pos, 4.5f);
    }

    private static Node3D MakeBarrelVisual() => Greybox.Cylinder(0.5f, 1.3f, new Color(0.85f, 0.15f, 0.1f));

    private static Node3D MakeEnemyVisual(bool elite)
    {
        float s = elite ? 0.8f / 0.45f : 1f;
        return new MeshInstance3D
        {
            Mesh = new CapsuleMesh { Radius = 0.45f * s, Height = 1.5f * s, RadialSegments = 12, Rings = 2, Material = Greybox.Mat(elite ? new Color(0.55f, 0.2f, 0.8f) : new Color(0.25f, 0.45f, 0.85f)) },
        };
    }
}
