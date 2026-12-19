using Godot;
using ZweiAmSteuer.Core.World;
using CVec2 = System.Numerics.Vector2;

namespace ZweiAmSteuer.World;

/// <summary>
/// Kleingartenkolonie „Frohsinn e. V.“ (Biom 3, GDD 10.2), gebaut am 07.12.2026 nach dem Vorbild von Strand und
/// Campingplatz (<see cref="GardenLayout"/>): Hauptwege, Ringweg und Gartenwege, Parzellen hinter Hecken (mittel: bremsen,
/// im Drift oder Turbo durchbrochen, dann bleibt die Abkürzung offen) und Zäunen, weiche Beete, Teich, Vereinsheim,
/// Festwiese, Spielplatz, Obstwiesen außen. Interaktiv: Gartenzwerg-Statuen (Splitter), Düngersäcke (Ätzwolke, auch
/// werfbar), Rasensprenger und Hydranten (Fontäne holt Möwen vom Himmel). Modelle aus <c>tools/blockbench/garten_modelle.py</c>.
/// </summary>
public partial class ArenaBuilder
{
    private static readonly Color Paving = new(0.72f, 0.68f, 0.62f);
    private static readonly Color PavingEdge = new(0.55f, 0.52f, 0.48f);
    private static readonly Color Meadow = new(0.38f, 0.58f, 0.28f);
    private static readonly Color Soil = new(0.42f, 0.29f, 0.18f);
    private static readonly Color SoilDark = new(0.34f, 0.23f, 0.14f);
    private static readonly Color Crop = new(0.35f, 0.7f, 0.25f);
    private static readonly Color HedgeGreen = new(0.2f, 0.45f, 0.2f);
    private static readonly Color HedgeTop = new(0.26f, 0.55f, 0.24f);
    private static readonly Color PondWater = new(0.22f, 0.5f, 0.55f);
    private static readonly Color PondBankC = new(0.48f, 0.42f, 0.3f);
    private static readonly Color ArbourWood = new(0.55f, 0.36f, 0.2f);
    private static readonly Color ArbourRoof = new(0.3f, 0.45f, 0.3f);
    private static readonly Color GnomeRed = new(0.85f, 0.15f, 0.2f);
    private static readonly Color GnomeBlue = new(0.25f, 0.4f, 0.85f);
    private static readonly Color Glass = new(0.7f, 0.88f, 0.95f);
    private static readonly Color HydrantRed = new(0.9f, 0.18f, 0.12f);
    private static readonly Color SprinklerYellow = new(1f, 0.82f, 0.15f);
    private static readonly Color FertilizerBag = new(0.85f, 0.85f, 0.3f);
    private static readonly Color AppleTree = new(0.25f, 0.5f, 0.22f);
    private static readonly Color CompostBrown = new(0.35f, 0.25f, 0.15f);
    private static readonly Color TentWhite = new(0.96f, 0.96f, 0.94f);

    // ---------- Boden ----------

    private void BuildGardenGround()
    {
        var ground = new StaticBody3D { Name = "Ground", CollisionLayer = PhysicsLayers.World, CollisionMask = 0 };
        float size = ArenaSize + 40f;
        ground.AddChild(Greybox.Box(new Vector3(size, 1f, size), Grass, new Vector3(0, -0.5f, 0)));
        ground.AddChild(Greybox.BoxShape(new Vector3(size, 1f, size), new Vector3(0, -0.5f, 0)));
        AddChild(ground);

        // Obstwiese außerhalb des Rings etwas dunkler (vier Streifen, nicht überlappend).
        float r = GardenLayout.Ring + GardenLayout.RingWidth / 2f, h = Half + 20f, w = h - r;
        AddChild(Greybox.Box(new Vector3(2f * h, 0.02f, w), Meadow, new Vector3(0, 0.005f, -(r + w / 2f))));
        AddChild(Greybox.Box(new Vector3(2f * h, 0.02f, w), Meadow, new Vector3(0, 0.005f, r + w / 2f)));
        AddChild(Greybox.Box(new Vector3(w, 0.02f, 2f * r), Meadow, new Vector3(-(r + w / 2f), 0.005f, 0)));
        AddChild(Greybox.Box(new Vector3(w, 0.02f, 2f * r), Meadow, new Vector3(r + w / 2f, 0.005f, 0)));

        // Rasenflecken in den Parzellen und Blöcken.
        var rng = new RandomNumberGenerator { Seed = Seed + 13 };
        for (int i = 0; i < 90; i++)
        {
            float x = rng.RandfRange(-r, r), z = rng.RandfRange(-r, r);
            var patch = Greybox.Cylinder(rng.RandfRange(2.5f, 6f), 0.02f, rng.Randf() < 0.5f ? GrassLight : GrassDark, new Vector3(x, 0.012f + i * 0.0001f, z));
            patch.Scale = new Vector3(1f, 1f, rng.RandfRange(0.5f, 1.4f));
            AddChild(patch);
        }

        // Wege: Hauptwege gepflastert, Ring und Gartenwege aus Kies. Querwege liegen etwas höher (kein Flimmern).
        for (int i = 0; i < GardenLayout.Paths.Count; i++)
        {
            var l = GardenLayout.Paths[i];
            bool main = l.HalfWidth >= GardenLayout.MainRoadWidth / 2f;
            float len = l.To - l.From, mid = (l.From + l.To) / 2f, wd = l.HalfWidth * 2f, y = 0.03f + (l.AlongZ ? 0f : 0.004f);
            var size3 = l.AlongZ ? new Vector3(wd, 0.04f, len) : new Vector3(len, 0.04f, wd);
            var at = l.AlongZ ? new Vector3(l.Center, y, mid) : new Vector3(mid, y, l.Center);
            AddChild(Greybox.Box(size3 + (l.AlongZ ? new Vector3(0.8f, 0, 0) : new Vector3(0, 0, 0.8f)), main ? PavingEdge : GravelEdge, at - new Vector3(0, 0.003f, 0)));
            AddChild(Greybox.Box(size3, main ? Paving : Gravel, at));
        }

        // Beete: dunkle Erde mit Reihen von Kohlköpfen (ein MultiMesh, keine Physik).
        var beds = GardenLayout.Beds();
        var crops = new System.Collections.Generic.List<Vector3>();
        foreach (var b in beds)
        {
            AddChild(Greybox.Box(new Vector3(b.Half.X * 2f, 0.05f, b.Half.Y * 2f), Soil, new Vector3(b.Center.X, 0.025f, b.Center.Y)));
            bool alongX = b.Half.X >= b.Half.Y;
            float len = alongX ? b.Half.X : b.Half.Y, across = alongX ? b.Half.Y : b.Half.X;
            for (float a = -across + 0.6f; a <= across - 0.5f; a += 1.2f)
            {
                AddChild(Greybox.Box(alongX ? new Vector3(len * 2f, 0.02f, 0.25f) : new Vector3(0.25f, 0.02f, len * 2f), SoilDark,
                    new Vector3(b.Center.X + (alongX ? 0f : a), 0.055f, b.Center.Y + (alongX ? a : 0f))));
                for (float t = -len + 0.8f; t <= len - 0.8f; t += 1.6f)
                    crops.Add(new Vector3(b.Center.X + (alongX ? t : a), 0.25f, b.Center.Y + (alongX ? a : t)));
            }
        }
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new SphereMesh { Radius = 0.35f, Height = 0.5f, RadialSegments = 6, Rings = 3, Material = Greybox.Mat(Crop) } };
        mm.InstanceCount = crops.Count;
        for (int i = 0; i < crops.Count; i++) mm.SetInstanceTransform(i, new Transform3D(Basis.Identity, crops[i]));
        AddChild(new MultiMeshInstance3D { Name = "Beete", Multimesh = mm });

        // Teich mit Ufer.
        var pc = GardenLayout.PondCenter;
        var pr = GardenLayout.PondRadius;
        AddChild(Ellipse(pr.X + GardenLayout.PondBank, pr.Y + GardenLayout.PondBank, PondBankC, new Vector3(pc.X, 0.12f, pc.Y), unshaded: false));
        AddChild(Ellipse(pr.X, pr.Y, PondWater, new Vector3(pc.X, 0.3f, pc.Y), unshaded: true));
    }

    // ---------- Props ----------

    private void BuildGardenProps(RandomNumberGenerator rng)
    {
        BuildGardenWalls();
        BuildParcels(rng);
        BuildGardenLandmarks(rng);
        BuildOrchard(rng);
        foreach (var hp in GardenLayout.Hydrants) Place(Hydrant(), new Vector3(hp.X, 0, hp.Y));
        BuildDepots(rng, GardenLayout.Depots);
    }

    /// <summary>
    /// Hecken und Zäune in Stücken von höchstens 5 m: wer eins durchbricht, hat eine wagenbreite Lücke.
    /// Hecken wirken gewachsen statt gezogen (Gutachten 11.12., Punkt 29): drei Modellvarianten, zufällig gespiegelt,
    /// Höhe ±12 %, etwas versetzt und nicht ganz auf Stoß, dazu einzelne Sträucher auf der Parzellenseite.
    /// Alles davon ist nur Darstellung; Kollision und Abkürzungen bleiben wie im Layout.
    /// </summary>
    private void BuildGardenWalls()
    {
        var look = new RandomNumberGenerator { Seed = Seed + 11 };
        foreach (var w in GardenLayout.Walls())
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(w.Length / GardenLayout.WallSegment - 0.01f));
            var a = new Vector3(w.A.X, 0, w.A.Y);
            var step = (new Vector3(w.B.X, 0, w.B.Y) - a) / n;
            float seg = step.Length();
            bool alongX = Mathf.Abs(step.X) > Mathf.Abs(step.Z);
            for (int k = 0; k < n; k++)
            {
                var at = a + step * (k + 0.5f);
                if (w.Kind != GardenLayout.WallKind.Hedge)
                {
                    Place(GardenFence(seg, alongX), at);
                    continue;
                }
                Place(HedgeSegment(seg, alongX, look), at);
                if (look.Randf() < 0.22f) HedgeBush(at, alongX, seg, look);
            }
        }
    }

    /// <summary>Strauch vor einem Heckenstück, nur auf der Parzellenseite (nicht auf dem Weg) und nicht am Tor.</summary>
    private void HedgeBush(Vector3 at, bool alongX, float seg, RandomNumberGenerator look)
    {
        var across = alongX ? new Vector3(0, 0, 1) : new Vector3(1, 0, 0);
        var along = alongX ? new Vector3(1, 0, 0) : new Vector3(0, 0, 1);
        float side = look.Randf() < 0.5f ? -1f : 1f;
        var p = at + across * side * look.RandfRange(1.2f, 1.6f) + along * look.RandfRange(-0.4f, 0.4f) * seg;
        var p2 = new System.Numerics.Vector2(p.X, p.Z);
        if (!GardenLayout.InParcel(p2, -0.8f))
        {
            p = at - across * side * look.RandfRange(1.2f, 1.6f) + along * look.RandfRange(-0.4f, 0.4f) * seg;
            p2 = new System.Numerics.Vector2(p.X, p.Z);
            if (!GardenLayout.InParcel(p2, -0.8f)) return;
        }
        foreach (var pc in GardenLayout.Parcels())
            if (System.Numerics.Vector2.Distance(pc.Gate, p2) < 4.5f) return;
        float r = look.Randf();
        Decor(r < 0.45f ? "garten_busch" : r < 0.75f ? "garten_busch_rose" : "garten_busch_flach", p, look.RandfRange(0f, 360f));
    }

    /// <summary>Inhalt je Parzelle nach Viertel; Beete liegen schon am Boden.</summary>
    private void BuildParcels(RandomNumberGenerator rng)
    {
        // Kleinkram (Deko ohne Kollision) mit eigenem Zufall, damit die Spiel-Aufstellung gleich bleibt.
        var deco = new RandomNumberGenerator { Seed = Seed + 7 };
        foreach (var pc in GardenLayout.Parcels())
        {
            if (GardenLayout.LandmarkOf(pc) is { } landmark)
            {
                BuildLandmarkParcel(landmark, pc);
                continue;
            }
            var r = pc.Area;
            var c = new Vector3(r.Center.X, 0, r.Center.Y);
            var gate = new Vector3(pc.Gate.X, 0, pc.Gate.Y);
            var inward = (c - gate).Normalized();
            // Laube an der Rückseite (gegenüber dem Tor), quer zur Blickrichtung.
            bool gateOnZ = Mathf.Abs(inward.Z) > Mathf.Abs(inward.X);
            float depth = gateOnZ ? r.Half.Y : r.Half.X;
            var back = c + inward * (depth - 3.2f);
            var side = gateOnZ ? new Vector3(1f, 0, 0) : new Vector3(0, 0, 1f);
            float yaw = Mathf.RadToDeg(Mathf.Atan2(-inward.X, -inward.Z)) + 180f; // Tür zum Tor
            Decor("garten_blumenkuebel", gate + inward * 1.6f + side * (deco.Randf() < 0.5f ? -2.6f : 2.6f), deco.RandfRange(0f, 360f));
            if (deco.Randf() < 0.6f)
                Decor(pc.Quarter == GardenLayout.Quarter.Vegetables ? "garten_schubkarre" : "garten_giesskanne",
                    c - inward * deco.RandfRange(-2f, 2f) + side * deco.RandfRange(-6f, 6f), deco.RandfRange(0f, 360f));
            switch (pc.Quarter)
            {
                case GardenLayout.Quarter.OldColony:
                    Place(Arbour(small: true, yaw), back + side * rng.RandfRange(-3f, 3f));
                    StatueGroup(rng, c + side * rng.RandfRange(-4f, 4f) - inward * 2f, rng.RandiRange(2, 4));
                    Place(Sprinkler(), c + side * rng.RandfRange(-5f, 5f) + inward * rng.RandfRange(-2f, 2f));
                    if (rng.Randf() < 0.4f) Place(Compost(), back - side * (r.Half.X > 10f ? 7f : 4f));
                    break;
                case GardenLayout.Quarter.Vegetables:
                    if (rng.Randf() < 0.6f) Place(Greenhouse(gateOnZ), back + side * rng.RandfRange(-4f, 4f));
                    Place(Scarecrow(), c + side * rng.RandfRange(-5f, 5f));
                    for (int k = 0; k < 2; k++) Place(Sprinkler(), c + side * (k == 0 ? -1f : 1f) * rng.RandfRange(4f, 8f) + inward * rng.RandfRange(-3f, 3f));
                    if (rng.Randf() < 0.5f) Place(FertilizerSack(), gate + inward * 3f + side * 3.5f);
                    break;
                default:
                    Place(Arbour(small: false, yaw), back + side * rng.RandfRange(-3f, 3f));
                    // Zwergenparade entlang des Zauns zum Weg, neben dem Tor.
                    int n = rng.RandiRange(3, 6);
                    for (int k = 0; k < n; k++) Place(GnomeStatue(rng), gate + inward * 2f + side * (4.5f + k * 1.2f) * (k % 2 == 0 ? 1f : -1f));
                    Place(Sprinkler(), c + side * rng.RandfRange(-5f, 5f));
                    if (rng.Randf() < 0.5f) Place(PicnicTable(!gateOnZ), c + inward * 2f + side * rng.RandfRange(-4f, 4f));
                    if (rng.Randf() < 0.35f) AddChild(Greybox.Cylinder(1.3f, 0.35f, PoolBlue, c - inward * 1.5f + side * 5f + new Vector3(0, 0.17f, 0)));
                    break;
            }
        }
    }

    private void StatueGroup(RandomNumberGenerator rng, Vector3 at, int n)
    {
        for (int k = 0; k < n; k++)
        {
            float a = k * Mathf.Tau / n + rng.RandfRange(0f, 0.5f);
            Place(GnomeStatue(rng), at + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 1.3f);
        }
    }

    /// <summary>Vereinsheim mit Biergarten am Start, Festwiese mit Zelt, Spielplatz, Teich mit Zwergen-Ausstellung, Kompost, Eingangstor.</summary>
    private void BuildGardenLandmarks(RandomNumberGenerator rng)
    {
        var club = new Vector3(GardenLayout.Clubhouse.X, 0, GardenLayout.Clubhouse.Y);
        Place(WithModel(Building(new Vector3(14f, 4f, 9f), Wall, new Color(0.55f, 0.2f, 0.15f), "VEREINSHEIM"), "garten_vereinsheim"), club);
        for (int k = 0; k < 3; k++)
        {
            Place(BeerBench(), club + new Vector3(-4f + k * 5f, 0, -9f));
            Place(Umbrella(UmbrellaColors[k % UmbrellaColors.Length]), club + new Vector3(-4f + k * 5f, 0, -11f));
        }
        // Fahnenmast (schwer, Anker) und Eingangstor über dem Hauptweg (Pfosten neben dem Weg).
        Place(BreakableProp.Create(CollisionTier.Heavy, new Vector3(0.25f, 8f, 0.25f), FencePost)
            .With(Greybox.Box(new Vector3(0.05f, 1.2f, 2f), GnomeRed, new Vector3(0, 7.3f, 1f))), club + new Vector3(9f, 0, -7f));
        for (int s = -1; s <= 1; s += 2)
            Place(BreakableProp.Create(CollisionTier.Heavy, new Vector3(0.6f, 4.2f, 0.6f), ArbourWood), new Vector3(s * (GardenLayout.MainRoadWidth / 2f + 1.2f), 0, 30f));
        AddChild(Greybox.Box(new Vector3(GardenLayout.MainRoadWidth + 3f, 0.7f, 0.5f), ArbourWood, new Vector3(0, 4.4f, 30f)));
        AddChild(new Label3D { Text = "KGV FROHSINN e.V.", FontSize = 72, PixelSize = 0.03f, OutlineSize = 12, Modulate = Paint, Position = new Vector3(0, 5.6f, 30f), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled });

        // Festwiese: großes Zelt (schwer, Anker), Bierbänke, Tanzboden.
        var fest = new Vector3(GardenLayout.FestTent.X, 0, GardenLayout.FestTent.Y);
        var tent = BreakableProp.Create(CollisionTier.Heavy, new Vector3(14f, 3f, 8f), TentWhite);
        tent.AddChild(new MeshInstance3D { Mesh = new PrismMesh { Size = new Vector3(14.6f, 2.4f, 8.6f), Material = Greybox.Mat(TentWhite) }, Position = new Vector3(0, 4.2f, 0) });
        tent.AddChild(Greybox.Box(new Vector3(14.7f, 0.5f, 8.7f), GnomeRed, new Vector3(0, 2.9f, 0)));
        tent.AddChild(new Label3D { Text = "SOMMERFEST", FontSize = 72, PixelSize = 0.03f, OutlineSize = 12, Modulate = Paint, Position = new Vector3(0, 6.6f, 0), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled });
        Place(WithModel(tent, "garten_festzelt"), fest);
        for (int row = 0; row < 2; row++)
            for (int k = -1; k <= 1; k++)
                Place(BeerBench(), fest + new Vector3(k * 5.5f, 0, 8f + row * 3.5f));
        AddChild(Greybox.Box(new Vector3(10f, 0.08f, 6f), Plank, fest + new Vector3(0, 0.04f, -9f)));

        // Spielplatz.
        var pg = new Vector3(GardenLayout.Playground.X, 0, GardenLayout.Playground.Y);
        AddChild(Greybox.Box(new Vector3(18f, 0.06f, 14f), LakeSand, pg + new Vector3(0, 0.03f, 0)));
        PlaygroundSet(pg);
        for (int k = 0; k < 4; k++) Place(Sprinkler(), pg + new Vector3(-12f + k * 8f, 0, 10f));

        // Teich: Zwergen-Ausstellung am Ufer, Seerosen, Hinweisschild.
        var pc = GardenLayout.PondCenter;
        var pr = GardenLayout.PondRadius;
        for (int k = 0; k < 10; k++)
        {
            float a = k * Mathf.Tau / 10f + 0.2f;
            var p = new Vector3(pc.X + Mathf.Cos(a) * (pr.X + 2.5f), 0, pc.Y + Mathf.Sin(a) * (pr.Y + 2.5f));
            if (GardenLayout.OnPath(new CVec2(p.X, p.Z), 1f)) continue;
            Place(GnomeStatue(rng), p);
        }
        for (int k = 0; k < 7; k++)
        {
            var p = new Vector3(pc.X + rng.RandfRange(-12f, 12f), 0.33f, pc.Y + rng.RandfRange(-9f, 9f));
            if (!GardenLayout.InPond(new CVec2(p.X, p.Z))) continue;
            AddChild(Greybox.Cylinder(0.9f, 0.04f, new Color(0.3f, 0.62f, 0.3f), p));
            AddChild(Greybox.Cylinder(0.2f, 0.12f, new Color(1f, 0.75f, 0.85f), p + new Vector3(0.2f, 0.06f, 0.1f)));
        }
        Place(BreakableProp.Create(CollisionTier.Heavy, new Vector3(0.3f, 2.2f, 0.3f), FencePost)
            .With(new Label3D { Text = "ANGELN VERBOTEN", FontSize = 56, PixelSize = 0.025f, OutlineSize = 10, Modulate = Paint, Position = new Vector3(0, 2.6f, 0), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled }),
            new Vector3(pc.X - pr.X - 3f, 0, pc.Y - pr.Y));

        foreach (var cp in GardenLayout.Compost)
        {
            var at = new Vector3(cp.X, 0, cp.Y);
            for (int k = -1; k <= 1; k++) Place(Compost(), at + new Vector3(k * 2.4f, 0, 0));
        }
    }

    /// <summary>Obstwiesen außerhalb des Rings: Apfelbäume im lockeren Raster (schwer, Greifhaken-Anker).</summary>
    private void BuildOrchard(RandomNumberGenerator rng)
    {
        float lo = GardenLayout.Ring + GardenLayout.RingWidth / 2f + 5f, hi = GardenLayout.Inner - 3f;
        for (float x = -hi; x <= hi; x += 12f)
            for (float z = -hi; z <= hi; z += 12f)
            {
                var q = new CVec2(x + rng.RandfRange(-2.5f, 2.5f), z + rng.RandfRange(-2.5f, 2.5f));
                if (Mathf.Max(Mathf.Abs(q.X), Mathf.Abs(q.Y)) < lo || rng.Randf() < 0.35f) continue;
                if (GardenLayout.OnPath(q, 3f) || GardenLayout.IsReserved(q)) continue;
                bool near = false;
                foreach (var d in GardenLayout.Depots) if (CVec2.Distance(q, d.Pos) < 6f) near = true;
                foreach (var c in GardenLayout.Compost) if (CVec2.Distance(q, c) < 7f) near = true;
                foreach (var h in GardenLayout.Hydrants) if (CVec2.Distance(q, h) < 4f) near = true;
                if (near) continue;
                Place(FruitTree(rng), new Vector3(q.X, 0, q.Y));
            }
    }

    // ---------- Bausteine ----------

    /// <summary>Blockbench-Modell mit eigener Skalierung je Achse (Hecken und Zäune sind verschieden lang).</summary>
    private static BreakableProp WithModelScaled(BreakableProp prop, string name, float yaw, Vector3 scale, Vector3 offset = default)
    {
        var m = Ps1Model.Load($"res://assets/modelle/{name}.glb");
        if (m == null) return prop;
        if (Ambience.SwayFor(name) is var sway and > 0f) Ambience.Sway(m, sway);
        foreach (var child in prop.GetChildren())
            if (child is MeshInstance3D mi) mi.Visible = false;
        m.RotationDegrees = new Vector3(0, yaw, 0);
        m.Scale = scale;
        m.Position = offset;
        prop.AddChild(m);
        return prop;
    }

    private static readonly string[] HedgeModels = { "garten_hecke", "garten_hecke_b", "garten_hecke_c" };

    /// <summary>
    /// Heckenstück (mittel): bremst, im Drift oder Turbo durchbrochen. Modell ist 5 m lang (längs X). Die Kollision
    /// bleibt ein gerader Block; Variante, Spiegelung, Höhe, Tiefe und ein kleiner Versatz kommen nur ins Modell.
    /// </summary>
    private static BreakableProp HedgeSegment(float length, bool alongX, RandomNumberGenerator look)
    {
        var size = alongX ? new Vector3(length, 1.8f, 1.1f) : new Vector3(1.1f, 1.8f, length);
        var prop = BreakableProp.Create(CollisionTier.Medium, size, HedgeGreen)
            .With(Greybox.Box(size + new Vector3(0.1f, 0f, 0.1f) with { Y = 0.25f }, HedgeTop, new Vector3(0, 1.85f, 0)));
        prop.Name = "Hecke";
        string model = HedgeModels[look.RandiRange(0, HedgeModels.Length - 1)];
        float yaw = (alongX ? 0f : 90f) + (look.Randf() < 0.5f ? 180f : 0f) + look.RandfRange(-1.5f, 1.5f);
        // Nicht ganz auf Stoß (0,97–1,0 der Länge): zwischen zwei Stücken bleibt mal ein Spalt, wie bei echten Pflanzen.
        var scale = new Vector3(length / 5f * look.RandfRange(0.97f, 1f), look.RandfRange(0.88f, 1.12f), look.RandfRange(0.92f, 1.08f));
        float across = look.RandfRange(-0.1f, 0.1f), shift = look.RandfRange(-0.1f, 0.1f);
        var offset = alongX ? new Vector3(shift, 0, across) : new Vector3(across, 0, shift);
        return WithModelScaled(prop, model, yaw, scale, offset);
    }

    /// <summary>Gartenzaun (leicht). Modell ist 5 m lang (längs X).</summary>
    private static BreakableProp GardenFence(float length, bool alongX)
    {
        var size = alongX ? new Vector3(length, 0.9f, 0.15f) : new Vector3(0.15f, 0.9f, length);
        return WithModelScaled(BreakableProp.Create(CollisionTier.Light, size, Picket), "garten_zaun", alongX ? 0f : 90f, new Vector3(length / 5f, 1f, 1f));
    }

    /// <summary>Gartenlaube: klein (Alte Kolonie, mittel) oder groß mit Veranda (Laubenpieper, schwer = Greifhaken-Anker).</summary>
    private static BreakableProp Arbour(bool small, float yaw)
    {
        var size = small ? new Vector3(3.6f, 2.6f, 3f) : new Vector3(4.6f, 3f, 3.6f);
        bool rotated = Mathf.Abs(Mathf.Sin(Mathf.DegToRad(yaw))) > 0.5f;
        if (rotated) size = new Vector3(size.Z, size.Y, size.X);
        var prop = BreakableProp.Create(small ? CollisionTier.Medium : CollisionTier.Heavy, size, ArbourWood);
        prop.AddChild(new MeshInstance3D { Mesh = new PrismMesh { Size = new Vector3(size.X + 0.6f, 1.2f, size.Z + 0.6f), Material = Greybox.Mat(ArbourRoof) }, Position = new Vector3(0, size.Y + 0.6f, 0) });
        prop.Name = "Laube";
        return WithModel(prop, small ? "garten_laube_klein" : "garten_laube", yaw);
    }

    private static BreakableProp GnomeStatue(RandomNumberGenerator rng)
    {
        var prop = BreakableProp.Create(CollisionTier.Light, new Vector3(0.6f, 0.95f, 0.6f), rng.Randf() < 0.5f ? GnomeBlue : GnomeRed, cylinder: true, kind: PropKind.GnomeStatue)
            .With(Greybox.Cylinder(0.3f, 0.45f, GnomeRed, new Vector3(0, 1.15f, 0), topRadius: 0.02f));
        return WithModel(prop, rng.Randf() < 0.5f ? "garten_zwergstatue" : "garten_zwergstatue_blau", rng.RandfRange(0f, 360f));
    }

    private static BreakableProp Sprinkler() =>
        WithModel(BreakableProp.Create(CollisionTier.Light, new Vector3(0.6f, 0.4f, 0.6f), SprinklerYellow, cylinder: true, kind: PropKind.Sprinkler)
            .With(Greybox.Box(new Vector3(1.2f, 0.08f, 0.12f), SprinklerYellow, new Vector3(0, 0.45f, 0))), "garten_rasensprenger");

    private static BreakableProp Hydrant() =>
        WithModel(BreakableProp.Create(CollisionTier.Medium, new Vector3(0.6f, 1.1f, 0.6f), HydrantRed, cylinder: true, kind: PropKind.Hydrant)
            .With(Greybox.Cylinder(0.32f, 0.2f, HydrantRed, new Vector3(0, 1.2f, 0))), "garten_hydrant");

    /// <summary>Düngersack: überfahren lädt ihn auf den Wagen (Platz frei), sonst platzt er zur Ätzwolke.</summary>
    private static BreakableProp FertilizerSack() =>
        WithModel(BreakableProp.Create(CollisionTier.Light, new Vector3(1.0f, 0.6f, 0.7f), FertilizerBag, kind: PropKind.Fertilizer), "garten_duenger");

    private static BreakableProp Greenhouse(bool gateOnZ)
    {
        var size = gateOnZ ? new Vector3(6f, 2.8f, 3.6f) : new Vector3(3.6f, 2.8f, 6f);
        var prop = BreakableProp.Create(CollisionTier.Medium, size, Glass);
        prop.Name = "Gewaechshaus";
        return WithModel(prop, "garten_gewaechshaus", gateOnZ ? 0f : 90f);
    }

    private static BreakableProp Scarecrow() =>
        WithModel(BreakableProp.Create(CollisionTier.Light, new Vector3(0.5f, 2.2f, 0.5f), Log)
            .With(Greybox.Box(new Vector3(1.8f, 0.2f, 0.2f), Log, new Vector3(0, 1.6f, 0))), "garten_vogelscheuche");

    private static BreakableProp Compost() =>
        WithModel(BreakableProp.Create(CollisionTier.Medium, new Vector3(2f, 1.1f, 2f), CompostBrown), "garten_kompost");

    private static BreakableProp FruitTree(RandomNumberGenerator rng)
    {
        float h = rng.RandfRange(4.5f, 6f);
        var tree = BreakableProp.Create(CollisionTier.Heavy, new Vector3(0.6f, h, 0.6f), Log, cylinder: true);
        tree.GetChild<MeshInstance3D>(0).Visible = false;
        tree.AddChild(Greybox.Cylinder(0.25f, h * 0.5f, Log, new Vector3(0, h * 0.25f, 0)));
        tree.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 2.2f, Height = 3.4f, RadialSegments = 8, Rings = 4, Material = Greybox.Mat(AppleTree) }, Position = new Vector3(0, h * 0.7f, 0) });
        tree.Name = "Obstbaum";
        return WithModel(tree, "garten_obstbaum", rng.RandfRange(0f, 360f), h / 5f);
    }
}
