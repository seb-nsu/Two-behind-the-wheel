using System.Numerics;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Race;

/// <summary>
/// Steuerung eines Rennwagens in einem Tick. <see cref="Aim"/> ist die Wurfrichtung des Schützen in der Welt (X, Z);
/// null = nach vorn, nach hinten gezielt legt Fallen hinter den Wagen. Tasten werden gehalten übergeben, die Simulation
/// erkennt das Drücken selbst.
/// </summary>
public readonly record struct RaceControls(DriverControls Drive, Vector2 Aim, bool UseItem, bool FireSpecial, bool Perk, bool Fire = false);

/// <summary>Ein Wagen im Rennen. Zustand für Anzeige und Tests; ändern darf ihn nur <see cref="RaceSimulation"/>.</summary>
public sealed class Racer
{
    internal Racer(int index, RaceVehicleSpec spec, bool human)
    {
        Index = index;
        Spec = spec;
        IsHuman = human;
        Model = new ArcadeDriveModel(spec.Tuning);
        NormalTuning = spec.Tuning;
        // Eiswagen auf Sand (Heimvorteil): Drift ohne Tempoverlust, Turbo in halber Zeit geladen.
        HomeTuning = spec.Perk == HomePerk.SandDrift
            ? spec.Tuning with { DriftDrag = 0f, DriftChargeTime = spec.Tuning.DriftChargeTime * 0.5f }
            : spec.Tuning;
        // Auf Sand rutschen die Reifen: weniger Haftung (Wagen schieben in Kurven nach außen), mehr Bremsen beim Rollen.
        SandTuning = spec.Tuning with
        {
            Grip = spec.Tuning.Grip * SandGrip,
            CoastDeceleration = spec.Tuning.CoastDeceleration * 2f,
        };
    }

    /// <summary>Anteil der Haftung, der auf Sand bleibt (für fremde Wagen).</summary>
    public const float SandGrip = 0.55f;

    public int Index { get; }
    public RaceVehicleSpec Spec { get; }
    public bool IsHuman { get; }
    public ArcadeDriveModel Model { get; }
    internal DriveTuning NormalTuning { get; }
    internal DriveTuning HomeTuning { get; }
    internal DriveTuning SandTuning { get; }

    public Vector2 Position { get; internal set; }
    public float Heading => Model.Heading;
    public Vector2 Velocity => Model.Velocity;
    public float Radius => Spec.Radius;

    /// <summary>Fortschritt in der Runde (Meter) und seitlicher Versatz zur Mittellinie.</summary>
    public float S { get; internal set; }
    public float Lateral { get; internal set; }
    internal int Hint { get; set; } = -1;

    /// <summary>Index der Abkürzung, auf der der Wagen gerade fährt, sonst −1.</summary>
    public int Shortcut { get; internal set; } = -1;
    public bool OnShortcut => Shortcut >= 0;

    /// <summary>Aktuelle Runde ab 1; 0 vor der Startlinie.</summary>
    public int Lap { get; internal set; }
    internal bool PassedFirstThird { get; set; } = true;
    internal bool PassedSecondThird { get; set; } = true;

    /// <summary>Gesamtfortschritt in Metern (für die Platzierung).</summary>
    public float Progress { get; internal set; }
    public int Place { get; internal set; }
    public bool Finished { get; internal set; }
    public float FinishTime { get; internal set; }
    public float LapStartTime { get; internal set; }
    public float BestLap { get; internal set; }

    public TrackSurface Surface { get; internal set; }
    public bool OnHomeSurface => Spec.IsHomeSurface(Surface);

    public RaceItem Item { get; internal set; }
    /// <summary>Restliche Turbos beim Espresso.</summary>
    public int ItemCharges { get; internal set; }
    /// <summary>Glücksrad dreht noch (Sekunden), so lange ist die Karte nicht nutzbar.</summary>
    public float ItemRoll { get; internal set; }

    /// <summary>Ladung der Sonderwaffe 0..1 (GDD 4.3: über Zusammenspiel, nicht über Zeit).</summary>
    public float SpecialCharge { get; internal set; }
    /// <summary>Anzeige des Heimvorteils 0..1, z. B. Grasfangkorb des Mähers.</summary>
    public float PerkMeter { get; internal set; }

    public float SpinTime { get; internal set; }
    public float FreezeTime { get; internal set; }
    public float StopTime { get; internal set; }
    public float BlindTime { get; internal set; }
    public float SlowTime { get; internal set; }
    internal float SlowFactor { get; set; } = 1f;
    public float ShieldTime { get; internal set; }
    /// <summary>Dreht sich nur fürs Bild (Dreher), die Fahrtrichtung bleibt.</summary>
    public float VisualSpin { get; internal set; }
    /// <summary>Tempo-Faktor aus Boden, Heimvorteil, Windschatten (für Anzeige und Tests).</summary>
    public float SpeedFactor { get; internal set; } = 1f;

    public bool Disabled => SpinTime > 0f || FreezeTime > 0f || StopTime > 0f;

    /// <summary>Schüsse im Magazin des Turms (nur wenn <see cref="RaceSimulation.ShotsEnabled"/>).</summary>
    public int Ammo { get; internal set; } = RaceSimulation.ShotMagazine;
    /// <summary>Restzeit des Nachladens (0 = schussbereit).</summary>
    public float ReloadTime { get; internal set; }
    /// <summary>Schlingern durch Schusstreffer 0..1, bei 1 dreht sich der Wagen.</summary>
    public float Wobble { get; internal set; }
    /// <summary>Treffer, die der Schütze dieses Wagens gelandet hat (Ergebnis).</summary>
    public int ShotHits { get; internal set; }
    internal float ShotCooldown { get; set; }
    internal float WobbleGrace { get; set; }

    internal float ThrottleHeld { get; set; }
    internal float BoostPadCooldown { get; set; }
    internal bool PrevItem { get; set; }
    internal bool PrevSpecial { get; set; }
    internal bool PrevPerk { get; set; }
    internal bool WasDrifting { get; set; }
    internal float DriftTimeAtRelease { get; set; }

    public Vector2 Forward => Model.Forward;

    /// <summary>Höhe des Wagens über null (Unterkante), aus Streckenprofil, Schanzen und Sprüngen (Umsetzungsplan 5.16).</summary>
    public float Height { get; internal set; }
    /// <summary>Höhe des Bodens unter dem Wagen.</summary>
    public float Ground { get; internal set; }
    /// <summary>Senkrechtes Tempo (m/s, positiv = hoch).</summary>
    public float VerticalSpeed { get; internal set; }
    /// <summary>In der Luft (nach Kuppe, Schanze, Geysir oder Klappbrücke).</summary>
    public bool Airborne { get; internal set; }
    /// <summary>Sekunden seit dem Abheben.</summary>
    public float AirTime { get; internal set; }
    /// <summary>In der Luft einen Trick gemacht (Drift-Taste): Landung gibt Turbo.</summary>
    public bool Trick { get; internal set; }
    /// <summary>Wie oft der Wagen in diesem Rennen ins Wasser gefallen ist (Klappbrücke).</summary>
    public int Splashes { get; internal set; }
    /// <summary>Wie oft der Wagen abgehoben hat (Statistik, Bot-Tests).</summary>
    public int Jumps { get; internal set; }
    internal bool PrevDrift { get; set; }
}
