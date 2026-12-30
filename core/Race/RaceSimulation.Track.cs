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
    /// <summary>Ort auf der Strecke (Meter) und seitlicher Versatz.</summary>
    public float S { get; internal init; }
    public float Lateral { get; internal init; }
    internal float Phase { get; init; }
    /// <summary>Länge der Sonnencreme-Spur in Fahrtrichtung.</summary>
    internal float Length { get; init; }
    /// <summary>Steht auf dieser Abkürzung (−1 = Hauptstrecke); <see cref="Along"/> ist dann der Weg darauf.</summary>
    public int Shortcut { get; internal init; } = -1;
    internal float Along { get; init; }
    /// <summary>Höhe des Bodens, auf dem es steht.</summary>
    public float Height { get; internal set; }
    /// <summary>Schwenkarm: Richtung in der Welt (Gier wie beim Wagen). Klappbrücke: Winkel der Klappen (Radiant, 0 = zu).</summary>
    public float Angle { get; internal set; }
    /// <summary>Länge des Schwenkarms bzw. einer Brückenklappe.</summary>
    public float Reach { get; internal init; }
    /// <summary>Geysir: Vorwarnung 0..1 (blubbert), Klappbrücke: Warnlicht 0..1 kurz vor dem Heben.</summary>
    public float Warning { get; internal set; }
    /// <summary>Geysir bricht gerade aus.</summary>
    public bool Erupting { get; internal set; }
    /// <summary>Seite des Schwenkarm-Drehpunkts (+1 rechts, −1 links).</summary>
    internal int Side { get; init; }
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
                case TrackFeatureKind.Ramp:
                    // Schanzen stecken im Boden (RaceTrack.RampAt); das Objekt dient nur der Anzeige.
                    _objects.Add(new TrackObject { Kind = f.Kind, S = s, Lateral = f.Lateral, Position = Track.ToWorld(s + RaceTrack.RampLength / 2f, f.Lateral), Radius = f.Size, Length = RaceTrack.RampLength, Height = Track.HeightAt(s) });
                    break;
                case TrackFeatureKind.Sweeper:
                {
                    int side = f.Lateral >= 0f ? 1 : -1;
                    float lat = side * (Track.HalfWidth + 1f);
                    _objects.Add(new TrackObject
                    {
                        Kind = f.Kind, S = s, Lateral = lat, Position = Track.ToWorld(s, lat), Radius = 0.6f, Side = side,
                        Reach = f.Size > 0f ? f.Size : Track.HalfWidth, Phase = _objects.Count * 1.3f, Height = Track.HeightAt(s),
                    });
                    break;
                }
                case TrackFeatureKind.Drawbridge:
                    _objects.Add(new TrackObject
                    {
                        Kind = f.Kind, S = s, Lateral = 0f, Position = Track.ToWorld(s, 0f), Radius = Track.HalfWidth,
                        Reach = f.Size > 0f ? f.Size : DrawbridgeLeaf, Height = Track.HeightAt(s),
                    });
                    break;
                default:
                    _objects.Add(new TrackObject
                    {
                        Kind = f.Kind, S = s, Lateral = f.Lateral, Position = Track.ToWorld(s, f.Lateral),
                        Radius = f.Size > 0f ? f.Size : 1.6f, Phase = _objects.Count * 2.3f, Height = Track.HeightAt(s),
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
                    Radius = size, Shortcut = k, Along = along, Height = ShortcutHeight(sc, along),
                });
            }
        }
        // Schon im Countdown an der richtigen Stelle.
        foreach (var o in _objects) PoseObject(o);
    }

    private void StepTrackObjects(float dt)
    {
        foreach (var o in _objects)
        {
            if (o.Cooldown > 0f) o.Cooldown = MathF.Max(0f, o.Cooldown - dt);
            if (o.Kind == TrackFeatureKind.Crab && o.Active)
                PoseObject(o);
            else if (o.Kind is TrackFeatureKind.Bumper or TrackFeatureKind.Geyser or TrackFeatureKind.Sweeper or TrackFeatureKind.Drawbridge)
            {
                StepFunObject(o, dt);
                continue;
            }
            else if (o.Kind == TrackFeatureKind.Ramp) continue;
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
            if (ahead < 0f || ahead > o.Length || MathF.Abs(r.Lateral - o.Lateral) > o.Radius || r.BoostPadCooldown > 0f || r.Airborne || r.OnShortcut) return;
            r.BoostPadCooldown = 1f;
            r.Model.StartTurbo(0.9f);
            Raise(RaceEventKind.BoostPad, r.Index, pos: o.Position);
            return;
        }
        float min = o.Radius + r.Radius;
        if (Vector2.DistanceSquared(o.Position, r.Position) > min * min) return;
        // Wer hoch genug fliegt, springt über Sandburgen und Krabben; Kühlboxen schweben und lassen sich auch im Sprung greifen.
        float above = r.Height - o.Height;
        if (above > (o.Kind == TrackFeatureKind.ItemRow ? 3f : 1.1f) || above < -2.5f) return;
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
                // Volle Ladung nur im Hafen: Mit 0,15 überall war er auch im Kleingarten Favorit (39 %, Bot-Rennen 30.12.2026).
                if (r.Spec.Perk == HomePerk.ScrapCrusher) { AddCharge(r, Track.Id == r.Spec.HomeTrack ? 0.15f : 0.06f); return; }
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
