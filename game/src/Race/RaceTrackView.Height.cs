using System;
using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Core.Race;
using ZweiAmSteuer.World;
using NVec2 = System.Numerics.Vector2;

namespace ZweiAmSteuer.Race;

/// <summary>
/// Höhe im Bild (Umsetzungsplan 5.16): Böschungen unter Hügeln, Brücken mit Pfeilern und Geländer, Tunnel mit Wänden,
/// Decke und Portal, Schanzen als Keile. Dazu die lustigen Streckendinge (Gummidinge, Geysire, Schwenkarme, Klappbrücke),
/// je Biom anders angezogen. Deko neben der Strecke wird auf die Böschung gehoben.
/// </summary>
public partial class RaceTrackView
{
    /// <summary>Böschung: so viele Meter breit je Meter Höhe.</summary>
    private const float SlopeRun = 1.6f;
    private const float TunnelHeight = 5.2f;

    private readonly List<(TrackObject Obj, Node3D View, Node3D? Part, Node3D? Part2)> _fun = new();

    /// <summary>Höhe der Fahrbahn bei <paramref name="s"/>.</summary>
    private float RoadY(float s) => _sim.Track.HeightAt(s);

    /// <summary>
    /// Boden neben der Strecke an einem Weltpunkt: auf der Böschung so hoch wie sie, sonst 0. Unter Brücken und an Tunneln 0.
    /// </summary>
    private static float GroundY(RaceTrack track, NVec2 p)
    {
        if (!track.HasHeight) return 0f;
        var pr = track.Project(p);
        if (track.IsBridge(pr.S) || track.IsTunnel(pr.S)) return 0f;
        float h = track.HeightAt(pr.S);
        float off = MathF.Abs(pr.Lateral) - track.HalfWidth - 0.8f;
        return off <= 0f ? h : MathF.Max(0f, h - off / SlopeRun);
    }

    /// <summary>Hebt alles ab Kind <paramref name="from"/> (Deko) auf die Böschung, damit nichts im Hang steckt.</summary>
    private void LiftDecor(int from)
    {
        var track = _sim.Track;
        if (!track.HasHeight) return;
        int n = GetChildCount();
        for (int i = from; i < n; i++)
        {
            // Netze in Weltkoordinaten (Abkürzungen, Banden) stehen im Ursprung und haben ihre Höhe schon.
            if (GetChild(i) is not Node3D d || d.Position == Vector3.Zero) continue;
            float y = GroundY(track, new NVec2(d.Position.X, d.Position.Z));
            if (y > 0.01f) d.Position += new Vector3(0, y, 0);
        }
    }

    /// <summary>Böschungen links und rechts unter allen Stellen, die höher als der Boden liegen (nicht unter Brücken).</summary>
    private MeshInstance3D? Embankments(RaceTrack track)
    {
        if (!track.HasHeight) return null;
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        int n = track.SampleCount;
        float step = track.Length / n;
        int quads = 0;
        for (int i = 0; i < n; i++)
        {
            float s0 = i * step, s1 = (i + 1) * step;
            float h0 = track.HeightAt(s0), h1 = track.HeightAt(s1);
            if (MathF.Max(h0, h1) < 0.05f || track.IsBridge((s0 + s1) / 2f)) continue;
            float shade = 0.93f - Hash(i, 7) * 0.03f;
            var col = new Color(shade, shade, shade);
            foreach (float side in new[] { -1f, 1f })
            {
                float e = track.HalfWidth + 0.8f;
                var a = new Vector3(0, h0, 0) + V(track.ToWorld(s0, side * e), 0f);
                var b = new Vector3(0, h1, 0) + V(track.ToWorld(s1, side * e), 0f);
                var c = V(track.ToWorld(s1, side * (e + h1 * SlopeRun)), -0.04f);
                var d = V(track.ToWorld(s0, side * (e + h0 * SlopeRun)), -0.04f);
                var nrm = (c - b).Cross(a - b).Normalized();
                if (nrm.Y < 0f) nrm = -nrm;
                foreach (var p in new[] { a, b, c, a, c, d })
                {
                    st.SetColor(col);
                    st.SetNormal(nrm);
                    st.AddVertex(p);
                }
                // Rückseite, damit die Böschung von beiden Seiten zu sehen ist.
                foreach (var p in new[] { a, c, b, a, d, c })
                {
                    st.SetColor(col);
                    st.SetNormal(nrm);
                    st.AddVertex(p);
                }
                quads++;
            }
        }
        if (quads == 0) return null;
        var mesh = st.Commit();
        mesh.SurfaceSetMaterial(0, GroundMat());
        return new MeshInstance3D { Name = "Boeschungen", Mesh = mesh };
    }

    /// <summary>Brücken (Pfeiler, Fahrbahnplatte, Geländer, Bach darunter) und Tunnel (Wände, Decke, Portale).</summary>
    private void AddStructures(RaceTrack track)
    {
        foreach (var st in track.Structures)
        {
            if (st.Kind == TrackStructureKind.Bridge) AddBridge(track, st);
            else AddTunnel(track, st);
        }
    }

    private void AddBridge(RaceTrack track, TrackStructure b)
    {
        float s0 = b.From * track.Length, s1 = b.To * track.Length;
        var root = new Node3D { Name = "Bruecke" };
        var stone = track.Id switch
        {
            RaceTrackId.Camping => new Color(0.55f, 0.4f, 0.25f),   // Holzbrücke
            RaceTrackId.ThemePark => new Color(0.85f, 0.85f, 0.9f), // Achterbahn-Stahl
            _ => new Color(0.75f, 0.7f, 0.62f),                      // Sandstein
        };
        var rail = track.Id == RaceTrackId.ThemePark ? new Color(0.95f, 0.25f, 0.55f) : stone.Lightened(0.2f);
        bool overRoad = false;
        for (float s = s0; s <= s1; s += 2f)
        {
            float h = track.HeightAt(s);
            var dir = track.DirectionAt(s);
            float yaw = Mathf.Atan2(-dir.X, -dir.Y);
            // Fahrbahnplatte unter dem Belag
            var deck = Greybox.Box(new Vector3(track.HalfWidth * 2f + 1.6f, 1.0f, 2.3f), stone.Darkened(0.15f), V(track.PointAt(s), h - 0.75f));
            deck.Rotation = new Vector3(Mathf.Atan(track.SlopeAt(s)), yaw, 0);
            root.AddChild(deck);
            // Geländer
            foreach (float side in new[] { -1f, 1f })
            {
                var r = Greybox.Box(new Vector3(0.25f, 0.25f, 2.3f), rail, V(track.ToWorld(s, side * (track.HalfWidth + 0.6f)), h + 1.1f));
                r.Rotation = new Vector3(Mathf.Atan(track.SlopeAt(s)), yaw, 0);
                root.AddChild(r);
            }
            if ((int)((s - s0) / 2f) % 5 != 0) continue;
            foreach (float side in new[] { -1f, 1f })
            {
                var p = track.ToWorld(s, side * (track.HalfWidth + 0.6f));
                root.AddChild(Greybox.Box(new Vector3(0.2f, 1.1f, 0.2f), rail, V(p, h + 0.55f)));
                // Pfeiler nur, wo darunter keine Fahrbahn liegt (Brücke über die eigene Strecke).
                var under = track.Project(p);
                if (track.HeightAt(under.S) < h - 3f && MathF.Abs(under.Lateral) < track.HalfWidth + 1.5f) { overRoad = true; continue; }
                var lower = track.Project(p, track.HintAt(track.Wrap(s + track.Length / 2f)));
                if (track.HeightAt(lower.S) < h - 3f && MathF.Abs(lower.Lateral) < track.HalfWidth + 1.5f) { overRoad = true; continue; }
                if (h > 1f) root.AddChild(Greybox.Box(new Vector3(1.2f, h - 0.9f, 1.2f), stone, V(track.ToWorld(s, side * (track.HalfWidth - 1f)), (h - 0.9f) / 2f)));
            }
        }
        if (!overRoad)
        {
            // Bach oder Fluss quer unter der Brücke.
            float sm = (s0 + s1) / 2f;
            var dir = track.DirectionAt(sm);
            var water = Greybox.Box(new Vector3(track.HalfWidth * 2f + 50f, 0.1f, (s1 - s0) * 0.55f), new Color(0.3f, 0.6f, 0.92f), V(track.PointAt(sm), 0.03f));
            water.Rotation = new Vector3(0, Mathf.Atan2(-dir.X, -dir.Y), 0);
            root.AddChild(water);
        }
        AddChild(root);
    }

    private void AddTunnel(RaceTrack track, TrackStructure t)
    {
        float s0 = t.From * track.Length, s1 = t.To * track.Length;
        var root = new Node3D { Name = "Tunnel" };
        Color Wall(int k) => track.Id switch
        {
            RaceTrackId.Harbour => _theme.Curbs[(k / 3) % _theme.Curbs.Length].Darkened(0.15f), // Container
            RaceTrackId.WeddingAvenue => new Color(0.82f, 0.74f, 0.6f),                           // Stadttor
            _ => new Color(0.3f, 0.23f, 0.2f),                                                     // Fels
        };
        int k = 0;
        for (float s = s0; s <= s1; s += 3f, k++)
        {
            float h = track.HeightAt(s);
            var dir = track.DirectionAt(s);
            float yaw = Mathf.Atan2(-dir.X, -dir.Y);
            foreach (float side in new[] { -1f, 1f })
            {
                var w = Greybox.Box(new Vector3(1.6f, TunnelHeight, 3.2f), Wall(k), V(track.ToWorld(s, side * (track.HalfWidth + 1.4f)), h + TunnelHeight / 2f));
                w.Rotation = new Vector3(0, yaw, 0);
                root.AddChild(w);
            }
            var roof = Greybox.Box(new Vector3(track.HalfWidth * 2f + 4.4f, 1.2f, 3.2f), Wall(k + 1).Darkened(0.1f), V(track.PointAt(s), h + TunnelHeight + 0.6f));
            roof.Rotation = new Vector3(0, yaw, 0);
            root.AddChild(roof);
            // Lampen an der Decke, damit man im Tunnel Tempo sieht.
            if (k % 3 == 0)
            {
                var lamp = Greybox.Box(new Vector3(track.HalfWidth * 1.2f, 0.15f, 0.6f), new Color(1f, 0.9f, 0.55f), V(track.PointAt(s), h + TunnelHeight - 0.1f));
                lamp.Mesh.SurfaceSetMaterial(0, Greybox.Mat(LightEffects.Bright(new Color(1f, 0.92f, 0.66f), 1.5f), unshaded: true));
                lamp.Rotation = new Vector3(0, yaw, 0);
                root.AddChild(lamp);
                // Echtes Licht dazu: Unter der Decke kommt sonst nur das Umgebungslicht an, Wagen und Hindernisse waren kaum zu sehen.
                root.AddChild(new OmniLight3D
                {
                    Position = V(track.PointAt(s), h + TunnelHeight - 1.2f), OmniRange = 13f, OmniAttenuation = 0.8f,
                    LightEnergy = 1.3f, LightColor = new Color(1f, 0.88f, 0.68f), ShadowEnabled = false,
                });
            }
        }
        // Portale an beiden Enden
        var portal = track.Id switch
        {
            RaceTrackId.WeddingAvenue => new Color(0.92f, 0.86f, 0.75f),
            RaceTrackId.Harbour => new Color(0.95f, 0.75f, 0.1f),
            _ => new Color(0.42f, 0.32f, 0.26f),
        };
        foreach (float s in new[] { s0, s1 })
        {
            float h = track.HeightAt(s);
            var dir = track.DirectionAt(s);
            float yaw = Mathf.Atan2(-dir.X, -dir.Y);
            var top = Greybox.Box(new Vector3(track.HalfWidth * 2f + 7f, 3f, 2f), portal, V(track.PointAt(s), h + TunnelHeight + 1.5f));
            top.Rotation = new Vector3(0, yaw, 0);
            root.AddChild(top);
            foreach (float side in new[] { -1f, 1f })
            {
                var col = Greybox.Box(new Vector3(2.6f, TunnelHeight + 3f, 2.4f), portal, V(track.ToWorld(s, side * (track.HalfWidth + 2f)), h + (TunnelHeight + 3f) / 2f));
                col.Rotation = new Vector3(0, yaw, 0);
                root.AddChild(col);
                if (track.Id == RaceTrackId.WeddingAvenue)
                {
                    // Stadttor: Türmchen mit spitzem Dach
                    var tower = V(track.ToWorld(s, side * (track.HalfWidth + 4f)), h);
                    root.AddChild(Greybox.Cylinder(2.4f, 12f, portal, tower + new Vector3(0, 6f, 0)));
                    root.AddChild(Greybox.Cylinder(2.8f, 4f, new Color(0.7f, 0.25f, 0.2f), tower + new Vector3(0, 14f, 0), topRadius: 0.1f));
                }
            }
        }
        if (track.Id == RaceTrackId.ThemePark)
        {
            // Felsbuckel über der Röhre: Flanke des Vulkans (der Kegel selbst steht daneben, damit die Kamera im Tunnel frei bleibt).
            for (float s = s0 + 4f; s < s1 - 4f; s += 7f)
            {
                float h = track.HeightAt(s) + TunnelHeight + 1.2f;
                float bump = 3f + 5f * Mathf.Sin((s - s0) / (s1 - s0) * Mathf.Pi);
                var dir = track.DirectionAt(s);
                var rock = Greybox.Box(new Vector3(track.HalfWidth * 2f + 12f, bump, 9f), new Color(0.38f, 0.28f, 0.24f).Darkened(Hash((int)s, 5) * 0.15f), V(track.PointAt(s), h + bump / 2f));
                rock.Rotation = new Vector3(0, Mathf.Atan2(-dir.X, -dir.Y) + (Hash((int)s, 9) - 0.5f) * 0.3f, 0);
                root.AddChild(rock);
            }
        }
        if (track.Id == RaceTrackId.Harbour)
        {
            // Containerstapel obendrauf
            for (float s = s0 + 6f; s < s1; s += 12f)
            {
                var dir = track.DirectionAt(s);
                var stack = Greybox.Box(new Vector3(track.HalfWidth * 2f + 3f, 2.6f, 6f), _theme.Curbs[(int)(s / 12f) % _theme.Curbs.Length], V(track.PointAt(s), track.HeightAt(s) + TunnelHeight + 2.5f));
                stack.Rotation = new Vector3(0, Mathf.Atan2(-dir.X, -dir.Y), 0);
                root.AddChild(stack);
            }
        }
        AddChild(root);
    }

    // ---------- Schanzen und lustige Streckendinge ----------

    /// <summary>Schanze als Keil (gleiche Form wie <see cref="RaceTrack.RampAt"/>), je Biom eingefärbt.</summary>
    private Node3D RampView(RaceTrack track, TrackObject o)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        var top = track.Id switch
        {
            RaceTrackId.Promenade => new Color(0.95f, 0.45f, 0.2f),  // Surfbrett
            RaceTrackId.Camping => new Color(0.62f, 0.45f, 0.28f),   // Bretter auf Bierbänken
            RaceTrackId.Allotment => new Color(0.35f, 0.55f, 0.3f),  // Schubkarre (grün)
            RaceTrackId.Harbour => new Color(0.95f, 0.75f, 0.1f),    // Laderampe
            RaceTrackId.ThemePark => new Color(0.95f, 0.25f, 0.55f), // Schanze
            _ => new Color(0.85f, 0.12f, 0.2f),                      // roter Teppich
        };
        var side = top.Darkened(0.35f);
        float s0 = o.S, s1 = o.S + RaceTrack.RampLength;
        float l0 = o.Lateral - o.Radius, l1 = o.Lateral + o.Radius;
        Vector3 P(float s, float l, float up) => V(track.ToWorld(s, l), track.HeightAt(s) + up + 0.03f);
        var a = P(s0, l0, 0f); var b = P(s0, l1, 0f);
        var c = P(s1, l1, RaceTrack.RampRise); var d = P(s1, l0, RaceTrack.RampRise);
        var c0 = P(s1, l1, 0f); var d0 = P(s1, l0, 0f);
        void Tri(Color col, params Vector3[] v)
        {
            var nrm = (v[1] - v[0]).Cross(v[2] - v[0]).Normalized();
            if (nrm.Y < -0.01f) nrm = -nrm;
            // Beide Drehrichtungen: Das Greybox-Material blendet Rückseiten aus.
            foreach (var p in new[] { v[0], v[1], v[2], v[0], v[2], v[1] }) { st.SetColor(col); st.SetNormal(nrm); st.AddVertex(p); }
        }
        Tri(top, a, c, b); Tri(top, a, d, c);         // Fläche
        Tri(side, c0, c, d); Tri(side, c0, d, d0);    // Kante
        Tri(side, b, c, c0); Tri(side, a, d0, d);     // Seiten
        var mesh = st.Commit();
        mesh.SurfaceSetMaterial(0, Greybox.Mat(Colors.White, vertexColor: true));
        var n = new Node3D();
        n.AddChild(new MeshInstance3D { Mesh = mesh });
        // Pfeile auf der Schanze
        var dir = track.DirectionAt(o.S);
        for (int k = 0; k < 2; k++)
        {
            float at = RaceTrack.RampLength * (0.35f + 0.35f * k);
            var arrow = Chevron(o.Radius * 1.1f, 0.7f, Colors.White, P(o.S + at, o.Lateral, RaceTrack.RampRise * at / RaceTrack.RampLength + 0.05f));
            arrow.Rotation = new Vector3(Mathf.Atan(RaceTrack.RampRise / RaceTrack.RampLength), Mathf.Atan2(-dir.X, -dir.Y), 0);
            n.AddChild(arrow);
        }
        return n;
    }

    private Node3D FunView(RaceTrack track, TrackObject o)
    {
        var n = new Node3D { Position = V(o.Position, o.Height) };
        Node3D? part = null, part2 = null;
        switch (o.Kind)
        {
            case TrackFeatureKind.Ramp:
                n.Position = Vector3.Zero;
                n.AddChild(RampView(track, o));
                break;
            case TrackFeatureKind.Bumper:
                part = BumperView(track.Id, o.Radius);
                n.AddChild(part);
                break;
            case TrackFeatureKind.Geyser:
            {
                var (rim, spout) = GeyserColors(track.Id);
                n.AddChild(Greybox.Cylinder(o.Radius, 0.5f, rim, new Vector3(0, 0.25f, 0), topRadius: o.Radius * 0.8f));
                n.AddChild(Greybox.Cylinder(o.Radius * 0.6f, 0.1f, spout, new Vector3(0, 0.52f, 0)));
                // Säule: wird beim Ausbruch hochgezogen
                part = new Node3D { Position = new Vector3(0, 0.5f, 0) };
                part.AddChild(Greybox.Cylinder(o.Radius * 0.55f, 1f, spout, new Vector3(0, 0.5f, 0), topRadius: o.Radius * 0.9f));
                part.Visible = false;
                n.AddChild(part);
                // Blubbern als Vorwarnung
                part2 = new Node3D { Position = new Vector3(0, 0.6f, 0) };
                for (int k = 0; k < 4; k++)
                    part2.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.35f, Height = 0.7f, RadialSegments = 8, Rings = 4, Material = Greybox.Mat(spout) }, Position = new Vector3(Mathf.Cos(k * 1.6f) * o.Radius * 0.4f, 0, Mathf.Sin(k * 1.6f) * o.Radius * 0.4f) });
                part2.Visible = false;
                n.AddChild(part2);
                break;
            }
            case TrackFeatureKind.Sweeper:
            {
                bool crane = track.Id == RaceTrackId.Harbour;
                var post = crane ? new Color(0.95f, 0.75f, 0.1f) : new Color(0.3f, 0.55f, 0.3f);
                n.AddChild(Greybox.Box(new Vector3(0.8f, crane ? 9f : 1.2f, 0.8f), post, new Vector3(0, crane ? 4.5f : 0.6f, 0)));
                part = new Node3D { Position = new Vector3(0, 0.9f, 0) };
                if (crane)
                {
                    // Kranausleger oben, Haken mit Container schwingt unten mit.
                    var boom = Greybox.Box(new Vector3(0.6f, 0.6f, o.Reach), post, new Vector3(0, 8.4f, -o.Reach / 2f));
                    part.AddChild(boom);
                    part.AddChild(Greybox.Box(new Vector3(0.1f, 7f, 0.1f), Colors.DimGray, new Vector3(0, 4.6f, -o.Reach * 0.85f)));
                    part.AddChild(Greybox.Box(new Vector3(2.6f, 1.6f, 3.4f), new Color(0.85f, 0.25f, 0.15f), new Vector3(0, 0.6f, -o.Reach * 0.85f)));
                    part.AddChild(Greybox.Box(new Vector3(1.2f, 0.5f, o.Reach * 0.6f), new Color(0.85f, 0.25f, 0.15f), new Vector3(0, 0.1f, -o.Reach * 0.45f)));
                }
                else if (track.Id == RaceTrackId.Camping)
                {
                    // Schranke an der Rezeption: rot-weißer Schlagbaum
                    for (int k = 0; k < 6; k++)
                        part.AddChild(Greybox.Box(new Vector3(0.35f, 0.35f, o.Reach / 6f), k % 2 == 0 ? new Color(0.9f, 0.15f, 0.15f) : Colors.White, new Vector3(0, 0.3f, -o.Reach * (k + 0.5f) / 6f)));
                }
                else
                {
                    // Rasensprenger: Rohr mit Wasserbogen
                    part.AddChild(Greybox.Box(new Vector3(0.35f, 0.35f, o.Reach), new Color(0.75f, 0.75f, 0.8f), new Vector3(0, 0, -o.Reach / 2f)));
                    for (int k = 1; k <= 6; k++)
                    {
                        float z = -o.Reach * k / 6f;
                        var drop = Greybox.Box(new Vector3(0.5f, 0.5f, 0.5f), new Color(0.55f, 0.8f, 1f), new Vector3(0, 0.6f + Mathf.Sin(k / 6f * Mathf.Pi) * 1.4f, z));
                        part.AddChild(drop);
                    }
                }
                n.AddChild(part);
                break;
            }
            case TrackFeatureKind.Drawbridge:
            {
                // Zwei Klappen mit Scharnier außen, Wasser darunter, Ampeln an beiden Enden.
                var dir = track.DirectionAt(o.S);
                n.Rotation = new Vector3(0, Mathf.Atan2(-dir.X, -dir.Y), 0);
                // Hafenbecken als Kanal quer unter der Brücke. Es liegt knapp über dem Boden (der ist eine durchgehende Ebene),
                // aber unter den Klappen; wer hineinfällt, taucht darunter weg.
                var water = Greybox.Box(new Vector3(track.HalfWidth * 2f + 60f, 0.02f, o.Reach * 2f + 2f), new Color(0.25f, 0.5f, 0.8f), new Vector3(0, -0.03f, 0));
                n.AddChild(water);
                var wood = new Color(0.55f, 0.4f, 0.28f);
                foreach (float side in new[] { -1f, 1f })
                {
                    // Scharnier bei ±Reach in Fahrtrichtung (lokal −Z ist vorn).
                    var hinge = new Node3D { Position = new Vector3(0, 0, side * o.Reach) };
                    hinge.AddChild(Greybox.Box(new Vector3(track.HalfWidth * 2f, 0.6f, o.Reach), wood, new Vector3(0, -0.3f, -side * o.Reach / 2f)));
                    for (int k = 0; k < 4; k++)
                        hinge.AddChild(Greybox.Box(new Vector3(track.HalfWidth * 2f, 0.08f, 0.3f), wood.Darkened(0.3f), new Vector3(0, 0.02f, -side * (k + 0.5f) * o.Reach / 4f)));
                    foreach (float lat in new[] { -1f, 1f })
                        hinge.AddChild(Greybox.Box(new Vector3(0.3f, 1.2f, o.Reach), new Color(0.85f, 0.2f, 0.15f), new Vector3(lat * (track.HalfWidth + 0.3f), 0.6f, -side * o.Reach / 2f)));
                    n.AddChild(hinge);
                    if (side < 0) part = hinge; else part2 = hinge;
                    // Brückenhäuschen mit Ampel
                    var house = new Vector3(track.HalfWidth + 3f, 0, side * (o.Reach + 2f));
                    n.AddChild(Greybox.Box(new Vector3(2.5f, 3f, 2.5f), new Color(0.9f, 0.88f, 0.8f), house + new Vector3(0, 1.5f, 0)));
                    n.AddChild(Greybox.Box(new Vector3(2.8f, 0.6f, 2.8f), new Color(0.7f, 0.2f, 0.15f), house + new Vector3(0, 3.3f, 0)));
                }
                // Pfeiler am Ufer
                foreach (float side in new[] { -1f, 1f })
                    foreach (float lat in new[] { -1f, 1f })
                        n.AddChild(Greybox.Box(new Vector3(1.4f, RaceSimulation.WaterBelow + 0.5f, 1.4f), new Color(0.5f, 0.5f, 0.52f), new Vector3(lat * (track.HalfWidth - 1f), -RaceSimulation.WaterBelow / 2f - 0.3f, side * (o.Reach + 0.4f))));
                break;
            }
        }
        _fun.Add((o, n, part, part2));
        return n;
    }

    private static Node3D BumperView(RaceTrackId id, float r)
    {
        var n = new Node3D();
        switch (id)
        {
            case RaceTrackId.Promenade:
                // Riesiger Wasserball, rot-weiß-blau gestreift
                n.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = r, Height = r * 2f, RadialSegments = 12, Rings = 6, Material = Greybox.Mat(Colors.White) }, Position = new Vector3(0, r, 0) });
                foreach (var (c, a) in new[] { (new Color(0.9f, 0.2f, 0.2f), 0f), (new Color(0.2f, 0.45f, 0.95f), 1.05f), (new Color(0.98f, 0.8f, 0.15f), 2.1f) })
                {
                    var band = Greybox.Cylinder(r * 1.01f, r * 0.5f, c, new Vector3(0, r, 0));
                    band.Rotation = new Vector3(Mathf.Pi / 2f, a, 0);
                    n.AddChild(band);
                }
                break;
            case RaceTrackId.Camping:
                // Hüpfburg: weiche Türme und Wände
                n.AddChild(Greybox.Box(new Vector3(r * 1.8f, 1.6f, r * 1.8f), new Color(0.95f, 0.35f, 0.3f), new Vector3(0, 0.8f, 0)));
                for (int k = 0; k < 4; k++)
                {
                    float a = k * Mathf.Tau / 4f + Mathf.Pi / 4f;
                    var p = new Vector3(Mathf.Cos(a) * r * 0.9f, 0, Mathf.Sin(a) * r * 0.9f);
                    n.AddChild(Greybox.Cylinder(0.6f, 3.4f, new Color(0.25f, 0.55f, 0.95f), p + new Vector3(0, 1.7f, 0)));
                    n.AddChild(Greybox.Cylinder(0.75f, 1.0f, new Color(0.98f, 0.85f, 0.2f), p + new Vector3(0, 3.9f, 0), topRadius: 0.05f));
                }
                break;
            case RaceTrackId.Harbour:
                // Fender-Boje
                n.AddChild(Greybox.Cylinder(r, 2.4f, new Color(0.95f, 0.45f, 0.1f), new Vector3(0, 1.2f, 0)));
                n.AddChild(Greybox.Cylinder(r * 1.02f, 0.4f, Colors.White, new Vector3(0, 1.2f, 0)));
                break;
            case RaceTrackId.WeddingAvenue:
                // Hochzeitstorte in drei Stöcken
                n.AddChild(Greybox.Cylinder(r, 1.2f, new Color(0.98f, 0.95f, 0.9f), new Vector3(0, 0.6f, 0)));
                n.AddChild(Greybox.Cylinder(r * 0.7f, 1.0f, new Color(1f, 0.85f, 0.9f), new Vector3(0, 1.7f, 0)));
                n.AddChild(Greybox.Cylinder(r * 0.4f, 0.8f, new Color(0.98f, 0.95f, 0.9f), new Vector3(0, 2.6f, 0)));
                n.AddChild(Greybox.Box(new Vector3(0.3f, 0.7f, 0.3f), new Color(0.2f, 0.2f, 0.25f), new Vector3(-0.2f, 3.35f, 0)));
                n.AddChild(Greybox.Box(new Vector3(0.3f, 0.7f, 0.3f), Colors.White, new Vector3(0.2f, 3.35f, 0)));
                break;
            default:
                // Autoscooter-Poller mit Gummiring
                n.AddChild(Greybox.Cylinder(r, 0.8f, new Color(0.15f, 0.15f, 0.18f), new Vector3(0, 0.4f, 0)));
                n.AddChild(Greybox.Cylinder(r * 0.6f, 2.2f, new Color(0.95f, 0.85f, 0.2f), new Vector3(0, 1.5f, 0)));
                n.AddChild(Greybox.Cylinder(r * 0.65f, 0.4f, new Color(0.95f, 0.25f, 0.55f), new Vector3(0, 2.7f, 0)));
                break;
        }
        return n;
    }

    private static (Color Rim, Color Spout) GeyserColors(RaceTrackId id) => id switch
    {
        RaceTrackId.ThemePark => (new Color(0.3f, 0.23f, 0.2f), new Color(1f, 0.4f, 0.08f)),       // Lava
        RaceTrackId.WeddingAvenue => (new Color(0.9f, 0.88f, 0.8f), new Color(1f, 0.95f, 0.65f)),  // Sekt
        RaceTrackId.Allotment => (new Color(0.3f, 0.55f, 0.3f), new Color(0.55f, 0.8f, 1f)),       // Gartenschlauch
        _ => (new Color(0.5f, 0.48f, 0.45f), new Color(0.75f, 0.9f, 1f)),                          // Blasloch
    };

    private void SyncFun(float time)
    {
        foreach (var (o, v, part, part2) in _fun)
        {
            switch (o.Kind)
            {
                case TrackFeatureKind.Bumper:
                    v.Position = V(o.Position, o.Height);
                    if (part != null)
                    {
                        // Wabbelt und hüpft, nach einem Abpraller kräftiger.
                        float squash = o.Cooldown > 0f ? 0.25f * (o.Cooldown / 0.25f) : 0.04f * Mathf.Sin(time * 3f + o.Position.X);
                        part.Scale = new Vector3(1f + squash, 1f - squash, 1f + squash);
                    }
                    break;
                case TrackFeatureKind.Geyser:
                    if (part != null)
                    {
                        part.Visible = o.Erupting;
                        if (o.Erupting) part.Scale = new Vector3(1f, 9f + 1.5f * Mathf.Sin(time * 25f), 1f);
                    }
                    if (part2 != null)
                    {
                        part2.Visible = o.Warning > 0f;
                        part2.Position = new Vector3(0, 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(time * (8f + 10f * o.Warning))), 0);
                    }
                    break;
                case TrackFeatureKind.Sweeper:
                    if (part != null) part.Rotation = new Vector3(0, o.Angle, 0);
                    break;
                case TrackFeatureKind.Drawbridge:
                    // Klappen drehen um ihr Scharnier nach oben (lokale X-Achse), die vordere andersherum.
                    if (part != null) part.Rotation = new Vector3(-o.Angle, 0, 0);
                    if (part2 != null) part2.Rotation = new Vector3(o.Angle, 0, 0);
                    break;
            }
        }
    }
}
