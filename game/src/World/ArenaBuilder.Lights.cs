using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.World;

/// <summary>Stelle, die nachts leuchtet. Mit <paramref name="Owner"/> geht das Licht aus, wenn das Prop zerbricht.</summary>
public readonly record struct LightSpot(Vector3 Pos, Color Color, float Range, BreakableProp? Owner)
{
    public bool IsLit => Owner == null || (GodotObject.IsInstanceValid(Owner) && !Owner.IsBroken);
}

/// <summary>
/// Lichtinseln der Nachtschicht (Grafikrunde 30.12.2026): Laternen, Lava, Lagerfeuer, Lampions und Buden merken sich beim
/// Bauen ihre Stelle. Am Tag kostet das nichts; nachts beleuchtet <see cref="NightShade"/> die nächsten davon.
/// </summary>
public partial class ArenaBuilder
{
    private static readonly Color WarmLight = new(1f, 0.78f, 0.45f), LavaLight = new(1f, 0.38f, 0.1f),
        FireLight = new(1f, 0.55f, 0.2f), CoolLight = new(0.6f, 0.85f, 1f), PartyLight = new(1f, 0.5f, 0.75f);

    /// <summary>Alle Leuchtstellen der gebauten Arena.</summary>
    public static List<LightSpot> LightSpots { get; } = new();

    private static void Glow(Vector3 pos, Color color, float range, BreakableProp? owner = null) => LightSpots.Add(new LightSpot(pos, color, range, owner));

    private static void Glow(System.Numerics.Vector2 pos, float height, Color color, float range) => Glow(new Vector3(pos.X, height, pos.Y), color, range);

    /// <summary>Feste Bauten und Flächen, deren Lage im Layout steht. Laternen, Buden und Feuer melden sich beim Aufstellen selbst.</summary>
    private void AddLayoutLights()
    {
        switch (Biome)
        {
            case BiomeId.Volcano:
                foreach (var l in VolcanoLayout.Lava)
                    for (float t = l.From + 6f; t < l.To; t += 18f)
                        Glow(l.AlongZ ? new Vector3(l.Center, 1.5f, t) : new Vector3(t, 1.5f, l.Center), LavaLight, 11f);
                Glow(VolcanoLayout.LavaLake, 2f, LavaLight, 22f);
                Glow(VolcanoLayout.Carousel, 5f, PartyLight, 14f);
                Glow(VolcanoLayout.FerrisWheel, 5f, CoolLight, 16f);
                Glow(VolcanoLayout.Entrance, 5f, WarmLight, 12f);
                break;
            case BiomeId.Garden:
                Glow(GardenLayout.Clubhouse, 5f, WarmLight, 14f);
                Glow(GardenLayout.FestTent, 5f, WarmLight, 14f);
                Glow(GardenLayout.PondCenter, 2f, CoolLight, 14f);
                Glow(new Vector3(0f, 4.4f, 30f), WarmLight, 11f);
                break;
            case BiomeId.Harbour:
                Glow(HarbourLayout.FishMarket, 4f, WarmLight, 14f);
                Glow(HarbourLayout.HarbourOffice, 4f, WarmLight, 13f);
                Glow(HarbourLayout.Lighthouse, 9f, WarmLight, 20f);
                foreach (var c in HarbourLayout.Cranes) Glow(c, 6f, CoolLight, 14f);
                foreach (var h in HarbourLayout.Warehouses) Glow(h + new System.Numerics.Vector2(HarbourLayout.WarehouseHalf.X + 2f, 0f), 4f, WarmLight, 12f);
                break;
            case BiomeId.Camping:
                Glow(CampingLayout.Reception, 4f, WarmLight, 12f);
                Glow(CampingLayout.Shop, 4f, WarmLight, 12f);
                foreach (var w in CampingLayout.WashHouses) Glow(w, 4f, CoolLight, 12f);
                break;
            default:
                Glow(BeachLayout.BeachBar, 4f, WarmLight, 14f);
                Glow(BeachLayout.LifeguardStation, 4f, CoolLight, 12f);
                Glow(BeachLayout.StartKiosk, 3.5f, WarmLight, 10f);
                foreach (var k in BeachLayout.Kiosks) Glow(k, 3.5f, WarmLight, 11f);
                break;
        }
    }
}
