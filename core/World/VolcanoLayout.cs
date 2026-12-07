using System;
using System.Collections.Generic;
using System.Numerics;

namespace ZweiAmSteuer.Core.World;

/// <summary>
/// Vulkan-Freizeitpark (Biom 5, Finale, GDD 10.2), gebaut am 07.12.2026 nach dem Vorbild der anderen Biome. Was das
/// Biom beim Fahren ausmacht: Lava-Bäche zerschneiden den Park. Wer hineinfährt, verliert HP und die Stoßstange fängt
/// Feuer. Über die Bäche führen Steinbrücken (ebenerdig) und Achterbahn-Dämme mit Booster-Pads (Abkürzungen).
/// <list type="bullet">
/// <item>Nordost: der Vulkan (unbefahrbar), aus ihm fließen die Bäche; drumherum Vulkanasche (bremst leicht).</item>
/// <item>Nordwest: Achterbahn-Land mit Achterbahn-Gerüst (Anker) und Warteschlangen-Gittern.</item>
/// <item>Südwest: Kirmes mit Karussell, Riesenrad, Autoscooter und dem Lavasee.</item>
/// <item>Südost: Dino-Land mit Dino-Figuren und der Maskottchen-Bühne.</item>
/// </list>
/// Hauptwege kreuzen am Eingang (Start), eine Promenade läuft im Ring um den Park; im Nordosten unterbricht sie der Vulkan.
/// Start und Testparcours (−Z) bleiben frei wie in den anderen Biomen; dort fließt die Lava durch einen Tunnel.
/// </summary>
public static class VolcanoLayout
{
    public const float Inner = 157f;
    public const float MainWidth = 14f;
    public const float RingWidth = 10f;
    public const float Ring = 118f;
    public const float LavaHalfWidth = 3.5f;
    /// <summary>Höhe der Achterbahn-Dämme über dem Boden (m).</summary>
    public const float RailHeight = 2.5f;
    /// <summary>Halbe Länge des flachen Damms (über der Lava) und Länge einer Rampe.</summary>
    public const float RailDeckHalf = 7f;
    public const float RailRampLength = 10f;
    public const float RailHalfWidth = 4f;
    /// <summary>Vulkanasche am Fuß des Vulkans: so schnell fährt der Wagen dort.</summary>
    public const float AshSpeedFactor = 0.85f;

    public static readonly Vector2 Volcano = new(110f, -110f);
    public const float VolcanoRadius = 34f;
    public const float AshRadius = 58f;

    public static readonly Vector2 LavaLake = new(-80f, 82f);
    public const float LavaLakeRadius = 20f;

    /// <summary>Wege (asphaltiert): Hauptwege und Promenade.</summary>
    public static IReadOnlyList<CampingLayout.Lane> Paths { get; } = new CampingLayout.Lane[]
    {
        new(true, 0f, MainWidth / 2f, -Inner, Inner),
        new(false, 0f, MainWidth / 2f, -Inner, Inner),
        new(false, -Ring, RingWidth / 2f, -Ring - 5f, 72f),
        new(true, Ring, RingWidth / 2f, -72f, Ring + 5f),
        new(false, Ring, RingWidth / 2f, -Ring - 5f, Ring + 5f),
        new(true, -Ring, RingWidth / 2f, -Ring - 5f, Ring + 5f),
    };

    /// <summary>
    /// Lava-Bäche. Ein Bach vom Vulkan nach Süden (Lücke = Steinbrücke am Hauptweg), einer nach Westen (unter dem
    /// Start-Korridor im Tunnel), ein Abzweig nach Süden in den Lavasee.
    /// </summary>
    public static IReadOnlyList<CampingLayout.Lane> Lava { get; } = new CampingLayout.Lane[]
    {
        new(true, 78f, LavaHalfWidth, -100f, -9f),
        new(true, 78f, LavaHalfWidth, 9f, Inner),
        new(false, -78f, LavaHalfWidth, -Inner, -36f),
        new(false, -78f, LavaHalfWidth, 36f, 100f),
        new(true, -80f, LavaHalfWidth, -78f, LavaLake.Y - LavaLakeRadius + 2f),
    };

    /// <summary>Achterbahn-Damm über einen Bach: Mitte, Fahrtrichtung längs X oder Z.</summary>
    public readonly record struct Rail(Vector2 Center, bool AlongX)
    {
        public static float HalfLength => RailDeckHalf + RailRampLength;
        public Vector2 Direction => AlongX ? Vector2.UnitX : Vector2.UnitY;

        /// <summary>Auf dem Damm samt Rampen (Grundriss).</summary>
        public bool Contains(Vector2 p, float margin = 0f)
        {
            var d = p - Center;
            float along = AlongX ? d.X : d.Y, across = AlongX ? d.Y : d.X;
            return MathF.Abs(along) <= HalfLength + margin && MathF.Abs(across) <= RailHalfWidth + margin;
        }

        /// <summary>Höhe der Fahrbahn an <paramref name="p"/> (0 neben dem Damm).</summary>
        public float HeightAt(Vector2 p)
        {
            if (!Contains(p)) return 0f;
            var d = p - Center;
            float along = MathF.Abs(AlongX ? d.X : d.Y);
            return along <= RailDeckHalf ? RailHeight : RailHeight * (1f - (along - RailDeckHalf) / RailRampLength);
        }

        /// <summary>Booster-Pads am Fuß beider Rampen, Blick zum Damm.</summary>
        public (Vector2 Pos, Vector2 Facing) Pad(int side) =>
            (Center - side * Direction * (HalfLength + 2.5f), side * Direction);
    }

    public static IReadOnlyList<Rail> Rails { get; } = new Rail[]
    {
        new(new Vector2(78f, Ring), true),      // Promenade Süd über Bach Ost
        new(new Vector2(-Ring, -78f), false),   // Promenade West über Bach Nord
        new(new Vector2(-80f, 0f), true),       // Hauptweg Ost-West über den Seezufluss
        new(new Vector2(78f, -45f), true),
        new(new Vector2(78f, 60f), true),
        new(new Vector2(-50f, -78f), false),
        new(new Vector2(55f, -78f), false),
        new(new Vector2(-80f, -40f), true),
    };

    public static bool OnPath(Vector2 p, float margin = 0f)
    {
        foreach (var l in Paths) if (l.Contains(p, margin)) return true;
        return false;
    }

    public static bool OnRail(Vector2 p, float margin = 0f)
    {
        foreach (var r in Rails) if (r.Contains(p, margin)) return true;
        return false;
    }

    public static bool InVolcano(Vector2 p, float margin = 0f) => Vector2.Distance(p, Volcano) < VolcanoRadius + margin;

    /// <summary>Lava (Bach oder See), nicht auf einem Achterbahn-Damm.</summary>
    public static bool InLava(Vector2 p) => LavaRaw(p, 0f) && !OnRail(p);

    /// <summary>Lava oder höchstens <paramref name="margin"/> Meter davon (für Bauten, Lager, Abwürfe).</summary>
    public static bool NearLava(Vector2 p, float margin) => LavaRaw(p, margin);

    private static bool LavaRaw(Vector2 p, float margin)
    {
        if (Vector2.Distance(p, LavaLake) < LavaLakeRadius + margin) return true;
        foreach (var l in Lava) if (l.Contains(p, margin)) return true;
        return false;
    }

    /// <summary>Tempo am Boden: Vulkanasche bremst leicht, Wege und Dämme nicht.</summary>
    public static float GroundSpeed(Vector2 p) =>
        Vector2.Distance(p, Volcano) < AshRadius && !OnPath(p) && !OnRail(p) ? AshSpeedFactor : 1f;

    public static bool IsReserved(Vector2 p) => BeachLayout.IsReserved(p);

    // ---------- Bauten ----------

    public static readonly Vector2 Entrance = new(0f, 28f);
    public static readonly Vector2 Carousel = new(-40f, 40f);
    public static readonly Vector2 FerrisWheel = new(-42f, 120f + 18f);
    public static readonly Vector2 Bumpers = new(-125f + 15f, 30f);
    public static readonly Vector2 MascotStage = new(40f, 40f);
    /// <summary>Achterbahn-Gerüst (Deko-Achterbahn, Stützen sind Anker) im Nordwesten.</summary>
    public static readonly Vector2 Coaster = new(-100f, -120f + 4f);
    public static readonly Vector2[] Dinos = { new(40f, 85f), new(100f, 95f), new(45f, 140f), new(100f, 140f), new(128f, 40f) };
    /// <summary>Riesen-Maskottchen-Piñatas (GDD 10.2): je eine garantierte Chaotische Sonderkarte.</summary>
    public static readonly Vector2[] Pinatas = { new(40f, 52f), new(-52f, -40f), new(-100f, 40f), new(100f, 20f), new(20f, 135f), new(-135f, -140f) };

    public static IEnumerable<(Vector2 Pos, float Radius)> Landmarks()
    {
        yield return (Entrance, 6f);
        yield return (Carousel, 9f);
        yield return (FerrisWheel, 12f);
        yield return (Bumpers, 12f);
        yield return (MascotStage, 9f);
        yield return (Coaster, 20f);
        foreach (var d in Dinos) yield return (d, 5f);
        foreach (var p in Pinatas) yield return (p, 3f);
    }

    // ---------- Lager ----------

    /// <summary>Lagerplätze: Magma-Fässer an Vulkan und Bächen, Benzinfässer, Kühlboxen an Buden.</summary>
    public static readonly Depot[] Depots =
    {
        new(new Vector2(70f, -125f), DepotKind.Magma, 4), new(new Vector2(130f, -60f), DepotKind.Magma, 4),
        new(new Vector2(92f, 20f), DepotKind.Magma, 3), new(new Vector2(-62f, -95f), DepotKind.Magma, 3),
        new(new Vector2(-100f, 0f + 18f), DepotKind.Magma, 3), new(new Vector2(62f, 130f), DepotKind.Magma, 3),
        new(new Vector2(-140f, -100f), DepotKind.Barrels, 4), new(new Vector2(140f, 140f), DepotKind.Barrels, 4),
        new(new Vector2(-140f, 140f), DepotKind.Barrels, 4), new(new Vector2(-40f, -140f), DepotKind.Barrels, 4),
        new(new Vector2(-20f, 60f), DepotKind.Coolers, 4), new(new Vector2(20f, -140f), DepotKind.Coolers, 3),
        new(new Vector2(60f, 100f), DepotKind.Coolers, 3), new(new Vector2(-60f, 140f), DepotKind.Coolers, 3),
    };

    /// <summary>Platz für einen Nachschub-Abwurf: nicht in Lava, Vulkan, auf Dämmen oder an Bauten.</summary>
    public static bool FreeForDrop(Vector2 p)
    {
        if (IsReserved(p) || NearLava(p, 3f) || InVolcano(p, 4f) || OnRail(p, 3f)) return false;
        if (MathF.Abs(p.X) > Inner - 5f || MathF.Abs(p.Y) > Inner - 5f) return false;
        foreach (var (pos, r) in Landmarks()) if (Vector2.Distance(p, pos) < r + 2f) return false;
        foreach (var d in Depots) if (Vector2.Distance(p, d.Pos) < 4f) return false;
        return true;
    }

    /// <summary>Freie Fläche für Deko (Buden, Bäume, Gitter): nicht auf Wegen, Lava, Dämmen, Bauten.</summary>
    public static bool FreeForDecor(Vector2 p, float margin)
    {
        if (IsReserved(p) || OnPath(p, margin) || NearLava(p, margin + 1f) || InVolcano(p, margin) || OnRail(p, margin + 3f)) return false;
        if (MathF.Abs(p.X) > Inner - 3f || MathF.Abs(p.Y) > Inner - 3f) return false;
        foreach (var (pos, r) in Landmarks()) if (Vector2.Distance(p, pos) < r + margin) return false;
        foreach (var d in Depots) if (Vector2.Distance(p, d.Pos) < 4f + margin) return false;
        foreach (var r in Rails)
            for (int s = -1; s <= 1; s += 2)
                if (Vector2.Distance(p, r.Pad(s).Pos) < 4f + margin) return false;
        return true;
    }
}
