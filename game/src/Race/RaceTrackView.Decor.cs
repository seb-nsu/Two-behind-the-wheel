using System;
using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Core.Race;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.Race;

/// <summary>
/// Umgebung der Strandstrecke (Sebastian 07.12.2026: „wirkt noch sehr kahl“): Tribüne mit jubelnden Zuschauern am
/// Start, Wimpelketten, Torbögen, Strandbar, Strandkörbe, Schirme und Handtücher, Volleyballfeld und Lagerfeuer im
/// Innenfeld, Dünen mit Strandhafer, Rettungstürme, Meer mit Brandung, Seebrücke, Leuchtturm, Booten und Bojen,
/// kreisende Möwen und Kurvenschilder an den engen Kurven. Alles Greybox oder vorhandene Blockbench-Modelle.
/// </summary>
public partial class RaceTrackView
{
    /// <summary>Z-Linie, ab der das Meer beginnt (die Strecke reicht bis etwa −232).</summary>
    private const float ShoreZ = -262f;

    private static readonly Color Towel1 = new(0.95f, 0.35f, 0.45f), Towel2 = new(0.3f, 0.75f, 0.95f), Towel3 = new(1f, 0.85f, 0.25f);
    private static readonly Color DuneColor = new(0.92f, 0.82f, 0.6f), GrassTuft = new(0.55f, 0.65f, 0.3f), Wood = new(0.55f, 0.4f, 0.25f);

    private MultiMesh? _crowd;
    private readonly List<Transform3D> _crowdBase = new();
    private readonly List<Node3D> _bobbers = new();
    private readonly List<(Node3D Node, Vector3 Center, float Radius, float Speed, float Phase)> _gulls = new();
    private MeshInstance3D? _surf;
    private RandomNumberGenerator _rng = new() { Seed = 4711 };
    private float _innerSign;

    private void AddDecor(RaceTrack track)
    {
        _rng = new RandomNumberGenerator { Seed = 4711 };
        // Welche Seite (Vorzeichen des Versatzes) ist das Innenfeld? Der Schwerpunkt der Mittellinie liegt innen.
        var c = System.Numerics.Vector2.Zero;
        for (int i = 0; i < track.SampleCount; i++) c += track.Sample(i);
        c /= track.SampleCount;
        _innerSign = MathF.Sign(track.Project(c).Lateral);

        AddSea(track);
        AddGrandstand(track, beach: true);
        AddBunting(track);
        AddArches(track);
        AddCornerSigns(track);
        AddRoadside(track);
        AddInfield(track, c);
        AddDunes(track);
        AddGulls(c);
    }

    // ---------- Meer ----------

    private void AddSea(RaceTrack track)
    {
        var sea = new MeshInstance3D { Name = "Meer", Mesh = new PlaneMesh { Size = new Vector2(1000, 400), Material = Greybox.Mat(new Color(0.22f, 0.52f, 0.85f)) } };
        sea.Position = new Vector3(0, -0.02f, ShoreZ - 200f);
        AddChild(sea);
        // Flaches, helleres Wasser und nasser Sand vor der Brandung
        AddChild(Greybox.Box(new Vector3(1000, 0.02f, 18f), new Color(0.38f, 0.7f, 0.9f), new Vector3(0, -0.01f, ShoreZ - 9f)));
        AddChild(Greybox.Box(new Vector3(1000, 0.02f, 10f), new Color(0.8f, 0.68f, 0.48f), new Vector3(0, -0.03f, ShoreZ + 5f)));
        _surf = Greybox.Box(new Vector3(1000, 0.05f, 1.6f), new Color(0.97f, 0.98f, 1f), new Vector3(0, 0.01f, ShoreZ));
        AddChild(_surf);

        // Seebrücke mit Leuchtturm am Ende
        float px = -40f;
        var pier = new Node3D { Name = "Seebruecke" };
        pier.AddChild(Greybox.Box(new Vector3(6f, 0.4f, 110f), Wood, new Vector3(px, 1.6f, ShoreZ - 50f)));
        for (float z = ShoreZ + 2f; z > ShoreZ - 104f; z -= 8f)
            foreach (float dx in new[] { -2.6f, 2.6f })
            {
                pier.AddChild(Greybox.Cylinder(0.25f, 3f, Wood.Darkened(0.3f), new Vector3(px + dx, 0.2f, z)));
                pier.AddChild(Greybox.Cylinder(0.08f, 1.2f, Colors.White, new Vector3(px + dx, 2.4f, z)));
            }
        pier.AddChild(Greybox.Cylinder(3f, 4f, new Color(0.45f, 0.43f, 0.4f), new Vector3(px, 0f, ShoreZ - 112f)));
        for (int k = 0; k < 5; k++)
            pier.AddChild(Greybox.Cylinder(1.8f - k * 0.15f, 3f, k % 2 == 0 ? new Color(0.9f, 0.15f, 0.15f) : Colors.White, new Vector3(px, 3.5f + k * 3f, ShoreZ - 112f), topRadius: 1.65f - k * 0.15f));
        pier.AddChild(Greybox.Box(new Vector3(2.4f, 2f, 2.4f), new Color(1f, 0.95f, 0.6f), new Vector3(px, 19f, ShoreZ - 112f)));
        pier.AddChild(Greybox.Cylinder(1.8f, 1.4f, new Color(0.9f, 0.15f, 0.15f), new Vector3(px, 20.7f, ShoreZ - 112f), topRadius: 0.1f));
        AddChild(pier);

        // Segelboote und Bojen schaukeln (siehe SyncDecor)
        for (int k = 0; k < 6; k++)
        {
            var boat = new Node3D { Position = new Vector3(_rng.RandfRange(-300f, 300f), 0f, ShoreZ - _rng.RandfRange(60f, 260f)), RotationDegrees = new Vector3(0, _rng.RandfRange(0f, 360f), 0) };
            var hull = k % 3 == 0 ? new Color(0.95f, 0.95f, 0.95f) : k % 3 == 1 ? new Color(0.85f, 0.25f, 0.2f) : new Color(0.2f, 0.35f, 0.7f);
            boat.AddChild(Greybox.Box(new Vector3(2.4f, 1f, 6f), hull, new Vector3(0, 0.3f, 0)));
            boat.AddChild(Greybox.Cylinder(0.12f, 7f, Colors.White, new Vector3(0, 4f, 0.3f)));
            var sail = Greybox.Box(new Vector3(0.08f, 5.5f, 3.2f), k % 2 == 0 ? Colors.White : new Color(1f, 0.85f, 0.3f), new Vector3(0, 4.3f, -1.3f));
            boat.AddChild(sail);
            AddChild(boat);
            _bobbers.Add(boat);
        }
        for (float x = -320f; x <= 320f; x += 32f)
        {
            var buoy = new Node3D { Position = new Vector3(x, 0f, ShoreZ - 40f) };
            buoy.AddChild(Greybox.Cylinder(0.6f, 0.9f, ((int)(x / 32f) & 1) == 0 ? new Color(0.95f, 0.3f, 0.15f) : new Color(1f, 0.9f, 0.2f), new Vector3(0, 0.3f, 0)));
            AddChild(buoy);
            _bobbers.Add(buoy);
        }
    }

    // ---------- Start und Ziel ----------

    /// <summary>Tribüne außen an der Startgeraden, drei Stufen, rund 150 Zuschauer als MultiMesh, die beim Rennen jubeln.</summary>
    private void AddGrandstand(RaceTrack track, bool beach)
    {
        float outer = -_innerSign;
        var root = new Node3D { Name = "Tribuene" };
        var transforms = new List<(Transform3D, Color)>();
        var shirt = new[] { new Color(0.95f, 0.3f, 0.3f), new Color(0.3f, 0.6f, 0.95f), new Color(1f, 0.85f, 0.2f), new Color(0.4f, 0.8f, 0.4f), Colors.White, new Color(1f, 0.55f, 0.75f) };
        for (float s = -36f; s <= 36f; s += 4f)
        {
            var dir = track.DirectionAt(s);
            float yaw = Mathf.Atan2(-dir.X, -dir.Y);
            var basis = new Basis(Vector3.Up, yaw);
            for (int row = 0; row < 3; row++)
            {
                float lat = outer * (track.HalfWidth + 5f + row * 2.2f);
                var p = V(track.ToWorld(s, lat), 0f);
                var step = Greybox.Box(new Vector3(4.1f, 0.8f + row * 0.9f, 2.2f), row % 2 == 0 ? new Color(0.85f, 0.85f, 0.88f) : new Color(0.6f, 0.75f, 0.9f), p + new Vector3(0, (0.8f + row * 0.9f) / 2f, 0));
                step.Rotation = new Vector3(0, yaw, 0);
                root.AddChild(step);
                for (int k = 0; k < 3; k++)
                {
                    var along = new Vector3(dir.X, 0, dir.Y) * (k - 1) * 1.3f;
                    var pos = p + along + new Vector3(0, 0.8f + row * 0.9f + 0.55f, 0);
                    transforms.Add((new Transform3D(basis, pos), shirt[_rng.RandiRange(0, shirt.Length - 1)]));
                }
            }
        }
        // Dach über der Tribüne
        var mid = V(track.ToWorld(0f, outer * (track.HalfWidth + 7.2f)), 7f);
        var dir0 = track.DirectionAt(0f);
        var roof = Greybox.Box(new Vector3(9f, 0.3f, 78f), _theme.Arch, mid);
        roof.Rotation = new Vector3(0, Mathf.Atan2(-dir0.X, -dir0.Y), 0);
        root.AddChild(roof);
        foreach (float s in new[] { -36f, 0f, 36f })
            root.AddChild(Greybox.Cylinder(0.2f, 7f, Colors.White, V(track.ToWorld(s, outer * (track.HalfWidth + 10.5f)), 3.5f)));

        _crowd = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            Mesh = new BoxMesh { Size = new Vector3(0.5f, 0.9f, 0.4f), Material = Greybox.Mat(Colors.White, vertexColor: true) },
            InstanceCount = transforms.Count,
        };
        for (int i = 0; i < transforms.Count; i++)
        {
            _crowd.SetInstanceTransform(i, transforms[i].Item1);
            _crowd.SetInstanceColor(i, transforms[i].Item2);
            _crowdBase.Add(transforms[i].Item1);
        }
        root.AddChild(new MultiMeshInstance3D { Name = "Zuschauer", Multimesh = _crowd });

        AddChild(root);
        if (!beach) return;
        // Strandbar und Eisbude innen an der Startgeraden
        PlaceModel("strand_strandbar", V(track.ToWorld(20f, _innerSign * (track.HalfWidth + 9f)), 0f), Mathf.RadToDeg(Mathf.Atan2(-dir0.X, -dir0.Y)) + (_innerSign > 0 ? -90f : 90f));
        var kiosk = new Node3D { Position = V(track.ToWorld(-25f, _innerSign * (track.HalfWidth + 7f)), 0f) };
        kiosk.AddChild(Greybox.Box(new Vector3(4f, 3f, 3f), new Color(1f, 0.85f, 0.9f), new Vector3(0, 1.5f, 0)));
        kiosk.AddChild(Greybox.Box(new Vector3(4.6f, 0.3f, 3.6f), new Color(0.9f, 0.3f, 0.45f), new Vector3(0, 3.2f, 0)));
        kiosk.AddChild(Greybox.Cylinder(0.05f, 2f, new Color(0.85f, 0.6f, 0.3f), new Vector3(0, 4.3f, 0), topRadius: 0.7f));
        kiosk.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.8f, Height = 1.6f, RadialSegments = 10, Rings = 5, Material = Greybox.Mat(new Color(1f, 0.7f, 0.8f)) }, Position = new Vector3(0, 5.5f, 0) });
        AddChild(kiosk);
    }

    /// <summary>Wimpelketten über die Startgerade: bunte Dreiecke an Leinen zwischen Masten.</summary>
    private void AddBunting(RaceTrack track)
    {
        var colors = new[] { new Color(0.95f, 0.25f, 0.25f), new Color(1f, 0.85f, 0.2f), new Color(0.3f, 0.6f, 0.95f), new Color(0.35f, 0.8f, 0.4f), Colors.White };
        for (float s = 24f; s <= 120f; s += 24f)
        {
            var a = V(track.ToWorld(s, -(track.HalfWidth + 2f)), 0f);
            var b = V(track.ToWorld(s, track.HalfWidth + 2f), 0f);
            AddChild(Greybox.Cylinder(0.12f, 7f, Colors.White, a + new Vector3(0, 3.5f, 0)));
            AddChild(Greybox.Cylinder(0.12f, 7f, Colors.White, b + new Vector3(0, 3.5f, 0)));
            for (int k = 1; k < 14; k++)
            {
                float t = k / 14f;
                var p = a.Lerp(b, t) + new Vector3(0, 6.8f - 1.4f * Mathf.Sin(t * Mathf.Pi), 0);
                var flag = Greybox.Cylinder(0.35f, 0.8f, colors[k % colors.Length], p, topRadius: 0.01f);
                flag.RotationDegrees = new Vector3(180, 0, 0);
                AddChild(flag);
            }
        }
    }

    /// <summary>Zwei weitere Torbögen auf der Strecke (Werbebanner wie beim Kart-Grand-Prix).</summary>
    private void AddArches(RaceTrack track, float first = 0.47f, float second = 0.86f)
    {
        foreach (var (f, col) in new[] { (first, _theme.Curbs[1 % _theme.Curbs.Length]), (second, _theme.Curbs[2 % _theme.Curbs.Length]) })
        {
            float s = f * track.Length;
            var dir = track.DirectionAt(s);
            float yaw = Mathf.Atan2(-dir.X, -dir.Y);
            foreach (float side in new[] { -1f, 1f })
                AddChild(Greybox.Cylinder(0.45f, 6.5f, Colors.White, V(track.ToWorld(s, side * (track.HalfWidth + 1.5f)), 3.25f)));
            var beam = Greybox.Box(new Vector3(track.HalfWidth * 2f + 4f, 1.4f, 0.5f), col, V(track.PointAt(s), 6.6f));
            beam.Rotation = new Vector3(0, yaw, 0);
            AddChild(beam);
            for (int k = 0; k < 5; k++)
            {
                var dot = Greybox.Box(new Vector3(1.2f, 0.8f, 0.55f), Colors.White, V(track.ToWorld(s, -8f + k * 4f), 6.6f));
                dot.Rotation = new Vector3(0, yaw, 0);
                AddChild(dot);
            }
        }
    }

    /// <summary>Rot-weiße Pfeiltafeln außen an den engen Kurven: zeigen, wo gedriftet wird.</summary>
    private void AddCornerSigns(RaceTrack track)
    {
        float lastSign = -100f;
        for (float s = 0f; s < track.Length; s += 2f)
        {
            float turn = track.TurnAhead(s, 26f);
            if (MathF.Abs(turn) < 1.0f || s - lastSign < 40f) continue;
            lastSign = s;
            // Positiver Winkel = Linkskurve, außen ist dann rechts (positiver Versatz).
            float outer = turn > 0f ? 1f : -1f;
            for (int k = 0; k < 4; k++)
            {
                float ss = s + 10f + k * 5f;
                var dir = track.DirectionAt(ss);
                var p = V(track.ToWorld(ss, outer * (track.HalfWidth + 1.6f)), 0f);
                var board = new Node3D { Position = p, Rotation = new Vector3(0, Mathf.Atan2(-dir.X, -dir.Y) + Mathf.Pi / 2f, 0) };
                board.AddChild(Greybox.Box(new Vector3(0.15f, 1.4f, 2.4f), Colors.White, new Vector3(0, 1.2f, 0)));
                var arrow = Greybox.Box(new Vector3(0.2f, 0.5f, 1.4f), new Color(0.9f, 0.15f, 0.15f), new Vector3(0, 1.2f, 0));
                arrow.RotationDegrees = new Vector3(outer * 35f, 0, 0);
                board.AddChild(arrow);
                board.AddChild(Greybox.Cylinder(0.08f, 0.5f, Colors.Gray, new Vector3(0, 0.25f, 0)));
                AddChild(board);
            }
        }
    }

    // ---------- Rand und Innenfeld ----------

    /// <summary>Strandleben neben der Strecke: Schirme mit Handtüchern, Strandkörbe, Palmen, Surfbretter, Bälle, Rettungstürme.</summary>
    private void AddRoadside(RaceTrack track)
    {
        float lastTower = -300f;
        for (float s = 50f; s < track.Length - 10f; s += 13f)
        {
            float side = _rng.Randf() < 0.5f ? -1f : 1f;
            float lat = side * (track.HalfWidth + _rng.RandfRange(4f, 14f));
            var world = track.ToWorld(s, lat);
            if (!FarFromTrack(track, world, 3.5f)) continue;
            var p = V(world, 0f);
            float roll = _rng.Randf();
            var surf = track.SurfaceAt(s, side * track.HalfWidth * 0.9f);
            if (world.Y < -215f && s - lastTower > 180f)
            {
                lastTower = s;
                PlaceModel("strand_rettungsturm", p, 0f, LifeguardTower);
            }
            else if (surf == TrackSurface.Grass) AddChild(Towels(p, 2));
            else if (roll < 0.3f) AddChild(UmbrellaSpot(p));
            else if (roll < 0.5f) PlaceModel("strand_strandkorb", p, _rng.RandfRange(0f, 360f), () => BeachChair(Towel2));
            else if (roll < 0.7f) PlaceModel("strand_palme", p, _rng.RandfRange(0f, 360f), Palm, _rng.RandfRange(0.85f, 1.15f));
            else if (roll < 0.82f) AddChild(Surfboards(p));
            else if (roll < 0.92f) AddChild(SandCastleDecor(p));
            else AddChild(BeachBall(p));
        }
    }

    /// <summary>Innenfeld: Volleyballfeld, Lagerfeuer mit Baumstämmen, Handtuch-Inseln, Palmengruppen.</summary>
    private void AddInfield(RaceTrack track, System.Numerics.Vector2 c)
    {
        var court = new Node3D { Name = "Volleyball", Position = new Vector3(c.X + 20f, 0f, c.Y + 10f) };
        foreach (var (x, z, w, d) in new[] { (0f, -8f, 9f, 0.15f), (0f, 8f, 9f, 0.15f), (-4.5f, 0f, 0.15f, 16f), (4.5f, 0f, 0.15f, 16f) })
            court.AddChild(Greybox.Box(new Vector3(w, 0.03f, d), Colors.White, new Vector3(x, 0.02f, z)));
        foreach (float x in new[] { -5f, 5f }) court.AddChild(Greybox.Cylinder(0.1f, 2.6f, Colors.White, new Vector3(x, 1.3f, 0)));
        court.AddChild(Greybox.Box(new Vector3(10f, 0.9f, 0.05f), new Color(0.2f, 0.2f, 0.25f), new Vector3(0, 2.1f, 0)));
        court.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.25f, Height = 0.5f, RadialSegments = 8, Rings = 4, Material = Greybox.Mat(new Color(1f, 0.95f, 0.5f)) }, Position = new Vector3(1.5f, 3.4f, -2f) });
        AddChild(court);

        var fire = new Node3D { Name = "Lagerfeuer", Position = new Vector3(c.X - 30f, 0f, c.Y - 20f) };
        for (int k = 0; k < 4; k++)
        {
            float a = k * Mathf.Tau / 4f;
            var log = Greybox.Cylinder(0.35f, 3.2f, Wood, new Vector3(Mathf.Cos(a) * 3.2f, 0.35f, Mathf.Sin(a) * 3.2f));
            log.Rotation = new Vector3(Mathf.Pi / 2f, a, 0);
            fire.AddChild(log);
        }
        fire.AddChild(Greybox.Cylinder(0.8f, 1.4f, new Color(1f, 0.55f, 0.1f), new Vector3(0, 0.7f, 0), topRadius: 0.05f));
        fire.AddChild(Greybox.Cylinder(0.5f, 1.0f, new Color(1f, 0.85f, 0.3f), new Vector3(0, 0.6f, 0), topRadius: 0.05f));
        AddChild(fire);

        for (int k = 0; k < 40; k++)
        {
            var p2 = c + new System.Numerics.Vector2(_rng.RandfRange(-120f, 120f), _rng.RandfRange(-80f, 80f));
            if (!FarFromTrack(track, p2, 6f) || MathF.Sign(track.Project(p2).Lateral) != _innerSign) continue;
            var p = new Vector3(p2.X, 0f, p2.Y);
            float roll = _rng.Randf();
            if (roll < 0.35f) PlaceModel("strand_palme", p, _rng.RandfRange(0f, 360f), Palm, _rng.RandfRange(0.9f, 1.2f));
            else if (roll < 0.6f) AddChild(UmbrellaSpot(p));
            else if (roll < 0.75f) AddChild(Towels(p, 3));
            else if (roll < 0.88f) AddChild(Dune(p, _rng.RandfRange(3f, 6f)));
            else AddChild(SandCastleDecor(p));
        }
    }

    /// <summary>Dünen mit Strandhafer hinter der Tribüne und an den Seiten, damit der Horizont nicht leer ist.</summary>
    private void AddDunes(RaceTrack track)
    {
        for (int k = 0; k < 70; k++)
        {
            var p2 = new System.Numerics.Vector2(_rng.RandfRange(-260f, 280f), _rng.RandfRange(-250f, 90f));
            if (!FarFromTrack(track, p2, 28f)) continue;
            AddChild(Dune(new Vector3(p2.X, 0f, p2.Y), _rng.RandfRange(5f, 12f)));
        }
        // Reihe bunter Strandhäuschen hinter den Dünen am Nordrand
        var hut = new[] { new Color(0.95f, 0.4f, 0.4f), new Color(0.4f, 0.65f, 0.95f), new Color(1f, 0.85f, 0.35f), new Color(0.5f, 0.85f, 0.55f), Colors.White };
        for (int k = 0; k < 16; k++)
        {
            var p = new Vector3(-150f + k * 9f, 0f, 70f);
            var h = new Node3D { Position = p };
            h.AddChild(Greybox.Box(new Vector3(4f, 3.2f, 3.6f), hut[k % hut.Length], new Vector3(0, 1.6f, 0)));
            var roof = Greybox.Box(new Vector3(3.2f, 3.2f, 3.8f), Colors.White, new Vector3(0, 3.2f, 0));
            roof.RotationDegrees = new Vector3(0, 0, 45);
            roof.Scale = new Vector3(1f, 0.5f, 1f);
            h.AddChild(roof);
            h.AddChild(Greybox.Box(new Vector3(1.2f, 2f, 0.1f), Wood, new Vector3(0, 1f, -1.85f)));
            AddChild(h);
        }
    }

    private void AddGulls(System.Numerics.Vector2 c)
    {
        for (int k = 0; k < 8; k++)
        {
            var gull = new Node3D();
            if (Ps1Model.Load("res://assets/modelle/gegner_moewe.glb") is { } m) { m.Scale = Vector3.One * 0.8f; gull.AddChild(m); }
            else
            {
                gull.AddChild(Greybox.Box(new Vector3(0.5f, 0.4f, 1.2f), Colors.White));
                gull.AddChild(Greybox.Box(new Vector3(2.6f, 0.08f, 0.6f), new Color(0.85f, 0.85f, 0.9f)));
            }
            AddChild(gull);
            var center = new Vector3(c.X + _rng.RandfRange(-150f, 150f), _rng.RandfRange(14f, 26f), c.Y + _rng.RandfRange(-140f, 60f));
            _gulls.Add((gull, center, _rng.RandfRange(15f, 40f), _rng.RandfRange(0.25f, 0.5f) * (k % 2 == 0 ? 1f : -1f), _rng.RandfRange(0f, Mathf.Tau)));
        }
    }

    private void SyncDecor(float time)
    {
        SyncSpinners(time);
        if (_crowd != null && _sim.Phase != RacePhase.Countdown)
        {
            // Die Zuschauer hüpfen, wenn Wagen vorbeikommen, und jubeln die ganze Zeit ein wenig.
            float near = 0f;
            foreach (var r in _sim.Racers) if (MathF.Abs(_sim.Track.Delta(0f, r.S)) < 60f) near = 1f;
            for (int i = 0; i < _crowdBase.Count; i++)
            {
                float hop = Mathf.Max(0f, Mathf.Sin(time * (6f + (i % 5)) + i * 1.7f)) * (0.12f + 0.35f * near);
                var t = _crowdBase[i];
                _crowd.SetInstanceTransform(i, t with { Origin = t.Origin + new Vector3(0, hop, 0) });
            }
        }
        for (int i = 0; i < _bobbers.Count; i++)
        {
            var b = _bobbers[i];
            b.Position = b.Position with { Y = 0.25f * Mathf.Sin(time * 1.3f + i) };
            b.Rotation = b.Rotation with { Z = 0.06f * Mathf.Sin(time * 0.9f + i * 0.7f) };
        }
        if (_surf != null) _surf.Position = _surf.Position with { Z = ShoreZ + 1.2f * Mathf.Sin(time * 0.7f) };
        foreach (var (node, center, radius, speed, phase) in _gulls)
        {
            float a = phase + time * speed;
            node.Position = center + new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(time * 0.8f + phase) * 1.5f, Mathf.Sin(a) * radius);
            node.Rotation = new Vector3(0, -a + (speed > 0 ? 0f : Mathf.Pi), 0.25f * Mathf.Sign(speed));
        }
    }

    // ---------- Bausteine ----------

    private static bool FarFromTrack(RaceTrack track, System.Numerics.Vector2 p, float margin) =>
        MathF.Abs(track.Project(p).Lateral) > track.HalfWidth + margin;

    /// <summary>Blockbench-Modell laden, sonst Greybox aus <paramref name="fallback"/>.</summary>
    private void PlaceModel(string name, Vector3 pos, float yaw, System.Func<Node3D>? fallback = null, float scale = 1f)
    {
        var n = Ps1Model.Load($"res://assets/modelle/{name}.glb") ?? fallback?.Invoke();
        if (n == null) return;
        n.Position = pos;
        n.RotationDegrees = new Vector3(0, yaw, 0);
        n.Scale = Vector3.One * scale;
        AddChild(n);
    }

    private Node3D UmbrellaSpot(Vector3 p)
    {
        var n = new Node3D { Position = p };
        var cols = new[] { new Color(0.95f, 0.3f, 0.3f), new Color(1f, 0.85f, 0.2f), new Color(0.3f, 0.65f, 0.95f), new Color(0.4f, 0.85f, 0.5f) };
        var c = cols[_rng.RandiRange(0, cols.Length - 1)];
        n.AddChild(Greybox.Cylinder(0.08f, 2.6f, new Color(0.9f, 0.9f, 0.9f), new Vector3(0, 1.3f, 0)));
        n.AddChild(Greybox.Cylinder(1.8f, 0.6f, c, new Vector3(0, 2.7f, 0), topRadius: 0.1f));
        n.AddChild(Greybox.Cylinder(1.0f, 0.62f, Colors.White, new Vector3(0, 2.72f, 0), topRadius: 0.1f));
        var towel = Greybox.Box(new Vector3(1f, 0.04f, 2f), _rng.Randf() < 0.5f ? Towel1 : Towel3, new Vector3(1.2f, 0.03f, 0.4f));
        towel.RotationDegrees = new Vector3(0, _rng.RandfRange(-30f, 30f), 0);
        n.AddChild(towel);
        if (_rng.Randf() < 0.5f) n.AddChild(Greybox.Box(new Vector3(0.6f, 0.5f, 0.4f), new Color(0.45f, 0.8f, 1f), new Vector3(-1f, 0.25f, 0.6f)));
        return n;
    }

    private Node3D Towels(Vector3 p, int count)
    {
        var n = new Node3D { Position = p };
        var cols = new[] { Towel1, Towel2, Towel3, Colors.White };
        for (int k = 0; k < count; k++)
        {
            var t = Greybox.Box(new Vector3(1f, 0.04f, 2f), cols[_rng.RandiRange(0, cols.Length - 1)], new Vector3(k * 1.4f, 0.03f, _rng.RandfRange(-0.5f, 0.5f)));
            t.RotationDegrees = new Vector3(0, _rng.RandfRange(-20f, 20f), 0);
            n.AddChild(t);
        }
        return n;
    }

    private Node3D Surfboards(Vector3 p)
    {
        var n = new Node3D { Position = p };
        var cols = new[] { new Color(0.3f, 0.75f, 0.95f), new Color(1f, 0.55f, 0.2f), Colors.White, new Color(0.95f, 0.35f, 0.6f) };
        for (int k = 0; k < 3; k++)
        {
            var b = Greybox.Box(new Vector3(0.6f, 2.4f, 0.12f), cols[(k + _rng.RandiRange(0, 3)) % cols.Length], new Vector3(k * 0.8f, 1.1f, 0));
            b.RotationDegrees = new Vector3(0, 0, -8f + k * 8f);
            n.AddChild(b);
        }
        return n;
    }

    private static Node3D SandCastleDecor(Vector3 p)
    {
        var n = new Node3D { Position = p };
        var sand = new Color(0.86f, 0.72f, 0.46f);
        n.AddChild(Greybox.Box(new Vector3(2.4f, 0.8f, 2.4f), sand, new Vector3(0, 0.4f, 0)));
        foreach (var (x, z) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) })
            n.AddChild(Greybox.Cylinder(0.4f, 1.4f, sand, new Vector3(x, 0.7f, z), topRadius: 0.1f));
        n.AddChild(Greybox.Cylinder(0.03f, 1f, Colors.White, new Vector3(0, 1.3f, 0)));
        n.AddChild(Greybox.Box(new Vector3(0.5f, 0.3f, 0.02f), new Color(0.9f, 0.2f, 0.2f), new Vector3(0.25f, 1.65f, 0)));
        return n;
    }

    private static Node3D BeachBall(Vector3 p)
    {
        var n = new Node3D { Position = p };
        n.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.45f, Height = 0.9f, RadialSegments = 8, Rings = 4, Material = Greybox.Mat(new Color(1f, 0.3f, 0.3f)) }, Position = new Vector3(0, 0.45f, 0) });
        n.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.46f, Height = 0.4f, RadialSegments = 8, Rings = 2, Material = Greybox.Mat(Colors.White) }, Position = new Vector3(0, 0.45f, 0) });
        return n;
    }

    private Node3D Dune(Vector3 p, float r)
    {
        var n = new Node3D { Position = p };
        n.AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = r, Height = r * 2f, RadialSegments = 10, Rings = 5, Material = Greybox.Mat(DuneColor) },
            Position = new Vector3(0, -r * 0.65f, 0),
            Scale = new Vector3(1.6f, 1f, 1f),
            RotationDegrees = new Vector3(0, _rng.RandfRange(0f, 180f), 0),
        });
        int tufts = (int)(r * 1.2f);
        for (int k = 0; k < tufts; k++)
        {
            float a = _rng.RandfRange(0f, Mathf.Tau), d = _rng.RandfRange(0f, r * 0.9f);
            float y = Mathf.Sqrt(Mathf.Max(0f, r * r - d * d)) - r * 0.65f;
            n.AddChild(Greybox.Cylinder(0.35f, 1.1f, GrassTuft, new Vector3(Mathf.Cos(a) * d * 1.4f, y + 0.4f, Mathf.Sin(a) * d), topRadius: 0.02f));
        }
        return n;
    }

    private static Node3D Palm()
    {
        var n = new Node3D();
        n.AddChild(Greybox.Cylinder(0.3f, 6f, new Color(0.55f, 0.4f, 0.25f), new Vector3(0, 3f, 0), topRadius: 0.2f));
        n.AddChild(Greybox.Cylinder(2.4f, 0.8f, new Color(0.2f, 0.6f, 0.25f), new Vector3(0, 6.2f, 0), topRadius: 0.2f));
        return n;
    }

    private static Node3D BeachChair(Color c)
    {
        var n = new Node3D();
        n.AddChild(Greybox.Box(new Vector3(1.6f, 1.6f, 1f), c, new Vector3(0, 0.8f, 0)));
        n.AddChild(Greybox.Box(new Vector3(1.6f, 0.3f, 0.9f), Colors.White, new Vector3(0, 0.4f, -0.8f)));
        return n;
    }

    private static Node3D LifeguardTower()
    {
        var n = new Node3D();
        foreach (var (x, z) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) })
            n.AddChild(Greybox.Cylinder(0.12f, 3f, Colors.White, new Vector3(x, 1.5f, z)));
        n.AddChild(Greybox.Box(new Vector3(2.6f, 1.6f, 2.6f), new Color(0.9f, 0.2f, 0.2f), new Vector3(0, 3.8f, 0)));
        return n;
    }
}
