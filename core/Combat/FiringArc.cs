using System;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>
/// Schussfeld des Schützen relativ zur Fahrzeugnase (GDD 9, entschieden 03.12.2026: Fahrzeug-Eigenschaft).
/// Winkel in Radiant, 0 = vorn, positiv = links (wie die Gier im Fahrmodell).
/// </summary>
public readonly record struct FiringArc(float Center, float HalfWidth, float BonusCenter, float BonusHalfWidth, float BonusMultiplier)
{
    /// <summary>Eiswagen: rundum, aus der Ausgabe-Klappe rechts +30 % Schaden.</summary>
    public static FiringArc IceCreamTruck => new(0f, MathF.PI, -MathF.PI / 2f, MathF.PI / 3.6f, 1.3f);

    /// <summary>Müllwagen: nur nach vorn aus dem Beifahrerfenster (GDD 9), ±60°, ohne Bonus-Zone.</summary>
    public static FiringArc GarbageTruck => FrontOnly;

    /// <summary>Traktor: rundum vom Sitz aus, ohne Bonus-Zone (kurze Reichweite regelt <see cref="Vehicle.Vehicles.ShotRange"/>).</summary>
    public static FiringArc LawnTractor => new(0f, MathF.PI, 0f, 0f, 1f);

    /// <summary>Limousine: nur nach hinten aus dem Schiebedach (GDD 9), ±75°, damit die Kurvenfahrt nicht jedes Ziel verliert.</summary>
    public static FiringArc WeddingLimo => new(MathF.PI, MathF.PI * 5f / 12f, 0f, 0f, 1f);

    /// <summary>Pizza-Roller: der Schütze sitzt im Beiwagen rechts und wirft nur zur Seite (GDD 9), ±85°
    /// (±70° war im Bot-Abgleich 08.12. zu eng, ±80° bis zum Ausgleich 10.12.2026). Nach vorn und links bleibt zu.</summary>
    public static FiringArc PizzaScooter => new(-MathF.PI / 2f, MathF.PI * 17f / 36f, 0f, 0f, 1f);

    /// <summary>Feuerwehr: Wasserwerfer auf dem Dach hinter der Kabine, nach hinten versperrt die Leiter (±120° um vorn).</summary>
    public static FiringArc FireEngine => new(0f, MathF.PI * 2f / 3f, 0f, 0f, 1f);
    /// <summary>
    /// Fahrschulwagen: Der Fahrlehrer sitzt rechts und wirft aus dem Beifahrerfenster nach vorn und rechts, links hinten
    /// verdeckt ihn der Fahrschüler (Mitte vorn-rechts, ±120°).
    /// </summary>
    public static FiringArc DrivingSchool => new(-MathF.PI / 4f, MathF.PI * 2f / 3f, 0f, 0f, 1f);

    public static FiringArc FrontOnly => new(0f, MathF.PI / 3f, 0f, 0f, 1f);
    public static FiringArc RearOnly => new(MathF.PI, MathF.PI / 3f, 0f, 0f, 1f);

    public bool Allows(float relativeAngle) => MathF.Abs(Wrap(relativeAngle - Center)) <= HalfWidth + 1e-4f;

    public float DamageMultiplier(float relativeAngle) =>
        BonusHalfWidth > 0f && MathF.Abs(Wrap(relativeAngle - BonusCenter)) <= BonusHalfWidth ? BonusMultiplier : 1f;

    public static float Wrap(float a)
    {
        while (a > MathF.PI) a -= 2f * MathF.PI;
        while (a < -MathF.PI) a += 2f * MathF.PI;
        return a;
    }
}
