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
