using Godot;
using ZweiAmSteuer.Core.World;
using ZweiAmSteuer.Net;

namespace ZweiAmSteuer.World;

/// <summary>
/// Baut die Strandpromenade (350 × 350 m, GDD 5.4/10.2, Aufgabe 3.8) beim Start aus Code: Boden mit Promenade,
/// Strand und flachem Wasser, Katapult-Zonen an allen vier Kanten, Props aller drei Kollisionsstufen,
/// Schirmreihen, Sandburgen, Sonnencreme- und explosive Fässer. Fester Seed, damit jede
/// Runde gleich aussieht und der Smoke-Test reproduzierbar bleibt. Rund um den Start bleibt Platz frei.
/// Welches Biom gebaut wird, steht in <see cref="NetSession.Biome"/> (Campingplatz: <c>ArenaBuilder.Camping.cs</c>).
/// </summary>
public partial class ArenaBuilder : Node3D
{
    [Export] public float ArenaSize { get; set; } = 350f;
    [Export] public ulong Seed { get; set; } = 2026;

    private static readonly Color Sand = new(0.87f, 0.79f, 0.56f);
    private static readonly Color FenceWhite = new(0.95f, 0.95f, 0.92f);
    private static readonly Color Umbrella0 = new(0.95f, 0.35f, 0.35f);
    private static readonly Color[] UmbrellaColors = { new(0.95f, 0.35f, 0.35f), new(0.25f, 0.55f, 0.95f), new(0.98f, 0.85f, 0.2f), new(0.3f, 0.8f, 0.5f) };
    private static readonly Color[] LoungerColors = { new(0.95f, 0.95f, 0.92f), new(0.4f, 0.7f, 0.95f) };
    private static readonly Color[] BoothColors = { new(0.62f, 0.45f, 0.3f), new(0.95f, 0.6f, 0.7f), new(0.5f, 0.8f, 0.85f) };
    private static readonly Color Lantern = new(0.2f, 0.22f, 0.25f);
    private static readonly Color LanternLight = new(1f, 0.92f, 0.6f);
    private static readonly Color SunscreenWhite = new(0.97f, 0.97f, 0.95f);
    private static readonly Color SunscreenOrange = new(1f, 0.55f, 0.1f);
    private static readonly Color SandCastle = new(0.8f, 0.68f, 0.42f);
    private static readonly Color WetSand = new(0.72f, 0.63f, 0.43f);
    private static readonly Color Water = new(0.2f, 0.55f, 0.75f, 0.75f);
    private static readonly Color Boardwalk = new(0.6f, 0.45f, 0.3f);
    private static readonly Color BinGreen = new(0.3f, 0.6f, 0.35f);
    private static readonly Color Booth = new(0.62f, 0.45f, 0.3f);
    private static readonly Color Hedge = new(0.25f, 0.5f, 0.25f);
    private static readonly Color Bollard = new(0.95f, 0.8f, 0.1f);
    private static readonly Color Rock = new(0.45f, 0.45f, 0.48f);
    private static readonly Color Ramp = new(1f, 0.55f, 0.15f);
    private static readonly Color BarrelRed = new(0.85f, 0.15f, 0.1f);

    public float Half => ArenaSize / 2f;

    /// <summary>Gebautes Biom.</summary>
    public BiomeId Biome { get; private set; }

    public override void _Ready()
    {
        Props.Clear();
        Biome = NetSession.Biome;
        var rng = new RandomNumberGenerator { Seed = Seed };
        if (Biome == BiomeId.Camping)
        {
            BuildCampingGround();
            BuildEdges();
            BuildCampingProps(rng);
        }
        else
        {
            BuildGround();
            BuildEdges();
            BuildProps(rng);
        }
        BuildTestCourse();
    }

    private void BuildGround()
    {
        var ground = new StaticBody3D { Name = "Ground", CollisionLayer = PhysicsLayers.World, CollisionMask = 0 };
        float size = ArenaSize + 40f;
        ground.AddChild(Greybox.Box(new Vector3(size, 1f, size), Sand, new Vector3(0, -0.5f, 0)));
        ground.AddChild(Greybox.BoxShape(new Vector3(size, 1f, size), new Vector3(0, -0.5f, 0)));
        AddChild(ground);

        // Promenade (Holzsteg), nasser Sand und flaches Wasser im Osten (GDD 10.2).
        float len = ArenaSize + 40f;
        AddChild(Greybox.Box(new Vector3(BeachLayout.PromenadeHalfWidth * 2f, 0.06f, len), Boardwalk, new Vector3(BeachLayout.PromenadeX, 0.03f, 0)));
        AddChild(Greybox.Box(new Vector3(12f, 0.03f, len), WetSand, new Vector3(BeachLayout.WaterStartX - 6f, 0.015f, 0)));
        float waterW = Half + 20f - BeachLayout.WaterStartX;
        AddChild(new MeshInstance3D
        {
            Name = "FlachesWasser",
            Mesh = new BoxMesh { Size = new Vector3(waterW, 0.05f, len), Material = Greybox.Mat(Water, unshaded: true) },
            Position = new Vector3(BeachLayout.WaterStartX + waterW / 2f, 0.1f, 0),
        });

        // Raster-Linien alle 25 m, damit man Tempo und Richtung auf dem leeren Sand sieht.
        var lineColor = new Color(0.78f, 0.7f, 0.48f);
        for (float p = -Half; p <= Half + 0.1f; p += 25f)
        {
            AddChild(Greybox.Box(new Vector3(ArenaSize, 0.02f, 0.3f), lineColor, new Vector3(0, 0.01f, p)));
            AddChild(Greybox.Box(new Vector3(0.3f, 0.02f, ArenaSize), lineColor, new Vector3(p, 0.01f, 0)));
        }
    }

    private void BuildEdges()
    {
        const float zoneDepth = 10f;
        for (int side = 0; side < 4; side++)
        {
            bool alongX = side < 2;
            float sign = side % 2 == 0 ? 1f : -1f;
            Vector3 normalOut = alongX ? new Vector3(0, 0, sign) : new Vector3(sign, 0, 0);
            Vector3 zoneCenter = normalOut * (Half - zoneDepth / 2f);
            Vector3 zoneSize = alongX ? new Vector3(ArenaSize, 4f, zoneDepth) : new Vector3(zoneDepth, 4f, ArenaSize);

            var ramp = new CatapultRamp { Name = $"Katapult{side}", ArenaCenter = Vector3.Zero, Position = zoneCenter + new Vector3(0, 2f, 0) };
            ramp.AddChild(Greybox.BoxShape(zoneSize));
            AddChild(ramp);

            // Sichtbare Rampen-Keile alle 17,5 m.
            for (float t = -Half + 8.75f; t < Half; t += 17.5f)
            {
                Vector3 along = alongX ? new Vector3(t, 0, 0) : new Vector3(0, 0, t);
                var wedge = new MeshInstance3D
                {
                    Mesh = new PrismMesh { Size = new Vector3(zoneDepth, 1.6f, 12f), LeftToRight = 1f, Material = Greybox.Mat(Ramp) },
                    Position = along + normalOut * (Half - zoneDepth / 2f) + new Vector3(0, 0.8f, 0),
                };
                // Prisma steigt nach außen an.
                wedge.LookAtFromPosition(wedge.Position, wedge.Position + Vector3.Up.Cross(normalOut), Vector3.Up);
                AddChild(wedge);
            }

            // Sicherheitswand hinter der Zone (unsichtbar).
            var wall = new StaticBody3D { CollisionLayer = PhysicsLayers.World, CollisionMask = 0, Position = normalOut * (Half + 6f) };
            Vector3 wallSize = alongX ? new Vector3(ArenaSize + 20f, 30f, 2f) : new Vector3(2f, 30f, ArenaSize + 20f);
            wall.AddChild(Greybox.BoxShape(wallSize, new Vector3(0, 15f, 0)));
            AddChild(wall);
        }
    }

    private void BuildProps(RandomNumberGenerator rng)
    {
        float inner = Half - 18f;
        BuildPromenade(rng, inner);
        BuildBeach(rng, inner);

        // Windschutz-Zäune quer über den Strand (leicht)
        for (int i = 0; i < 14; i++)
        {
            Vector3 start = BeachPos(rng, inner);
            bool alongX = rng.Randf() < 0.5f;
            int count = rng.RandiRange(4, 8);
            for (int k = 0; k < count; k++)
            {
                var offset = alongX ? new Vector3(k * 2.1f, 0, 0) : new Vector3(0, 0, k * 2.1f);
                var size = alongX ? new Vector3(2f, 1.1f, 0.25f) : new Vector3(0.25f, 1.1f, 2f);
                Place(BreakableProp.Create(CollisionTier.Light, size, FenceWhite), start + offset);
            }
        }

        // Felsen am Wasser und im flachen Wasser (schwer, Greifhaken-Anker)
        for (int i = 0; i < 18; i++)
        {
            float s = rng.RandfRange(2.5f, 5f);
            var p = new Vector3(rng.RandfRange(BeachLayout.WaterStartX - 15f, inner), 0, rng.RandfRange(-inner, inner));
            Place(BreakableProp.Create(CollisionTier.Heavy, new Vector3(s, s * 0.7f, s), Rock), p);
        }

        // Riesen-Sandburgen (mittel): Trinkgeld-Truhen.
        for (int i = 0; i < 14; i++) Place(Sandcastle(), BeachPos(rng, inner));

        // Sonnencreme-Fässer (leicht): Rutschspur.
        for (int i = 0; i < 30; i++)
            Place(BreakableProp.Create(CollisionTier.Light, new Vector3(1.0f, 1.3f, 1.0f), SunscreenWhite, cylinder: true, kind: PropKind.Sunscreen)
                .With(Greybox.Cylinder(0.52f, 0.25f, SunscreenOrange, new Vector3(0, 1.0f, 0))), BeachPos(rng, inner));

        // Explosive Fässer (leicht, Greifhaken-Ziel): zum Schleudern und als Stoßstangen-Bombe (GDD 6).
        for (int i = 0; i < 45; i++)
            Place(BreakableProp.Create(CollisionTier.Light, new Vector3(1.0f, 1.3f, 1.0f), BarrelRed, cylinder: true, explosive: true), RandomPos(rng, inner));
    }

    /// <summary>Gleich in jedem Biom: drei Fässer am Start und ein fester Testparcours (Richtung −Z) für den Smoke-Test.</summary>
    private void BuildTestCourse()
    {
        foreach (var p in new[] { new Vector3(8f, 0, -20f), new Vector3(-8f, 0, -24f), new Vector3(10f, 0, -30f) })
            Place(BreakableProp.Create(CollisionTier.Light, new Vector3(1.0f, 1.3f, 1.0f), BarrelRed, cylinder: true, explosive: true), p);

        // Zaun, Bude, Poller.
        for (int k = 0; k < 5; k++)
            Place(BreakableProp.Create(CollisionTier.Light, new Vector3(2f, 1.1f, 0.25f), FenceWhite), new Vector3(-4.2f + k * 2.1f, 0, -40f));
        Place(BreakableProp.Create(CollisionTier.Medium, new Vector3(4f, 3f, 3f), Booth), new Vector3(14f, 0, -55f));
        for (int k = 0; k < 4; k++)
            Place(BreakableProp.Create(CollisionTier.Heavy, new Vector3(0.6f, 1.2f, 0.6f), Bollard, cylinder: true), new Vector3(-16f, 0, -50f - k * 3f));
    }

    /// <summary>Promenade im Westen: Holzsteg, Buden zu beiden Seiten, Laternen (Anker), Mülleimer, Hecken dahinter.</summary>
    private void BuildPromenade(RandomNumberGenerator rng, float inner)
    {
        float x = BeachLayout.PromenadeX, w = BeachLayout.PromenadeHalfWidth;
        for (float z = -inner + 6f; z < inner - 6f; z += 16f)
        {
            int side = ((int)((z + inner) / 16f)) % 2 == 0 ? -1 : 1;
            if (rng.Randf() < 0.8f)
                Place(BreakableProp.Create(CollisionTier.Medium, new Vector3(3f, 3f, 4f), BoothColors[rng.RandiRange(0, BoothColors.Length - 1)]), new Vector3(x + side * (w - 2f), 0, z));
            Place(BreakableProp.Create(CollisionTier.Heavy, new Vector3(0.35f, 4f, 0.35f), Lantern, cylinder: true)
                .With(Greybox.Cylinder(0.45f, 0.5f, LanternLight, new Vector3(0, 4.1f, 0))), new Vector3(x - side * w, 0, z + 8f));
            if (rng.Randf() < 0.6f)
                Place(BreakableProp.Create(CollisionTier.Light, new Vector3(0.8f, 1.1f, 0.8f), BinGreen, cylinder: true), new Vector3(x + side * 2.5f, 0, z + 4f));
        }
        // Hecken hinter der Promenade (mittel)
        for (float z = -inner + 10f; z < inner - 10f; z += 13f)
            if (rng.Randf() < 0.7f)
                Place(BreakableProp.Create(CollisionTier.Medium, new Vector3(1.5f, 1.6f, 8f), Hedge), new Vector3(x - w - 5f, 0, z));
        // Poller-Gruppen am Übergang zum Strand (schwer, Greifhaken-Anker)
        for (float z = -inner + 20f; z < inner - 20f; z += 45f)
            for (int k = 0; k < 4; k++)
                Place(BreakableProp.Create(CollisionTier.Heavy, new Vector3(0.6f, 1.2f, 0.6f), Bollard, cylinder: true), new Vector3(x + w + 3f, 0, z + k * 3f));
    }

    /// <summary>Strand zwischen Promenade und Meer: Schirmreihen mit Liegen.</summary>
    private void BuildBeach(RandomNumberGenerator rng, float inner)
    {
        float x0 = BeachLayout.PromenadeX + BeachLayout.PromenadeHalfWidth + 12f, x1 = BeachLayout.WaterStartX - 12f;
        int row = 0;
        for (float z = -inner + 12f; z < inner - 8f; z += 26f, row++)
        {
            float shift = row % 2 == 0 ? 0f : 6f;
            for (float x = x0 + shift; x < x1; x += 12f)
            {
                if (rng.Randf() > 0.55f) continue;
                var p = new Vector3(x + rng.RandfRange(-1.5f, 1.5f), 0, z + rng.RandfRange(-2f, 2f));
                if (BeachLayout.IsReserved(new System.Numerics.Vector2(p.X, p.Z))) continue;
                var color = UmbrellaColors[rng.RandiRange(0, UmbrellaColors.Length - 1)];
                Place(Umbrella(color), p);
                if (rng.Randf() < 0.6f)
                    Place(BreakableProp.Create(CollisionTier.Light, new Vector3(0.8f, 0.4f, 2f), LoungerColors[rng.RandiRange(0, LoungerColors.Length - 1)]), p + new Vector3(1.8f, 0, 0.6f));
            }
        }
    }

    private static BreakableProp Umbrella(Color color)
    {
        // Kollision als Stange (leicht), sichtbar Stange + Schirmdach.
        var prop = BreakableProp.Create(CollisionTier.Light, new Vector3(0.7f, 2.4f, 0.7f), color, cylinder: true, kind: PropKind.Umbrella);
        prop.GetChild<MeshInstance3D>(0).Visible = false;
        prop.AddChild(Greybox.Cylinder(0.06f, 2.3f, FenceWhite, new Vector3(0, 1.15f, 0)));
        prop.AddChild(Greybox.Cylinder(1.5f, 0.6f, color, new Vector3(0, 2.4f, 0), topRadius: 0.05f));
        return prop;
    }

    private static BreakableProp Sandcastle()
    {
        var prop = BreakableProp.Create(CollisionTier.Medium, new Vector3(5f, 1.6f, 5f), SandCastle, kind: PropKind.Sandcastle);
        for (int k = 0; k < 4; k++)
        {
            float sx = k % 2 == 0 ? -1.9f : 1.9f, sz = k < 2 ? -1.9f : 1.9f;
            prop.AddChild(Greybox.Cylinder(0.7f, 1.6f, SandCastle, new Vector3(sx, 2.4f, sz), topRadius: 0.5f));
        }
        prop.AddChild(Greybox.Cylinder(1.0f, 2.2f, SandCastle, new Vector3(0, 2.7f, 0), topRadius: 0.2f));
        prop.AddChild(Greybox.Box(new Vector3(0.05f, 0.5f, 0.7f), Umbrella0, new Vector3(0.1f, 4.0f, 0.3f)));
        return prop;
    }

    /// <summary>Alle Props in Aufbau-Reihenfolge; der Index ist die <see cref="BreakableProp.PropId"/>.</summary>
    public static readonly System.Collections.Generic.List<BreakableProp> Props = new();

    public static BreakableProp? PropById(int id) =>
        id >= 0 && id < Props.Count && IsInstanceValid(Props[id]) ? Props[id] : null;

    /// <summary>Prop außerhalb der Arena (z. B. im Hof) mit fester Netz-Nummer anmelden. Auf Host und Gast in gleicher Reihenfolge aufrufen.</summary>
    public static BreakableProp Register(BreakableProp prop)
    {
        prop.PropId = Props.Count;
        Props.Add(prop);
        return prop;
    }

    private void Place(Node3D node, Vector3 pos)
    {
        AddChild(node);
        node.Position = pos;
        if (node is BreakableProp prop)
        {
            prop.PropId = Props.Count;
            Props.Add(prop);
        }
    }

    private static Vector3 RandomPos(RandomNumberGenerator rng, float extent)
    {
        while (true)
        {
            var p = new Vector3(rng.RandfRange(-extent, extent), 0, rng.RandfRange(-extent, extent));
            if (!BeachLayout.IsReserved(new System.Numerics.Vector2(p.X, p.Z))) return p; // Start und Testparcours frei
        }
    }

    /// <summary>Zufallspunkt auf dem Strand (nicht auf der Promenade, nicht im Wasser).</summary>
    private static Vector3 BeachPos(RandomNumberGenerator rng, float extent)
    {
        float x0 = BeachLayout.PromenadeX + BeachLayout.PromenadeHalfWidth + 6f, x1 = BeachLayout.WaterStartX - 4f;
        while (true)
        {
            var p = new Vector3(rng.RandfRange(x0, x1), 0, rng.RandfRange(-extent, extent));
            if (!BeachLayout.IsReserved(new System.Numerics.Vector2(p.X, p.Z))) return p;
        }
    }
}
