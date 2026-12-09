using Godot;
using ZweiAmSteuer.Core.World;
using CVec2 = System.Numerics.Vector2;

namespace ZweiAmSteuer.World;

/// <summary>
/// Seebrücke und Hafen (Biom 4, GDD 10.2), gebaut am 07.12.2026 nach dem Vorbild der anderen Biome (<see cref="HarbourLayout"/>):
/// Kaikante mit Pollern, fünf schmale Holzstege und die Seebrücke mit Leuchtturm über tiefem Wasser (Sturz kostet 15 % HP,
/// Rettungsring), Containerterminal mit Stapeln und Ladekränen, Fischereihafen mit Stegkreuz, Fischmarkt, Werft,
/// Lagerhallen. Interaktiv: Hafenpoller (Anker), Fischfässer (Köder für Möwen), Container am Kranhaken (Wurf auf Bosse).
/// Modelle aus <c>tools/blockbench/hafen_modelle.py</c>.
/// </summary>
public partial class ArenaBuilder
{
    private static readonly Color Concrete = new(0.62f, 0.62f, 0.6f);
    private static readonly Color ConcreteDark = new(0.5f, 0.5f, 0.5f);
    private static readonly Color Asphalt = new(0.32f, 0.32f, 0.35f);
    private static readonly Color RoadLine = new(0.95f, 0.9f, 0.6f);
    private static readonly Color HarbourWater = new(0.12f, 0.38f, 0.55f);
    private static readonly Color PierWood = new(0.55f, 0.4f, 0.26f);
    private static readonly Color PierWoodDark = new(0.42f, 0.3f, 0.19f);
    private static readonly Color BollardBlack = new(0.15f, 0.15f, 0.17f);
    private static readonly Color FishBlue = new(0.3f, 0.45f, 0.65f);
    internal static readonly Color CraneYellow = new(0.95f, 0.75f, 0.1f);
    internal static readonly Color[] ContainerColors = { new(0.75f, 0.2f, 0.15f), new(0.2f, 0.45f, 0.75f), new(0.25f, 0.6f, 0.3f), new(0.9f, 0.6f, 0.15f) };
    private static readonly string[] ContainerModels = { "hafen_container_rot", "hafen_container_blau", "hafen_container_gruen", "hafen_container_orange" };

    // ---------- Boden ----------

    private void BuildHarbourGround()
    {
        var ground = new StaticBody3D { Name = "Ground", CollisionLayer = PhysicsLayers.World, CollisionMask = 0 };
        float size = ArenaSize + 40f;
        ground.AddChild(Greybox.Box(new Vector3(size, 1f, size), Concrete, new Vector3(0, -0.5f, 0)));
        ground.AddChild(Greybox.BoxShape(new Vector3(size, 1f, size), new Vector3(0, -0.5f, 0)));
        AddChild(ground);

        // Hafenbecken (Osten) und Fischereihafen: tiefes Wasser, darüber fahren nur die Stege.
        float east = Half + 20f - HarbourLayout.QuayX;
        AddChild(Greybox.Box(new Vector3(east, 0.04f, size), HarbourWater, new Vector3(HarbourLayout.QuayX + east / 2f, 0.04f, 0)));
        var b = HarbourLayout.BasinCenter;
        var bh = HarbourLayout.BasinHalf;
        AddChild(Greybox.Box(new Vector3(bh.X * 2f, 0.04f, bh.Y * 2f), HarbourWater, new Vector3(b.X, 0.04f, b.Y)));
        // Kaikante als heller Randstein.
        AddChild(Greybox.Box(new Vector3(1.2f, 0.25f, size), ConcreteDark, new Vector3(HarbourLayout.QuayX - 0.6f, 0.12f, 0)));
        foreach (var (sx, sz) in new[] { (1f, 0f), (-1f, 0f), (0f, 1f), (0f, -1f) })
        {
            var at = new Vector3(b.X + sx * (bh.X + 0.6f), 0.12f, b.Y + sz * (bh.Y + 0.6f));
            AddChild(Greybox.Box(sx != 0f ? new Vector3(1.2f, 0.25f, bh.Y * 2f + 2.4f) : new Vector3(bh.X * 2f + 2.4f, 0.25f, 1.2f), ConcreteDark, at));
        }

        // Straßen: Asphalt mit Mittellinie (Querstraßen etwas höher, kein Flimmern).
        foreach (var l in HarbourLayout.Roads)
        {
            float len = l.To - l.From, mid = (l.From + l.To) / 2f, wd = l.HalfWidth * 2f, y = 0.02f + (l.AlongZ ? 0f : 0.004f);
            var size3 = l.AlongZ ? new Vector3(wd, 0.04f, len) : new Vector3(len, 0.04f, wd);
            var at = l.AlongZ ? new Vector3(l.Center, y, mid) : new Vector3(mid, y, l.Center);
            AddChild(Greybox.Box(size3, Asphalt, at));
            for (float t = l.From + 3f; t < l.To - 3f; t += 9f)
                AddChild(Greybox.Box(l.AlongZ ? new Vector3(0.25f, 0.045f, 4f) : new Vector3(4f, 0.045f, 0.25f), RoadLine,
                    l.AlongZ ? new Vector3(l.Center, y + 0.003f, t) : new Vector3(t, y + 0.003f, l.Center)));
        }

        // Stege aus Bohlen, leicht über dem Wasser.
        foreach (var p in HarbourLayout.Piers)
        {
            float len = p.To - p.From, mid = (p.From + p.To) / 2f, wd = p.HalfWidth * 2f;
            var size3 = p.AlongZ ? new Vector3(wd, 0.3f, len) : new Vector3(len, 0.3f, wd);
            var at = p.AlongZ ? new Vector3(p.Center, 0.16f, mid) : new Vector3(mid, 0.16f, p.Center);
            AddChild(Greybox.Box(size3, PierWood, at));
            for (float t = p.From + 0.6f; t < p.To; t += 1.4f)
                AddChild(Greybox.Box(p.AlongZ ? new Vector3(wd, 0.31f, 0.1f) : new Vector3(0.1f, 0.31f, wd), PierWoodDark,
                    p.AlongZ ? new Vector3(p.Center, 0.165f, t) : new Vector3(t, 0.165f, p.Center)));
        }
    }

    // ---------- Props ----------

    private void BuildHarbourProps(RandomNumberGenerator rng)
    {
        BuildBollards();
        BuildContainerYard(rng);
        BuildHarbourLandmarks(rng);
        BuildDepots(rng, HarbourLayout.Depots);
    }

    /// <summary>Hafenpoller (schwer, Greifhaken-Anker) an der Kaikante und an beiden Seiten der Stege.</summary>
    private void BuildBollards()
    {
        for (float z = -Half + 15f; z < Half - 15f; z += 10f)
        {
            var q = new CVec2(HarbourLayout.QuayX - 1.6f, z);
            if (HarbourLayout.OnPier(q, 2.5f) || HarbourLayout.IsReserved(q)) continue;
            Place(QuayBollard(), new Vector3(q.X, 0, q.Y));
            // Zwischen den Pollern ab und zu Netz oder Boje (Deko ohne Kollision).
            var d = new CVec2(q.X - 0.6f, z + 5f);
            int pick = (int)Mathf.PosMod(z * 0.37f, 3f);
            if (pick < 2 && !HarbourLayout.OnPier(d, 3f) && !HarbourLayout.IsReserved(d))
                Decor(pick == 0 ? "hafen_netz" : "hafen_boje", new Vector3(d.X, 0, d.Y), z * 7f);
        }
        foreach (var p in HarbourLayout.Piers)
        {
            if (p.HalfWidth > 6.5f) continue; // Leuchtturm-Plattform
            for (float t = p.From + 8f; t < p.To - 2f; t += 14f)
                for (int s = -1; s <= 1; s += 2)
                {
                    float across = p.Center + s * (p.HalfWidth - 0.5f);
                    var q = p.AlongZ ? new CVec2(across, t) : new CVec2(t, across);
                    if (HarbourLayout.InBasin(q) && !HarbourLayout.OnPier(q)) continue;
                    Place(QuayBollard(), new Vector3(q.X, 0.3f, q.Y));
                }
        }
    }

    /// <summary>Containerstapel (schwer) ein bis drei hoch, Kräne mit Container am Haken darüber.</summary>
    private void BuildContainerYard(RandomNumberGenerator rng)
    {
        foreach (var s in HarbourLayout.Stacks())
        {
            int high = rng.RandiRange(1, 3);
            int color = rng.RandiRange(0, ContainerColors.Length - 1);
            var size = new Vector3(HarbourLayout.StackHalf.X * 2f, 2.6f * high, HarbourLayout.StackHalf.Y * 2f);
            var stack = BreakableProp.Create(CollisionTier.Heavy, size, ContainerColors[color]);
            stack.Name = "Containerstapel";
            var m = Ps1Model.Load($"res://assets/modelle/{ContainerModels[color]}.glb");
            if (m != null)
            {
                stack.GetChild<MeshInstance3D>(0).Visible = false;
                for (int k = 0; k < high; k++)
                {
                    var layer = k == 0 ? m : Ps1Model.Load($"res://assets/modelle/{ContainerModels[(color + k) % ContainerModels.Length]}.glb")!;
                    layer.Position = new Vector3(0, 2.6f * k, 0);
                    stack.AddChild(layer);
                }
            }
            Place(stack, new Vector3(s.X, 0, s.Y));
        }
        foreach (var c in HarbourLayout.Cranes) Place(Crane(), new Vector3(c.X, 0, c.Y));
    }

    /// <summary>Hafenmeisterei, Fischmarkt, Lagerhallen, Werft, Leuchtturm, Boote im Becken, Bojen.</summary>
    private void BuildHarbourLandmarks(RandomNumberGenerator rng)
    {
        var office = HarbourLayout.HarbourOffice;
        Place(WithModel(Building(new Vector3(12f, 5f, 8f), Wall, new Color(0.2f, 0.35f, 0.6f), "HAFENMEISTEREI"), "hafen_hafenmeisterei"), new Vector3(office.X, 0, office.Y));

        // Fischmarkt: zwei Reihen Stände mit Fischkisten davor.
        var fm = HarbourLayout.FishMarket;
        for (int row = 0; row < 2; row++)
            for (int k = 0; k < 4; k++)
            {
                var at = new Vector3(fm.X - 12f + k * 8f, 0, fm.Y - 5f + row * 10f);
                Place(WithModel(BreakableProp.Create(CollisionTier.Medium, new Vector3(4f, 2.6f, 3f), FishBlue), "hafen_fischstand", row == 0 ? 0f : 180f), at);
                Place(WithModel(BreakableProp.Create(CollisionTier.Light, new Vector3(1.2f, 0.5f, 0.8f), PierWood), "hafen_fischkiste", row == 0 ? 0f : 180f), at + new Vector3(0, 0, row == 0 ? -2.4f : 2.4f));
            }
        AddChild(new Label3D { Text = "FISCHMARKT", FontSize = 72, PixelSize = 0.03f, OutlineSize = 12, Modulate = Paint, Position = new Vector3(fm.X, 5f, fm.Y), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled });

        foreach (var w in HarbourLayout.Warehouses)
            Place(WithModel(Building(new Vector3(HarbourLayout.WarehouseHalf.X * 2f, 7f, HarbourLayout.WarehouseHalf.Y * 2f), ConcreteDark, new Color(0.55f, 0.3f, 0.2f), "LAGER"), "hafen_lagerhalle"), new Vector3(w.X, 0, w.Y));

        foreach (var y in HarbourLayout.Yard)
            Place(WithModel(BreakableProp.Create(CollisionTier.Medium, new Vector3(2.2f, 2.2f, 6f), BoatColors[rng.RandiRange(0, BoatColors.Length - 1)]), "hafen_boot", rng.Randf() < 0.5f ? 0f : 180f), new Vector3(y.X, 0, y.Y));

        var lh = HarbourLayout.Lighthouse;
        var tower = BreakableProp.Create(CollisionTier.Heavy, new Vector3(3f, 14f, 3f), Colors.White, cylinder: true);
        tower.AddChild(Greybox.Cylinder(1.55f, 2f, PlayRed, new Vector3(0, 5f, 0)));
        tower.AddChild(Greybox.Cylinder(1.55f, 2f, PlayRed, new Vector3(0, 10f, 0)));
        tower.AddChild(Greybox.Cylinder(1.2f, 1.5f, LanternLight, new Vector3(0, 14.7f, 0)));
        tower.Name = "Leuchtturm";
        Place(WithModel(tower, "hafen_leuchtturm"), new Vector3(lh.X, 0.3f, lh.Y));

        // Kutter im Becken zwischen den Stegen (Deko-Hindernis, mittel) und Bojen-Reihe.
        foreach (float z in new[] { -95f, -30f, 40f, 100f })
            Place(WithModel(BreakableProp.Create(CollisionTier.Medium, new Vector3(10f, 2.4f, 4f), BoatColors[(int)Mathf.Abs(z) % BoatColors.Length]), "hafen_kutter", 90f, bob: true), new Vector3(100f + rng.RandfRange(-15f, 15f), 0, z));
        for (float z = -150f; z <= 150f; z += 10f)
        {
            if (HarbourLayout.OnPier(new CVec2(162f, z), 3f)) continue;
            AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.45f, Height = 0.9f, RadialSegments = 8, Rings = 4, Material = Greybox.Mat(((int)(z / 10f)) % 2 == 0 ? LifeguardRed : FenceWhite) }, Position = new Vector3(162f, 0.3f, z) });
        }
        // Rettungsringe an der Kaikante (Deko, zeigen das Sturz-Thema).
        for (float z = -140f; z < 150f; z += 40f)
        {
            var q = new CVec2(HarbourLayout.QuayX - 3f, z);
            if (HarbourLayout.OnPier(q, 3f) || HarbourLayout.IsReserved(q)) continue;
            Place(BreakableProp.Create(CollisionTier.Heavy, new Vector3(0.2f, 1.8f, 0.2f), FenceWhite)
                .With(new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = 0.35f, OuterRadius = 0.6f, Material = Greybox.Mat(LifeguardRed) }, Position = new Vector3(0, 1.3f, -0.15f), RotationDegrees = new Vector3(90f, 0, 0) }),
                new Vector3(q.X, 0, q.Y));
        }
    }

    // ---------- Bausteine ----------

    private static BreakableProp QuayBollard() =>
        WithModel(BreakableProp.Create(CollisionTier.Heavy, new Vector3(0.7f, 0.9f, 0.7f), BollardBlack, cylinder: true)
            .With(Greybox.Cylinder(0.5f, 0.15f, BollardBlack, new Vector3(0, 0.95f, 0))), "hafen_poller");

    /// <summary>Portalkran: zwei Beine (schwer, Anker), Brücke, Seil und Haken; der Container hängt als Lagerplatz darunter.</summary>
    private static BreakableProp Crane()
    {
        var crane = BreakableProp.Create(CollisionTier.Heavy, new Vector3(1.2f, 12f, 1.2f), CraneYellow);
        crane.GetChild<MeshInstance3D>(0).Position += new Vector3(-6f, 0, 0);
        crane.GetChild<CollisionShape3D>(1).Position += new Vector3(-6f, 0, 0);
        crane.AddChild(Greybox.Box(new Vector3(1.2f, 12f, 1.2f), CraneYellow, new Vector3(6f, 6f, 0)));
        crane.AddChild(Greybox.BoxShape(new Vector3(1.2f, 12f, 1.2f), new Vector3(6f, 6f, 0)));
        crane.AddChild(Greybox.Box(new Vector3(14f, 1.4f, 1.6f), CraneYellow, new Vector3(0, 12.6f, 0)));
        crane.AddChild(Greybox.Box(new Vector3(0.1f, 8f, 0.1f), BollardBlack, new Vector3(0, 8.6f, 0)));
        crane.Name = "Ladekran";
        return WithModel(crane, "hafen_kran");
    }

    /// <summary>Fischfass: überfahren lädt es auf den Wagen, sonst platzt es zum Möwen-Köder.</summary>
    private static BreakableProp FishBarrel() =>
        WithModel(BreakableProp.Create(CollisionTier.Light, new Vector3(0.9f, 1.1f, 0.9f), FishBlue, cylinder: true, kind: PropKind.FishBarrel), "hafen_fischfass");

    /// <summary>Container am Kranhaken (werfbar). Kleiner als die Stapel, damit er auf den Wagen passt.</summary>
    private static BreakableProp CraneContainer() =>
        WithModel(BreakableProp.Create(CollisionTier.Light, new Vector3(2.4f, 2.2f, 1.6f), ContainerColors[0], kind: PropKind.Container), "hafen_kiste");
}
