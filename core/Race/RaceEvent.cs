using System.Numerics;

namespace ZweiAmSteuer.Core.Race;

public enum RaceEventKind : byte
{
    CountdownTick,
    Go,
    /// <summary>Gas genau beim Start: Kaltstart-Turbo.</summary>
    StartBoost,
    /// <summary>Zu früh Gas: Motor abgewürgt.</summary>
    Stalled,
    ItemGot,
    ItemUsed,
    /// <summary>Wagen getroffen (Dreher, Einfrieren, Knöllchen, Möwen …); <see cref="RaceEvent.Other"/> ist der Verursacher oder −1.</summary>
    Hit,
    /// <summary>Treffer vom Lichtschutzfaktor abgewehrt.</summary>
    Blocked,
    LapDone,
    FinalLap,
    Finished,
    Overtake,
    PerkFull,
    PerkUsed,
    SpecialReady,
    SpecialFired,
    BoxBroken,
    CastleBroken,
    GnomesCleared,
    BoostPad,
    /// <summary>Eiskugel oder Brautstrauß gelandet (Fläche).</summary>
    AreaLanded,
    Foam,
    DriftTurbo,
    /// <summary>Wagen biegt in eine Abkürzung ab.</summary>
    Shortcut,
    /// <summary>Wagen hebt ab (Kuppe, Schanze, Klappbrücke).</summary>
    Jump,
    /// <summary>In der Luft einen Trick gemacht (Drift-Taste).</summary>
    Trick,
    /// <summary>Mit Trick gelandet: Turbo.</summary>
    TrickLanded,
    /// <summary>Nach einem längeren Sprung ohne Trick gelandet.</summary>
    Landed,
    /// <summary>Von einem Geysir in die Luft geschleudert.</summary>
    Launched,
    /// <summary>Geysir bricht aus (Racer −1).</summary>
    GeyserBurst,
    /// <summary>Am Gummiding abgeprallt.</summary>
    Bounce,
    /// <summary>Klappbrücke hebt sich (Racer −1).</summary>
    BridgeOpening,
    /// <summary>Ins Hafenbecken gefallen und herausgefischt.</summary>
    Splash,
    /// <summary>Schütze hat geschossen (30.12.2026).</summary>
    ShotFired,
    /// <summary>Schuss hat einen Wagen getroffen; <see cref="RaceEvent.Other"/> ist der Schütze.</summary>
    ShotHit,
    /// <summary>Falle weggeschossen.</summary>
    TrapShot,
}

/// <summary>Was im Rennen passiert ist, für Anzeige, Töne und Tests.</summary>
public readonly record struct RaceEvent(RaceEventKind Kind, int Racer, int Other = -1, RaceItem Item = RaceItem.None, Vector2 Position = default, RaceHit Hit = RaceHit.Spin);

/// <summary>Art eines Treffers.</summary>
public enum RaceHit : byte
{
    Spin,
    Freeze,
    /// <summary>Knöllchen oder Brautstrauß: Wagen hält an.</summary>
    Stop,
    /// <summary>Möwen: Sicht weg, Sonderkarte weg.</summary>
    Blind,
    Slow,
}
