using System;
using System.Collections.Generic;
using System.Numerics;

namespace ZweiAmSteuer.Core.World;

/// <summary>
/// Seebrücke und Hafen (Biom 4, GDD 10.2), gebaut am 07.12.2026 nach dem Vorbild von Strand, Campingplatz und
/// Kleingarten. Was das Biom beim Fahren ausmacht: schmale Holzstege über tiefem Wasser. Wer danebenfährt, fällt ins
/// Hafenbecken, verliert 15 % HP und wird mit dem Rettungsring an die letzte sichere Stelle gesetzt (<see cref="WaterRescue"/>).
/// <list type="bullet">
/// <item>Osten: Hafenbecken ab der Kaikante, fünf Stege, in der Mitte die breite Seebrücke mit Leuchtturm; je zwei Stege
/// sind am Kopf verbunden (Stegrunde).</item>
/// <item>Nordwest: Containerterminal, Stapel in Reihen (schwer, Greifhaken-Anker), Ladekräne mit Container am Haken.</item>
/// <item>Südwest: Fischereihafen (inneres Becken mit Stegkreuz), Fischmarkt mit Ständen und Fischfässern.</item>
/// <item>Südost: Hafenmeisterei am Start, Werft mit Booten auf Hängern.</item>
/// <item>Westrand: Lagerhallen.</item>
/// </list>
/// Start und Testparcours (−Z) bleiben frei wie in den anderen Biomen.
/// </summary>
public static class HarbourLayout
{
    public const float Inner = 157f;
    /// <summary>Kaikante: östlich davon ist tiefes Wasser (außer auf Stegen).</summary>
    public const float QuayX = 50f;
    /// <summary>Kaistraße längs der Kaikante (Mitte X).</summary>
    public const float QuayRoadX = 36f;
    public const float MainRoadWidth = 14f;
    public const float RoadWidth = 10f;
    public const float PierHalfWidth = 3.5f;
    /// <summary>So viel HP kostet ein Sturz ins Wasser (Anteil an den Höchst-HP, GDD 10.2).</summary>
    public const float FallDamageShare = 0.15f;

    /// <summary>Inneres Becken des Fischereihafens.</summary>
    public static readonly Vector2 BasinCenter = new(-105f, 105f);
    public static readonly Vector2 BasinHalf = new(34f, 34f);

    /// <summary>Stege und Seebrücke (befahrbar über Wasser).</summary>
    public static IReadOnlyList<CampingLayout.Lane> Piers { get; } = new CampingLayout.Lane[]
    {
        new(false, -125f, PierHalfWidth, QuayX - 1f, 150f),
        new(false, -60f, PierHalfWidth, QuayX - 1f, 150f),
        new(false, 5f, 6f, QuayX - 1f, 160f),                 // Seebrücke
        new(false, 70f, PierHalfWidth, QuayX - 1f, 150f),
        new(false, 130f, PierHalfWidth, QuayX - 1f, 150f),
        new(true, 147f, PierHalfWidth, -128.5f, -56.5f),      // Stegkopf Nord
        new(true, 147f, PierHalfWidth, 66.5f, 133.5f),        // Stegkopf Süd
        new(true, 152f, 8f, -6f, 16f),                        // Plattform am Leuchtturm
        // Stegkreuz im Fischereihafen.
        new(true, BasinCenter.X, 3f, BasinCenter.Y - BasinHalf.Y - 1f, BasinCenter.Y + BasinHalf.Y + 1f),
        new(false, BasinCenter.Y, 3f, BasinCenter.X - BasinHalf.X - 1f, BasinCenter.X + BasinHalf.X + 1f),
    };

    public static readonly Vector2 Lighthouse = new(154f, 5f);

    /// <summary>Straßen an Land.</summary>
    public static IReadOnlyList<CampingLayout.Lane> Roads { get; } = new CampingLayout.Lane[]
    {
        new(true, 0f, MainRoadWidth / 2f, -Inner, Inner),
        new(false, 0f, MainRoadWidth / 2f, -Inner, QuayX),
        new(true, QuayRoadX, RoadWidth / 2f, -Inner, Inner),
        // Containerterminal.
        new(false, -45f, RoadWidth / 2f, -Inner, 0f), new(false, -95f, RoadWidth / 2f, -Inner, 0f), new(false, -140f, RoadWidth / 2f, -Inner, QuayX),
        new(true, -60f, RoadWidth / 2f, -Inner, 0f), new(true, -110f, RoadWidth / 2f, -Inner, 0f),
        // Ringstraße um den Fischereihafen und Werftstraße.
        new(false, 60f, RoadWidth / 2f, -Inner, QuayRoadX), new(true, -60f, RoadWidth / 2f, 0f, Inner),
    };

    public static bool OnPier(Vector2 p, float margin = 0f)
    {
        foreach (var l in Piers) if (l.Contains(p, margin)) return true;
        return false;
    }

    public static bool OnRoad(Vector2 p, float margin = 0f)
    {
        foreach (var l in Roads) if (l.Contains(p, margin)) return true;
        return false;
    }

    public static bool InBasin(Vector2 p) =>
        MathF.Abs(p.X - BasinCenter.X) <= BasinHalf.X && MathF.Abs(p.Y - BasinCenter.Y) <= BasinHalf.Y;

    /// <summary>Tiefes Wasser: Hafenbecken oder Fischereihafen, nicht auf einem Steg.</summary>
    public static bool InDeepWater(Vector2 p) => (p.X >= QuayX || InBasin(p)) && !OnPier(p);

    /// <summary>Wasser oder höchstens <paramref name="margin"/> Meter davon entfernt (für Bauten und Lager).</summary>
    public static bool NearWater(Vector2 p, float margin)
    {
        if (InDeepWater(p)) return true;
        for (int k = 0; k < 8; k++)
        {
            float a = k * MathF.PI / 4f;
            if (InDeepWater(p + new Vector2(MathF.Cos(a), MathF.Sin(a)) * margin)) return true;
        }
        return false;
    }

    /// <summary>Sichere Stelle zum Absetzen nach einem Sturz: Land, 4 m vom Wasser weg.</summary>
    public static bool SafeGround(Vector2 p) => !NearWater(p, 4f) && MathF.Abs(p.X) < Inner && MathF.Abs(p.Y) < Inner;

    public static bool IsReserved(Vector2 p) => BeachLayout.IsReserved(p);

    // ---------- Bauten ----------

    public static readonly Vector2 HarbourOffice = new(16f, 40f);
    public static readonly Vector2 FishMarket = new(-35f, 40f);
    /// <summary>Lagerhallen am Westrand (Mitte; je 16 x 36 m).</summary>
    public static readonly Vector2[] Warehouses = { new(-150f, -118f), new(-150f, -70f), new(-150f, -20f), new(-150f, 28f) };
    public static readonly Vector2 WarehouseHalf = new(7f, 18f);
    /// <summary>Ladekräne: zwei im Containerterminal, zwei an der Kaikante. Unter jedem hängt ein Container (Lagerplatz).</summary>
    public static readonly Vector2[] Cranes = { new(-85f, -70f), new(-35f, -118f), new(45.5f, -95f), new(45.5f, 35f) };
    /// <summary>Boote auf Hängern in der Werft.</summary>
    public static readonly Vector2[] Yard = { new(-30f, 85f), new(-30f, 105f), new(-30f, 125f), new(-30f, 145f), new(15f, 85f), new(15f, 105f), new(15f, 125f), new(15f, 145f) };

    public static IEnumerable<(Vector2 Pos, float Radius)> Landmarks()
    {
        yield return (HarbourOffice, 8f);
        yield return (FishMarket, 12f);
        foreach (var w in Warehouses) yield return (w, 19f);
        foreach (var c in Cranes) yield return (c, 5f);
        foreach (var y in Yard) yield return (y, 5f);
    }

    // ---------- Containerstapel ----------

    /// <summary>Halbe Maße eines Stapels (Container längs X).</summary>
    public static readonly Vector2 StackHalf = new(6.2f, 1.4f);

    private static Vector2[]? _stacks;

    /// <summary>Containerstapel im Terminal: Reihen zwischen den Straßen, mit Gassen, frei von Kränen und Start.</summary>
    public static IReadOnlyList<Vector2> Stacks()
    {
        if (_stacks != null) return _stacks;
        var list = new List<Vector2>();
        var rng = new Random(4711);
        for (float z = -152f; z <= -12f; z += 4.4f)
            for (float x = -145f; x <= -32f; x += 15f)
            {
                var c = new Vector2(x, z);
                if (rng.NextDouble() < 0.18 || !FreeForStack(c)) continue;
                list.Add(c);
            }
        _stacks = list.ToArray();
        return _stacks;
    }

    private static bool FreeForStack(Vector2 c)
    {
        var corners = new[] { c + StackHalf, c - StackHalf, c + new Vector2(StackHalf.X, -StackHalf.Y), c + new Vector2(-StackHalf.X, StackHalf.Y), c };
        foreach (var q in corners)
        {
            if (OnRoad(q, 1.5f) || IsReserved(q) || NearWater(q, 3f)) return false;
            foreach (var w in Warehouses) if (MathF.Abs(q.X - w.X) < WarehouseHalf.X + 3f && MathF.Abs(q.Y - w.Y) < WarehouseHalf.Y + 3f) return false;
            foreach (var cr in Cranes) if (Vector2.Distance(q, cr) < 8f) return false;
        }
        return true;
    }

    // ---------- Lager ----------

    /// <summary>Feste Lagerplätze: Container unter den Kränen, Fischfässer am Markt und an den Stegen, Ölfässer im Terminal, Eiskisten.</summary>
    public static readonly Depot[] Depots =
    {
        new(Cranes[0], DepotKind.Container, 1), new(Cranes[1], DepotKind.Container, 1),
        new(Cranes[2], DepotKind.Container, 1), new(Cranes[3], DepotKind.Container, 1),
        // Fischfässer: am Fischmarkt, an den Stegansätzen und am Fischereihafen.
        new(new Vector2(-20f, 52f), DepotKind.FishBarrels, 5), new(new Vector2(44f, -128f), DepotKind.FishBarrels, 3),
        new(new Vector2(44f, 132f), DepotKind.FishBarrels, 3), new(new Vector2(-60f, 140f), DepotKind.FishBarrels, 4),
        new(new Vector2(-148f, 90f), DepotKind.FishBarrels, 4), new(new Vector2(-12f, 120f), DepotKind.FishBarrels, 4),
        // Ölfässer im Terminal und an den Hallen.
        new(new Vector2(-130f, -150f), DepotKind.Barrels, 4), new(new Vector2(-84f, -45f + 9f), DepotKind.Barrels, 4),
        new(new Vector2(-130f, 55f), DepotKind.Barrels, 4), new(new Vector2(-40f, -150f), DepotKind.Barrels, 4),
        // Eiskisten (Kühlboxen) am Fischmarkt und an der Hafenmeisterei.
        new(new Vector2(-50f, 30f), DepotKind.Coolers, 4), new(new Vector2(24f, 52f), DepotKind.Coolers, 3),
    };

    /// <summary>Platz für einen Nachschub-Abwurf: Land, nicht am Wasser, nicht in Stapeln oder Bauten.</summary>
    public static bool FreeForDrop(Vector2 p)
    {
        if (IsReserved(p) || NearWater(p, 2f)) return false;
        if (MathF.Abs(p.X) > Inner - 5f || MathF.Abs(p.Y) > Inner - 5f) return false;
        foreach (var s in Stacks()) if (MathF.Abs(p.X - s.X) < StackHalf.X + 1.5f && MathF.Abs(p.Y - s.Y) < StackHalf.Y + 1.5f) return false;
        foreach (var (pos, r) in Landmarks()) if (Vector2.Distance(p, pos) < r + 2f) return false;
        foreach (var d in Depots) if (Vector2.Distance(p, d.Pos) < 4f) return false;
        return true;
    }
}

/// <summary>
/// Rettungsring (Hafen, GDD 10.2): Merkt sich die letzte sichere Stelle an Land. Fährt der Wagen ins tiefe Wasser und
/// ist nicht in der Luft, gibt es nach <see cref="SinkSeconds"/> einen Sturz: der Aufrufer setzt den Wagen an
/// <see cref="LastSafe"/> und zieht <see cref="HarbourLayout.FallDamageShare"/> der Höchst-HP ab.
/// </summary>
public sealed class WaterRescue
{
    public const float SinkSeconds = 0.35f;
    private float _wet;

    public Vector2 LastSafe { get; private set; } = Vector2.Zero;
    public float LastHeading { get; private set; }
    public int Falls { get; private set; }

    /// <summary>Ein Tick. Liefert true, wenn der Wagen jetzt gerettet werden muss.</summary>
    public bool Tick(float dt, Vector2 pos, float heading, bool airborne, Func<Vector2, bool> inWater, Func<Vector2, bool> safe)
    {
        if (airborne) return false;
        if (!inWater(pos))
        {
            _wet = 0f;
            if (safe(pos)) { LastSafe = pos; LastHeading = heading; }
            return false;
        }
        _wet += dt;
        if (_wet < SinkSeconds) return false;
        _wet = 0f;
        Falls++;
        return true;
    }
}
