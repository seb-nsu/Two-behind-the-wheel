using System.Numerics;

namespace ZweiAmSteuer.Core.World;

/// <summary>
/// Zonen der Strandpromenade (Aufgabe 3.8, GDD 10.2) auf der 350-m-Arena. Ost (+X) liegt das Meer mit flachem Wasser,
/// West (−X) die Promenade mit Buden und Laternen, dazwischen Strand mit Schirmreihen.
/// Der Start und der Testparcours in Richtung −Z bleiben frei.
/// </summary>
public static class BeachLayout
{
    /// <summary>Ab hier (X) beginnt flaches Wasser bis zur Katapult-Kante.</summary>
    public const float WaterStartX = 125f;
    /// <summary>Promenaden-Streifen: Mitte und halbe Breite (X).</summary>
    public const float PromenadeX = -125f;
    public const float PromenadeHalfWidth = 9f;

    public static bool IsInWater(Vector2 pos) => pos.X >= WaterStartX;

    public static bool OnPromenade(Vector2 pos) => System.MathF.Abs(pos.X - PromenadeX) <= PromenadeHalfWidth;

    /// <summary>Start und Testparcours (−Z) bleiben frei.</summary>
    public static bool IsReserved(Vector2 pos)
    {
        bool startArea = pos.Length() < 25f;
        bool testCorridor = System.MathF.Abs(pos.X) < 30f && pos.Y > -120f && pos.Y < 25f;
        return startArea || testCorridor;
    }
}
