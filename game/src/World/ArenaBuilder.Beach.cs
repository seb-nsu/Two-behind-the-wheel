using Godot;
using ZweiAmSteuer.Core.World;
using CVec2 = System.Numerics.Vector2;

namespace ZweiAmSteuer.World;

/// <summary>
/// Strandpromenade (Biom 1, GDD 10.2, Aufgabe 3.8), überarbeitet am 06.12.2026 nach Sebastians Testlauf: Der Strand soll
/// auf einen Blick als Strand erkennbar sein. Zonen stehen in <see cref="BeachLayout"/>: Häuserzeile, Promenade mit Palmen,
/// Dünen mit Strandhafer, Bohlenwege, Strandkörbe, Schirme mit Handtüchern, Volleyballfeld, Strandbar, Schwimmmeister-Türme,
/// Rettungsstation, Boote, Brandung, Bojenkette und Seebrücke. Wurfgegenstände für den Greifhaken: Fässer, Sonnencreme,
/// Kühlboxen, Wasserbälle. Alles Greybox aus Code, fester Seed.
/// </summary>
public partial class ArenaBuilder
{
    private static readonly Color BeachSand = new(0.86f, 0.7f, 0.44f);
    private static readonly Color SandLight = new(0.9f, 0.76f, 0.5f);
    private static readonly Color SandDark = new(0.8f, 0.63f, 0.4f);
    private static readonly Color DuneGrass = new(0.55f, 0.65f, 0.3f);
    private static readonly Color Shallow = new(0.25f, 0.75f, 0.8f, 0.8f);
    private static readonly Color Deep = new(0.1f, 0.4f, 0.7f, 0.9f);
    private static readonly Color Foam = new(0.95f, 0.98f, 1f, 0.75f);
    private static readonly Color Plank = new(0.66f, 0.5f, 0.32f);
    private static readonly Color PlankDark = new(0.5f, 0.36f, 0.22f);
    private static readonly Color PalmTrunk = new(0.55f, 0.42f, 0.28f);
    private static readonly Color PalmLeaf = new(0.2f, 0.6f, 0.25f);
    private static readonly Color LifeguardRed = new(0.9f, 0.15f, 0.12f);
    private static readonly Color RingOrange = new(1f, 0.45f, 0.1f);
    private static readonly Color Wicker = new(0.85f, 0.75f, 0.55f);
    private static readonly Color Thatch = new(0.8f, 0.65f, 0.35f);
    private static readonly Color CoolerBlue = new(0.15f, 0.45f, 0.9f);
    private static readonly Color WindowDark = new(0.2f, 0.3f, 0.4f);
    private static readonly Color[] HouseColors = { new(0.98f, 0.9f, 0.75f), new(0.6f, 0.85f, 0.9f), new(0.98f, 0.7f, 0.65f), new(0.95f, 0.95f, 0.9f), new(0.75f, 0.9f, 0.7f) };
    private static readonly Color[] StripeColors = { new(0.2f, 0.45f, 0.9f), new(0.9f, 0.2f, 0.2f), new(0.1f, 0.65f, 0.55f), new(0.98f, 0.75f, 0.1f) };
    private static readonly Color[] TowelColors = { new(0.95f, 0.3f, 0.5f), new(0.3f, 0.7f, 0.95f), new(1f, 0.85f, 0.2f), new(0.5f, 0.85f, 0.4f), new(0.95f, 0.55f, 0.15f) };
    private static readonly Color[] BoatColors = { new(0.95f, 0.95f, 0.95f), new(0.9f, 0.3f, 0.2f), new(0.2f, 0.5f, 0.85f) };

    private void BuildGround()
    {
        float size = ArenaSize + 40f;
        float len = size;
        var ground = new StaticBody3D { Name = "Ground", CollisionLayer = PhysicsLayers.World, CollisionMask = 0 };
        ground.AddChild(Greybox.Box(new Vector3(size, 1f, size), BeachSand, new Vector3(0, -0.5f, 0)));
        ground.AddChild(Greybox.BoxShape(new Vector3(size, 1f, size), new Vector3(0, -0.5f, 0)));
        AddChild(ground);

        // Sandflecken in zwei Tönen statt Rasterlinien: Tempo und Richtung bleiben lesbar, der Boden wirkt wie Sand.
        var rng = new RandomNumberGenerator { Seed = Seed + 7 };
        for (int i = 0; i < 110; i++)
        {
            float x = rng.RandfRange(BeachLayout.DuneMinX, BeachLayout.WetSandX - 4f), z = rng.RandfRange(-Half, Half);
            float r = rng.RandfRange(2f, 6f);
            var patch = Greybox.Cylinder(r, 0.02f, rng.Randf() < 0.5f ? SandLight : SandDark, new Vector3(x, 0.01f + i * 0.0001f, z));
            patch.Scale = new Vector3(1f, 1f, rng.RandfRange(0.5f, 1.4f));
            patch.RotationDegrees = new Vector3(0, rng.RandfRange(0f, 180f), 0);
            AddChild(patch);
        }

        // Promenade (Holzsteg mit Bohlen) und Häuserzeile dahinter auf Pflaster.
        AddChild(Greybox.Box(new Vector3(BeachLayout.PromenadeHalfWidth * 2f, 0.06f, len), Plank, new Vector3(BeachLayout.PromenadeX, 0.03f, 0)));
        for (float z = -Half - 18f; z < Half + 18f; z += 2.4f)
            AddChild(Greybox.Box(new Vector3(BeachLayout.PromenadeHalfWidth * 2f, 0.07f, 0.12f), PlankDark, new Vector3(BeachLayout.PromenadeX, 0.035f, z)));
        AddChild(Greybox.Box(new Vector3(30f, 0.05f, len), new Color(0.7f, 0.68f, 0.64f), new Vector3(BeachLayout.HouseRowX - 1f, 0.025f, 0)));

        // Bohlenwege quer über den Strand bis ans Wasser.
        foreach (float pz in BeachLayout.PathZ)
        {
            float x0 = BeachLayout.PromenadeX + BeachLayout.PromenadeHalfWidth, x1 = BeachLayout.WetSandX;
            AddChild(Greybox.Box(new Vector3(x1 - x0, 0.05f, BeachLayout.PathHalfWidth * 2f), Plank, new Vector3((x0 + x1) / 2f, 0.025f, pz)));
            for (float x = x0 + 1f; x < x1; x += 1.6f)
                AddChild(Greybox.Box(new Vector3(0.1f, 0.06f, BeachLayout.PathHalfWidth * 2f), PlankDark, new Vector3(x, 0.03f, pz)));
        }

        // Nasser Sand, Brandung, flaches und tiefes Wasser.
        AddChild(Greybox.Box(new Vector3(BeachLayout.WaterStartX - BeachLayout.WetSandX, 0.03f, len), WetSand, new Vector3((BeachLayout.WetSandX + BeachLayout.WaterStartX) / 2f, 0.015f, 0)));
        float shallowW = BeachLayout.DeepWaterX - BeachLayout.WaterStartX;
        AddChild(WaterSheet("FlachesWasser", shallowW, len, Shallow, BeachLayout.WaterStartX + shallowW / 2f, 0.1f));
        float deepW = Half + 20f - BeachLayout.DeepWaterX;
        AddChild(WaterSheet("TiefesWasser", deepW, len, Deep, BeachLayout.DeepWaterX + deepW / 2f, 0.11f));
        var surf = new SurfLine { Name = "Brandung", Position = new Vector3(BeachLayout.WaterStartX, 0.13f, 0) };
        // Drei Schaumkronen-Reihen aus Stücken mit Lücken, damit es nach Wellen aussieht und nicht nach Fahrbahnmarkierung.
        var foamMat = Greybox.Mat(Foam, unshaded: true);
        for (int k = 0; k < 3; k++)
        {
            var row = new Node3D { Position = new Vector3(k * 4f, 0, 0) };
            for (float z = -Half - 18f; z < Half + 18f; z += rng.RandfRange(6f, 14f))
            {
                float l = rng.RandfRange(4f, 11f);
                row.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.6f - k * 0.15f, 0.03f, l), Material = foamMat }, Position = new Vector3(rng.RandfRange(-0.6f, 0.6f), 0, z) });
            }
            surf.AddChild(row);
        }
        AddChild(surf);
    }

    private static MeshInstance3D WaterSheet(string name, float w, float len, Color c, float x, float y) => new()
    {
        Name = name,
        Mesh = new BoxMesh { Size = new Vector3(w, 0.05f, len), Material = Greybox.Mat(c, unshaded: true) },
        Position = new Vector3(x, y, 0),
    };

    private void BuildProps(RandomNumberGenerator rng)
    {
        float inner = Half - 18f;
        BuildHouseRow(rng);
        BuildPromenade(rng, inner);
        BuildDunes(rng, inner);
        BuildPathDetails();
        BuildCamps(rng);
        BuildVolleyball();
        BuildBeachBar();
        BuildLifeguards();
        BuildShore(rng, inner);
        BuildWaterProps(rng, inner);
        BuildLandmarks(rng);
        BuildStartBay();
        BuildDepots(rng, BeachLayout.Depots);
        BuildSandLife();
    }

    /// <summary>
    /// Erstes Bild am Strand (Gutachten 18.12.2026, Punkt 25): der Wagen steht an der Wasserkante, rechts das Meer,
    /// links ein Strandkiosk mit Schirmen und Liegen, vorn Handtücher und Sandburg, voraus die Rettungsstation.
    /// Fahrspur nach vorn (−Z) und zum Wasser bleibt frei. Eigener Zufall, damit der Rest des Strands gleich bleibt.
    /// </summary>
    private void BuildStartBay()
    {
        var rng = new RandomNumberGenerator { Seed = Seed + 25 };
        var s = new Vector3(BeachLayout.ArenaStart.X, 0, BeachLayout.ArenaStart.Y);
        var k = BeachLayout.StartKiosk;
        var kiosk = Booth(rng);
        kiosk.RotationDegrees = new Vector3(0, 90f, 0); // Theke zum Wasser
        Place(kiosk, new Vector3(k.X, 0, k.Y));
        Place(Bench(), new Vector3(k.X + 3.5f, 0, k.Y + 3.5f));
        Place(Cooler(), new Vector3(k.X + 2.6f, 0, k.Y - 2.8f));
        // Schirme mit Liegen in zwei Reihen links vor dem Wagen.
        for (int i = 0; i < 4; i++)
        {
            var p = s + new Vector3(-10.5f + (i % 2) * 4.2f, 0, -6f - (i / 2) * 7f + (i % 2) * 1.5f);
            Place(Umbrella(UmbrellaColors[i % UmbrellaColors.Length]), p);
            Place(Lounger(LoungerColors[i % LoungerColors.Length]), p + new Vector3(1.6f, 0, 0.4f));
            AddChild(Towel(rng, p + new Vector3(-1.6f, 0, rng.RandfRange(-0.6f, 0.6f))));
        }
        // Am nassen Sand: Sandburg, Eimer, Wasserball, Surfbretter.
        Place(Sandcastle(), s + new Vector3(6.5f, 0, -9f));
        AddBucket(rng, s + new Vector3(5f, 0, -7f));
        Place(BeachBall(), s + new Vector3(8f, 0, 4f));
        SurfRack(s + new Vector3(-3.5f, 0, 9f), 3);
        Place(BeachFlag(StripeColors[0]), s + new Vector3(10f, 0, 8f));
    }

    /// <summary>
    /// Feste Orientierungspunkte statt Streugut: Kioske an den Kreuzungen, Sonnensegel, Beachflags an den Enden der
    /// Fahrbahnen (man sieht von weitem, wo es frei durchgeht).
    /// </summary>
    private void BuildLandmarks(RandomNumberGenerator rng)
    {
        string[] kioskSigns = { "EIS", "POMMES", "LIEGESTÜHLE", "TRETBOOTE" };
        for (int i = 0; i < BeachLayout.Kiosks.Length; i++)
        {
            var k = BeachLayout.Kiosks[i];
            var kiosk = Booth(rng);
            kiosk.AddChild(new Label3D { Text = kioskSigns[i % kioskSigns.Length], FontSize = 64, PixelSize = 0.025f, OutlineSize = 10, Modulate = Paint, Position = new Vector3(0, 3.6f, 0), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled });
            Place(kiosk, new Vector3(k.X, 0, k.Y));
            for (int s = -1; s <= 1; s += 2) Place(Bench(), new Vector3(k.X + s * 3f, 0, k.Y + 3.5f));
        }
        for (int i = 0; i < BeachLayout.Pavilions.Length; i++)
        {
            var p = BeachLayout.Pavilions[i];
            Place(Pavilion(StripeColors[(i + 1) % StripeColors.Length]), new Vector3(p.X, 0, p.Y));
        }
        // Beachflags paarweise an beiden Enden jeder Längs-Fahrbahn und an der Querfahrbahn.
        int n = 0;
        foreach (float x in BeachLayout.DriveLaneX)
            foreach (float z in new[] { -150f, 150f })
                for (int s = -1; s <= 1; s += 2)
                    Place(BeachFlag(StripeColors[n++ % StripeColors.Length]), new Vector3(x + s * (BeachLayout.DriveLaneHalfWidth + 0.8f), 0, z));
        foreach (float z in BeachLayout.CrossLaneZ)
            for (int s = -1; s <= 1; s += 2)
                Place(BeachFlag(StripeColors[n++ % StripeColors.Length]), new Vector3(BeachLayout.DuneMaxX + 6f, 0, z + s * (BeachLayout.DriveLaneHalfWidth + 0.8f)));
    }

    // ---------- Häuserzeile und Promenade ----------

    private void BuildHouseRow(RandomNumberGenerator rng)
    {
        string[] signs = { "HOTEL MEERBLICK", "EISDIELE", "KIOSK", "FISCHBRÖTCHEN", "SURFSHOP", "PENSION MÖWE" };
        int n = 0;
        for (float z = -Half + 8f; z < Half - 8f; n++)
        {
            float w = rng.RandfRange(12f, 20f), h = rng.RandfRange(6f, 13f), d = 12f;
            var c = HouseColors[rng.RandiRange(0, HouseColors.Length - 1)];
            var house = BreakableProp.Create(CollisionTier.Heavy, new Vector3(d, h, w - 1f), c);
            house.Kind = PropKind.Plain;
            // Dach, Fenster zur Promenade (+X), Markise über der Tür.
            house.AddChild(Greybox.Box(new Vector3(d + 0.6f, 0.5f, w - 0.4f), StripeColors[n % StripeColors.Length].Darkened(0.2f), new Vector3(0, h + 0.25f, 0)));
            for (float wy = 2.6f; wy < h - 1f; wy += 3f)
                for (float wz = -w / 2f + 2.2f; wz < w / 2f - 1.5f; wz += 3f)
                    house.AddChild(Greybox.Box(new Vector3(0.1f, 1.4f, 1.4f), WindowDark, new Vector3(d / 2f + 0.02f, wy, wz)));
            var awning = Greybox.Box(new Vector3(2.2f, 0.15f, w * 0.6f), StripeColors[(n + 1) % StripeColors.Length], new Vector3(d / 2f + 1.1f, 2.6f, 0));
            awning.RotationDegrees = new Vector3(0, 0, -15f);
            house.AddChild(awning);
            if (n % 2 == 0)
                house.AddChild(new Label3D
                {
                    Text = signs[(n / 2) % signs.Length], FontSize = 72, PixelSize = 0.03f, OutlineSize = 12,
                    Modulate = new Color(0.15f, 0.2f, 0.45f), Position = new Vector3(d / 2f + 0.15f, h - 0.8f, 0),
                    RotationDegrees = new Vector3(0, 90f, 0), DoubleSided = false,
                });
            Place(house, new Vector3(BeachLayout.HouseRowX, 0, z + w / 2f));
            z += w;
        }
    }

    /// <summary>Promenade: Palmen zu beiden Seiten, Buden, Laternen (Anker), Bänke, Mülleimer, Poller zum Strand.</summary>
    private void BuildPromenade(RandomNumberGenerator rng, float inner)
    {
        float x = BeachLayout.PromenadeX, w = BeachLayout.PromenadeHalfWidth;
        for (float z = -inner + 4f; z < inner - 4f; z += 20f)
        {
            Place(WithModel(Palm(rng), "strand_palme", rng.RandfRange(0f, 360f), rng.RandfRange(0.85f, 1.1f)), new Vector3(x - w + 1f, 0, z));
            Place(WithModel(Palm(rng), "strand_palme", rng.RandfRange(0f, 360f), rng.RandfRange(0.85f, 1.1f)), new Vector3(x + w - 1f, 0, z + 10f));
        }
        for (float z = -inner + 10f; z < inner - 6f; z += 16f)
        {
            int side = ((int)((z + inner) / 16f)) % 2 == 0 ? -1 : 1;
            if (rng.Randf() < 0.75f) Place(Booth(rng), new Vector3(x + side * (w - 2.2f), 0, z));
            Place(WithModel(BreakableProp.Create(CollisionTier.Heavy, new Vector3(0.35f, 4f, 0.35f), Lantern, cylinder: true)
                .With(Greybox.Cylinder(0.45f, 0.5f, LanternLight, new Vector3(0, 4.1f, 0))), "strand_laterne"), new Vector3(x - side * 3.5f, 0, z + 8f));
            Glow(new Vector3(x - side * 3.5f, 4f, z + 8f), WarmLight, 10f);
            if (rng.Randf() < 0.7f) Place(Bench(), new Vector3(x - side * (w - 1.5f), 0, z + 4f));
            if (rng.Randf() < 0.6f)
                Place(WithModel(BreakableProp.Create(CollisionTier.Light, new Vector3(0.8f, 1.1f, 0.8f), BinGreen, cylinder: true), "strand_muelleimer"), new Vector3(x + side * 2.5f, 0, z + 4f));
        }
        for (float z = -inner + 20f; z < inner - 20f; z += 45f)
            for (int k = 0; k < 4; k++)
                Place(WithModel(BreakableProp.Create(CollisionTier.Heavy, new Vector3(0.6f, 1.2f, 0.6f), Bollard, cylinder: true), "strand_poller"), new Vector3(x + w + 2f, 0, z + k * 3f));
    }

    private void BuildDunes(RandomNumberGenerator rng, float inner)
    {
        for (float z = -inner; z < inner; z += rng.RandfRange(7f, 11f))
        {
            var p = new Vector3(rng.RandfRange(BeachLayout.DuneMinX + 3f, BeachLayout.DuneMaxX - 3f), 0, z);
            if (BeachLayout.OnPath(new CVec2(p.X, p.Z)) || OnPathMargin(p.Z, 3f)) continue;
            float r = rng.RandfRange(3f, 5f);
            var dune = BreakableProp.Create(CollisionTier.Medium, new Vector3(r * 1.4f, 1.3f, r * 1.4f), SandLight);
            dune.GetChild<MeshInstance3D>(0).Visible = false;
            dune.AddChild(Greybox.Cylinder(r, 1.4f, SandLight, new Vector3(0, 0.7f, 0), topRadius: r * 0.45f));
            for (int k = 0; k < 6; k++)
            {
                float a = k * Mathf.Tau / 6f + rng.Randf();
                var tuft = Greybox.Box(new Vector3(0.12f, 0.9f, 0.12f), DuneGrass, new Vector3(Mathf.Cos(a) * r * 0.5f, 1.6f, Mathf.Sin(a) * r * 0.5f));
                tuft.RotationDegrees = new Vector3(rng.RandfRange(-20f, 20f), 0, rng.RandfRange(-20f, 20f));
                dune.AddChild(tuft);
            }
            Place(dune, p);
        }
        // Strandhafer verstreut am Dünenrand (nur Deko).
        for (int i = 0; i < 70; i++)
        {
            var p = new Vector3(rng.RandfRange(BeachLayout.DuneMinX - 2f, BeachLayout.DuneMaxX + 6f), 0.4f, rng.RandfRange(-inner, inner));
            if (OnPathMargin(p.Z, 2f)) continue;
            var tuft = Greybox.Box(new Vector3(0.1f, 0.8f, 0.1f), DuneGrass, p);
            tuft.RotationDegrees = new Vector3(rng.RandfRange(-25f, 25f), 0, rng.RandfRange(-25f, 25f));
            AddChild(tuft);
        }
    }

    private static bool OnPathMargin(float z, float margin)
    {
        foreach (float pz in BeachLayout.PathZ)
            if (Mathf.Abs(z - pz) <= BeachLayout.PathHalfWidth + margin) return true;
        return false;
    }

    /// <summary>Duschen am Wasser-Ende der Bohlenwege, Schilder am Promenaden-Ende.</summary>
    private void BuildPathDetails()
    {
        foreach (float pz in BeachLayout.PathZ)
        {
            var shower = BreakableProp.Create(CollisionTier.Heavy, new Vector3(0.25f, 3f, 0.25f), new Color(0.8f, 0.82f, 0.85f), cylinder: true)
                .With(Greybox.Box(new Vector3(0.9f, 0.12f, 0.12f), new Color(0.8f, 0.82f, 0.85f), new Vector3(0.4f, 3f, 0)))
                .With(Greybox.Cylinder(0.25f, 0.15f, new Color(0.3f, 0.6f, 0.9f), new Vector3(0.8f, 2.9f, 0)));
            Place(shower, new Vector3(BeachLayout.WetSandX - 4f, 0, pz + BeachLayout.PathHalfWidth + 1.2f));
            AddChild(new Label3D
            {
                Text = "ZUM STRAND →", FontSize = 56, PixelSize = 0.025f, OutlineSize = 10, Modulate = new Color(1f, 0.95f, 0.8f),
                Position = new Vector3(BeachLayout.DuneMinX - 4f, 2.2f, pz - BeachLayout.PathHalfWidth - 0.8f),
                RotationDegrees = new Vector3(0, 0, 0), DoubleSided = true,
            });
        }
    }

    // ---------- Strand ----------

    /// <summary>
    /// Strandlager statt Streugut (06.12.2026): Jedes Lager ist eine kleine Gruppe, im Westen Strandkörbe hinter Windschutz,
    /// sonst Schirme mit Liegen. Kleinkram (Handtücher, Eimer, Muscheln) liegt nur noch in den Lagern, ab und zu eine
    /// Kühlbox oder ein Wasserball zum Werfen. Dazwischen bleiben die Fahrbahnen frei.
    /// </summary>
    private void BuildCamps(RandomNumberGenerator rng)
    {
        foreach (var c in BeachLayout.CampCenters())
        {
            var center = new Vector3(c.X, 0, c.Y);
            if (c.X < BeachLayout.BasketZoneMaxX) BasketCamp(rng, center);
            else UmbrellaCamp(rng, center);
            // Sandspielzeug und Muscheln, nur hier.
            if (rng.Randf() < 0.5f) AddBucket(rng, center + new Vector3(rng.RandfRange(-2f, 2f), 0, rng.RandfRange(2.5f, 4f)));
            for (int k = 0; k < 3; k++)
            {
                var p = center + new Vector3(rng.RandfRange(-5f, 5f), 0.04f, rng.RandfRange(-5f, 5f));
                AddChild(Greybox.Cylinder(0.25f, 0.08f, k == 0 ? new Color(1f, 0.5f, 0.4f) : new Color(1f, 0.93f, 0.85f), p, topRadius: 0.05f));
            }
            float roll = rng.Randf();
            if (roll < 0.3f) Place(Cooler(), center + new Vector3(rng.RandfRange(-1.5f, 1.5f), 0, -3.5f));
            else if (roll < 0.5f) Place(BeachBall(), center + new Vector3(3.5f, 0, rng.RandfRange(-2f, 2f)));
            else if (roll < 0.62f) Place(Sandcastle(), center + new Vector3(0, 0, rng.Randf() < 0.5f ? -4.5f : 4.5f));
        }
    }

    /// <summary>Drei bis vier Strandkörbe im Bogen mit Blick aufs Meer, Windschutz an der Landseite.</summary>
    private void BasketCamp(RandomNumberGenerator rng, Vector3 center)
    {
        var stripe = StripeColors[rng.RandiRange(0, StripeColors.Length - 1)];
        int count = rng.RandiRange(3, 4);
        for (int k = 0; k < count; k++)
        {
            float a = Mathf.DegToRad(-50f + k * (100f / (count - 1)));
            var p = center + new Vector3(Mathf.Cos(a) * 1.5f - 1f, 0, Mathf.Sin(a) * 4f);
            Place(WithModel(BeachBasket(k % 2 == 0 ? stripe : FenceWhite.Lerp(stripe, 0.5f)), "strand_strandkorb", 180f), p);
        }
        for (int k = 0; k < 3; k++)
            Place(BreakableProp.Create(CollisionTier.Light, new Vector3(0.15f, 1.1f, 2f), k % 2 == 0 ? stripe : FenceWhite), center + new Vector3(-4.5f, 0, -2.1f + k * 2.1f));
        AddChild(Towel(rng, center + new Vector3(2.8f, 0, rng.RandfRange(-1.5f, 1.5f))));
    }

    /// <summary>Zwei bis drei Schirme dicht beieinander, Liegen daneben, Handtücher davor.</summary>
    private void UmbrellaCamp(RandomNumberGenerator rng, Vector3 center)
    {
        int count = rng.RandiRange(2, 3);
        float turn = rng.RandfRange(0f, Mathf.Tau);
        for (int k = 0; k < count; k++)
        {
            float a = turn + k * Mathf.Tau / count;
            var p = center + new Vector3(Mathf.Cos(a) * 2.6f, 0, Mathf.Sin(a) * 2.6f);
            Place(Umbrella(UmbrellaColors[rng.RandiRange(0, UmbrellaColors.Length - 1)]), p);
            if (rng.Randf() < 0.7f) Place(Lounger(LoungerColors[rng.RandiRange(0, LoungerColors.Length - 1)]), p + new Vector3(1.6f, 0, 0.4f));
            if (rng.Randf() < 0.6f) AddChild(Towel(rng, p + new Vector3(-1.6f, 0, rng.RandfRange(-0.6f, 0.6f))));
        }
        if (rng.Randf() < 0.25f) Place(BeachFlag(StripeColors[rng.RandiRange(0, StripeColors.Length - 1)]), center + new Vector3(-5f, 0, 0));
    }

    private void AddBucket(RandomNumberGenerator rng, Vector3 p)
    {
        var c = TowelColors[rng.RandiRange(0, TowelColors.Length - 1)];
        AddChild(Greybox.Cylinder(0.25f, 0.4f, c, p + new Vector3(0, 0.2f, 0), topRadius: 0.32f));
        var spade = Greybox.Box(new Vector3(0.12f, 0.7f, 0.25f), TowelColors[rng.RandiRange(0, TowelColors.Length - 1)], p + new Vector3(0.5f, 0.3f, 0.2f));
        spade.RotationDegrees = new Vector3(0, 0, 25f);
        AddChild(spade);
    }

    private void BuildVolleyball()
    {
        var c = BeachLayout.VolleyballCourt;
        var center = new Vector3(c.X, 0, c.Y);
        // Spielfeld-Linien (16 × 8 m), Netz quer.
        foreach (var (size, off) in new[] { (new Vector3(16f, 0.03f, 0.2f), new Vector3(0, 0.02f, 4f)), (new Vector3(16f, 0.03f, 0.2f), new Vector3(0, 0.02f, -4f)),
                     (new Vector3(0.2f, 0.03f, 8f), new Vector3(8f, 0.02f, 0)), (new Vector3(0.2f, 0.03f, 8f), new Vector3(-8f, 0.02f, 0)) })
            AddChild(Greybox.Box(size, FenceWhite, center + off));
        for (int s = -1; s <= 1; s += 2)
            Place(BreakableProp.Create(CollisionTier.Heavy, new Vector3(0.2f, 2.6f, 0.2f), FenceWhite, cylinder: true), center + new Vector3(0, 0, s * 5f));
        AddChild(Greybox.Box(new Vector3(0.05f, 0.9f, 10f), new Color(0.15f, 0.15f, 0.2f), center + new Vector3(0, 2.1f, 0)));
        AddChild(new Label3D { Text = "BEACH-VOLLEYBALL", FontSize = 64, PixelSize = 0.03f, OutlineSize = 10, Modulate = Paint, Position = center + new Vector3(0, 3.6f, 0), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled });
    }

    private static readonly Color Paint = new(1f, 0.85f, 0.1f);

    private void BuildBeachBar()
    {
        var c = BeachLayout.BeachBar;
        var bar = BreakableProp.Create(CollisionTier.Heavy, new Vector3(8f, 1.2f, 3f), new Color(0.55f, 0.38f, 0.22f));
        for (int k = 0; k < 4; k++)
            bar.AddChild(Greybox.Cylinder(0.15f, 3.4f, PalmTrunk, new Vector3(k % 2 == 0 ? -3.8f : 3.8f, 1.7f, k < 2 ? -2.5f : 2.5f)));
        bar.AddChild(Greybox.Cylinder(6.2f, 1.6f, Thatch, new Vector3(0, 4.1f, 0), topRadius: 0.3f));
        bar.AddChild(new Label3D { Text = "STRANDBAR", FontSize = 72, PixelSize = 0.03f, OutlineSize = 12, Modulate = new Color(1f, 0.5f, 0.6f), Position = new Vector3(0, 5.6f, 0), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled });
        Place(WithModel(bar, "strand_strandbar", 0f), new Vector3(c.X, 0, c.Y));
        for (int k = 0; k < 5; k++)
            Place(BreakableProp.Create(CollisionTier.Light, new Vector3(0.6f, 0.9f, 0.6f), new Color(0.95f, 0.4f, 0.5f), cylinder: true), new Vector3(c.X - 3.2f + k * 1.6f, 0, c.Y + 3f));
        // Liegestühle mit Blick aufs Wasser.
        for (int k = 0; k < 4; k++) Place(Lounger(LoungerColors[k % 2]), new Vector3(c.X + 7f, 0, c.Y - 4f + k * 2.4f));
    }

    /// <summary>Schwimmmeister-Türme an der Wasserkante und die große Rettungsstation (schwer, Greifhaken-Anker).</summary>
    private void BuildLifeguards()
    {
        foreach (float z in BeachLayout.LifeguardTowerZ) Place(WithModel(LifeguardTower(), "strand_rettungsturm", -90f), new Vector3(BeachLayout.LifeguardTowerX, 0, z));
        var s = BeachLayout.LifeguardStation;
        var station = BreakableProp.Create(CollisionTier.Heavy, new Vector3(7f, 1.5f, 9f), FenceWhite, kind: PropKind.LifeguardHut);
        station.GetChild<MeshInstance3D>(0).Visible = false;
        for (int k = 0; k < 6; k++)
            station.AddChild(Greybox.Box(new Vector3(0.3f, 2.2f, 0.3f), PlankDark, new Vector3(k % 2 == 0 ? -3.2f : 3.2f, 1.1f, -4f + (k / 2) * 4f)));
        station.AddChild(Greybox.Box(new Vector3(7f, 3.2f, 9f), FenceWhite, new Vector3(0, 3.8f, 0)));
        station.AddChild(Greybox.Box(new Vector3(7.2f, 0.8f, 9.2f), LifeguardRed, new Vector3(0, 3.0f, 0)));
        station.AddChild(Greybox.Cylinder(6.2f, 1.6f, LifeguardRed, new Vector3(0, 6.2f, 0), topRadius: 0.4f));
        station.AddChild(Greybox.Box(new Vector3(0.1f, 1.2f, 6f), WindowDark, new Vector3(3.55f, 4.1f, 0)));
        station.AddChild(Greybox.Cylinder(0.08f, 5f, FenceWhite, new Vector3(-2.8f, 9f, 3.5f)));
        station.AddChild(Greybox.Box(new Vector3(0.05f, 1f, 1.6f), LifeguardRed, new Vector3(-2.8f, 10.8f, 4.3f)));
        for (int k = 0; k < 2; k++)
        {
            var ring = new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = 0.35f, OuterRadius = 0.6f, Material = Greybox.Mat(RingOrange) }, Position = new Vector3(3.6f, 3.6f, -3f + k * 6f), RotationDegrees = new Vector3(0, 0, 90f) };
            station.AddChild(ring);
        }
        station.AddChild(new Label3D { Text = "RETTUNGSSCHWIMMER", FontSize = 72, PixelSize = 0.03f, OutlineSize = 12, Modulate = LifeguardRed, Position = new Vector3(0, 7.8f, 0), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled });
        Place(station, new Vector3(s.X, 0, s.Y));
        // Rettungsbrett und Boje vor der Station.
        Place(BreakableProp.Create(CollisionTier.Light, new Vector3(0.7f, 0.25f, 3f), LifeguardRed), new Vector3(s.X + 6f, 0, s.Y + 3f));
    }

    /// <summary>Boote, Surfbretter und Felsen an der Wasserkante.</summary>
    private void BuildShore(RandomNumberGenerator rng, float inner)
    {
        for (float z = -inner + 15f; z < inner - 10f; z += rng.RandfRange(22f, 34f))
        {
            var p = new Vector3(rng.RandfRange(BeachLayout.WetSandX - 4f, BeachLayout.WetSandX + 4f), 0, z);
            if (!FarFromFixed(p)) continue;
            Place(Boat(BoatColors[rng.RandiRange(0, BoatColors.Length - 1)], rng.RandfRange(-30f, 30f)), p);
        }
        // Surfbretter als Ständer: vor der Rettungsstation und neben jedem Turm.
        var st = BeachLayout.LifeguardStation;
        SurfRack(new Vector3(st.X - 6f, 0, st.Y - 7f), 4);
        foreach (float z in BeachLayout.LifeguardTowerZ) SurfRack(new Vector3(BeachLayout.LifeguardTowerX - 1f, 0, z + 5f), 2);
        for (int i = 0; i < 10; i++)
        {
            float s = rng.RandfRange(2.5f, 4.5f);
            var p = new Vector3(rng.RandfRange(BeachLayout.WaterStartX + 4f, Half - 25f), 0, rng.RandfRange(-inner, inner));
            if (Mathf.Abs(p.Z - BeachLayout.PierZ) < 10f) continue;
            Place(BreakableProp.Create(CollisionTier.Heavy, new Vector3(s, s * 0.7f, s), Rock), p);
        }
    }

    private void SurfRack(Vector3 at, int count)
    {
        for (int i = 0; i < count; i++)
        {
            var board = BreakableProp.Create(CollisionTier.Light, new Vector3(0.6f, 2.4f, 0.15f), StripeColors[i % StripeColors.Length]);
            board.RotationDegrees = new Vector3(0, 90f, -8f);
            Place(board, at + new Vector3(0, 0, i * 0.8f));
        }
    }

    private static bool FarFromFixed(Vector3 p)
    {
        foreach (float z in BeachLayout.LifeguardTowerZ) if (Mathf.Abs(p.Z - z) < 8f) return false;
        if (Mathf.Abs(p.Z - BeachLayout.LifeguardStation.Y) < 12f || Mathf.Abs(p.Z - BeachLayout.PierZ) < 8f || OnPathMargin(p.Z, 3f)) return false;
        if (Mathf.Abs(p.Z - BeachLayout.ArenaStart.Y) < 14f) return false; // Start an der Wasserkante bleibt frei
        return true;
    }

    /// <summary>Seebrücke mit Geländer-Pfosten und Bojenkette im Wasser.</summary>
    private void BuildWaterProps(RandomNumberGenerator rng, float inner)
    {
        float x0 = BeachLayout.WetSandX, x1 = Half - 12f, pz = BeachLayout.PierZ, pw = BeachLayout.PierHalfWidth;
        AddChild(Greybox.Box(new Vector3(x1 - x0, 0.2f, pw * 2f), Plank, new Vector3((x0 + x1) / 2f, 0.12f, pz)));
        for (float x = x0 + 1f; x < x1; x += 1.4f)
            AddChild(Greybox.Box(new Vector3(0.1f, 0.21f, pw * 2f), PlankDark, new Vector3(x, 0.13f, pz)));
        for (float x = x0 + 4f; x < x1; x += 8f)
            for (int s = -1; s <= 1; s += 2)
                Place(BreakableProp.Create(CollisionTier.Heavy, new Vector3(0.35f, 1.3f, 0.35f), PlankDark, cylinder: true), new Vector3(x, 0, pz + s * (pw - 0.2f)));
        // Bojenkette parallel zur Küste, mit Lücken.
        for (float z = -inner; z < inner; z += 5f)
        {
            if (Mathf.Abs(z - pz) < 8f || rng.Randf() < 0.15f) continue;
            var buoy = new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.45f, Height = 0.9f, RadialSegments = 8, Rings = 4, Material = Greybox.Mat(((int)(z / 5f)) % 2 == 0 ? LifeguardRed : FenceWhite) }, Position = new Vector3(BeachLayout.DeepWaterX - 2f, 0.3f, z) };
            AddChild(buoy);
        }
    }

    /// <summary>
    /// Wurfgegenstände für den Greifhaken an festen Lagerplätzen (<see cref="BeachLayout.Depots"/>), jeweils ein kleiner
    /// Haufen mit einer Beachflag daneben, damit man ihn von weitem findet. Dazu kommen Kühlboxen und Wasserbälle aus den Lagern.
    /// </summary>
    private void BuildDepots(RandomNumberGenerator rng, Depot[] defs)
    {
        _depotDefs = defs;
        _depotProps = new System.Collections.Generic.List<BreakableProp>[defs.Length];
        for (int i = 0; i < defs.Length; i++)
        {
            var d = defs[i];
            var center = new Vector3(d.Pos.X, 0, d.Pos.Y);
            _depotProps[i] = new();
            for (int k = 0; k < d.Count; k++)
            {
                var prop = ThrowableProp(d.Kind);
                if (Place(prop, DepotSlot(d, k))) _depotProps[i].Add(prop);
            }
            // Fahne neben Fass- und Gas-Lagern, damit man sie von weitem findet.
            if (d.Kind is DepotKind.Barrels or DepotKind.Propane or DepotKind.Fertilizer or DepotKind.FishBarrels or DepotKind.Magma)
                Place(BeachFlag(d.Kind switch { DepotKind.Barrels => LifeguardRed, DepotKind.Fertilizer => FertilizerBag, DepotKind.FishBarrels => LifeguardRed, DepotKind.Magma => MagmaOrange, _ => PropaneGrey }), center + new Vector3(-2.2f, 0, -1.8f));
        }
    }

    /// <summary>Lagerplätze des gebauten Bioms (Strand, Campingplatz oder Kleingarten), Index wie bei <see cref="DepotRefill"/>.</summary>
    public Depot[] DepotDefs => _depotDefs;
    private Depot[] _depotDefs = System.Array.Empty<Depot>();

    private System.Collections.Generic.List<BreakableProp>[] _depotProps = System.Array.Empty<System.Collections.Generic.List<BreakableProp>>();

    /// <summary>Haufen: zwei Reihen dicht an dicht.</summary>
    private static Vector3 DepotSlot(Depot d, int k) => new(d.Pos.X + (k % 2) * 1.3f - 0.65f, 0, d.Pos.Y + (k / 2) * 1.3f - 0.65f);

    /// <summary>Wie viele Teile an Lagerplatz <paramref name="i"/> noch liegen (gepackt oder zerlegt zählt nicht).</summary>
    public int DepotPresent(int i)
    {
        if (i < 0 || i >= _depotProps.Length) return int.MaxValue;
        _depotProps[i].RemoveAll(p => !IsInstanceValid(p) || p.IsBroken);
        return _depotProps[i].Count;
    }

    /// <summary>Ein Teil fällt auf einen freien Platz des Lagerplatzes (Host und Gast in gleicher Reihenfolge).</summary>
    public void RefillDepot(int i)
    {
        if (i < 0 || i >= _depotProps.Length) return;
        DepotPresent(i);
        var d = _depotDefs[i];
        int slot = 0;
        for (int k = 0; k < d.Count; k++)
        {
            var at = DepotSlot(d, k);
            if (_depotProps[i].TrueForAll(p => (p.Position - at).Length() > 0.6f)) { slot = k; break; }
        }
        var prop = Register(ThrowableProp(d.Kind));
        AddChild(prop);
        FallIn(prop, DepotSlot(d, slot), 0f);
        _depotProps[i].Add(prop);
    }

    private static void FallIn(BreakableProp prop, Vector3 target, float extraTime)
    {
        prop.Position = target + new Vector3(0, 16f + extraTime * 16f, 0);
        var tween = prop.CreateTween();
        tween.TweenProperty(prop, "position", target, 0.7f + extraTime).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.TweenProperty(prop, "scale", new Vector3(1.25f, 0.75f, 1.25f), 0.06f);
        tween.TweenProperty(prop, "scale", Vector3.One, 0.12f);
    }

    /// <summary>Ein Wurfgegenstand der Sorte <paramref name="kind"/> (Lagerplätze und Nachschub-Abwürfe).</summary>
    public static BreakableProp ThrowableProp(DepotKind kind) => kind switch
    {
        DepotKind.Barrels => BreakableProp.Create(CollisionTier.Light, new Vector3(1.0f, 1.3f, 1.0f), BarrelRed, cylinder: true, explosive: true),
        DepotKind.Sunscreen => BreakableProp.Create(CollisionTier.Light, new Vector3(1.0f, 1.3f, 1.0f), SunscreenWhite, cylinder: true, kind: PropKind.Sunscreen)
            .With(Greybox.Cylinder(0.52f, 0.25f, SunscreenOrange, new Vector3(0, 1.0f, 0))),
        DepotKind.Coolers => Cooler(),
        DepotKind.Propane => Propane(),
        DepotKind.Fertilizer => FertilizerSack(),
        DepotKind.Container => CraneContainer(),
        DepotKind.FishBarrels => FishBarrel(),
        DepotKind.Magma => MagmaBarrel(),
        _ => BeachBall(),
    };

    /// <summary>
    /// Nachschub-Abwurf (<see cref="SupplyDrops"/>): Die Teile fallen nacheinander vom Himmel und bekommen feste
    /// Netz-Nummern. Host und Gast rufen das in derselben Reihenfolge auf (Netz-Ereignis), damit die Nummern passen.
    /// </summary>
    public void DropSupply(SupplyDrop d)
    {
        var center = new Vector3(d.Pos.X, 0, d.Pos.Y);
        for (int k = 0; k < d.Count; k++)
        {
            var prop = Register(ThrowableProp(d.Kind));
            var target = center + new Vector3((k % 2) * 1.4f - 0.7f, 0, (k / 2) * 1.4f - 0.7f);
            AddChild(prop);
            FallIn(prop, target, k * 0.12f);
        }
    }

    // ---------- Bausteine ----------

    /// <summary>
    /// Blockbench-Modell statt Greybox zeigen, wenn die Datei da ist (<c>tools/blockbench/strand_modelle.py</c>).
    /// Die Kollision bleibt, alle Greybox-Meshes werden ausgeblendet. <paramref name="yaw"/> dreht die Modell-Vorderseite (−Z).
    /// </summary>
    /// <summary>Reine Kulisse aus einem Blockbench-Modell (keine Kollision). Gibt false zurück, wenn das Modell fehlt.</summary>
    private bool Decor(string name, Vector3 at, float yaw)
    {
        var m = Ps1Model.Load($"res://assets/modelle/{name}.glb");
        if (m == null) return false;
        if (Ambience.SwayFor(name) is var sway and > 0f) Ambience.Sway(m, sway);
        m.Position = at;
        m.RotationDegrees = new Vector3(0, yaw, 0);
        AddChild(m);
        return true;
    }

    /// <summary>Spielplatz (Camping und Kleingarten): Schaukel (Pfosten schwer, Anker), Spielturm mit Rutsche, Wippe.</summary>
    private void PlaygroundSet(Vector3 pg)
    {
        bool swing = Decor("spielplatz_schaukel", pg + new Vector3(-3.5f, 0, -3f), 0f);
        foreach (float x in new[] { -6f, -1f })
        {
            var post = BreakableProp.Create(CollisionTier.Heavy, new Vector3(0.3f, 2.6f, 0.3f), PlayRed);
            if (swing) foreach (var child in post.GetChildren()) if (child is MeshInstance3D mi) mi.Visible = false;
            Place(post, pg + new Vector3(x, 0, -3f));
        }
        if (!swing)
            AddChild(Greybox.Box(new Vector3(5.3f, 0.25f, 0.25f), PlayRed, pg + new Vector3(-3.5f, 2.6f, -3f)));
        Place(WithModel(BreakableProp.Create(CollisionTier.Medium, new Vector3(1.4f, 2.2f, 1.4f), PlayYellow), "spielplatz_turm"), pg + new Vector3(4f, 0, -3f));
        Place(WithModel(BreakableProp.Create(CollisionTier.Light, new Vector3(4f, 0.5f, 0.4f), PlayYellow), "spielplatz_wippe"), pg + new Vector3(0f, 0, 4f));
    }

    private static BreakableProp BeerBench() =>
        WithModel(BreakableProp.Create(CollisionTier.Light, new Vector3(4f, 0.8f, 0.8f), Table), "garten_bierbank");

    private static BreakableProp WithModel(BreakableProp prop, string name, float yaw = 0f, float scale = 1f, bool bob = false)
    {
        var m = Ps1Model.Load($"res://assets/modelle/{name}.glb");
        if (m == null) return prop;
        if (Ambience.SwayFor(name) is var sway and > 0f) Ambience.Sway(m, sway);
        if (bob) m.AddChild(new Bobber());
        foreach (var child in prop.GetChildren())
            if (child is MeshInstance3D mi) mi.Visible = false;
            else if (child is Label3D) { } // Schilder bleiben
        m.RotationDegrees = new Vector3(0, yaw, 0);
        m.Scale = Vector3.One * scale;
        prop.AddChild(m);
        return prop;
    }

    // Farbvarianten der Blockbench-Requisiten (tools/blockbench/strand_requisiten.py), in Reihenfolge der Farbtabellen oben.
    private static readonly string[] UmbrellaVariants = { "rot", "blau", "gelb", "gruen" };
    private static readonly string[] LoungerVariants = { "weiss", "blau" };
    private static readonly string[] BoothVariants = { "holz", "rosa", "tuerkis" };
    private static readonly string[] BoatVariants = { "weiss", "rot", "blau" };
    private static readonly string[] StripeVariants = { "blau", "rot", "tuerkis", "gelb" };
    private static readonly string[] TowelNames = { "rosa", "blau", "gelb", "gruen", "orange" };

    /// <summary>
    /// Modellname zur Greybox-Farbe: nächste Farbe aus der passenden Farbtabelle (Schirme, Liegen, Buden, Boote, Streifen).
    /// Beachflags an Depots haben eigene Farben (Rot, Orange, Grau); dann gilt die nächstliegende Variante.
    /// </summary>
    private static string Variant(string prefix, Color c, string[] names)
    {
        Color[] table = names == UmbrellaVariants ? UmbrellaColors : names == LoungerVariants ? LoungerColors
            : names == BoothVariants ? BoothColors : names == BoatVariants ? BoatColors : StripeColors;
        int best = 0;
        float bd = float.MaxValue;
        for (int i = 0; i < table.Length && i < names.Length; i++)
        {
            float d = (table[i].R - c.R) * (table[i].R - c.R) + (table[i].G - c.G) * (table[i].G - c.G) + (table[i].B - c.B) * (table[i].B - c.B);
            if (d < bd) { bd = d; best = i; }
        }
        return $"{prefix}_{names[best]}";
    }

    private static BreakableProp Palm(RandomNumberGenerator rng)
    {
        float h = rng.RandfRange(5.5f, 7.5f);
        var palm = BreakableProp.Create(CollisionTier.Heavy, new Vector3(0.5f, h, 0.5f), PalmTrunk, cylinder: true);
        palm.GetChild<MeshInstance3D>(0).Visible = false;
        palm.AddChild(Greybox.Cylinder(0.25f, h, PalmTrunk, new Vector3(0, h / 2f, 0), topRadius: 0.18f));
        for (int k = 0; k < 6; k++)
        {
            float a = k * Mathf.Tau / 6f + rng.Randf() * 0.4f;
            var leaf = Greybox.Box(new Vector3(3.2f, 0.08f, 0.8f), PalmLeaf, new Vector3(Mathf.Cos(a) * 1.4f, h - 0.3f, Mathf.Sin(a) * 1.4f));
            leaf.RotationDegrees = new Vector3(0, -Mathf.RadToDeg(a), -22f);
            palm.AddChild(leaf);
        }
        for (int k = 0; k < 3; k++)
            palm.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.2f, Height = 0.4f, RadialSegments = 6, Rings = 3, Material = Greybox.Mat(new Color(0.45f, 0.3f, 0.15f)) }, Position = new Vector3(Mathf.Cos(k * 2.1f) * 0.3f, h - 0.6f, Mathf.Sin(k * 2.1f) * 0.3f) });
        return palm;
    }

    private static BreakableProp Booth(RandomNumberGenerator rng)
    {
        var c = BoothColors[rng.RandiRange(0, BoothColors.Length - 1)];
        var booth = BreakableProp.Create(CollisionTier.Medium, new Vector3(3f, 2.4f, 4f), c);
        booth.AddChild(Greybox.Box(new Vector3(3.6f, 0.2f, 4.6f), StripeColors[rng.RandiRange(0, StripeColors.Length - 1)], new Vector3(0, 2.9f, 0)));
        booth.AddChild(Greybox.Box(new Vector3(0.1f, 0.9f, 3f), WindowDark, new Vector3(1.52f, 1.6f, 0)));
        return WithModel(booth, Variant("strand_bude", c, BoothVariants));
    }

    private static BreakableProp Bench()
    {
        var bench = BreakableProp.Create(CollisionTier.Light, new Vector3(0.7f, 0.5f, 2.2f), Plank);
        bench.AddChild(Greybox.Box(new Vector3(0.12f, 0.6f, 2.2f), Plank, new Vector3(-0.32f, 0.8f, 0)));
        return WithModel(bench, "strand_bank");
    }

    private static BreakableProp BeachBasket(Color stripe)
    {
        // Strandkorb: Sitzkasten aus Korbgeflecht, gestreiftes Polster, gewölbtes Dach nach hinten.
        var basket = BreakableProp.Create(CollisionTier.Medium, new Vector3(1.6f, 1.6f, 1.2f), Wicker);
        basket.AddChild(Greybox.Box(new Vector3(1.4f, 0.12f, 0.8f), stripe, new Vector3(0, 0.95f, 0.1f)));
        basket.AddChild(Greybox.Box(new Vector3(1.7f, 1.2f, 0.5f), Wicker, new Vector3(0, 2.0f, -0.35f)));
        basket.AddChild(Greybox.Box(new Vector3(1.5f, 1.0f, 0.1f), stripe, new Vector3(0, 2.0f, -0.08f)));
        basket.AddChild(Greybox.Box(new Vector3(1.8f, 0.15f, 1.0f), stripe, new Vector3(0, 2.65f, -0.1f)));
        basket.RotationDegrees = new Vector3(0, 90f, 0); // Blick Richtung Meer (+X)
        return basket;
    }

    private static BreakableProp Lounger(Color c)
    {
        var l = BreakableProp.Create(CollisionTier.Light, new Vector3(0.8f, 0.4f, 2f), c);
        var back = Greybox.Box(new Vector3(0.8f, 0.08f, 0.8f), c, new Vector3(0, 0.6f, -0.9f));
        back.RotationDegrees = new Vector3(40f, 0, 0);
        l.AddChild(back);
        return WithModel(l, Variant("strand_liege", c, LoungerVariants));
    }

    private static Node3D Towel(RandomNumberGenerator rng, Vector3 p)
    {
        int k = rng.RandiRange(0, TowelColors.Length - 1);
        float yaw = rng.RandfRange(-30f, 30f);
        // Blockbench-Handtuch mit Streifen und Fransen; ohne Datei die alte flache Box.
        if (Ps1Model.Load($"res://assets/modelle/strand_handtuch_{TowelNames[k]}.glb") is { } m)
        {
            m.Position = p + new Vector3(0, 0.025f, 0);
            m.RotationDegrees = new Vector3(0, yaw, 0);
            return m;
        }
        var t = Greybox.Box(new Vector3(1f, 0.02f, 2f), TowelColors[k], p + new Vector3(0, 0.03f, 0));
        t.RotationDegrees = new Vector3(0, yaw, 0);
        return t;
    }

    private static BreakableProp Umbrella(Color color)
    {
        // Kollision als Stange (leicht), sichtbar Stange + Schirmdach.
        var prop = BreakableProp.Create(CollisionTier.Light, new Vector3(0.7f, 2.4f, 0.7f), color, cylinder: true, kind: PropKind.Umbrella);
        prop.GetChild<MeshInstance3D>(0).Visible = false;
        prop.AddChild(Greybox.Cylinder(0.06f, 2.3f, FenceWhite, new Vector3(0, 1.15f, 0)));
        prop.AddChild(Greybox.Cylinder(1.6f, 0.6f, color, new Vector3(0, 2.4f, 0), topRadius: 0.05f));
        prop.AddChild(Greybox.Cylinder(1.62f, 0.12f, FenceWhite, new Vector3(0, 2.12f, 0)));
        return WithModel(prop, Variant("strand_schirm", color, UmbrellaVariants));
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
        return WithModel(prop, "strand_sandburg");
    }

    private static BreakableProp LifeguardTower()
    {
        var t = BreakableProp.Create(CollisionTier.Heavy, new Vector3(2.6f, 1f, 2.6f), FenceWhite, kind: PropKind.LifeguardHut);
        t.GetChild<MeshInstance3D>(0).Visible = false;
        for (int k = 0; k < 4; k++)
            t.AddChild(Greybox.Box(new Vector3(0.2f, 3f, 0.2f), FenceWhite, new Vector3(k % 2 == 0 ? -1.1f : 1.1f, 1.5f, k < 2 ? -1.1f : 1.1f)));
        t.AddChild(Greybox.Box(new Vector3(2.6f, 1.6f, 2.6f), LifeguardRed, new Vector3(0, 3.8f, 0)));
        t.AddChild(Greybox.Box(new Vector3(0.1f, 0.7f, 1.8f), WindowDark, new Vector3(1.32f, 4f, 0)));
        t.AddChild(Greybox.Box(new Vector3(3.2f, 0.2f, 3.2f), FenceWhite, new Vector3(0, 4.75f, 0)));
        var ladder = Greybox.Box(new Vector3(0.6f, 3.4f, 0.1f), PlankDark, new Vector3(1.8f, 1.6f, 0));
        ladder.RotationDegrees = new Vector3(0, 90f, -18f);
        t.AddChild(ladder);
        t.AddChild(Greybox.Cylinder(0.05f, 2.5f, FenceWhite, new Vector3(-1.2f, 6f, -1.2f)));
        t.AddChild(Greybox.Box(new Vector3(0.05f, 0.6f, 1f), LifeguardRed, new Vector3(-1.2f, 7f, -0.7f)));
        t.AddChild(new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = 0.3f, OuterRadius = 0.5f, Material = Greybox.Mat(RingOrange) }, Position = new Vector3(1.35f, 3.6f, 0.8f), RotationDegrees = new Vector3(0, 0, 90f) });
        return t;
    }

    private static BreakableProp Boat(Color c, float yaw, bool bob = false)
    {
        var b = BreakableProp.Create(CollisionTier.Medium, new Vector3(1.8f, 0.8f, 4.2f), c);
        b.AddChild(Greybox.Box(new Vector3(1.9f, 0.15f, 4.3f), PlankDark, new Vector3(0, 0.85f, 0)));
        b.AddChild(Greybox.Cylinder(0.9f, 0.8f, c, new Vector3(0, 0.4f, 2.3f), topRadius: 0.2f));
        b.AddChild(Greybox.Box(new Vector3(1.6f, 0.1f, 0.4f), Plank, new Vector3(0, 0.75f, 0)));
        b.RotationDegrees = new Vector3(0, yaw, 0);
        return WithModel(b, Variant("strand_boot", c, BoatVariants), bob: bob);
    }

    private static BreakableProp BeachFlag(Color c)
    {
        // Beachflag: dünner Mast, hohes Segel an einer Seite (leicht, fällt beim Rammen um).
        var f = BreakableProp.Create(CollisionTier.Light, new Vector3(0.3f, 4.5f, 0.3f), FenceWhite, cylinder: true);
        f.GetChild<MeshInstance3D>(0).Visible = false;
        f.AddChild(Greybox.Cylinder(0.05f, 4.5f, FenceWhite, new Vector3(0, 2.25f, 0)));
        f.AddChild(Greybox.Box(new Vector3(0.04f, 3f, 0.9f), c, new Vector3(0, 2.9f, 0.48f)));
        return WithModel(f, Variant("strand_flagge", c, StripeVariants));
    }

    private static BreakableProp Pavilion(Color c)
    {
        var p = BreakableProp.Create(CollisionTier.Medium, new Vector3(4f, 0.4f, 4f), FenceWhite);
        p.GetChild<MeshInstance3D>(0).Visible = false;
        for (int k = 0; k < 4; k++)
            p.AddChild(Greybox.Cylinder(0.08f, 2.6f, FenceWhite, new Vector3(k % 2 == 0 ? -1.9f : 1.9f, 1.3f, k < 2 ? -1.9f : 1.9f)));
        p.AddChild(Greybox.Cylinder(2.9f, 0.9f, c, new Vector3(0, 3f, 0), topRadius: 0.1f));
        return WithModel(p, Variant("strand_pavillon", c, StripeVariants));
    }

    private static BreakableProp Cooler()
    {
        var c = BreakableProp.Create(CollisionTier.Light, new Vector3(1.1f, 0.8f, 0.7f), CoolerBlue, kind: PropKind.Cooler);
        c.AddChild(Greybox.Box(new Vector3(1.15f, 0.2f, 0.75f), FenceWhite, new Vector3(0, 0.9f, 0)));
        c.AddChild(Greybox.Box(new Vector3(0.5f, 0.1f, 0.12f), FenceWhite, new Vector3(0, 1.05f, 0)));
        return WithModel(c, "strand_kuehlbox");
    }

    private static BreakableProp BeachBall()
    {
        var ball = BreakableProp.Create(CollisionTier.Light, new Vector3(1.1f, 1.1f, 1.1f), FenceWhite, cylinder: true, kind: PropKind.BeachBall);
        ball.GetChild<MeshInstance3D>(0).Visible = false;
        ball.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.55f, Height = 1.1f, RadialSegments = 12, Rings = 6, Material = Greybox.Mat(FenceWhite) }, Position = new Vector3(0, 0.55f, 0) });
        for (int k = 0; k < 3; k++)
        {
            var band = Greybox.Cylinder(0.56f, 0.18f, StripeColors[k], new Vector3(0, 0.55f, 0));
            band.RotationDegrees = new Vector3(90f, k * 60f, 0);
            ball.AddChild(band);
        }
        return WithModel(ball, "strand_wasserball");
    }
}

/// <summary>Brandung: Schaumstreifen rollen langsam an den Strand und zurück.</summary>
public partial class SurfLine : Node3D
{
    private float _t;

    public override void _Process(double delta)
    {
        _t += (float)delta;
        int k = 0;
        foreach (var child in GetChildren())
        {
            if (child is not Node3D n) continue;
            float phase = _t * 0.8f + k * 1.3f;
            n.Position = new Vector3(k * 4f - 2.5f * (0.5f + 0.5f * Mathf.Sin(phase)), 0, 0);
            k++;
        }
    }
}
