using System;
using System.Collections.Generic;
using System.Numerics;

namespace ZweiAmSteuer.Core.Race;

public enum ProjectileKind : byte
{
    FizzBomb,
    Gulls,
    Ticket,
    IceBall,
    HayRoller,
    PressBlock,
    Frisbee,
    Bouquet,
}

/// <summary>Fliegendes Ding im Rennen (Sonderkarte oder Sonderwaffe).</summary>
public sealed class RaceProjectile
{
    /// <summary>Nummer im Netz (0 = noch nicht verschickt).</summary>
    internal ushort NetId { get; set; }
    public ProjectileKind Kind { get; internal init; }
    public Vector2 Position { get; internal set; }
    public Vector2 Velocity { get; internal set; }
    public float Life { get; internal set; }
    public float Radius { get; internal init; }
    public int Owner { get; internal init; }
    public int Target { get; internal init; } = -1;
    internal int Bounces { get; set; }
    internal int Hint { get; set; } = -1;
    internal ulong HitMask { get; set; }
    /// <summary>Bogenwurf: Start, Ziel und Flugzeit; <see cref="Height"/> für die Anzeige.</summary>
    internal Vector2 From { get; init; }
    internal Vector2 To { get; init; }
    internal float FlightTotal { get; init; }
    internal float Flight { get; set; }
    public bool IsLob => FlightTotal > 0f;
    /// <summary>Höhe des Bodens unter dem Wurf (Strecken mit Höhe, Umsetzungsplan 5.16).</summary>
    public float Base { get; internal set; }
    internal bool Started { get; set; }
    public float Height => Base + (IsLob ? 4f * 7f * (Flight / FlightTotal) * (1f - Flight / FlightTotal) : 0.8f);
}

public enum TrapKind : byte
{
    Cream,
    Gnomes,
}

/// <summary>Falle auf der Strecke (Sahne-Klecks, Zwergen-Baustelle).</summary>
public sealed class RaceTrap
{
    /// <summary>Nummer im Netz (0 = noch nicht verschickt).</summary>
    internal ushort NetId { get; set; }
    public TrapKind Kind { get; internal init; }
    public Vector2 Position { get; internal init; }
    public float Radius { get; internal init; }
    public float Life { get; internal set; }
    public int Owner { get; internal init; }
    internal float Arm { get; set; } = 0.6f;
    /// <summary>Höhe des Bodens, auf dem die Falle liegt.</summary>
    public float Height { get; internal set; }
}

public sealed partial class RaceSimulation
{
    public const float CreamRadius = 1.6f, GnomeCrewRadius = 3.2f;

    private readonly List<RaceProjectile> _projectiles = new();
    private readonly List<RaceTrap> _traps = new();

    public IReadOnlyList<RaceProjectile> Projectiles => _projectiles;
    public IReadOnlyList<RaceTrap> Traps => _traps;

    /// <summary>Wurfrichtung: gezielt, sonst nach vorn.</summary>
    private static Vector2 AimDir(Racer r, Vector2 aim) =>
        aim.LengthSquared() > 0.01f ? Vector2.Normalize(aim) : r.Forward;

    private static bool AimsBack(Racer r, Vector2 aim) =>
        aim.LengthSquared() > 0.01f && Vector2.Dot(Vector2.Normalize(aim), r.Forward) < -0.3f;

    private void UseItem(Racer r, Vector2 aim)
    {
        if (r.Item == RaceItem.None || r.ItemRoll > 0f) return;
        var item = r.Item;
        var dir = AimDir(r, aim);
        bool back = AimsBack(r, aim);
        switch (item)
        {
            case RaceItem.Espresso:
                r.Model.StartTurbo(1.1f);
                r.ItemCharges--;
                break;
            case RaceItem.Cream:
                _traps.Add(new RaceTrap
                {
                    Kind = TrapKind.Cream, Radius = CreamRadius, Life = 45f, Owner = r.Index,
                    Position = back || aim.LengthSquared() <= 0.01f ? r.Position - r.Forward * (r.Radius + 2.5f) : r.Position + dir * 16f,
                });
                break;
            case RaceItem.GnomeCrew:
                _traps.Add(new RaceTrap
                {
                    Kind = TrapKind.Gnomes, Radius = GnomeCrewRadius, Life = 16f, Owner = r.Index,
                    Position = back || aim.LengthSquared() <= 0.01f ? r.Position - r.Forward * (r.Radius + 4f) : r.Position + dir * 18f,
                });
                break;
            case RaceItem.FizzBomb:
                _projectiles.Add(new RaceProjectile
                {
                    Kind = ProjectileKind.FizzBomb, Position = r.Position + dir * (r.Radius + 1.2f),
                    Velocity = dir * (40f + MathF.Max(0f, Vector2.Dot(r.Velocity, dir))), Life = 3f, Radius = 0.9f,
                    Owner = r.Index, Bounces = 2,
                });
                break;
            case RaceItem.Gulls:
            {
                var target = TargetAhead(r);
                if (target == null) return; // niemand vor einem: Karte bleibt.
                _projectiles.Add(new RaceProjectile
                {
                    Kind = ProjectileKind.Gulls, Position = r.Position, Velocity = r.Forward * 34f, Life = 7f, Radius = 1.2f,
                    Owner = r.Index, Target = target.Index,
                });
                break;
            }
            case RaceItem.Ticket:
            {
                var leader = _order[0] == r ? (_order.Count > 1 ? _order[1] : null) : _order[0];
                if (leader == null) return;
                _projectiles.Add(new RaceProjectile
                {
                    Kind = ProjectileKind.Ticket, Position = r.Position, Velocity = r.Forward * 60f, Life = 8f, Radius = 1.0f,
                    Owner = r.Index, Target = leader.Index,
                });
                break;
            }
            case RaceItem.Sunscreen:
                r.ShieldTime = 6f;
                break;
        }
        if (item is RaceItem.Cream or RaceItem.GnomeCrew && _traps.Count > 0)
            _traps[^1].Height = GroundNear(_traps[^1].Position, r.Hint);
        Raise(RaceEventKind.ItemUsed, r.Index, item: item, pos: r.Position);
        if (item != RaceItem.Espresso || r.ItemCharges <= 0)
        {
            r.Item = RaceItem.None;
            r.ItemCharges = 0;
        }
    }

    /// <summary>Nächster Wagen in der Platzierung vor <paramref name="r"/>; der Führende jagt den Zweiten.</summary>
    private Racer? TargetAhead(Racer r)
    {
        int idx = _order.IndexOf(r);
        if (idx > 0) return _order[idx - 1];
        return _order.Count > 1 ? _order[1] : null;
    }

    /// <summary>Sonderwaffe des Wagens (GDD 4.3) mit Rennverhalten.</summary>
    private void FireSpecial(Racer r, Vector2 aim)
    {
        if (r.SpecialCharge < 1f) return;
        var dir = AimDir(r, aim);
        var fwd = r.Forward;
        switch (r.Spec.Special)
        {
            case RaceSpecial.IceBall:
            {
                var to = r.Position + dir * 28f;
                _projectiles.Add(new RaceProjectile
                {
                    Kind = ProjectileKind.IceBall, From = r.Position, To = to, FlightTotal = 0.9f, Position = r.Position,
                    Radius = 6.5f, Owner = r.Index, Life = 2f,
                });
                break;
            }
            case RaceSpecial.Bouquet:
            {
                var to = r.Position - fwd * 13f;
                _projectiles.Add(new RaceProjectile
                {
                    Kind = ProjectileKind.Bouquet, From = r.Position, To = to, FlightTotal = 0.7f, Position = r.Position,
                    Radius = 7.5f, Owner = r.Index, Life = 2f,
                });
                break;
            }
            case RaceSpecial.HayRoller:
                _projectiles.Add(new RaceProjectile
                {
                    Kind = ProjectileKind.HayRoller, Position = r.Position + fwd * (r.Radius + 2.5f),
                    Velocity = fwd * MathF.Max(30f, r.Model.Speed + 8f), Life = 3.5f, Radius = 2.4f, Owner = r.Index,
                });
                break;
            case RaceSpecial.PressBlock:
                _projectiles.Add(new RaceProjectile
                {
                    Kind = ProjectileKind.PressBlock, Position = r.Position + fwd * (r.Radius + 2f),
                    Velocity = fwd * MathF.Max(34f, r.Model.Speed + 12f), Life = 2.6f, Radius = 1.9f, Owner = r.Index,
                });
                break;
            case RaceSpecial.PizzaFrisbee:
            {
                // Seitlich wie beim Ausliefern; ohne Zielen nach rechts.
                var d = aim.LengthSquared() > 0.01f ? dir : new Vector2(-fwd.Y, fwd.X);
                _projectiles.Add(new RaceProjectile
                {
                    Kind = ProjectileKind.Frisbee, Position = r.Position + d * (r.Radius + 1.5f),
                    Velocity = d * 36f + r.Velocity * 0.6f, Life = 4f, Radius = 1.7f, Owner = r.Index, Bounces = 99,
                });
                break;
            }
            case RaceSpecial.FoamFlood:
                FoamCone(r, dir);
                break;
        }
        r.SpecialCharge = 0f;
        Raise(RaceEventKind.SpecialFired, r.Index, pos: r.Position);
    }

    /// <summary>Löschschaum: Kegel nach vorn (18 m, ±35°), schiebt Wagen zur Seite und bremst sie.</summary>
    private void FoamCone(Racer r, Vector2 dir)
    {
        float cosLimit = MathF.Cos(35f * MathF.PI / 180f);
        foreach (var o in _racers)
        {
            if (o == r) continue;
            var d = o.Position - r.Position;
            float len = d.Length();
            if (len > 18f || len < 0.01f || Vector2.Dot(d / len, dir) < cosLimit || !SameLevel(o.Height, r.Height)) continue;
            if (Hit(o, RaceHit.Slow, 2.2f, r)) o.Model.Velocity += d / len * 6f;
        }
        Raise(RaceEventKind.Foam, r.Index, pos: r.Position + dir * 9f);
    }

    private void StepProjectiles(float dt)
    {
        for (int i = _projectiles.Count - 1; i >= 0; i--)
        {
            var p = _projectiles[i];
            if (!p.Started)
            {
                // Würfe starten auf der Höhe des Werfers und suchen die Strecke von seiner Stelle aus (Brücke über die eigene Strecke).
                p.Started = true;
                var thrower = _racers[p.Owner];
                p.Hint = thrower.Hint;
                p.Base = thrower.Ground;
            }
            p.Life -= dt;
            bool remove = p.Life <= 0f;
            if (!remove)
            {
                remove = p.Kind switch
                {
                    ProjectileKind.IceBall or ProjectileKind.Bouquet => StepLob(p, dt),
                    ProjectileKind.Gulls or ProjectileKind.Ticket => StepHoming(p, dt),
                    _ => StepStraight(p, dt),
                };
            }
            if (remove) _projectiles.RemoveAt(i);
        }
    }

    private bool StepLob(RaceProjectile p, float dt)
    {
        p.Flight += dt;
        float t = MathF.Min(1f, p.Flight / p.FlightTotal);
        p.Position = Vector2.Lerp(p.From, p.To, t);
        if (t < 1f) return false;
        var owner = _racers[p.Owner];
        p.Base = GroundNear(p.Position, owner.Hint);
        foreach (var o in _racers)
        {
            if (o == owner || Vector2.Distance(o.Position, p.Position) > p.Radius + o.Radius || !SameLevel(o.Height, p.Base, 3f)) continue;
            if (p.Kind == ProjectileKind.IceBall) Hit(o, RaceHit.Freeze, 1.4f, owner);
            else Hit(o, RaceHit.Stop, 1.3f, owner); // Brautstrauß: alle balgen sich darum.
        }
        // Die Eiskugel räumt auch Fallen weg.
        if (p.Kind == ProjectileKind.IceBall)
            _traps.RemoveAll(tr => Vector2.Distance(tr.Position, p.Position) < p.Radius && SameLevel(tr.Height, p.Base));
        Raise(RaceEventKind.AreaLanded, p.Owner, pos: p.Position, hit: p.Kind == ProjectileKind.IceBall ? RaceHit.Freeze : RaceHit.Stop);
        return true;
    }

    private bool StepHoming(RaceProjectile p, float dt)
    {
        var target = _racers[p.Target];
        var d = target.Position - p.Position;
        float len = d.Length();
        float speed = p.Kind == ProjectileKind.Ticket ? 60f : 34f + MathF.Max(0f, target.Model.Speed);
        if (len <= p.Radius + target.Radius || len < speed * dt)
        {
            var owner = _racers[p.Owner];
            if (p.Kind == ProjectileKind.Ticket) Hit(target, RaceHit.Stop, 1.6f, owner);
            else if (Hit(target, RaceHit.Blind, 2.0f, owner) && target.Item != RaceItem.None && target.ItemRoll <= 0f)
            {
                // Die Möwen klauen die Sonderkarte und bringen sie dem Werfer, wenn der gerade keine hat.
                if (owner.Item == RaceItem.None)
                {
                    owner.Item = target.Item;
                    owner.ItemCharges = target.ItemCharges;
                }
                target.Item = RaceItem.None;
                target.ItemCharges = 0;
            }
            return true;
        }
        p.Velocity = d / len * speed;
        p.Position += p.Velocity * dt;
        return false;
    }

    private bool StepStraight(RaceProjectile p, float dt)
    {
        bool follow = p.Kind is ProjectileKind.HayRoller or ProjectileKind.PressBlock;
        var proj = Track.Project(p.Position, p.Hint);
        p.Hint = proj.Index;
        if (follow)
        {
            // Rollt die Strecke entlang statt geradeaus in die Bande.
            float speed = p.Velocity.Length();
            var along = Track.DirectionAt(proj.S);
            if (Vector2.Dot(p.Velocity, along) < 0f) along = -along;
            p.Velocity = Vector2.Normalize(Vector2.Lerp(p.Velocity / speed, along, MathF.Min(1f, 6f * dt))) * speed;
        }
        p.Position += p.Velocity * dt;
        proj = Track.Project(p.Position, p.Hint);
        p.Base = Track.HeightAt(proj.S);
        float limit = Track.HalfWidth - p.Radius * 0.5f;
        if (MathF.Abs(proj.Lateral) > limit && !OnAnyShortcut(p.Position))
        {
            if (p.Bounces <= 0 && !follow) return true;
            var right = Track.RightAt(proj.S);
            float sign = MathF.Sign(proj.Lateral);
            p.Position -= right * ((MathF.Abs(proj.Lateral) - limit) * sign);
            float outward = Vector2.Dot(p.Velocity, right) * sign;
            if (outward > 0f) p.Velocity -= right * (2f * outward * sign);
            p.Bounces--;
        }

        var owner = _racers[p.Owner];
        float ownerGrace = p.Kind == ProjectileKind.FizzBomb ? 2.6f : 99f;
        for (int k = 0; k < _racers.Count; k++)
        {
            var o = _racers[k];
            if (o == owner && p.Life > ownerGrace) continue;
            if (o == owner && p.Kind != ProjectileKind.FizzBomb) continue;
            if ((p.HitMask & (1UL << k)) != 0) continue;
            if (Vector2.DistanceSquared(o.Position, p.Position) > (p.Radius + o.Radius) * (p.Radius + o.Radius)) continue;
            if (!SameLevel(o.Height, p.Base, 2.2f)) continue; // über einen Sprung hinweg oder auf der anderen Ebene
            float spin = p.Kind switch
            {
                ProjectileKind.FizzBomb => 1.0f,
                ProjectileKind.PressBlock => 1.3f,
                ProjectileKind.HayRoller => 0.9f,
                _ => 0.8f,
            };
            Hit(o, RaceHit.Spin, spin, owner);
            if (p.Kind == ProjectileKind.FizzBomb) return true;
            p.HitMask |= 1UL << k;
        }
        // Brausebombe und Walzen räumen Fallen ab.
        for (int t = _traps.Count - 1; t >= 0; t--)
        {
            if (Vector2.Distance(_traps[t].Position, p.Position) > _traps[t].Radius + p.Radius || !SameLevel(_traps[t].Height, p.Base)) continue;
            _traps.RemoveAt(t);
            if (p.Kind == ProjectileKind.FizzBomb) return true;
        }
        return false;
    }

    private void StepTraps(float dt)
    {
        for (int i = _traps.Count - 1; i >= 0; i--)
        {
            var t = _traps[i];
            t.Life -= dt;
            t.Arm -= dt;
            bool remove = t.Life <= 0f;
            foreach (var r in _racers)
            {
                if (remove) break;
                if (r.Index == t.Owner && t.Arm > 0f) continue;
                if (Vector2.Distance(r.Position, t.Position) > t.Radius + r.Radius * 0.6f) continue;
                if (r.Height - t.Height > 1.1f || r.Height - t.Height < -2.5f) continue; // drüber gesprungen
                if (t.Kind == TrapKind.Cream)
                {
                    Hit(r, RaceHit.Spin, 1.1f, r.Index == t.Owner ? null : _racers[t.Owner]);
                    remove = true;
                }
                else if (r.Model.IsTurbo || r.ShieldTime > 0f || r.Spec.Perk == HomePerk.ScrapCrusher)
                {
                    // Turbo, Lichtschutzfaktor und Müllwagen walzen die Baustelle um.
                    if (r.Spec.Perk == HomePerk.ScrapCrusher) AddCharge(r, 0.15f);
                    Raise(RaceEventKind.GnomesCleared, r.Index, pos: t.Position);
                    remove = true;
                }
                else
                {
                    r.SlowTime = MathF.Max(r.SlowTime, 0.25f);
                    r.SlowFactor = MathF.Min(r.SlowFactor, 0.45f);
                }
            }
            if (remove) _traps.RemoveAt(i);
        }
    }

    /// <summary>Liegt der Punkt im Korridor einer Abkürzung? Dann prallen Würfe dort nicht an der Bande der Hauptstrecke ab.</summary>
    private bool OnAnyShortcut(Vector2 p)
    {
        foreach (var sc in Track.Shortcuts)
        {
            var sp = sc.Project(p);
            if (MathF.Abs(sp.Lateral) <= sc.HalfWidth && sp.Distance <= sc.HalfWidth) return true;
        }
        return false;
    }
}
