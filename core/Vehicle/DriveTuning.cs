namespace ZweiAmSteuer.Core.Vehicle;

/// <summary>
/// Fahrwerte für das Arcade-Modell. Standardwerte = Eiswagen, „ausgewogen, etwas träge“ (GDD 9).
/// Alle Werte in Metern, Sekunden und Radiant. Im Spiel über <c>VehicleTuning.tres</c> einstellbar (Aufgabe 1.6).
/// </summary>
public sealed record DriveTuning
{
    public float MaxSpeed { get; init; } = 16f;
    public float MaxReverseSpeed { get; init; } = 7f;
    public float Acceleration { get; init; } = 9f;
    public float BrakeDeceleration { get; init; } = 30f;
    public float ReverseAcceleration { get; init; } = 9f;
    /// <summary>Ausrollen ohne Gas.</summary>
    public float CoastDeceleration { get; init; } = 5f;

    /// <summary>Lenkrate bei voller Lenkung (rad/s).</summary>
    public float TurnRate { get; init; } = 2.0f;
    /// <summary>Ab diesem Tempo volle Lenkrate; darunter linear weniger (kein Drehen im Stand).</summary>
    public float FullTurnSpeed { get; init; } = 8f;

    /// <summary>Seitenhaftung: Abbau der Quergeschwindigkeit pro Sekunde (hoch = klebt).</summary>
    public float Grip { get; init; } = 18f;
    /// <summary>Im Drift: wie schnell die Fahrtrichtung der Nase folgt (1/s, niedrig = Heck bricht aus).</summary>
    public float DriftGrip { get; init; } = 2.2f;
    /// <summary>Größter Winkel zwischen Nase und Fahrtrichtung im Drift (rad), hält den Drift kontrollierbar.</summary>
    public float MaxDriftAngle { get; init; } = 0.7f;
    public float DriftTurnMultiplier { get; init; } = 1.35f;
    /// <summary>Tempoverlust pro Sekunde im Drift (Anteil der Vorwärtsgeschwindigkeit).</summary>
    public float DriftDrag { get; init; } = 0.12f;
    public float DriftMinSpeed { get; init; } = 7f;
    public float DriftMinSteer { get; init; } = 0.3f;

    /// <summary>GDD 5.1: nach 1,5 s Driften zündet beim Loslassen der Turbo.</summary>
    public float DriftChargeTime { get; init; } = 1.5f;
    public float TurboDuration { get; init; } = 2f;
    public float TurboSpeedMultiplier { get; init; } = 1.7f;
    public float TurboAccelerationMultiplier { get; init; } = 4f;

    /// <summary>Breite der Ramm-Hitbox vorne, normal und im Drift (GDD 5.1: wird breiter).</summary>
    public float RamWidth { get; init; } = 2.2f;
    public float RamWidthDrifting { get; init; } = 4.5f;

    /// <summary>Lenkung in der Luft (Anteil), z. B. nach einer Katapult-Rampe.</summary>
    public float AirControl { get; init; } = 0.15f;

    public static DriveTuning IceCreamTruck { get; } = new();

    /// <summary>
    /// Müllwagen (GDD 9: panzerhaft, sehr langsam): langsamer, zäh beim Beschleunigen, klebt auf der Straße,
    /// driftet kurz und kantig, schiebt mit breiter Front. Gleiche Werte stehen in <c>muellwagen_tuning.tres</c>.
    /// </summary>
    public static DriveTuning GarbageTruck { get; } = new()
    {
        MaxSpeed = 12.5f,
        MaxReverseSpeed = 5.5f,
        Acceleration = 6f,
        BrakeDeceleration = 24f,
        ReverseAcceleration = 6f,
        CoastDeceleration = 4f,
        TurnRate = 1.6f,
        FullTurnSpeed = 7f,
        Grip = 24f,
        DriftGrip = 2.8f,
        MaxDriftAngle = 0.55f,
        DriftTurnMultiplier = 1.25f,
        DriftDrag = 0.16f,
        DriftMinSpeed = 6f,
        DriftChargeTime = 1.5f,
        TurboDuration = 2f,
        TurboSpeedMultiplier = 1.6f,
        RamWidth = 3.2f,
        RamWidthDrifting = 5f,
    };
}
