using System;
using System.Collections.Generic;
using System.Numerics;

namespace ZweiAmSteuer.Core.World;

/// <summary>
/// Campingplatz (Biom 2, GDD 10.2, Paket C-38) als Greybox-Raster auf der 350-m-Arena: Kies-Gassen im festen Abstand,
/// dazwischen Parzellen mit Wohnwagen, Zelten und Hecken. „Enge Gassen, viel Rammgelegenheit“: Die Gassen sind
/// schmal (8 m), die Parzellen voll; wer abkürzt, muss durch Hecken und Zelte. Eine breite Hauptstraße in Nord-Süd-
/// und eine in Ost-West-Richtung kreuzen sich am Start, damit Hof-Ausfahrt und Testparcours frei bleiben.
/// </summary>
public static class CampingLayout
{
    /// <summary>Abstand der Gassen-Mitten (m).</summary>
    public const float LaneSpacing = 32f;
    /// <summary>Breite einer Gasse (m).</summary>
    public const float LaneWidth = 8f;
    /// <summary>Breite der beiden Hauptstraßen durch den Start (m).</summary>
    public const float MainRoadWidth = 16f;
    /// <summary>Tempo auf dem Rasen neben den Gassen: lockt auf die Gassen, ohne Abkürzungen zu verbieten.</summary>
    public const float GrassSpeedFactor = 0.9f;
    /// <summary>Halbe Kantenlänge des bebauten Bereichs (Katapult-Kanten bleiben frei).</summary>
    public const float Inner = 157f;

    /// <summary>Mitten der Gassen auf einer Achse, symmetrisch um 0.</summary>
    public static IReadOnlyList<float> LaneCenters { get; } = BuildLanes();

    private static float[] BuildLanes()
    {
        var list = new List<float>();
        for (float c = 0f; c <= Inner; c += LaneSpacing)
        {
            list.Add(c);
            if (c > 0f) list.Add(-c);
        }
        list.Sort();
        return list.ToArray();
    }

    /// <summary>Auf einer Gasse oder Hauptstraße (frei befahrbar)?</summary>
    public static bool OnLane(Vector2 p) => OnLaneAxis(p.X) || OnLaneAxis(p.Y);

    private static bool OnLaneAxis(float v)
    {
        if (MathF.Abs(v) <= MainRoadWidth / 2f) return true;
        float k = MathF.Round(v / LaneSpacing) * LaneSpacing;
        return MathF.Abs(v - k) <= LaneWidth / 2f;
    }

    /// <summary>Start und Testparcours (−Z) bleiben frei, wie am Strand.</summary>
    public static bool IsReserved(Vector2 p) => BeachLayout.IsReserved(p);

    /// <summary>Mittelpunkte aller Parzellen-Blöcke (zwischen zwei Gassen), ohne die am Start.</summary>
    public static IEnumerable<Vector2> PlotCenters()
    {
        var lanes = LaneCenters;
        for (int i = 0; i + 1 < lanes.Count; i++)
        for (int j = 0; j + 1 < lanes.Count; j++)
        {
            var c = new Vector2((lanes[i] + lanes[i + 1]) / 2f, (lanes[j] + lanes[j + 1]) / 2f);
            if (!IsReserved(c)) yield return c;
        }
    }

    /// <summary>Nutzbare halbe Kantenlänge eines Parzellen-Blocks (zwischen den Gassen-Rändern).</summary>
    public static float PlotHalf => (LaneSpacing - LaneWidth) / 2f;
}
