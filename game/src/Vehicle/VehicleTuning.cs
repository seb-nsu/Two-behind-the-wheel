using Godot;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Vehicle;

/// <summary>
/// Fahrwerte als Godot-Resource, damit Sebastian sie im Inspektor einstellen kann (Aufgabe 1.6).
/// Datei: <c>res://data/vehicles/eiswagen_tuning.tres</c>. Im laufenden Spiel lädt <c>F3</c> die gespeicherte Datei neu.
/// </summary>
[GlobalClass]
public partial class VehicleTuning : Resource
{
    [ExportGroup("Tempo (m/s)")]
    [Export] public float MaxSpeed { get; set; } = 18f;
    [Export] public float MaxReverseSpeed { get; set; } = 7f;
    [Export] public float Acceleration { get; set; } = 14f;
    [Export] public float BrakeDeceleration { get; set; } = 30f;
    [Export] public float ReverseAcceleration { get; set; } = 9f;
    [Export] public float CoastDeceleration { get; set; } = 5f;

    [ExportGroup("Lenkung und Haftung")]
    [Export] public float TurnRate { get; set; } = 2.6f;
    [Export] public float FullTurnSpeed { get; set; } = 6f;
    [Export] public float Grip { get; set; } = 30f;
    [Export] public float AirControl { get; set; } = 0.15f;

    [ExportGroup("Drift")]
    [Export] public float DriftGrip { get; set; } = 2.2f;
    [Export(PropertyHint.Range, "0.1,1.4,0.05")] public float MaxDriftAngle { get; set; } = 0.7f;
    [Export] public float DriftTurnMultiplier { get; set; } = 1.35f;
    [Export] public float DriftDrag { get; set; } = 0.12f;
    [Export] public float DriftMinSpeed { get; set; } = 7f;
    [Export(PropertyHint.Range, "0,1,0.05")] public float DriftMinSteer { get; set; } = 0.3f;

    [ExportGroup("Turbo (GDD 5.1)")]
    [Export] public float DriftChargeTime { get; set; } = 1.5f;
    [Export] public float TurboDuration { get; set; } = 2f;
    [Export] public float TurboSpeedMultiplier { get; set; } = 1.45f;
    [Export] public float TurboAccelerationMultiplier { get; set; } = 2.5f;

    [ExportGroup("Rammen")]
    [Export] public float RamWidth { get; set; } = 2.2f;
    [Export] public float RamWidthDrifting { get; set; } = 4.5f;
    /// <summary>Wie stark Ramm-Treffer Puppen wegschleudern (Anteil des Fahrzeugtempos).</summary>
    [Export] public float RamKnockback { get; set; } = 1.1f;

    public DriveTuning ToCore() => new()
    {
        MaxSpeed = MaxSpeed,
        MaxReverseSpeed = MaxReverseSpeed,
        Acceleration = Acceleration,
        BrakeDeceleration = BrakeDeceleration,
        ReverseAcceleration = ReverseAcceleration,
        CoastDeceleration = CoastDeceleration,
        TurnRate = TurnRate,
        FullTurnSpeed = FullTurnSpeed,
        Grip = Grip,
        AirControl = AirControl,
        DriftGrip = DriftGrip,
        MaxDriftAngle = MaxDriftAngle,
        DriftTurnMultiplier = DriftTurnMultiplier,
        DriftDrag = DriftDrag,
        DriftMinSpeed = DriftMinSpeed,
        DriftMinSteer = DriftMinSteer,
        DriftChargeTime = DriftChargeTime,
        TurboDuration = TurboDuration,
        TurboSpeedMultiplier = TurboSpeedMultiplier,
        TurboAccelerationMultiplier = TurboAccelerationMultiplier,
        RamWidth = RamWidth,
        RamWidthDrifting = RamWidthDrifting,
    };
}
