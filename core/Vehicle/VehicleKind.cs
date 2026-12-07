using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Vehicle;

/// <summary>Wagen im Hauptmodus (GDD 9). Zahl = Byte im Netz (Welcome) und auf der Kommandozeile.</summary>
public enum VehicleKind : byte
{
    IceCreamTruck = 1,
    /// <summary>Müllwagen (07.12.2026): panzerhaft, Schussfeld nur vorn, Mülltrennung, Pressladung.</summary>
    GarbageTruck = 2,
}

/// <summary>
/// Was einen Wagen ausmacht: Fahrwerte, Schussfeld, eingebaute Sonderwaffe und Grundwerte der Runde.
/// Die Werte des Müllwagens sind geschätzt und per Bot-Simulation gegen den Eiswagen abgeglichen (tools/Simulation, --wagen=muell).
/// </summary>
public static class Vehicles
{
    /// <summary>Spielbare Wagen in Menü-Reihenfolge.</summary>
    public static readonly VehicleKind[] Playable = { VehicleKind.IceCreamTruck, VehicleKind.GarbageTruck };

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
        _ => VehicleKind.IceCreamTruck,
    };

    /// <summary>Schlüssel des Wagen-Namens in <c>texte.csv</c>.</summary>
    public static string NameKey(VehicleKind k) => k == VehicleKind.GarbageTruck ? "VEHICLE_GARBAGE" : "VEHICLE_ICECREAM";

    /// <summary>Fahrwerte (Basis vor Karten). Im Spiel kommen sie aus der .tres-Datei des Wagens, die dieselben Werte trägt.</summary>
    public static DriveTuning Tuning(VehicleKind k) => k == VehicleKind.GarbageTruck ? DriveTuning.GarbageTruck : DriveTuning.IceCreamTruck;

    /// <summary>Schussfeld des Schützen (GDD 9, entschieden 03.12.2026).</summary>
    public static FiringArc Arc(VehicleKind k) => k == VehicleKind.GarbageTruck ? FiringArc.GarbageTruck : FiringArc.IceCreamTruck;

    public static VehicleSpecialWeapon Special(VehicleKind k) => k == VehicleKind.GarbageTruck ? VehicleSpecialWeapon.Press : VehicleSpecialWeapon.IceBall;

    /// <summary>
    /// Müllwagen: mehr Panzer, weniger Kontaktschaden, durstiger Diesel. Rammschaden und Dosen-Schleuder bleiben beim
    /// Eiswagen-Wert: im Bot-Abgleich (07.12.2026) machten ×1,2 bis ×1,8 ihn über Ramm-Kills und Level deutlich stärker.
    /// </summary>
    public const float GarbageHpBonus = 50f;
    public const float GarbageCollisionTaken = 0.7f;
    public const float GarbageRamDamage = 1.0f;
    public const float GarbageFuel = 1.1f;
    public const float GarbageShotDamage = 1.0f;

    /// <summary>Grundwerte des Wagens auf die Werte der Runde legen (einmal zu Rundenbeginn, vor Werkstatt und Karten).</summary>
    public static void Apply(VehicleKind k, RunStats stats)
    {
        stats.RemoveSource(StatSource);
        if (k != VehicleKind.GarbageTruck) return;
        stats.Add(StatId.MaxHp, new StatModifier(StatModifierKind.Flat, GarbageHpBonus, StatSource));
        stats.Add(StatId.CollisionDamageTaken, new StatModifier(StatModifierKind.PercentMultiplicative, GarbageCollisionTaken - 1f, StatSource));
        stats.Add(StatId.RamDamage, new StatModifier(StatModifierKind.PercentMultiplicative, GarbageRamDamage - 1f, StatSource));
        stats.Add(StatId.FuelConsumption, new StatModifier(StatModifierKind.PercentMultiplicative, GarbageFuel - 1f, StatSource));
        stats.Add(StatId.SoftServeDamage, new StatModifier(StatModifierKind.PercentMultiplicative, GarbageShotDamage - 1f, StatSource));
    }
}
