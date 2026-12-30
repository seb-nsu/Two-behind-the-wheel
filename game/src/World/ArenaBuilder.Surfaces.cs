using Godot;

namespace ZweiAmSteuer.World;

/// <summary>
/// Welche Bodenfarbe welches Pixelmuster bekommt (Grafikplan Schritt 2, 09.12.2026). Die Farben sind die Konstanten
/// der Biome; alles Unbekannte, was flach und groß ist, bekommt leichtes Rauschen (<see cref="SurfaceLook"/>).
/// </summary>
public partial class ArenaBuilder
{
    // Erst beim ersten Zugriff bauen: Die Farbkonstanten stehen in anderen Teilen der partial class, und deren
    // statische Felder sind beim Initialisieren eines Feldes hier noch nicht sicher gesetzt (dann wären sie schwarz).
    private static (Color Color, SurfacePattern Pattern)[]? s_surfaceTable;

    private static (Color Color, SurfacePattern Pattern)[] SurfaceTable => s_surfaceTable ??= new[]
    {
        // Strand
        (BeachSand, SurfacePattern.Sand), (SandLight, SurfacePattern.Sand), (SandDark, SurfacePattern.Sand),
        (SandShade, SurfacePattern.Sand), (SandBleached, SurfacePattern.Sand),
        (WetSand, SurfacePattern.WetSand), (DuneGrass, SurfacePattern.Grass),
        (Shallow, SurfacePattern.Water), (Deep, SurfacePattern.Water),
        (Plank, SurfacePattern.Planks), (PlankDark, SurfacePattern.Planks),
        // Campingplatz und Kleingarten
        (Grass, SurfacePattern.Grass), (GrassLight, SurfacePattern.Grass), (GrassDark, SurfacePattern.Grass), (Meadow, SurfacePattern.Grass),
        (ForestFloor, SurfacePattern.ForestFloor), (Gravel, SurfacePattern.Gravel), (GravelEdge, SurfacePattern.Gravel),
        (LakeSand, SurfacePattern.Sand), (LakeWater, SurfacePattern.Water), (PondWater, SurfacePattern.Water),
        (Paving, SurfacePattern.Paving), (PavingEdge, SurfacePattern.Paving), (Soil, SurfacePattern.ForestFloor), (SoilDark, SurfacePattern.ForestFloor),
        (PondBankC, SurfacePattern.Gravel),
        // Hafen
        (Concrete, SurfacePattern.Paving), (ConcreteDark, SurfacePattern.Paving), (Asphalt, SurfacePattern.Asphalt),
        (HarbourWater, SurfacePattern.Water), (PierWood, SurfacePattern.Planks), (PierWoodDark, SurfacePattern.Planks),
        // Vulkan-Freizeitpark
        (Basalt, SurfacePattern.Basalt), (Ash, SurfacePattern.Basalt), (VolcanoBrown, SurfacePattern.Basalt),
        (ParkPath, SurfacePattern.Gravel), (ParkPathEdge, SurfacePattern.Gravel),
        (LavaOrange, SurfacePattern.Lava), (LavaCrust, SurfacePattern.Basalt),
    };

    /// <summary>Muster zu einer Bodenfarbe oder <c>null</c> (dann Rauschen).</summary>
    internal static SurfacePattern? SurfaceFor(Color c)
    {
        foreach (var (color, pattern) in SurfaceTable)
            if (SurfaceLook.Same(c, color)) return pattern;
        return null;
    }
}
