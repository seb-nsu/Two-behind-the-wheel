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
}

/// <summary>
/// Was einen Wagen ausmacht: Fahrwerte, Schussfeld, eingebaute Sonderwaffe und Grundwerte der Runde.
/// Die Werte von Müllwagen, Traktor und Limousine sind geschätzt und per Bot-Simulation gegen den Eiswagen abgeglichen
/// (tools/Simulation, --wagen=muell|traktor|limo).
/// </summary>
public static class Vehicles
{
    /// <summary>Spielbare Wagen in Menü-Reihenfolge (GDD 9: die vier Wagen des Early-Access-Starts).</summary>
    public static readonly VehicleKind[] Playable = { VehicleKind.IceCreamTruck, VehicleKind.GarbageTruck, VehicleKind.LawnTractor, VehicleKind.WeddingLimo };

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
        _ => VehicleKind.IceCreamTruck,
    };

    /// <summary>Kurzname für Dateien und Kommandozeile (Bot-Berichte, Bilder).</summary>
    public static string Slug(VehicleKind k) => k switch
    {
        VehicleKind.GarbageTruck => "muell",
        VehicleKind.LawnTractor => "traktor",
        VehicleKind.WeddingLimo => "limo",
        _ => "eis",
    };

    /// <summary>Schlüssel des Wagen-Namens in <c>texte.csv</c>.</summary>
    public static string NameKey(VehicleKind k) => k switch
    {
        VehicleKind.GarbageTruck => "VEHICLE_GARBAGE",
        VehicleKind.LawnTractor => "VEHICLE_TRACTOR",
        VehicleKind.WeddingLimo => "VEHICLE_LIMO",
        _ => "VEHICLE_ICECREAM",
    };

    /// <summary>Fahrwerte (Basis vor Karten). Im Spiel kommen sie aus der .tres-Datei des Wagens, die dieselben Werte trägt.</summary>
    public static DriveTuning Tuning(VehicleKind k) => k switch
    {
        VehicleKind.GarbageTruck => DriveTuning.GarbageTruck,
        VehicleKind.LawnTractor => DriveTuning.LawnTractor,
        VehicleKind.WeddingLimo => DriveTuning.WeddingLimo,
        _ => DriveTuning.IceCreamTruck,
    };

    /// <summary>Schussfeld des Schützen (GDD 9, entschieden 03.12.2026).</summary>
    public static FiringArc Arc(VehicleKind k) => k switch
    {
        VehicleKind.GarbageTruck => FiringArc.GarbageTruck,
        VehicleKind.LawnTractor => FiringArc.LawnTractor,
        VehicleKind.WeddingLimo => FiringArc.WeddingLimo,
        _ => FiringArc.IceCreamTruck,
    };

    public static VehicleSpecialWeapon Special(VehicleKind k) => k switch
    {
        VehicleKind.GarbageTruck => VehicleSpecialWeapon.Press,
        VehicleKind.LawnTractor => VehicleSpecialWeapon.HayBale,
        VehicleKind.WeddingLimo => VehicleSpecialWeapon.Bouquet,
        _ => VehicleSpecialWeapon.IceBall,
    };

    /// <summary>Flugzeit des Hauptschusses relativ zum Eiswagen (Traktor: „rundum, kurze Reichweite“, GDD 9).</summary>
    public static float ShotRange(VehicleKind k) => k == VehicleKind.LawnTractor ? TractorShotRange : 1f;

    /// <summary>
    /// Müllwagen: mehr Panzer, weniger Kontaktschaden, durstiger Diesel. Rammschaden und Dosen-Schleuder bleiben beim
    /// Eiswagen-Wert: im Bot-Abgleich (07.12.2026) machten ×1,2 bis ×1,8 ihn über Ramm-Kills und Level deutlich stärker.
    /// </summary>
    public const float GarbageHpBonus = 50f;
    public const float GarbageCollisionTaken = 0.7f;
    public const float GarbageRamDamage = 1.0f;
    public const float GarbageFuel = 1.1f;
    public const float GarbageShotDamage = 1.0f;

    /// <summary>Traktor: kurze Reichweite (60 %), dafür kräftiger Schuss; sparsamer Motor, etwas weniger Blech.</summary>
    public const float TractorShotRange = 0.75f;
    public const float TractorShotDamage = 1.3f;
    public const float TractorFuel = 0.85f;
    public const float TractorHpBonus = -10f;
    /// <summary>Das Mähwerk vorn schirmt ab: weniger Kontaktschaden (Bot-Abgleich 07.12.2026: ohne lag er bei 2,6 statt 6,5 min).</summary>
    public const float TractorCollisionTaken = 0.8f;

    /// <summary>Limousine: schnell und lang, schwere Karosse (Bot-Abgleich 07.12.2026: vorn ohne Schütze nimmt sie mehr Treffer), schluckt Sprit.</summary>
    public const float LimoHpBonus = 20f;
    public const float LimoFuel = 1.05f;
    public const float LimoCollisionTaken = 1.0f;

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
                break;
        }
    }

    private static void Flat(RunStats s, StatId id, float v) => s.Add(id, new StatModifier(StatModifierKind.Flat, v, StatSource));

    private static void Mul(RunStats s, StatId id, float factor)
    {
        if (factor != 1f) s.Add(id, new StatModifier(StatModifierKind.PercentMultiplicative, factor - 1f, StatSource));
    }
}
