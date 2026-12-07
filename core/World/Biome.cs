namespace ZweiAmSteuer.Core.World;

/// <summary>Biome der Kampagne (GDD 10.2). Zahl = Reihenfolge; Netz und Musik nutzen sie als Byte.</summary>
public enum BiomeId : byte
{
    Beach = 1,
    Camping = 2,
}

public static class Biomes
{
    /// <summary>Biome, die heute spielbar sind (Greybox zählt), in Menü-Reihenfolge.</summary>
    public static readonly BiomeId[] Playable = { BiomeId.Beach, BiomeId.Camping };

    public static BiomeId Next(BiomeId b)
    {
        int i = System.Array.IndexOf(Playable, b);
        return Playable[(i + 1) % Playable.Length];
    }

    /// <summary>Aus Byte oder Kommandozeile; Unbekanntes wird Strand.</summary>
    public static BiomeId FromByte(byte b) => System.Array.IndexOf(Playable, (BiomeId)b) >= 0 ? (BiomeId)b : BiomeId.Beach;

    public static BiomeId Parse(string? s) => s?.Trim().ToLowerInvariant() switch
    {
        "camping" or "campingplatz" or "2" => BiomeId.Camping,
        _ => BiomeId.Beach,
    };

    /// <summary>Wasser (Meer, Badesee mit Ufer): Lieferziele kommen nicht dorthin.</summary>
    public static bool IsWater(BiomeId b, System.Numerics.Vector2 p) => b switch
    {
        BiomeId.Camping => CampingLayout.InLake(p),
        _ => BeachLayout.IsInWater(p),
    };

    /// <summary>Schlüssel des Biom-Namens in <c>texte.csv</c>.</summary>
    public static string NameKey(BiomeId b) => b == BiomeId.Camping ? "BIOME_CAMPING" : "BIOME_BEACH";
}
