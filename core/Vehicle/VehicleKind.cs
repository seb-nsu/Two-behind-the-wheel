using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Vehicle;

/// <summary>Wagen im Hauptmodus (GDD 9). Zahl = Byte im Netz (Welcome) und auf der Kommandozeile.</summary>
public enum VehicleKind : byte
{
    IceCreamTruck = 1,
    /// <summary>Müllwagen (07.12.2026): panzerhaft, Schussfeld nur vorn, Mülltrennung, Pressladung.</summary>
    GarbageTruck = 2,
    /// <summary>Rasenmäher-Traktor (07.12.2026): langsam, sehr wendig, Mähwerk, Grasfangkorb, Heuballen-Walze.</summary>
    LawnTractor = 3,
    /// <summary>Hochzeitslimousine (07.12.2026): lang, schnell, lenkt schwer, Schussfeld nur hinten, Dosenkette, Brautstrauß.</summary>
    WeddingLimo = 4,
    /// <summary>Pizza-Roller mit Beiwagen (08.12.2026): schnell, leicht, Schussfeld nur rechts, Pizza-Ofen, Familienpizza.</summary>
    PizzaScooter = 5,
    /// <summary>Feuerwehr-Oldtimer (08.12.2026): mittel, starke Bremse, Wasserwerfer schiebt, Wasserdruck, Löschschaum.</summary>
    FireEngine = 6,
    /// <summary>
    /// Fahrschulwagen (08.12.2026, GDD 9, Plan 6.9): brav und präzise, Doppelpedal (der Fahrlehrer bremst mit),
    /// Fahrlehrer-Ansagen als Schützen-Aufgabe, Pylonen-Parcours als Sonderwaffe. Muss in der Firmenzentrale freigeschaltet werden.
    /// </summary>
    DrivingSchool = 7,
}

/// <summary>
/// Was einen Wagen ausmacht: Fahrwerte, Schussfeld, eingebaute Sonderwaffe und Grundwerte der Runde.
/// Die Werte von Müllwagen, Traktor und Limousine sind geschätzt und per Bot-Simulation gegen den Eiswagen abgeglichen
/// (tools/Simulation, --wagen=muell|traktor|limo).
/// </summary>
public static class Vehicles
{
    /// <summary>Spielbare Wagen in Menü-Reihenfolge (GDD 9: die vier Wagen des Early-Access-Starts, dann Pizza-Roller, Feuerwehr und der Fahrschulwagen).</summary>
    public static readonly VehicleKind[] Playable =
    {
        VehicleKind.IceCreamTruck, VehicleKind.GarbageTruck, VehicleKind.LawnTractor, VehicleKind.WeddingLimo,
        VehicleKind.PizzaScooter, VehicleKind.FireEngine, VehicleKind.DrivingSchool,
    };

    /// <summary>Quelle der Wagen-Grundwerte in <see cref="RunStats"/>.</summary>
    public const string StatSource = "wagen";

    public static VehicleKind Next(VehicleKind k)
    {
        int i = System.Array.IndexOf(Playable, k);
        return Playable[(i + 1) % Playable.Length];
    }

    /// <summary>Aus Byte; Unbekanntes wird Eiswagen.</summary>
    public static VehicleKind FromByte(byte b) => System.Array.IndexOf(Playable, (VehicleKind)b) >= 0 ? (VehicleKind)b : VehicleKind.IceCreamTruck;

    public static VehicleKind Parse(string? s) => s?.Trim().ToLowerInvariant() switch
    {
        "muell" or "müll" or "muellwagen" or "müllwagen" or "garbage" or "2" => VehicleKind.GarbageTruck,
        "traktor" or "trecker" or "maeher" or "mäher" or "rasenmaeher" or "rasenmäher" or "tractor" or "3" => VehicleKind.LawnTractor,
        "limo" or "limousine" or "hochzeit" or "hochzeitslimousine" or "wedding" or "4" => VehicleKind.WeddingLimo,
        "pizza" or "roller" or "pizzaroller" or "pizza-roller" or "scooter" or "5" => VehicleKind.PizzaScooter,
        "feuerwehr" or "feuerwehrauto" or "oldtimer" or "fire" or "6" => VehicleKind.FireEngine,
        "fahrschule" or "fahrschulwagen" or "schule" or "drivingschool" or "school" or "7" => VehicleKind.DrivingSchool,
        _ => VehicleKind.IceCreamTruck,
    };

    /// <summary>Kurzname für Dateien und Kommandozeile (Bot-Berichte, Bilder).</summary>
    public static string Slug(VehicleKind k) => k switch
    {
        VehicleKind.GarbageTruck => "muell",
        VehicleKind.LawnTractor => "traktor",
        VehicleKind.WeddingLimo => "limo",
        VehicleKind.PizzaScooter => "pizza",
        VehicleKind.FireEngine => "feuerwehr",
        VehicleKind.DrivingSchool => "fahrschule",
        _ => "eis",
    };

    /// <summary>Schlüssel des Wagen-Namens in <c>texte.csv</c>.</summary>
    public static string NameKey(VehicleKind k) => k switch
    {
        VehicleKind.GarbageTruck => "VEHICLE_GARBAGE",
        VehicleKind.LawnTractor => "VEHICLE_TRACTOR",
        VehicleKind.WeddingLimo => "VEHICLE_LIMO",
        VehicleKind.PizzaScooter => "VEHICLE_PIZZA",
        VehicleKind.FireEngine => "VEHICLE_FIRE",
        VehicleKind.DrivingSchool => "VEHICLE_SCHOOL",
        _ => "VEHICLE_ICECREAM",
    };

    /// <summary>Fahrwerte (Basis vor Karten). Im Spiel kommen sie aus der .tres-Datei des Wagens, die dieselben Werte trägt.</summary>
    public static DriveTuning Tuning(VehicleKind k) => k switch
    {
        VehicleKind.GarbageTruck => DriveTuning.GarbageTruck,
        VehicleKind.LawnTractor => DriveTuning.LawnTractor,
        VehicleKind.WeddingLimo => DriveTuning.WeddingLimo,
        VehicleKind.PizzaScooter => DriveTuning.PizzaScooter,
        VehicleKind.FireEngine => DriveTuning.FireEngine,
        VehicleKind.DrivingSchool => DriveTuning.DrivingSchool,
        _ => DriveTuning.IceCreamTruck,
    };

    /// <summary>Schussfeld des Schützen (GDD 9, entschieden 03.12.2026).</summary>
    public static FiringArc Arc(VehicleKind k) => k switch
    {
        VehicleKind.GarbageTruck => FiringArc.GarbageTruck,
        VehicleKind.LawnTractor => FiringArc.LawnTractor,
        VehicleKind.WeddingLimo => FiringArc.WeddingLimo,
        VehicleKind.PizzaScooter => FiringArc.PizzaScooter,
        VehicleKind.FireEngine => FiringArc.FireEngine,
        VehicleKind.DrivingSchool => FiringArc.DrivingSchool,
        _ => FiringArc.IceCreamTruck,
    };

    public static VehicleSpecialWeapon Special(VehicleKind k) => k switch
    {
        VehicleKind.GarbageTruck => VehicleSpecialWeapon.Press,
        VehicleKind.LawnTractor => VehicleSpecialWeapon.HayBale,
        VehicleKind.WeddingLimo => VehicleSpecialWeapon.Bouquet,
        VehicleKind.PizzaScooter => VehicleSpecialWeapon.FamilyPizza,
        VehicleKind.FireEngine => VehicleSpecialWeapon.Foam,
        VehicleKind.DrivingSchool => VehicleSpecialWeapon.Cones,
        _ => VehicleSpecialWeapon.IceBall,
    };

    /// <summary>Flugzeit des Hauptschusses relativ zum Eiswagen (Traktor: „rundum, kurze Reichweite“, GDD 9).</summary>
    public static float ShotRange(VehicleKind k) => k == VehicleKind.LawnTractor ? TractorShotRange : 1f;

    /// <summary>
    /// Müllwagen: mehr Panzer, weniger Kontaktschaden, durstiger Diesel. Rammschaden und Dosen-Schleuder bleiben beim
    /// Eiswagen-Wert: im Bot-Abgleich (07.12.2026) machten ×1,2 bis ×1,8 ihn über Ramm-Kills und Level deutlich stärker.
    /// Ausgleich 10.12.2026 (Schichten): Mit +50 HP und Eiswagen-Rammen brach er ab der Doppelschicht (zähe Gegner) ein
    /// (5,1 statt 5,9 min, Schicht 5: 3,8 statt 5,3). Jetzt rammt die breite Front ×1,3, dafür nur +20 HP.
    /// </summary>
    public const float GarbageHpBonus = 20f;
    public const float GarbageCollisionTaken = 0.7f;
    public const float GarbageRamDamage = 1.3f;
    public const float GarbageFuel = 1.1f;
    public const float GarbageShotDamage = 1.0f;

    /// <summary>Traktor: kurze Reichweite (60 %), dafür kräftiger Schuss; sparsamer Motor, etwas weniger Blech.</summary>
    public const float TractorShotRange = 0.75f;
    public const float TractorShotDamage = 1.3f;
    public const float TractorFuel = 0.85f;
    public const float TractorHpBonus = -10f;
    /// <summary>Das Mähwerk vorn schirmt ab: weniger Kontaktschaden (Bot-Abgleich 07.12.2026: ohne lag er bei 2,6 statt 6,5 min).</summary>
    public const float TractorCollisionTaken = 0.8f;

    /// <summary>
    /// Limousine: schnell und lang, schwere Karosse (Bot-Abgleich 07.12.2026: vorn ohne Schütze nimmt sie mehr Treffer), schluckt Sprit.
    /// Ausgleich 10.12.2026 (docs/review/BALANCE-WAGEN-2026-12-10.md): Die Panzerlimousine steckt Kontaktschaden besser weg
    /// (×0,75, +40 HP), und die lange Motorhaube rammt kräftiger (×1,3). Mehr Schuss, Tempo, ein breiteres Schussfeld oder
    /// mehr Dosenketten-Schaden halfen im Bot-Test kaum.
    /// </summary>
    public const float LimoHpBonus = 40f;
    public const float LimoFuel = 1.05f;
    public const float LimoCollisionTaken = 0.75f;
    public const float LimoRamDamage = 1.3f;
    public const float LimoShotDamage = 1.3f;

    /// <summary>
    /// Pizza-Roller (GDD 9: schnell, kippt leicht): sparsam, der Peperoni-Schuss trifft kräftig, weil er nur zur Seite geht.
    /// Bot-Abgleich 08.12.2026: mit weniger HP, schwachem Rammen und mehr Kontaktschaden hielt er nur 3,5 statt gut 5,5 min.
    /// Ausgleich 10.12.2026: Der Beiwagen fängt Stöße ab (×0,72, +45 HP), das Wurffeld ist etwas breiter (FiringArc.PizzaScooter).
    /// Stärkeres Rammen, schnellerer Ofen oder mehr Pizza-Schaden halfen im Bot-Test nicht.
    /// </summary>
    public const float PizzaHpBonus = 45f;
    public const float PizzaCollisionTaken = 0.72f;
    public const float PizzaRamDamage = 1.0f;
    public const float PizzaFuel = 0.75f;
    public const float PizzaShotDamage = 1.5f;

    /// <summary>
    /// Feuerwehr-Oldtimer (GDD 9: mittel, starke Bremse): schweres Blech, der Wasserwerfer schadet wenig und schiebt
    /// dafür weit (<see cref="CombatWorld.WaterPush"/>).
    /// Ausgleich 10.12.2026: Der Oldtimer hat einen Rammbügel (Rammschaden ×1,5) und noch dickeres Blech (×0,7). Mehr
    /// Wasserdruck, Schub oder Schussschaden halfen im Bot-Test kaum.
    /// </summary>
    public const float FireHpBonus = 40f;
    public const float FireCollisionTaken = 0.7f;
    public const float FireRamDamage = 1.5f;
    public const float FireFuel = 1.05f;
    public const float FireShotDamage = 0.6f;
    /// <summary>Fahrschulwagen: sparsamer Kleinwagen ohne Panzerung (Werte geschätzt, per Bot-Simulation abgeglichen).</summary>
    public const float SchoolHpBonus = -5f;
    public const float SchoolFuel = 0.9f;
    public const float SchoolCollisionTaken = 1.0f;

    /// <summary>
    /// Abklingzeit des Rollentauschs (GDD 5.2: 12 s). Fahrschulwagen 6 s: „Der Lehrer greift ein“ (GDD 9), der Titel
    /// „Zwei am Steuer“ als Wagen.
    /// </summary>
    public static float SwapCooldown(VehicleKind k) => k == VehicleKind.DrivingSchool ? SchoolSwapCooldown : RoofJumpController.Cooldown;
    public const float SchoolSwapCooldown = 6f;

    /// <summary>Doppelpedal: Nur im Fahrschulwagen bremst der Schütze mit (Drift-Taste: A/LB bzw. Leertaste/Shift).</summary>
    public static bool HasDualBrake(VehicleKind k) => k == VehicleKind.DrivingSchool;

    /// <summary>Zusatz-HP des Wagens gegenüber dem Eiswagen (gleiche Werte wie <see cref="Apply"/>, z. B. für das Duell).</summary>
    public static float HpBonus(VehicleKind k) => k switch
    {
        VehicleKind.GarbageTruck => GarbageHpBonus,
        VehicleKind.LawnTractor => TractorHpBonus,
        VehicleKind.WeddingLimo => LimoHpBonus,
        VehicleKind.PizzaScooter => PizzaHpBonus,
        VehicleKind.FireEngine => FireHpBonus,
        VehicleKind.DrivingSchool => SchoolHpBonus,
        _ => 0f,
    };

    /// <summary>Faktor auf Kontakt- und Trefferschaden, den der Wagen nimmt.</summary>
    public static float CollisionTaken(VehicleKind k) => k switch
    {
        VehicleKind.GarbageTruck => GarbageCollisionTaken,
        VehicleKind.LawnTractor => TractorCollisionTaken,
        VehicleKind.WeddingLimo => LimoCollisionTaken,
        VehicleKind.PizzaScooter => PizzaCollisionTaken,
        VehicleKind.FireEngine => FireCollisionTaken,
        VehicleKind.DrivingSchool => SchoolCollisionTaken,
        _ => 1f,
    };

    /// <summary>Faktor auf den Rammschaden des Wagens.</summary>
    public static float RamDamage(VehicleKind k) => k switch
    {
        VehicleKind.GarbageTruck => GarbageRamDamage,
        VehicleKind.WeddingLimo => LimoRamDamage,
        VehicleKind.PizzaScooter => PizzaRamDamage,
        VehicleKind.FireEngine => FireRamDamage,
        _ => 1f,
    };

    /// <summary>Faktor auf den Schaden des Hauptschusses.</summary>
    public static float ShotDamage(VehicleKind k) => k switch
    {
        VehicleKind.GarbageTruck => GarbageShotDamage,
        VehicleKind.LawnTractor => TractorShotDamage,
        VehicleKind.WeddingLimo => LimoShotDamage,
        VehicleKind.PizzaScooter => PizzaShotDamage,
        VehicleKind.FireEngine => FireShotDamage,
        _ => 1f,
    };

    /// <summary>Faktor auf den Spritverbrauch.</summary>
    public static float Fuel(VehicleKind k) => k switch
    {
        VehicleKind.GarbageTruck => GarbageFuel,
        VehicleKind.LawnTractor => TractorFuel,
        VehicleKind.WeddingLimo => LimoFuel,
        VehicleKind.PizzaScooter => PizzaFuel,
        VehicleKind.FireEngine => FireFuel,
        VehicleKind.DrivingSchool => SchoolFuel,
        _ => 1f,
    };

    /// <summary>Alle Wagen in Menü-Reihenfolge (Eiswagen zuerst).</summary>
    public static readonly VehicleKind[] All =
    {
        VehicleKind.IceCreamTruck, VehicleKind.GarbageTruck, VehicleKind.LawnTractor, VehicleKind.WeddingLimo,
        VehicleKind.PizzaScooter, VehicleKind.FireEngine, VehicleKind.DrivingSchool,
    };

    /// <summary>Grundwerte des Wagens auf die Werte der Runde legen (einmal zu Rundenbeginn, vor Werkstatt und Karten).</summary>
    public static void Apply(VehicleKind k, RunStats stats)
    {
        stats.RemoveSource(StatSource);
        switch (k)
        {
            case VehicleKind.GarbageTruck:
                Flat(stats, StatId.MaxHp, GarbageHpBonus);
                Mul(stats, StatId.CollisionDamageTaken, GarbageCollisionTaken);
                Mul(stats, StatId.RamDamage, GarbageRamDamage);
                Mul(stats, StatId.FuelConsumption, GarbageFuel);
                Mul(stats, StatId.SoftServeDamage, GarbageShotDamage);
                break;
            case VehicleKind.LawnTractor:
                Flat(stats, StatId.MaxHp, TractorHpBonus);
                Mul(stats, StatId.CollisionDamageTaken, TractorCollisionTaken);
                Mul(stats, StatId.FuelConsumption, TractorFuel);
                Mul(stats, StatId.SoftServeDamage, TractorShotDamage);
                break;
            case VehicleKind.WeddingLimo:
                Flat(stats, StatId.MaxHp, LimoHpBonus);
                Mul(stats, StatId.FuelConsumption, LimoFuel);
                Mul(stats, StatId.CollisionDamageTaken, LimoCollisionTaken);
                Mul(stats, StatId.RamDamage, LimoRamDamage);
                Mul(stats, StatId.SoftServeDamage, LimoShotDamage);
                break;
            case VehicleKind.PizzaScooter:
                Flat(stats, StatId.MaxHp, PizzaHpBonus);
                Mul(stats, StatId.CollisionDamageTaken, PizzaCollisionTaken);
                Mul(stats, StatId.RamDamage, PizzaRamDamage);
                Mul(stats, StatId.FuelConsumption, PizzaFuel);
                Mul(stats, StatId.SoftServeDamage, PizzaShotDamage);
                break;
            case VehicleKind.FireEngine:
                Flat(stats, StatId.MaxHp, FireHpBonus);
                Mul(stats, StatId.CollisionDamageTaken, FireCollisionTaken);
                Mul(stats, StatId.RamDamage, FireRamDamage);
                Mul(stats, StatId.FuelConsumption, FireFuel);
                Mul(stats, StatId.SoftServeDamage, FireShotDamage);
                break;
            case VehicleKind.DrivingSchool:
                Flat(stats, StatId.MaxHp, SchoolHpBonus);
                Mul(stats, StatId.FuelConsumption, SchoolFuel);
                Mul(stats, StatId.CollisionDamageTaken, SchoolCollisionTaken);
                break;
        }
    }

    private static void Flat(RunStats s, StatId id, float v) => s.Add(id, new StatModifier(StatModifierKind.Flat, v, StatSource));

    private static void Mul(RunStats s, StatId id, float factor)
    {
        if (factor != 1f) s.Add(id, new StatModifier(StatModifierKind.PercentMultiplicative, factor - 1f, StatSource));
    }
}
