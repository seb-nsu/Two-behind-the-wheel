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
    private readonly List<Node3D> _objectViews = new();
    private readonly Dictionary<RaceTrap, Node3D> _traps = new();
    private readonly Dictionary<RaceProjectile, Node3D> _shots = new();

    public static Color SurfaceColor(TrackSurface s) => s switch
    {
        TrackSurface.Sand => new Color(0.93f, 0.82f, 0.56f),
        TrackSurface.Grass => new Color(0.42f, 0.72f, 0.3f),
        TrackSurface.Water => new Color(0.3f, 0.62f, 0.92f),
        TrackSurface.Boards => new Color(0.62f, 0.43f, 0.26f),
        TrackSurface.Lava => new Color(1f, 0.35f, 0.08f),
        _ => new Color(0.44f, 0.44f, 0.48f),
    };

    public void Build(RaceSimulation sim)
    {
        _sim = sim;
        var track = sim.Track;
        AddChild(Ground());
        AddChild(Road(track));
        AddChild(Curbs(track));
        AddChild(StartLine(track));
        AddDecor(track);
        foreach (var o in sim.Objects)
        {
            var v = ObjectView(track, o);
            AddChild(v);
            _objectViews.Add(v);
        }
    }

    private static MeshInstance3D Ground()
    {
        var g = new MeshInstance3D { Name = "Boden", Mesh = new PlaneMesh { Size = new Vector2(900, 900), Material = Greybox.Mat(new Color(0.8f, 0.7f, 0.48f)) } };
        g.Position = new Vector3(0, -0.05f, -110f);
        return g;
    }

    /// <summary>Fahrbahn als ein Netz mit Vertex-Farben; jede Querbahn bekommt die Farbe ihres Bodens.</summary>
    private static MeshInstance3D Road(RaceTrack track)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        int n = track.SampleCount;
        float step = track.Length / n;
        for (int i = 0; i < n; i++)
        {
            float s0 = i * step, s1 = (i + 1) * step;
            for (int b = 0; b < Bands; b++)
            {
                float l0 = -track.HalfWidth + 2f * track.HalfWidth * b / Bands;
                float l1 = -track.HalfWidth + 2f * track.HalfWidth * (b + 1) / Bands;
                var col = SurfaceColor(track.SurfaceAt((s0 + s1) / 2f, (l0 + l1) / 2f));
                // leichtes Schachbrett, damit man Tempo sieht
                if ((i / 4 + b) % 2 == 0) col = col.Darkened(0.05f);
                var a = V(track.ToWorld(s0, l0));
                var bq = V(track.ToWorld(s0, l1));
                var c = V(track.ToWorld(s1, l1));
                var d = V(track.ToWorld(s1, l0));
                foreach (var p in new[] { a, c, bq, a, d, c })
                {
                    st.SetColor(col);
                    st.SetNormal(Vector3.Up);
                    st.AddVertex(p);
                }
            }
        }
        var mesh = st.Commit();
        mesh.SurfaceSetMaterial(0, Greybox.Mat(Colors.White, vertexColor: true));
        return new MeshInstance3D { Name = "Fahrbahn", Mesh = mesh };
    }

    private static Vector3 V(System.Numerics.Vector2 p, float y = 0.02f) => new(p.X, y, p.Y);

    /// <summary>Banden: rot-weiße Klötze als MultiMesh, eine Zeile je Seite.</summary>
    private static MultiMeshInstance3D Curbs(RaceTrack track)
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
                var basis = new Basis(Vector3.Up, yaw);
                mm.SetInstanceTransform(i * 2 + side, new Transform3D(basis, V(track.ToWorld(s, lat), 0.3f)));
                mm.SetInstanceColor(i * 2 + side, (i / 2) % 2 == 0 ? new Color(0.9f, 0.15f, 0.15f) : Colors.White);
            }
        }
        return new MultiMeshInstance3D { Name = "Banden", Multimesh = mm };
    }

    private static Node3D StartLine(RaceTrack track)
    {
        var root = new Node3D { Name = "Startlinie" };
        var dir = track.DirectionAt(0f);
        float yaw = Mathf.Atan2(-dir.X, -dir.Y);
        for (int k = 0; k < 10; k++)
        {
            for (int row = 0; row < 2; row++)
            {
                float lat = -track.HalfWidth + track.HalfWidth * 2f * (k + 0.5f) / 10f;
                var box = Greybox.Box(new Vector3(2f, 0.05f, 1f), (k + row) % 2 == 0 ? Colors.Black : Colors.White, V(track.ToWorld(row * 1f, lat), 0.04f));
                box.Rotation = new Vector3(0, yaw, 0);
                root.AddChild(box);
            }
        }
        // Torbogen „Großer Preis der Promenade“ mit Eistüte
        foreach (float side in new[] { -1f, 1f })
            root.AddChild(Greybox.Box(new Vector3(0.6f, 6f, 0.6f), new Color(1f, 0.62f, 0.72f), V(track.ToWorld(0f, side * (track.HalfWidth + 1.5f)), 3f)));
        var beam = Greybox.Box(new Vector3(track.HalfWidth * 2f + 4f, 1.2f, 0.6f), new Color(1f, 0.95f, 0.85f), V(track.PointAt(0f), 6.4f));
        beam.Rotation = new Vector3(0, yaw, 0);
        root.AddChild(beam);
        return root;
    }

    /// <summary>Strand-Deko neben der Strecke: Sonnenschirme, Palmen, Strandkörbe; das Meer außen.</summary>
    private void AddDecor(RaceTrack track)
    {
        var sea = new MeshInstance3D { Name = "Meer", Mesh = new PlaneMesh { Size = new Vector2(900, 260), Material = Greybox.Mat(new Color(0.25f, 0.55f, 0.85f)) } };
        sea.Position = new Vector3(0, -0.02f, -420f);
        AddChild(sea);
        var rng = new RandomNumberGenerator { Seed = 4711 };
        for (float s = 10f; s < track.Length; s += 22f)
        {
            float side = rng.Randf() < 0.5f ? -1f : 1f;
            var p = V(track.ToWorld(s, side * (track.HalfWidth + rng.RandfRange(4f, 12f))), 0f);
            var surf = track.SurfaceAt(s, side * track.HalfWidth * 0.9f);
            Node3D prop = surf switch
            {
                TrackSurface.Grass => Umbrella(new Color(0.2f, 0.6f, 0.95f)),
                TrackSurface.Water => Palm(),
                _ => rng.Randf() < 0.5f ? Umbrella(rng.Randf() < 0.5f ? new Color(0.95f, 0.3f, 0.3f) : new Color(1f, 0.85f, 0.2f)) : Palm(),
            };
            prop.Position = p;
            AddChild(prop);
        }
    }

    private static Node3D Umbrella(Color c)
    {
        var n = new Node3D();
        n.AddChild(Greybox.Cylinder(0.08f, 2.6f, new Color(0.9f, 0.9f, 0.9f), new Vector3(0, 1.3f, 0)));
        n.AddChild(Greybox.Cylinder(1.6f, 0.6f, c, new Vector3(0, 2.7f, 0), topRadius: 0.1f));
        return n;
    }

    private static Node3D Palm()
    {
        var n = new Node3D();
        n.AddChild(Greybox.Cylinder(0.3f, 6f, new Color(0.55f, 0.4f, 0.25f), new Vector3(0, 3f, 0), topRadius: 0.2f));
        n.AddChild(Greybox.Cylinder(2.4f, 0.8f, new Color(0.2f, 0.6f, 0.25f), new Vector3(0, 6.2f, 0), topRadius: 0.2f));
        return n;
    }

    private static Node3D ObjectView(RaceTrack track, TrackObject o)
    {
        var n = new Node3D { Position = V(o.Position, 0f) };
        switch (o.Kind)
        {
            case TrackFeatureKind.ItemRow:
                // Kühlbox: hellblau mit weißem Deckel, schwebt und dreht sich.
                n.AddChild(Greybox.Box(new Vector3(1.4f, 1.0f, 1.0f), new Color(0.45f, 0.8f, 1f), new Vector3(0, 1.2f, 0)));
                n.AddChild(Greybox.Box(new Vector3(1.5f, 0.25f, 1.1f), Colors.White, new Vector3(0, 1.8f, 0)));
                break;
            case TrackFeatureKind.SandCastle:
                n.AddChild(Greybox.Cylinder(o.Radius, 1.2f, new Color(0.88f, 0.74f, 0.45f), new Vector3(0, 0.6f, 0)));
                n.AddChild(Greybox.Cylinder(o.Radius * 0.6f, 1.6f, new Color(0.88f, 0.74f, 0.45f), new Vector3(0, 1.8f, 0), topRadius: 0.1f));
                break;
            case TrackFeatureKind.Crab:
                n.AddChild(Greybox.Box(new Vector3(1.6f, 0.6f, 1.0f), new Color(0.9f, 0.3f, 0.2f), new Vector3(0, 0.5f, 0)));
                n.AddChild(Greybox.Box(new Vector3(0.5f, 0.4f, 0.5f), new Color(0.95f, 0.4f, 0.25f), new Vector3(-1.1f, 0.7f, -0.4f)));
                n.AddChild(Greybox.Box(new Vector3(0.5f, 0.4f, 0.5f), new Color(0.95f, 0.4f, 0.25f), new Vector3(1.1f, 0.7f, -0.4f)));
                break;
            case TrackFeatureKind.BoostPad:
            {
                // Sonnencreme-Spur: gelbe Pfeile in Fahrtrichtung.
                var dir = track.DirectionAt(track.Project(o.Position).S);
                n.Rotation = new Vector3(0, Mathf.Atan2(-dir.X, -dir.Y), 0);
                for (int k = 0; k < 3; k++)
                    n.AddChild(Greybox.Box(new Vector3(o.Radius * 2f, 0.06f, 1.2f), new Color(1f, 0.92f, 0.35f), new Vector3(0, 0.06f, 3f - k * 3f)));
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
                    v.Position = V(o.Position, 0.2f * Mathf.Sin(time * 3f + i));
                    break;
                case TrackFeatureKind.SandCastle:
                    v.Visible = o.Active;
                    break;
                case TrackFeatureKind.Crab:
                    v.Position = V(o.Position, 0f);
                    v.Rotation = new Vector3(o.Active ? 0f : Mathf.Pi, 0, 0); // betäubt: auf dem Rücken
                    break;
            }
        }
        SyncTraps();
        SyncShots(time);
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
            var n = new Node3D { Position = V(t.Position, 0f) };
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
                break;
            case ProjectileKind.Frisbee:
                n.AddChild(Greybox.Cylinder(1.6f, 0.2f, new Color(0.95f, 0.7f, 0.3f)));
                n.AddChild(Greybox.Cylinder(1.3f, 0.24f, new Color(0.9f, 0.25f, 0.15f)));
                break;
        }
        return n;
    }
}
