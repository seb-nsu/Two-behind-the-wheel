using System;
using System.Numerics;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Duel;

/// <summary>
/// Computer-Team im Duell: fährt und schießt mit einfachen Regeln. Holt Lieferzone, Kunden und Sprit, rammt den Gegner,
/// wenn es ihm besser geht, legt Öl, wenn der Gegner hinten klebt, läutet die Bimmel bei vielen Zwergen und klaut mit dem
/// Haken Sprit. Dient für „Duell gegen Computer“, Tests und die Bot-Simulation.
/// </summary>
public sealed class DuelBot
{
    private readonly DeterministicRandom _rng;
    private float _mood;
    private float _moodTimer;
    private bool _driftHeld;

    public DuelBot(uint seed, float skill = 1f)
    {
        _rng = new DeterministicRandom(seed);
        Skill = Math.Clamp(skill, 0.4f, 1.2f);
    }

    /// <summary>1 = sauber; weniger zielt ungenauer und reagiert träger.</summary>
    public float Skill { get; }

    /// <summary>Nur fahren (2:2: der Mensch schießt) oder nur schießen (der Mensch fährt). Standard: beides.</summary>
    public bool Drives { get; set; } = true;
    public bool Shoots { get; set; } = true;

    public DuelControls Decide(DuelSimulation sim, int index, float dt)
    {
        var me = sim.Cars[index];
        var foe = sim.Cars[1 - index];
        if (sim.Phase != DuelPhase.Running || me.Wrecked)
            return new DuelControls(new DriverControls(0f, sim.CountdownLeft < 0.4f ? 1f : 0f, 0f, false, false), me.Position + me.Forward * 5f, false, false, false, false, false);

        _moodTimer -= dt;
        if (_moodTimer <= 0f)
        {
            _moodTimer = _rng.Range(3f, 7f);
            _mood = _rng.NextFloat();
        }

        var target = ChooseTarget(sim, me, foe, out bool ramming);
        var drive = Drives ? Steer(sim, me, target, ramming, dt) : default;

        var (aim, fire) = Shoots ? ChooseAim(sim, me, foe) : (me.Position + me.Forward * 8f, false);
        bool oil = false, bell = false, hook = false;
        if (Shoots)
        {
            var toFoe = foe.Position - me.Position;
            float foeDist = toFoe.Length();
            oil = me.OilCooldown <= 0f && foeDist < 16f && Vector2.Dot(toFoe, me.Forward) < 0f && !foe.Wrecked;
            int near = 0;
            foreach (var g in sim.Gnomes) if (Vector2.DistanceSquared(g.Pos, me.Position) < 20f * 20f) near++;
            bell = me.BellCooldown <= 0f && near >= 7 && !foe.Wrecked;
            if (me.HookCooldown <= 0f && !foe.Wrecked && foeDist < DuelSimulation.HookRange - 1f && foe.Fuel > 0.15f && _mood > 0.3f)
            {
                hook = true;
                aim = foe.Position;
                fire = false;
            }
        }
        bool special = false;
        if (Shoots && me.SpecialReady && !foe.Wrecked)
        {
            var toFoe = foe.Position - me.Position;
            float dist = toFoe.Length();
            float facing = dist > 1e-3f ? Vector2.Dot(toFoe / dist, me.Forward) : 0f;
            switch (me.Special)
            {
                case VehicleSpecialWeapon.IceBall:
                case VehicleSpecialWeapon.HayBale:
                case VehicleSpecialWeapon.FamilyPizza:
                    if (dist < 20f)
                    {
                        float speed = me.Special switch
                        {
                            VehicleSpecialWeapon.HayBale => DuelSimulation.HayBaleSpeed,
                            VehicleSpecialWeapon.FamilyPizza => DuelSimulation.PizzaSpeed,
                            _ => DuelSimulation.IceBallSpeed,
                        };
                        aim = foe.Position + foe.Model.Velocity * (dist / speed);
                        special = true;
                    }
                    break;
                case VehicleSpecialWeapon.Press:
                    special = dist < 24f && facing > 0.93f;
                    break;
                case VehicleSpecialWeapon.Foam:
                    special = dist < DuelSimulation.FoamRange - 1.5f && facing > MathF.Cos(DuelSimulation.FoamHalfAngle * 0.85f);
                    break;
                case VehicleSpecialWeapon.Bouquet:
                case VehicleSpecialWeapon.Cones:
                    special = dist < 20f && facing < -0.6f;
                    break;
            }
        }
        return new DuelControls(drive, aim, fire, hook, oil, bell, false, special);
    }

    private Vector2 ChooseTarget(DuelSimulation sim, DuelCar me, DuelCar foe, out bool ramming)
    {
        ramming = false;
        float dFoe = Vector2.Distance(me.Position, foe.Position);
        bool stronger = me.Hp >= foe.Hp * 0.9f;
        if (!foe.Wrecked && dFoe < 28f && stronger && _mood > 0.65f && !(sim.ZoneOpen && Vector2.Distance(me.Position, sim.ZonePos) < 40f))
        {
            ramming = true;
            return foe.Position + foe.Model.Velocity * Math.Clamp(dFoe / 20f, 0f, 0.8f);
        }
        if (sim.ZoneOpen && Vector2.Distance(me.Position, sim.ZonePos) < 90f) return sim.ZonePos;
        if (me.Fuel < 0.35f && Nearest(sim.Canisters, me.Position, out var can)) return can;
        // Kunden: auf Wurfweite heranfahren (nicht drüber).
        float best = float.MaxValue;
        Vector2 pick = default;
        foreach (var c in sim.Customers)
        {
            float d = Vector2.Distance(c.Pos, me.Position);
            if (d < best) { best = d; pick = c.Pos; }
        }
        if (best < float.MaxValue)
        {
            var away = me.Position - pick;
            return best > 14f ? pick + (away.LengthSquared() > 1f ? Vector2.Normalize(away) : Vector2.UnitX) * 10f : pick + new Vector2(away.Y, -away.X) * 0.8f;
        }
        if (Nearest(sim.Canisters, me.Position, out can) && me.Fuel < 0.7f) return can;
        return foe.Wrecked ? Vector2.Zero : (me.Position + foe.Position) * 0.5f + new Vector2(0f, 20f * (_mood - 0.5f));
    }

    private static bool Nearest(System.Collections.Generic.IReadOnlyList<Vector2> list, Vector2 from, out Vector2 best)
    {
        best = default;
        float bd = float.MaxValue;
        foreach (var p in list)
        {
            float d = Vector2.DistanceSquared(p, from);
            if (d < bd) { bd = d; best = p; }
        }
        return bd < float.MaxValue;
    }

    private DriverControls Steer(DuelSimulation sim, DuelCar me, Vector2 target, bool ramming, float dt)
    {
        // Strandkörben ausweichen: liegt einer im Weg, Ziel seitlich daran vorbei legen.
        var to = target - me.Position;
        float dist = to.Length();
        var dir = dist > 0.1f ? to / dist : me.Forward;
        foreach (var o in sim.Obstacles)
        {
            var ro = o - me.Position;
            float along = Vector2.Dot(ro, dir);
            if (along < 0f || along > Math.Min(dist, 14f)) continue;
            var side = new Vector2(-dir.Y, dir.X);
            float off = Vector2.Dot(ro, side);
            if (MathF.Abs(off) > DuelSimulation.ObstacleRadius + DuelSimulation.CarRadius + 1f) continue;
            target = o - side * MathF.Sign(off == 0f ? 1f : off) * (DuelSimulation.ObstacleRadius + DuelSimulation.CarRadius + 3f);
            to = target - me.Position;
            break;
        }
        float desired = ArcadeDriveModel.AngleOf(to);
        float diff = Wrap(desired - me.Heading);
        float steer = Math.Clamp(-diff * 2.4f * (0.7f + 0.3f * Skill), -1f, 1f);
        float speed = me.Model.Speed;
        float throttle = 1f, brake = 0f;
        if (MathF.Abs(diff) > 2.2f && speed < 4f)
        {
            // Ziel hinter dem Wagen und langsam: zurücksetzen.
            throttle = 0f;
            brake = 1f;
            steer = -steer;
        }
        else if (MathF.Abs(diff) > 1.1f && speed > 12f) { throttle = 0.3f; brake = 0.4f; }
        if (!ramming && to.Length() < 6f) { throttle = 0.6f; }
        bool drift = speed > 10f && MathF.Abs(diff) > 0.8f && Skill > 0.7f;
        if (_driftHeld && !drift && me.Model.IsDrifting && !me.Model.DriftCharged) drift = true;
        _driftHeld = drift;
        return new DriverControls(steer, throttle, brake, drift, false);
    }

    private (Vector2 Aim, bool Fire) ChooseAim(DuelSimulation sim, DuelCar me, DuelCar foe)
    {
        float wobble = (1.2f - Skill) * 2.5f;
        var jitter = new Vector2(_rng.Range(-wobble, wobble), _rng.Range(-wobble, wobble));
        float reach = DuelSimulation.ShotSpeed * DuelSimulation.ShotLife * 0.9f;
        // Zwerge direkt am Wagen zuerst (Notwehr), dann Kunden in Wurfweite (Punkte), dann der Gegner, dann der nächste Zwerg.
        foreach (var g in sim.Gnomes)
            if (Vector2.DistanceSquared(g.Pos, me.Position) < 7f * 7f && InArc(me, g.Pos) && _mood < 0.8f) return (g.Pos, true);
        foreach (var c in sim.Customers)
            if (Vector2.Distance(c.Pos, me.Position) < reach && InArc(me, c.Pos)) return (c.Pos + jitter * 0.3f, true);
        if (!foe.Wrecked && Vector2.Distance(foe.Position, me.Position) < reach && InArc(me, foe.Position))
            return (foe.Position + foe.Model.Velocity * 0.25f + jitter, true);
        float best = reach * reach;
        Vector2? pick = null;
        foreach (var g in sim.Gnomes)
        {
            float d = Vector2.DistanceSquared(g.Pos, me.Position);
            if (d < best && InArc(me, g.Pos)) { best = d; pick = g.Pos; }
        }
        return pick is { } p ? (p + jitter * 0.5f, true) : (me.Position + me.Forward * 8f, false);
    }

    private static bool InArc(DuelCar me, Vector2 p)
    {
        var d = p - me.Position;
        if (d.LengthSquared() < 0.25f) return false;
        return me.Arc.Allows(FiringArc.Wrap(ArcadeDriveModel.AngleOf(d) - me.Heading));
    }

    private static float Wrap(float a)
    {
        while (a > MathF.PI) a -= MathF.Tau;
        while (a < -MathF.PI) a += MathF.Tau;
        return a;
    }
}
