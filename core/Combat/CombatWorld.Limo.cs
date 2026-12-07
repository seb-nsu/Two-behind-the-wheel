using System;
using System.Collections.Generic;
using System.Numerics;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>
/// Hochzeitslimousine (07.12.2026, GDD 4.2, 4.3, 9). Der Schütze steht im Schiebedach und wirft nur nach hinten:
/// <list type="bullet">
/// <item><b>Gaben statt Eissorten:</b> Rosen, Reis, Konfetti (Taste wie der Sortenwechsel). Reis lässt getroffene Gegner
/// ausrutschen (lange gebremst, kippen zur Seite), die anderen beiden Gaben schaden nur. Mützen zählen nicht.</item>
/// <item><b>Hochzeitsgäste</b> statt Eiskunden: wollen eine bestimmte Gabe. Weil nur nach hinten geworfen wird, muss der
/// Fahrer an ihnen vorbeifahren.</item>
/// <item><b>Dosenkette</b> (Sonderfähigkeit des Wagens): Gegner dicht hinter dem Heck nehmen Schaden, solange die Limousine
/// Tempo hat.</item>
/// <item><b>Brautstrauß</b> (Sonderwaffe): fliegt nach hinten auf den Zielpunkt, alle Gegner im Umkreis stürzen sich darauf,
/// balgen sich und stehen still. Der Fahrer wendet und räumt ab.</item>
/// </list>
/// Gaben: Rosen = <see cref="IceFlavor.Strawberry"/>, Reis = <see cref="IceFlavor.Pistachio"/>, Konfetti = <see cref="IceFlavor.Blueberry"/>.
/// </summary>
public sealed partial class CombatWorld
{
    public const IceFlavor RiceGift = IceFlavor.Pistachio;
    /// <summary>Reis lässt ausrutschen (<see cref="ProjectilePool.SlipSlowFactor"/>, <see cref="ProjectilePool.SlipKnock"/>).</summary>

    /// <summary>Dosenkette: Bereich hinter dem Heck (Abstand von der Wagenmitte) und Schaden je Treffer.</summary>
    public const float CansFrom = 2.4f;
    public const float CansTo = 7f;
    public const float CansHalfWidth = 1.4f;
    public const float CansDamage = 16f;
    public const float CansCooldown = 0.35f;
    public const float CansMinSpeed = 5f;
    /// <summary>Ladung des Straußes je Dosenketten-Abschuss.</summary>
    public const float BouquetChargePerCansKill = 0.006f;
    /// <summary>Zusätzliche Ladung je bedientem Hochzeitsgast (zur allgemeinen <see cref="SpecialChargePerOrder"/>).</summary>
    public const float BouquetChargePerGuest = 0.1f;

    public const float BouquetRange = 24f;
    public const float BouquetFlightSeconds = 0.7f;
    public const float BouquetRadius = 9f;
    public const float BouquetBrawlSeconds = 3.5f;
    public const float BouquetPull = 10f;
    public const float BouquetDamage = 15f;

    private readonly List<(Vector2 Target, float Time)> _bouquets = new(2);

    public int CansKills { get; private set; }
    public int BouquetShots { get; private set; }
    public int GuestsServed { get; private set; }
    public bool BouquetReady => VehicleSpecial == VehicleSpecialWeapon.Bouquet && SpecialCharge >= 1f;
    /// <summary>Würfe dieses Ticks (Zielstelle) für die Optik (Aufrufer leert).</summary>
    public List<Vector2> BouquetLaunches { get; } = new(2);
    /// <summary>Zielstelle des letzten Straußes (Testskripte, Bot).</summary>
    public Vector2 LastBouquetTarget { get; private set; }

    /// <summary>Dosenkette am Heck: Gegner direkt hinter der Limousine scheppern mit.</summary>
    private void TickCans(in VehicleSnapshot v)
    {
        if (!IsLimo || v.Airborne) return;
        float speed = v.Velocity.Length();
        if (speed < CansMinSpeed) return;
        Vector2 back = -v.Forward, right = v.Right;
        Enemies.QueryRadius(v.Pos + back * ((CansFrom + CansTo) * 0.5f), (CansTo - CansFrom) * 0.5f + CansHalfWidth + 1f, _query);
        // Bei vollem Tempo (ab etwa 15 m/s) reicht ein Scheppern für einen Kleingegner.
        float dmg = CansDamage * MathF.Min(1.3f, speed / 12f);
        foreach (int i in _query)
        {
            ref var e = ref Enemies[i];
            if (e.WheelCooldown > 0f || e.Aloft || e.Hidden || e.Clinging) continue;
            Vector2 d = e.Pos - v.Pos;
            float b = Vector2.Dot(d, back);
            if (b < CansFrom - e.Radius || b > CansTo + e.Radius || MathF.Abs(Vector2.Dot(d, right)) > CansHalfWidth + e.Radius) continue;
            Enemies.DamageFrom(i, dmg, DamageSource.Cans, v.Pos);
            e.WheelCooldown = CansCooldown;
            if (!e.Immune(EnemyImmunity.Knockback)) e.Knock += right * (Vector2.Dot(d, right) >= 0f ? 3f : -3f);
        }
    }

    private void OnLimoKill(in EnemyDeath d)
    {
        if (!IsLimo || d.Source != DamageSource.Cans) return;
        CansKills++;
        AddSpecialCharge(BouquetChargePerCansKill);
    }

    /// <summary>Solo-Automatik bei der Limousine: Gabe für den Gast auf der Wurflinie, sonst Reis.</summary>
    private IceFlavor AutoGiftFor(Vector2 origin, Vector2 aim)
    {
        var want = AutoFlavorFor(origin, aim, customersOnly: true);
        return want != IceFlavor.None ? want : RiceGift;
    }

    /// <summary>Sondertaste: Brautstrauß auf die Zielstelle (nur hinten, sonst direkt hinter das Heck).</summary>
    private bool TryFireBouquet(in VehicleSnapshot v, Vector2 aim)
    {
        if (!BouquetReady) return false;
        Vector2 d = aim - v.Pos;
        float rel = d.LengthSquared() > 0.01f ? FiringArc.Wrap(MathF.Atan2(-d.X, -d.Y) - v.Heading) : 0f;
        Vector2 target;
        if (d.LengthSquared() < 0.01f || !Arc.Allows(rel)) target = v.Pos - v.Forward * 14f;
        else
        {
            float len = d.Length();
            target = len > BouquetRange ? v.Pos + d / len * BouquetRange : aim;
        }
        _bouquets.Add((target, BouquetFlightSeconds));
        BouquetLaunches.Add(target);
        LastBouquetTarget = target;
        SpecialCharge = 0f;
        BouquetShots++;
        return true;
    }

    private void TickBouquets(float dt)
    {
        for (int k = _bouquets.Count - 1; k >= 0; k--)
        {
            var (target, t) = _bouquets[k];
            t -= dt;
            if (t > 0f) { _bouquets[k] = (target, t); continue; }
            _bouquets.RemoveAt(k);
            Brawl(target);
        }
    }

    /// <summary>Alle im Umkreis stürzen sich auf den Strauß: ziehen zur Mitte und stehen balgend still.</summary>
    public int Brawl(Vector2 at)
    {
        Enemies.QueryRadius(at, BouquetRadius, _query);
        int n = 0;
        foreach (int i in _query)
        {
            ref var e = ref Enemies[i];
            if (e.Hp <= 0f || e.Hidden) continue;
            Vector2 to = at - e.Pos;
            float len = to.Length();
            if (len > 0.5f && !e.Immune(EnemyImmunity.Knockback)) e.Knock += to / len * MathF.Min(BouquetPull, len * 2f);
            if (!e.Immune(EnemyImmunity.Stun)) e.StunTimer = MathF.Max(e.StunTimer, BouquetBrawlSeconds);
            Enemies.DamageFrom(i, BouquetDamage, DamageSource.Bouquet, at);
            n++;
        }
        Blasts.Add(new BlastEvent(at, BouquetRadius, BlastKind.Bouquet));
        return n;
    }
}
