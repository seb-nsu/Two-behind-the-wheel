using System;
using System.Collections.Generic;
using System.Numerics;

namespace ZweiAmSteuer.Core.Race;

/// <summary>Schuss des Schützen (Softeis-Klecks): klein, schnell, gerade.</summary>
public struct RaceShot
{
    public Vector2 Position;
    public Vector2 Velocity;
    public float Life;
    /// <summary>Höhe über null (Boden unter dem Schuss plus Turmhöhe).</summary>
    public float Height;
    public byte Owner;
    internal int Hint;
}

/// <summary>
/// Schüsse im Rennen (Sebastian 07.12.2026: „im Koop Waffen/Schüsse, mehr Aktion“, gebaut 30.12.2026). Der Schütze
/// schießt frei aus dem Turm: Treffer bremsen ein wenig und bringen den Gegner ins Schlingern; ist die Schlinger-Anzeige
/// voll, dreht er sich. Schüsse räumen Sahne-Kleckse, Zwergen-Baustellen und Sandburgen aus dem Weg. Das Magazin ist
/// klein, Nachladen kostet Zeit: Dauerfeuer lohnt nicht. Wagen ohne Menschen am Turm haben dann einen Computer-Schützen.
/// </summary>
public sealed partial class RaceSimulation
{
    public const int ShotMagazine = 10;
    public const float ShotReloadTime = 1.4f;
    public const float ShotInterval = 0.2f;
    /// <summary>Eigentempo; dazu kommt das Tempo des Wagens.</summary>
    public const float ShotSpeed = 62f;
    public const float ShotLife = 0.7f;
    public const float ShotRadius = 0.6f;
    /// <summary>So viele Treffer kurz hintereinander, bis der Gegner sich dreht.</summary>
    public const float WobblePerHit = 0.13f;
    public const float WobbleDecay = 0.16f;
    public const float WobbleSpin = 0.55f;
    /// <summary>Nach einem Dreher durch Schüsse kurz geschützt, damit niemand festgeschossen wird.</summary>
    public const float WobbleGrace = 5f;
    public const float ShotSlow = 0.975f;
    public const float ChargeShotSpin = 0.12f;
    public const float ChargeShotHit = 0.01f;

    private readonly List<RaceShot> _shots = new();

    /// <summary>Wird in diesem Rennen geschossen? Setzt das Spiel vor dem Start, wenn ein Mensch am Turm sitzt.</summary>
    public bool ShotsEnabled { get; set; }
    public IReadOnlyList<RaceShot> Shots => _shots;

    private void StepGun(Racer r, in RaceControls c, float dt)
    {
        r.ShotCooldown = MathF.Max(0f, r.ShotCooldown - dt);
        r.WobbleGrace = MathF.Max(0f, r.WobbleGrace - dt);
        r.Wobble = MathF.Max(0f, r.Wobble - WobbleDecay * dt);
        if (!ShotsEnabled) return;
        if (r.ReloadTime > 0f)
        {
            r.ReloadTime = MathF.Max(0f, r.ReloadTime - dt);
            if (r.ReloadTime <= 0f) r.Ammo = ShotMagazine;
            return;
        }
        if (!c.Fire || r.ShotCooldown > 0f || r.Finished || r.FreezeTime > 0f) return;
        var dir = AimDir(r, c.Aim);
        r.ShotCooldown = ShotInterval;
        r.Ammo--;
        if (r.Ammo <= 0) r.ReloadTime = ShotReloadTime;
        _shots.Add(new RaceShot
        {
            Position = r.Position + dir * (r.Radius + 0.4f), Velocity = dir * ShotSpeed + r.Velocity, Life = ShotLife,
            Height = r.Height + 1.2f, Owner = (byte)r.Index, Hint = r.Hint,
        });
        Raise(RaceEventKind.ShotFired, r.Index, pos: r.Position);
    }

    private void StepShots(float dt)
    {
        for (int i = _shots.Count - 1; i >= 0; i--)
        {
            var s = _shots[i];
            s.Life -= dt;
            // Zwei halbe Schritte: Bei 85 m/s sonst 1,4 m je Tick, da rutscht ein Schuss durch einen Sahne-Klecks.
            bool gone = s.Life <= 0f || MoveShot(ref s, dt * 0.5f) || MoveShot(ref s, dt * 0.5f);
            if (gone) _shots.RemoveAt(i);
            else _shots[i] = s;
        }
    }

    /// <summary>Halber Schritt eines Schusses, true = getroffen oder in der Bande.</summary>
    private bool MoveShot(ref RaceShot s, float dt)
    {
        s.Position += s.Velocity * dt;
        var proj = Track.Project(s.Position, s.Hint);
        s.Hint = proj.Index;
        float ground = Track.HeightAt(proj.S);
        // Dem Hang folgen, aber von einer Schanze oder Brücke nicht sofort nach unten fallen.
        if (SameLevel(ground + 1.2f, s.Height, 4f)) s.Height += (ground + 1.2f - s.Height) * MathF.Min(1f, 6f * dt);
        if (MathF.Abs(proj.Lateral) > Track.HalfWidth + 1f && !OnAnyShortcut(s.Position)) return true;

        foreach (var o in _racers)
        {
            if (o.Index == s.Owner || o.Finished) continue;
            float reach = o.Radius + ShotRadius;
            if (Vector2.DistanceSquared(o.Position, s.Position) > reach * reach || !SameLevel(o.Height + 1.2f, s.Height, 2.4f)) continue;
            ShotHit(o, _racers[s.Owner]);
            return true;
        }
        for (int t = _traps.Count - 1; t >= 0; t--)
        {
            var trap = _traps[t];
            if (trap.Owner == s.Owner && trap.Arm > 0f) continue; // die eigene frische Falle nicht gleich wegputzen
            if (Vector2.Distance(trap.Position, s.Position) > trap.Radius + ShotRadius || !SameLevel(trap.Height + 1.2f, s.Height)) continue;
            // Sahne platzt sofort, die Zwergen-Baustelle braucht ein paar Treffer.
            trap.Life = trap.Kind == TrapKind.Cream ? 0f : trap.Life - 5f;
            if (trap.Life <= 0f)
            {
                _traps.RemoveAt(t);
                Raise(RaceEventKind.TrapShot, s.Owner, pos: trap.Position);
            }
            return true;
        }
        foreach (var o in _objects)
        {
            if (o.Kind != TrackFeatureKind.SandCastle || !o.Active || !SameLevel(o.Height + 1.2f, s.Height)) continue;
            float reach = o.Radius + ShotRadius;
            if (Vector2.DistanceSquared(o.Position, s.Position) > reach * reach) continue;
            o.Cooldown = CastleRespawn;
            Raise(RaceEventKind.CastleBroken, s.Owner, pos: o.Position);
            return true;
        }
        return false;
    }

    /// <summary>Leichte Wagen kommen schneller ins Schlingern (der schmale Roller ist dafür schwerer zu treffen).</summary>
    public static float WobbleWeight(RaceVehicleSpec spec) => Math.Clamp(1f / MathF.Sqrt(spec.Mass), 0.85f, 1.35f);

    private void ShotHit(Racer target, Racer by)
    {
        if (target.ShieldTime > 0f)
        {
            Raise(RaceEventKind.ShotHit, target.Index, by.Index, pos: target.Position);
            return;
        }
        target.Model.Velocity *= ShotSlow;
        AddCharge(by, ChargeShotHit);
        by.ShotHits++;
        if (target.WobbleGrace <= 0f && !target.Disabled) target.Wobble += WobblePerHit * WobbleWeight(target.Spec);
        Raise(RaceEventKind.ShotHit, target.Index, by.Index, pos: target.Position);
        if (target.Wobble < 1f - 1e-3f) return;
        target.Wobble = 0f;
        target.WobbleGrace = WobbleGrace;
        Hit(target, RaceHit.Spin, WobbleSpin, by, ChargeShotSpin);
    }
}
