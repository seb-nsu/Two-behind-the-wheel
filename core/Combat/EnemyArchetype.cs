using System;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>Gegnertyp (GDD 10.1, 15.3). Neue Typen hier anhängen und in <see cref="EnemyArchetypes"/> beschreiben.</summary>
public enum EnemyArchetype : byte
{
    /// <summary>Gartenzwerg, die Masse.</summary>
    Gnome,
    /// <summary>Zäher Zwerg, droppt besser.</summary>
    Elite,
    /// <summary>Ordnungsamt-Inspektor nach verpasstem Lieferstopp (GDD 5.3).</summary>
    Inspector,
    /// <summary>Riesen-Strandkorb-Krabbe (GDD 10.3).</summary>
    CrabBoss,
}

/// <summary>Wie sich ein Typ bewegt. Eine schlichte Zustandsmaschine pro Verhalten statt eines Baums je Gegner.</summary>
public enum EnemyMovement : byte
{
    /// <summary>Geradewegs auf das Fahrzeug zu.</summary>
    Chase,
    /// <summary>Dreht sich langsam zum Ziel und läuft nur nach vorn (Boss, Rücken verwundbar).</summary>
    SlowTurn,
}

/// <summary>Was ein Typ nicht mitmacht.</summary>
[Flags]
public enum EnemyImmunity : byte
{
    None = 0,
    /// <summary>Wird nicht weggestoßen (Rammen, Treffer, Explosion).</summary>
    Knockback = 1,
    /// <summary>Hirnfrost friert nicht ein.</summary>
    Freeze = 2,
    /// <summary>Lautsprecher betäubt nicht.</summary>
    Stun = 4,
    /// <summary>Sonnencreme bremst nicht.</summary>
    Slow = 8,
    /// <summary>Heilige Handgranate verwandelt nicht in XP.</summary>
    Convert = 16,
    /// <summary>Zersplittert nicht mit einem Schlag, wenn eingefroren gerammt.</summary>
    Shatter = 32,
}

/// <summary>Werte eines Gegnertyps (Review-Paket C-07: Archetypen als Daten statt Schalter im Struct).</summary>
public sealed record EnemyArchetypeDef(
    EnemyArchetype Type,
    string NameKey,
    float Hp,
    float Radius,
    float Speed,
    float ContactDamage,
    /// <summary>Zählt als „zäh“: besserer Drop, Greifhaken-Sonderwurf, Fahrer-Bot weicht aus.</summary>
    bool Tough,
    EnemyMovement Movement,
    EnemyImmunity Immune);

/// <summary>Tabelle aller Gegnertypen. Index = <see cref="EnemyArchetype"/>.</summary>
public static class EnemyArchetypes
{
    public static readonly EnemyArchetypeDef[] All =
    {
        new(EnemyArchetype.Gnome, "ENEMY_GNOME", Hp: 20f, Radius: 0.45f, Speed: 3.6f, ContactDamage: 3f, Tough: false, EnemyMovement.Chase, EnemyImmunity.None),
        new(EnemyArchetype.Elite, "ENEMY_ELITE", Hp: 120f, Radius: 0.8f, Speed: 2.6f, ContactDamage: 10f, Tough: true, EnemyMovement.Chase, EnemyImmunity.Shatter),
        new(EnemyArchetype.Inspector, "ENEMY_INSPECTOR", Hp: 900f, Radius: 1.3f, Speed: 3.2f, ContactDamage: 18f, Tough: true, EnemyMovement.Chase,
            EnemyImmunity.Freeze | EnemyImmunity.Stun | EnemyImmunity.Convert | EnemyImmunity.Shatter),
        new(EnemyArchetype.CrabBoss, "ENEMY_CRAB_BOSS", Hp: 3000f, Radius: 2.6f, Speed: 3.4f, ContactDamage: 15f, Tough: true, EnemyMovement.SlowTurn,
            EnemyImmunity.Knockback | EnemyImmunity.Freeze | EnemyImmunity.Slow | EnemyImmunity.Shatter),
    };

    public static EnemyArchetypeDef Get(EnemyArchetype t) => All[(int)t];

    public static bool Has(EnemyArchetype t, EnemyImmunity i) => (All[(int)t].Immune & i) != 0;
}
