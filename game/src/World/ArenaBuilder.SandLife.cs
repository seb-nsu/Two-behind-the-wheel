using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.World;

/// <summary>
/// Leben im leeren Sand (Grafikrunde 30.12.2026): Mitte und Fahrbahnen des Strands bleiben frei von Hindernissen, zeigen
/// aber Farbflächen, Reifen- und Fußspuren, Handtücher, Sandzeichnungen und Muscheln, in Gruppen statt gleichmäßig verteilt.
/// Alles ist flach (nur die Windlichter sind knöchelhoch) und ohne Kollision, damit Fahrgefühl und Tests gleich bleiben; eigener Zufall, damit der übrige Strand
/// unverändert ist. Kleinteile laufen in einem MultiMesh, das kostet einen Zeichenaufruf für den ganzen Strand.
/// </summary>
public partial class ArenaBuilder
{
    private static readonly Color SandShade = new(0.79f, 0.62f, 0.38f), SandBleached = new(0.92f, 0.8f, 0.55f), TrackDark = new(0.72f, 0.56f, 0.34f),
        ShellWhite = new(0.97f, 0.93f, 0.86f), StarfishRed = new(0.92f, 0.42f, 0.3f);

    /// <summary>Mitten der Gruppen: zwei am Startkreis, die übrigen im freien Korridor nach Norden und auf den Fahrbahnen.</summary>
    private static readonly (Vector2 Pos, int Drawing)[] SandGroups =
    {
        (new(-15f, 8f), 0), (new(14f, 30f), 1), (new(-14f, -34f), 2), (new(15f, -58f), 0), (new(-12f, -98f), 1),
        (new(22f, -108f), 2), (new(-68f, -18f), 1), (new(-68f, 48f), 2), (new(76f, -72f), 0), (new(20f, 58f), 2), (new(74f, 36f), 1),
    };

    private void BuildSandLife()
    {
        var rng = new RandomNumberGenerator { Seed = Seed + 30 };
        var boxes = new List<(Transform3D T, Color C)>();
        SandTones(rng);
        TyreTracks(boxes);
        foreach (var (at, drawing) in SandGroups)
        {
            SandGroup(rng, boxes, at, drawing);
            Footprints(rng, boxes, at);
        }
        AddFlatBoxes("Sandspuren", boxes);
    }

    /// <summary>Große Farbflächen aus je drei überlappenden Scheiben in einem Ton: geben der Mitte Hell und Dunkel.</summary>
    private void SandTones(RandomNumberGenerator rng)
    {
        (Vector2 At, float R)[] fields = { (new(-20f, -4f), 11f), (new(12f, 22f), 9f), (new(8f, -30f), 12f), (new(-16f, -64f), 13f), (new(16f, -88f), 11f), (new(-66f, 20f), 11f), (new(74f, -30f), 10f), (new(24f, 52f), 10f), (new(-24f, -112f), 9f) };
        for (int i = 0; i < fields.Length; i++)
        {
            var tone = i % 2 == 0 ? SandShade : SandBleached;
            for (int k = 0; k < 3; k++)
            {
                float a = k * Mathf.Tau / 3f + rng.Randf();
                float r = fields[i].R * rng.RandfRange(0.55f, 0.85f);
                var p = fields[i].At + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * fields[i].R * 0.5f;
                var disc = Greybox.Cylinder(r, 0.004f, tone, new Vector3(p.X, 0.034f + (i * 3 + k) * 0.0001f, p.Y));
                disc.Scale = new Vector3(1f, 1f, rng.RandfRange(0.6f, 0.9f));
                disc.RotationDegrees = new Vector3(0, rng.RandfRange(0f, 180f), 0);
                AddChild(disc);
            }
        }
    }

    /// <summary>Doppelspuren mit Profil: eine Runde um den Start, Bögen durch den Korridor und über die Fahrbahnen.</summary>
    private static void TyreTracks(List<(Transform3D, Color)> boxes)
    {
        Vector2[][] ways =
        {
            new Vector2[] { new(6f, 60f), new(2f, 30f), new(-6f, 5f), new(4f, -30f), new(10f, -60f), new(-2f, -95f), new(-14f, -118f) },
            new Vector2[] { new(-95f, 12f), new(-60f, 8f), new(-25f, 14f), new(10f, 6f), new(45f, 12f), new(82f, 8f) },
            new Vector2[] { new(-72f, -120f), new(-68f, -80f), new(-73f, -40f), new(-66f, 0f), new(-72f, 60f), new(-68f, 130f) },
            new Vector2[] { new(78f, -120f), new(73f, -80f), new(79f, -30f), new(74f, 20f), new(78f, 70f), new(72f, 125f) },
        };
        foreach (var way in ways)
            for (int i = 0; i + 1 < way.Length; i++)
            {
                Vector2 p0 = way[Mathf.Max(0, i - 1)], p1 = way[i], p2 = way[i + 1], p3 = way[Mathf.Min(way.Length - 1, i + 2)];
                int steps = Mathf.Max(2, (int)(p1.DistanceTo(p2) / 0.9f));
                for (int k = 0; k < steps; k++)
                {
                    float t = k / (float)steps;
                    var at = p1.CubicInterpolate(p2, p0, p3, t);
                    var dir = (p1.CubicInterpolate(p2, p0, p3, t + 0.02f) - at).Normalized();
                    var side = new Vector2(-dir.Y, dir.X);
                    foreach (float s in new[] { -0.95f, 0.95f })
                        Flat(boxes, at + side * s, Mathf.Atan2(dir.X, dir.Y), new Vector2(0.42f, 0.55f), TrackDark, 0.041f);
                }
            }
    }

    /// <summary>Handtücher um eine Zeichnung im Sand, dazu Muscheln und ein Seestern.</summary>
    private void SandGroup(RandomNumberGenerator rng, List<(Transform3D, Color)> boxes, Vector2 at, int drawing)
    {
        int towels = rng.RandiRange(2, 4);
        float a0 = rng.RandfRange(0f, Mathf.Tau);
        for (int i = 0; i < towels; i++)
        {
            var p = at + Vector2.FromAngle(a0 + i * 1.1f) * rng.RandfRange(4.2f, 5.6f);
            AddChild(Towel(rng, new Vector3(p.X, 0.025f, p.Y)));
        }
        Drawing(boxes, at, rng.RandfRange(-0.4f, 0.4f), drawing);
        for (int i = 0; i < 7; i++)
        {
            var p = at + Vector2.FromAngle(rng.RandfRange(0f, Mathf.Tau)) * rng.RandfRange(2.8f, 8f);
            Flat(boxes, p, rng.RandfRange(0f, Mathf.Tau), new Vector2(0.28f, 0.22f), ShellWhite, 0.05f);
        }
        // Windlichter: knöchelhohe Papiertüten, nachts die einzigen Lichter in der Strandmitte.
        for (int i = 0; i < 3; i++)
        {
            var p = at + Vector2.FromAngle(a0 + 0.55f + i * Mathf.Tau / 3f) * 3.4f;
            // Weiß mit rotem Rand: Gelbe Würfel sähen aus wie goldene XP.
            AddChild(Greybox.Box(new Vector3(0.36f, 0.5f, 0.36f), ShellWhite, new Vector3(p.X, 0.27f, p.Y)));
            AddChild(Greybox.Box(new Vector3(0.4f, 0.1f, 0.4f), StarfishRed, new Vector3(p.X, 0.5f, p.Y)));
        }
        Glow(new Vector3(at.X, 1.5f, at.Y), WarmLight, 9f);
        var star = at + Vector2.FromAngle(a0 + 4.4f) * 4f;
        for (int k = 0; k < 5; k++)
        {
            var d = Vector2.FromAngle(k * Mathf.Tau / 5f);
            Flat(boxes, star + d * 0.28f, Mathf.Atan2(d.X, d.Y), new Vector2(0.2f, 0.55f), StarfishRed, 0.05f + k * 0.0004f);
        }
    }

    /// <summary>Mit dem Finger in den Sand gemalt: Sonne, Herz oder Himmel-und-Hölle-Kästchen.</summary>
    private static void Drawing(List<(Transform3D, Color)> boxes, Vector2 at, float yaw, int kind)
    {
        void Line(Vector2 a, Vector2 b)
        {
            Vector2 p = at + a.Rotated(yaw), q = at + b.Rotated(yaw), d = q - p;
            Flat(boxes, (p + q) / 2f, Mathf.Atan2(d.X, d.Y), new Vector2(0.2f, d.Length() + 0.1f), TrackDark, 0.046f);
        }
        switch (kind)
        {
            case 0:
                for (int k = 0; k < 12; k++)
                {
                    Vector2 a = Vector2.FromAngle(k * Mathf.Tau / 12f), b = Vector2.FromAngle((k + 1) * Mathf.Tau / 12f);
                    Line(a * 1.3f, b * 1.3f);
                    if (k % 2 == 0) Line(a * 1.7f, a * 2.5f);
                }
                break;
            case 1:
                Vector2 Heart(float t) => new Vector2(16f * Mathf.Pow(Mathf.Sin(t), 3f), -(13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t))) * 0.13f;
                for (int k = 0; k < 18; k++) Line(Heart(k * Mathf.Tau / 18f), Heart((k + 1) * Mathf.Tau / 18f));
                break;
            default:
                for (int k = 0; k < 5; k++)
                {
                    float w = k % 2 == 0 ? 0.6f : 1.2f, y = -3f + k * 1.2f;
                    Line(new(-w, y), new(w, y));
                    Line(new(-w, y + 1.2f), new(w, y + 1.2f));
                    Line(new(-w, y), new(-w, y + 1.2f));
                    Line(new(w, y), new(w, y + 1.2f));
                    if (k % 2 == 1) Line(new(0f, y), new(0f, y + 1.2f));
                }
                break;
        }
    }

    /// <summary>Fußspuren von der Gruppe weg, leicht geschwungen.</summary>
    private static void Footprints(RandomNumberGenerator rng, List<(Transform3D, Color)> boxes, Vector2 at)
    {
        for (int way = 0; way < 2; way++)
        {
            float a = rng.RandfRange(0f, Mathf.Tau), bend = rng.RandfRange(-0.05f, 0.05f);
            var p = at + Vector2.FromAngle(a) * 3f;
            for (int k = 0; k < 22; k++)
            {
                a += bend;
                var d = Vector2.FromAngle(a);
                p += d * 0.75f;
                Flat(boxes, p + d.Orthogonal() * (k % 2 == 0 ? 0.2f : -0.2f), Mathf.Atan2(d.X, d.Y), new Vector2(0.2f, 0.38f), TrackDark, 0.044f);
            }
        }
    }

    /// <summary>Flache Box dazulegen: Mitte, Drehung um die Hochachse, Breite × Länge, Oberkante. Nicht auf Bohlen und nasser Sand.</summary>
    private static void Flat(List<(Transform3D, Color)> boxes, Vector2 at, float yaw, Vector2 size, Color color, float top)
    {
        if (at.X > BeachLayout.WetSandX || at.X < BeachLayout.DuneMinX) return;
        foreach (float z in BeachLayout.PathZ) if (Mathf.Abs(at.Y - z) < BeachLayout.PathHalfWidth + 0.4f) return;
        boxes.Add((new Transform3D(new Basis(Vector3.Up, yaw).ScaledLocal(new Vector3(size.X, 0.01f, size.Y)), new Vector3(at.X, top - 0.005f, at.Y)), color));
    }

    private void AddFlatBoxes(string name, List<(Transform3D T, Color C)> boxes)
    {
        var mesh = new BoxMesh { Size = Vector3.One, Material = Greybox.Mat(Colors.White, vertexColor: true) };
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh, InstanceCount = boxes.Count };
        for (int i = 0; i < boxes.Count; i++)
        {
            mm.SetInstanceTransform(i, boxes[i].T);
            mm.SetInstanceColor(i, boxes[i].C.SrgbToLinear()); // der Shader nimmt Eckfarben linear
        }
        AddChild(new MultiMeshInstance3D { Name = name, Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }
}
