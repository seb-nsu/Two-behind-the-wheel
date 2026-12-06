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
    /// <summary>Volleyballfeld und Strandbar.</summary>
    public static readonly Vector2 VolleyballCourt = new(-10f, 100f);
    public static readonly Vector2 BeachBar = new(55f, 105f);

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
        if (Vector2.Distance(pos, LifeguardStation) < 12f || Vector2.Distance(pos, VolleyballCourt) < 14f || Vector2.Distance(pos, BeachBar) < 12f) return false;
        foreach (float z in LifeguardTowerZ)
            if (Vector2.Distance(pos, new Vector2(LifeguardTowerX, z)) < 6f) return false;
        return true;
    }
}
