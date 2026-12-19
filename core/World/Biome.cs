namespace ZweiAmSteuer.Core.World;

/// <summary>Biome der Kampagne (GDD 10.2). Zahl = Reihenfolge; Netz und Musik nutzen sie als Byte.</summary>
public enum BiomeId : byte
{
    Beach = 1,
    Camping = 2,
    Garden = 3,
    Harbour = 4,
    Volcano = 5,
}

public static class Biomes
{
    /// <summary>Biome, die heute spielbar sind (Greybox zählt), in Menü-Reihenfolge.</summary>
    public static readonly BiomeId[] Playable = { BiomeId.Beach, BiomeId.Camping, BiomeId.Garden, BiomeId.Harbour, BiomeId.Volcano };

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
        "garten" or "kleingarten" or "kleingartenkolonie" or "garden" or "3" => BiomeId.Garden,
        "hafen" or "seebruecke" or "seebrücke" or "harbour" or "harbor" or "4" => BiomeId.Harbour,
        "vulkan" or "freizeitpark" or "vulkan-freizeitpark" or "volcano" or "5" => BiomeId.Volcano,
        _ => BiomeId.Beach,
    };

    /// <summary>Wasser (Meer, Badesee mit Ufer), im Vulkan-Freizeitpark Lava, Vulkan und Dämme: Lieferziele kommen nicht dorthin.</summary>
    public static bool IsWater(BiomeId b, System.Numerics.Vector2 p) => b switch
    {
        BiomeId.Camping => CampingLayout.InLake(p),
        BiomeId.Garden => GardenLayout.InPond(p),
        BiomeId.Harbour => HarbourLayout.InDeepWater(p),
        BiomeId.Volcano => VolcanoLayout.NearLava(p, 1f) || VolcanoLayout.InVolcano(p) || VolcanoLayout.OnRail(p),
        _ => BeachLayout.IsInWater(p),
    };

    /// <summary>Schlüssel des Biom-Namens in <c>texte.csv</c>.</summary>
    public static string NameKey(BiomeId b) => b switch
    {
        BiomeId.Camping => "BIOME_CAMPING",
        BiomeId.Garden => "BIOME_GARDEN",
        BiomeId.Harbour => "BIOME_HARBOUR",
        BiomeId.Volcano => "BIOME_VOLCANO",
        _ => "BIOME_BEACH",
    };

    /// <summary>Freie Stelle für einen Nachschub-Abwurf im Biom.</summary>
    public static bool FreeForDrop(BiomeId b, System.Numerics.Vector2 p) => !HookPosts.InClearing(b, p) && b switch
    {
        BiomeId.Camping => CampingLayout.FreeForDrop(p),
        BiomeId.Garden => GardenLayout.FreeForDrop(p),
        BiomeId.Harbour => HarbourLayout.FreeForDrop(p),
        BiomeId.Volcano => VolcanoLayout.FreeForDrop(p),
        _ => BeachLayout.FreeForDrop(p),
    };

    /// <summary>Wo die Runde nach dem Hof beginnt (Blick nach −Z). Strand an der Wasserkante, sonst die Mitte.</summary>
    public static System.Numerics.Vector2 ArenaStart(BiomeId b) => b == BiomeId.Beach ? BeachLayout.ArenaStart : System.Numerics.Vector2.Zero;

    /// <summary>Lagerplätze des Bioms.</summary>
    public static Depot[] Depots(BiomeId b) => b switch
    {
        BiomeId.Camping => CampingLayout.Depots,
        BiomeId.Garden => GardenLayout.Depots,
        BiomeId.Harbour => HarbourLayout.Depots,
        BiomeId.Volcano => VolcanoLayout.Depots,
        _ => BeachLayout.Depots,
    };
}
