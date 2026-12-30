using Godot;
using ZweiAmSteuer.Core.World;
using CVec2 = System.Numerics.Vector2;

namespace ZweiAmSteuer.World;

/// <summary>
/// Vulkan-Freizeitpark „Vulkania“ (Biom 5, Finale, GDD 10.2), gebaut am 07.12.2026 nach dem Vorbild der anderen Biome
/// (<see cref="VolcanoLayout"/>): Vulkan im Nordosten, Lava-Bäche (HP-Verlust, Stoßstange fängt Feuer) mit Steinbrücken
/// und Achterbahn-Dämmen samt Booster-Pads, Achterbahn-Land, Kirmes mit Lavasee, Dino-Land. Interaktiv: Magma-Fässer
/// (Feuer-Rammbock), Booster-Pads, Riesen-Maskottchen-Piñatas (Chaotische Sonderkarte). Modelle aus
/// <c>tools/blockbench/vulkan_modelle.py</c>.
/// </summary>
public partial class ArenaBuilder
{
    private static readonly Color Basalt = new(0.3f, 0.27f, 0.27f);
    private static readonly Color Ash = new(0.4f, 0.37f, 0.36f);
    private static readonly Color ParkPath = new(0.62f, 0.52f, 0.45f);
    private static readonly Color ParkPathEdge = new(0.45f, 0.36f, 0.32f);
    private static readonly Color LavaOrange = new(1f, 0.45f, 0.08f);
    private static readonly Color LavaYellow = new(1f, 0.8f, 0.2f);
    private static readonly Color LavaCrust = new(0.35f, 0.12f, 0.06f);
    private static readonly Color VolcanoBrown = new(0.32f, 0.22f, 0.2f);
    internal static readonly Color RailRed = new(0.8f, 0.2f, 0.25f);
    private static readonly Color RailDeck = new(0.45f, 0.42f, 0.45f);
    private static readonly Color BoosterBlue = new(0.25f, 0.75f, 1f);
    internal static readonly Color MagmaOrange = new(0.95f, 0.35f, 0.08f);
    internal static readonly Color PinataPink = new(1f, 0.45f, 0.7f);
    internal static readonly Color DinoGreen = new(0.35f, 0.6f, 0.3f);
    private static readonly Color StallStripe = new(1f, 0.85f, 0.2f);

    // ---------- Boden ----------

    private void BuildVolcanoGround()
    {
        var ground = new StaticBody3D { Name = "Ground", CollisionLayer = PhysicsLayers.World, CollisionMask = 0 };
        float size = ArenaSize + 40f;
        ground.AddChild(Greybox.Box(new Vector3(size, 1f, size), Basalt, new Vector3(0, -0.5f, 0)));
        ground.AddChild(Greybox.BoxShape(new Vector3(size, 1f, size), new Vector3(0, -0.5f, 0)));
        AddChild(ground);

        // Vulkanasche um den Berg (bremst leicht), Rasenflecken im Park.
        var v = VolcanoLayout.Volcano;
        var rng = new RandomNumberGenerator { Seed = Seed + 17 };
        // Flecken überlappen nicht (überlagerte Flächen flimmern mit dem PS1-Shader).
        var patches = new System.Collections.Generic.List<(CVec2 P, float R)>();
        // Asche als Flecken neben den Wegen (eine große Fläche läge zu dicht unter den Wegen und flimmert).
        for (int i = 0; i < 160; i++)
        {
            float a = rng.RandfRange(0f, Mathf.Tau), r = rng.RandfRange(VolcanoLayout.VolcanoRadius - 2f, VolcanoLayout.AshRadius - 3f);
            var p = v + new CVec2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            float pr = rng.RandfRange(3f, 5f);
            if (VolcanoLayout.OnPath(p, 5f) || VolcanoLayout.NearLava(p, 4f) || VolcanoLayout.OnRail(p, 4f) || !FreePatch(patches, p, pr)) continue;
            AddChild(Ellipse(pr, pr, Ash, new Vector3(p.X, 0.015f, p.Y), false));
        }
        for (int i = 0; i < 70; i++)
        {
            var p = new CVec2(rng.RandfRange(-150f, 150f), rng.RandfRange(-150f, 150f));
            float pr = rng.RandfRange(3f, 7f);
            if (!VolcanoLayout.FreeForDecor(p, 6f) || CVec2.Distance(p, v) < VolcanoLayout.AshRadius + 6f || !FreePatch(patches, p, pr)) continue;
            AddChild(Ellipse(pr, pr, rng.Randf() < 0.5f ? GrassDark : Grass, new Vector3(p.X, 0.015f, p.Y), false));
        }

        // Wege mit Randstein (Querwege etwas höher, kein Flimmern).
        foreach (var l in VolcanoLayout.Paths)
        {
            float len = l.To - l.From, mid = (l.From + l.To) / 2f, wd = l.HalfWidth * 2f, y = 0.04f + (l.AlongZ ? 0f : 0.005f);
            AddChild(Greybox.Box(l.AlongZ ? new Vector3(wd + 1f, 0.06f, len) : new Vector3(len, 0.06f, wd + 1f), ParkPathEdge,
                l.AlongZ ? new Vector3(l.Center, y - 0.01f, mid) : new Vector3(mid, y - 0.01f, l.Center)));
            AddChild(Greybox.Box(l.AlongZ ? new Vector3(wd, 0.06f, len) : new Vector3(len, 0.06f, wd), ParkPath,
                l.AlongZ ? new Vector3(l.Center, y, mid) : new Vector3(mid, y, l.Center)));
        }

        // Lava: leuchtend (ohne Licht-Schattierung), mit Kruste und hellen Adern; 0,2 m über den Wegen.
        foreach (var l in VolcanoLayout.Lava)
        {
            float len = l.To - l.From, mid = (l.From + l.To) / 2f, wd = l.HalfWidth * 2f;
            var lava = Greybox.Box(l.AlongZ ? new Vector3(wd, 0.06f, len) : new Vector3(len, 0.06f, wd), LavaOrange,
                l.AlongZ ? new Vector3(l.Center, 0.27f, mid) : new Vector3(mid, 0.27f, l.Center));
            lava.MaterialOverride = Greybox.Mat(LavaOrange, unshaded: true);
            AddChild(lava);
            // Warnschild am Anfang jedes Lavabachs, neben der Kruste (Deko ohne Kollision).
            float signOff = l.HalfWidth + 1.6f;
            Decor("vulkan_warnschild", l.AlongZ ? new Vector3(l.Center + signOff, 0, l.From + 2f) : new Vector3(l.From + 2f, 0, l.Center + signOff), l.AlongZ ? 90f : 0f);
            AddChild(Greybox.Box(l.AlongZ ? new Vector3(wd + 1.4f, 0.3f, len) : new Vector3(len, 0.3f, wd + 1.4f), LavaCrust,
                l.AlongZ ? new Vector3(l.Center, 0.1f, mid) : new Vector3(mid, 0.1f, l.Center)));
            for (float t = l.From + 3f; t < l.To - 2f; t += rng.RandfRange(4f, 9f))
            {
                float off = rng.RandfRange(-l.HalfWidth + 1f, l.HalfWidth - 1f);
                var vein = Greybox.Box(l.AlongZ ? new Vector3(0.6f, 0.07f, rng.RandfRange(2f, 4f)) : new Vector3(rng.RandfRange(2f, 4f), 0.07f, 0.6f), LavaYellow,
                    l.AlongZ ? new Vector3(l.Center + off, 0.3f, t) : new Vector3(t, 0.3f, l.Center + off));
                vein.MaterialOverride = Greybox.Mat(LavaYellow, unshaded: true);
                AddChild(vein);
            }
        }
        var lakeC = VolcanoLayout.LavaLake;
        AddChild(Ellipse(VolcanoLayout.LavaLakeRadius + 1.5f, VolcanoLayout.LavaLakeRadius + 1.5f, LavaCrust, new Vector3(lakeC.X, 0.1f, lakeC.Y), false));
        AddChild(Ellipse(VolcanoLayout.LavaLakeRadius, VolcanoLayout.LavaLakeRadius, LavaOrange, new Vector3(lakeC.X, 0.3f, lakeC.Y), true));
        AddChild(Ambience.Embers(new Vector3(lakeC.X, 0.4f, lakeC.Y), new Vector3(VolcanoLayout.LavaLakeRadius * 0.6f, 0.1f, VolcanoLayout.LavaLakeRadius * 0.6f), 16));
        // Tunnel-Gitter, wo der Nordbach unter dem Start-Korridor verschwindet.
        foreach (float x in new[] { -36f, 36f })
            AddChild(Greybox.Box(new Vector3(1.2f, 0.5f, VolcanoLayout.LavaHalfWidth * 2f + 1.4f), Basalt, new Vector3(x, 0.25f, -78f)));
    }

    // ---------- Props ----------

    private void BuildVolcanoProps(RandomNumberGenerator rng)
    {
        BuildVolcanoMountain();
        BuildRails();
        BuildVolcanoLandmarks(rng);
        BuildVolcanoDecor(rng);
        BuildDepots(rng, VolcanoLayout.Depots);
    }

    /// <summary>Der Vulkan: schwer (Greifhaken-Anker), glühender Krater, Lava-Rinnen an den Flanken.</summary>
    private void BuildVolcanoMountain()
    {
        var v = VolcanoLayout.Volcano;
        float r = VolcanoLayout.VolcanoRadius;
        var mountain = BreakableProp.Create(CollisionTier.Heavy, new Vector3(r * 2f - 4f, 30f, r * 2f - 4f), VolcanoBrown, cylinder: true);
        mountain.Name = "Vulkan";
        mountain.GetChild<MeshInstance3D>(0).Visible = false;
        mountain.AddChild(Greybox.Cylinder(r, 14f, VolcanoBrown, new Vector3(0, 7f, 0), topRadius: r * 0.62f));
        mountain.AddChild(Greybox.Cylinder(r * 0.62f, 14f, Basalt, new Vector3(0, 21f, 0), topRadius: r * 0.3f));
        var crater = Greybox.Cylinder(r * 0.27f, 0.4f, LavaOrange, new Vector3(0, 28.1f, 0));
        mountain.AddChild(Ambience.Smoke(new Vector3(0, 29f, 0), 5f, 24));
        mountain.AddChild(Ambience.Embers(new Vector3(0, 28.5f, 0), new Vector3(r * 0.2f, 0.2f, r * 0.2f), 18));
        crater.MaterialOverride = Greybox.Mat(LavaOrange, unshaded: true);
        mountain.AddChild(crater);
        for (int k = 0; k < 5; k++)
        {
            float a = Mathf.Pi * 0.55f + k * 0.42f;
            var streak = Greybox.Box(new Vector3(1.6f, 0.3f, r * 0.7f), LavaOrange, new Vector3(Mathf.Cos(a) * r * 0.55f, 13f, Mathf.Sin(a) * r * 0.55f));
            streak.MaterialOverride = Greybox.Mat(LavaOrange, unshaded: true);
            streak.Rotation = new Vector3(0.75f, -a + Mathf.Pi / 2f, 0);
            mountain.AddChild(streak);
        }
        Place(mountain, new Vector3(v.X, 0, v.Y));
    }

    /// <summary>Achterbahn-Dämme über die Lava: Rampen, Deck mit Schienen und Stützen, Booster-Pads an beiden Enden.</summary>
    private void BuildRails()
    {
        foreach (var rail in VolcanoLayout.Rails)
        {
            var body = new StaticBody3D { Name = "Achterbahndamm", CollisionLayer = PhysicsLayers.World, CollisionMask = 0, Position = new Vector3(rail.Center.X, 0, rail.Center.Y) };
            if (!rail.AlongX) body.RotationDegrees = new Vector3(0, 90f, 0);
            float h = VolcanoLayout.RailHeight, deck = VolcanoLayout.RailDeckHalf * 2f, ramp = VolcanoLayout.RailRampLength, w = VolcanoLayout.RailHalfWidth * 2f;
            body.AddChild(Greybox.Box(new Vector3(deck, h, w), RailDeck, new Vector3(0, h / 2f, 0)));
            body.AddChild(Greybox.BoxShape(new Vector3(deck, h, w), new Vector3(0, h / 2f, 0)));
            for (int s = -1; s <= 1; s += 2)
            {
                // Rampe als Keil (Kollision und Sicht), damit niemand unter die Rampe rutscht.
                float x0 = s * deck / 2f, x1 = s * (deck / 2f + ramp);
                var pts = new[]
                {
                    new Vector3(x0, 0, -w / 2f), new Vector3(x0, h, -w / 2f), new Vector3(x1, 0, -w / 2f),
                    new Vector3(x0, 0, w / 2f), new Vector3(x0, h, w / 2f), new Vector3(x1, 0, w / 2f),
                };
                body.AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = pts } });
                body.AddChild(Wedge(pts, RailDeck));
                // Pfeile auf der Rampe.
                for (int k = 1; k <= 3; k++)
                {
                    float t = k / 4f;
                    body.AddChild(Greybox.Box(new Vector3(0.8f, 0.05f, w * 0.5f), Paint, new Vector3(x0 + (x1 - x0) * t, h * (1f - t) + 0.05f, 0)));
                }
            }
            // Schienen und Schwellen auf dem Deck, rote Stützen an den Seiten.
            foreach (float z in new[] { -1.2f, 1.2f })
                body.AddChild(Greybox.Box(new Vector3(deck + 2f * ramp * 0.6f, 0.12f, 0.15f), RailRed, new Vector3(0, h + 0.06f, z)));
            for (float x = -deck / 2f + 0.5f; x < deck / 2f; x += 1.2f)
                body.AddChild(Greybox.Box(new Vector3(0.25f, 0.06f, 3.2f), PierWoodDark, new Vector3(x, h + 0.03f, 0)));
            foreach (float x in new[] { -deck / 2f + 0.6f, deck / 2f - 0.6f })
                foreach (float z in new[] { -w / 2f - 0.3f, w / 2f + 0.3f })
                    body.AddChild(Greybox.Box(new Vector3(0.6f, h + 3f, 0.6f), RailRed, new Vector3(x, (h + 3f) / 2f, z)));
            body.AddChild(Greybox.Box(new Vector3(deck, 0.4f, 0.3f), RailRed, new Vector3(0, h + 3f, -w / 2f - 0.3f)));
            body.AddChild(Greybox.Box(new Vector3(deck, 0.4f, 0.3f), RailRed, new Vector3(0, h + 3f, w / 2f + 0.3f)));
            AddChild(body);

            for (int s = -1; s <= 1; s += 2)
            {
                var (pos, facing) = rail.Pad(s);
                var pad = new BoosterPad { Name = "BoosterPad", Facing = facing, Position = new Vector3(pos.X, 0.6f, pos.Y) };
                pad.AddChild(Greybox.BoxShape(new Vector3(5f, 1.2f, 5f)));
                AddChild(pad);
                var look = new Node3D { Position = new Vector3(pos.X, 0, pos.Y), Rotation = new Vector3(0, Mathf.Atan2(-facing.X, -facing.Y), 0) };
                var plate = Greybox.Box(new Vector3(5f, 0.08f, 5f), BoosterBlue, new Vector3(0, 0.12f, 0));
                plate.MaterialOverride = Greybox.Mat(BoosterBlue, unshaded: true);
                look.AddChild(plate);
                for (int k = 0; k < 2; k++)
                {
                    // Chevron (zwei Balken) zeigt nach vorn (−Z lokal).
                    look.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.5f, 0.05f, 2.4f), Material = Greybox.Mat(Colors.White, true) }, Position = new Vector3(-0.8f, 0.18f, -0.6f + k * 1.6f), RotationDegrees = new Vector3(0, -35f, 0) });
                    look.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.5f, 0.05f, 2.4f), Material = Greybox.Mat(Colors.White, true) }, Position = new Vector3(0.8f, 0.18f, -0.6f + k * 1.6f), RotationDegrees = new Vector3(0, 35f, 0) });
                }
                AddChild(look);
            }
        }
    }

    private static bool FreePatch(System.Collections.Generic.List<(CVec2 P, float R)> patches, CVec2 p, float r)
    {
        foreach (var (q, qr) in patches) if (CVec2.Distance(p, q) < r + qr + 0.5f) return false;
        patches.Add((p, r));
        return true;
    }

    private static MeshInstance3D Wedge(Vector3[] p, Color c)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        void Tri(int a, int b, int d) { st.AddVertex(p[a]); st.AddVertex(p[b]); st.AddVertex(p[d]); }
        void Both(int a, int b, int d) { Tri(a, b, d); Tri(a, d, b); }
        Both(0, 1, 2); Both(3, 4, 5); // Seiten
        Both(1, 2, 5); Both(1, 5, 4); // Fahrbahn
        Both(0, 1, 4); Both(0, 4, 3); // Stirn am Deck
        st.GenerateNormals();
        var mesh = st.Commit();
        mesh.SurfaceSetMaterial(0, Greybox.Mat(c));
        return new MeshInstance3D { Mesh = mesh };
    }

    /// <summary>Eingang, Karussell, Riesenrad, Autoscooter, Maskottchen-Bühne, Achterbahn-Gerüst, Dinos, Piñatas.</summary>
    private void BuildVolcanoLandmarks(RandomNumberGenerator rng)
    {
        var e = VolcanoLayout.Entrance;
        foreach (float x in new[] { -9.5f, 9.5f })
            Place(WithModel(BreakableProp.Create(CollisionTier.Heavy, new Vector3(2.4f, 8f, 2.4f), VolcanoBrown), "vulkan_eingang_saeule"), new Vector3(e.X + x, 0, e.Y));
        var arch = Greybox.Box(new Vector3(21f, 1.6f, 1.2f), LavaOrange, new Vector3(e.X, 8.4f, e.Y));
        AddChild(arch);
        AddChild(new Label3D { Text = "VULKANIA", FontSize = 96, PixelSize = 0.04f, OutlineSize = 14, Modulate = Paint, Position = new Vector3(e.X, 10.5f, e.Y), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled });

        var c = VolcanoLayout.Carousel;
        Place(WithModel(BreakableProp.Create(CollisionTier.Heavy, new Vector3(12f, 6f, 12f), PinataPink, cylinder: true), "vulkan_karussell"), new Vector3(c.X, 0, c.Y));
        var fw = VolcanoLayout.FerrisWheel;
        Place(WithModel(BreakableProp.Create(CollisionTier.Heavy, new Vector3(14f, 22f, 4f), StallStripe), "vulkan_riesenrad"), new Vector3(fw.X, 0, fw.Y));
        var bc = VolcanoLayout.Bumpers;
        Place(WithModel(Building(new Vector3(20f, 5f, 16f), Wall, BoosterBlue, "AUTOSCOOTER"), "vulkan_autoscooter"), new Vector3(bc.X, 0, bc.Y));
        var st = VolcanoLayout.MascotStage;
        Place(WithModel(Building(new Vector3(14f, 4f, 10f), PinataPink, LavaOrange, "MAGMI-SHOW"), "vulkan_buehne", 180f), new Vector3(st.X, 0, st.Y));

        // Achterbahn-Gerüst: Stützen (schwer, Anker) im Rechteck, Schienen oben.
        var co = VolcanoLayout.Coaster;
        const float hx = 12f, hz = 9f;
        int n = 0;
        for (float t = 0f; t < 1f; t += 1f / 14f, n++)
        {
            var p = Perimeter(t, hx, hz);
            float height = 5f + 3f * Mathf.Sin(t * Mathf.Tau * 2f);
            var pillar = BreakableProp.Create(CollisionTier.Heavy, new Vector3(0.8f, height, 0.8f), RailRed);
            Place(pillar, new Vector3(co.X + p.X, 0, co.Y + p.Y));
            var next = Perimeter(t + 1f / 14f, hx, hz);
            float nh = 5f + 3f * Mathf.Sin((t + 1f / 14f) * Mathf.Tau * 2f);
            var a = new Vector3(co.X + p.X, height, co.Y + p.Y);
            var b = new Vector3(co.X + next.X, nh, co.Y + next.Y);
            var beam = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.5f, 0.3f, (b - a).Length() + 0.4f), Material = Greybox.Mat(RailRed) } };
            AddChild(beam);
            beam.LookAtFromPosition((a + b) / 2f, b, Vector3.Up);
        }

        foreach (var d in VolcanoLayout.Dinos)
            Place(WithModel(BreakableProp.Create(CollisionTier.Heavy, new Vector3(3f, 6f, 7f), DinoGreen), "vulkan_dino", rng.RandfRange(0f, 360f)), new Vector3(d.X, 0, d.Y));
        foreach (var p in VolcanoLayout.Pinatas)
            Place(Pinata(), new Vector3(p.X, 0, p.Y));
    }

    private static Vector2 Perimeter(float t, float hx, float hz)
    {
        t = Mathf.PosMod(t, 1f);
        float per = 4f * (hx + hz), d = t * per;
        if (d < 2f * hx) return new Vector2(-hx + d, -hz);
        d -= 2f * hx;
        if (d < 2f * hz) return new Vector2(hx, -hz + d);
        d -= 2f * hz;
        if (d < 2f * hx) return new Vector2(hx - d, hz);
        d -= 2f * hx;
        return new Vector2(-hx, hz - d);
    }

    /// <summary>Buden, Warteschlangen-Gitter, Lavafelsen, Palmen, Laternen, Bänke und Mülleimer.</summary>
    private void BuildVolcanoDecor(RandomNumberGenerator rng)
    {
        // Buden entlang der Hauptwege und der Promenade (mittel).
        foreach (var l in VolcanoLayout.Paths)
            for (float t = l.From + 10f; t < l.To - 10f; t += rng.RandfRange(16f, 26f))
                for (int s = -1; s <= 1; s += 2)
                {
                    if (rng.Randf() < 0.45f) continue;
                    float across = l.Center + s * (l.HalfWidth + 3.5f);
                    var p = l.AlongZ ? new CVec2(across, t) : new CVec2(t, across);
                    if (!VolcanoLayout.FreeForDecor(p, 2.5f)) continue;
                    float yaw = l.AlongZ ? (s < 0 ? -90f : 90f) : (s < 0 ? 180f : 0f);
                    var stall = WithModel(BreakableProp.Create(CollisionTier.Medium, new Vector3(3f, 2.8f, 3f), StallStripe), "vulkan_bude", yaw);
                    if (Place(stall, new Vector3(p.X, 0, p.Y))) Glow(new Vector3(p.X, 3.5f, p.Y), PartyLight, 8f, stall);
                }

        // Laternen und Bänke am Wegrand (leicht).
        foreach (var l in VolcanoLayout.Paths)
            for (float t = l.From + 6f; t < l.To - 6f; t += 12f)
            {
                int s = ((int)(t / 12f)) % 2 == 0 ? 1 : -1;
                float across = l.Center + s * (l.HalfWidth + 0.8f);
                var p = l.AlongZ ? new CVec2(across, t) : new CVec2(t, across);
                if (VolcanoLayout.IsReserved(p) || VolcanoLayout.NearLava(p, 1.5f) || VolcanoLayout.OnRail(p, 2f) || VolcanoLayout.InVolcano(p, 1f)) continue;
                var lamp = BreakableProp.Create(CollisionTier.Light, new Vector3(0.3f, 3.2f, 0.3f), Basalt, cylinder: true);
                var bulb = Greybox.Box(new Vector3(0.6f, 0.6f, 0.6f), LanternLight, new Vector3(0, 3.4f, 0));
                bulb.MaterialOverride = Greybox.Mat(LanternLight, unshaded: true);
                lamp.AddChild(bulb);
                // Nur jede zweite Lampe wirft nachts Licht: Inseln statt einer beleuchteten Allee.
                if (Place(lamp, new Vector3(p.X, 0, p.Y)) && s > 0) Glow(new Vector3(p.X, 3.2f, p.Y), WarmLight, 9f, lamp);
            }

        // Warteschlangen-Gitter vor Karussell, Riesenrad und Achterbahn (leicht, zickzack).
        foreach (var (center, yaw) in new[] { (VolcanoLayout.Carousel + new CVec2(0f, 12f), 0f), (VolcanoLayout.FerrisWheel + new CVec2(0f, -15f), 0f), (VolcanoLayout.Coaster + new CVec2(0f, 14f), 0f) })
            for (int row = 0; row < 4; row++)
                for (int k = 0; k < 3; k++)
                {
                    var p = center + new CVec2(-5f + k * 5f + (row % 2) * 1.5f, row * 2f);
                    if (VolcanoLayout.IsReserved(p) || VolcanoLayout.OnPath(p) || VolcanoLayout.NearLava(p, 1f)) continue;
                    Place(WithModel(BreakableProp.Create(CollisionTier.Light, new Vector3(4.6f, 1.1f, 0.3f), Stone), "vulkan_gitter", yaw), new Vector3(p.X, 0, p.Y));
                }

        // Lavafelsen am Vulkan und an den Bächen (schwer, Anker).
        for (int i = 0; i < 90; i++)
        {
            CVec2 p;
            if (i < 40)
            {
                float a = rng.RandfRange(0f, Mathf.Tau), r = rng.RandfRange(VolcanoLayout.VolcanoRadius + 4f, VolcanoLayout.AshRadius);
                p = VolcanoLayout.Volcano + new CVec2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            }
            else
            {
                var l = VolcanoLayout.Lava[rng.RandiRange(0, VolcanoLayout.Lava.Count - 1)];
                float t = rng.RandfRange(l.From, l.To), off = (rng.Randf() < 0.5f ? -1f : 1f) * (l.HalfWidth + rng.RandfRange(2f, 6f));
                p = l.AlongZ ? new CVec2(l.Center + off, t) : new CVec2(t, l.Center + off);
            }
            if (!VolcanoLayout.FreeForDecor(p, 1.5f)) continue;
            float s = rng.RandfRange(1.2f, 2.4f);
            Place(WithModel(BreakableProp.Create(CollisionTier.Heavy, new Vector3(2f * s, 1.6f * s, 2f * s), Basalt), "vulkan_fels", rng.RandfRange(0f, 360f), s), new Vector3(p.X, 0, p.Y));
        }

        // Palmen und Mülleimer im Park.
        for (int i = 0; i < 160; i++)
        {
            var p = new CVec2(rng.RandfRange(-150f, 150f), rng.RandfRange(-150f, 150f));
            if (!VolcanoLayout.FreeForDecor(p, 2f) || CVec2.Distance(p, VolcanoLayout.Volcano) < VolcanoLayout.AshRadius) continue;
            if (i % 3 == 0) Place(BreakableProp.Create(CollisionTier.Light, new Vector3(0.7f, 1f, 0.7f), StallStripe, cylinder: true), new Vector3(p.X, 0, p.Y));
            else Place(Palm(rng), new Vector3(p.X, 0, p.Y));
        }
        // Magma-Fässer verstreut (zusätzlich zu den Lagern).
        for (int i = 0; i < 24; i++)
        {
            var p = new CVec2(rng.RandfRange(-140f, 140f), rng.RandfRange(-140f, 140f));
            if (!VolcanoLayout.FreeForDecor(p, 2f)) continue;
            Place(MagmaBarrel(), new Vector3(p.X, 0, p.Y));
        }
    }

    // ---------- Bausteine ----------

    /// <summary>Magma-Fass: drüberfahren macht die Stoßstange 8 s zum Feuer-Rammbock (nicht werfbar).</summary>
    private static BreakableProp MagmaBarrel()
    {
        var b = BreakableProp.Create(CollisionTier.Light, new Vector3(1f, 1.2f, 1f), MagmaOrange, cylinder: true, kind: PropKind.MagmaBarrel);
        var glow = Greybox.Cylinder(0.45f, 0.08f, LavaYellow, new Vector3(0, 1.24f, 0));
        glow.MaterialOverride = Greybox.Mat(LavaYellow, unshaded: true);
        b.AddChild(glow);
        return WithModel(b, "vulkan_magmafass");
    }

    /// <summary>Riesen-Maskottchen-Piñata (mittel): platzt im Drift, Turbo oder Sprung und gibt eine Chaotische Sonderkarte.</summary>
    private static BreakableProp Pinata()
    {
        var p = BreakableProp.Create(CollisionTier.Medium, new Vector3(2.6f, 3.6f, 2.6f), PinataPink, kind: PropKind.Pinata);
        return WithModel(p, "vulkan_pinata");
    }
}
