using System;
using System.Collections.Generic;
using System.Numerics;
using ZweiAmSteuer.Core.Input;

namespace ZweiAmSteuer.Core.Run;

/// <summary>Die drei Pings (GDD 4, „Kommunikation“; gebaut 11.12.2026).</summary>
public enum PingKind : byte
{
    None = 0,
    /// <summary>„Hier lang!“: Pfeil, Ziel vorn bzw. dort, wohin der Schütze zielt.</summary>
    Here = 1,
    /// <summary>„Achtung!“: Gefahr an der Stelle.</summary>
    Danger = 2,
    /// <summary>„Tanken!“: Sprit wird knapp, zum nächsten Kanister.</summary>
    Fuel = 3,
}

/// <summary>Ein Ping: wer, welcher, wo, wie alt.</summary>
public readonly record struct Ping(int Player, PingKind Kind, Vector2 Pos, float Age);

/// <summary>
/// Pings für Spieler ohne Sprachchat (GDD 4): je Knopfdruck ein Symbol über dem Wagen und eine Marke auf der Minikarte.
/// Je Spieler steht höchstens ein Ping; ein neuer ersetzt den alten. Eine kurze Sperre verhindert Dauerfeuer.
/// Online entscheidet der Host und schickt jeden Ping als Ereignis an den Gast.
/// </summary>
public sealed class PingBoard
{
    public const int Players = 2;
    /// <summary>So lange steht ein Ping (Sekunden).</summary>
    public const float Lifetime = 4f;
    /// <summary>Sperre je Spieler zwischen zwei Pings (Sekunden).</summary>
    public const float Cooldown = 0.6f;

    private readonly Ping?[] _pings = new Ping?[Players];
    private readonly float[] _cooldown = new float[Players];

    /// <summary>Zählt jeden angenommenen Ping (Anzeige spielt Ton und Wackeln, wenn er steigt).</summary>
    public int Seq { get; private set; }

    /// <summary>Ping setzen. False, wenn der Spieler gesperrt ist oder die Werte ungültig sind.</summary>
    public bool Add(int player, PingKind kind, Vector2 pos)
    {
        if (player < 0 || player >= Players || kind == PingKind.None || !float.IsFinite(pos.X) || !float.IsFinite(pos.Y)) return false;
        if (_cooldown[player] > 0f) return false;
        _pings[player] = new Ping(player, kind, pos, 0f);
        _cooldown[player] = Cooldown;
        Seq++;
        return true;
    }

    /// <summary>Gast: Ping vom Host übernehmen (ohne Sperre, der Host hat schon gefiltert).</summary>
    public void Apply(int player, PingKind kind, Vector2 pos)
    {
        if (player < 0 || player >= Players || kind == PingKind.None) return;
        _pings[player] = new Ping(player, kind, pos, 0f);
        Seq++;
    }

    public void Tick(float dt)
    {
        for (int p = 0; p < Players; p++)
        {
            _cooldown[p] = MathF.Max(0f, _cooldown[p] - dt);
            if (_pings[p] is not { } g) continue;
            float age = g.Age + dt;
            _pings[p] = age >= Lifetime ? null : g with { Age = age };
        }
    }

    /// <summary>Aktive Pings (höchstens einer je Spieler).</summary>
    public IEnumerable<Ping> Active
    {
        get
        {
            foreach (var p in _pings)
                if (p is { } g) yield return g;
        }
    }

    /// <summary>Ping eines Spielers oder null.</summary>
    public Ping? Of(int player) => player >= 0 && player < Players ? _pings[player] : null;

    public void Clear()
    {
        Array.Clear(_pings);
        Array.Clear(_cooldown);
    }

    /// <summary>
    /// Wohin der Ping zeigt: Der Schütze markiert seinen Zielpunkt; der Fahrer hat keinen und markiert die Stelle
    /// <paramref name="ahead"/> Meter vor dem Wagen. „Tanken“ zeigt auf den nächsten Kanister, falls es einen gibt.
    /// </summary>
    public static Vector2 Target(PingKind kind, bool gunner, Vector2 aim, Vector2 vehicle, Vector2 forward, Vector2? nearestFuel, float ahead = 22f)
    {
        if (kind == PingKind.Fuel && nearestFuel is { } fuel) return fuel;
        if (gunner && float.IsFinite(aim.X) && float.IsFinite(aim.Y)) return aim;
        return vehicle + (forward.LengthSquared() > 1e-6f ? Vector2.Normalize(forward) : -Vector2.UnitY) * ahead;
    }
}

/// <summary>Welche Taste welchen Ping auslöst.</summary>
public static class PingInput
{
    public static PingKind Kind(InputButtons b) =>
        (b & InputButtons.Ping) != 0 ? PingKind.Here
        : (b & InputButtons.PingDanger) != 0 ? PingKind.Danger
        : (b & InputButtons.PingFuel) != 0 ? PingKind.Fuel
        : PingKind.None;

    /// <summary>Ping, dessen Taste in diesem Tick neu gedrückt wurde (Flanke), sonst None.</summary>
    public static PingKind Pressed(InputButtons now, InputButtons before) => Kind(now & ~before);
}
