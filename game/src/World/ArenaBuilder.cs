using Godot;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.World;

/// <summary>
/// Baut die Greybox-Strand-Arena (350 × 350 m, GDD 5.4) beim Start aus Code: Boden, Katapult-Zonen
/// an allen vier Kanten, Props aller drei Kollisionsstufen und explosive Fässer. Fester Seed, damit jede
/// Runde gleich aussieht und der Smoke-Test reproduzierbar bleibt. Rund um den Start bleibt Platz frei.
/// </summary>
public partial class ArenaBuilder : Node3D
{
    [Export] public float ArenaSize { get; set; } = 350f;
    [Export] public ulong Seed { get; set; } = 2026;

    private static readonly Color Sand = new(0.87f, 0.79f, 0.56f);
    private static readonly Color FenceWhite = new(0.95f, 0.95f, 0.92f);
    private static readonly Color Umbrella = new(0.95f, 0.35f, 0.35f);
    private static readonly Color BinGreen = new(0.3f, 0.6f, 0.35f);
    private static readonly Color Booth = new(0.62f, 0.45f, 0.3f);
    private static readonly Color Hedge = new(0.25f, 0.5f, 0.25f);
    private static readonly Color Bollard = new(0.95f, 0.8f, 0.1f);
    private static readonly Color Rock = new(0.45f, 0.45f, 0.48f);
    private static readonly Color Ramp = new(1f, 0.55f, 0.15f);
    private static readonly Color BarrelRed = new(0.85f, 0.15f, 0.1f);

    public float Half => ArenaSize / 2f;

    public override void _Ready()
    {
        Props.Clear();
        var rng = new RandomNumberGenerator { Seed = Seed };
        BuildGround();
        BuildEdges();
        BuildProps(rng);
    }

    private void BuildGround()
    {
        var ground = new StaticBody3D { Name = "Ground", CollisionLayer = PhysicsLayers.World, CollisionMask = 0 };
        float size = ArenaSize + 40f;
        ground.AddChild(Greybox.Box(new Vector3(size, 1f, size), Sand, new Vector3(0, -0.5f, 0)));
        ground.AddChild(Greybox.BoxShape(new Vector3(size, 1f, size), new Vector3(0, -0.5f, 0)));
        AddChild(ground);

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

        // Zaunreihen (leicht)
        for (int i = 0; i < 26; i++)
        {
            Vector3 start = RandomPos(rng, inner);
            bool alongX = rng.Randf() < 0.5f;
            int count = rng.RandiRange(4, 9);
            for (int k = 0; k < count; k++)
            {
                var offset = alongX ? new Vector3(k * 2.1f, 0, 0) : new Vector3(0, 0, k * 2.1f);
                var size = alongX ? new Vector3(2f, 1.1f, 0.25f) : new Vector3(0.25f, 1.1f, 2f);
                Place(BreakableProp.Create(CollisionTier.Light, size, FenceWhite), start + offset);
            }
        }
        // Sonnenschirme und Mülleimer (leicht)
        for (int i = 0; i < 70; i++)
            Place(BreakableProp.Create(CollisionTier.Light, new Vector3(1.4f, 2.4f, 1.4f), Umbrella, cylinder: true), RandomPos(rng, inner));
        for (int i = 0; i < 50; i++)
            Place(BreakableProp.Create(CollisionTier.Light, new Vector3(0.8f, 1.1f, 0.8f), BinGreen, cylinder: true), RandomPos(rng, inner));

        // Buden und Hecken (mittel)
        for (int i = 0; i < 30; i++)
            Place(BreakableProp.Create(CollisionTier.Medium, new Vector3(4f, 3f, 3f), Booth), RandomPos(rng, inner));
        for (int i = 0; i < 25; i++)
        {
            bool alongX = rng.Randf() < 0.5f;
            var size = alongX ? new Vector3(8f, 1.6f, 1.5f) : new Vector3(1.5f, 1.6f, 8f);
            Place(BreakableProp.Create(CollisionTier.Medium, size, Hedge), RandomPos(rng, inner));
        }

        // Poller-Gruppen und Felsen (schwer, Greifhaken-Anker)
        for (int i = 0; i < 18; i++)
        {
            Vector3 c = RandomPos(rng, inner);
            for (int k = 0; k < 4; k++)
                Place(BreakableProp.Create(CollisionTier.Heavy, new Vector3(0.6f, 1.2f, 0.6f), Bollard, cylinder: true), c + new Vector3(k * 3f, 0, 0));
        }
        for (int i = 0; i < 20; i++)
        {
            float s = rng.RandfRange(2.5f, 5f);
            Place(BreakableProp.Create(CollisionTier.Heavy, new Vector3(s, s * 0.7f, s), Rock), RandomPos(rng, inner));
        }

        // Explosive Fässer (leicht, Greifhaken-Ziel): zum Schleudern und als Stoßstangen-Bombe (GDD 6).
        for (int i = 0; i < 60; i++)
            Place(BreakableProp.Create(CollisionTier.Light, new Vector3(1.0f, 1.3f, 1.0f), BarrelRed, cylinder: true, explosive: true), RandomPos(rng, inner));
        foreach (var p in new[] { new Vector3(8f, 0, -20f), new Vector3(-8f, 0, -24f), new Vector3(10f, 0, -30f) })
            Place(BreakableProp.Create(CollisionTier.Light, new Vector3(1.0f, 1.3f, 1.0f), BarrelRed, cylinder: true, explosive: true), p);

        // Ein fester Testparcours vor dem Start (Richtung −Z): Zaun, Bude, Poller.
        for (int k = 0; k < 5; k++)
            Place(BreakableProp.Create(CollisionTier.Light, new Vector3(2f, 1.1f, 0.25f), FenceWhite), new Vector3(-4.2f + k * 2.1f, 0, -40f));
        Place(BreakableProp.Create(CollisionTier.Medium, new Vector3(4f, 3f, 3f), Booth), new Vector3(14f, 0, -55f));
        for (int k = 0; k < 4; k++)
            Place(BreakableProp.Create(CollisionTier.Heavy, new Vector3(0.6f, 1.2f, 0.6f), Bollard, cylinder: true), new Vector3(-16f, 0, -50f - k * 3f));
    }

    /// <summary>Alle Props in Aufbau-Reihenfolge; der Index ist die <see cref="BreakableProp.PropId"/>.</summary>
    public static readonly System.Collections.Generic.List<BreakableProp> Props = new();

    public static BreakableProp? PropById(int id) =>
        id >= 0 && id < Props.Count && IsInstanceValid(Props[id]) ? Props[id] : null;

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
            bool startArea = p.Length() < 25f;
            bool testCorridor = Mathf.Abs(p.X) < 30f && p.Z > -120f && p.Z < 25f;
            if (!startArea && !testCorridor) return p; // Start und Testparcours frei
        }
    }
}
