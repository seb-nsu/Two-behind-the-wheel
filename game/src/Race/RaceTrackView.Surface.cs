using System;
using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Core.Race;
using ZweiAmSteuer.Core.World;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.Race;

/// <summary>
/// Oberflächen der Rennstrecke (30.12.2026): Fahrbahn und Boden mit den Pixelmustern des Hauptspiels statt einer
/// Farbe je Kachel. Randlinien und Mittelstriche auf Asphalt sowie Spurrillen auf losem Boden zeichnet der Boden-Shader
/// aus den Fahrbahn-Koordinaten (UV = Meter quer und längs), deshalb flackert nichts. Dazu die Kulisse am Horizont.
/// </summary>
public partial class RaceTrackView
{
    private static readonly Dictionary<(TrackSurface, float), ShaderMaterial> s_road = new();

    private static SurfacePattern PatternOf(TrackSurface s) => s switch
    {
        TrackSurface.Sand or TrackSurface.PackedSand => SurfacePattern.Sand,
        TrackSurface.Gravel => SurfacePattern.Gravel,
        TrackSurface.Grass => SurfacePattern.Grass,
        TrackSurface.Water => SurfacePattern.Water,
        TrackSurface.Boards => SurfacePattern.Planks,
        TrackSurface.Lava => SurfacePattern.Lava,
        _ => SurfacePattern.Asphalt,
    };

    /// <summary>Boden-Material für Netze mit Helligkeit in den Eckfarben und Fahrbahn-Koordinaten.</summary>
    private static ShaderMaterial TrackMat(TrackSurface s, float halfWidth)
    {
        if (s_road.TryGetValue((s, halfWidth), out var m) && GodotObject.IsInstanceValid(m)) return m;
        m = (ShaderMaterial)SurfaceLook.Mat(PatternOf(s), SurfaceColor(s)).Duplicate();
        m.SetShaderParameter("vertex_shade", true);
        m.SetShaderParameter("track_uv", true);
        m.SetShaderParameter("lane_half_width", halfWidth);
        s_road[(s, halfWidth)] = m;
        return m;
    }

    private ShaderMaterial? _groundMat;

    /// <summary>Boden neben der Strecke; Böschungen nehmen dasselbe Muster.</summary>
    private ShaderMaterial GroundMat()
    {
        if (_groundMat != null) return _groundMat;
        _groundMat = (ShaderMaterial)SurfaceLook.Mat(_theme.GroundPattern, _theme.Ground).Duplicate();
        _groundMat.SetShaderParameter("vertex_shade", true);
        return _groundMat;
    }

    /// <summary>Netz aus Vierecken, nach Belag getrennt, damit jeder sein Muster bekommt.</summary>
    private sealed class SurfaceMeshes
    {
        private readonly Dictionary<TrackSurface, SurfaceTool> _tools = new();

        public void Vertex(TrackSurface s, Vector3 p, Vector3 normal, Vector2 uv, float shade)
        {
            if (!_tools.TryGetValue(s, out var st))
            {
                st = new SurfaceTool();
                st.Begin(Mesh.PrimitiveType.Triangles);
                _tools[s] = st;
            }
            st.SetColor(new Color(shade, shade, shade));
            st.SetUV(uv);
            st.SetNormal(normal);
            st.AddVertex(p);
        }

        public ArrayMesh Commit(float halfWidth)
        {
            var mesh = new ArrayMesh();
            foreach (var (s, st) in _tools)
            {
                st.Commit(mesh);
                mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, TrackMat(s, halfWidth));
            }
            return mesh;
        }
    }

    /// <summary>Flache Farbflächen aus dem Bau (Meer, Teiche, Stege, nasser Sand) bekommen ihr Muster über die Farbe.</summary>
    private static SurfacePattern? DecorPattern(Color c)
    {
        if (c.B > c.R + 0.18f && c.B >= c.G) return SurfacePattern.Water;
        if (SurfaceLook.Same(c, Wood) || SurfaceLook.Same(c, new Color(0.55f, 0.4f, 0.28f))) return SurfacePattern.Planks;
        if (SurfaceLook.Same(c, new Color(0.8f, 0.68f, 0.48f))) return SurfacePattern.WetSand;
        if (SurfaceLook.Same(c, new Color(0.85f, 0.75f, 0.5f))) return SurfacePattern.Sand;
        if (c.R > 0.95f && c.G < 0.45f && c.B < 0.12f) return SurfacePattern.Lava;
        return null;
    }

    /// <summary>Hügel, Wald, Häuser oder Berge rund um die ganze Strecke, im Dunst. Kein Land im Meer oder Hafenbecken.</summary>
    private void AddHorizon(RaceTrack track)
    {
        var min = new Vector3(float.MaxValue, 0, float.MaxValue);
        var max = new Vector3(float.MinValue, 0, float.MinValue);
        for (int i = 0; i < track.SampleCount; i++)
        {
            var p = V(track.Sample(i), 0f);
            min = min.Min(p);
            max = max.Max(p);
        }
        var center = (min + max) / 2f;
        float r = (max - min).Length() / 2f;
        bool Land(Vector3 at) => track.Id switch
        {
            RaceTrackId.Promenade => at.Z > ShoreZ + 40f,
            RaceTrackId.Harbour => at.Z < 0f,
            _ => true,
        };
        var root = new Node3D { Name = "Horizont" };
        // Die Allee liegt in der Stadt: Häuser und Bäume wie am Kleingarten.
        var biome = track.Id == RaceTrackId.WeddingAvenue ? BiomeId.Garden : (BiomeId)_theme.MusicBiome;
        BiomeLook.AddSilhouettes(root, biome, center, r + 45f, r + 210f, 90, 4711, at => Land(at) && MathF.Abs(track.Project(new System.Numerics.Vector2(at.X, at.Z)).Lateral) > 60f);
        AddChild(root);
    }

    /// <summary>Winkel aus zwei Balken in Fahrtrichtung (Turbofelder und Schanzen).</summary>
    private static Node3D Chevron(float width, float thick, Color c, Vector3 at)
    {
        var n = new Node3D { Position = at };
        const float angle = 0.62f;
        foreach (float side in new[] { -1f, 1f })
        {
            var bar = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(width * 0.62f, 0.06f, thick), Material = Greybox.Mat(LightEffects.Bright(c, 1.1f), unshaded: true) },
                Position = new Vector3(side * width * 0.25f, 0f, 0f),
                Rotation = new Vector3(0, -side * angle, 0),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            n.AddChild(bar);
        }
        return n;
    }
}
