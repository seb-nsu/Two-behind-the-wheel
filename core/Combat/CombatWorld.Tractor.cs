using System;
using System.Collections.Generic;
using System.Numerics;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>Eine Schnittgut-Wolke für die Optik: wo, wie groß.</summary>
public readonly record struct ClippingCloud(Vector2 Pos, float Radius);

/// <summary>
/// Rasenmäher-Traktor (07.12.2026, GDD 4.2, 4.3, 9). Der Fahrer mäht, der Schütze verwaltet den Korb:
/// <list type="bullet">
/// <item><b>Mähwerk:</b> Kleingegner direkt vor und unter dem Traktor werden gemäht, solange er rollt (Fahrer-Werkzeug
/// neben dem Rammen).</item>
/// <item><b>Grasfangkorb:</b> Was gemäht oder gerammt wird, füllt den Korb. Der Schütze leert ihn mit der Sortentaste
/// gezielt als Schnittgut-Wolke auf den Zielpunkt: blendet (kurz betäubt) und bremst lange. Ist der Korb voll, verstopft
/// das Mähwerk, bis er geleert ist. Ein voller Korb lädt die Heuballen-Walze am meisten.</item>
/// <item><b>Kleingärtner</b> statt Eiskunden: wollen Mulch. Die Wolke bedient sie, der Softeis-Schuss nicht.</item>
/// <item><b>Heuballen-Walze</b> (Sonderwaffe): rollt in Zielrichtung (Schussfeld rundum), walzt platt, schiebt die
/// Überlebenden vor sich her und zerplatzt am Ende zu einer großen Wolke.</item>
/// </list>
/// </summary>
public sealed partial class CombatWorld
{
    /// <summary>Mähwerk: Gegner bis zu diesem Radius (Kleingegner) zählen als mähbar.</summary>
    public const float MowMaxEnemyRadius = 0.75f;
    public const float MowReach = 3.2f;
    public const float MowHalfWidth = 1.4f;
    public const float MowDamagePerSecond = 240f;
    public const float MowMinSpeed = 2f;

    /// <summary>Füllung je gemähtem oder gerammtem Kleingegner (Elite und Boss mehr).</summary>
    public const float BasketPerKill = 0.03f;
    public const float BasketPerElite = 0.15f;
    /// <summary>Unter dieser Füllung lässt sich der Korb nicht leeren (sonst Dauerfeuer ohne Absprache).</summary>
    public const float BasketMinEmpty = 0.2f;
    /// <summary>Wurfweite der Schnittgut-Wolke.</summary>
    public const float ClippingRange = 16f;
    public const float ClippingRadiusMin = 3f;
    public const float ClippingRadiusFull = 7f;
    public const float ClippingSlowSeconds = 2.5f;
    public const float ClippingBlindSeconds = 0.6f;
    /// <summary>Ladung der Walze bei vollem Korb (anteilig bei weniger).</summary>
    public const float HayChargePerFullBasket = 0.3f;

    public const float HayBaleSpeed = 15f;
    public const float HayBaleRange = 38f;
    public const float HayBaleHalfWidth = 1.7f;
    public const float HayBaleDamage = 75f;
    public const float HayBaleKnockback = 9f;
    public const float HayBaleBurstRadius = 5f;
    public const float HayBaleBurstDamage = 30f;

    /// <summary>Grasfangkorb 0..1.</summary>
    public float Basket { get; private set; }
    public bool MowerClogged => IsTractor && Basket >= 1f;
    public int BasketsEmptied { get; private set; }
    public int MowKills { get; private set; }
    public int ClogSeconds => (int)_clogTime;
    public int HayBaleShots { get; private set; }
    public bool HayBaleReady => VehicleSpecial == VehicleSpecialWeapon.HayBale && SpecialCharge >= 1f;
    private float _clogTime;

    /// <summary>Wolken dieses Ticks für die Optik (Aufrufer leert).</summary>
    public List<ClippingCloud> ClippingClouds { get; } = new(2);
    /// <summary>Korb ist gerade vollgelaufen (Aufrufer leert): Hinweis „Mähwerk verstopft“.</summary>
    public bool ClogStarted { get; set; }

    /// <summary>Gast: Korb vom Host.</summary>
    public void SetReplicaBasket(float fill) => Basket = fill;

    private void FillBasket(float amount)
    {
        if (!IsTractor || amount <= 0f || Basket >= 1f) return;
        Basket = MathF.Min(1f, Basket + amount);
        if (Basket >= 1f) ClogStarted = true;
    }

    /// <summary>Gemähte und gerammte Gegner landen im Korb, solange er nicht voll ist.</summary>
    private void FeedBasket(in EnemyDeath d)
    {
        if (!IsTractor) return;
        if (d.Source != DamageSource.Mower && d.Source != DamageSource.Ram) return;
        if (d.Source == DamageSource.Mower) MowKills++;
        FillBasket(d.Boss ? 0.5f : d.Elite ? BasketPerElite : BasketPerKill);
    }

    /// <summary>Mähwerk: Kleingegner vor und unter dem Traktor nehmen Schaden, solange er rollt und der Korb nicht voll ist.</summary>
    private void TickMower(in VehicleSnapshot v, float dt)
    {
        if (!IsTractor) return;
        if (MowerClogged) { _clogTime += dt; return; }
        if (v.Airborne || v.Velocity.Length() < MowMinSpeed) return;
        Vector2 fwd = v.Forward, right = v.Right;
        Enemies.QueryRadius(v.Pos + fwd * 1f, MowReach + 0.5f, _query);
        foreach (int i in _query)
        {
            ref var e = ref Enemies[i];
            if (e.Radius > MowMaxEnemyRadius || e.Aloft || e.Hidden || e.Clinging) continue;
            Vector2 d = e.Pos - v.Pos;
            float f = Vector2.Dot(d, fwd);
            if (f < -1.2f || f > MowReach || MathF.Abs(Vector2.Dot(d, right)) > MowHalfWidth + e.Radius) continue;
            Enemies.DamageFrom(i, MowDamagePerSecond * dt, DamageSource.Mower, v.Pos);
        }
    }

    /// <summary>
    /// Sortentaste beim Traktor: Korb auf den Zielpunkt leeren. Die Wolke blendet und bremst Gegner, bedient
    /// Kleingärtner darin und lädt die Walze nach Füllung. False, wenn zu wenig im Korb ist.
    /// </summary>
    public bool EmptyBasket(Vector2 origin, Vector2 aim)
    {
        if (!IsTractor || Basket < BasketMinEmpty) return false;
        Vector2 d = aim - origin;
        float len = d.Length();
        Vector2 at = len > ClippingRange ? origin + d / len * ClippingRange : aim;
        float fill = Basket;
        float r = ClippingRadiusMin + (ClippingRadiusFull - ClippingRadiusMin) * fill;
        Clippings(at, r);
        for (int i = 0; i < Customers.Count; i++)
        {
            ref var c = ref Customers[i];
            if (c.State == CustomerState.Waiting && Vector2.DistanceSquared(c.Pos, at) <= (r + 1f) * (r + 1f)) Serve(i, c.Wants);
        }
        AddSpecialCharge(HayChargePerFullBasket * fill);
        Basket = 0f;
        BasketsEmptied++;
        return true;
    }

    /// <summary>Schnittgut-Wolke: kurz betäubt (geblendet) und lange gebremst.</summary>
    private void Clippings(Vector2 at, float r)
    {
        Enemies.QueryRadius(at, r, _query);
        foreach (int i in _query)
        {
            ref var e = ref Enemies[i];
            if (e.Hp <= 0f) continue;
            if (!e.Immune(EnemyImmunity.Slow)) e.SlowTimer = MathF.Max(e.SlowTimer, ClippingSlowSeconds);
            if (!e.Immune(EnemyImmunity.Stun)) e.StunTimer = MathF.Max(e.StunTimer, ClippingBlindSeconds);
        }
        ClippingClouds.Add(new ClippingCloud(at, r));
        Blasts.Add(new BlastEvent(at, r, BlastKind.Clippings));
    }

    /// <summary>Solo-Automatik beim Traktor: Kleingärtner in Wurfweite zuerst, sonst bei fast vollem Korb in den dichtesten Pulk.</summary>
    private void AutoEmptyBasket(Vector2 origin, Vector2 aim)
    {
        if (Basket < BasketMinEmpty) return;
        foreach (ref readonly var c in Customers.Items)
        {
            if (c.State == CustomerState.Waiting && Vector2.Distance(c.Pos, origin) <= ClippingRange)
            {
                EmptyBasket(origin, c.Pos);
                return;
            }
        }
        if (Basket < 0.8f) return;
        Vector2 dir = aim - origin;
        Vector2 target = dir.LengthSquared() > 0.01f ? origin + Vector2.Normalize(dir) * MathF.Min(dir.Length(), ClippingRange) : origin;
        int best = 0;
        for (int i = 0; i < Enemies.Count; i++)
        {
            ref readonly var e = ref Enemies[i];
            if (Vector2.DistanceSquared(e.Pos, origin) > ClippingRange * ClippingRange) continue;
            Enemies.QueryRadius(e.Pos, ClippingRadiusFull * 0.7f, _query);
            if (_query.Count > best) { best = _query.Count; target = e.Pos; }
        }
        EmptyBasket(origin, target);
    }

    /// <summary>Sondertaste: Heuballen-Walze in Zielrichtung (Schussfeld rundum).</summary>
    private bool TryFireHayBale(in VehicleSnapshot v, Vector2 aim)
    {
        if (!HayBaleReady) return false;
        Vector2 dir = aim - v.Pos;
        dir = dir.LengthSquared() > 0.01f ? Vector2.Normalize(dir) : v.Forward;
        var from = v.Pos + dir * 2.4f;
        _press.Add(new PressBlock { Kind = RollKind.HayBale, Pos = from, Dir = dir, Life = HayBaleRange / HayBaleSpeed, Hit = new List<ushort>(32) });
        PressLaunches.Add(new PressLaunch(from, dir, RollKind.HayBale));
        SpecialCharge = 0f;
        HayBaleShots++;
        return true;
    }
}
