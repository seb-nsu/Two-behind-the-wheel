using System;
using System.Collections.Generic;
using System.Numerics;

namespace ZweiAmSteuer.Core.World;

/// <summary>
/// Kleingartenkolonie „Frohsinn e. V.“ (Biom 3, GDD 10.2), gebaut am 07.12.2026 nach dem Vorbild von Strand und
/// Campingplatz: erkennbare Viertel, klare Wege, Werfbares an festen Lagerplätzen. Was das Biom beim Fahren ausmacht,
/// sind die Hecken: Parzellen sind von mittelschweren Hecken umgeben, die bremsen, im Drift oder Turbo aber
/// durchbrochen werden. Wer eine Hecke durchbricht, hat sich eine eigene Abkürzung gebaut, die bis zum Rundenende bleibt.
/// <list type="bullet">
/// <item>Hauptwege kreuzen sich am Start (Vereinsheim), ein Ringweg läuft um die Kolonie, Gartenwege teilen jedes Viertel
/// in vier Blöcke mit je bis zu vier Parzellen.</item>
/// <item>Nordwest: Alte Kolonie, Hecken rundum und zwischen den Parzellen (das Labyrinth).</item>
/// <item>Nordost: Gemüsebeete, offen mit Zäunen, weiche Beete bremsen, Gewächshäuser, viele Rasensprenger.</item>
/// <item>Südwest: Laubenpieper, Lauben mit Zwergenparade, Hecke zum Weg und Zäune dazwischen, Vereinsheim am Start.</item>
/// <item>Südost: Vereinswiese mit Festzelt, Spielplatz und Teich (Wasser bremst wie am Strand).</item>
/// <item>Außerhalb des Rings: Obstwiesen mit Bäumen (Greifhaken-Anker), Komposthaufen und den Lagerplätzen.</item>
/// </list>
/// Start und Testparcours (−Z) bleiben frei wie in den anderen Biomen; die Minikarte zeichnet dieselben Zonen.
/// </summary>
public static class GardenLayout
{
    public enum Quarter : byte { OldColony, Vegetables, Arbours, Club }

    /// <summary>Was in einem Block zwischen den Wegen steht.</summary>
    public enum BlockKind : byte { Parcels, Clubhouse, Festival, Playground, Pond }

    /// <summary>Hecke (mittel: bremst, im Drift/Turbo durchbrechbar) oder Gartenzaun (leicht, zersplittert immer).</summary>
    public enum WallKind : byte { Hedge, Fence }

    /// <summary>Rechteck über Mitte und halbe Kantenlängen.</summary>
    public readonly record struct Rect(Vector2 Center, Vector2 Half)
    {
        public bool Contains(Vector2 p, float margin = 0f) =>
            MathF.Abs(p.X - Center.X) <= Half.X + margin && MathF.Abs(p.Y - Center.Y) <= Half.Y + margin;

        public Vector2 Min => Center - Half;
        public Vector2 Max => Center + Half;
    }

    public readonly record struct Block(Rect Area, Quarter Quarter, BlockKind Kind);

    /// <summary>Parzelle mit Tor (Mitte der Lücke in der Wand zum Weg).</summary>
    public readonly record struct Parcel(Rect Area, Quarter Quarter, Vector2 Gate);

    /// <summary>Gerades Wandstück von <paramref name="A"/> nach <paramref name="B"/> (achsparallel, Tore schon ausgespart).</summary>
    public readonly record struct Wall(Vector2 A, Vector2 B, WallKind Kind)
    {
        public float Length => Vector2.Distance(A, B);
    }

    /// <summary>Halbe Kantenlänge des bebauten Bereichs (Katapult-Kanten bleiben frei).</summary>
    public const float Inner = 157f;
    public const float MainRoadWidth = 14f;
    /// <summary>Ringweg um die Kolonie (Mittellinie bei ± diesem Wert).</summary>
    public const float Ring = 118f;
    public const float RingWidth = 8f;
    /// <summary>Gartenwege (Mittellinie bei ± diesem Wert).</summary>
    public const float GardenPath = 64f;
    public const float GardenPathWidth = 6f;

    /// <summary>Tempo auf dem Rasen neben den Wegen.</summary>
    public const float LawnSpeedFactor = 0.92f;
    /// <summary>Tempo auf weicher Beet-Erde.</summary>
    public const float SoilSpeedFactor = 0.78f;
    /// <summary>Breite einer Tor-Lücke (m): ein Wagen passt durch, ohne zu bremsen.</summary>
    public const float GateWidth = 6f;
    /// <summary>Länge eines Wandstücks, das als Ganzes zerbricht (eine Abkürzung ist so breit wie ein Wagen).</summary>
    public const float WallSegment = 5f;

    /// <summary>Gartenteich der Vereinswiese.</summary>
    public static readonly Vector2 PondCenter = new(90.5f, 90.5f);
    public static readonly Vector2 PondRadius = new(19f, 16f);
    public const float PondBank = 4f;

    public static readonly Vector2 Clubhouse = new(-36f, 40f);
    public static readonly Vector2 FestTent = new(36f, 40f);
    public static readonly Vector2 Playground = new(34f, 90f);
    /// <summary>Komposthaufen auf den Obstwiesen.</summary>
    public static readonly Vector2[] Compost = { new(-138f, -40f), new(138f, -96f), new(-96f, 138f), new(138f, 30f) };

    /// <summary>Alle befahrbaren Wege (Hauptwege, Ring, Gartenwege).</summary>
    public static IReadOnlyList<CampingLayout.Lane> Paths { get; } = BuildPaths();

    private static CampingLayout.Lane[] BuildPaths()
    {
        float rh = RingWidth / 2f, gh = GardenPathWidth / 2f, re = Ring + rh;
        return new CampingLayout.Lane[]
        {
            new(true, 0f, MainRoadWidth / 2f, -Inner, Inner),
            new(false, 0f, MainRoadWidth / 2f, -Inner, Inner),
            new(true, -Ring, rh, -re, re), new(true, Ring, rh, -re, re),
            new(false, -Ring, rh, -re, re), new(false, Ring, rh, -re, re),
            new(true, -GardenPath, gh, -Ring, Ring), new(true, GardenPath, gh, -Ring, Ring),
            new(false, -GardenPath, gh, -Ring, Ring), new(false, GardenPath, gh, -Ring, Ring),
        };
    }

    public static bool OnPath(Vector2 p, float margin = 0f)
    {
        foreach (var l in Paths)
            if (l.Contains(p, margin)) return true;
        return false;
    }

    public static bool InPond(Vector2 p)
    {
        var d = (p - PondCenter) / PondRadius;
        return d.LengthSquared() <= 1f;
    }

    /// <summary>Im Teich oder auf dem Ufer drumherum.</summary>
    public static bool AtPond(Vector2 p)
    {
        var d = (p - PondCenter) / (PondRadius + new Vector2(PondBank, PondBank));
        return d.LengthSquared() <= 1f;
    }

    /// <summary>Außerhalb des Rings: Obstwiesen.</summary>
    public static bool InOrchard(Vector2 p) => MathF.Max(MathF.Abs(p.X), MathF.Abs(p.Y)) > Ring + RingWidth / 2f;

    public static bool IsReserved(Vector2 p) => BeachLayout.IsReserved(p);

    public static Quarter QuarterOf(Vector2 p) => (p.X < 0f, p.Y < 0f) switch
    {
        (true, true) => Quarter.OldColony,
        (false, true) => Quarter.Vegetables,
        (true, false) => Quarter.Arbours,
        _ => Quarter.Club,
    };

    // ---------- Blöcke, Parzellen, Wände ----------

    /// <summary>Spannen der Blöcke je Achse: zwischen Hauptweg, Gartenweg und Ring.</summary>
    private static readonly (float Lo, float Hi)[] Spans =
    {
        (-Ring + RingWidth / 2f, -GardenPath - GardenPathWidth / 2f),
        (-GardenPath + GardenPathWidth / 2f, -MainRoadWidth / 2f),
        (MainRoadWidth / 2f, GardenPath - GardenPathWidth / 2f),
        (GardenPath + GardenPathWidth / 2f, Ring - RingWidth / 2f),
    };

    private static Block[]? _blocks;

    /// <summary>Die 16 Blöcke innerhalb des Rings.</summary>
    public static IReadOnlyList<Block> Blocks()
    {
        if (_blocks != null) return _blocks;
        var list = new List<Block>();
        foreach (var (z0, z1) in Spans)
            foreach (var (x0, x1) in Spans)
            {
                var c = new Vector2((x0 + x1) / 2f, (z0 + z1) / 2f);
                var area = new Rect(c, new Vector2((x1 - x0) / 2f, (z1 - z0) / 2f));
                var q = QuarterOf(c);
                var kind = BlockKind.Parcels;
                if (area.Contains(Clubhouse)) kind = BlockKind.Clubhouse;
                else if (area.Contains(FestTent)) kind = BlockKind.Festival;
                else if (area.Contains(Playground)) kind = BlockKind.Playground;
                else if (area.Contains(PondCenter)) kind = BlockKind.Pond;
                list.Add(new Block(area, q, kind));
            }
        _blocks = list.ToArray();
        return _blocks;
    }

    /// <summary>Freier Rand zwischen Weg und Parzellen-Wand.</summary>
    public const float BlockInset = 1.5f;

    private static Parcel[]? _parcels;
    private static Wall[]? _walls;

    /// <summary>Parzellen: je Block zwei mal zwei, außer wo Start, Testparcours oder Sonderflächen liegen.</summary>
    public static IReadOnlyList<Parcel> Parcels()
    {
        if (_parcels == null) Build();
        return _parcels!;
    }

    /// <summary>Hecken und Zäune um die Parzellen, mit Toren zum Weg und (in der Alten Kolonie) Durchgängen dazwischen.</summary>
    public static IReadOnlyList<Wall> Walls()
    {
        if (_walls == null) Build();
        return _walls!;
    }

    private static void Build()
    {
        var parcels = new List<Parcel>();
        var walls = new List<Wall>();
        var rng = new Random(1977);
        foreach (var b in Blocks())
        {
            if (b.Kind != BlockKind.Parcels) continue;
            var inner = new Rect(b.Area.Center, b.Area.Half - new Vector2(BlockInset, BlockInset));
            // Zwei mal zwei Parzellen; Zellen am Start oder im Testparcours fallen weg.
            var cells = new Rect?[2, 2];
            for (int ix = 0; ix < 2; ix++)
                for (int iz = 0; iz < 2; iz++)
                {
                    var half = new Vector2(inner.Half.X / 2f, inner.Half.Y / 2f);
                    var c = inner.Min + half + new Vector2(ix * 2f * half.X, iz * 2f * half.Y);
                    var r = new Rect(c, half);
                    if (Touches(r, IsReserved) || Touches(r, AtPond)) continue;
                    cells[ix, iz] = r;
                }

            var wallOuter = b.Quarter == Quarter.Vegetables ? WallKind.Fence : WallKind.Hedge;
            WallKind? divider = b.Quarter switch
            {
                Quarter.OldColony => WallKind.Hedge,
                Quarter.Vegetables => null,
                _ => WallKind.Fence,
            };

            for (int ix = 0; ix < 2; ix++)
                for (int iz = 0; iz < 2; iz++)
                {
                    if (cells[ix, iz] is not { } r) continue;
                    // Tor: abwechselnd zum Weg in X- oder Z-Richtung (die Außenseite der Zelle im Block).
                    bool gateOnZ = (ix + iz + (int)b.Quarter) % 2 == 0;
                    var gate = gateOnZ
                        ? new Vector2(r.Center.X, iz == 0 ? r.Min.Y : r.Max.Y)
                        : new Vector2(ix == 0 ? r.Min.X : r.Max.X, r.Center.Y);
                    parcels.Add(new Parcel(r, b.Quarter, gate));

                    // Außenseiten (zum Weg) mit Tor-Lücke; Innenseiten zur Nachbarzelle nur einmal (nach +X, +Z).
                    var lo = r.Min; var hi = r.Max;
                    AddSide(walls, new Vector2(lo.X, iz == 0 ? lo.Y : hi.Y), new Vector2(hi.X, iz == 0 ? lo.Y : hi.Y), wallOuter, gateOnZ ? gate : null);
                    AddSide(walls, new Vector2(ix == 0 ? lo.X : hi.X, lo.Y), new Vector2(ix == 0 ? lo.X : hi.X, hi.Y), wallOuter, gateOnZ ? null : gate);
                    if (divider is { } dk)
                    {
                        // Innenseite zur Nachbarzelle (oder Außenwand, wenn die Nachbarzelle fehlt).
                        bool hasX = ix == 0 ? cells[1, iz] != null : cells[0, iz] != null;
                        bool hasZ = iz == 0 ? cells[ix, 1] != null : cells[ix, 0] != null;
                        float sx = ix == 0 ? hi.X : lo.X, sz = iz == 0 ? hi.Y : lo.Y;
                        if (!hasX) AddSide(walls, new Vector2(sx, lo.Y), new Vector2(sx, hi.Y), wallOuter, null);
                        else if (ix == 0) AddSide(walls, new Vector2(sx, lo.Y), new Vector2(sx, hi.Y), dk, Passage(rng, dk, new Vector2(sx, r.Center.Y)));
                        if (!hasZ) AddSide(walls, new Vector2(lo.X, sz), new Vector2(hi.X, sz), wallOuter, null);
                        else if (iz == 0) AddSide(walls, new Vector2(lo.X, sz), new Vector2(hi.X, sz), dk, Passage(rng, dk, new Vector2(r.Center.X, sz)));
                    }
                }
        }
        _parcels = parcels.ToArray();
        _walls = walls.ToArray();
    }

    /// <summary>Durchgang in einer Trennwand: in der Alten Kolonie nur jede zweite (Labyrinth), Zäune haben immer einen.</summary>
    private static Vector2? Passage(Random rng, WallKind kind, Vector2 mid) =>
        kind == WallKind.Fence || rng.NextDouble() < 0.5 ? mid : null;

    private static void AddSide(List<Wall> walls, Vector2 a, Vector2 b, WallKind kind, Vector2? gate)
    {
        if (gate is not { } g)
        {
            walls.Add(new Wall(a, b, kind));
            return;
        }
        var dir = Vector2.Normalize(b - a);
        float t = Vector2.Dot(g - a, dir);
        float len = Vector2.Distance(a, b);
        float g0 = Math.Clamp(t - GateWidth / 2f, 0f, len), g1 = Math.Clamp(t + GateWidth / 2f, 0f, len);
        if (g0 > 0.5f) walls.Add(new Wall(a, a + dir * g0, kind));
        if (len - g1 > 0.5f) walls.Add(new Wall(a + dir * g1, b, kind));
    }

    private static bool Touches(Rect r, Func<Vector2, bool> test)
    {
        for (int i = 0; i <= 4; i++)
            for (int j = 0; j <= 4; j++)
                if (test(r.Min + new Vector2(i * r.Half.X / 2f, j * r.Half.Y / 2f))) return true;
        return false;
    }

    /// <summary>In einer Parzelle (mit Rand)?</summary>
    public static bool InParcel(Vector2 p, float margin = 0f)
    {
        foreach (var pc in Parcels()) if (pc.Area.Contains(p, margin)) return true;
        return false;
    }

    // ---------- Wahrzeichen-Parzellen ----------

    /// <summary>
    /// Wahrzeichen-Parzellen (Gutachten 18.12.2026, Punkt 26): Die Kolonie sah überall gleich aus. Drei Parzellen an den
    /// Kreuzungen der Gartenwege bekommen etwas, das man über die Hecken hinweg erkennt und an dem man sich merkt,
    /// wo man ist. Im Südosten übernehmen Teich und Festwiese diese Rolle.
    /// </summary>
    public enum LandmarkKind : byte
    {
        /// <summary>Alte Kolonie: ein sieben Meter hoher Gartenzwerg, über alle Hecken sichtbar (schwer, Greifhaken-Anker).</summary>
        GiantGnome,
        /// <summary>Laubenpieper: Gartenparty mit Pavillons, Lichterkette, Luftballons, Grill und Gasflaschen.</summary>
        GardenParty,
        /// <summary>Gemüsebeete: verwilderte Parzelle, hohes Gras und Wildblumen statt Beeten, Badewanne und Schrott.</summary>
        Wilderness,
    }

    /// <summary>Wo die Wahrzeichen hinsollen: die Parzelle, deren Mitte am nächsten liegt.</summary>
    private static readonly (LandmarkKind Kind, Vector2 Near)[] LandmarkTargets =
    {
        (LandmarkKind.GiantGnome, new Vector2(-79.5f, -79.5f)),
        (LandmarkKind.GardenParty, new Vector2(-79.5f, 79.5f)),
        (LandmarkKind.Wilderness, new Vector2(79.5f, -79.5f)),
    };

    private static (LandmarkKind Kind, Parcel Parcel)[]? _landmarkParcels;

    /// <summary>Die drei Wahrzeichen-Parzellen.</summary>
    public static IReadOnlyList<(LandmarkKind Kind, Parcel Parcel)> LandmarkParcels()
    {
        if (_landmarkParcels != null) return _landmarkParcels;
        var list = new List<(LandmarkKind, Parcel)>();
        foreach (var (kind, near) in LandmarkTargets)
        {
            Parcel best = default;
            float bd = float.MaxValue;
            foreach (var pc in Parcels())
            {
                float d = Vector2.DistanceSquared(pc.Area.Center, near);
                if (d < bd) { bd = d; best = pc; }
            }
            list.Add((kind, best));
        }
        _landmarkParcels = list.ToArray();
        return _landmarkParcels;
    }

    /// <summary>Wahrzeichen dieser Parzelle, sonst null.</summary>
    public static LandmarkKind? LandmarkOf(Parcel parcel)
    {
        foreach (var (kind, pc) in LandmarkParcels())
            if (pc.Area.Center == parcel.Area.Center) return kind;
        return null;
    }

    // ---------- Beete ----------

    private static Rect[]? _beds;

    /// <summary>
    /// Weiche Beete: in den Gemüse-Parzellen drei Streifen mit Gang dazwischen, sonst ein kleines Beet in einer Ecke
    /// gegenüber dem Tor.
    /// </summary>
    public static IReadOnlyList<Rect> Beds()
    {
        if (_beds != null) return _beds;
        var list = new List<Rect>();
        foreach (var pc in Parcels())
        {
            if (LandmarkOf(pc) != null) continue; // Wahrzeichen-Parzellen haben eigene Böden
            var r = pc.Area;
            if (pc.Quarter == Quarter.Vegetables)
            {
                bool alongX = r.Half.X >= r.Half.Y;
                float across = (alongX ? r.Half.Y : r.Half.X) - 2f;
                float stripe = (2f * across - 2f * 1.6f) / 3f;
                for (int k = 0; k < 3; k++)
                {
                    float off = -across + stripe / 2f + k * (stripe + 1.6f);
                    var c = r.Center + (alongX ? new Vector2(0f, off) : new Vector2(off, 0f));
                    var h = alongX ? new Vector2(r.Half.X - 3f, stripe / 2f) : new Vector2(stripe / 2f, r.Half.Y - 3f);
                    list.Add(new Rect(c, h));
                }
            }
            else
            {
                // Ecke gegenüber dem Tor.
                var away = Vector2.Normalize(r.Center - pc.Gate);
                var corner = r.Center + new Vector2(MathF.Sign(away.X == 0f ? 1f : away.X) * (r.Half.X - 4.5f), MathF.Sign(away.Y == 0f ? 1f : away.Y) * (r.Half.Y - 3.5f));
                list.Add(new Rect(corner, new Vector2(3f, 2f)));
            }
        }
        _beds = list.ToArray();
        return _beds;
    }

    public static bool OnSoil(Vector2 p)
    {
        foreach (var b in Beds()) if (b.Contains(p)) return true;
        return false;
    }

    /// <summary>Tempo-Faktor des Untergrunds ohne Kampf-Flächen: Weg 1, Rasen 0,92, Beet 0,78 (Teich rechnet der Kampf).</summary>
    public static float GroundSpeed(Vector2 p)
    {
        if (OnPath(p) || InPond(p)) return 1f;
        return OnSoil(p) ? SoilSpeedFactor : LawnSpeedFactor;
    }

    // ---------- Orientierungspunkte, Hydranten, Lager ----------

    /// <summary>Hydranten an den Einmündungen in den Ring, außen (mittel: im Drift/Turbo umgefahren = Fontäne).</summary>
    public static IReadOnlyList<Vector2> Hydrants { get; } = BuildHydrants();

    private static Vector2[] BuildHydrants()
    {
        var list = new List<Vector2>();
        float off = Ring + RingWidth / 2f + 2.5f;
        // Außen am Ring, wo Gartenwege und Hauptwege auf ihn treffen (auf der Obstwiese, nicht in Parzellen).
        foreach (float a in new[] { -GardenPath, GardenPath, 0f })
            foreach (float s in new[] { -1f, 1f })
            {
                float side = (a == 0f ? MainRoadWidth : GardenPathWidth) / 2f + 1.5f;
                list.Add(new Vector2(a + side, s * off));
                list.Add(new Vector2(s * off, a - side));
            }
        return list.ToArray();
    }

    /// <summary>Platz, den ein Orientierungspunkt braucht (Halbmesser).</summary>
    public static IEnumerable<(Vector2 Pos, float Radius)> Landmarks()
    {
        yield return (Clubhouse, 10f);
        yield return (FestTent, 10f);
        yield return (Playground, 12f);
        foreach (var c in Compost) yield return (c, 5f);
        foreach (var h in Hydrants) yield return (h, 1.5f);
    }

    /// <summary>Feste Lagerplätze: Düngersäcke an den Komposthaufen und Wegen, Benzinfässer der Rasenmäher, Kühlboxen am Vereinsheim.</summary>
    public static readonly Depot[] Depots =
    {
        // Düngersäcke: auf den Obstwiesen rundum und an der Festwiese.
        new(new Vector2(-138f, -28f), DepotKind.Fertilizer, 5), new(new Vector2(138f, -84f), DepotKind.Fertilizer, 4),
        new(new Vector2(-84f, 138f), DepotKind.Fertilizer, 4), new(new Vector2(138f, 42f), DepotKind.Fertilizer, 4),
        new(new Vector2(-70f, -138f), DepotKind.Fertilizer, 4), new(new Vector2(70f, -138f), DepotKind.Fertilizer, 4),
        new(new Vector2(56f, 22f), DepotKind.Fertilizer, 4), new(new Vector2(-138f, 96f), DepotKind.Fertilizer, 4),
        // Benzinfässer in den Ecken und am Schuppen hinter dem Vereinsheim.
        new(new Vector2(-140f, -140f), DepotKind.Barrels, 4), new(new Vector2(140f, -140f), DepotKind.Barrels, 4),
        new(new Vector2(-140f, 140f), DepotKind.Barrels, 4), new(new Vector2(140f, 140f), DepotKind.Barrels, 4),
        new(new Vector2(-56f, 54f), DepotKind.Barrels, 4), new(new Vector2(138f, -10f), DepotKind.Barrels, 4),
        // Kühlboxen am Vereinsheim, an der Festwiese und am Spielplatz.
        new(new Vector2(-18f, 52f), DepotKind.Coolers, 4), new(new Vector2(20f, 54f), DepotKind.Coolers, 3),
        new(new Vector2(50f, 104f), DepotKind.Coolers, 3),
    };

    /// <summary>Platz für einen Nachschub-Abwurf: Weg oder Rasen, nicht in Parzellen, im Teich oder an einem Bau.</summary>
    public static bool FreeForDrop(Vector2 p)
    {
        if (IsReserved(p) || AtPond(p)) return false;
        if (MathF.Abs(p.X) > Inner - 5f || MathF.Abs(p.Y) > Inner - 5f) return false;
        if (InParcel(p, 1.5f)) return false;
        foreach (var (pos, r) in Landmarks()) if (Vector2.Distance(p, pos) < r + 2f) return false;
        foreach (var d in Depots) if (Vector2.Distance(p, d.Pos) < 4f) return false;
        return true;
    }
}
