using System;
using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Core.Race;
using ZweiAmSteuer.World;
using NVec2 = System.Numerics.Vector2;

namespace ZweiAmSteuer.Race;

/// <summary>
/// Umgebung der übrigen Rennstrecken (Sebastian 07.12.2026: Strecken in allen Biomen und die Standesamt-Allee) und die
/// Abkürzungen. Gleiches Gerüst wie am Strand (Tribüne, Wimpel, Torbögen, Kurvenschilder), dazu je Biom eigene Kulisse.
/// Wo die Biom-Modelle aus Blockbench schon da sind (camping_*, garten_*, hafen_*), werden sie genutzt, sonst Greybox.
/// </summary>
public partial class RaceTrackView
{
    private readonly List<(Node3D Node, float Speed, bool Wheel)> _spinners = new();

    private void AddBiomeDecor(RaceTrack track)
    {
        _rng = new RandomNumberGenerator { Seed = 1000 + (ulong)track.Id };
        _innerSign = track.InnerSide;
        AddGrandstand(track, beach: false);
        AddBunting(track);
        AddArches(track, 0.3f, 0.62f);
        AddCornerSigns(track);
        switch (track.Id)
        {
            case RaceTrackId.WeddingAvenue: AddTown(track); break;
            case RaceTrackId.Camping: AddCampsite(track); break;
            case RaceTrackId.Allotment: AddGardens(track); break;
            case RaceTrackId.Harbour: AddHarbour(track); break;
            case RaceTrackId.ThemePark: AddThemePark(track); break;
        }
    }

    // ---------- Abkürzungen ----------

    /// <summary>Liegt der Punkt in der Einfahrt einer Abkürzung? Dort bleibt die Bande offen.</summary>
    private static bool InShortcutMouth(RaceTrack track, NVec2 p)
    {
        foreach (var sc in track.Shortcuts)
        {
            var sp = sc.Project(p);
            if (sp.Distance < sc.HalfWidth + 0.6f && (sp.Along < 30f || sp.Along > sc.Length - 30f)) return true;
        }
        return false;
    }

    /// <summary>Fahrbahn, Banden und ein Wegweiser je Abkürzung.</summary>
    private void AddShortcuts(RaceTrack track)
    {
        foreach (var sc in track.Shortcuts)
        {
            var st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            var col = SurfaceColor(sc.Surface);
            for (int i = 0; i < sc.SampleCount - 1; i++)
            {
                var a0 = sc.Sample(i);
                var a1 = sc.Sample(i + 1);
                var d = a1 - a0;
                if (d.LengthSquared() < 1e-6f) continue;
                d = NVec2.Normalize(d);
                var r = new NVec2(-d.Y, d.X) * sc.HalfWidth;
                var c = col.Darkened(Hash(i, 3) * 0.08f + (i % 5 == 0 ? 0.05f : 0f));
                float y0 = sc.HeightAt(sc.Project(a0).Along) + 0.015f, y1 = sc.HeightAt(sc.Project(a1).Along) + 0.015f;
                foreach (var (p, y) in new[] { (a0 - r, y0), (a1 + r, y1), (a0 + r, y0), (a0 - r, y0), (a1 - r, y1), (a1 + r, y1) })
                {
                    st.SetColor(c);
                    st.SetNormal(Vector3.Up);
                    st.AddVertex(V(p, y));
                }
            }
            var mesh = st.Commit();
            mesh.SurfaceSetMaterial(0, Greybox.Mat(Colors.White, vertexColor: true));
            AddChild(new MeshInstance3D { Name = "Abkuerzung_" + sc.Key, Mesh = mesh });

            // Banden der Abkürzung, nur wo sie neben der Hauptstrecke liegt.
            var posts = new List<Transform3D>();
            for (float a = 0f; a < sc.Length; a += 2.2f)
            {
                var dir = sc.DirectionAt(a);
                float yaw = Mathf.Atan2(-dir.X, -dir.Y);
                foreach (float side in new[] { -1f, 1f })
                {
                    var p = sc.ToWorld(a, side * (sc.HalfWidth + 0.4f));
                    if (MathF.Abs(track.Project(p).Lateral) < track.HalfWidth + 1.2f) continue;
                    posts.Add(new Transform3D(new Basis(Vector3.Up, yaw), V(p, sc.HeightAt(a) + 0.3f)));
                }
            }
            if (posts.Count > 0)
            {
                var mm = new MultiMesh
                {
                    TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                    UseColors = true,
                    Mesh = new BoxMesh { Size = new Vector3(0.7f, 0.6f, 2f), Material = Greybox.Mat(Colors.White, vertexColor: true) },
                    InstanceCount = posts.Count,
                };
                for (int i = 0; i < posts.Count; i++)
                {
                    mm.SetInstanceTransform(i, posts[i]);
                    mm.SetInstanceColor(i, (i / 2) % 2 == 0 ? new Color(1f, 0.55f, 0.1f) : Colors.White);
                }
                AddChild(new MultiMeshInstance3D { Name = "Banden_" + sc.Key, Multimesh = mm });
            }

            // Wegweiser an der Einfahrt: großer Pfeil auf einem Schild, in der Gasse mit Pizza-Farben.
            var at = track.ToWorld(sc.FromS - 6f, sc.Side * (track.HalfWidth + 2.2f));
            var mdir = track.DirectionAt(sc.FromS);
            var sign = new Node3D { Position = V(at, 0f), Rotation = new Vector3(0, Mathf.Atan2(-mdir.X, -mdir.Y), 0) };
            sign.AddChild(Greybox.Cylinder(0.12f, 3.2f, Colors.Gray, new Vector3(0, 1.6f, 0)));
            sign.AddChild(Greybox.Box(new Vector3(2.6f, 1.2f, 0.15f), sc.IsAlley ? new Color(0.9f, 0.25f, 0.15f) : new Color(0.15f, 0.55f, 0.3f), new Vector3(0, 3.2f, 0)));
            var arrow = Greybox.Box(new Vector3(1.4f, 0.35f, 0.2f), Colors.White, new Vector3(sc.Side * 0.2f, 3.2f, 0));
            arrow.RotationDegrees = new Vector3(0, 0, sc.Side * -25f);
            sign.AddChild(arrow);
            AddChild(sign);

            if (sc.Key == "WAREHOUSE") AddWarehouse(sc);
            if (sc.Key == "LAVACAVE") AddCave(sc);
            if (sc.Key == "ALLEY_CARAVANS") AddAlleyCaravans(sc);
            if (sc.Key is "LAKE" or "POND") AddPond(track, sc);
            if (sc.Key == "PARK") AddPark(track, sc);
        }
    }

    // ---------- Hindernisse und Querläufer je Biom ----------

    /// <summary>Hindernis (bremst, zerfällt, kommt wieder): Sandburg, Geschenkestapel, Holzstapel, Kürbisse, Fischkisten, Popcornberg.</summary>
    private static Node3D ObstacleView(RaceTrackId id, float r)
    {
        var n = new Node3D();
        switch (id)
        {
            case RaceTrackId.WeddingAvenue:
            {
                var cols = new[] { new Color(1f, 0.75f, 0.85f), new Color(0.75f, 0.85f, 1f), Colors.White };
                for (int k = 0; k < 3; k++)
                {
                    float s = r * (1.1f - k * 0.3f);
                    n.AddChild(Greybox.Box(new Vector3(s, s * 0.7f, s), cols[k], new Vector3(k * 0.15f, 0.35f * s + k * r * 0.62f, 0)));
                    n.AddChild(Greybox.Box(new Vector3(s + 0.05f, s * 0.72f, 0.18f), new Color(0.85f, 0.15f, 0.25f), new Vector3(k * 0.15f, 0.35f * s + k * r * 0.62f, 0)));
                }
                break;
            }
            case RaceTrackId.Camping:
                for (int k = 0; k < 6; k++)
                {
                    var log = Greybox.Cylinder(0.3f, r * 1.8f, new Color(0.55f, 0.38f, 0.22f), new Vector3((k % 3 - 1) * 0.62f, 0.3f + (k / 3) * 0.55f, 0));
                    log.RotationDegrees = new Vector3(90, 0, 0);
                    n.AddChild(log);
                }
                n.AddChild(Greybox.Box(new Vector3(0.8f, 0.6f, 0.5f), new Color(0.3f, 0.6f, 0.9f), new Vector3(0.9f, 1.4f, 0.2f)));
                break;
            case RaceTrackId.Allotment:
                foreach (var (x, z, s) in new[] { (0f, 0f, 1f), (-0.9f, 0.6f, 0.7f), (0.9f, -0.5f, 0.75f) })
                {
                    n.AddChild(new MeshInstance3D
                    {
                        Mesh = new SphereMesh { Radius = r * 0.55f * s, Height = r * 0.8f * s, RadialSegments = 10, Rings = 5, Material = Greybox.Mat(new Color(0.95f, 0.5f, 0.1f)) },
                        Position = new Vector3(x, r * 0.4f * s, z),
                    });
                    n.AddChild(Greybox.Cylinder(0.08f, 0.4f, new Color(0.35f, 0.5f, 0.2f), new Vector3(x, r * 0.8f * s + 0.1f, z)));
                }
                break;
            case RaceTrackId.Harbour:
                if (Ps1Model.Load("res://assets/modelle/hafen_kiste.glb") is { } kiste)
                {
                    kiste.Scale = Vector3.One * (r / 1.2f);
                    n.AddChild(kiste);
                    break;
                }
                for (int k = 0; k < 4; k++)
                    n.AddChild(Greybox.Box(new Vector3(r * 0.95f, 0.55f, r * 0.75f), k % 2 == 0 ? new Color(0.25f, 0.45f, 0.75f) : new Color(0.85f, 0.85f, 0.9f), new Vector3((k % 2) * 0.1f, 0.3f + k * 0.56f, 0)));
                break;
            case RaceTrackId.ThemePark:
                n.AddChild(Greybox.Box(new Vector3(r * 1.1f, 1.2f, r * 1.1f), new Color(0.9f, 0.15f, 0.15f), new Vector3(0, 0.6f, 0)));
                n.AddChild(Greybox.Box(new Vector3(r * 1.12f, 1.22f, 0.3f), Colors.White, new Vector3(0, 0.6f, 0)));
                n.AddChild(new MeshInstance3D
                {
                    Mesh = new SphereMesh { Radius = r * 0.7f, Height = r * 1.1f, RadialSegments = 10, Rings = 5, Material = Greybox.Mat(new Color(1f, 0.95f, 0.75f)) },
                    Position = new Vector3(0, 1.4f, 0),
                });
                break;
            default:
                n.AddChild(Greybox.Cylinder(r, 1.2f, new Color(0.88f, 0.74f, 0.45f), new Vector3(0, 0.6f, 0)));
                n.AddChild(Greybox.Cylinder(r * 0.6f, 1.6f, new Color(0.88f, 0.74f, 0.45f), new Vector3(0, 1.8f, 0), topRadius: 0.1f));
                break;
        }
        return n;
    }

    /// <summary>Querläufer (wer ihn trifft, dreht sich): Krabbe, Tauben, Entenfamilie, Maulwurf, Gabelstapler, Maskottchen.</summary>
    private static Node3D CrosserView(RaceTrackId id)
    {
        var n = new Node3D();
        switch (id)
        {
            case RaceTrackId.WeddingAvenue:
                for (int k = 0; k < 4; k++)
                {
                    var p = new Vector3(Mathf.Cos(k * 1.7f) * 0.9f, 0.3f, Mathf.Sin(k * 1.7f) * 0.9f);
                    n.AddChild(Greybox.Box(new Vector3(0.35f, 0.4f, 0.6f), new Color(0.7f, 0.72f, 0.78f), p));
                    n.AddChild(Greybox.Box(new Vector3(0.22f, 0.22f, 0.22f), new Color(0.45f, 0.5f, 0.55f), p + new Vector3(0, 0.3f, -0.3f)));
                }
                break;
            case RaceTrackId.Camping:
                n.AddChild(Greybox.Box(new Vector3(0.7f, 0.6f, 1.1f), new Color(0.98f, 0.95f, 0.85f), new Vector3(0, 0.4f, 0)));
                n.AddChild(Greybox.Box(new Vector3(0.45f, 0.45f, 0.45f), new Color(0.2f, 0.5f, 0.25f), new Vector3(0, 0.9f, -0.5f)));
                n.AddChild(Greybox.Box(new Vector3(0.2f, 0.12f, 0.3f), new Color(1f, 0.6f, 0.1f), new Vector3(0, 0.85f, -0.85f)));
                for (int k = 0; k < 3; k++)
                    n.AddChild(Greybox.Box(new Vector3(0.35f, 0.3f, 0.45f), new Color(1f, 0.9f, 0.3f), new Vector3(0, 0.15f, 1f + k * 0.6f)));
                break;
            case RaceTrackId.Allotment:
                if (Ps1Model.Load("res://assets/modelle/gegner_maulwurf.glb") is { } mole) { n.AddChild(mole); break; }
                n.AddChild(Greybox.Box(new Vector3(1.2f, 0.8f, 1.4f), new Color(0.3f, 0.25f, 0.25f), new Vector3(0, 0.4f, 0)));
                n.AddChild(Greybox.Box(new Vector3(0.4f, 0.3f, 0.3f), new Color(1f, 0.7f, 0.75f), new Vector3(0, 0.45f, -0.8f)));
                break;
            case RaceTrackId.Harbour:
                n.AddChild(Greybox.Box(new Vector3(1.6f, 1.2f, 2.4f), new Color(1f, 0.8f, 0.1f), new Vector3(0, 0.9f, 0.3f)));
                n.AddChild(Greybox.Box(new Vector3(1.4f, 1.0f, 1.0f), new Color(0.2f, 0.2f, 0.22f), new Vector3(0, 1.9f, 0.6f)));
                n.AddChild(Greybox.Box(new Vector3(0.15f, 3.2f, 0.15f), new Color(0.3f, 0.3f, 0.3f), new Vector3(-0.5f, 1.6f, -1f)));
                n.AddChild(Greybox.Box(new Vector3(0.15f, 3.2f, 0.15f), new Color(0.3f, 0.3f, 0.3f), new Vector3(0.5f, 1.6f, -1f)));
                n.AddChild(Greybox.Box(new Vector3(1.2f, 0.1f, 1.2f), new Color(0.3f, 0.3f, 0.3f), new Vector3(0, 0.3f, -1.7f)));
                foreach (var (x, z) in new[] { (-0.8f, -0.6f), (0.8f, -0.6f), (-0.8f, 1.2f), (0.8f, 1.2f) })
                {
                    var w = Greybox.Cylinder(0.35f, 0.3f, new Color(0.12f, 0.12f, 0.12f), new Vector3(x, 0.35f, z));
                    w.RotationDegrees = new Vector3(0, 0, 90);
                    n.AddChild(w);
                }
                break;
            case RaceTrackId.ThemePark:
                n.AddChild(Greybox.Cylinder(0.8f, 2.2f, new Color(0.95f, 0.55f, 0.75f), new Vector3(0, 1.1f, 0), topRadius: 0.6f));
                n.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.75f, Height = 1.5f, RadialSegments = 10, Rings = 5, Material = Greybox.Mat(new Color(0.95f, 0.6f, 0.78f)) }, Position = new Vector3(0, 2.7f, 0) });
                n.AddChild(Greybox.Cylinder(0.3f, 0.8f, new Color(0.95f, 0.55f, 0.75f), new Vector3(-0.5f, 3.5f, 0), topRadius: 0.1f));
                n.AddChild(Greybox.Cylinder(0.3f, 0.8f, new Color(0.95f, 0.55f, 0.75f), new Vector3(0.5f, 3.5f, 0), topRadius: 0.1f));
                n.AddChild(Greybox.Box(new Vector3(0.6f, 0.3f, 0.1f), Colors.White, new Vector3(0, 2.6f, -0.72f)));
                break;
            default:
                n.AddChild(Greybox.Box(new Vector3(1.6f, 0.6f, 1.0f), new Color(0.9f, 0.3f, 0.2f), new Vector3(0, 0.5f, 0)));
                n.AddChild(Greybox.Box(new Vector3(0.5f, 0.4f, 0.5f), new Color(0.95f, 0.4f, 0.25f), new Vector3(-1.1f, 0.7f, -0.4f)));
                n.AddChild(Greybox.Box(new Vector3(0.5f, 0.4f, 0.5f), new Color(0.95f, 0.4f, 0.25f), new Vector3(1.1f, 0.7f, -0.4f)));
                break;
        }
        return n;
    }

    // ---------- Bausteine für alle Biome ----------

    /// <summary>Freier Platz neben der Strecke und abseits der Abkürzungen?</summary>
    private static bool Free(RaceTrack track, NVec2 p, float margin)
    {
        if (!FarFromTrack(track, p, margin)) return false;
        foreach (var sc in track.Shortcuts)
            if (sc.Project(p).Distance < sc.HalfWidth + margin) return false;
        return true;
    }

    /// <summary>Streut Dinge entlang der Strecke (beide Seiten) in <paramref name="min"/> bis <paramref name="max"/> Metern Abstand zur Bande.</summary>
    private void Scatter(RaceTrack track, float step, float min, float max, Func<Vector3, float, float, Node3D?> make, float onlySide = 0f)
    {
        for (float s = 10f; s < track.Length; s += step * _rng.RandfRange(0.7f, 1.3f))
        {
            float side = onlySide != 0f ? onlySide : (_rng.Randf() < 0.5f ? -1f : 1f);
            var w = track.ToWorld(s, side * (track.HalfWidth + _rng.RandfRange(min, max)));
            if (!Free(track, w, 2.5f) || MathF.Abs(track.Delta(0f, s)) < 45f) continue;
            var dir = track.DirectionAt(s);
            float yaw = Mathf.RadToDeg(Mathf.Atan2(-dir.X, -dir.Y)) + (side > 0 ? -90f : 90f);
            var n = make(V(w, 0f), yaw, side);
            if (n != null) AddChild(n);
        }
    }

    /// <summary>Streut Dinge ins Innenfeld (und mit <paramref name="outside"/> auch nach außen), mit Abstand zu Strecke und Abkürzungen.</summary>
    private void Infield(RaceTrack track, int count, float margin, Func<Vector3, float, Node3D?> make, bool outside = false)
    {
        float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
        for (int i = 0; i < track.SampleCount; i++)
        {
            var q = track.Sample(i);
            minX = MathF.Min(minX, q.X); maxX = MathF.Max(maxX, q.X); minZ = MathF.Min(minZ, q.Y); maxZ = MathF.Max(maxZ, q.Y);
        }
        float pad = outside ? 60f : 0f;
        for (int k = 0; k < count; k++)
        {
            var p = new NVec2(_rng.RandfRange(minX - pad, maxX + pad), _rng.RandfRange(minZ - pad, maxZ + pad));
            if (!Free(track, p, margin)) continue;
            bool inner = MathF.Sign(track.Project(p).Lateral) == _innerSign;
            if (inner == outside) continue;
            var n = make(V(p, 0f), _rng.RandfRange(0f, 360f));
            if (n != null) AddChild(n);
        }
    }

    private Node3D Model(string name, Vector3 pos, float yaw, Func<Node3D> fallback, float scale = 1f)
    {
        // Greybox-Ersatz in einen eigenen Knoten, damit seine Teile ihre Höhe behalten.
        Node3D n;
        if (Ps1Model.Load($"res://assets/modelle/{name}.glb") is { } m) n = m;
        else
        {
            n = new Node3D();
            n.AddChild(fallback());
        }
        n.Position = pos;
        n.RotationDegrees = new Vector3(0, yaw, 0);
        n.Scale = Vector3.One * scale;
        return n;
    }

    private static Node3D Tree(Color crown, float h = 5f)
    {
        var n = new Node3D();
        n.AddChild(Greybox.Cylinder(0.3f, h * 0.55f, new Color(0.45f, 0.32f, 0.2f), new Vector3(0, h * 0.27f, 0)));
        n.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = h * 0.35f, Height = h * 0.6f, RadialSegments = 8, Rings = 4, Material = Greybox.Mat(crown) }, Position = new Vector3(0, h * 0.7f, 0) });
        return n;
    }

    private static Node3D Fir()
    {
        var n = new Node3D();
        n.AddChild(Greybox.Cylinder(0.3f, 2f, new Color(0.4f, 0.28f, 0.18f), new Vector3(0, 1f, 0)));
        n.AddChild(Greybox.Cylinder(2.2f, 4f, new Color(0.15f, 0.4f, 0.22f), new Vector3(0, 3.5f, 0), topRadius: 0.1f));
        return n;
    }

    private static Node3D House(Color wall, Color roof, float w, float d, float h)
    {
        var n = new Node3D();
        n.AddChild(Greybox.Box(new Vector3(w, h, d), wall, new Vector3(0, h / 2f, 0)));
        var r = Greybox.Box(new Vector3(w * 0.75f, w * 0.75f, d + 0.4f), roof, new Vector3(0, h, 0));
        r.RotationDegrees = new Vector3(0, 0, 45);
        r.Scale = new Vector3(1f, 0.55f, 1f);
        n.AddChild(r);
        for (int k = 0; k < (int)(w / 2.5f); k++)
            for (int f = 0; f < (int)(h / 3.2f); f++)
                n.AddChild(Greybox.Box(new Vector3(1f, 1.2f, 0.1f), new Color(0.35f, 0.5f, 0.65f), new Vector3(-w / 2f + 1.6f + k * 2.5f, 1.8f + f * 3.2f, -d / 2f - 0.02f)));
        return n;
    }

    /// <summary>Wasserfläche um eine Abkürzung (Badesee, Gartenteich), so groß, dass sie nicht in die Strecke ragt.</summary>
    private void AddPond(RaceTrack track, TrackShortcut sc)
    {
        var mid = sc.PointAt(sc.Length / 2f);
        float r = MathF.Abs(track.Project(mid).Lateral) - track.HalfWidth - 3f;
        r = MathF.Max(r, sc.HalfWidth + 3f);
        var water = Greybox.Cylinder(r, 0.04f, new Color(0.28f, 0.58f, 0.88f), V(mid, -0.01f));
        water.Scale = new Vector3(1f, 1f, 1f);
        AddChild(water);
        AddChild(Greybox.Cylinder(r + 3f, 0.03f, new Color(0.85f, 0.75f, 0.5f), V(mid, -0.03f)));
        for (int k = 0; k < 4; k++)
        {
            float a = k * 1.7f;
            var p = mid + new NVec2(MathF.Cos(a), MathF.Sin(a)) * (r * 0.6f);
            if (sc.Project(p).Distance < sc.HalfWidth + 2f) continue;
            var boat = new Node3D { Position = V(p, 0.1f) };
            boat.AddChild(Greybox.Box(new Vector3(1.4f, 0.5f, 3f), k % 2 == 0 ? new Color(0.95f, 0.4f, 0.3f) : Colors.White, new Vector3(0, 0.25f, 0)));
            AddChild(boat);
            _bobbers.Add(boat);
        }
    }

    // ---------- Standesamt-Allee ----------

    private void AddTown(RaceTrack track)
    {
        var walls = new[] { new Color(0.98f, 0.9f, 0.8f), new Color(0.9f, 0.8f, 0.85f), new Color(0.8f, 0.88f, 0.95f), new Color(0.95f, 0.95f, 0.85f), new Color(0.85f, 0.92f, 0.8f) };
        var roofs = new[] { new Color(0.7f, 0.3f, 0.25f), new Color(0.45f, 0.45f, 0.5f), new Color(0.6f, 0.35f, 0.3f) };
        // Häuserzeilen außen, Linden innen.
        Scatter(track, 13f, 6f, 9f, (p, yaw, _) =>
        {
            var h = House(walls[_rng.RandiRange(0, walls.Length - 1)], roofs[_rng.RandiRange(0, roofs.Length - 1)], 10f, 8f, _rng.RandfRange(7f, 13f));
            h.Position = p;
            h.RotationDegrees = new Vector3(0, yaw, 0);
            return h;
        }, onlySide: -_innerSign);
        Scatter(track, 11f, 3f, 5f, (p, _, _) => { var t = Tree(new Color(0.3f, 0.58f, 0.28f), 6f); t.Position = p; return t; }, onlySide: _innerSign);
        Infield(track, 120, 8f, (p, yaw) =>
        {
            if (_rng.Randf() < 0.55f) { var t = Tree(new Color(0.28f, 0.55f + _rng.Randf() * 0.1f, 0.28f), _rng.RandfRange(5f, 8f)); t.Position = p; return t; }
            var h = House(walls[_rng.RandiRange(0, walls.Length - 1)], roofs[_rng.RandiRange(0, roofs.Length - 1)], 10f, 8f, _rng.RandfRange(7f, 12f));
            h.Position = p;
            h.RotationDegrees = new Vector3(0, Mathf.Round(yaw / 90f) * 90f, 0);
            return h;
        });
        Infield(track, 80, 20f, (p, yaw) =>
        {
            var h = House(walls[_rng.RandiRange(0, walls.Length - 1)], roofs[_rng.RandiRange(0, roofs.Length - 1)], 12f, 10f, _rng.RandfRange(9f, 18f));
            h.Position = p;
            h.RotationDegrees = new Vector3(0, Mathf.Round(yaw / 90f) * 90f, 0);
            return h;
        }, outside: true);

        // Standesamt an der Startgeraden innen: weißes Gebäude, Säulen, roter Teppich, Herzbogen.
        float s0 = 70f;
        var dir = track.DirectionAt(s0);
        float yaw0 = Mathf.Atan2(-dir.X, -dir.Y);
        var office = new Node3D { Name = "Standesamt", Position = V(track.ToWorld(s0, _innerSign * (track.HalfWidth + 16f)), 0f), Rotation = new Vector3(0, yaw0, 0) };
        office.AddChild(Greybox.Box(new Vector3(12f, 11f, 34f), new Color(0.97f, 0.96f, 0.92f), new Vector3(0, 5.5f, 0)));
        office.AddChild(Greybox.Box(new Vector3(13f, 1.2f, 35f), new Color(0.75f, 0.72f, 0.68f), new Vector3(0, 11.6f, 0)));
        office.AddChild(Greybox.Cylinder(2.5f, 4f, new Color(0.4f, 0.55f, 0.5f), new Vector3(0, 14f, 0), topRadius: 0.4f));
        for (int k = 0; k < 6; k++)
            office.AddChild(Greybox.Cylinder(0.5f, 8f, Colors.White, new Vector3(-_innerSign * 7f, 4f, -12.5f + k * 5f)));
        office.AddChild(Greybox.Box(new Vector3(9f, 0.06f, 3f), new Color(0.8f, 0.1f, 0.15f), new Vector3(-_innerSign * 10.5f, 0.04f, 0)));
        AddChild(office);
        var heart = new Node3D { Position = V(track.ToWorld(s0, _innerSign * (track.HalfWidth + 3f)), 0f), Rotation = new Vector3(0, yaw0, 0) };
        for (int k = 0; k < 9; k++)
        {
            float a = Mathf.Pi * k / 8f;
            heart.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.6f, Height = 1.2f, RadialSegments = 8, Rings = 4, Material = Greybox.Mat(k % 2 == 0 ? new Color(1f, 0.5f, 0.65f) : Colors.White) }, Position = new Vector3(0, 0.6f + Mathf.Sin(a) * 4f, Mathf.Cos(a) * 3f) });
        }
        AddChild(heart);

        // Kirche am Marktplatz (außen) und Brunnen an der Pfütze (innen).
        float sm = 0.42f * track.Length;
        var church = new Node3D { Position = V(track.ToWorld(sm, -_innerSign * (track.HalfWidth + 18f)), 0f) };
        church.AddChild(Greybox.Box(new Vector3(10f, 9f, 18f), new Color(0.9f, 0.85f, 0.75f), new Vector3(0, 4.5f, 0)));
        church.AddChild(Greybox.Box(new Vector3(5f, 22f, 5f), new Color(0.88f, 0.82f, 0.72f), new Vector3(0, 11f, -9f)));
        church.AddChild(Greybox.Cylinder(3.2f, 7f, new Color(0.35f, 0.5f, 0.45f), new Vector3(0, 25.5f, -9f), topRadius: 0.1f));
        AddChild(church);
        var fountain = new Node3D { Position = V(track.ToWorld(0.915f * track.Length, _innerSign * (track.HalfWidth + 8f)), 0f) };
        fountain.AddChild(Greybox.Cylinder(4f, 0.8f, new Color(0.75f, 0.75f, 0.78f), new Vector3(0, 0.4f, 0)));
        fountain.AddChild(Greybox.Cylinder(3.5f, 0.1f, new Color(0.35f, 0.65f, 0.95f), new Vector3(0, 0.82f, 0)));
        fountain.AddChild(Greybox.Cylinder(0.4f, 3f, new Color(0.75f, 0.75f, 0.78f), new Vector3(0, 1.5f, 0)));
        fountain.AddChild(Greybox.Cylinder(0.6f, 1.6f, new Color(0.7f, 0.88f, 1f), new Vector3(0, 3.6f, 0), topRadius: 0.05f));
        AddChild(fountain);
        AddGulls(track.PointAt(0.5f * track.Length));
    }

    /// <summary>Stadtpark um den Parkweg: Bäume, Bänke, Blumenbeete.</summary>
    private void AddPark(RaceTrack track, TrackShortcut sc)
    {
        for (float a = 6f; a < sc.Length - 6f; a += 7f)
            foreach (float side in new[] { -1f, 1f })
            {
                var p = sc.ToWorld(a, side * (sc.HalfWidth + _rng.RandfRange(3f, 9f)));
                if (!FarFromTrack(track, p, 3f)) continue;
                if (_rng.Randf() < 0.6f) { var t = Tree(new Color(0.28f, 0.6f, 0.3f), _rng.RandfRange(5f, 8f)); t.Position = V(p, 0f); AddChild(t); }
                else AddChild(Greybox.Box(new Vector3(2.4f, 0.3f, 2.4f), new Color(0.95f, 0.45f, 0.6f), V(p, 0.15f)));
            }
    }

    // ---------- Campingplatz ----------

    private void AddCampsite(RaceTrack track)
    {
        var tents = new[] { "camping_zelt_blau", "camping_zelt_gruen", "camping_zelt_orange", "camping_zelt_rot" };
        var tentCols = new[] { new Color(0.25f, 0.45f, 0.85f), new Color(0.3f, 0.65f, 0.3f), new Color(0.95f, 0.55f, 0.15f), new Color(0.85f, 0.2f, 0.2f) };
        Scatter(track, 9f, 4f, 16f, (p, yaw, _) =>
        {
            float roll = _rng.Randf();
            if (roll < 0.4f)
            {
                int k = _rng.RandiRange(0, tents.Length - 1);
                return Model(tents[k], p, yaw + _rng.RandfRange(-20f, 20f), () => Tent(tentCols[k]));
            }
            if (roll < 0.6f) return Model("camping_wohnwagen", p, yaw, Caravan);
            if (roll < 0.85f) return Model("camping_tanne", p, _rng.RandfRange(0f, 360f), Fir, _rng.RandfRange(0.9f, 1.3f));
            if (roll < 0.92f) return Model("camping_dixi", p, yaw, () => Greybox.Box(new Vector3(1.2f, 2.3f, 1.2f), new Color(0.2f, 0.55f, 0.35f), new Vector3(0, 1.15f, 0)));
            var fire = new Node3D { Position = p };
            fire.AddChild(Greybox.Cylinder(1f, 0.3f, new Color(0.4f, 0.4f, 0.42f), new Vector3(0, 0.15f, 0)));
            fire.AddChild(Greybox.Cylinder(0.6f, 1.2f, new Color(1f, 0.55f, 0.1f), new Vector3(0, 0.7f, 0), topRadius: 0.05f));
            return fire;
        });
        // Rezeption mit Schranke am Start
        var reception = Model("camping_wohnwagen", V(track.ToWorld(40f, _innerSign * (track.HalfWidth + 8f)), 0f), 0f, Caravan, 1.4f);
        AddChild(reception);
        Infield(track, 90, 6f, (p, yaw) =>
        {
            float roll = _rng.Randf();
            if (roll < 0.45f) { int k = _rng.RandiRange(0, tents.Length - 1); return Model(tents[k], p, yaw, () => Tent(tentCols[k])); }
            if (roll < 0.65f) return Model("camping_wohnwagen", p, yaw, Caravan);
            return Model("camping_tanne", p, yaw, Fir, _rng.RandfRange(1f, 1.5f));
        });
        Infield(track, 70, 15f, (p, yaw) => Model("camping_tanne", p, yaw, Fir, _rng.RandfRange(1.2f, 1.8f)), outside: true);
    }

    private static Node3D Tent(Color c)
    {
        var n = new Node3D();
        var t = Greybox.Box(new Vector3(2.4f, 2.4f, 3f), c, new Vector3(0, 0.6f, 0));
        t.RotationDegrees = new Vector3(0, 0, 45);
        t.Scale = new Vector3(1f, 0.7f, 1f);
        n.AddChild(t);
        return n;
    }

    private static Node3D Caravan()
    {
        var n = new Node3D();
        n.AddChild(Greybox.Box(new Vector3(2.4f, 2.4f, 5.5f), new Color(0.95f, 0.95f, 0.9f), new Vector3(0, 1.6f, 0)));
        n.AddChild(Greybox.Box(new Vector3(2.45f, 0.5f, 5.55f), new Color(0.3f, 0.6f, 0.85f), new Vector3(0, 1.2f, 0)));
        return n;
    }

    /// <summary>Wohnwagen dicht an dicht entlang der Gasse.</summary>
    private void AddAlleyCaravans(TrackShortcut sc)
    {
        var track = _sim.Track;
        for (float a = 14f; a < sc.Length - 14f; a += 7f)
            foreach (float side in new[] { -1f, 1f })
            {
                var p = sc.ToWorld(a, side * (sc.HalfWidth + 2.2f));
                if (!FarFromTrack(track, p, 3f)) continue;
                var dir = sc.DirectionAt(a);
                AddChild(Model("camping_wohnwagen", V(p, 0f), Mathf.RadToDeg(Mathf.Atan2(-dir.X, -dir.Y)), Caravan));
                if (_rng.Randf() < 0.4f)
                {
                    // Wäscheleine quer über die Gasse
                    var q = sc.ToWorld(a + 3f, 0f);
                    var line = Greybox.Box(new Vector3(sc.HalfWidth * 2f + 4f, 0.05f, 0.05f), Colors.White, V(q, 3.6f));
                    line.Rotation = new Vector3(0, Mathf.Atan2(-dir.X, -dir.Y), 0);
                    AddChild(line);
                }
            }
    }

    // ---------- Kleingarten ----------

    private void AddGardens(RaceTrack track)
    {
        // Hecken an beiden Rändern, dahinter Lauben, Zwerge und Obstbäume in den Parzellen.
        Scatter(track, 6f, 1.5f, 2f, (p, yaw, _) => Model("garten_hecke", p, yaw + 90f, () => Greybox.Box(new Vector3(5f, 1.8f, 1.2f), new Color(0.2f, 0.45f, 0.2f), new Vector3(0, 0.9f, 0))));
        var huts = new[] { new Color(0.55f, 0.75f, 0.55f), new Color(0.85f, 0.65f, 0.45f), new Color(0.6f, 0.7f, 0.85f), new Color(0.9f, 0.85f, 0.6f) };
        Scatter(track, 14f, 7f, 16f, (p, yaw, _) =>
        {
            float roll = _rng.Randf();
            if (roll < 0.35f) return Model(_rng.Randf() < 0.5f ? "garten_laube" : "garten_laube_klein", p, yaw, () => House(huts[_rng.RandiRange(0, huts.Length - 1)], new Color(0.4f, 0.3f, 0.25f), 4f, 3.5f, 2.6f));
            if (roll < 0.65f) return Model("garten_obstbaum", p, _rng.RandfRange(0f, 360f), () => Tree(new Color(0.35f, 0.62f, 0.25f), 5f), 0.8f);
            if (roll < 0.8f) return Model(_rng.Randf() < 0.5f ? "garten_zwergstatue" : "garten_zwergstatue_blau", p, yaw, () => Model("gegner_zwerg", Vector3.Zero, 0f, () => Greybox.Box(new Vector3(0.6f, 1.2f, 0.6f), new Color(0.9f, 0.2f, 0.2f), new Vector3(0, 0.6f, 0))));
            if (roll < 0.9f) return Model("garten_gewaechshaus", p, yaw, () => Greybox.Box(new Vector3(4f, 2.6f, 6f), new Color(0.8f, 0.92f, 0.95f), new Vector3(0, 1.3f, 0)));
            var bed = new Node3D { Position = p };
            bed.AddChild(Greybox.Box(new Vector3(3f, 0.25f, 5f), new Color(0.4f, 0.28f, 0.18f), new Vector3(0, 0.12f, 0)));
            for (int k = 0; k < 6; k++)
                bed.AddChild(Greybox.Cylinder(0.3f, 0.5f, new Color(0.35f, 0.65f, 0.3f), new Vector3((k % 2 - 0.5f) * 1.4f, 0.45f, -2f + (k / 2) * 2f), topRadius: 0.05f));
            return bed;
        });
        Infield(track, 110, 5f, (p, yaw) =>
        {
            float roll = _rng.Randf();
            if (roll < 0.3f) return Model("garten_laube", p, Mathf.Round(yaw / 90f) * 90f, () => House(huts[_rng.RandiRange(0, huts.Length - 1)], new Color(0.4f, 0.3f, 0.25f), 4f, 3.5f, 2.6f));
            if (roll < 0.6f) return Model("garten_obstbaum", p, yaw, () => Tree(new Color(0.35f, 0.62f, 0.25f), 5f), 0.8f);
            if (roll < 0.75f) return Model("garten_hecke", p, Mathf.Round(yaw / 90f) * 90f, () => Greybox.Box(new Vector3(5f, 1.8f, 1.2f), new Color(0.2f, 0.45f, 0.2f), new Vector3(0, 0.9f, 0)));
            if (roll < 0.85f) return Model("garten_vogelscheuche", p, yaw, () => Greybox.Box(new Vector3(1.6f, 2.4f, 0.3f), new Color(0.75f, 0.6f, 0.35f), new Vector3(0, 1.2f, 0)));
            var bed = new Node3D { Position = p, RotationDegrees = new Vector3(0, yaw, 0) };
            bed.AddChild(Greybox.Box(new Vector3(3f, 0.25f, 5f), new Color(0.4f, 0.28f, 0.18f), new Vector3(0, 0.12f, 0)));
            return bed;
        });
        Infield(track, 70, 12f, (p, yaw) => Model("garten_obstbaum", p, yaw, () => Tree(new Color(0.3f, 0.58f, 0.25f), 6f), 1f), outside: true);
        // Vereinsheim mit Festzelt am Start
        AddChild(Model("garten_vereinsheim", V(track.ToWorld(45f, _innerSign * (track.HalfWidth + 12f)), 0f), 0f, () => House(new Color(0.95f, 0.9f, 0.75f), new Color(0.6f, 0.3f, 0.25f), 12f, 8f, 4f)));
        AddChild(Model("garten_festzelt", V(track.ToWorld(-60f, _innerSign * (track.HalfWidth + 12f)), 0f), 0f, () => Tent(Colors.White), 1.3f));
    }

    // ---------- Hafen ----------

    private void AddHarbour(RaceTrack track)
    {
        // Hafenbecken südlich der Start-Ziel-Geraden, mit Kuttern, Kränen und Pollern an der Kaikante.
        const float quay = 16f;
        var sea = new MeshInstance3D { Name = "Hafenbecken", Mesh = new PlaneMesh { Size = new Vector2(900, 300), Material = Greybox.Mat(new Color(0.2f, 0.42f, 0.62f)) }, Position = new Vector3(60f, 0.01f, quay + 150f) };
        AddChild(sea);
        AddChild(Greybox.Box(new Vector3(900f, 0.6f, 1f), new Color(0.35f, 0.35f, 0.38f), new Vector3(60f, 0.3f, quay)));
        for (float x = -200f; x < 320f; x += 9f)
            AddChild(Model("hafen_poller", new Vector3(x, 0f, quay - 1.2f), 0f, () => Greybox.Cylinder(0.35f, 0.8f, new Color(0.2f, 0.2f, 0.22f), new Vector3(0, 0.4f, 0))));
        for (int k = 0; k < 6; k++)
        {
            var boat = Model(k % 2 == 0 ? "hafen_kutter" : "hafen_boot", new Vector3(-150f + k * 70f + _rng.RandfRange(-10f, 10f), 0f, quay + 14f + _rng.RandfRange(0f, 30f)), _rng.RandfRange(-20f, 20f) + 90f, Boat);
            AddChild(boat);
            _bobbers.Add(boat);
        }
        foreach (float x in new[] { -60f, 90f, 220f })
            AddChild(Model("hafen_kran", new Vector3(x, 0f, quay + 3f), 0f, Crane));
        AddChild(Model("hafen_leuchtturm", new Vector3(330f, 0f, quay + 60f), 0f, () => Greybox.Cylinder(3f, 22f, new Color(0.9f, 0.2f, 0.2f), new Vector3(0, 11f, 0), topRadius: 2f)));

        // Containerstapel im Innenfeld und am Rand.
        var cols = new[] { "rot", "blau", "gruen", "orange" };
        var cc = new[] { new Color(0.8f, 0.2f, 0.15f), new Color(0.15f, 0.35f, 0.7f), new Color(0.2f, 0.55f, 0.3f), new Color(0.95f, 0.5f, 0.1f) };
        Scatter(track, 16f, 6f, 20f, (p, yaw, _) =>
        {
            if (p.Z > quay - 6f) return null;
            var stack = new Node3D { Position = p, RotationDegrees = new Vector3(0, yaw + 90f, 0) };
            int h = _rng.RandiRange(1, 3);
            for (int k = 0; k < h; k++)
            {
                int c = _rng.RandiRange(0, 3);
                stack.AddChild(Model("hafen_container_" + cols[c], new Vector3(0, k * 2.8f, 0), 0f, () => Greybox.Box(new Vector3(12.4f, 2.6f, 2.8f), cc[c], new Vector3(0, 1.3f, 0))));
            }
            return stack;
        });
        Infield(track, 70, 8f, (p, yaw) =>
        {
            if (_rng.Randf() < 0.25f) return Model("hafen_lagerhalle", p, Mathf.Round(yaw / 90f) * 90f, () => House(new Color(0.62f, 0.55f, 0.5f), new Color(0.35f, 0.35f, 0.4f), 18f, 12f, 8f));
            var stack = new Node3D { Position = p, RotationDegrees = new Vector3(0, Mathf.Round(yaw / 90f) * 90f, 0) };
            int h = _rng.RandiRange(1, 3);
            for (int k = 0; k < h; k++)
            {
                int c = _rng.RandiRange(0, 3);
                stack.AddChild(Model("hafen_container_" + cols[c], new Vector3(0, k * 2.8f, 0), 0f, () => Greybox.Box(new Vector3(12.4f, 2.6f, 2.8f), cc[c], new Vector3(0, 1.3f, 0))));
            }
            return stack;
        });
        AddChild(Model("hafen_hafenmeisterei", V(track.ToWorld(50f, _innerSign * (track.HalfWidth + 10f)), 0f), 0f, () => House(new Color(0.95f, 0.95f, 0.95f), new Color(0.2f, 0.35f, 0.6f), 8f, 8f, 6f)));
        AddChild(Model("hafen_fischstand", V(track.ToWorld(-40f, _innerSign * (track.HalfWidth + 8f)), 0f), 0f, () => Greybox.Box(new Vector3(4f, 2.5f, 3f), new Color(0.3f, 0.6f, 0.85f), new Vector3(0, 1.25f, 0))));
        AddGulls(track.PointAt(0f) + new NVec2(60f, 0f));
    }

    private static Node3D Boat()
    {
        var n = new Node3D();
        n.AddChild(Greybox.Box(new Vector3(3.4f, 1.4f, 9f), new Color(0.15f, 0.3f, 0.55f), new Vector3(0, 0.5f, 0)));
        n.AddChild(Greybox.Box(new Vector3(2.4f, 2f, 3f), Colors.White, new Vector3(0, 2f, 1.5f)));
        n.AddChild(Greybox.Cylinder(0.1f, 6f, Colors.White, new Vector3(0, 4f, -1.5f)));
        return n;
    }

    private static Node3D Crane()
    {
        var n = new Node3D();
        foreach (float x in new[] { -6f, 6f })
            n.AddChild(Greybox.Box(new Vector3(1f, 18f, 1f), new Color(0.95f, 0.65f, 0.1f), new Vector3(x, 9f, 0)));
        n.AddChild(Greybox.Box(new Vector3(14f, 1.5f, 1.5f), new Color(0.95f, 0.65f, 0.1f), new Vector3(0, 18f, 0)));
        n.AddChild(Greybox.Box(new Vector3(1.5f, 1.5f, 30f), new Color(0.95f, 0.65f, 0.1f), new Vector3(0, 19.5f, 8f)));
        return n;
    }

    /// <summary>Lagerhalle über der Abkürzung: Wände an beiden Seiten und Dachträger (ohne geschlossenes Dach, damit die Kamera hineinsieht).</summary>
    private void AddWarehouse(TrackShortcut sc)
    {
        var track = _sim.Track;
        for (float a = 18f; a < sc.Length - 18f; a += 4f)
        {
            var dir = sc.DirectionAt(a);
            float yaw = Mathf.Atan2(-dir.X, -dir.Y);
            foreach (float side in new[] { -1f, 1f })
            {
                var p = sc.ToWorld(a, side * (sc.HalfWidth + 1.2f));
                if (!FarFromTrack(track, p, 1f)) continue;
                var wall = Greybox.Box(new Vector3(0.4f, 7f, 4.1f), new Color(0.62f, 0.55f, 0.5f), V(p, 3.5f));
                wall.Rotation = new Vector3(0, yaw, 0);
                AddChild(wall);
            }
            if ((int)(a / 4f) % 3 != 0) continue;
            var beam = Greybox.Box(new Vector3(sc.HalfWidth * 2f + 3f, 0.6f, 0.6f), new Color(0.35f, 0.35f, 0.4f), V(sc.PointAt(a), 9f));
            beam.Rotation = new Vector3(0, yaw, 0);
            AddChild(beam);
        }
    }

    // ---------- Freizeitpark ----------

    private void AddThemePark(RaceTrack track)
    {
        // Die Strecke ist eine Acht (10.12.2026): Der Tunnel führt mitten durch den Vulkan, das Riesenrad steht in der
        // östlichen Schleife, das Karussell südlich der westlichen. Achterbahn-Stützen am Rand.
        var tunnel = track.Structures[0].Kind == TrackStructureKind.Tunnel ? track.Structures[0] : track.Structures[^1];
        float tm = (tunnel.From + tunnel.To) / 2f * track.Length;
        // Die Lavahöhle liegt rechts der Strecke (im Innern der Schleife), der Vulkankegel links daneben.
        var volcanoAt = track.PointAt(tm) - track.RightAt(tm) * (track.HalfWidth + 40f);
        var volcano = new Node3D { Name = "Vulkan", Position = V(volcanoAt, 0f) };
        volcano.AddChild(Greybox.Cylinder(34f, 36f, new Color(0.38f, 0.28f, 0.24f), new Vector3(0, 18f, 0), topRadius: 8f));
        volcano.AddChild(Greybox.Cylinder(7.5f, 1f, new Color(1f, 0.4f, 0.05f), new Vector3(0, 36.2f, 0)));
        for (int k = 0; k < 5; k++)
        {
            float a = k * Mathf.Tau / 5f;
            var flow = Greybox.Box(new Vector3(2.5f, 0.3f, 30f), new Color(1f, 0.35f, 0.05f), new Vector3(Mathf.Cos(a) * 18f, 18f, Mathf.Sin(a) * 18f));
            flow.Rotation = new Vector3(-0.85f, -a + Mathf.Pi / 2f, 0);
            volcano.AddChild(flow);
        }
        AddChild(volcano);

        var center = new NVec2(135f, -85f);
        var wheel = new Node3D { Name = "Riesenrad", Position = new Vector3(center.X, 22f, center.Y) };
        var rim = new Node3D();
        for (int k = 0; k < 12; k++)
        {
            float a = k * Mathf.Tau / 12f;
            var spoke = Greybox.Box(new Vector3(0.3f, 18f, 0.3f), Colors.White, new Vector3(Mathf.Cos(a) * 9f, Mathf.Sin(a) * 9f, 0));
            spoke.Rotation = new Vector3(0, 0, a + Mathf.Pi / 2f);
            rim.AddChild(spoke);
            rim.AddChild(Greybox.Box(new Vector3(2f, 2f, 2f), _theme.Curbs[k % _theme.Curbs.Length], new Vector3(Mathf.Cos(a) * 18f, Mathf.Sin(a) * 18f, 0)));
        }
        wheel.AddChild(rim);
        foreach (float z in new[] { -2f, 2f })
        {
            var leg = Greybox.Box(new Vector3(0.8f, 24f, 0.8f), new Color(0.85f, 0.85f, 0.9f), new Vector3(0, -11f, z));
            wheel.AddChild(leg);
        }
        AddChild(wheel);
        _spinners.Add((rim, 0.15f, true));

        var carousel = new Node3D { Name = "Karussell", Position = new Vector3(-115f, 0f, 25f) };
        carousel.AddChild(Greybox.Cylinder(7f, 0.6f, new Color(0.95f, 0.85f, 0.4f), new Vector3(0, 0.3f, 0)));
        carousel.AddChild(Greybox.Cylinder(7.5f, 2f, new Color(0.95f, 0.3f, 0.5f), new Vector3(0, 6f, 0), topRadius: 0.5f));
        var horses = new Node3D();
        for (int k = 0; k < 8; k++)
        {
            float a = k * Mathf.Tau / 8f;
            horses.AddChild(Greybox.Box(new Vector3(0.6f, 1.2f, 1.6f), k % 2 == 0 ? Colors.White : new Color(0.6f, 0.4f, 0.3f), new Vector3(Mathf.Cos(a) * 5f, 1.8f, Mathf.Sin(a) * 5f)));
            horses.AddChild(Greybox.Cylinder(0.08f, 5f, new Color(0.95f, 0.85f, 0.4f), new Vector3(Mathf.Cos(a) * 5f, 3f, Mathf.Sin(a) * 5f)));
        }
        carousel.AddChild(horses);
        AddChild(carousel);
        _spinners.Add((horses, 0.8f, false));

        Scatter(track, 10f, 5f, 18f, (p, yaw, _) =>
        {
            float roll = _rng.Randf();
            if (roll < 0.35f)
            {
                // Achterbahn-Stütze mit Schiene
                float h = _rng.RandfRange(6f, 14f);
                var n = new Node3D { Position = p, RotationDegrees = new Vector3(0, yaw, 0) };
                n.AddChild(Greybox.Box(new Vector3(0.6f, h, 0.6f), new Color(0.85f, 0.85f, 0.9f), new Vector3(0, h / 2f, 0)));
                n.AddChild(Greybox.Box(new Vector3(2.4f, 0.4f, 8f), new Color(0.9f, 0.2f, 0.3f), new Vector3(0, h, 0)));
                return n;
            }
            if (roll < 0.6f)
            {
                var stall = new Node3D { Position = p, RotationDegrees = new Vector3(0, yaw, 0) };
                stall.AddChild(Greybox.Box(new Vector3(4f, 2.6f, 3f), Colors.White, new Vector3(0, 1.3f, 0)));
                stall.AddChild(Greybox.Box(new Vector3(4.4f, 0.5f, 3.6f), _theme.Curbs[_rng.RandiRange(0, _theme.Curbs.Length - 1)], new Vector3(0, 2.9f, 0)));
                return stall;
            }
            if (roll < 0.8f)
            {
                var balloons = new Node3D { Position = p };
                for (int k = 0; k < 4; k++)
                    balloons.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.5f, Height = 1.1f, RadialSegments = 8, Rings = 4, Material = Greybox.Mat(_theme.Curbs[k % _theme.Curbs.Length]) }, Position = new Vector3((k - 1.5f) * 0.6f, 4f + (k % 2) * 0.5f, 0) });
                balloons.AddChild(Greybox.Cylinder(0.03f, 4f, Colors.White, new Vector3(0, 2f, 0)));
                return balloons;
            }
            var t = Tree(new Color(0.3f, 0.6f, 0.35f), 5f);
            t.Position = p;
            return t;
        });

        Infield(track, 90, 6f, (p, yaw) =>
        {
            float roll = _rng.Randf();
            if (roll < 0.4f) { var t = Tree(new Color(0.3f, 0.6f, 0.35f), _rng.RandfRange(4f, 6f)); t.Position = p; return t; }
            var stall = new Node3D { Position = p, RotationDegrees = new Vector3(0, yaw, 0) };
            stall.AddChild(Greybox.Box(new Vector3(4f, 2.6f, 3f), Colors.White, new Vector3(0, 1.3f, 0)));
            stall.AddChild(Greybox.Box(new Vector3(4.4f, 0.5f, 3.6f), _theme.Curbs[_rng.RandiRange(0, _theme.Curbs.Length - 1)], new Vector3(0, 2.9f, 0)));
            return stall;
        });
        // Wildwasserbahn an der Gischt: Kanal mit Baumstamm-Booten.
        float sw = 0.105f * track.Length;
        var wdir = track.DirectionAt(sw);
        var channel = Greybox.Box(new Vector3(5f, 1.2f, 60f), new Color(0.3f, 0.6f, 0.9f), V(track.ToWorld(sw, -_innerSign * (track.HalfWidth + 9f)), 0.6f));
        channel.Rotation = new Vector3(0, Mathf.Atan2(-wdir.X, -wdir.Y), 0);
        AddChild(channel);
    }

    /// <summary>Lavahöhle: Felsbögen an Ein- und Ausfahrt, dunkle Felsen entlang der Abkürzung.</summary>
    private void AddCave(TrackShortcut sc)
    {
        var track = _sim.Track;
        var rock = new Color(0.3f, 0.24f, 0.22f);
        foreach (float a in new[] { 20f, sc.Length * 0.5f, sc.Length - 20f })
        {
            var dir = sc.DirectionAt(a);
            float yaw = Mathf.Atan2(-dir.X, -dir.Y);
            foreach (float side in new[] { -1f, 1f })
            {
                var pillar = Greybox.Box(new Vector3(3f, 8f, 3f), rock, V(sc.ToWorld(a, side * (sc.HalfWidth + 1.8f)), 4f));
                pillar.Rotation = new Vector3(0, yaw, 0);
                AddChild(pillar);
            }
            var top = Greybox.Box(new Vector3(sc.HalfWidth * 2f + 7f, 2.5f, 4f), rock, V(sc.PointAt(a), 9f));
            top.Rotation = new Vector3(0, yaw, 0);
            AddChild(top);
        }
        for (float a = 10f; a < sc.Length - 10f; a += 6f)
            foreach (float side in new[] { -1f, 1f })
            {
                var p = sc.ToWorld(a, side * (sc.HalfWidth + _rng.RandfRange(2f, 5f)));
                if (!FarFromTrack(track, p, 2f)) continue;
                AddChild(Greybox.Cylinder(_rng.RandfRange(1.2f, 2.5f), _rng.RandfRange(2f, 6f), rock, V(p, 1.5f), topRadius: 0.4f));
            }
    }

    private void SyncSpinners(float time)
    {
        foreach (var (node, speed, wheel) in _spinners)
            node.Rotation = wheel ? new Vector3(0, 0, time * speed) : new Vector3(0, time * speed, 0);
    }
}
