using System;
using System.Collections.Generic;
using System.Numerics;
using ZweiAmSteuer.Core.Stats;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>Schild des Fahrlehrers (GDD 4.2).</summary>
public enum DrivingSign : byte
{
    None, Left, Right, Stop,
    /// <summary>
    /// Abzweigung: links oder rechts, der Fahrer entscheidet (Gutachten 11.12.2026, Punkt 17: die festen Ansagen nehmen
    /// dem Fahrer die Entscheidung). Jede Richtung besteht.
    /// </summary>
    Fork,
}

/// <summary>Ablauf einer Fahrlehrer-Ansage.</summary>
public enum SignPhase : byte
{
    /// <summary>Keine Ansage, der Prüfungsbogen blättert.</summary>
    Idle,
    /// <summary>Der Prüfungsbogen nennt die nächste Ansage; der Schütze entscheidet, wann er das Schild hochhält.</summary>
    Pending,
    /// <summary>Schild ist oben, der Fahrer hat <see cref="CombatWorld.SignWindow"/> Sekunden.</summary>
    Shown,
}

/// <summary>Ergebnis einer Ansage, für Ton und Einblendung.</summary>
public enum SignOutcome : byte
{
    Passed,
    /// <summary>Zu spät oder falsch herum.</summary>
    Failed,
    /// <summary>Stopp, aber der Fahrlehrer hat selbst gebremst: zählt nicht.</summary>
    TeacherBraked,
    /// <summary>Der Schütze hat das Schild nicht hochgehalten.</summary>
    Expired,
}

/// <summary>Ein Leitkegel des Pylonen-Parcours.</summary>
public struct Cone
{
    public Vector2 Pos;
    /// <summary>Fliegt (gerammt): Geschwindigkeit, sonst null.</summary>
    public Vector2 Vel;
    public float Life;
    public float Hp;
    public bool Flying => Vel != Vector2.Zero;
}

/// <summary>
/// Fahrschulwagen (08.12.2026, GDD 4.2, 4.3, 9, Plan 6.9). Der Schütze ist der Fahrlehrer:
/// <list type="bullet">
/// <item><b>Fahrlehrer-Ansagen</b> statt Eissorten und Kunden: Der Prüfungsbogen nennt die nächste Ansage (Links, Rechts,
/// Stopp). Der Schütze hält das Schild mit der Sortentaste hoch, wenn es passt; dann hat der Fahrer 4 s. Befolgt =
/// Prüfungspunkt (Trinkgeld, XP, Ladung). Solo hält die Automatik das Schild sofort hoch.</item>
/// <item><b>Doppelpedal:</b> Der Schütze bremst mit (das Spiel legt die Bremse auf die Fahrsteuerung). Ein Stopp, bei dem
/// der Lehrer bremsen musste, zählt nicht.</item>
/// <item><b>Pylonen-Parcours</b> (Sonderwaffe): Eine Reihe Leitkegel quer zur Wurfrichtung hält Gegner auf.
/// Fährt der Wagen einen Kegel um, fliegt der als Geschoss weiter.</item>
/// </list>
/// Rollentausch mit halber Abklingzeit steht in <see cref="Vehicles.SwapCooldown"/>.
/// </summary>
public sealed partial class CombatWorld
{
    public const float SignFirstAt = 15f;
    public const float SignPauseMin = 8f;
    public const float SignPauseMax = 13f;
    /// <summary>So lange wartet die Ansage auf den Schützen, dann verfällt sie (ohne Strafe).</summary>
    public const float SignPendingSeconds = 8f;
    public const float SignWindow = 4f;
    /// <summary>Links/Rechts: so weit muss der Wagen in die Richtung drehen (rad, gut 60°).</summary>
    public const float SignTurnNeeded = 1.05f;
    /// <summary>Stopp: darunter steht der Wagen; vorher muss er schneller als <see cref="SignStopMoving"/> gewesen sein.</summary>
    public const float SignStopSpeed = 1.5f;
    public const float SignStopMoving = 4f;
    public const int SignTips = 2;
    public const int SignXp = 10;
    public const float ConeChargePerSign = 0.12f;
    /// <summary>Anteil der Ansagen, die eine Abzweigung (Wahl zwischen zwei Richtungen) sind.</summary>
    public const float SignForkChance = 0.3f;

    public const int ConeCount = 7;
    public const float ConeSpacing = 1.7f;
    public const float ConeRange = 22f;
    public const float ConeLife = 14f;
    public const float ConeHp = 40f;
    /// <summary>Ein Gegner am Kegel nutzt ihn so stark ab (je Sekunde).</summary>
    public const float ConeWear = 10f;
    public const float ConeBlockRadius = 0.9f;
    public const float ConeKickRadius = 2.4f;
    public const float ConeKickMinSpeed = 5f;
    public const float ConeFlySpeed = 26f;
    public const float ConeFlySeconds = 1.1f;
    public const float ConeHitRadius = 1.1f;
    public const float ConeDamage = 50f;

    private readonly List<Cone> _cones = new(ConeCount * 2);
    private float _signTimer = SignFirstAt;
    private float _signYaw;
    private float _signLastHeading;
    private bool _signMoved;
    private bool _signTeacherBraked;

    public bool IsDrivingSchool => _vehicleKind == VehicleKind.DrivingSchool;

    /// <summary>Der Fahrlehrer (Schütze) tritt gerade auf seine Bremse (vom Spiel je Tick gesetzt).</summary>
    public bool TeacherBraking { get; set; }
    public DrivingSign Sign { get; private set; }
    public SignPhase SignPhase { get; private set; }
    /// <summary>Restzeit der aktuellen Phase (Pending: bis die Ansage verfällt, Shown: bis das Fenster zu ist).</summary>
    public float SignTimeLeft { get; private set; }
    public int SignsPassed { get; private set; }
    public int SignsFailed { get; private set; }
    public int SignsExpired { get; private set; }
    public int TeacherBrakeStops { get; private set; }
    public int ConeShots { get; private set; }
    public int ConesKicked { get; private set; }
    public bool ConesReady => VehicleSpecial == VehicleSpecialWeapon.Cones && SpecialCharge >= 1f;
    public ReadOnlySpan<Cone> Cones => System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_cones);
    /// <summary>Ergebnisse dieses Ticks für Ton und Einblendung (Aufrufer leert).</summary>
    public List<(DrivingSign Sign, SignOutcome Outcome)> SignResults { get; } = new(2);
    /// <summary>Befolgte Ansage: Trinkgeld für den Lauf (wie <see cref="CustomerServed"/>).</summary>
    public event Action<int>? SignPassed;

    /// <summary>Gast: Ansage und Kegel vom Host.</summary>
    public void SetReplicaSign(DrivingSign sign, SignPhase phase, float timeLeft)
    {
        Sign = sign;
        SignPhase = phase;
        SignTimeLeft = timeLeft;
    }

    public void SetReplicaCones(ReadOnlySpan<Cone> cones)
    {
        _cones.Clear();
        foreach (var c in cones) _cones.Add(c);
    }

    /// <summary>Tests und Bot: sofort die nächste Ansage auf den Prüfungsbogen legen (eine laufende verfällt ohne Wertung).</summary>
    public void ForceSign(DrivingSign sign)
    {
        if (!IsDrivingSchool || sign == DrivingSign.None) return;
        Sign = sign;
        SignPhase = SignPhase.Pending;
        SignTimeLeft = SignPendingSeconds;
    }

    /// <summary>Sortentaste im Fahrschulwagen: Schild hochhalten, wenn eine Ansage wartet.</summary>
    public bool RaiseSign()
    {
        if (!IsDrivingSchool || SignPhase != SignPhase.Pending) return false;
        SignPhase = SignPhase.Shown;
        SignTimeLeft = SignWindow;
        _signYaw = 0f;
        _signLastHeading = _vehicle.Heading;
        _signMoved = _vehicle.Velocity.Length() > SignStopMoving;
        _signTeacherBraked = false;
        return true;
    }

    private void TickInstructor(in VehicleSnapshot v, float dt)
    {
        if (!IsDrivingSchool) return;
        switch (SignPhase)
        {
            case SignPhase.Idle:
                if (!SpawningEnabled) return;
                _signTimer -= dt;
                if (_signTimer > 0f) return;
                if (Rng.NextFloat() < SignForkChance) Sign = DrivingSign.Fork;
                else
                {
                    Sign = (DrivingSign)(1 + (int)Rng.Range(0f, 3f));
                    if (Sign > DrivingSign.Stop) Sign = DrivingSign.Stop;
                }
                SignPhase = SignPhase.Pending;
                SignTimeLeft = SignPendingSeconds;
                if (AutoFlavor) RaiseSign();
                return;
            case SignPhase.Pending:
                SignTimeLeft -= dt;
                if (SignTimeLeft <= 0f) Finish(SignOutcome.Expired);
                return;
            case SignPhase.Shown:
                SignTimeLeft -= dt;
                float speed = v.Velocity.Length();
                if (speed > SignStopMoving) _signMoved = true;
                if (TeacherBraking) _signTeacherBraked = true;
                _signYaw += FiringArc.Wrap(v.Heading - _signLastHeading);
                _signLastHeading = v.Heading;
                switch (Sign)
                {
                    case DrivingSign.Left when _signYaw >= SignTurnNeeded:
                    case DrivingSign.Right when _signYaw <= -SignTurnNeeded:
                    case DrivingSign.Fork when MathF.Abs(_signYaw) >= SignTurnNeeded:
                        Finish(SignOutcome.Passed);
                        return;
                    case DrivingSign.Left when _signYaw <= -SignTurnNeeded:
                    case DrivingSign.Right when _signYaw >= SignTurnNeeded:
                        Finish(SignOutcome.Failed);
                        return;
                    case DrivingSign.Stop when _signMoved && speed < SignStopSpeed:
                        Finish(_signTeacherBraked ? SignOutcome.TeacherBraked : SignOutcome.Passed);
                        return;
                }
                if (SignTimeLeft <= 0f) Finish(SignOutcome.Failed);
                return;
        }
    }

    private void Finish(SignOutcome outcome)
    {
        SignResults.Add((Sign, outcome));
        switch (outcome)
        {
            case SignOutcome.Passed:
                SignsPassed++;
                // Ein Prüfungspunkt zählt wie ein bedienter Kunde: Trinkgeld-Kette, Trinkgeldglas, Tagesauftrag.
                Report.OrdersServed++;
                AddSpecialCharge(ConeChargePerSign);
                _xpRemainder += SignXp * Stats[StatId.XpGain];
                int whole = (int)_xpRemainder;
                _xpRemainder -= whole;
                if (whole > 0) Resources.AddXp(whole);
                SignPassed?.Invoke(SignTips);
                break;
            case SignOutcome.TeacherBraked:
                TeacherBrakeStops++;
                SignsFailed++;
                break;
            case SignOutcome.Expired:
                SignsExpired++;
                break;
            default:
                SignsFailed++;
                break;
        }
        Sign = DrivingSign.None;
        SignPhase = SignPhase.Idle;
        SignTimeLeft = 0f;
        _signTimer = Rng.Range(SignPauseMin, SignPauseMax);
    }

    /// <summary>Sondertaste: Pylonen-Parcours quer zur Wurfrichtung auf die Zielstelle (außerhalb des Schussfelds 12 m voraus).</summary>
    private bool TryFireCones(in VehicleSnapshot v, Vector2 aim)
    {
        if (!ConesReady) return false;
        Vector2 d = aim - v.Pos;
        float rel = d.LengthSquared() > 0.01f ? FiringArc.Wrap(MathF.Atan2(-d.X, -d.Y) - v.Heading) : 0f;
        Vector2 center;
        if (d.LengthSquared() < 4f || !Arc.Allows(rel)) center = v.Pos + v.Forward * 12f;
        else
        {
            float len = d.Length();
            center = len > ConeRange ? v.Pos + d / len * ConeRange : aim;
        }
        Vector2 along = center - v.Pos;
        along = along.LengthSquared() > 0.01f ? Vector2.Normalize(along) : v.Forward;
        var across = new Vector2(-along.Y, along.X);
        float lim = ArenaHalfExtent - 1f;
        for (int k = 0; k < ConeCount; k++)
        {
            var p = center + across * ((k - (ConeCount - 1) * 0.5f) * ConeSpacing);
            _cones.Add(new Cone { Pos = Vector2.Clamp(p, new Vector2(-lim), new Vector2(lim)), Life = ConeLife, Hp = ConeHp });
        }
        Blasts.Add(new BlastEvent(center, ConeCount * ConeSpacing * 0.5f, BlastKind.Cones));
        SpecialCharge = 0f;
        ConeShots++;
        return true;
    }

    private void TickCones(in VehicleSnapshot v, float dt)
    {
        if (_cones.Count == 0) return;
        float speed = v.Velocity.Length();
        for (int k = _cones.Count - 1; k >= 0; k--)
        {
            var c = _cones[k];
            c.Life -= dt;
            if (c.Flying) FlyCone(ref c, dt);
            else
            {
                // Umgefahren: fliegt in Fahrtrichtung weiter.
                if (!v.Airborne && speed >= ConeKickMinSpeed && Vector2.DistanceSquared(c.Pos, v.Pos) < ConeKickRadius * ConeKickRadius)
                {
                    c.Vel = v.Velocity / speed * MathF.Max(ConeFlySpeed, speed * 1.4f);
                    c.Life = ConeFlySeconds;
                    ConesKicked++;
                }
                else BlockAtCone(ref c, dt);
            }
            if (c.Life <= 0f || c.Hp <= 0f) _cones.RemoveAt(k);
            else _cones[k] = c;
        }
    }

    /// <summary>Stehender Kegel: Gegner kommen nicht hindurch und nutzen ihn dabei ab; Schwergewichte werfen ihn um.</summary>
    private void BlockAtCone(ref Cone c, float dt)
    {
        Enemies.QueryRadius(c.Pos, ConeBlockRadius + 1.5f, _query);
        foreach (int i in _query)
        {
            ref var e = ref Enemies[i];
            if (e.Hp <= 0f || e.Hidden || e.Aloft || e.Clinging) continue;
            Vector2 d = e.Pos - c.Pos;
            float min = ConeBlockRadius + e.Radius;
            float dist = d.Length();
            if (dist >= min) continue;
            if (e.Immune(EnemyImmunity.Knockback))
            {
                c.Hp = 0f; // Boss und Co. walzen den Kegel um
                return;
            }
            Vector2 n = dist > 0.01f ? d / dist : new Vector2(1f, 0f);
            e.Pos = c.Pos + n * min;
            c.Hp -= ConeWear * dt;
        }
    }

    /// <summary>Fliegender Kegel: trifft alles auf dem Weg einmal, fliegt weiter.</summary>
    private void FlyCone(ref Cone c, float dt)
    {
        c.Pos += c.Vel * dt;
        Enemies.QueryRadius(c.Pos, ConeHitRadius + 1.5f, _query);
        foreach (int i in _query)
        {
            ref var e = ref Enemies[i];
            if (e.Hp <= 0f || e.Hidden || e.Aloft || e.WheelCooldown > 0f) continue;
            if (Vector2.DistanceSquared(e.Pos, c.Pos) > (ConeHitRadius + e.Radius) * (ConeHitRadius + e.Radius)) continue;
            Enemies.DamageFrom(i, ConeDamage, DamageSource.Cone, c.Pos - c.Vel * 0.05f);
            e.WheelCooldown = 0.5f;
            if (!e.Immune(EnemyImmunity.Knockback)) e.Knock += Vector2.Normalize(c.Vel) * 6f;
        }
    }
}
