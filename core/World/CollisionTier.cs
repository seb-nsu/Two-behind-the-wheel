using System;
using System.Numerics;

namespace ZweiAmSteuer.Core.World;

/// <summary>3-Stufen-Kollision (GDD 5.4).</summary>
public enum CollisionTier
{
    /// <summary>Zäune, Schirme, Mülleimer: zersplittern ohne Tempoverlust.</summary>
    Light,
    /// <summary>Buden, Hecken: im Drift oder Turbo ohne Widerstand durchbrechen, sonst blockieren.</summary>
    Medium,
    /// <summary>Poller, Felsen: sauberes Abgleiten, Greifhaken-Anker.</summary>
    Heavy,
}

public enum ImpactOutcome
{
    Break,
    Block,
    Slide,
}

public static class ImpactRules
{
    public static ImpactOutcome Resolve(CollisionTier tier, bool drifting, bool turbo, bool jumping = false) => tier switch
    {
        CollisionTier.Light => ImpactOutcome.Break,
        CollisionTier.Medium => drifting || turbo || jumping ? ImpactOutcome.Break : ImpactOutcome.Block,
        CollisionTier.Heavy => ImpactOutcome.Slide,
        _ => throw new ArgumentOutOfRangeException(nameof(tier)),
    };

    /// <summary>Darf das Fahrzeug Objekte dieser Stufe gerade durchfahren?</summary>
    public static bool PassesThrough(CollisionTier tier, bool drifting, bool turbo, bool jumping = false) =>
        Resolve(tier, drifting, turbo, jumping) == ImpactOutcome.Break;

    /// <summary>
    /// Katapult-Rampe an der Arenagrenze (GDD 5.4): Abwurf Richtung Zentrum.
    /// Gibt die horizontale Geschwindigkeit (X, Z) zurück; die Höhe setzt das Spiel.
    /// </summary>
    public static Vector2 CatapultVelocity(Vector2 positionXZ, Vector2 arenaCenterXZ, float speed)
    {
        Vector2 dir = arenaCenterXZ - positionXZ;
        if (dir.LengthSquared() < 1e-6f) return Vector2.Zero;
        return Vector2.Normalize(dir) * speed;
    }
}
