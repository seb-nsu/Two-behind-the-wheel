using Godot;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.World;

/// <summary>
/// Campingplatz (Biom 2, GDD 10.2, Paket C-38) als Greybox: Rasen mit Kies-Gassen im 32-m-Raster
/// (<see cref="CampingLayout"/>), zwei breite Hauptstraßen durch den Start, dazwischen Parzellen mit Wohnwagen,
/// Zelten, Picknick-Tischen und Hecken. Interaktiv: Propangas-Flaschen (Kettenreaktion), Dixi-Klos (Stinkwolke),
/// ausgebrannte Wohnwagen (schwer, Greifhaken-Anker für 180°-Drifts). Keine Modelle und Texturen (kommen nach S-09).
/// </summary>
public partial class ArenaBuilder
{
    private static readonly Color Grass = new(0.42f, 0.62f, 0.3f);
    private static readonly Color GrassLine = new(0.38f, 0.57f, 0.27f);
    private static readonly Color Gravel = new(0.55f, 0.52f, 0.46f);
    private static readonly Color CaravanWhite = new(0.94f, 0.92f, 0.84f);
    private static readonly Color CaravanStripe = new(0.3f, 0.55f, 0.85f);
    private static readonly Color CaravanBurnt = new(0.18f, 0.17f, 0.17f);
    private static readonly Color Rust = new(0.45f, 0.25f, 0.15f);
    private static readonly Color[] TentColors = { new(0.95f, 0.55f, 0.15f), new(0.2f, 0.65f, 0.35f), new(0.85f, 0.25f, 0.3f), new(0.3f, 0.45f, 0.85f) };
    private static readonly Color Table = new(0.55f, 0.38f, 0.22f);
    private static readonly Color PropaneGrey = new(0.75f, 0.77f, 0.8f);
    private static readonly Color PropaneRed = new(0.85f, 0.2f, 0.15f);
    private static readonly Color ToiletBlue = new(0.15f, 0.4f, 0.85f);
    private static readonly Color ToiletRoof = new(0.92f, 0.92f, 0.95f);
    private static readonly Color FencePost = new(0.6f, 0.45f, 0.3f);

    private void BuildCampingGround()
    {
        var ground = new StaticBody3D { Name = "Ground", CollisionLayer = PhysicsLayers.World, CollisionMask = 0 };
        float size = ArenaSize + 40f;
        ground.AddChild(Greybox.Box(new Vector3(size, 1f, size), Grass, new Vector3(0, -0.5f, 0)));
        ground.AddChild(Greybox.BoxShape(new Vector3(size, 1f, size), new Vector3(0, -0.5f, 0)));
        AddChild(ground);

        // Kies-Gassen und Hauptstraßen (nur Optik, gleiche Höhe wie der Rasen).
        float len = CampingLayout.Inner * 2f;
        foreach (float c in CampingLayout.LaneCenters)
        {
            float w = Mathf.Abs(c) < 0.1f ? CampingLayout.MainRoadWidth : CampingLayout.LaneWidth;
            AddChild(Greybox.Box(new Vector3(w, 0.04f, len), Gravel, new Vector3(c, 0.02f, 0)));
            AddChild(Greybox.Box(new Vector3(len, 0.045f, w), Gravel, new Vector3(0, 0.022f, c)));
        }
        // Rasen-Raster wie am Strand, damit Tempo und Richtung lesbar bleiben.
        for (float p = -Half; p <= Half + 0.1f; p += 25f)
        {
            AddChild(Greybox.Box(new Vector3(ArenaSize, 0.01f, 0.3f), GrassLine, new Vector3(0, 0.005f, p)));
            AddChild(Greybox.Box(new Vector3(0.3f, 0.01f, ArenaSize), GrassLine, new Vector3(p, 0.005f, 0)));
        }
    }

    private void BuildCampingProps(RandomNumberGenerator rng)
    {
        float plotHalf = CampingLayout.PlotHalf;
        foreach (var c in CampingLayout.PlotCenters())
        {
            var center = new Vector3(c.X, 0, c.Y);
            // Vier Parzellen je Block.
            for (int q = 0; q < 4; q++)
            {
                float sx = q % 2 == 0 ? -1f : 1f, sz = q < 2 ? -1f : 1f;
                var plot = center + new Vector3(sx * plotHalf / 2f, 0, sz * plotHalf / 2f);
                if (CampingLayout.IsReserved(new System.Numerics.Vector2(plot.X, plot.Z))) continue;
                BuildPlot(rng, plot, alongX: rng.Randf() < 0.5f);
            }
            // Hecken an zwei Blockkanten, mit Lücke in der Mitte (Abkürzung für Mutige).
            for (int side = 0; side < 2; side++)
            {
                if (rng.Randf() < 0.25f) continue;
                bool alongX = side == 0;
                float off = (rng.Randf() < 0.5f ? -1f : 1f) * (plotHalf - 0.8f);
                for (int k = -1; k <= 1; k += 2)
                {
                    var pos = center + (alongX ? new Vector3(k * plotHalf * 0.55f, 0, off) : new Vector3(off, 0, k * plotHalf * 0.55f));
                    var size = alongX ? new Vector3(plotHalf * 0.8f, 1.4f, 1.2f) : new Vector3(1.2f, 1.4f, plotHalf * 0.8f);
                    Place(BreakableProp.Create(CollisionTier.Medium, size, Hedge), pos);
                }
            }
        }

        // Dixi-Klos an den Gassen-Kreuzungen (versetzt an den Rand, damit die Kreuzung frei bleibt).
        var lanes = CampingLayout.LaneCenters;
        foreach (float x in lanes)
        foreach (float z in lanes)
        {
            if (rng.Randf() > 0.3f) continue;
            float edge = CampingLayout.LaneWidth / 2f + 1.2f;
            var p = new Vector3(x + edge, 0, z + edge);
            if (CampingLayout.IsReserved(new System.Numerics.Vector2(p.X, p.Z)) || Mathf.Abs(p.X) > CampingLayout.Inner || Mathf.Abs(p.Z) > CampingLayout.Inner) continue;
            Place(Toilet(), p);
        }

        // Explosive Fässer auf den Gassen (weniger als am Strand, dafür gibt es Gasflaschen).
        for (int i = 0; i < 24; i++)
        {
            float lane = lanes[rng.RandiRange(0, lanes.Count - 1)];
            float along = rng.RandfRange(-CampingLayout.Inner + 10f, CampingLayout.Inner - 10f);
            var p = rng.Randf() < 0.5f ? new Vector3(lane + rng.RandfRange(-2f, 2f), 0, along) : new Vector3(along, 0, lane + rng.RandfRange(-2f, 2f));
            if (CampingLayout.IsReserved(new System.Numerics.Vector2(p.X, p.Z))) continue;
            Place(BreakableProp.Create(CollisionTier.Light, new Vector3(1.0f, 1.3f, 1.0f), BarrelRed, cylinder: true, explosive: true), p);
        }
    }

    /// <summary>Eine Parzelle (ca. 12 × 12 m): Wohnwagen, ausgebrannter Wohnwagen, Zelt oder Picknick, oft mit Gasflaschen.</summary>
    private void BuildPlot(RandomNumberGenerator rng, Vector3 plot, bool alongX)
    {
        float roll = rng.Randf();
        var side = alongX ? new Vector3(0, 0, 2.6f) : new Vector3(2.6f, 0, 0);
        if (roll < 0.38f)
        {
            Place(Caravan(alongX, burnt: false), plot);
            if (rng.Randf() < 0.55f) PropaneGroup(rng, plot + side);
            if (rng.Randf() < 0.4f) Place(PicnicTable(alongX), plot - side * 1.4f);
        }
        else if (roll < 0.5f)
        {
            Place(Caravan(alongX, burnt: true), plot);
            if (rng.Randf() < 0.35f) PropaneGroup(rng, plot - side);
        }
        else if (roll < 0.82f)
        {
            int tents = rng.RandiRange(1, 2);
            for (int t = 0; t < tents; t++)
                Place(Tent(TentColors[rng.RandiRange(0, TentColors.Length - 1)]), plot + side * (t == 0 ? -0.8f : 1.2f));
            if (rng.Randf() < 0.5f) PropaneGroup(rng, plot + new Vector3(2.5f, 0, -2.5f));
        }
        else
        {
            Place(PicnicTable(alongX), plot);
            // Zaun aus Holzlatten an einer Seite.
            for (int k = -2; k <= 2; k++)
            {
                var offset = alongX ? new Vector3(k * 2.1f, 0, 4.5f) : new Vector3(4.5f, 0, k * 2.1f);
                var size = alongX ? new Vector3(2f, 1.0f, 0.2f) : new Vector3(0.2f, 1.0f, 2f);
                Place(BreakableProp.Create(CollisionTier.Light, size, FencePost), plot + offset);
            }
        }
    }

    private void PropaneGroup(RandomNumberGenerator rng, Vector3 at)
    {
        int n = rng.RandiRange(1, 3);
        for (int k = 0; k < n; k++) Place(Propane(), at + new Vector3(k * 0.9f, 0, (k % 2) * 0.7f));
    }

    private static BreakableProp Caravan(bool alongX, bool burnt)
    {
        var size = alongX ? new Vector3(6f, 2.6f, 2.4f) : new Vector3(2.4f, 2.6f, 6f);
        // Intakt: mittel (zerbricht beim Rammen mit Tempo). Ausgebrannt: schwer, Greifhaken-Anker (GDD 10.2).
        var prop = BreakableProp.Create(burnt ? CollisionTier.Heavy : CollisionTier.Medium, size, burnt ? CaravanBurnt : CaravanWhite);
        var stripe = alongX ? new Vector3(6.05f, 0.35f, 2.45f) : new Vector3(2.45f, 0.35f, 6.05f);
        prop.AddChild(Greybox.Box(stripe, burnt ? Rust : CaravanStripe, new Vector3(0, 1.3f, 0)));
        return prop;
    }

    private static BreakableProp Tent(Color color)
    {
        // Kollision als flache Box (leicht), sichtbar ein Dach-Prisma.
        var prop = BreakableProp.Create(CollisionTier.Light, new Vector3(2.6f, 1.6f, 2.6f), color);
        prop.GetChild<MeshInstance3D>(0).Visible = false;
        prop.AddChild(new MeshInstance3D
        {
            Mesh = new PrismMesh { Size = new Vector3(2.6f, 1.6f, 2.6f), Material = Greybox.Mat(color) },
            Position = new Vector3(0, 0.8f, 0),
        });
        return prop;
    }

    private static BreakableProp PicnicTable(bool alongX)
    {
        var size = alongX ? new Vector3(2.2f, 0.8f, 1.2f) : new Vector3(1.2f, 0.8f, 2.2f);
        return BreakableProp.Create(CollisionTier.Light, size, Table);
    }

    private static BreakableProp Propane() =>
        BreakableProp.Create(CollisionTier.Light, new Vector3(0.6f, 1.1f, 0.6f), PropaneGrey, cylinder: true, explosive: true, kind: PropKind.Propane)
            .With(Greybox.Cylinder(0.2f, 0.2f, PropaneRed, new Vector3(0, 1.2f, 0)));

    private static BreakableProp Toilet() =>
        BreakableProp.Create(CollisionTier.Medium, new Vector3(1.4f, 2.4f, 1.4f), ToiletBlue, kind: PropKind.Toilet)
            .With(Greybox.Box(new Vector3(1.5f, 0.15f, 1.5f), ToiletRoof, new Vector3(0, 2.45f, 0)));
}
