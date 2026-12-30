using System;
using System.Numerics;

namespace ZweiAmSteuer.Core.Race;

/// <summary>
/// Höhe im Rennen (Umsetzungsplan 5.16) und die lustigen Streckendinge (Sebastian 10.12.2026: „Strecken lustiger machen“):
/// Steigungen bremsen und schieben, Kuppen und Schanzen lassen abheben, in der Luft gibt die Drift-Taste einen Trick
/// (Turbo bei der Landung). Dazu Gummidinge zum Abprallen, Geysire, Schwenkarme und die Klappbrücke im Hafen.
/// </summary>
public sealed partial class RaceSimulation
{
    /// <summary>Schwerkraft im Rennen (m/s²), etwas kräftiger als echt, damit Sprünge knackig bleiben.</summary>
    public const float Gravity = 30f;
    /// <summary>Tempo je Steigung: 10 % bergauf kosten 8 % Tempo, bergab bringen sie 8 %.</summary>
    public const float SlopeSpeed = 0.8f;
    /// <summary>Ab so viel Luftzeit zählt ein Trick (kurze Hüpfer an Kanten zählen nicht).</summary>
    public const float TrickMinAir = 0.3f;
    public const float TrickTurbo = 0.8f;
    public const float ChargeTrick = 0.08f;
    /// <summary>Lenken in der Luft (Radiant je Sekunde bei vollem Einschlag).</summary>
    public const float AirSteer = 1.4f;
    /// <summary>Lichte Höhe im Tunnel über der Fahrbahn.</summary>
    public const float TunnelClearance = 3.5f;

    public const float GeyserPeriod = 7f;
    public const float GeyserWarn = 1.4f;
    public const float GeyserBurst = 1.1f;
    public const float GeyserLift = 13f;

    public const float SweeperPeriod = 4.2f;
    /// <summary>Ausschlag des Schwenkarms zu jeder Seite (Radiant).</summary>
    public const float SweeperSwing = 1.2f;

    /// <summary>Klappbrücke: Länge einer Klappe, größter Winkel, Ablauf (zu, Warnung, heben, offen, senken).</summary>
    public const float DrawbridgeLeaf = 7f;
    public const float DrawbridgeMaxAngle = 0.62f;
    public const float DrawbridgeClosed = 5f;
    public const float DrawbridgeWarn = 1.5f;
    public const float DrawbridgeMove = 1.8f;
    public const float DrawbridgeOpen = 3f;
    public const float DrawbridgeCycle = DrawbridgeClosed + 2f * DrawbridgeMove + DrawbridgeOpen;
    /// <summary>Wasserspiegel unter der Klappbrücke, relativ zur Fahrbahn.</summary>
    public const float WaterBelow = 3f;
    public const float SplashStop = 1.2f;

    /// <summary>Seitlicher Schubs beim Abprallen an einem Gummiding (m/s).</summary>
    public const float BumperKick = 9f;

    internal static float ShortcutHeight(TrackShortcut sc, float along) => sc.HeightAt(along);

    /// <summary>Boden unter dem Wagen: Profil, Schanzen, Klappbrücke; auf Abkürzungen weich zwischen den Enden.</summary>
    internal float GroundUnder(Racer r)
    {
        if (r.OnShortcut)
        {
            var sc = Track.Shortcuts[r.Shortcut];
            return ShortcutHeight(sc, sc.Project(r.Position).Along);
        }
        float g = Track.GroundAt(r.S, r.Lateral);
        foreach (var o in _objects)
        {
            if (o.Kind != TrackFeatureKind.Drawbridge) continue;
            float d = Track.Delta(o.S, r.S);
            if (MathF.Abs(d) < o.Reach) g = o.Height + LeafHeight(o, d);
        }
        return g;
    }

    /// <summary>Tempo in Fahrtrichtung der Strecke bzw. Abkürzung.</summary>
    private float AlongSpeed(Racer r)
    {
        if (r.OnShortcut)
        {
            var sc = Track.Shortcuts[r.Shortcut];
            return Vector2.Dot(r.Model.Velocity, sc.DirectionAt(sc.Project(r.Position).Along));
        }
        return Vector2.Dot(r.Model.Velocity, Track.DirectionAt(r.S));
    }

    /// <summary>Steigung des Bodens unter dem Wagen in Fahrtrichtung: Profil, Schanze, Brückenklappe.</summary>
    private float GroundSlope(Racer r)
    {
        if (r.OnShortcut)
        {
            var sc = Track.Shortcuts[r.Shortcut];
            return sc.Length > 0f ? (Track.HeightAt(sc.ToS) - Track.HeightAt(sc.FromS)) / sc.Length : 0f;
        }
        float slope = Track.SlopeAt(r.S) + Track.RampSlopeAt(r.S, r.Lateral);
        foreach (var o in _objects)
        {
            if (o.Kind != TrackFeatureKind.Drawbridge) continue;
            float d = Track.Delta(o.S, r.S);
            if (MathF.Abs(d) >= o.Reach || LeafHeight(o, d) <= -WaterBelow) continue;
            // Vordere Klappe steigt zur Mitte hin an, hintere fällt ab.
            slope += (d < 0f ? 1f : -1f) * MathF.Tan(o.Angle);
        }
        return slope;
    }

    /// <summary>Höhe der Klappbrücke bei <paramref name="d"/> Metern von der Mitte; im Spalt der Wasserspiegel.</summary>
    internal static float LeafHeight(TrackObject bridge, float d)
    {
        float x = bridge.Reach - MathF.Abs(d); // Abstand vom Scharnier
        float reach = bridge.Reach * MathF.Cos(bridge.Angle);
        if (x <= reach + 1e-3f) return x * MathF.Tan(bridge.Angle);
        return -WaterBelow;
    }

    /// <summary>Tempo-Faktor aus der Steigung unter dem Wagen.</summary>
    private float SlopeFactor(Racer r)
    {
        if (r.OnShortcut || !Track.HasHeight) return 1f;
        float slope = Track.SlopeAt(r.S);
        if (Vector2.Dot(r.Model.Velocity, Track.DirectionAt(r.S)) < 0f) slope = -slope;
        return Math.Clamp(1f - slope * SlopeSpeed, 0.85f, 1.12f);
    }

    /// <summary>In der Luft: kein Gas, keine Haftung, nur etwas Lenken; Drift-Taste = Trick.</summary>
    private void StepAirControl(Racer r, Input.DriverControls drive, float dt)
    {
        r.Model.Heading -= drive.Steer * AirSteer * dt;
        if (drive.Drift && !r.PrevDrift && !r.Trick && r.AirTime >= 0.05f && !r.Disabled)
        {
            r.Trick = true;
            Raise(RaceEventKind.Trick, r.Index, pos: r.Position);
        }
    }

    /// <summary>Senkrechte Bewegung nach dem Fahren: am Boden kleben, an Kuppen abheben, fliegen, landen.</summary>
    private void StepVertical(Racer r, float dt)
    {
        float ground = GroundUnder(r);
        r.Ground = ground;
        if (r.Airborne)
        {
            r.AirTime += dt;
            r.VerticalSpeed -= Gravity * dt;
            r.Height += r.VerticalSpeed * dt;
            if (!r.OnShortcut && Track.IsTunnel(r.S) && r.Height > ground + TunnelClearance - 1.5f)
            {
                r.Height = ground + TunnelClearance - 1.5f;
                r.VerticalSpeed = MathF.Min(0f, r.VerticalSpeed);
            }
            if (CheckSplash(r)) return;
            if (r.Height <= ground) Land(r, ground);
            return;
        }

        // Am Boden: Folgt der Boden einer Wurfparabel nicht mehr (Kuppe, Schanzenkante, Spalt), hebt der Wagen ab.
        float free = r.Height + r.VerticalSpeed * dt - 0.5f * Gravity * dt * dt;
        if (free > ground + 0.02f && !(Track.IsTunnel(r.S) && !r.OnShortcut))
        {
            r.Airborne = true;
            r.AirTime = 0f;
            r.Trick = false;
            r.Height = free;
            r.VerticalSpeed -= Gravity * dt;
            r.Jumps++;
            Raise(RaceEventKind.Jump, r.Index, pos: r.Position);
            CheckSplash(r);
            return;
        }
        if (CheckSplash(r)) return;
        // Am Boden folgt das senkrechte Tempo der Steigung unter dem Wagen (nicht dem Höhenunterschied je Tick, der springt an Schanzenkanten).
        r.VerticalSpeed = Math.Clamp(AlongSpeed(r) * GroundSlope(r), -12f, 16f);
        r.Height = ground;
    }

    private void Land(Racer r, float ground)
    {
        float air = r.AirTime;
        r.Height = ground;
        r.VerticalSpeed = 0f;
        r.Airborne = false;
        if (r.Trick && air >= TrickMinAir && !r.Disabled)
        {
            r.Model.StartTurbo(TrickTurbo);
            AddCharge(r, ChargeTrick);
            Raise(RaceEventKind.TrickLanded, r.Index, pos: r.Position);
        }
        else if (air >= TrickMinAir) Raise(RaceEventKind.Landed, r.Index, pos: r.Position);
        r.Trick = false;
        r.AirTime = 0f;
    }

    /// <summary>Klappbrücke: Wer in den Spalt fällt oder gegen die Klappe knallt, landet im Hafenbecken und wird am anderen Ufer herausgefischt.</summary>
    private bool CheckSplash(Racer r)
    {
        if (r.OnShortcut) return false;
        foreach (var o in _objects)
        {
            if (o.Kind != TrackFeatureKind.Drawbridge) continue;
            float d = Track.Delta(o.S, r.S);
            if (MathF.Abs(d) >= o.Reach) continue;
            float leaf = LeafHeight(o, d);
            bool inWater = r.Height < o.Height - 0.8f;
            bool wall = leaf > -WaterBelow && o.Height + leaf - r.Height > 0.6f && r.Airborne;
            if (!inWater && !wall) continue;
            Splash(r, o);
            return true;
        }
        return false;
    }

    private void Splash(Racer r, TrackObject bridge)
    {
        r.Splashes++;
        Raise(RaceEventKind.Splash, r.Index, pos: r.Position);
        float s = bridge.S + bridge.Reach + 3f;
        float lat = Math.Clamp(r.Lateral, -Track.HalfWidth + r.Radius + 0.5f, Track.HalfWidth - r.Radius - 0.5f);
        r.Position = Track.ToWorld(s, lat);
        r.Model.Heading = ArcadeAngle(Track.DirectionAt(s));
        r.Model.Velocity = Vector2.Zero;
        r.Model.CancelDrift();
        var proj = Track.Project(r.Position, r.Hint);
        r.S = proj.S;
        r.Lateral = proj.Lateral;
        r.Hint = proj.Index;
        r.Airborne = false;
        r.AirTime = 0f;
        r.Trick = false;
        r.VerticalSpeed = 0f;
        r.Height = r.Ground = Track.GroundAt(r.S, r.Lateral);
        r.StopTime = MathF.Max(r.StopTime, SplashStop);
    }

    /// <summary>Stellung eines beweglichen Streckendings; hängt nur von der Rennzeit ab, also rechnet der Gast sie selbst aus.</summary>
    private void PoseObject(TrackObject o)
    {
        switch (o.Kind)
        {
            case TrackFeatureKind.Crab when o.Active:
                // Krabbe läuft seitwärts quer über die Strecke hin und her.
                o.Position = Track.ToWorld(o.S, MathF.Sin(Time * 0.9f + o.Phase) * Track.HalfWidth * 0.8f);
                break;
            case TrackFeatureKind.Bumper:
            {
                // Rollt gemächlich quer über die Strecke.
                float lat = o.Lateral + MathF.Sin(Time * 0.45f + o.Phase) * Track.HalfWidth * 0.35f;
                // Zum Rand bleibt immer eine Lücke, in die auch die Feuerwehr passt (sonst klemmt der Ball Wagen an der Bande fest; Bot-Rennen 10.12.2026).
                float half = MathF.Max(0f, Track.HalfWidth - o.Radius - 6.5f);
                o.Position = Track.ToWorld(o.S, Math.Clamp(lat, -half, half));
                break;
            }
            case TrackFeatureKind.Geyser:
            {
                float t = ((Time + o.Phase) % GeyserPeriod + GeyserPeriod) % GeyserPeriod;
                float burstAt = GeyserPeriod - GeyserBurst;
                o.Erupting = t >= burstAt;
                o.Warning = t >= burstAt - GeyserWarn && t < burstAt ? (t - (burstAt - GeyserWarn)) / GeyserWarn : 0f;
                break;
            }
            case TrackFeatureKind.Sweeper:
            {
                // Arm zeigt im Mittel quer in die Strecke (vom Drehpunkt zur Mitte) und schwenkt nach vorn und hinten.
                float inward = ArcadeAngle(Track.RightAt(o.S) * -o.Side);
                o.Angle = inward + MathF.Sin(Time * MathF.Tau / SweeperPeriod + o.Phase) * SweeperSwing;
                break;
            }
            case TrackFeatureKind.Drawbridge:
            {
                float t = ((Time % DrawbridgeCycle) + DrawbridgeCycle) % DrawbridgeCycle;
                float up;
                if (t < DrawbridgeClosed) up = 0f;
                else if (t < DrawbridgeClosed + DrawbridgeMove) up = (t - DrawbridgeClosed) / DrawbridgeMove;
                else if (t < DrawbridgeClosed + DrawbridgeMove + DrawbridgeOpen) up = 1f;
                else up = 1f - (t - DrawbridgeClosed - DrawbridgeMove - DrawbridgeOpen) / DrawbridgeMove;
                o.Angle = DrawbridgeMaxAngle * (1f - MathF.Cos(MathF.PI * up)) / 2f;
                o.Warning = t >= DrawbridgeClosed - DrawbridgeWarn && t < DrawbridgeClosed ? 1f : 0f;
                break;
            }
        }
    }

    /// <summary>Gummidinge, Geysire, Schwenkarme und Klappbrücken bewegen sich und wirken auf die Wagen.</summary>
    private void StepFunObject(TrackObject o, float dt)
    {
        switch (o.Kind)
        {
            case TrackFeatureKind.Bumper:
            {
                PoseObject(o);
                foreach (var r in _racers) Bounce(o, r);
                break;
            }
            case TrackFeatureKind.Geyser:
            {
                bool was = o.Erupting;
                PoseObject(o);
                if (o.Erupting && !was) Raise(RaceEventKind.GeyserBurst, -1, pos: o.Position);
                if (!o.Erupting) break;
                foreach (var r in _racers)
                {
                    if (r.Airborne || r.OnShortcut || Vector2.Distance(r.Position, o.Position) > o.Radius + r.Radius) continue;
                    if (MathF.Abs(r.Height - o.Height) > 1.5f) continue;
                    r.Airborne = true;
                    r.AirTime = 0f;
                    r.Trick = false;
                    r.VerticalSpeed = GeyserLift;
                    r.Model.Velocity *= 0.75f;
                    r.Model.CancelDrift();
                    r.Jumps++;
                    Raise(RaceEventKind.Launched, r.Index, pos: r.Position);
                }
                break;
            }
            case TrackFeatureKind.Sweeper:
            {
                PoseObject(o);
                var tip = o.Position + ArcadeDir(o.Angle) * o.Reach;
                foreach (var r in _racers)
                {
                    if (r.OnShortcut || r.Height - o.Height > 1.4f) continue;
                    if (DistanceToSegment(r.Position, o.Position, tip) > r.Radius + 0.4f) continue;
                    if (Hit(r, RaceHit.Spin, 0.7f, null)) r.Model.Velocity += Vector2.Normalize(tip - o.Position) * 3f;
                }
                break;
            }
            case TrackFeatureKind.Drawbridge:
            {
                float before = o.Angle;
                PoseObject(o);
                if (before <= 0f && o.Angle > 0f) Raise(RaceEventKind.BridgeOpening, -1, pos: o.Position);
                break;
            }
        }
    }

    /// <summary>Abprallen am Gummiding: Wagen wird ohne Dreher weggeschleudert, schneller als er kam.</summary>
    private void Bounce(TrackObject o, Racer r)
    {
        if (r.OnShortcut || r.Height - o.Height > 1.6f) return;
        var d = r.Position - o.Position;
        float min = o.Radius + r.Radius;
        float dist2 = d.LengthSquared();
        if (dist2 >= min * min || dist2 < 1e-6f) return;
        float dist = MathF.Sqrt(dist2);
        var n = d / dist;
        r.Position += n * (min - dist);
        // Abprallen zur Seite (Rennspiel, kein Flipper): Wagen behält die Fahrtrichtung, verliert etwas Tempo und wird seitlich weggeschubst.
        var right = Track.RightAt(o.S);
        float side = Vector2.Dot(n, right);
        if (MathF.Abs(side) < 0.2f) side = Vector2.Dot(r.Position - Track.PointAt(o.S), right) >= 0f ? -1f : 1f; // frontal: zur Mitte hin
        var push = right * MathF.Sign(side);
        var v = r.Model.Velocity;
        float into = Vector2.Dot(v, n);
        if (into < 0f) v -= n * into;
        v *= 0.8f;
        float lateral = Vector2.Dot(v, push);
        if (lateral < BumperKick) v += push * (BumperKick - lateral);
        r.Model.Velocity = v;
        r.Model.CancelDrift();
        // Ein „Boing“ je Zusammenstoß, nicht je Tick.
        if (o.Cooldown <= 0f) Raise(RaceEventKind.Bounce, r.Index, pos: o.Position);
        o.Cooldown = 0.25f;
    }

    /// <summary>Richtung zu einem Gierwinkel des Fahrmodells (−Z = 0, links positiv); Umkehrung von <see cref="ArcadeAngle"/>.</summary>
    public static Vector2 ArcadeDir(float angle) => new(-MathF.Sin(angle), -MathF.Cos(angle));

    internal static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        var ab = b - a;
        float len2 = ab.LengthSquared();
        float t = len2 > 1e-6f ? Math.Clamp(Vector2.Dot(p - a, ab) / len2, 0f, 1f) : 0f;
        return Vector2.Distance(p, a + ab * t);
    }

    /// <summary>Liegen zwei Höhen nah genug beieinander, dass sich Dinge dort berühren (Brücke über die eigene Strecke)?</summary>
    internal static bool SameLevel(float a, float b, float tolerance = 2.5f) => MathF.Abs(a - b) <= tolerance;

    /// <summary>Höhe des Bodens an einem Weltpunkt, nahe der Stelle <paramref name="hint"/> gesucht.</summary>
    internal float GroundNear(Vector2 p, int hint)
    {
        var proj = Track.Project(p, hint);
        return Track.HeightAt(proj.S);
    }
}
