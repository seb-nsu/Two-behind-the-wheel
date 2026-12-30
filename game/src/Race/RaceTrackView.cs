using System;
using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Core.Race;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.Race;

/// <summary>
/// Baut das Bild einer Rennstrecke aus <see cref="RaceTrack"/> (Greybox, wie Arena und Hof aus Code): Fahrbahn mit
/// Bodenfarben, rot-weiße Banden, Startlinie, Deko am Rand. Danach jedes Bild die beweglichen Dinge aus der
/// Simulation: Kühlboxen, Sandburgen, Krabben, Fallen, Würfe.
/// </summary>
public partial class RaceTrackView : Node3D
{
    private const int Bands = 10;

    private RaceSimulation _sim = null!;
    private RaceTheme _theme = RaceTheme.For(RaceTrackId.Promenade);
    private readonly List<Node3D> _objectViews = new();
    private readonly Dictionary<RaceTrap, Node3D> _traps = new();
    private readonly Dictionary<RaceProjectile, Node3D> _shots = new();

    public static Color SurfaceColor(TrackSurface s) => s switch
    {
        TrackSurface.Sand => new Color(0.7f, 0.52f, 0.29f),
        TrackSurface.PackedSand => new Color(0.79f, 0.64f, 0.41f),
        TrackSurface.Gravel => new Color(0.68f, 0.64f, 0.58f),
        TrackSurface.Grass => new Color(0.35f, 0.6f, 0.24f),
        TrackSurface.Water => new Color(0.3f, 0.62f, 0.92f),
        TrackSurface.Boards => new Color(0.62f, 0.43f, 0.26f),
        TrackSurface.Lava => new Color(1f, 0.35f, 0.08f),
        _ => new Color(0.44f, 0.44f, 0.48f),
    };

    public void Build(RaceSimulation sim)
    {
        _sim = sim;
        var track = sim.Track;
        _theme = RaceTheme.For(track.Id);
        AddChild(Ground(GroundMat()));
        AddChild(Road(track));
        if (Embankments(track) is { } bank) AddChild(bank);
        AddChild(Curbs(track, _theme));
        AddStructures(track);
        int decorFrom = GetChildCount();
        AddShortcuts(track);
        AddChild(StartLine(track, _theme));
        if (track.Id == RaceTrackId.Promenade) AddDecor(track);
        else AddBiomeDecor(track);
        LiftDecor(decorFrom);
        AddHorizon(track);
        foreach (var o in sim.Objects)
        {
            var v = o.Kind is TrackFeatureKind.Ramp or TrackFeatureKind.Bumper or TrackFeatureKind.Geyser or TrackFeatureKind.Sweeper or TrackFeatureKind.Drawbridge
                ? FunView(track, o) : ObjectView(track, o);
            AddChild(v);
            _objectViews.Add(v);
        }
        SurfaceLook.Apply(this, DecorPattern);
    }

    private static MeshInstance3D Ground(Material m)
    {
        // So groß, dass die Kante im Nebel liegt; unterteilt wie das Umland der Arenen (Tiefenwerte beim Einrasten).
        var g = new MeshInstance3D { Name = "Boden", Mesh = new PlaneMesh { Size = new Vector2(1600, 1600), SubdivideWidth = 26, SubdivideDepth = 26, Material = m }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        g.Position = new Vector3(0, -0.05f, -110f);
        return g;
    }

    /// <summary>Fahrbahn als ein Netz; jede Querbahn bekommt das Muster ihres Bodens.</summary>
    private static MeshInstance3D Road(RaceTrack track)
    {
        var meshes = new SurfaceMeshes();
        int n = track.SampleCount;
        float step = track.Length / n;
        for (int i = 0; i < n; i++)
        {
            float s0 = i * step, s1 = (i + 1) * step;
            if (OverDrawbridge(track, (s0 + s1) / 2f)) continue; // dort liegen die Klappen
            for (int b = 0; b < Bands; b++)
            {
                float l0 = -track.HalfWidth + 2f * track.HalfWidth * b / Bands;
                float l1 = -track.HalfWidth + 2f * track.HalfWidth * (b + 1) / Bands;
                var surface = track.SurfaceAt((s0 + s1) / 2f, (l0 + l1) / 2f);
                float shade = track.IsTunnel((s0 + s1) / 2f) ? 0.85f : 1f;
                // Quer leichte Wellen, damit man auch auf gleichförmigem Belag Tempo sieht.
                if (i % 6 == 0) shade -= 0.03f;
                float y0 = track.HeightAt(s0) + 0.02f, y1 = track.HeightAt(s1) + 0.02f;
                var a = V(track.ToWorld(s0, l0), y0);
                var bq = V(track.ToWorld(s0, l1), y0);
                var c = V(track.ToWorld(s1, l1), y1);
                var d = V(track.ToWorld(s1, l0), y1);
                // Normale aus der Steigung, damit Hügel Licht und Schatten bekommen.
                var fwd = (d - a).Normalized();
                var nrm = (bq - a).Normalized().Cross(fwd);
                if (nrm.Y < 0f) nrm = -nrm;
                foreach (var (p, uv) in new[] { (a, new Vector2(l0, s0)), (c, new Vector2(l1, s1)), (bq, new Vector2(l1, s0)), (a, new Vector2(l0, s0)), (d, new Vector2(l0, s1)), (c, new Vector2(l1, s1)) })
                    meshes.Vertex(surface, p, nrm, uv, shade);
            }
        }
        return new MeshInstance3D { Name = "Fahrbahn", Mesh = meshes.Commit(track.HalfWidth) };
    }

    private static Vector3 V(System.Numerics.Vector2 p, float y = 0.02f) => new(p.X, y, p.Y);

    /// <summary>Liegt die Stelle auf einer Klappbrücke? Dort zeichnen die Klappen die Fahrbahn.</summary>
    private static bool OverDrawbridge(RaceTrack track, float s)
    {
        foreach (var f in track.Features)
            if (f.Kind == TrackFeatureKind.Drawbridge && MathF.Abs(track.Delta(f.At * track.Length, s)) < (f.Size > 0f ? f.Size : RaceSimulation.DrawbridgeLeaf))
                return true;
        return false;
    }

    /// <summary>Feste Pseudo-Zufallszahl 0..1 je Kachel (gleiches Bild bei jedem Start).</summary>
    private static float Hash(int a, int b)
    {
        uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663);
        h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
        return (h & 0xFFFF) / 65535f;
    }

    /// <summary>Banden: bunte Klötze als MultiMesh, eine Zeile je Seite; an den Abzweigen der Abkürzungen offen.</summary>
    private static MultiMeshInstance3D Curbs(RaceTrack track, RaceTheme theme)
    {
        int n = track.SampleCount;
        var mm = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            Mesh = new BoxMesh { Size = new Vector3(0.8f, 0.6f, 2.1f), Material = Greybox.Mat(Colors.White, vertexColor: true) },
            InstanceCount = n * 2,
        };
        float step = track.Length / n;
        for (int i = 0; i < n; i++)
        {
            float s = i * step;
            var dir = track.DirectionAt(s);
            float yaw = Mathf.Atan2(-dir.X, -dir.Y);
            for (int side = 0; side < 2; side++)
            {
                float lat = (side == 0 ? -1f : 1f) * (track.HalfWidth + 0.4f);
                var basis = new Basis(Vector3.Up, yaw) * new Basis(Vector3.Right, Mathf.Atan(track.SlopeAt(s)));
                var pos = track.ToWorld(s, lat);
                if (InShortcutMouth(track, pos) || OverDrawbridge(track, s)) basis = basis.Scaled(Vector3.Zero);
                mm.SetInstanceTransform(i * 2 + side, new Transform3D(basis, V(pos, track.HeightAt(s) + 0.3f)));
                mm.SetInstanceColor(i * 2 + side, CurbColor(i, theme));
            }
        }
        return new MultiMeshInstance3D { Name = "Banden", Multimesh = mm };
    }

    /// <summary>Banden gestreift mit Weiß, je 8 Felder eine Farbe des Bioms (am Strand bunte Windschutze).</summary>
    private static Color CurbColor(int i, RaceTheme theme)
    {
        var stripes = theme.Curbs;
        return (i / 2) % 2 == 0 ? stripes[(i / 8) % stripes.Length] : theme.CurbLight;
    }

    private static Node3D StartLine(RaceTrack track, RaceTheme theme)
    {
        var root = new Node3D { Name = "Startlinie" };
        var dir = track.DirectionAt(0f);
        float yaw = Mathf.Atan2(-dir.X, -dir.Y);
        for (int k = 0; k < 10; k++)
        {
            for (int row = 0; row < 2; row++)
            {
                float lat = -track.HalfWidth + track.HalfWidth * 2f * (k + 0.5f) / 10f;
                var box = Greybox.Box(new Vector3(2f, 0.05f, 1f), (k + row) % 2 == 0 ? Colors.Black : Colors.White, V(track.ToWorld(row * 1f, lat), track.HeightAt(row * 1f) + 0.04f));
                box.Rotation = new Vector3(0, yaw, 0);
                root.AddChild(box);
            }
        }
        // Torbogen „Großer Preis der Promenade“ mit Eistüte
        foreach (float side in new[] { -1f, 1f })
            root.AddChild(Greybox.Box(new Vector3(0.6f, 6f, 0.6f), theme.Arch, V(track.ToWorld(0f, side * (track.HalfWidth + 1.5f)), 3f)));
        var beam = Greybox.Box(new Vector3(track.HalfWidth * 2f + 4f, 1.2f, 0.6f), theme.ArchBeam, V(track.PointAt(0f), 6.4f));
        beam.Rotation = new Vector3(0, yaw, 0);
        root.AddChild(beam);
        return root;
    }

    private Node3D ObjectView(RaceTrack track, TrackObject o)
    {
        var n = new Node3D { Position = V(o.Position, o.Height) };
        switch (o.Kind)
        {
            case TrackFeatureKind.ItemRow:
                // Kühlbox: hellblau mit weißem Deckel, schwebt und dreht sich.
                n.AddChild(Greybox.Box(new Vector3(1.4f, 1.0f, 1.0f), new Color(0.45f, 0.8f, 1f), new Vector3(0, 1.2f, 0)));
                n.AddChild(Greybox.Box(new Vector3(1.5f, 0.25f, 1.1f), Colors.White, new Vector3(0, 1.8f, 0)));
                break;
            case TrackFeatureKind.SandCastle:
                n.AddChild(ObstacleView(track.Id, o.Radius));
                break;
            case TrackFeatureKind.Crab:
                n.AddChild(CrosserView(track.Id));
                break;
            case TrackFeatureKind.BoostPad:
            {
                // Sonnencreme-Spur: gelbe Pfeile in Fahrtrichtung.
                var dir = track.DirectionAt(track.Project(o.Position).S);
                n.Rotation = new Vector3(0, Mathf.Atan2(-dir.X, -dir.Y), 0);
                for (int k = 0; k < 3; k++)
                    n.AddChild(Chevron(o.Radius * 2f, 1.1f, _theme.Boost, new Vector3(0, 0.08f, 3f - k * 2.6f)));
                break;
            }
        }
        return n;
    }

    public void Sync(float time)
    {
        var objs = _sim.Objects;
        for (int i = 0; i < objs.Count; i++)
        {
            var o = objs[i];
            var v = _objectViews[i];
            switch (o.Kind)
            {
                case TrackFeatureKind.ItemRow:
                    v.Visible = o.Active;
                    v.Rotation = new Vector3(0, time * 1.5f + i, 0);
                    v.Position = V(o.Position, o.Height + 0.2f * Mathf.Sin(time * 3f + i));
                    break;
                case TrackFeatureKind.SandCastle:
                    v.Visible = o.Active;
                    break;
                case TrackFeatureKind.Crab:
                    v.Position = V(o.Position, _sim.Track.HeightAt(_sim.Track.Project(o.Position, _sim.Track.HintAt(o.S)).S));
                    v.Rotation = new Vector3(o.Active ? 0f : Mathf.Pi, 0, 0); // betäubt: auf dem Rücken
                    break;
            }
        }
        SyncTraps();
        SyncShots(time);
        SyncBullets();
        SyncDecor(time);
        SyncFun(time);
    }

    private void SyncTraps()
    {
        var live = new HashSet<RaceTrap>(_sim.Traps);
        foreach (var (t, v) in new List<KeyValuePair<RaceTrap, Node3D>>(_traps))
        {
            if (live.Contains(t)) continue;
            v.QueueFree();
            _traps.Remove(t);
        }
        foreach (var t in _sim.Traps)
        {
            if (_traps.ContainsKey(t)) continue;
            var n = new Node3D { Position = V(t.Position, t.Height) };
            if (t.Kind == TrapKind.Cream)
            {
                n.AddChild(Greybox.Cylinder(t.Radius, 0.3f, new Color(1f, 0.98f, 0.92f), new Vector3(0, 0.15f, 0), topRadius: t.Radius * 0.6f));
                n.AddChild(Greybox.Cylinder(0.5f, 0.6f, new Color(1f, 0.98f, 0.92f), new Vector3(0, 0.5f, 0), topRadius: 0.05f));
            }
            else
            {
                // Zwergen-Baustelle: rote Mützen und rot-weiße Bake
                for (int k = 0; k < 6; k++)
                {
                    float a = k * Mathf.Tau / 6f;
                    var pos = new Vector3(Mathf.Cos(a) * t.Radius * 0.6f, 0, Mathf.Sin(a) * t.Radius * 0.6f);
                    n.AddChild(Greybox.Cylinder(0.3f, 0.7f, new Color(0.3f, 0.45f, 0.9f), pos + new Vector3(0, 0.35f, 0)));
                    n.AddChild(Greybox.Cylinder(0.32f, 0.6f, new Color(0.9f, 0.15f, 0.15f), pos + new Vector3(0, 1.0f, 0), topRadius: 0.02f));
                }
                n.AddChild(Greybox.Box(new Vector3(t.Radius * 2f, 0.4f, 0.2f), new Color(1f, 0.5f, 0.1f), new Vector3(0, 0.8f, 0)));
            }
            AddChild(n);
            _traps[t] = n;
        }
    }

    private void SyncShots(float time)
    {
        var live = new HashSet<RaceProjectile>(_sim.Projectiles);
        foreach (var (p, v) in new List<KeyValuePair<RaceProjectile, Node3D>>(_shots))
        {
            if (live.Contains(p)) continue;
            v.QueueFree();
            _shots.Remove(p);
        }
        foreach (var p in _sim.Projectiles)
        {
            if (!_shots.TryGetValue(p, out var n))
            {
                n = ShotView(p);
                AddChild(n);
                _shots[p] = n;
            }
            n.Position = V(p.Position, p.Height);
            if (p.Kind is ProjectileKind.Frisbee or ProjectileKind.Gulls) n.Rotation = new Vector3(0, time * 12f, 0);
            if (p.Kind is ProjectileKind.HayRoller or ProjectileKind.PressBlock && p.Velocity.LengthSquared() > 0.1f)
                n.Rotation = new Vector3(0, Mathf.Atan2(-p.Velocity.X, -p.Velocity.Y), 0);
        }
    }

    private MultiMesh? _bullets;
    private const int MaxBullets = 96;

    /// <summary>Softeis-Kleckse der Türme, in der Farbe des Wagens. Ein MultiMesh, weil jedes Bild andere fliegen.</summary>
    private void SyncBullets()
    {
        if (!_sim.ShotsEnabled) return;
        if (_bullets == null)
        {
            _bullets = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                UseColors = true,
                Mesh = new SphereMesh { Radius = 0.3f, Height = 0.85f, RadialSegments = 6, Rings = 3, Material = Greybox.Mat(LightEffects.Bright(Colors.White, 1.15f), unshaded: true, vertexColor: true) },
                InstanceCount = MaxBullets,
            };
            AddChild(new MultiMeshInstance3D { Name = "Schuesse", Multimesh = _bullets, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-500, -10, -500), new Vector3(1000, 60, 1000)) });
        }
        int n = Mathf.Min(_sim.Shots.Count, MaxBullets);
        for (int i = 0; i < n; i++)
        {
            var s = _sim.Shots[i];
            var dir = new Vector3(s.Velocity.X, 0, s.Velocity.Y);
            var basis = dir.LengthSquared() > 1f ? Basis.LookingAt(dir, Vector3.Up) * new Basis(Vector3.Right, Mathf.Pi / 2f) : Basis.Identity;
            _bullets.SetInstanceTransform(i, new Transform3D(basis, new Vector3(s.Position.X, s.Height, s.Position.Y)));
            _bullets.SetInstanceColor(i, RaceCarView.ColorOf(_sim.Racers[s.Owner].Spec.Id).Lerp(Colors.White, 0.25f));
        }
        _bullets.VisibleInstanceCount = n;
    }

    private static Node3D ShotView(RaceProjectile p)
    {
        var n = new Node3D();
        switch (p.Kind)
        {
            case ProjectileKind.FizzBomb:
                n.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.7f, Height = 1.4f, RadialSegments = 10, Rings = 5, Material = Greybox.Mat(new Color(0.6f, 1f, 0.4f)) } });
                break;
            case ProjectileKind.Gulls:
                for (int k = 0; k < 3; k++)
                    n.AddChild(Greybox.Box(new Vector3(1.4f, 0.15f, 0.5f), Colors.White, new Vector3(Mathf.Cos(k * 2.1f) * 1.2f, k * 0.3f, Mathf.Sin(k * 2.1f) * 1.2f)));
                break;
            case ProjectileKind.Ticket:
                n.AddChild(Greybox.Box(new Vector3(1.2f, 0.1f, 0.8f), new Color(1f, 0.95f, 0.4f), new Vector3(0, 2f, 0)));
                break;
            case ProjectileKind.IceBall:
                n.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 1.6f, Height = 3.2f, RadialSegments = 12, Rings = 6, Material = Greybox.Mat(new Color(1f, 0.75f, 0.85f)) } });
                break;
            case ProjectileKind.Bouquet:
                n.AddChild(Greybox.Cylinder(0.6f, 1.0f, new Color(1f, 0.4f, 0.6f), default, topRadius: 0.1f));
                break;
            case ProjectileKind.HayRoller:
            {
                var roll = Greybox.Cylinder(1.6f, 3.6f, new Color(0.9f, 0.8f, 0.35f), new Vector3(0, 0.8f, 0));
                roll.RotationDegrees = new Vector3(0, 0, 90);
                n.AddChild(roll);
                break;
            }
            case ProjectileKind.PressBlock:
                n.AddChild(Greybox.Box(new Vector3(2.4f, 2.0f, 2.4f), new Color(0.45f, 0.4f, 0.3f), new Vector3(0, 0.4f, 0)));
                // Gepresster Müll: bunte Schichten und zwei Stahlbänder, sonst nur ein brauner Würfel.
                foreach (var (y, c) in new[] { (-0.2f, new Color(0.3f, 0.5f, 0.75f)), (0.35f, new Color(0.8f, 0.45f, 0.25f)), (0.9f, new Color(0.4f, 0.6f, 0.35f)) })
                    n.AddChild(Greybox.Box(new Vector3(2.46f, 0.22f, 2.46f), c, new Vector3(0, y, 0)));
                foreach (float x in new[] { -0.6f, 0.6f })
                    n.AddChild(Greybox.Box(new Vector3(0.16f, 2.08f, 2.52f), new Color(0.75f, 0.77f, 0.82f), new Vector3(x, 0.4f, 0)));
                break;
            case ProjectileKind.Frisbee:
                n.AddChild(Greybox.Cylinder(1.6f, 0.2f, new Color(0.95f, 0.7f, 0.3f)));
                n.AddChild(Greybox.Cylinder(1.3f, 0.24f, new Color(0.9f, 0.25f, 0.15f)));
                break;
        }
        return n;
    }
}
