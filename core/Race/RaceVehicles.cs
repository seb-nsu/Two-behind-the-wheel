using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Race;

/// <summary>Die sechs Wagen des Rennmodus (GDD 12.2). Zahl = Reihenfolge in der Wagenwahl.</summary>
public enum RaceVehicleId : byte
{
    IceCream = 0,
    Mower = 1,
    PizzaScooter = 2,
    Limousine = 3,
    GarbageTruck = 4,
    FireEngine = 5,
}

/// <summary>Strecken des Rennmodus: je eine pro Biom der Kampagne (GDD 10.2, 12.2) und die Standesamt-Allee.</summary>
public enum RaceTrackId : byte
{
    Promenade = 0,
    Camping = 1,
    Allotment = 2,
    Harbour = 3,
    ThemePark = 4,
    /// <summary>Standesamt-Allee: eigene Rennstrecke ohne Kampagnen-Biom, Heimstrecke der Limousine (entschieden 07.12.2026).</summary>
    WeddingAvenue = 5,
}

/// <summary>Bodenart unter dem Wagen. Fremde Böden bremsen, der eigene Heimboden nicht (Heimvorteil).</summary>
public enum TrackSurface : byte
{
    Asphalt = 0,
    Sand = 1,
    Grass = 2,
    Water = 3,
    /// <summary>Holzbohlen, Schotter, enge Gassen: holprig.</summary>
    Boards = 4,
    Lava = 5,
    /// <summary>Fester Strandsand: Grundboden der Promenade. Rutschig und etwas langsamer für alle Wagen; Heimboden des Eiswagens ist nur der Tiefsand.</summary>
    PackedSand = 6,
    /// <summary>Kies- und Schotterweg (Campingplatz, Kleingarten): Grundboden wie fester Sand, für alle gleich, auch den Pizza-Roller.</summary>
    Gravel = 7,
}

/// <summary>Heimvorteil eines Wagens (GDD 12.2): wirkt auf seinem Heimboden, am stärksten auf seiner Heimstrecke.</summary>
public enum HomePerk : byte
{
    /// <summary>Eiswagen: Sand bremst nicht, Driften auf Sand verliert kein Tempo und lädt den Turbo doppelt so schnell.</summary>
    SandDrift,
    /// <summary>Rasenmäher: Rasen bremst nicht und füllt den Grasfangkorb; voller Korb = Turbo ohne Driften (Hupe).</summary>
    GrassCatcher,
    /// <summary>Pizza-Roller: Bohlen und Gassen bremsen nicht; schmal genug für Gassen-Abkürzungen.</summary>
    AlleyRunner,
    /// <summary>Limousine: auf Asphalt höhere Spitze; die Dosenkette bremst, wer dicht hinter ihr fährt.</summary>
    Boulevard,
    /// <summary>Müllwagen: Hindernisse und Zwergen-Baustellen bremsen ihn nicht, er presst sie weg und lädt dabei die Sonderwaffe.</summary>
    ScrapCrusher,
    /// <summary>Feuerwehr: Wasser und Lava bremsen nicht, sie füllen den Tank der Sonderwaffe.</summary>
    WaterTank,
}

/// <summary>Sonderwaffe je Wagen (GDD 4.3), im Rennen mit eigenem Verhalten.</summary>
public enum RaceSpecial : byte
{
    IceBall,
    HayRoller,
    PizzaFrisbee,
    Bouquet,
    PressBlock,
    FoamFlood,
}

/// <summary>Werte eines Rennwagens. <see cref="Radius"/> und <see cref="Mass"/> für Remplern, <see cref="SpinFactor"/> verlängert Dreher.</summary>
public sealed record RaceVehicleSpec(
    RaceVehicleId Id,
    string Key,
    DriveTuning Tuning,
    float Radius,
    float Mass,
    RaceTrackId? HomeTrack,
    HomePerk Perk,
    RaceSpecial Special,
    float SpinFactor)
{
    /// <summary>Textschlüssel des Namens in <c>texte.csv</c>.</summary>
    public string NameKey => "RACE_CAR_" + Key;
    public string PerkKey => "RACE_PERK_" + Key;
    public string SpecialKey => "RACE_SPECIAL_" + Key;

    /// <summary>Gilt der Boden als Heimboden dieses Wagens?</summary>
    public bool IsHomeSurface(TrackSurface s) => Perk switch
    {
        HomePerk.SandDrift => s == TrackSurface.Sand,
        HomePerk.GrassCatcher => s == TrackSurface.Grass,
        HomePerk.AlleyRunner => s == TrackSurface.Boards,
        HomePerk.Boulevard => s == TrackSurface.Asphalt,
        HomePerk.WaterTank => s is TrackSurface.Water or TrackSurface.Lava,
        _ => false,
    };
}

/// <summary>
/// Die sechs Wagen mit Fahrwerten fürs Rennen. Gleiches Fahrmodell wie im Kampf (<see cref="ArcadeDriveModel"/>),
/// aber schneller, damit es sich nach Rennen anfühlt. Charakter nach GDD 9: Eiswagen ausgewogen, Mäher wendig,
/// Roller schnell und kippelig, Limousine schnell auf der Geraden und schwer zu lenken, Müllwagen panzerhaft,
/// Feuerwehr mittel mit starker Bremse.
/// </summary>
public static class RaceVehicles
{
    private static DriveTuning Base => new()
    {
        MaxSpeed = 25f,
        MaxReverseSpeed = 8f,
        Acceleration = 12f,
        BrakeDeceleration = 32f,
        ReverseAcceleration = 10f,
        CoastDeceleration = 4f,
        TurnRate = 2.1f,
        FullTurnSpeed = 9f,
        Grip = 18f,
        DriftGrip = 2.0f,
        MaxDriftAngle = 0.7f,
        DriftTurnMultiplier = 1.4f,
        DriftDrag = 0.10f,
        DriftMinSpeed = 9f,
        DriftMinSteer = 0.3f,
        DriftChargeTime = 1.2f,
        TurboDuration = 1.6f,
        TurboSpeedMultiplier = 1.35f,
        TurboAccelerationMultiplier = 3f,
    };

    public static readonly RaceVehicleSpec[] All =
    {
        new(RaceVehicleId.IceCream, "ICECREAM", Base, 1.6f, 1.0f, RaceTrackId.Promenade, HomePerk.SandDrift, RaceSpecial.IceBall, 1f),
        new(RaceVehicleId.Mower, "MOWER", Base with { MaxSpeed = 25f, Acceleration = 15f, TurnRate = 2.7f, Grip = 22f, FullTurnSpeed = 7f },
            1.4f, 0.9f, RaceTrackId.Allotment, HomePerk.GrassCatcher, RaceSpecial.HayRoller, 1f),
        new(RaceVehicleId.PizzaScooter, "PIZZA", Base with { MaxSpeed = 25.5f, Acceleration = 13.5f, TurnRate = 2.4f, Grip = 14f },
            1.1f, 0.6f, RaceTrackId.Camping, HomePerk.AlleyRunner, RaceSpecial.PizzaFrisbee, 1.35f),
        new(RaceVehicleId.Limousine, "LIMO", Base with { MaxSpeed = 25.5f, Acceleration = 10f, TurnRate = 1.65f, Grip = 16f, FullTurnSpeed = 11f },
            1.7f, 1.2f, RaceTrackId.WeddingAvenue, HomePerk.Boulevard, RaceSpecial.Bouquet, 1f),
        new(RaceVehicleId.GarbageTruck, "GARBAGE", Base with { MaxSpeed = 25f, Acceleration = 10.5f, TurnRate = 1.85f, Grip = 20f },
            1.9f, 2.0f, RaceTrackId.Harbour, HomePerk.ScrapCrusher, RaceSpecial.PressBlock, 0.7f),
        new(RaceVehicleId.FireEngine, "FIRE", Base with { MaxSpeed = 25f, Acceleration = 11f, TurnRate = 2.0f, BrakeDeceleration = 45f, Grip = 19f },
            1.7f, 1.3f, RaceTrackId.ThemePark, HomePerk.WaterTank, RaceSpecial.FoamFlood, 0.9f),
    };

    public static RaceVehicleSpec Get(RaceVehicleId id) => All[(int)id];

    /// <summary>Derselbe Wagen in der Schicht (Modelle, Wagen-Byte im Welcome).</summary>
    public static VehicleKind KindOf(RaceVehicleId id) => id switch
    {
        RaceVehicleId.Mower => VehicleKind.LawnTractor,
        RaceVehicleId.PizzaScooter => VehicleKind.PizzaScooter,
        RaceVehicleId.Limousine => VehicleKind.WeddingLimo,
        RaceVehicleId.GarbageTruck => VehicleKind.GarbageTruck,
        RaceVehicleId.FireEngine => VehicleKind.FireEngine,
        _ => VehicleKind.IceCreamTruck,
    };

    /// <summary>Umkehrung von <see cref="KindOf"/>; der Fahrschulwagen fährt keine Rennen und wird zum Eiswagen.</summary>
    public static RaceVehicleId IdOf(VehicleKind kind)
    {
        foreach (var v in All) if (KindOf(v.Id) == kind) return v.Id;
        return RaceVehicleId.IceCream;
    }
}
