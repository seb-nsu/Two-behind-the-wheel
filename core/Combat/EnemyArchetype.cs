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
    /// <summary>Mutanten-Möwe: Schwarm aus der Luft, kreist und stößt herab, nicht rammbar (C-08, Schütze).</summary>
    Gull,
    /// <summary>Strandkrabbe: langsam, vorn gepanzert, von der Seite rammen oder per Haken umdrehen (C-08, Fahrer).</summary>
    Crab,
    /// <summary>Sonnencreme-Spucker: hält Abstand und spuckt Creme, die den Schützen blendet (C-08, Schütze).</summary>
    Spitter,
    /// <summary>Böller-Zwerg: rennt kreischend los und explodiert bei Berührung oder Tod (C-08, beide).</summary>
    Kamikaze,
    /// <summary>Eimer-Zwerg: Sandeimer als Helm schluckt Schaden, Rammen schlägt ihn sofort ab (C-08, Fahrer).</summary>
    Bucket,
    /// <summary>Rettungsschwimmer: holt Anlauf, sprintet geradeaus und ist nach einem Fehlschlag benommen (C-08, Fahrer).</summary>
    Lifeguard,
    /// <summary>Maulwurf: gräbt sich unverwundbar mit Erdspur heran und taucht unter dem Wagen auf (C-08, beide).</summary>
    Mole,
    /// <summary>Quallen-Pfütze: legt sich flach in die Fahrspur, Überfahren macht die Lenkung glitschig (Fahrer weicht aus).</summary>
    Jelly,
    /// <summary>Klammer-Krake: saugt sich am Wagen fest und bremst; Drift oder Dachsprung schüttelt ab, der Haken reißt ab (beide).</summary>
    Octopus,
    /// <summary>König der Möwen (Abschlussboss Strand): kreist hoch, stößt mit Schatten-Vorwarnung herab und klaut Eis.</summary>
    GullKing,
    /// <summary>Der Grillkönig (Abschlussboss Campingplatz): wirft Gasflaschen, überhitzt danach, Glut-Spur in Phase 2.</summary>
    GrillKing,
    /// <summary>Der Zwergenkönig (Abschlussboss Kleingarten): Leibgarde aus Eimer-Zwergen schützt ihn, Dornenringe.</summary>
    GnomeKing,
    /// <summary>Die Hafenkrake (Abschlussboss Hafen): taucht unter dem Wagen auf, Tentakelschläge, packt den Wagen.</summary>
    Kraken,
    /// <summary>Vulki, das Magma-Maskottchen (Abschlussboss Vulkan): glüht und ist dann fast unverwundbar, Treffer kühlen ihn.</summary>
    MagmaMascot,
    /// <summary>Der Kunde (Finalboss im Vulkan-Freizeitpark, 7.2): ist die Schlussbestellung. Wechselt zwischen Verfolgung und Abwehr.</summary>
    Customer,
    /// <summary>Waschbär Langfinger (Zwischenboss Campingplatz): klaut Sprit und flieht, Verfolgung holt ihn ein.</summary>
    Raccoon,
    /// <summary>Mähroboter Robbi (Zwischenboss Kleingarten): Stahlgehäuse, muss zur Ladestation; Wagen darauf = Akku leer.</summary>
    Mower,
    /// <summary>Hein und Fiete (Zwischenboss Hafen): zwei Fischhändler mit Netz, beleben sich gegenseitig wieder.</summary>
    Fishmonger,
    /// <summary>Buhuu, das Geisterbahn-Gespenst (Zwischenboss Vulkan): nur im Scheinwerferkegel verwundbar.</summary>
    Ghost,
}

/// <summary>Wie sich ein Typ bewegt. Eine schlichte Zustandsmaschine pro Verhalten statt eines Baums je Gegner.</summary>
public enum EnemyMovement : byte
{
    /// <summary>Geradewegs auf das Fahrzeug zu.</summary>
    Chase,
    /// <summary>Dreht sich langsam zum Ziel und läuft nur nach vorn (Boss, Rücken verwundbar).</summary>
    SlowTurn,
    /// <summary>Kreist in der Luft um das Fahrzeug und stößt in Abständen herab (Möwe).</summary>
    Swoop,
    /// <summary>Hält Abstand, weicht seitlich aus und greift aus der Ferne an (Spucker).</summary>
    Ranged,
    /// <summary>Läuft heran, holt sichtbar Anlauf und sprintet geradeaus (Rettungsschwimmer).</summary>
    Charge,
    /// <summary>Gräbt sich unter der Erde heran, taucht auf, bleibt kurz oben und gräbt sich wieder ein (Maulwurf).</summary>
    Burrow,
    /// <summary>Schiebt sich langsam vor das Fahrzeug in dessen Fahrspur (Quallen-Pfütze).</summary>
    Lurk,
    /// <summary>Läuft heran und hält sich am Fahrzeug fest, bis es abgeschüttelt wird (Klammer-Krake).</summary>
    Cling,
    /// <summary>Abschlussboss: die Bewegung setzt sein Boss-Ablauf (<see cref="Enemy.Drive"/>), kein Gedränge.</summary>
    Boss,
}

/// <summary>Zustand eines Gegners mit Angriffsablauf (Möwe, Rettungsschwimmer). Zwei Bit im Netz-Snapshot.</summary>
public enum EnemyState : byte
{
    /// <summary>Normal unterwegs.</summary>
    Idle,
    /// <summary>Holt Anlauf (Rettungsschwimmer) bzw. stößt herab (Möwe).</summary>
    WindUp,
    /// <summary>Sprintet geradeaus (Rettungsschwimmer).</summary>
    Attack,
    /// <summary>Benommen nach dem Sprint, steht still.</summary>
    Dazed,
}

/// <summary>Besonderheiten eines Typs, die nicht in Bewegung oder Immunität passen.</summary>
[Flags]
public enum EnemyTraits : byte
{
    None = 0,
    /// <summary>Fliegt: Rammen und Waffelräder gehen ins Leere, Kontakt nur im Sturzflug.</summary>
    Flying = 1,
    /// <summary>Vorn gepanzert (Strandkrabbe): Schaden von vorn prallt ab, der Haken dreht sie um.</summary>
    FrontArmor = 2,
    /// <summary>Explodiert beim Tod und bei Berührung (Böller-Zwerg).</summary>
    Explodes = 4,
    /// <summary>Trägt eine Mütze in Eissorten-Farbe.</summary>
    Cap = 8,
    /// <summary>Gräbt sich ein: unter der Erde unverwundbar und unberührbar (Maulwurf).</summary>
    Burrowing = 16,
    /// <summary>Liegt flach am Boden (Quallen-Pfütze): Rammen geht drüber, Überfahren zerplatzt sie und macht den Wagen glitschig.</summary>
    Flat = 32,
    /// <summary>Hält sich am Fahrzeug fest (Klammer-Krake).</summary>
    Clings = 64,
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
    EnemyImmunity Immune,
    EnemyTraits Traits = EnemyTraits.None,
    /// <summary>Panzer, der zuerst Schaden schluckt (Sandeimer). Rammen schlägt ihn sofort ab.</summary>
    float Armor = 0f,
    /// <summary>Boss: eigene Nodes im Renderer, Lebensbalken, Kette und Belohnung (Krabbe und Abschlussbosse).</summary>
    bool IsBoss = false);

/// <summary>Tabelle aller Gegnertypen. Index = <see cref="EnemyArchetype"/>.</summary>
public static class EnemyArchetypes
{
    public static readonly EnemyArchetypeDef[] All =
    {
        new(EnemyArchetype.Gnome, "ENEMY_GNOME", Hp: 20f, Radius: 0.45f, Speed: 3.6f, ContactDamage: 2.5f, Tough: false, EnemyMovement.Chase, EnemyImmunity.None, EnemyTraits.Cap),
        new(EnemyArchetype.Elite, "ENEMY_ELITE", Hp: 120f, Radius: 0.8f, Speed: 2.6f, ContactDamage: 8f, Tough: true, EnemyMovement.Chase, EnemyImmunity.Shatter, EnemyTraits.Cap),
        new(EnemyArchetype.Inspector, "ENEMY_INSPECTOR", Hp: 900f, Radius: 1.3f, Speed: 3.2f, ContactDamage: 18f, Tough: true, EnemyMovement.Chase,
            EnemyImmunity.Freeze | EnemyImmunity.Stun | EnemyImmunity.Convert | EnemyImmunity.Shatter),
        new(EnemyArchetype.CrabBoss, "ENEMY_CRAB_BOSS", Hp: 3000f, Radius: 2.6f, Speed: 3.4f, ContactDamage: 10f, Tough: true, EnemyMovement.SlowTurn,
            EnemyImmunity.Knockback | EnemyImmunity.Freeze | EnemyImmunity.Slow | EnemyImmunity.Shatter, IsBoss: true),
        // C-08 (05.12.2026): Gegner-Vielfalt nach dem Muster „jeder Typ hat eine Antwort“ (Plants vs. Zombies)
        // und „jeder Typ ist an Form und Bewegung sofort erkennbar“ (Serious Sam). Übersicht in GDD 10.1.
        new(EnemyArchetype.Gull, "ENEMY_GULL", Hp: 14f, Radius: 0.4f, Speed: 7f, ContactDamage: 3f, Tough: false, EnemyMovement.Swoop,
            EnemyImmunity.Slow, EnemyTraits.Flying),
        new(EnemyArchetype.Crab, "ENEMY_CRAB", Hp: 60f, Radius: 0.75f, Speed: 2.6f, ContactDamage: 4f, Tough: false, EnemyMovement.SlowTurn,
            EnemyImmunity.Knockback, EnemyTraits.FrontArmor),
        new(EnemyArchetype.Spitter, "ENEMY_SPITTER", Hp: 30f, Radius: 0.5f, Speed: 3.2f, ContactDamage: 3f, Tough: false, EnemyMovement.Ranged,
            EnemyImmunity.None),
        new(EnemyArchetype.Kamikaze, "ENEMY_KAMIKAZE", Hp: 8f, Radius: 0.4f, Speed: 7.5f, ContactDamage: 0f, Tough: false, EnemyMovement.Chase,
            EnemyImmunity.Convert, EnemyTraits.Explodes | EnemyTraits.Cap),
        new(EnemyArchetype.Bucket, "ENEMY_BUCKET", Hp: 20f, Radius: 0.5f, Speed: 3.2f, ContactDamage: 4f, Tough: false, EnemyMovement.Chase,
            EnemyImmunity.None, EnemyTraits.Cap, Armor: 45f),
        new(EnemyArchetype.Lifeguard, "ENEMY_LIFEGUARD", Hp: 90f, Radius: 0.7f, Speed: 3.4f, ContactDamage: 4f, Tough: true, EnemyMovement.Charge,
            EnemyImmunity.Shatter),
        new(EnemyArchetype.Mole, "ENEMY_MOLE", Hp: 35f, Radius: 0.5f, Speed: 6f, ContactDamage: 8f, Tough: false, EnemyMovement.Burrow,
            EnemyImmunity.Knockback, EnemyTraits.Burrowing),
        // 07.12.2026: die letzten zwei Gegner aus der Liste in GDD 10.1.
        new(EnemyArchetype.Jelly, "ENEMY_JELLY", Hp: 25f, Radius: 0.9f, Speed: 2.6f, ContactDamage: 3f, Tough: false, EnemyMovement.Lurk,
            EnemyImmunity.Knockback, EnemyTraits.Flat),
        new(EnemyArchetype.Octopus, "ENEMY_OCTOPUS", Hp: 45f, Radius: 0.6f, Speed: 7f, ContactDamage: 2f, Tough: false, EnemyMovement.Cling,
            EnemyImmunity.None, EnemyTraits.Clings),
        // 08.12.2026: je Biom ein eigener Abschlussboss für Minute 14 (GDD 10.3), jeder mit Phasen und Spezialangriffen.
        // Die HP stehen in CombatWorld.BiomeBossHp, hier nur die Grundwerte.
        new(EnemyArchetype.GullKing, "ENEMY_GULL_KING", Hp: 4000f, Radius: 1.6f, Speed: 9f, ContactDamage: 12f, Tough: true, EnemyMovement.Boss,
            BossImmune, EnemyTraits.Flying, IsBoss: true),
        new(EnemyArchetype.GrillKing, "ENEMY_GRILL_KING", Hp: 5000f, Radius: 2.2f, Speed: 3.2f, ContactDamage: 14f, Tough: true, EnemyMovement.Boss,
            BossImmune, IsBoss: true),
        new(EnemyArchetype.GnomeKing, "ENEMY_GNOME_KING", Hp: 5600f, Radius: 2.0f, Speed: 2.6f, ContactDamage: 12f, Tough: true, EnemyMovement.Boss,
            BossImmune, IsBoss: true),
        new(EnemyArchetype.Kraken, "ENEMY_KRAKEN", Hp: 5000f, Radius: 2.8f, Speed: 9f, ContactDamage: 10f, Tough: true, EnemyMovement.Boss,
            BossImmune, IsBoss: true),
        new(EnemyArchetype.MagmaMascot, "ENEMY_MAGMA_MASCOT", Hp: 4800f, Radius: 2.4f, Speed: 3.4f, ContactDamage: 16f, Tough: true, EnemyMovement.Boss,
            BossImmune, IsBoss: true),
        // 10.12.2026: Finalboss „Der Kunde“ (Plan 7.2). Kein Biom-Boss für Minute 14, sondern die Schlussbestellung im Vulkan.
        new(EnemyArchetype.Customer, "ENEMY_CUSTOMER", Hp: 12000f, Radius: 3.0f, Speed: 9.5f, ContactDamage: 14f, Tough: true, EnemyMovement.Boss,
            BossImmune, IsBoss: true),
        // 19.12.2026: je Biom ein eigener Zwischenboss für Minute 7 statt der Krabbe (am Strand bleibt sie).
        new(EnemyArchetype.Raccoon, "ENEMY_RACCOON", Hp: 1800f, Radius: 1.5f, Speed: 7f, ContactDamage: 10f, Tough: true, EnemyMovement.Boss,
            BossImmune, IsBoss: true),
        new(EnemyArchetype.Mower, "ENEMY_MOWER", Hp: 1800f, Radius: 2.0f, Speed: 5f, ContactDamage: 14f, Tough: true, EnemyMovement.Boss,
            BossImmune, IsBoss: true),
        new(EnemyArchetype.Fishmonger, "ENEMY_FISHMONGER", Hp: 1400f, Radius: 1.4f, Speed: 6.5f, ContactDamage: 10f, Tough: true, EnemyMovement.Boss,
            BossImmune, IsBoss: true),
        new(EnemyArchetype.Ghost, "ENEMY_GHOST", Hp: 2100f, Radius: 1.7f, Speed: 8f, ContactDamage: 10f, Tough: true, EnemyMovement.Boss,
            BossImmune, EnemyTraits.Flying, IsBoss: true),
    };

    /// <summary>Abschlussbosse lassen sich nicht wegstoßen, einfrieren, betäuben, bremsen, verwandeln oder zersplittern.</summary>
    private const EnemyImmunity BossImmune = EnemyImmunity.Knockback | EnemyImmunity.Freeze | EnemyImmunity.Stun | EnemyImmunity.Slow
        | EnemyImmunity.Convert | EnemyImmunity.Shatter;

    public static EnemyArchetypeDef Get(EnemyArchetype t) => All[(int)t];

    public static bool Has(EnemyArchetype t, EnemyImmunity i) => (All[(int)t].Immune & i) != 0;

    public static bool Has(EnemyArchetype t, EnemyTraits trait) => (All[(int)t].Traits & trait) != 0;
}
