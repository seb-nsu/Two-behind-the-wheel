using System.Collections.Generic;
using System.Numerics;

namespace ZweiAmSteuer.Core.World;

/// <summary>
/// Greif-Poller (Gutachten 18.12.2026, Punkt 21): je Biom drei auffällige, gelb-schwarze Poller an Kurven und
/// Einmündungen, an denen der Schütze den Greifhaken einhängt und der Wagen um die Ecke schwingt. Anker gab es schon
/// (Laternen, Bäume, Hafenpoller), aber verstreut; diese hier stehen gezielt dort, wo man abbiegt und wo die Horde
/// nachrückt. Jeder steht knapp neben dem Weg (Innen- oder Außenecke), nie auf der Fahrbahn, im Wasser oder in der Lava.
/// Um einen Poller bleibt <see cref="ClearRadius"/> frei, die Arena lässt dort keine anderen Props entstehen.
/// Die Minikarte zeigt sie als gelbe Punkte.
/// </summary>
public static class HookPosts
{
    /// <summary>Freier Platz um einen Poller (m), damit der Wagen ungehindert um ihn herum schwingt.</summary>
    public const float ClearRadius = 2.6f;

    // Strand: Kreuzungen der freien Fahrbahnen (x = −70, 20, 76) mit Bohlenwegen (z = ±75) und Querfahrbahn (z = 10).
    private static readonly Vector2[] Beach = { new(-62.5f, -82.5f), new(68.5f, 2.5f), new(27.5f, 67.5f) };

    // Campingplatz: Kreuzungen der Gassen (x = −50/50, z = −50/50) und Uferweg mit Gasse z = −50.
    private static readonly Vector2[] Camping = { new(-43.5f, -43.5f), new(56.5f, 56.5f), new(89.5f, -43.5f) };

    // Kleingarten: Außenecken des Ringwegs auf der Obstwiese (innen stehen Hecken bis an den Weg).
    private static readonly Vector2[] Garden = { new(-124.5f, -124.5f), new(124.5f, 124.5f), new(-124.5f, 124.5f) };

    // Hafen: Kaistraße an der Querstraße im Norden, Fischmarkt-Ecke, Terminal-Einfahrt.
    private static readonly Vector2[] Harbour = { new(28.5f, -132.5f), new(-52.5f, 52.5f), new(-102.5f, -37.5f) };

    // Vulkan-Freizeitpark: Außenecken des Rings im Südwesten, Südosten und Nordwesten.
    private static readonly Vector2[] Volcano = { new(-125.5f, 125.5f), new(125.5f, 125.5f), new(-125.5f, -125.5f) };

    /// <summary>Greif-Poller des Bioms.</summary>
    public static IReadOnlyList<Vector2> For(BiomeId b) => b switch
    {
        BiomeId.Camping => Camping,
        BiomeId.Garden => Garden,
        BiomeId.Harbour => Harbour,
        BiomeId.Volcano => Volcano,
        _ => Beach,
    };

    /// <summary>Steht <paramref name="p"/> im freien Kreis um einen Greif-Poller?</summary>
    public static bool InClearing(BiomeId b, Vector2 p)
    {
        foreach (var q in For(b))
            if (Vector2.DistanceSquared(p, q) < ClearRadius * ClearRadius) return true;
        return false;
    }
}
