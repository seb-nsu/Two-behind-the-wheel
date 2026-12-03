namespace ZweiAmSteuer.Core.Vehicle;

/// <summary>
/// Fahrwerte für das Arcade-Modell. Standardwerte = Eiswagen, „ausgewogen, etwas träge“ (GDD 9).
/// Alle Werte in Metern, Sekunden und Radiant. Im Spiel über <c>VehicleTuning.tres</c> einstellbar (Aufgabe 1.6).
/// </summary>
public sealed record DriveTuning
{
    public float MaxSpeed { get; init; } = 18f;
    public float MaxReverseSpeed { get; init; } = 7f;
    public float Acceleration { get; init; } = 14f;
    public float BrakeDeceleration { get; init; } = 30f;
    public float ReverseAcceleration { get; init; } = 9f;
    /// <summary>Ausrollen ohne Gas.</summary>
    public float CoastDeceleration { get; init; } = 5f;

    /// <summary>Lenkrate bei voller Lenkung (rad/s).</summary>
    public float TurnRate { get; init; } = 2.6f;
    /// <summary>Ab diesem Tempo volle Lenkrate; darunter linear weniger (kein Drehen im Stand).</summary>
    public float FullTurnSpeed { get; init; } = 6f;

    /// <summary>Seitenhaftung: Abbau der Quergeschwindigkeit pro Sekunde (hoch = klebt).</summary>
    public float Grip { get; init; } = 30f;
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
    public float TurboSpeedMultiplier { get; init; } = 1.45f;
    public float TurboAccelerationMultiplier { get; init; } = 2.5f;

    /// <summary>Breite der Ramm-Hitbox vorne, normal und im Drift (GDD 5.1: wird breiter).</summary>
    public float RamWidth { get; init; } = 2.2f;
    public float RamWidthDrifting { get; init; } = 4.5f;

    /// <summary>Lenkung in der Luft (Anteil), z. B. nach einer Katapult-Rampe.</summary>
    public float AirControl { get; init; } = 0.15f;

    public static DriveTuning IceCreamTruck { get; } = new();
}
