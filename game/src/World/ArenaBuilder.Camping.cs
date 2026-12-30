using Godot;
using ZweiAmSteuer.Core.World;
using CVec2 = System.Numerics.Vector2;

namespace ZweiAmSteuer.World;

/// <summary>
/// Campingplatz (Biom 2, GDD 10.2, Paket C-38), überarbeitet am 07.12.2026 nach dem Vorbild des Strands: erkennbare
/// Viertel statt Einheits-Raster (<see cref="CampingLayout"/>), Stellplatz-Gruppen mit freiem Rasen dazwischen, wenige
/// klare Gassen, Waldrand im Westen, Badesee im Osten, Rezeption und Platzladen am Start. Wurfgegenstände liegen an
/// festen Lagerplätzen (Gastausch, Holzlager, Grillplatz) und kommen per Abwurf nach. Interaktiv wie bisher:
/// Propangas-Flaschen (Kettenreaktion), Dixi-Klos (Stinkwolke), ausgebrannte Wohnwagen (schwer, Greifhaken-Anker).
/// Wohnwagen, Zelte, Dixi-Klos und Tannen sind Blockbench-Modelle (<c>tools/blockbench/camping_modelle.py</c>).
/// </summary>
public partial class ArenaBuilder
{
    private static readonly Color Grass = new(0.42f, 0.62f, 0.3f);
    private static readonly Color GrassLight = new(0.48f, 0.68f, 0.34f);
    private static readonly Color GrassDark = new(0.36f, 0.55f, 0.26f);
    private static readonly Color ForestFloor = new(0.27f, 0.4f, 0.2f);
    private static readonly Color Gravel = new(0.62f, 0.58f, 0.5f);
    private static readonly Color GravelEdge = new(0.5f, 0.47f, 0.4f);
    private static readonly Color LakeSand = new(0.88f, 0.78f, 0.55f);
    private static readonly Color LakeWater = new(0.2f, 0.58f, 0.68f);
    private static readonly Color CaravanWhite = new(0.94f, 0.92f, 0.84f);
    private static readonly Color CaravanStripe = new(0.3f, 0.55f, 0.85f);
    private static readonly Color CaravanBurnt = new(0.18f, 0.17f, 0.17f);
    private static readonly Color Rust = new(0.45f, 0.25f, 0.15f);
    private static readonly Color[] TentColors = { new(0.95f, 0.55f, 0.15f), new(0.2f, 0.65f, 0.35f), new(0.85f, 0.25f, 0.3f), new(0.3f, 0.45f, 0.85f) };
    private static readonly string[] TentModels = { "camping_zelt_orange", "camping_zelt_gruen", "camping_zelt_rot", "camping_zelt_blau" };
    private static readonly string[] AwningNames = { "blau", "orange", "gruen", "beige" }; // Blockbench-Varianten zu AwningColors
    private static readonly Color[] AwningColors = { new(0.3f, 0.55f, 0.85f), new(0.95f, 0.55f, 0.15f), new(0.2f, 0.6f, 0.4f), new(0.9f, 0.85f, 0.75f) };
    private static readonly Color Table = new(0.55f, 0.38f, 0.22f);
    private static readonly Color PropaneGrey = new(0.75f, 0.77f, 0.8f);
    private static readonly Color PropaneRed = new(0.85f, 0.2f, 0.15f);
    private static readonly Color ToiletBlue = new(0.15f, 0.4f, 0.85f);
    private static readonly Color ToiletRoof = new(0.92f, 0.92f, 0.95f);
    private static readonly Color FencePost = new(0.6f, 0.45f, 0.3f);
    private static readonly Color Picket = new(0.95f, 0.95f, 0.9f);
    private static readonly Color Log = new(0.5f, 0.33f, 0.2f);
    private static readonly Color Stone = new(0.55f, 0.55f, 0.58f);
    private static readonly Color Fire = new(1f, 0.55f, 0.1f);
    private static readonly Color Fir = new(0.18f, 0.4f, 0.2f);
    private static readonly Color Roof = new(0.6f, 0.25f, 0.2f);
    private static readonly Color Wall = new(0.92f, 0.88f, 0.78f);
    private static readonly Color PlayRed = new(0.9f, 0.25f, 0.2f);
    private static readonly Color PlayYellow = new(1f, 0.82f, 0.15f);
    private static readonly Color PoolBlue = new(0.4f, 0.75f, 0.95f);

    // ---------- Boden ----------

    private void BuildCampingGround()
    {
        var ground = new StaticBody3D { Name = "Ground", CollisionLayer = PhysicsLayers.World, CollisionMask = 0 };
        float size = ArenaSize + 40f;
        ground.AddChild(Greybox.Box(new Vector3(size, 1f, size), Grass, new Vector3(0, -0.5f, 0)));
        ground.AddChild(Greybox.BoxShape(new Vector3(size, 1f, size), new Vector3(0, -0.5f, 0)));
        AddChild(ground);

        // Rasenflecken in zwei Tönen statt Rasterlinien (wie der Sand am Strand): Tempo bleibt lesbar.
        var rng = new RandomNumberGenerator { Seed = Seed + 11 };
        for (int i = 0; i < 120; i++)
        {
            float x = rng.RandfRange(CampingLayout.ForestX, Half), z = rng.RandfRange(-Half, Half);
            var patch = Greybox.Cylinder(rng.RandfRange(2.5f, 7f), 0.02f, rng.Randf() < 0.5f ? GrassLight : GrassDark, new Vector3(x, 0.01f + i * 0.0001f, z));
            patch.Scale = new Vector3(1f, 1f, rng.RandfRange(0.5f, 1.4f));
            patch.RotationDegrees = new Vector3(0, rng.RandfRange(0f, 180f), 0);
            AddChild(patch);
        }

        // Waldboden im Westen.
        float fw = Half + 20f + CampingLayout.ForestX;
        AddChild(Greybox.Box(new Vector3(-fw, 0.03f, size), ForestFloor, new Vector3((CampingLayout.ForestX - Half - 20f) / 2f, 0.015f, 0)));

        // Gassen aus Kies mit dunklerem Rand.
        foreach (var l in CampingLayout.Lanes)
        {
            float len = l.To - l.From, mid = (l.From + l.To) / 2f, w = l.HalfWidth * 2f;
            var size3 = l.AlongZ ? new Vector3(w, 0.04f, len) : new Vector3(len, 0.045f, w);
            var at = l.AlongZ ? new Vector3(l.Center, 0.02f, mid) : new Vector3(mid, 0.022f, l.Center);
            AddChild(Greybox.Box(size3 + (l.AlongZ ? new Vector3(0.8f, 0, 0) : new Vector3(0, 0, 0.8f)), GravelEdge, at - new Vector3(0, 0.012f, 0))); // tiefer, sonst flimmern die Muster gegeneinander
            AddChild(Greybox.Box(size3, Gravel, at));
        }

        // Badesee: Liegewiese (Sand), Wasser als flache Ellipsen (eine Farbe: überlagerte Ellipsen flimmern mit dem PS1-Shader).
        var lc = CampingLayout.LakeCenter;
        var lr = CampingLayout.LakeRadius;
        AddChild(Ellipse(lr.X + CampingLayout.LakeBeach, lr.Y + CampingLayout.LakeBeach, LakeSand, new Vector3(lc.X, 0.12f, lc.Y), unshaded: false));
        AddChild(Ellipse(lr.X, lr.Y, LakeWater, new Vector3(lc.X, 0.3f, lc.Y), unshaded: true));
        // Badesteg aus Bohlen.
        float jx = CampingLayout.JettyStartX;
        AddChild(Greybox.Box(new Vector3(26f, 0.3f, CampingLayout.JettyHalfWidth * 2f), Plank, new Vector3(jx + 13f, 0.3f, CampingLayout.JettyZ)));
        for (float x = jx + 0.8f; x < jx + 26f; x += 1.3f)
            AddChild(Greybox.Box(new Vector3(0.1f, 0.32f, CampingLayout.JettyHalfWidth * 2f), PlankDark, new Vector3(x, 0.31f, CampingLayout.JettyZ)));
    }

    /// <summary>
    /// Flache Ellipse aus konzentrischen Ringen (statt Zylinder-Fächer): lange, spitze Dreiecke zum Mittelpunkt flimmern
    /// mit dem PS1-Shader in der Ferne.
    /// </summary>
    private static MeshInstance3D Ellipse(float rx, float rz, Color c, Vector3 pos, bool unshaded)
    {
        const int segments = 48, rings = 8;
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        st.SetNormal(Vector3.Up);
        Vector3 P(int ring, int seg)
        {
            float r = ring / (float)rings, a = seg * Mathf.Tau / segments;
            return new Vector3(Mathf.Cos(a) * rx * r, 0, Mathf.Sin(a) * rz * r);
        }
        for (int ring = 0; ring < rings; ring++)
            for (int seg = 0; seg < segments; seg++)
            {
                var a0 = P(ring, seg); var a1 = P(ring, seg + 1); var b0 = P(ring + 1, seg); var b1 = P(ring + 1, seg + 1);
                st.AddVertex(a0); st.AddVertex(b0); st.AddVertex(b1);
                if (ring > 0) { st.AddVertex(a0); st.AddVertex(b1); st.AddVertex(a1); } // innen nur ein Dreieck je Segment
            }
        var mesh = st.Commit();
        mesh.SurfaceSetMaterial(0, Greybox.Mat(c, unshaded));
        return new MeshInstance3D { Mesh = mesh, Position = pos };
    }

    // ---------- Props ----------

    private void BuildCampingProps(RandomNumberGenerator rng)
    {
        BuildForest(rng);
        BuildGroups(rng);
        BuildCampLandmarks(rng);
        BuildLake(rng);
        BuildLanterns();
        BuildDepots(rng, CampingLayout.Depots);
    }

    /// <summary>Waldrand: Tannen im lockeren Raster, Waldwege (Verlängerung der Quergassen) bleiben frei.</summary>
    private void BuildForest(RandomNumberGenerator rng)
    {
        for (float z = -Half + 14f; z < Half - 14f; z += 7f)
            for (float x = -Half + 14f; x <= CampingLayout.ForestX + 1f; x += 7f)
            {
                var p = new Vector3(x + rng.RandfRange(-2f, 2f), 0, z + rng.RandfRange(-2f, 2f));
                var q = new CVec2(p.X, p.Z);
                if (rng.Randf() < 0.25f || CampingLayout.OnLane(q, 2.5f)) continue;
                bool nearPile = false;
                foreach (var w in CampingLayout.WoodPiles) if (q.X > w.X - 12f && CVec2.Distance(q, w) < 8f) nearPile = true;
                foreach (var d in CampingLayout.Depots) if (CVec2.Distance(q, d.Pos) < 5f) nearPile = true;
                if (nearPile) continue;
                Place(FirTree(rng), p);
            }
    }

    /// <summary>Stellplatz-Gruppen je nach Viertel; dazwischen bleibt Rasen frei.</summary>
    private void BuildGroups(RandomNumberGenerator rng)
    {
        foreach (var c in CampingLayout.GroupCenters())
        {
            var at = new Vector3(c.X, 0, c.Y);
            bool alongX = rng.Randf() < 0.5f;
            switch (CampingLayout.QuarterOf(c))
            {
                case CampingLayout.Quarter.Seasonal: SeasonalPlot(rng, at, alongX); break;
                case CampingLayout.Quarter.TentMeadow: TentCircle(rng, at); break;
                case CampingLayout.Quarter.BurntCorner: BurntPlot(rng, at, alongX); break;
                default: FamilyPlot(rng, at, alongX); break;
            }
        }
    }

    /// <summary>Dauercamper: Wohnwagen mit Vorzelt, weißer Gartenzaun, Tisch, oft zwei Gasflaschen.</summary>
    private void SeasonalPlot(RandomNumberGenerator rng, Vector3 at, bool alongX)
    {
        var side = alongX ? new Vector3(0, 0, 1f) : new Vector3(1f, 0, 0);
        var along = alongX ? new Vector3(1f, 0, 0) : new Vector3(0, 0, 1f);
        float s = rng.Randf() < 0.5f ? -1f : 1f;
        Place(Caravan(alongX, burnt: false), at - side * s * 1.5f);
        var awningSize = alongX ? new Vector3(4.5f, 2.2f, 2.6f) : new Vector3(2.6f, 2.2f, 4.5f);
        int awning = rng.RandiRange(0, AwningColors.Length - 1);
        // Tür des Vorzelts zeigt vom Wohnwagen weg (Modell-Vorderseite ist -Z).
        float awningYaw = alongX ? (s > 0f ? 180f : 0f) : (s > 0f ? -90f : 90f);
        Place(WithModel(BreakableProp.Create(CollisionTier.Light, awningSize, AwningColors[awning]), $"camping_vorzelt_{AwningNames[awning]}", awningYaw), at + side * s * 1.4f);
        Place(PicnicTable(alongX), at + side * s * 4.2f + along * 1.5f);
        // Gartenzaun vor dem Vorzelt mit Tor-Lücke.
        for (int k = -3; k <= 3; k++)
        {
            if (k == 0) continue;
            var size = alongX ? new Vector3(1.4f, 0.8f, 0.15f) : new Vector3(0.15f, 0.8f, 1.4f);
            Place(WithModel(BreakableProp.Create(CollisionTier.Light, size, Picket), "camping_gartenzaun", alongX ? 0f : 90f), at + side * s * 5.3f + along * (k * 1.5f));
        }
        if (rng.Randf() < 0.4f) PropaneGroup(rng, at - along * 4.2f + side * s * 2.5f, 2);
    }

    /// <summary>Zeltwiese: drei bis vier Zelte im Kreis um ein Lagerfeuer, Baumstamm zum Sitzen.</summary>
    private void TentCircle(RandomNumberGenerator rng, Vector3 at)
    {
        CampFire(at);
        int tents = rng.RandiRange(3, 4);
        float a0 = rng.RandfRange(0f, Mathf.Tau);
        for (int t = 0; t < tents; t++)
        {
            float a = a0 + t * Mathf.Tau / tents;
            var p = at + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 4.6f;
            Place(Tent(rng.RandiRange(0, TentColors.Length - 1), -Mathf.RadToDeg(a) - 90f), p);
        }
        float b = a0 + Mathf.Tau / tents / 2f;
        var log = WithModel(BreakableProp.Create(CollisionTier.Light, new Vector3(2.2f, 0.5f, 0.5f), Log, cylinder: false), "camping_baumstamm");
        log.RotationDegrees = new Vector3(0, -Mathf.RadToDeg(b), 0);
        Place(log, at + new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * 2.6f);
    }

    /// <summary>Brandecke: ausgebrannter Wohnwagen (Anker) mit Trümmern, sonst Wohnmobil mit Tisch.</summary>
    private void BurntPlot(RandomNumberGenerator rng, Vector3 at, bool alongX)
    {
        var side = alongX ? new Vector3(0, 0, 1f) : new Vector3(1f, 0, 0);
        if (rng.Randf() < 0.55f)
        {
            Place(Caravan(alongX, burnt: true), at);
            for (int k = 0; k < 3; k++)
                Place(BreakableProp.Create(CollisionTier.Light, new Vector3(rng.RandfRange(0.6f, 1.2f), 0.4f, rng.RandfRange(0.6f, 1.2f)), Rust),
                    at + side * rng.RandfRange(2.8f, 4.5f) * (k % 2 == 0 ? 1f : -1f) + new Vector3(rng.RandfRange(-2f, 2f), 0, rng.RandfRange(-2f, 2f)) * 0.5f);
            if (rng.Randf() < 0.35f) PropaneGroup(rng, at - side * 4.5f, 2);
        }
        else
        {
            Place(Motorhome(alongX, rng), at);
            Place(PicnicTable(alongX), at + side * 4f);
        }
    }

    /// <summary>Familien: Wohnwagen, Kinderzelt, Planschbecken, Wäscheleine.</summary>
    private void FamilyPlot(RandomNumberGenerator rng, Vector3 at, bool alongX)
    {
        var side = alongX ? new Vector3(0, 0, 1f) : new Vector3(1f, 0, 0);
        var along = alongX ? new Vector3(1f, 0, 0) : new Vector3(0, 0, 1f);
        Place(Caravan(alongX, burnt: false), at - side * 2f);
        Place(Tent(rng.RandiRange(0, TentColors.Length - 1), alongX ? 0f : 90f), at + side * 3f + along * 2.5f);
        AddChild(Greybox.Cylinder(1.3f, 0.35f, PoolBlue, at + side * 3.2f - along * 2.6f + new Vector3(0, 0.17f, 0)));
        for (int k = -1; k <= 1; k += 2)
            Place(BreakableProp.Create(CollisionTier.Light, new Vector3(0.15f, 1.8f, 0.15f), FencePost), at - side * 5f + along * (k * 2.5f));
        if (!Decor("camping_waescheleine", at - side * 5f, alongX ? 0f : 90f))
            AddChild(Greybox.Box(alongX ? new Vector3(5f, 0.03f, 0.03f) : new Vector3(0.03f, 0.03f, 5f), Colors.White, at - side * 5f + new Vector3(0, 1.7f, 0)));
        if (rng.Randf() < 0.5f) Place(PicnicTable(alongX), at + side * 4.5f - along * 0.5f);
    }

    /// <summary>Rezeption mit Schranke, Platzladen, Waschhäuser, Spielplatz, Grillplatz, Dixi-Reihen, Holzlager.</summary>
    private void BuildCampLandmarks(RandomNumberGenerator rng)
    {
        var rec = CampingLayout.Reception;
        Place(Building(new Vector3(12f, 4f, 8f), Wall, Roof, "REZEPTION"), new Vector3(rec.X, 0, rec.Y));
        // Schranke quer über die Hauptstraße südlich vom Start: leicht, man fährt sie einfach um.
        Place(BreakableProp.Create(CollisionTier.Light, new Vector3(CampingLayout.MainRoadWidth - 2f, 0.25f, 0.25f), PropaneRed)
            .With(Greybox.Box(new Vector3(1.2f, 0.27f, 0.27f), Colors.White, new Vector3(-3f, 0, 0)))
            .With(Greybox.Box(new Vector3(1.2f, 0.27f, 0.27f), Colors.White, new Vector3(3f, 0, 0))), new Vector3(0, 1f, 40f));
        Place(BreakableProp.Create(CollisionTier.Heavy, new Vector3(0.5f, 1.2f, 0.5f), PropaneRed), new Vector3(-CampingLayout.MainRoadWidth / 2f + 0.3f, 0, 40f));

        var shop = CampingLayout.Shop;
        Place(Building(new Vector3(12f, 4f, 8f), new Color(0.95f, 0.85f, 0.6f), new Color(0.2f, 0.45f, 0.3f), "PLATZLADEN"), new Vector3(shop.X, 0, shop.Y));
        foreach (var w in CampingLayout.WashHouses)
            Place(Building(new Vector3(16f, 3.6f, 9f), Wall, new Color(0.3f, 0.45f, 0.7f), "WASCHHAUS"), new Vector3(w.X, 0, w.Y));

        // Spielplatz: Sandkasten, Schaukelgerüst (schwer, Anker), Rutsche, Wippe.
        var pg = new Vector3(CampingLayout.Playground.X, 0, CampingLayout.Playground.Y);
        AddChild(Greybox.Box(new Vector3(18f, 0.05f, 14f), LakeSand, pg + new Vector3(0, 0.025f, 0)));
        PlaygroundSet(pg);

        // Grillplatz: großer Grill, Feuerstelle, Bierbänke.
        var bbq = new Vector3(CampingLayout.BarbecueSite.X, 0, CampingLayout.BarbecueSite.Y);
        CampFire(bbq);
        Place(BreakableProp.Create(CollisionTier.Medium, new Vector3(2.4f, 1f, 1f), Lantern).With(Greybox.Box(new Vector3(2.2f, 0.1f, 0.8f), Fire, new Vector3(0, 1.05f, 0))), bbq + new Vector3(0, 0, -5f));
        for (int k = -1; k <= 1; k += 2)
        {
            Place(BreakableProp.Create(CollisionTier.Light, new Vector3(4f, 0.8f, 0.8f), Table), bbq + new Vector3(k * 4.5f, 0, 3.5f));
            Place(BreakableProp.Create(CollisionTier.Light, new Vector3(4f, 0.45f, 0.35f), Table), bbq + new Vector3(k * 4.5f, 0, 2.5f));
            Place(BreakableProp.Create(CollisionTier.Light, new Vector3(4f, 0.45f, 0.35f), Table), bbq + new Vector3(k * 4.5f, 0, 4.5f));
        }

        foreach (var t in CampingLayout.ToiletRows)
            for (int k = -1; k <= 1; k++)
                Place(Toilet(), new Vector3(t.X + k * 1.9f, 0, t.Y));

        foreach (var w in CampingLayout.WoodPiles)
        {
            var at = new Vector3(w.X, 0, w.Y);
            for (int row = 0; row < 3; row++)
            {
                var log = BreakableProp.Create(CollisionTier.Medium, new Vector3(0.7f, 0.7f, 5f), Log, cylinder: false);
                Place(log, at + new Vector3(-1f + row * 0.9f, 0, 0));
            }
            Place(Booth(rng), at + new Vector3(-4f, 0, 0));
        }
    }

    /// <summary>Badesee: Tretboote, Sonnenschirme auf der Liegewiese, Schild am Steg.</summary>
    private void BuildLake(RandomNumberGenerator rng)
    {
        var lc = CampingLayout.LakeCenter;
        for (int i = 0; i < 5; i++)
        {
            var p = new Vector3(lc.X - 14f + rng.RandfRange(-6f, 10f), 0, lc.Y - 40f + i * 18f);
            if (!CampingLayout.InLake(new CVec2(p.X, p.Z))) continue;
            Place(Boat(BoatColors[i % BoatColors.Length], rng.RandfRange(0f, 360f), bob: true), p);
        }
        for (int i = 0; i < 4; i++)
        {
            float a = Mathf.Pi * (0.62f + i * 0.13f);
            var p = new Vector3(lc.X + Mathf.Cos(a) * (CampingLayout.LakeRadius.X + 4f), 0, lc.Y + Mathf.Sin(a) * (CampingLayout.LakeRadius.Y + 4f));
            if (CampingLayout.OnLane(new CVec2(p.X, p.Z), 1f)) continue;
            Place(Umbrella(UmbrellaColors[i % UmbrellaColors.Length]), p);
        }
        float jx = CampingLayout.JettyStartX;
        Place(BreakableProp.Create(CollisionTier.Heavy, new Vector3(0.3f, 2.2f, 0.3f), FencePost)
            .With(new Label3D { Text = "BADESEE", FontSize = 64, PixelSize = 0.025f, OutlineSize = 10, Modulate = Paint, Position = new Vector3(0, 2.6f, 0), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled }),
            new Vector3(jx - 2f, 0, CampingLayout.JettyZ + CampingLayout.JettyHalfWidth + 1f));
    }

    /// <summary>Laternen an den Kreuzungen (schwer, Greifhaken-Anker): zeigen von weitem, wo Gassen sich treffen.</summary>
    private void BuildLanterns()
    {
        float[] xs = { -100f, -50f, 0f, 50f, CampingLayout.ShoreRoadX };
        float[] zs = { -100f, -50f, 0f, 50f, 100f };
        foreach (float x in xs)
            foreach (float z in zs)
            {
                var c = new CVec2(x, z);
                if (!CampingLayout.OnLane(c)) continue;
                var p = new Vector3(x + (x == 0f ? 9f : 5f), 0, z + (z == 0f ? 9f : 5f));
                var q = new CVec2(p.X, p.Z);
                if (CampingLayout.IsReserved(q) || CampingLayout.OnLane(q) || CampingLayout.AtLake(q)) continue;
                Place(BreakableProp.Create(CollisionTier.Heavy, new Vector3(0.3f, 3.6f, 0.3f), Lantern, cylinder: true)
                    .With(Greybox.Cylinder(0.4f, 0.45f, LanternLight, new Vector3(0, 3.7f, 0))), p);
                Glow(p + new Vector3(0, 3.6f, 0), WarmLight, 12f);
            }
    }

    // ---------- Bausteine ----------

    private void PropaneGroup(RandomNumberGenerator rng, Vector3 at, int max = 3)
    {
        int n = rng.RandiRange(1, max);
        for (int k = 0; k < n; k++) Place(Propane(), at + new Vector3(k * 0.9f, 0, (k % 2) * 0.7f));
    }

    private void CampFire(Vector3 at)
    {
        Glow(at + new Vector3(0, 1.2f, 0), FireLight, 10f);
        AddChild(Ambience.Smoke(at + new Vector3(0, 0.8f, 0)));
        AddChild(Ambience.Embers(at + new Vector3(0, 0.4f, 0), new Vector3(0.4f, 0.1f, 0.4f), 6));
        if (Decor("camping_lagerfeuer", at, 0f)) return;
        for (int k = 0; k < 8; k++)
        {
            float a = k * Mathf.Tau / 8f;
            AddChild(Greybox.Box(new Vector3(0.45f, 0.3f, 0.45f), Stone, at + new Vector3(Mathf.Cos(a) * 1.1f, 0.15f, Mathf.Sin(a) * 1.1f)));
        }
        AddChild(Greybox.Cylinder(0.5f, 0.6f, Fire, at + new Vector3(0, 0.3f, 0), topRadius: 0.05f));
    }

    private static BreakableProp Building(Vector3 size, Color wall, Color roof, string sign)
    {
        var b = BreakableProp.Create(CollisionTier.Heavy, size, wall);
        b.AddChild(Greybox.Box(new Vector3(size.X + 1f, 0.5f, size.Z + 1f), roof, new Vector3(0, size.Y + 0.25f, 0)));
        for (float x = -size.X / 2f + 2f; x < size.X / 2f - 1f; x += 3f)
            b.AddChild(Greybox.Box(new Vector3(1.4f, 1.2f, 0.1f), WindowDark, new Vector3(x, 2.2f, -size.Z / 2f - 0.02f)));
        b.AddChild(new Label3D { Text = sign, FontSize = 72, PixelSize = 0.03f, OutlineSize = 12, Modulate = Paint, Position = new Vector3(0, size.Y + 1.4f, 0), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled });
        return b;
    }

    private static BreakableProp Caravan(bool alongX, bool burnt)
    {
        var size = alongX ? new Vector3(6f, 2.6f, 2.4f) : new Vector3(2.4f, 2.6f, 6f);
        // Intakt: mittel (zerbricht beim Rammen mit Tempo). Ausgebrannt: schwer, Greifhaken-Anker (GDD 10.2).
        var prop = BreakableProp.Create(burnt ? CollisionTier.Heavy : CollisionTier.Medium, size, burnt ? CaravanBurnt : CaravanWhite);
        if (burnt) prop.Name = "WohnwagenAusgebrannt";
        var stripe = alongX ? new Vector3(6.05f, 0.35f, 2.45f) : new Vector3(2.45f, 0.35f, 6.05f);
        prop.AddChild(Greybox.Box(stripe, burnt ? Rust : CaravanStripe, new Vector3(0, 1.3f, 0)));
        return WithModel(prop, burnt ? "camping_wohnwagen_ausgebrannt" : "camping_wohnwagen", alongX ? 0f : 90f);
    }

    private static BreakableProp Motorhome(bool alongX, RandomNumberGenerator rng)
    {
        var size = alongX ? new Vector3(7f, 3f, 2.5f) : new Vector3(2.5f, 3f, 7f);
        var prop = BreakableProp.Create(CollisionTier.Medium, size, CaravanWhite);
        var cab = alongX ? new Vector3(1.2f, 0.9f, 2.52f) : new Vector3(2.52f, 0.9f, 1.2f);
        prop.AddChild(Greybox.Box(cab, WindowDark, (alongX ? new Vector3(3f, 0, 0) : new Vector3(0, 0, 3f)) + new Vector3(0, 1.9f, 0)));
        var stripe = alongX ? new Vector3(7.05f, 0.3f, 2.55f) : new Vector3(2.55f, 0.3f, 7.05f);
        int color = rng.RandiRange(0, 2);
        prop.AddChild(Greybox.Box(stripe, AwningColors[color], new Vector3(0, 1.1f, 0)));
        return WithModel(prop, $"camping_wohnmobil_{AwningNames[color]}", alongX ? 0f : -90f); // Fahrerhaus bei +X bzw. +Z
    }

    /// <summary>Zelt mit Eingang in Richtung <paramref name="yaw"/>; Kollision als flache Box (leicht).</summary>
    private static BreakableProp Tent(int color, float yaw)
    {
        var c = TentColors[color];
        var prop = BreakableProp.Create(CollisionTier.Light, new Vector3(2.6f, 1.6f, 2.6f), c);
        prop.GetChild<MeshInstance3D>(0).Visible = false;
        prop.AddChild(new MeshInstance3D
        {
            Mesh = new PrismMesh { Size = new Vector3(2.6f, 1.6f, 2.6f), Material = Greybox.Mat(c) },
            Position = new Vector3(0, 0.8f, 0),
        });
        return WithModel(prop, TentModels[color], yaw);
    }

    private static BreakableProp FirTree(RandomNumberGenerator rng)
    {
        float h = rng.RandfRange(6f, 9f);
        var tree = BreakableProp.Create(CollisionTier.Heavy, new Vector3(0.6f, h, 0.6f), Log, cylinder: true);
        tree.GetChild<MeshInstance3D>(0).Visible = false;
        tree.AddChild(Greybox.Cylinder(0.25f, h * 0.35f, Log, new Vector3(0, h * 0.175f, 0)));
        for (int k = 0; k < 3; k++)
            tree.AddChild(Greybox.Cylinder(2.2f - k * 0.6f, h * 0.35f, Fir, new Vector3(0, h * (0.3f + k * 0.22f), 0), topRadius: 0.2f));
        return WithModel(tree, "camping_tanne", rng.RandfRange(0f, 360f), h / 8f);
    }

    private static BreakableProp PicnicTable(bool alongX)
    {
        var size = alongX ? new Vector3(2.2f, 0.8f, 1.2f) : new Vector3(1.2f, 0.8f, 2.2f);
        return WithModel(BreakableProp.Create(CollisionTier.Light, size, Table), "camping_picknicktisch", alongX ? 0f : 90f);
    }

    private static BreakableProp Propane() =>
        WithModel(BreakableProp.Create(CollisionTier.Light, new Vector3(0.6f, 1.1f, 0.6f), PropaneGrey, cylinder: true, explosive: true, kind: PropKind.Propane)
            .With(Greybox.Cylinder(0.2f, 0.2f, PropaneRed, new Vector3(0, 1.2f, 0))), "camping_gasflasche");

    private static BreakableProp Toilet() =>
        WithModel(BreakableProp.Create(CollisionTier.Medium, new Vector3(1.4f, 2.4f, 1.4f), ToiletBlue, kind: PropKind.Toilet)
            .With(Greybox.Box(new Vector3(1.5f, 0.15f, 1.5f), ToiletRoof, new Vector3(0, 2.45f, 0))), "camping_dixi");
}
