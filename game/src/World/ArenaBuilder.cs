using Godot;
using ZweiAmSteuer.Core.World;
using ZweiAmSteuer.Net;

namespace ZweiAmSteuer.World;

/// <summary>
/// Baut die Strandpromenade (350 × 350 m, GDD 5.4/10.2, Aufgabe 3.8) beim Start aus Code: Boden mit Promenade,
/// Strand und flachem Wasser, Katapult-Zonen an allen vier Kanten, Props aller drei Kollisionsstufen,
/// Schirmreihen, Sandburgen, Sonnencreme- und explosive Fässer. Fester Seed, damit jede
/// Runde gleich aussieht und der Smoke-Test reproduzierbar bleibt. Rund um den Start bleibt Platz frei.
/// Welches Biom gebaut wird, steht in <see cref="NetSession.Biome"/> (Campingplatz: <c>ArenaBuilder.Camping.cs</c>, Kleingarten: <c>ArenaBuilder.Garden.cs</c>).
/// </summary>
public partial class ArenaBuilder : Node3D
{
    [Export] public float ArenaSize { get; set; } = 350f;
    [Export] public ulong Seed { get; set; } = 2026;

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
    private static readonly Color BinGreen = new(0.3f, 0.6f, 0.35f);
    private static readonly Color BoothBrown = new(0.62f, 0.45f, 0.3f);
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
        else if (Biome == BiomeId.Garden)
        {
            BuildGardenGround();
            BuildEdges();
            BuildGardenProps(rng);
        }
        else if (Biome == BiomeId.Harbour)
        {
            BuildHarbourGround();
            BuildEdges();
            BuildHarbourProps(rng);
        }
        else if (Biome == BiomeId.Volcano)
        {
            BuildVolcanoGround();
            BuildEdges();
            BuildVolcanoProps(rng);
        }
        else
        {
            BuildGround();
            BuildEdges();
            BuildProps(rng);
        }
        BuildTestCourse();
        BuildHookPosts();

        // Grafikplan Schritt 2 (09.12.2026): Pixelmuster auf flachen Flächen, Licht und Umland je Biom.
        SurfaceLook.Apply(this, SurfaceFor);
        AddChild(BiomeLook.BuildSurroundings(Biome, Half, Seed));
        if (GetParent() is { } main)
            BiomeLook.ApplyLight(main, Biome);
        if (Biome is BiomeId.Camping or BiomeId.Harbour) LookTrials.ApplyWater(this);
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

    /// <summary>Gleich in jedem Biom: drei Fässer am Start und ein fester Testparcours (Richtung −Z) für den Smoke-Test.</summary>
    private void BuildTestCourse()
    {
        foreach (var p in new[] { new Vector3(8f, 0, -20f), new Vector3(-8f, 0, -24f), new Vector3(10f, 0, -30f) })
            Place(BreakableProp.Create(CollisionTier.Light, new Vector3(1.0f, 1.3f, 1.0f), BarrelRed, cylinder: true, explosive: true), p);

        // Zaun, Bude, Poller.
        for (int k = 0; k < 5; k++)
            Place(BreakableProp.Create(CollisionTier.Light, new Vector3(2f, 1.1f, 0.25f), FenceWhite), new Vector3(-4.2f + k * 2.1f, 0, -40f));
        Place(BreakableProp.Create(CollisionTier.Medium, new Vector3(4f, 3f, 3f), BoothBrown), new Vector3(14f, 0, -55f));
        for (int k = 0; k < 4; k++)
            Place(BreakableProp.Create(CollisionTier.Heavy, new Vector3(0.6f, 1.2f, 0.6f), Bollard, cylinder: true), new Vector3(-16f, 0, -50f - k * 3f));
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

    /// <summary>Stellt <paramref name="node"/> in die Arena. False, wenn dort ein Greif-Poller Platz braucht (dann ist es verworfen).</summary>
    private bool Place(Node3D node, Vector3 pos)
    {
        if (BlockedByHookPost(node, pos))
        {
            node.Free();
            return false;
        }
        AddChild(node);
        node.Position = pos;
        if (node is BreakableProp prop)
        {
            prop.PropId = Props.Count;
            Props.Add(prop);
        }
        return true;
    }

    private static Vector3 RandomPos(RandomNumberGenerator rng, float extent)
    {
        while (true)
        {
            var p = new Vector3(rng.RandfRange(-extent, extent), 0, rng.RandfRange(-extent, extent));
            if (!BeachLayout.IsReserved(new System.Numerics.Vector2(p.X, p.Z))) return p; // Start und Testparcours frei
        }
    }
}
