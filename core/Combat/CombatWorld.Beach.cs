using System;
using System.Numerics;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>
/// Strandpromenade (Aufgabe 3.8, GDD 10.2): was die Props der Arena im Kampf auslösen.
/// Sonnenschirme fliegen als Speer, Sonnencreme-Fässer hinterlassen eine Rutschspur, Riesen-Sandburgen sind Trinkgeld-Truhen.
/// Die Arena (Godot) meldet nur, welches Prop wo und in welche Richtung zerbrochen ist.
/// </summary>
public sealed partial class CombatWorld
{
    public const float UmbrellaSpeed = 32f;
    public const float UmbrellaDamage = 45f;
    public const float SunscreenRadius = 3.2f;
    public const float SunscreenLife = 30f;
    public const int SandcastleTips = 5;
    /// <summary>Auf Sonnencreme fährt der Wagen schneller, im flachen Wasser langsamer.</summary>
    public const float SunscreenSpeedFactor = 1.25f;
    public const float WaterSpeedFactor = 0.8f;

    /// <summary>Gerammter Sonnenschirm: fliegt in Fahrtrichtung weiter und spießt eine Gruppe auf.</summary>
    public void ThrowUmbrella(Vector2 pos, Vector2 dir)
    {
        if (dir.LengthSquared() < 0.01f) return;
        dir = Vector2.Normalize(dir);
        Projectiles.Fire(new Projectile
        {
            Pos = pos + dir * 1.5f,
            Vel = dir * UmbrellaSpeed,
            Life = 0.8f,
            Damage = UmbrellaDamage,
            Radius = 1.3f,
            Kind = ProjectileKind.Umbrella,
        });
    }

    /// <summary>Sonnencreme-Fass geplatzt: drei Lachen in Stoßrichtung (die Spur zieht sich hinter dem Fass her).</summary>
    public void SpillSunscreen(Vector2 pos, Vector2 dir)
    {
        Vector2 step = dir.LengthSquared() > 0.01f ? Vector2.Normalize(dir) * (SunscreenRadius * 1.4f) : Vector2.Zero;
        for (int k = 0; k < 3; k++) Hazards.Spawn(pos + step * k, HazardKind.Sunscreen, SunscreenRadius, SunscreenLife);
    }

    /// <summary>Riesen-Sandburg zerlegt: ein Gold-Eiswürfel, vier grüne. Das Trinkgeld bucht die Runde.</summary>
    public int CrackSandcastle(Vector2 pos)
    {
        Drops.Spawn(pos, DropKind.XpGold);
        for (int k = 0; k < 4; k++)
        {
            float a = k * MathF.PI / 2f + 0.4f;
            Drops.Spawn(pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 2.2f, DropKind.XpGreen);
        }
        return SandcastleTips;
    }

    /// <summary>Tempo-Faktor für den Untergrund: Sonnencreme schneller, flaches Wasser langsamer.</summary>
    public float SurfaceSpeedFactor(Vector2 pos, bool inWater)
    {
        if (Hazards.Contains(pos, HazardKind.Sunscreen)) return SunscreenSpeedFactor;
        return inWater ? WaterSpeedFactor : 1f;
    }
}
