using System.Numerics;

namespace ZweiAmSteuer.Core.World;

/// <summary>
/// Zonen der Strandpromenade (Aufgabe 3.8, GDD 10.2) auf der 350-m-Arena, überarbeitet am 06.12.2026 nach Sebastians
/// Testlauf („nur bedingt als Strand erkennbar“). Von West (−X) nach Ost (+X):
/// Häuserzeile (Hotel, Eisdiele, Kiosk) · Promenade mit Palmen und Buden · Dünen mit Strandhafer · Strand
/// (Strandkörbe im Westen, Schirme und Liegen in der Mitte, Volleyballfeld, Strandbar) · Schwimmmeister-Türme und
/// Boote an der Wasserkante · nasser Sand · flaches Wasser mit Bojenkette und Seebrücke.
/// Bohlenwege führen von der Promenade durch die Dünen bis ans Wasser. Start und Testparcours (−Z) bleiben frei.
/// Die Minikarte zeichnet dieselben Zonen.
/// </summary>
public enum DepotKind : byte { Barrels, Sunscreen, Coolers, BeachBalls, Propane, Fertilizer, Container, FishBarrels, Magma }

/// <summary>Fester Lagerplatz mit <paramref name="Count"/> Wurfgegenständen einer Sorte.</summary>
public readonly record struct Depot(Vector2 Pos, DepotKind Kind, int Count);

public static class BeachLayout
{
    /// <summary>Ab hier (X) beginnt flaches Wasser bis zur Katapult-Kante.</summary>
    public const float WaterStartX = 125f;
    /// <summary>Nasser Sand vor der Wasserkante.</summary>
    public const float WetSandX = 113f;
    /// <summary>Ab hier ist das Wasser tiefer (nur Farbe, fährt sich gleich).</summary>
    public const float DeepWaterX = 150f;
    /// <summary>Promenaden-Streifen: Mitte und halbe Breite (X).</summary>
    public const float PromenadeX = -125f;
    public const float PromenadeHalfWidth = 9f;
    /// <summary>Häuserzeile hinter der Promenade (Mitte der Fassaden, X).</summary>
    public const float HouseRowX = -150f;
    /// <summary>Dünenstreifen zwischen Promenade und Strand.</summary>
    public const float DuneMinX = -112f;
    public const float DuneMaxX = -100f;
    /// <summary>Strandkörbe stehen westlich davon, Schirme östlich.</summary>
    public const float BasketZoneMaxX = -45f;
    /// <summary>Schwimmmeister-Türme stehen in einer Reihe an der Wasserkante.</summary>
    public const float LifeguardTowerX = 104f;
    public static readonly float[] LifeguardTowerZ = { -130f, -45f, 50f, 130f };
    /// <summary>Die große Schwimmmeister-Hütte (Rettungsstation) mitten an der Wasserkante.</summary>
    public static readonly Vector2 LifeguardStation = new(96f, 5f);
    /// <summary>Bohlenwege quer über den Strand (Z der Mittellinie), 3,5 m breit.</summary>
    public static readonly float[] PathZ = { -140f, -75f, 75f, 140f };
    public const float PathHalfWidth = 1.75f;
    /// <summary>Seebrücke ins Wasser.</summary>
    public const float PierZ = -100f;
    public const float PierHalfWidth = 3.5f;
    /// <summary>
    /// Start der Runde am Strand (Gutachten 18.12.2026, Punkt 25): an der Wasserkante statt mitten im leeren Sand,
    /// damit das erste Bild nach Urlaub aussieht (Meer rechts, Schirme und Strandkiosk links, Rettungsstation voraus).
    /// Die anderen Biome starten in der Mitte. Rund um den Start bleibt <see cref="StartBayRadius"/> frei von Strandlagern.
    /// </summary>
    public static readonly Vector2 ArenaStart = new(117f, 28f);
    public const float StartBayRadius = 13f;
    /// <summary>Strandkiosk am Start (links hinter dem Wagen).</summary>
    public static readonly Vector2 StartKiosk = new(105f, 34f);

    /// <summary>Volleyballfeld und Strandbar.</summary>
    public static readonly Vector2 VolleyballCourt = new(-10f, 100f);
    public static readonly Vector2 BeachBar = new(55f, 105f);

    // ---------- Ordnung auf dem Sand (Ausdünnung 06.12.2026) ----------
    // Statt gleichmäßig verstreutem Kleinkram: Strandlager (Gruppen um Körbe bzw. Schirme), freie Fahrbahnen dazwischen
    // und Werfbares an festen Lagerplätzen, die man sich merken kann.

    /// <summary>Freie Fahrbahnen längs des Strands (X der Mittellinie) und quer (Z), dazu die Bohlenwege mit Rand.</summary>
    public static readonly float[] DriveLaneX = { -70f, 20f, 76f };
    public static readonly float[] CrossLaneZ = { 10f };
    public const float DriveLaneHalfWidth = 5f;
    /// <summary>Freier Rand neben den Bohlenwegen, damit sie als Querfahrbahn taugen.</summary>
    public const float PathFreeMargin = 4f;
    /// <summary>Halbmesser eines Strandlagers; das ganze Lager bleibt von Fahrbahnen frei.</summary>
    public const float CampRadius = 6.5f;

    /// <summary>Kioske an den Kreuzungen von Fahrbahnen und Bohlenwegen.</summary>
    public static readonly Vector2[] Kiosks = { new(-60f, -66f), new(34f, -66f), new(-60f, 84f), new(34f, 84f) };
    /// <summary>Sonnensegel, unter denen Sonnencreme lagert.</summary>
    public static readonly Vector2[] Pavilions = { new(-40f, -128f), new(56f, -128f), new(-40f, 128f), new(56f, 128f) };

    /// <summary>Feste Lagerplätze für Wurfgegenstände.</summary>
    public static readonly Depot[] Depots =
    {
        // Fässer: an den Dünen-Enden der Bohlenwege, bei den Schwimmmeister-Türmen und zwei mitten auf dem Strand.
        new(new Vector2(-88f, -131f), DepotKind.Barrels, 4), new(new Vector2(-88f, -66f), DepotKind.Barrels, 4),
        new(new Vector2(-88f, 84f), DepotKind.Barrels, 4), new(new Vector2(-88f, 149f), DepotKind.Barrels, 4),
        new(new Vector2(94f, -120f), DepotKind.Barrels, 4), new(new Vector2(94f, -35f), DepotKind.Barrels, 4),
        new(new Vector2(94f, 60f), DepotKind.Barrels, 4), new(new Vector2(94f, 120f), DepotKind.Barrels, 4),
        new(new Vector2(48f, -40f), DepotKind.Barrels, 4), new(new Vector2(-34f, 40f), DepotKind.Barrels, 4),
        // Kühlboxen an Strandbar und Kiosken.
        new(new Vector2(50f, 96f), DepotKind.Coolers, 4),
        new(new Vector2(-54f, -66f), DepotKind.Coolers, 3), new(new Vector2(40f, -66f), DepotKind.Coolers, 3),
        new(new Vector2(-54f, 84f), DepotKind.Coolers, 3), new(new Vector2(40f, 84f), DepotKind.Coolers, 3),
        // Sonnencreme unter den Sonnensegeln und an der Rettungsstation.
        new(new Vector2(-36f, -128f), DepotKind.Sunscreen, 3), new(new Vector2(60f, -128f), DepotKind.Sunscreen, 3),
        new(new Vector2(-36f, 128f), DepotKind.Sunscreen, 3), new(new Vector2(60f, 128f), DepotKind.Sunscreen, 3),
        new(new Vector2(88f, 19f), DepotKind.Sunscreen, 3),
        // Wasserbälle am Volleyballfeld.
        new(new Vector2(-22f, 107f), DepotKind.BeachBalls, 5),
    };

    /// <summary>Auf einer freien Fahrbahn (oder ihrem Rand <paramref name="margin"/>)?</summary>
    public static bool OnDriveLane(Vector2 pos, float margin = 0f)
    {
        if (pos.X < DuneMaxX || pos.X > WetSandX) return false;
        foreach (float x in DriveLaneX)
            if (System.MathF.Abs(pos.X - x) <= DriveLaneHalfWidth + margin) return true;
        foreach (float z in CrossLaneZ)
            if (System.MathF.Abs(pos.Y - z) <= DriveLaneHalfWidth + margin) return true;
        foreach (float z in PathZ)
            if (System.MathF.Abs(pos.Y - z) <= PathHalfWidth + PathFreeMargin + margin) return true;
        return false;
    }

    /// <summary>Darf hier ein ganzes Strandlager stehen (frei von Fahrbahnen, Bauten, Lagerplätzen, Start)?</summary>
    public static bool FreeForCamp(Vector2 c)
    {
        if (!FreeBeach(c) || OnDriveLane(c, CampRadius)) return false;
        if (c.X - CampRadius <= DuneMaxX + 4f || c.X + CampRadius >= WetSandX - 6f) return false;
        for (int k = 0; k < 8; k++)
        {
            float a = k * System.MathF.PI / 4f;
            if (IsReserved(c + new Vector2(System.MathF.Cos(a), System.MathF.Sin(a)) * CampRadius)) return false;
        }
        if (Vector2.Distance(c, LifeguardStation) < 12f + CampRadius || Vector2.Distance(c, VolleyballCourt) < 14f + CampRadius
            || Vector2.Distance(c, BeachBar) < 12f + CampRadius) return false;
        foreach (float z in LifeguardTowerZ)
            if (Vector2.Distance(c, new Vector2(LifeguardTowerX, z)) < 6f + CampRadius) return false;
        foreach (var k in Kiosks) if (Vector2.Distance(c, k) < CampRadius + 5f) return false;
        foreach (var p in Pavilions) if (Vector2.Distance(c, p) < CampRadius + 5f) return false;
        foreach (var d in Depots) if (Vector2.Distance(c, d.Pos) < CampRadius + 4f) return false;
        return true;
    }

    /// <summary>Platz für einen Nachschub-Abwurf: freier Strand, nicht in einem Lager oder an einem Lagerplatz.</summary>
    public static bool FreeForDrop(Vector2 p)
    {
        if (!FreeBeach(p)) return false;
        foreach (var c in CampCenters()) if (Vector2.Distance(p, c) < CampRadius + 1.5f) return false;
        foreach (var d in Depots) if (Vector2.Distance(p, d.Pos) < 4f) return false;
        foreach (var k in Kiosks) if (Vector2.Distance(p, k) < 5f) return false;
        foreach (var v in Pavilions) if (Vector2.Distance(p, v) < 4f) return false;
        return true;
    }

    private static Vector2[]? _camps;

    /// <summary>Mittelpunkte der Strandlager: Raster mit leichtem Versatz, nur wo <see cref="FreeForCamp"/> passt (fester Seed).</summary>
    public static System.Collections.Generic.IReadOnlyList<Vector2> CampCenters()
    {
        if (_camps != null) return _camps;
        var rng = new System.Random(612);
        var list = new System.Collections.Generic.List<Vector2>();
        for (float z = -150f; z <= 150f; z += 21f)
            for (float x = DuneMaxX + 12f; x <= WetSandX - 12f; x += 19f)
            {
                var c = new Vector2(x + (float)(rng.NextDouble() * 6 - 3), z + (float)(rng.NextDouble() * 6 - 3));
                if (FreeForCamp(c)) list.Add(c);
            }
        _camps = list.ToArray();
        return _camps;
    }

    public static bool IsInWater(Vector2 pos) => pos.X >= WaterStartX && !OnPier(pos);

    public static bool OnPromenade(Vector2 pos) => System.MathF.Abs(pos.X - PromenadeX) <= PromenadeHalfWidth;

    public static bool InDunes(Vector2 pos) => pos.X >= DuneMinX && pos.X <= DuneMaxX;

    public static bool OnPath(Vector2 pos)
    {
        if (pos.X < DuneMinX - 4f || pos.X > WetSandX) return false;
        foreach (float z in PathZ)
            if (System.MathF.Abs(pos.Y - z) <= PathHalfWidth) return true;
        return false;
    }

    public static bool OnPier(Vector2 pos) => pos.X >= WetSandX && System.MathF.Abs(pos.Y - PierZ) <= PierHalfWidth;

    /// <summary>Start und Testparcours (−Z) bleiben frei, dazu eine schmale Gasse bis zur Katapult-Kante (Smoke-Test).</summary>
    public static bool IsReserved(Vector2 pos)
    {
        bool startArea = pos.Length() < 25f;
        bool testCorridor = System.MathF.Abs(pos.X) < 30f && pos.Y > -120f && pos.Y < 25f;
        bool edgeLane = System.MathF.Abs(pos.X) < 6f && pos.Y <= -120f;
        return startArea || testCorridor || edgeLane;
    }

    /// <summary>Hier dürfen zufällige Props stehen: Strand, nicht auf Wegen, nicht an festen Bauten.</summary>
    public static bool FreeBeach(Vector2 pos)
    {
        if (IsReserved(pos) || OnPath(pos) || pos.X <= DuneMaxX + 2f || pos.X >= WetSandX - 2f) return false;
        if (Vector2.Distance(pos, ArenaStart) < StartBayRadius) return false;
        if (Vector2.Distance(pos, LifeguardStation) < 12f || Vector2.Distance(pos, VolleyballCourt) < 14f || Vector2.Distance(pos, BeachBar) < 12f) return false;
        foreach (float z in LifeguardTowerZ)
            if (Vector2.Distance(pos, new Vector2(LifeguardTowerX, z)) < 6f) return false;
        return true;
    }
}
