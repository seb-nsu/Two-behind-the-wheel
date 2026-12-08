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

    /// <summary>
    /// Rasenmäher-Traktor (GDD 9: langsam, sehr wendig): niedriges Höchsttempo, dreht schon im Schritttempo voll,
    /// klebt, driftet weit und lässt sich leicht abfangen. Gleiche Werte stehen in <c>traktor_tuning.tres</c>.
    /// </summary>
    public static DriveTuning LawnTractor { get; } = new()
    {
        MaxSpeed = 13.5f,
        MaxReverseSpeed = 7f,
        Acceleration = 10f,
        BrakeDeceleration = 32f,
        ReverseAcceleration = 10f,
        CoastDeceleration = 6f,
        TurnRate = 2.9f,
        FullTurnSpeed = 4f,
        Grip = 22f,
        DriftGrip = 2.6f,
        MaxDriftAngle = 0.8f,
        DriftTurnMultiplier = 1.4f,
        DriftDrag = 0.12f,
        DriftMinSpeed = 5.5f,
        DriftChargeTime = 1.3f,
        TurboDuration = 2f,
        TurboSpeedMultiplier = 1.7f,
        RamWidth = 2.4f,
        RamWidthDrifting = 4.4f,
    };

    /// <summary>
    /// Hochzeitslimousine (GDD 9: lang, schwer zu lenken): hohe Spitze, lenkt erst bei Tempo voll und träge,
    /// rutscht weich (wenig Haftung) und driftet lang. Gleiche Werte stehen in <c>limousine_tuning.tres</c>.
    /// </summary>
    public static DriveTuning WeddingLimo { get; } = new()
    {
        MaxSpeed = 19f,
        MaxReverseSpeed = 6f,
        Acceleration = 8.5f,
        BrakeDeceleration = 26f,
        ReverseAcceleration = 7f,
        CoastDeceleration = 4f,
        TurnRate = 1.65f,
        FullTurnSpeed = 9f,
        Grip = 15f,
        DriftGrip = 1.7f,
        MaxDriftAngle = 0.8f,
        DriftTurnMultiplier = 1.4f,
        DriftDrag = 0.1f,
        DriftMinSpeed = 8f,
        DriftChargeTime = 1.6f,
        TurboDuration = 2f,
        TurboSpeedMultiplier = 1.75f,
        RamWidth = 2.1f,
        RamWidthDrifting = 4.6f,
    };

    /// <summary>
    /// Fahrschulwagen (GDD 9: brav, präzise): mittleres Tempo, zieht sauber an, lenkt genau und schon langsam voll, klebt,
    /// bremst am stärksten von allen (Doppelpedal) und driftet nur widerwillig. Gleiche Werte stehen in <c>fahrschule_tuning.tres</c>.
    /// </summary>
    public static DriveTuning DrivingSchool { get; } = new()
    {
        MaxSpeed = 15.5f,
        MaxReverseSpeed = 7f,
        Acceleration = 10f,
        BrakeDeceleration = 36f,
        ReverseAcceleration = 9f,
        CoastDeceleration = 5.5f,
        TurnRate = 2.3f,
        FullTurnSpeed = 6f,
        Grip = 24f,
        DriftGrip = 3f,
        MaxDriftAngle = 0.6f,
        DriftTurnMultiplier = 1.3f,
        DriftDrag = 0.14f,
        DriftMinSpeed = 7.5f,
        DriftChargeTime = 1.6f,
        TurboDuration = 2f,
        TurboSpeedMultiplier = 1.65f,
        RamWidth = 2.1f,
        RamWidthDrifting = 4.3f,
    };

    /// <summary>
    /// Pizza-Roller mit Beiwagen (GDD 9: schnell, kippt leicht): höchste Spitze, zieht kräftig an, lenkt flink, hat aber
    /// wenig Haftung und bricht schnell aus. Gleiche Werte stehen in <c>pizzaroller_tuning.tres</c>.
    /// </summary>
    public static DriveTuning PizzaScooter { get; } = new()
    {
        MaxSpeed = 20.5f,
        MaxReverseSpeed = 6f,
        Acceleration = 13f,
        BrakeDeceleration = 30f,
        ReverseAcceleration = 9f,
        CoastDeceleration = 5f,
        TurnRate = 2.5f,
        FullTurnSpeed = 6f,
        Grip = 12f,
        DriftGrip = 1.9f,
        MaxDriftAngle = 0.85f,
        DriftTurnMultiplier = 1.45f,
        DriftDrag = 0.1f,
        DriftMinSpeed = 7f,
        DriftChargeTime = 1.3f,
        TurboDuration = 2f,
        TurboSpeedMultiplier = 1.7f,
        RamWidth = 1.8f,
        RamWidthDrifting = 4f,
    };

    /// <summary>
    /// Feuerwehr-Oldtimer (GDD 9: mittel, starke Bremse): Tempo wie der Eiswagen, etwas zäher beim Anfahren, bremst fast
    /// doppelt so hart und klebt. Gleiche Werte stehen in <c>feuerwehr_tuning.tres</c>.
    /// </summary>
    public static DriveTuning FireEngine { get; } = new()
    {
        MaxSpeed = 16f,
        MaxReverseSpeed = 7f,
        Acceleration = 8f,
        BrakeDeceleration = 52f,
        ReverseAcceleration = 8f,
        CoastDeceleration = 5f,
        TurnRate = 1.9f,
        FullTurnSpeed = 7f,
        Grip = 21f,
        DriftGrip = 2.4f,
        MaxDriftAngle = 0.65f,
        DriftTurnMultiplier = 1.3f,
        DriftDrag = 0.13f,
        DriftMinSpeed = 7f,
        DriftChargeTime = 1.5f,
        TurboDuration = 2f,
        TurboSpeedMultiplier = 1.65f,
        RamWidth = 2.8f,
        RamWidthDrifting = 4.8f,
    };
}
