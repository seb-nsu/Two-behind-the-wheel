using Godot;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.World;

/// <summary>
/// Wahrzeichen-Parzellen im Kleingarten (Gutachten 18.12.2026, Punkt 26, <see cref="GardenLayout.LandmarkKind"/>):
/// Riesenzwerg in der Alten Kolonie, Gartenparty bei den Laubenpiepern, verwilderter Rasen bei den Gemüsebeeten.
/// Hecken, Zäune und Tor bleiben wie bei jeder Parzelle; nur der Inhalt ist eigen. Die Minikarte zeigt sie farbig.
/// </summary>
public partial class ArenaBuilder
{
    private static readonly Color PartyPink = new(1f, 0.45f, 0.7f);
    private static readonly Color WildGrass = new(0.55f, 0.62f, 0.25f);
    private static readonly Color WildGrassDark = new(0.36f, 0.48f, 0.18f);
    private static readonly Color[] FlowerColors = { new(0.95f, 0.85f, 0.2f), new(0.95f, 0.3f, 0.3f), new(0.6f, 0.45f, 0.95f), new(1f, 1f, 1f) };
    private static readonly Color[] BalloonColors = { new(0.95f, 0.25f, 0.3f), new(0.25f, 0.55f, 0.95f), new(0.98f, 0.85f, 0.2f), new(0.3f, 0.8f, 0.45f), new(1f, 0.45f, 0.7f) };

    private void BuildLandmarkParcel(GardenLayout.LandmarkKind kind, GardenLayout.Parcel pc)
    {
        var rng = new RandomNumberGenerator { Seed = Seed + 26 + (ulong)kind };
        var c = new Vector3(pc.Area.Center.X, 0, pc.Area.Center.Y);
        var gate = new Vector3(pc.Gate.X, 0, pc.Gate.Y);
        var inward = (c - gate).Normalized();
        bool gateOnZ = Mathf.Abs(inward.Z) > Mathf.Abs(inward.X);
        var side = gateOnZ ? new Vector3(1f, 0, 0) : new Vector3(0, 0, 1f);
        var half = new Vector3(pc.Area.Half.X, 0, pc.Area.Half.Y);
        switch (kind)
        {
            case GardenLayout.LandmarkKind.GiantGnome: GiantGnome(rng, c, gate, inward); break;
            case GardenLayout.LandmarkKind.GardenParty: GardenParty(rng, c, inward, side, half); break;
            default: Wilderness(rng, c, inward, side, half); break;
        }
    }

    /// <summary>Sieben Meter Gartenzwerg auf einem Sockel, ringsum kleine Zwerge, die ihn anbeten (leicht, Splitter).</summary>
    private void GiantGnome(RandomNumberGenerator rng, Vector3 c, Vector3 gate, Vector3 inward)
    {
        const float scale = 7f;
        var giant = BreakableProp.Create(CollisionTier.Heavy, new Vector3(3.4f, 6.6f, 3.4f), GnomeBlue, cylinder: true);
        giant.Name = "Riesenzwerg";
        giant.AddChild(Greybox.Cylinder(1.2f, 2.4f, GnomeRed, new Vector3(0, 7.8f, 0), topRadius: 0.05f));
        giant.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 1.1f, Height = 2f, Material = Greybox.Mat(TentWhite) }, Position = new Vector3(0, 4.8f, -1f) });
        // Blick zum Tor: wer hereinkommt, wird angeschaut.
        float yaw = Mathf.RadToDeg(Mathf.Atan2(-inward.X, -inward.Z)) + 180f;
        Place(WithModel(giant, "garten_zwergstatue", yaw, scale), c + inward * 1.5f);
        AddChild(Greybox.Cylinder(3.2f, 0.3f, PavingEdge, c + inward * 1.5f + new Vector3(0, 0.15f, 0)));
        for (int k = 0; k < 8; k++)
        {
            float a = k * Mathf.Tau / 8f + 0.3f;
            var p = c + inward * 1.5f + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 4.6f;
            if ((p - gate).Length() < 4f) continue; // Tor bleibt frei
            Place(GnomeStatue(rng), p);
        }
        for (int k = 0; k < 6; k++)
        {
            float a = rng.RandfRange(0f, Mathf.Tau);
            Decor(k % 2 == 0 ? "garten_blumenkuebel" : "garten_busch_rose", c + inward * 1.5f + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * rng.RandfRange(6.5f, 8f), rng.RandfRange(0f, 360f));
        }
    }

    /// <summary>Gartenparty: zwei Pavillons, Lichterkette mit Lampions, Luftballons, Bierbänke, Grill mit Gasflaschen.</summary>
    private void GardenParty(RandomNumberGenerator rng, Vector3 c, Vector3 inward, Vector3 side, Vector3 half)
    {
        float across = Mathf.Abs(side.X) > 0f ? half.X : half.Z;
        float depth = Mathf.Abs(inward.X) > 0f ? half.X : half.Z;
        // Rasen als Tanzfläche aus Holzbohlen in der Mitte.
        var floorSize = Mathf.Abs(side.X) > 0f ? new Vector3(8f, 0.08f, 6f) : new Vector3(6f, 0.08f, 8f);
        AddChild(Greybox.Box(floorSize, Plank, c + new Vector3(0, 0.04f, 0)));
        // Pavillons links und rechts der Tanzfläche, dahinter die Bierbänke.
        for (int s = -1; s <= 1; s += 2)
        {
            var at = c + side * s * (across - 4f) + inward * 1f;
            Place(Pavilion(s < 0 ? PartyPink : BalloonColors[1]), at);
            Place(PicnicTable(Mathf.Abs(side.X) > 0f == false), at);
        }
        for (int k = -1; k <= 1; k++)
            Place(BeerBench(), c + inward * (depth - 3.5f) + side * k * 5f);
        // Grill mit Gasflaschen (Fässer gehen hoch, wenn man reinfährt) und Kühlboxen am Tor.
        var grill = c - inward * (depth - 4f) + side * (across - 4f);
        Place(BreakableProp.Create(CollisionTier.Medium, new Vector3(1.4f, 1f, 0.8f), PostBlack)
            .With(Greybox.Box(new Vector3(1.5f, 0.1f, 0.9f), new Color(0.5f, 0.5f, 0.52f), new Vector3(0, 1.05f, 0))), grill);
        for (int k = 0; k < 2; k++) Place(Propane(), grill + side * -1.6f + inward * (k * 1f));
        Place(Cooler(), c - inward * (depth - 4f) - side * (across - 4f));
        Glow(c + new Vector3(0, 3f, 0), PartyLight, 13f);
        // Lichterkette: Masten an den Ecken der Tanzfläche, bunte Lampions dazwischen.
        var corners = new Vector3[4];
        for (int k = 0; k < 4; k++)
        {
            corners[k] = c + side * (k % 2 == 0 ? -1f : 1f) * (across - 2f) + inward * (k < 2 ? -1f : 1f) * (depth - 2.5f);
            AddChild(Greybox.Cylinder(0.07f, 3.2f, Log, corners[k] + new Vector3(0, 1.6f, 0)));
        }
        int[] order = { 0, 1, 3, 2, 0 };
        for (int e = 0; e < 4; e++)
        {
            var a = corners[order[e]] + new Vector3(0, 3.1f, 0);
            var b = corners[order[e + 1]] + new Vector3(0, 3.1f, 0);
            const int n = 7;
            for (int i = 1; i < n; i++)
            {
                float t = i / (float)n;
                var p = a.Lerp(b, t) + new Vector3(0, -0.6f * 4f * t * (1f - t), 0); // durchhängend
                AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.18f, Height = 0.36f, RadialSegments = 6, Rings = 3, Material = Greybox.Mat(BalloonColors[(e * n + i) % BalloonColors.Length], unshaded: true) }, Position = p });
            }
        }
        // Luftballon-Trauben an zwei Ecken, sie schaukeln im Wind.
        for (int g = 0; g < 2; g++)
        {
            var at = corners[g == 0 ? 0 : 3];
            for (int k = 0; k < 4; k++)
            {
                var balloon = new Node3D { Position = at + new Vector3(rng.RandfRange(-0.5f, 0.5f), 3.8f + k * 0.35f, rng.RandfRange(-0.5f, 0.5f)) };
                balloon.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.4f, Height = 0.95f, RadialSegments = 8, Rings = 4, Material = Greybox.Mat(BalloonColors[(g * 4 + k) % BalloonColors.Length]) } });
                balloon.AddChild(new Bobber());
                AddChild(balloon);
            }
        }
    }

    /// <summary>Verwilderte Parzelle: hohes Gras, Wildblumen, alte Badewanne, rostige Schubkarre, Gestrüpp. Leicht, alles bricht.</summary>
    private void Wilderness(RandomNumberGenerator rng, Vector3 c, Vector3 inward, Vector3 side, Vector3 half)
    {
        // Hohes Gras als ein MultiMesh aus schmalen Kegeln (keine Physik, man fährt hindurch).
        var tufts = new System.Collections.Generic.List<Transform3D>();
        var flowers = new System.Collections.Generic.List<(Vector3, Color)>();
        for (int i = 0; i < 260; i++)
        {
            var p = c + new Vector3(rng.RandfRange(-half.X + 1f, half.X - 1f), 0, rng.RandfRange(-half.Z + 1f, half.Z - 1f));
            float h = rng.RandfRange(0.8f, 1.6f);
            var basis = Basis.FromEuler(new Vector3(rng.RandfRange(-0.25f, 0.25f), rng.RandfRange(0f, Mathf.Tau), rng.RandfRange(-0.25f, 0.25f))).Scaled(new Vector3(1f, h, 1f));
            tufts.Add(new Transform3D(basis, p + new Vector3(0, h * 0.5f, 0)));
            if (rng.Randf() < 0.3f) flowers.Add((p + new Vector3(rng.RandfRange(-0.3f, 0.3f), h * 0.9f, rng.RandfRange(-0.3f, 0.3f)), FlowerColors[rng.RandiRange(0, FlowerColors.Length - 1)]));
        }
        for (int layer = 0; layer < 2; layer++)
        {
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new CylinderMesh { TopRadius = 0.02f, BottomRadius = 0.35f, Height = 1f, RadialSegments = 4, Rings = 1, Material = Greybox.Mat(layer == 0 ? WildGrass : WildGrassDark) } };
            int count = tufts.Count / 2 + (layer == 0 ? tufts.Count % 2 : 0);
            mm.InstanceCount = count;
            for (int i = 0; i < count; i++) mm.SetInstanceTransform(i, tufts[i * 2 + layer]);
            AddChild(new MultiMeshInstance3D { Name = "WildesGras", Multimesh = mm });
        }
        foreach (var (p, col) in flowers)
            AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.16f, Height = 0.3f, RadialSegments = 6, Rings = 3, Material = Greybox.Mat(col, unshaded: true) }, Position = p });
        // Trockene Erde als Fleck unter dem Gras, damit die Parzelle von oben anders aussieht.
        var patch = Greybox.Cylinder(Mathf.Min(half.X, half.Z) - 1.5f, 0.02f, WildGrassDark, c + new Vector3(0, 0.02f, 0));
        patch.Scale = new Vector3(half.X / Mathf.Min(half.X, half.Z), 1f, half.Z / Mathf.Min(half.X, half.Z));
        AddChild(patch);

        // Badewanne als Teich-Ersatz, Schubkarre, Gestrüpp und die verfallene Laube hinten.
        var tub = BreakableProp.Create(CollisionTier.Light, new Vector3(1.8f, 0.7f, 0.9f), TentWhite)
            .With(Greybox.Box(new Vector3(1.5f, 0.05f, 0.6f), PondWater, new Vector3(0, 0.66f, 0)));
        tub.RotationDegrees = new Vector3(0, 25f, 0);
        Place(tub, c + side * 3f - inward * 2f);
        Decor("garten_schubkarre", c - side * 4f + inward * 1f, 200f);
        Place(Scarecrow(), c + inward * 3f + side * 5f);
        for (int k = 0; k < 7; k++)
            Decor(k % 3 == 0 ? "garten_busch_flach" : "garten_busch", c + new Vector3(rng.RandfRange(-half.X + 2f, half.X - 2f), 0, rng.RandfRange(-half.Z + 2f, half.Z - 2f)), rng.RandfRange(0f, 360f));
        float depth = Mathf.Abs(inward.X) > 0f ? half.X : half.Z;
        var shed = Arbour(small: true, Mathf.RadToDeg(Mathf.Atan2(-inward.X, -inward.Z)) + 180f);
        shed.RotationDegrees += new Vector3(0, 0, 6f); // schief
        Place(shed, c + inward * (depth - 3.2f));
    }
}
