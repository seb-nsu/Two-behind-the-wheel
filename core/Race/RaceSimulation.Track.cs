using System;
using System.Collections.Generic;
using System.Numerics;

namespace ZweiAmSteuer.Core.Race;

/// <summary>Laufender Zustand eines Dings auf der Strecke (Kühlbox, Sandburg, Krabbe, Sonnencreme-Spur).</summary>
public sealed class TrackObject
{
    public TrackFeatureKind Kind { get; internal init; }
    public Vector2 Position { get; internal set; }
    public float Radius { get; internal init; }
    /// <summary>Bis wann es wieder da ist (Kühlbox, Sandburg) bzw. betäubt ist (Krabbe).</summary>
    public float Cooldown { get; internal set; }
    public bool Active => Cooldown <= 0f;
    internal float S { get; init; }
    internal float Lateral { get; init; }
    internal float Phase { get; init; }
    /// <summary>Länge der Sonnencreme-Spur in Fahrtrichtung.</summary>
    internal float Length { get; init; }
    /// <summary>Steht auf dieser Abkürzung (−1 = Hauptstrecke); <see cref="Along"/> ist dann der Weg darauf.</summary>
    public int Shortcut { get; internal init; } = -1;
    internal float Along { get; init; }
}

public sealed partial class RaceSimulation
{
    public const float BoxRespawn = 3f;
    public const float CastleRespawn = 18f;
    public const float ItemRollTime = 1.0f;

    private readonly List<TrackObject> _objects = new();

    public IReadOnlyList<TrackObject> Objects => _objects;

    private void InitTrackObjects()
    {
        float L = Track.Length;
        int crab = 0;
        foreach (var f in Track.Features)
        {
            float s = f.At * L;
            switch (f.Kind)
            {
                case TrackFeatureKind.ItemRow:
                {
                    // Vier Kühlboxen quer über die Strecke.
                    for (int k = 0; k < 4; k++)
                    {
                        float lat = (-0.6f + 0.4f * k) * Track.HalfWidth;
                        _objects.Add(new TrackObject { Kind = f.Kind, S = s, Lateral = lat, Position = Track.ToWorld(s, lat), Radius = 1.2f });
                    }
                    break;
                }
                case TrackFeatureKind.Crab:
                    _objects.Add(new TrackObject { Kind = f.Kind, S = s, Lateral = 0f, Position = Track.ToWorld(s, 0f), Radius = 1.0f, Phase = crab++ * 1.7f });
                    break;
                case TrackFeatureKind.BoostPad:
                    _objects.Add(new TrackObject
                    {
                        Kind = f.Kind, S = s, Lateral = f.Lateral, Position = Track.ToWorld(s + 4f, f.Lateral),
                        Radius = f.Size > 0f ? f.Size : 3f, Length = 8f,
                    });
                    break;
                default:
                    _objects.Add(new TrackObject
                    {
                        Kind = f.Kind, S = s, Lateral = f.Lateral, Position = Track.ToWorld(s, f.Lateral),
                        Radius = f.Size > 0f ? f.Size : 1.6f,
                    });
                    break;
            }
        }
        for (int k = 0; k < Track.Shortcuts.Count; k++)
        {
            var sc = Track.Shortcuts[k];
            foreach (var (at, lat, size) in sc.Blocks)
            {
                float along = at * sc.Length;
                _objects.Add(new TrackObject
                {
                    Kind = TrackFeatureKind.SandCastle, S = sc.MainS(along), Lateral = lat, Position = sc.ToWorld(along, lat),
                    Radius = size, Shortcut = k, Along = along,
                });
            }
        }
    }

    private void StepTrackObjects(float dt)
    {
        foreach (var o in _objects)
        {
            if (o.Cooldown > 0f) o.Cooldown = MathF.Max(0f, o.Cooldown - dt);
            if (o.Kind == TrackFeatureKind.Crab && o.Active)
            {
                // Krabbe läuft seitwärts quer über die Strecke hin und her.
                float lat = MathF.Sin(Time * 0.9f + o.Phase) * Track.HalfWidth * 0.8f;
                o.Position = Track.ToWorld(o.S, lat);
            }
            foreach (var r in _racers)
            {
                if (!o.Active) break;
                Touch(o, r);
            }
        }
    }

    private void Touch(TrackObject o, Racer r)
    {
        if (o.Kind == TrackFeatureKind.BoostPad)
        {
            float ahead = Track.Delta(o.S, r.S);
            if (ahead < 0f || ahead > o.Length || MathF.Abs(r.Lateral - o.Lateral) > o.Radius || r.BoostPadCooldown > 0f) return;
            r.BoostPadCooldown = 1f;
            r.Model.StartTurbo(0.9f);
            Raise(RaceEventKind.BoostPad, r.Index, pos: o.Position);
            return;
        }
        float min = o.Radius + r.Radius;
        if (Vector2.DistanceSquared(o.Position, r.Position) > min * min) return;
        switch (o.Kind)
        {
            case TrackFeatureKind.ItemRow:
                o.Cooldown = BoxRespawn;
                Raise(RaceEventKind.BoxBroken, r.Index, pos: o.Position);
                if (r.Item != RaceItem.None) return;
                r.Item = ItemRoulette.Roll(_rng, r.Place, _racers.Count);
                r.ItemCharges = r.Item == RaceItem.Espresso ? 3 : 1;
                r.ItemRoll = ItemRollTime;
                Raise(RaceEventKind.ItemGot, r.Index, item: r.Item);
                break;
            case TrackFeatureKind.SandCastle:
                o.Cooldown = CastleRespawn;
                Raise(RaceEventKind.CastleBroken, r.Index, pos: o.Position);
                if (r.Spec.Perk == HomePerk.ScrapCrusher) { AddCharge(r, 0.15f); return; }
                if (r.Model.IsTurbo || r.ShieldTime > 0f) return;
                r.Model.Velocity *= 0.4f;
                r.Model.CancelDrift();
                break;
            case TrackFeatureKind.Crab:
                if (r.Spec.Perk == HomePerk.ScrapCrusher || r.ShieldTime > 0f)
                {
                    o.Cooldown = 4f; // weggeschubst, braucht eine Weile
                    return;
                }
                o.Cooldown = 1.5f;
                Hit(r, RaceHit.Spin, 0.8f, null);
                break;
        }
    }
}
