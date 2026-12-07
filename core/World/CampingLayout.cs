using System;
using System.Collections.Generic;
using System.Numerics;

namespace ZweiAmSteuer.Core.World;

/// <summary>
/// Campingplatz (Biom 2, GDD 10.2, Paket C-38), überarbeitet am 07.12.2026 mit den Erkenntnissen vom Strand: Statt eines
/// gleichmäßig vollgestellten Parzellen-Rasters gibt es erkennbare Viertel, Stellplatz-Gruppen mit freiem Rasen
/// dazwischen, wenige klare Gassen und Werfbares an festen Lagerplätzen.
/// <list type="bullet">
/// <item>West (−X): Waldrand mit Tannen und Holzlagern, die Gassen laufen als Waldwege hinein.</item>
/// <item>Nordwest: Dauercamper (Wohnwagen mit Vorzelt und Gartenzaun).</item>
/// <item>Nordost: Zeltwiese (Zeltkreise um Lagerfeuer), Grillplatz, Dixi-Reihe auf der Festwiese.</item>
/// <item>Südwest: Brandecke (ausgebrannte Wohnwagen als Greifhaken-Anker) und Wohnmobile.</item>
/// <item>Südost: Familien-Stellplätze, Spielplatz, Waschhaus, dahinter der Badesee mit Liegewiese und Steg.</item>
/// </list>
/// Mitten am Start stehen Rezeption und Platzladen. Start und Testparcours (−Z) bleiben frei wie am Strand. Die
/// Minikarte zeichnet dieselben Zonen.
/// </summary>
public static class CampingLayout
{
    /// <summary>Gassen-Abschnitt: Mittellinie bei <paramref name="Center"/> (X, wenn <paramref name="AlongZ"/>, sonst Z).</summary>
    public readonly record struct Lane(bool AlongZ, float Center, float HalfWidth, float From, float To)
    {
        public bool Contains(Vector2 p, float margin = 0f)
        {
            float across = AlongZ ? p.X : p.Y, along = AlongZ ? p.Y : p.X;
            return MathF.Abs(across - Center) <= HalfWidth + margin && along >= From - margin && along <= To + margin;
        }
    }

    /// <summary>Breite einer Gasse (m).</summary>
    public const float LaneWidth = 8f;
    /// <summary>Breite der beiden Hauptstraßen durch den Start (m).</summary>
    public const float MainRoadWidth = 16f;
    /// <summary>Tempo auf dem Rasen neben den Gassen: lockt auf die Gassen, ohne Abkürzungen zu verbieten.</summary>
    public const float GrassSpeedFactor = 0.9f;
    /// <summary>Halbe Kantenlänge des bebauten Bereichs (Katapult-Kanten bleiben frei).</summary>
    public const float Inner = 157f;

    /// <summary>Längs-Gassen (Nord-Süd, X der Mitte) und Quer-Gassen (Ost-West, Z der Mitte), ohne Hauptstraßen.</summary>
    public static readonly float[] LaneX = { -100f, -50f, 50f };
    public static readonly float[] LaneZ = { -100f, -50f, 50f, 100f };
    /// <summary>Uferweg am Badesee (Nord-Süd).</summary>
    public const float ShoreRoadX = 96f;

    /// <summary>Ab hier (X) beginnt der Wald.</summary>
    public const float ForestX = -132f;

    /// <summary>Badesee als Ellipse; das Ufer (Liegewiese, Sand) ist <see cref="LakeBeach"/> Meter breit.</summary>
    public static readonly Vector2 LakeCenter = new(150f, 55f);
    public static readonly Vector2 LakeRadius = new(42f, 72f);
    public const float LakeBeach = 9f;
    /// <summary>Badesteg in den See (Z der Mitte).</summary>
    public const float JettyZ = 40f;
    public const float JettyHalfWidth = 2.5f;

    /// <summary>Alle befahrbaren Gassen-Abschnitte.</summary>
    public static IReadOnlyList<Lane> Lanes { get; } = BuildLanes();

    private static Lane[] BuildLanes()
    {
        var l = new List<Lane>
        {
            new(true, 0f, MainRoadWidth / 2f, -Inner, Inner),
            new(false, 0f, MainRoadWidth / 2f, -150f, ShoreRoadX),
            new(true, ShoreRoadX, LaneWidth / 2f, -150f, 150f),
        };
        foreach (float x in LaneX) l.Add(new Lane(true, x, LaneWidth / 2f, -150f, 150f));
        // Die nördlichen Quergassen führen am See vorbei bis an die Ostkante, die südlichen enden am Uferweg.
        foreach (float z in LaneZ) l.Add(new Lane(false, z, LaneWidth / 2f, -150f, z < 0f ? 150f : ShoreRoadX));
        return l.ToArray();
    }

    /// <summary>Mitten aller Gassen auf einer Achse (für Tests und Bilder): Hauptstraße und Längs-Gassen.</summary>
    public static IReadOnlyList<float> LaneCenters { get; } = new[] { -100f, -50f, 0f, 50f, ShoreRoadX };

    /// <summary>Auf einer Gasse oder Hauptstraße (frei befahrbar)?</summary>
    public static bool OnLane(Vector2 p, float margin = 0f)
    {
        foreach (var l in Lanes)
            if (l.Contains(p, margin)) return true;
        return false;
    }

    public static bool InLake(Vector2 p)
    {
        var d = (p - LakeCenter) / LakeRadius;
        return d.LengthSquared() <= 1f && !OnJetty(p);
    }

    /// <summary>Im See oder auf der Liegewiese drumherum.</summary>
    public static bool AtLake(Vector2 p)
    {
        var d = (p - LakeCenter) / (LakeRadius + new Vector2(LakeBeach, LakeBeach));
        return d.LengthSquared() <= 1f;
    }

    public static bool OnJetty(Vector2 p) => MathF.Abs(p.Y - JettyZ) <= JettyHalfWidth && p.X >= JettyStartX && p.X <= JettyStartX + 26f;

    /// <summary>Wo der Steg am Ufer beginnt (X).</summary>
    public static float JettyStartX => LakeCenter.X - LakeRadius.X * MathF.Sqrt(1f - MathF.Pow((JettyZ - LakeCenter.Y) / LakeRadius.Y, 2f)) - 2f;

    public static bool InForest(Vector2 p) => p.X <= ForestX;

    /// <summary>Start und Testparcours (−Z) bleiben frei, wie am Strand.</summary>
    public static bool IsReserved(Vector2 p) => BeachLayout.IsReserved(p);

    // ---------- Viertel und Orientierungspunkte ----------

    public enum Quarter : byte { Seasonal, TentMeadow, BurntCorner, Family }

    /// <summary>Viertel eines Punkts: Nordwest Dauercamper, Nordost Zeltwiese, Südwest Brandecke, Südost Familien.</summary>
    public static Quarter QuarterOf(Vector2 p) => (p.X < 0f, p.Y < 0f) switch
    {
        (true, true) => Quarter.Seasonal,
        (false, true) => Quarter.TentMeadow,
        (true, false) => Quarter.BurntCorner,
        _ => Quarter.Family,
    };

    public static readonly Vector2 Reception = new(-31f, 33f);
    public static readonly Vector2 Shop = new(31f, 33f);
    public static readonly Vector2[] WashHouses = { new(-75f, -75f), new(73f, 75f) };
    public static readonly Vector2 Playground = new(25f, 125f);
    public static readonly Vector2 BarbecueSite = new(73f, -75f);
    /// <summary>Dixi-Reihen (je drei Klos nebeneinander).</summary>
    public static readonly Vector2[] ToiletRows = { new(73f, -128f), new(-75f, 25f), new(-25f, 125f), new(125f, -25f) };
    /// <summary>Holzlager am Waldrand.</summary>
    public static readonly Vector2[] WoodPiles = { new(-124f, -75f), new(-124f, 25f), new(-124f, 125f) };

    /// <summary>Platz, den ein Orientierungspunkt braucht (Halbmesser).</summary>
    public static IEnumerable<(Vector2 Pos, float Radius)> Landmarks()
    {
        yield return (Reception, 9f);
        yield return (Shop, 9f);
        foreach (var w in WashHouses) yield return (w, 10f);
        yield return (Playground, 13f);
        yield return (BarbecueSite, 9f);
        foreach (var t in ToiletRows) yield return (t, 6f);
        foreach (var w in WoodPiles) yield return (w, 5f);
    }

    /// <summary>Feste Lagerplätze für Wurfgegenstände: Gasflaschen und Ölfässer, Kühlboxen an Laden und Grill, Bälle am See.</summary>
    public static readonly Depot[] Depots =
    {
        // Gasflaschen: Gastausch am Platzladen, an den Waschhäusern und in jedem Viertel.
        new(new Vector2(43f, 21f), DepotKind.Propane, 5),
        new(new Vector2(-62f, -66f), DepotKind.Propane, 4), new(new Vector2(84f, 64f), DepotKind.Propane, 4),
        new(new Vector2(-75f, -125f), DepotKind.Propane, 4), new(new Vector2(62f, -66f), DepotKind.Propane, 4),
        new(new Vector2(-75f, 75f), DepotKind.Propane, 4), new(new Vector2(-25f, 75f), DepotKind.Propane, 4),
        new(new Vector2(125f, -75f), DepotKind.Propane, 4),
        // Ölfässer an den Holzlagern, an der Brandecke und in der Nordost-Ecke.
        new(new Vector2(-117f, -66f), DepotKind.Barrels, 4), new(new Vector2(-117f, 34f), DepotKind.Barrels, 4),
        new(new Vector2(-117f, 134f), DepotKind.Barrels, 4), new(new Vector2(-25f, 140f), DepotKind.Barrels, 4),
        new(new Vector2(125f, -125f), DepotKind.Barrels, 4),
        // Kühlboxen am Platzladen und am Grillplatz, eine am See.
        new(new Vector2(20f, 42f), DepotKind.Coolers, 4), new(new Vector2(84f, -66f), DepotKind.Coolers, 3),
        new(new Vector2(104f, -8f), DepotKind.Coolers, 3),
        // Wasserbälle am Spielplatz und an der Liegewiese.
        new(new Vector2(12f, 112f), DepotKind.BeachBalls, 5), new(new Vector2(104f, 26f), DepotKind.BeachBalls, 4),
    };

    // ---------- Stellplatz-Gruppen ----------

    /// <summary>Halbmesser einer Stellplatz-Gruppe (Wohnwagen mit Vorzelt oder Zeltkreis); die Gruppe bleibt frei von Gassen.</summary>
    public const float GroupRadius = 6f;
    /// <summary>Freier Rand zwischen Gruppe und Gasse.</summary>
    public const float GroupLaneMargin = 1.5f;

    /// <summary>Darf hier eine ganze Stellplatz-Gruppe stehen (frei von Gassen, Wald, See, Bauten, Lagerplätzen, Start)?</summary>
    public static bool FreeForGroup(Vector2 c)
    {
        if (MathF.Abs(c.X) > Inner - GroupRadius || MathF.Abs(c.Y) > Inner - GroupRadius) return false;
        if (OnLane(c, GroupRadius + GroupLaneMargin)) return false;
        if (c.X - GroupRadius <= ForestX + 2f) return false;
        if (AtLake(c) || IsReserved(c)) return false;
        for (int k = 0; k < 8; k++)
        {
            float a = k * MathF.PI / 4f;
            var edge = c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * GroupRadius;
            if (AtLake(edge) || IsReserved(edge)) return false;
        }
        foreach (var (pos, r) in Landmarks()) if (Vector2.Distance(c, pos) < r + GroupRadius + 2f) return false;
        foreach (var d in Depots) if (Vector2.Distance(c, d.Pos) < GroupRadius + 4f) return false;
        return true;
    }

    private static Vector2[]? _groups;

    /// <summary>
    /// Mittelpunkte der Stellplatz-Gruppen: In jedem Block zwischen zwei Gassen meist zwei mal zwei Gruppen, mit kleinem Versatz,
    /// nur wo <see cref="FreeForGroup"/> passt (fester Seed). Etwa jede siebte Stelle bleibt als freie Wiese leer.
    /// </summary>
    public static IReadOnlyList<Vector2> GroupCenters()
    {
        if (_groups != null) return _groups;
        var rng = new Random(712);
        var list = new List<Vector2>();
        float edge = Inner - GroupRadius - 1.5f;
        var xs = Rows(new[] { (-100f, 4f), (-50f, 4f), (0f, MainRoadWidth / 2f), (50f, 4f), (ShoreRoadX, 4f) }, ForestX + 2f + GroupRadius, edge);
        var zs = Rows(new[] { (-100f, 4f), (-50f, 4f), (0f, MainRoadWidth / 2f), (50f, 4f), (100f, 4f) }, -edge, edge);
        foreach (float z in zs)
            foreach (float x in xs)
            {
                var c = new Vector2(x + (float)(rng.NextDouble() * 3 - 1.5), z + (float)(rng.NextDouble() * 3 - 1.5));
                if (rng.NextDouble() < 0.14 || !FreeForGroup(c)) continue;
                bool clash = false;
                foreach (var o in list) if (Vector2.Distance(o, c) < 2f * GroupRadius + 4f) { clash = true; break; }
                if (!clash) list.Add(c);
            }
        _groups = list.ToArray();
        return _groups;
    }

    /// <summary>Reihen-Mitten zwischen den Gassen: je freiem Streifen eine Reihe, ab 16 m Breite zwei, dazwischen bleibt ein Rasenweg.</summary>
    private static List<float> Rows((float Center, float Half)[] lanes, float lo, float hi)
    {
        var rows = new List<float>();
        float margin = GroupRadius + GroupLaneMargin + 1.5f; // plus Versatz
        float start = lo;
        foreach (var (c, h) in lanes)
        {
            AddStrip(rows, start, c - h - margin);
            start = c + h + margin;
        }
        AddStrip(rows, start, hi);
        return rows;
    }

    private static void AddStrip(List<float> rows, float a, float b)
    {
        if (b < a) return;
        float len = b - a;
        if (len < 16f) { rows.Add((a + b) / 2f); return; }
        int n = 2 + (int)((len - 16f) / 20f);
        for (int i = 0; i < n; i++) rows.Add(a + i * len / (n - 1));
    }

    /// <summary>Platz für einen Nachschub-Abwurf: Rasen oder Gasse, nicht im Wald, im See, in einer Gruppe oder an einem Bau.</summary>
    public static bool FreeForDrop(Vector2 p)
    {
        if (IsReserved(p) || InForest(p) || AtLake(p)) return false;
        if (MathF.Abs(p.X) > Inner - 5f || MathF.Abs(p.Y) > Inner - 5f) return false;
        foreach (var c in GroupCenters()) if (Vector2.Distance(p, c) < GroupRadius + 1.5f) return false;
        foreach (var (pos, r) in Landmarks()) if (Vector2.Distance(p, pos) < r) return false;
        foreach (var d in Depots) if (Vector2.Distance(p, d.Pos) < 4f) return false;
        return true;
    }
}
