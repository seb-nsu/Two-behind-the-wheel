using System;
using System.Collections.Generic;
using System.Numerics;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Duel;

/// <summary>Ein Sonderwaffen-Geschoss im Duell (Eiskugel, Müllblock, Heuballen, Familienpizza).</summary>
public struct DuelSpecialShot
{
    public VehicleSpecialWeapon Kind;
    public Vector2 Pos;
    public Vector2 Vel;
    public float Life;
    public int Team;
    /// <summary>Hat den gegnerischen Wagen schon getroffen (Walzen rollen weiter, treffen aber nur einmal).</summary>
    public bool HitCar;
}

/// <summary>Was eine Sonderwaffe liegen lässt: Leitkegel, Brautstrauß, Schaumteppich.</summary>
public struct DuelSpecialMark
{
    public VehicleSpecialWeapon Kind;
    public Vector2 Pos;
    public float Life;
    public int Team;
}

/// <summary>
/// Sonderwaffen im Duell (10.12.2026, Sebastian: „Das entsprechend auch mitmachen“). Jeder Wagen hat seine Sonderwaffe aus
/// der Schicht, auf das Duell zugeschnitten: Sie lädt über die eigenen Punkte (<see cref="SpecialPointsPerCharge"/>), damit
/// wer aktiv spielt öfter feuert, und wirkt vor allem gegen den anderen Wagen. Taste F bzw. B am Gamepad.
/// </summary>
public sealed partial class DuelSimulation
{
    /// <summary>So viele eigene Punkte füllen die Sonderwaffe einmal (bei ~500 Punkten je Duell etwa vier Einsätze).</summary>
    public const float SpecialPointsPerCharge = 130f;
    /// <summary>Bereit zu Beginn zur Hälfte, damit die erste Sonderwaffe nicht erst nach zwei Minuten kommt.</summary>
    public const float SpecialStartCharge = 0.4f;

    public const float IceBallSpeed = 24f, IceBallLife = 1.2f, IceBallBlast = 6f, IceBallDamage = 18f, FreezeTime = 1.6f, FreezeSpeed = 0.45f;
    public const float PressSpeed = 20f, PressLife = 1.6f, PressRadius = 1.8f, PressDamage = 18f, PressKnock = 14f;
    public const float HayBaleSpeed = 15f, HayBaleLife = 2.4f, HayBaleRadius = 1.7f, HayBaleDamage = 18f, HayBaleKnock = 12f;
    public const float PizzaSpeed = 26f, PizzaLife = 1.6f, PizzaRadius = 1.2f, PizzaDamage = 16f, PizzaSplash = 10f;
    public const int PizzaSplashKills = 6;
    public const float FoamRange = 15f, FoamHalfAngle = 0.57f, FoamPush = 14f, FoamSlip = 2.5f, FoamDamage = 6f;
    public const float BouquetBack = 8f, BouquetLife = 7f, BouquetRadius = 8f, BouquetLure = 30f, BouquetSlow = 0.45f;
    public const int ConeCount = 6;
    public const float ConeBack = 6f, ConeSpacing = 2.2f, ConeLife = 14f, ConeRadius = 0.8f, ConeDamage = 5f, ConeSlow = 0.5f, ConeSlowTime = 1.2f;

    private readonly List<DuelSpecialShot> _specialShots = new();
    private readonly List<DuelSpecialMark> _marks = new();

    public IReadOnlyList<DuelSpecialShot> SpecialShots => _specialShots;
    public IReadOnlyList<DuelSpecialMark> Marks => _marks;

    /// <summary>Ladung über die Punkte seit dem letzten Schritt; Bremsen durch Eis, Strauß und Kegel laufen ab.</summary>
    private void TickSpecialCharge(DuelCar c, float dt)
    {
        int gained = c.Score - c.ScoreSeen;
        c.ScoreSeen = c.Score;
        if (gained > 0 && Phase == DuelPhase.Running)
            c.SpecialCharge = Math.Min(1f, c.SpecialCharge + gained / SpecialPointsPerCharge);
        c.SlowTime = Math.Max(0f, c.SlowTime - dt);
        if (c.SlowTime <= 0f) c.SlowFactor = 1f;
    }

    private void Slow(DuelCar c, float factor, float time)
    {
        c.SlowFactor = c.SlowTime > 0f ? Math.Min(c.SlowFactor, factor) : factor;
        c.SlowTime = Math.Max(c.SlowTime, time);
    }

    private void FireSpecial(DuelCar c, Vector2 aim)
    {
        var kind = Vehicles.Special(c.Kind);
        var aimDir = aim - c.Position;
        aimDir = aimDir.LengthSquared() > 0.25f ? Vector2.Normalize(aimDir) : c.Forward;
        c.SpecialCharge = 0f;
        c.Specials++;
        Raise(DuelEventKind.SpecialFired, c.Team, (int)kind, 0, c.Position);
        var foe = Cars[1 - c.Team];
        switch (kind)
        {
            case VehicleSpecialWeapon.IceBall:
                Launch(kind, c, aimDir, IceBallSpeed, IceBallLife);
                break;
            case VehicleSpecialWeapon.Press:
                Launch(kind, c, c.Forward, PressSpeed, PressLife);
                break;
            case VehicleSpecialWeapon.HayBale:
                Launch(kind, c, aimDir, HayBaleSpeed, HayBaleLife);
                break;
            case VehicleSpecialWeapon.FamilyPizza:
                Launch(kind, c, aimDir, PizzaSpeed, PizzaLife);
                break;
            case VehicleSpecialWeapon.Foam:
            {
                // Kegel nach vorn: schiebt den Gegner weg und lässt ihn rutschen, Zwerge darin gehen unter.
                if (!foe.Wrecked && InCone(c, foe.Position))
                {
                    var away = foe.Position - c.Position;
                    foe.Model.Velocity += Vector2.Normalize(away) * FoamPush;
                    foe.SlipTime = Math.Max(foe.SlipTime, FoamSlip);
                    Damage(foe, FoamDamage * Vehicles.CollisionTaken(foe.Kind), c);
                    Raise(DuelEventKind.SpecialHit, c.Team, foe.Team, 0, foe.Position);
                }
                for (int i = _gnomes.Count - 1; i >= 0; i--)
                    if (InCone(c, _gnomes[i].Pos)) KillGnome(i, c);
                _marks.Add(new DuelSpecialMark { Kind = kind, Pos = c.Position + c.Forward * (FoamRange * 0.5f), Life = 1.2f, Team = c.Team });
                break;
            }
            case VehicleSpecialWeapon.Bouquet:
            {
                // Strauß fliegt nach hinten: Zwerge im Umkreis stürzen sich auf den Verfolger, wer hineinfährt, steckt im Gedränge.
                var pos = ClampArena(c.Position - c.Forward * BouquetBack);
                _marks.Add(new DuelSpecialMark { Kind = kind, Pos = pos, Life = BouquetLife, Team = c.Team });
                for (int i = 0; i < _gnomes.Count; i++)
                {
                    var g = _gnomes[i];
                    if (Vector2.DistanceSquared(g.Pos, pos) > BouquetLure * BouquetLure || foe.Wrecked) continue;
                    g.LureTeam = foe.Team;
                    g.LureTime = LureTime;
                    _gnomes[i] = g;
                }
                break;
            }
            case VehicleSpecialWeapon.Cones:
            {
                // Pylonen-Reihe quer hinter dem Wagen.
                var side = new Vector2(-c.Forward.Y, c.Forward.X);
                var mid = c.Position - c.Forward * ConeBack;
                for (int i = 0; i < ConeCount; i++)
                {
                    float o = (i - (ConeCount - 1) / 2f) * ConeSpacing;
                    _marks.Add(new DuelSpecialMark { Kind = kind, Pos = ClampArena(mid + side * o), Life = ConeLife, Team = c.Team });
                }
                break;
            }
        }
    }

    private void Launch(VehicleSpecialWeapon kind, DuelCar c, Vector2 dir, float speed, float life) =>
        _specialShots.Add(new DuelSpecialShot
        {
            Kind = kind, Pos = c.Position + dir * (CarRadius + 1f), Vel = dir * speed + c.Model.Velocity * 0.3f, Life = life, Team = c.Team,
        });

    private bool InCone(DuelCar c, Vector2 p)
    {
        var d = p - c.Position;
        float len = d.Length();
        if (len > FoamRange || len < 1e-3f) return false;
        float rel = FiringArc.Wrap(ArcadeDriveModel.AngleOf(d) - c.Heading);
        return MathF.Abs(rel) <= FoamHalfAngle;
    }

    private static Vector2 ClampArena(Vector2 p)
    {
        float lim = ArenaHalf - 1f;
        return new Vector2(Math.Clamp(p.X, -lim, lim), Math.Clamp(p.Y, -lim, lim));
    }

    private void TickSpecials(float dt)
    {
        for (int i = _specialShots.Count - 1; i >= 0; i--)
        {
            var s = _specialShots[i];
            s.Pos += s.Vel * dt;
            s.Life -= dt;
            var owner = Cars[s.Team];
            var foe = Cars[1 - s.Team];
            float radius = s.Kind switch
            {
                VehicleSpecialWeapon.Press => PressRadius,
                VehicleSpecialWeapon.HayBale => HayBaleRadius,
                VehicleSpecialWeapon.FamilyPizza => PizzaRadius,
                _ => 1.4f,
            };
            bool hitsFoe = !foe.Wrecked && !s.HitCar && Vector2.DistanceSquared(foe.Position, s.Pos) < (radius + CarRadius) * (radius + CarRadius);
            bool outside = MathF.Abs(s.Pos.X) > ArenaHalf || MathF.Abs(s.Pos.Y) > ArenaHalf || HitsObstacle(s.Pos, radius);
            bool done = s.Life <= 0f || outside;
            switch (s.Kind)
            {
                case VehicleSpecialWeapon.IceBall:
                    if (hitsFoe || done) { IceBlast(owner, s.Pos); done = true; }
                    break;
                case VehicleSpecialWeapon.Press:
                case VehicleSpecialWeapon.HayBale:
                {
                    // Walzen: rollen durch die Zwerge und schubsen den Wagen beiseite.
                    for (int g = _gnomes.Count - 1; g >= 0; g--)
                        if (Vector2.DistanceSquared(_gnomes[g].Pos, s.Pos) < (radius + GnomeRadius) * (radius + GnomeRadius)) KillGnome(g, owner);
                    if (hitsFoe)
                    {
                        bool press = s.Kind == VehicleSpecialWeapon.Press;
                        var push = s.Vel.LengthSquared() > 1e-3f ? Vector2.Normalize(s.Vel) : Vector2.UnitX;
                        foe.Model.Velocity += push * (press ? PressKnock : HayBaleKnock);
                        Damage(foe, (press ? PressDamage : HayBaleDamage) * Vehicles.CollisionTaken(foe.Kind), owner);
                        Raise(DuelEventKind.SpecialHit, owner.Team, foe.Team, 0, foe.Position);
                        s.HitCar = true;
                    }
                    break;
                }
                case VehicleSpecialWeapon.FamilyPizza:
                    if (hitsFoe)
                    {
                        Damage(foe, PizzaDamage * Vehicles.CollisionTaken(foe.Kind), owner);
                        Raise(DuelEventKind.SpecialHit, owner.Team, foe.Team, 0, foe.Position);
                    }
                    if (hitsFoe || done)
                    {
                        // Die Pizza zerfällt in Stücke, die die nächsten Zwerge umhauen.
                        int kills = 0;
                        for (int g = _gnomes.Count - 1; g >= 0 && kills < PizzaSplashKills; g--)
                            if (Vector2.DistanceSquared(_gnomes[g].Pos, s.Pos) < PizzaSplash * PizzaSplash) { KillGnome(g, owner); kills++; }
                        done = true;
                    }
                    break;
            }
            if (done) _specialShots.RemoveAt(i);
            else _specialShots[i] = s;
        }

        for (int i = _marks.Count - 1; i >= 0; i--)
        {
            var m = _marks[i];
            m.Life -= dt;
            var foe = Cars[1 - m.Team];
            bool remove = m.Life <= 0f;
            if (!remove && !foe.Wrecked && Phase == DuelPhase.Running)
            {
                float d2 = Vector2.DistanceSquared(foe.Position, m.Pos);
                if (m.Kind == VehicleSpecialWeapon.Bouquet && d2 < BouquetRadius * BouquetRadius)
                    Slow(foe, BouquetSlow, 0.2f);
                else if (m.Kind == VehicleSpecialWeapon.Cones && d2 < (ConeRadius + CarRadius) * (ConeRadius + CarRadius))
                {
                    Slow(foe, ConeSlow, ConeSlowTime);
                    Damage(foe, ConeDamage * Vehicles.CollisionTaken(foe.Kind), Cars[m.Team]);
                    Raise(DuelEventKind.SpecialHit, m.Team, foe.Team, 0, m.Pos);
                    remove = true;
                }
            }
            if (remove) _marks.RemoveAt(i);
            else _marks[i] = m;
        }
    }

    private void IceBlast(DuelCar owner, Vector2 pos)
    {
        var foe = Cars[1 - owner.Team];
        if (!foe.Wrecked && Vector2.DistanceSquared(foe.Position, pos) < (IceBallBlast + CarRadius) * (IceBallBlast + CarRadius))
        {
            Damage(foe, IceBallDamage * Vehicles.CollisionTaken(foe.Kind), owner);
            Slow(foe, FreezeSpeed, FreezeTime);
            Raise(DuelEventKind.SpecialHit, owner.Team, foe.Team, 0, foe.Position);
        }
        for (int g = _gnomes.Count - 1; g >= 0; g--)
            if (Vector2.DistanceSquared(_gnomes[g].Pos, pos) < IceBallBlast * IceBallBlast) KillGnome(g, owner);
        _marks.Add(new DuelSpecialMark { Kind = VehicleSpecialWeapon.IceBall, Pos = pos, Life = 0.6f, Team = owner.Team });
    }

    private bool HitsObstacle(Vector2 p, float r)
    {
        foreach (var o in Obstacles)
            if (Vector2.DistanceSquared(o, p) < (ObstacleRadius + r) * (ObstacleRadius + r)) return true;
        return false;
    }
}
