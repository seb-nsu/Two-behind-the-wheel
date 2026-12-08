using System;
using System.Collections.Generic;
using System.Numerics;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>Familienpizza auf ihrem Weg: prallt von Gegner zu Gegner.</summary>
public struct FamilyPizzaDisc
{
    public Vector2 Pos;
    public Vector2 Dir;
    public float Life;
    public int Bounces;
    public List<ushort> Hit;
}

/// <summary>
/// Pizza-Roller mit Beiwagen (08.12.2026, GDD 4.2, 4.3, 9). Der Schütze sitzt im Beiwagen rechts und wirft nur zur Seite:
/// <list type="bullet">
/// <item><b>Pizza-Ofen</b> im Beiwagen: backt eine Pizza nach der anderen (höchstens <see cref="OvenCapacity"/>). Jede Pizza
/// kühlt ab, sobald sie fertig ist; die älteste fliegt zuerst. Ist der Ofen voll, backt er nicht weiter.</item>
/// <item><b>Lieferung als Frisbee</b> (Sortentaste): die älteste Pizza fliegt flach auf den Zielpunkt. Trifft sie einen
/// Besteller an der Haustür, ist geliefert; heiß (über <see cref="PizzaHotThreshold"/>) gibt es Trinkgeld und Ladung extra.
/// Gegner auf der Bahn fangen die Pizza ab (sie nehmen Schaden). Kalte Pizzen sind also gute Wurfgeschosse.</item>
/// <item><b>Besteller</b> statt Eiskunden: wollen irgendeine Pizza, das Softeis des Hauptschusses (Peperoni) bedient nicht.</item>
/// <item><b>Familienpizza</b> (Sonderwaffe): riesige Pizza zur Seite, prallt bis zu <see cref="FamilyPizzaBounces"/>-mal von
/// Gegner zu Gegner.</item>
/// </list>
/// </summary>
public sealed partial class CombatWorld
{
    public const int OvenCapacity = 3;
    public const float OvenBakeSeconds = 4.5f;
    /// <summary>So lange braucht eine fertige Pizza von heiß bis kalt.</summary>
    public const float PizzaCoolSeconds = 28f;
    public const float PizzaHotThreshold = 0.5f;
    public const float PizzaSpeed = 24f;
    public const float PizzaRange = 24f;
    public const float PizzaRadius = 0.7f;
    public const float PizzaDamage = 45f;
    public const float PizzaPush = 6f;
    /// <summary>Heiß geliefert: zusätzliches Trinkgeld und zusätzliche Ladung (zur allgemeinen <see cref="SpecialChargePerOrder"/>).</summary>
    public const int PizzaHotTips = 2;
    public const float PizzaHotCharge = 0.12f;
    public const float PizzaColdCharge = 0.02f;

    public const float FamilyPizzaSpeed = 26f;
    public const float FamilyPizzaRange = 26f;
    public const float FamilyPizzaDamage = 60f;
    public const int FamilyPizzaBounces = 14;
    public const float FamilyPizzaBounceRange = 10f;
    public const float FamilyPizzaHitRadius = 1.4f;

    /// <summary>Hitze der fertigen Pizzen im Ofen (0..1), älteste zuerst.</summary>
    private readonly List<float> _oven = new(OvenCapacity);
    private float _bake;
    private readonly List<FamilyPizzaDisc> _familyPizzas = new(2);
    private int _serveBonusTips;

    /// <summary>Fertige Pizzen im Ofen.</summary>
    public int OvenCount => _oven.Count;
    /// <summary>Hitze der ältesten Pizza (die als Nächste fliegt), 0 wenn der Ofen leer ist.</summary>
    public float OvenHeat => _oven.Count > 0 ? _oven[0] : 0f;
    /// <summary>Fortschritt der Pizza, die gerade backt (0..1).</summary>
    public float OvenBake => _bake / OvenBakeSeconds;
    public int PizzasThrown { get; private set; }
    public int PizzasHot { get; private set; }
    public int PizzasCold { get; private set; }
    public int FamilyPizzaShots { get; private set; }
    public int FamilyPizzaHits { get; private set; }
    public bool FamilyPizzaReady => VehicleSpecial == VehicleSpecialWeapon.FamilyPizza && SpecialCharge >= 1f;
    /// <summary>Würfe dieses Ticks für die Optik: Start und Richtung (Aufrufer leert).</summary>
    public List<(Vector2 From, Vector2 Dir)> FamilyPizzaLaunches { get; } = new(2);
    /// <summary>Wo die Familienpizzen gerade sind (Optik beim Host).</summary>
    public ReadOnlySpan<FamilyPizzaDisc> FamilyPizzas => System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_familyPizzas);

    /// <summary>Gast: Ofen vom Host (Anzahl, Hitze der ältesten).</summary>
    public void SetReplicaOven(int count, float heat)
    {
        _oven.Clear();
        for (int i = 0; i < count; i++) _oven.Add(heat);
    }

    /// <summary>Ofen backt, fertige Pizzen kühlen ab.</summary>
    private void TickOven(float dt)
    {
        if (!IsPizza) return;
        for (int i = 0; i < _oven.Count; i++) _oven[i] = MathF.Max(0f, _oven[i] - dt / PizzaCoolSeconds);
        if (_oven.Count >= OvenCapacity) { _bake = 0f; return; }
        _bake += dt;
        if (_bake < OvenBakeSeconds) return;
        _bake = 0f;
        _oven.Add(1f);
    }

    /// <summary>Für Tests: Ofen sofort füllen.</summary>
    public void FillOven(float heat = 1f)
    {
        _oven.Clear();
        for (int i = 0; i < OvenCapacity; i++) _oven.Add(heat);
    }

    /// <summary>Sortentaste beim Roller: älteste Pizza als Frisbee auf den Zielpunkt (nur zur Seite). False ohne Pizza oder außerhalb des Schussfelds.</summary>
    public bool ThrowPizza(in VehicleSnapshot v, Vector2 aim)
    {
        if (!IsPizza || _oven.Count == 0) return false;
        Vector2 dir = aim - v.Pos;
        if (dir.LengthSquared() < 0.01f) return false;
        dir = Vector2.Normalize(dir);
        if (!Arc.Allows(FiringArc.Wrap(MathF.Atan2(-dir.X, -dir.Y) - v.Heading))) return false;
        float heat = _oven[0];
        _oven.RemoveAt(0);
        Projectiles.Fire(new Projectile
        {
            Pos = v.Pos + dir * 1.5f,
            Vel = dir * PizzaSpeed + v.Velocity * 0.5f,
            Life = PizzaRange / PizzaSpeed,
            Damage = PizzaDamage * Stats[StatId.SoftServeDamage],
            Radius = PizzaRadius,
            Kind = ProjectileKind.Pizza,
            Push = PizzaPush,
            Heat = heat,
        });
        PizzasThrown++;
        return true;
    }

    /// <summary>Pizza trifft einen Besteller: geliefert, heiß mit Bonus.</summary>
    private void DeliverPizza(int i, float heat)
    {
        bool hot = heat >= PizzaHotThreshold;
        if (hot) PizzasHot++; else PizzasCold++;
        _serveBonusTips = hot ? PizzaHotTips : 0;
        Serve(i, Customers[i].Wants);
        _serveBonusTips = 0;
        AddSpecialCharge(hot ? PizzaHotCharge : PizzaColdCharge);
    }

    /// <summary>Solo-Automatik beim Roller: wartet ein Besteller rechts in Wurfweite, fliegt die Pizza dorthin.</summary>
    private void AutoThrowPizza(in VehicleSnapshot v)
    {
        if (_oven.Count == 0) return;
        foreach (ref readonly var c in Customers.Items)
        {
            if (c.State != CustomerState.Waiting) continue;
            Vector2 d = c.Pos - v.Pos;
            if (d.Length() > PizzaRange - 2f) continue;
            if (ThrowPizza(v, c.Pos - v.Velocity * 0.5f * (d.Length() / PizzaSpeed))) return;
        }
    }

    /// <summary>Sondertaste: Familienpizza zur Seite (im Schussfeld auf den Zielpunkt, sonst gerade nach rechts).</summary>
    private bool TryFireFamilyPizza(in VehicleSnapshot v, Vector2 aim)
    {
        if (!FamilyPizzaReady) return false;
        Vector2 dir = aim - v.Pos;
        if (dir.LengthSquared() < 0.01f || !Arc.Allows(FiringArc.Wrap(MathF.Atan2(-dir.X, -dir.Y) - v.Heading))) dir = v.Right;
        else dir = Vector2.Normalize(dir);
        var from = v.Pos + dir * 1.8f;
        _familyPizzas.Add(new FamilyPizzaDisc { Pos = from, Dir = dir, Life = FamilyPizzaRange / FamilyPizzaSpeed, Hit = new List<ushort>(FamilyPizzaBounces) });
        FamilyPizzaLaunches.Add((from, dir));
        SpecialCharge = 0f;
        FamilyPizzaShots++;
        return true;
    }

    private void TickFamilyPizzas(float dt)
    {
        for (int k = _familyPizzas.Count - 1; k >= 0; k--)
        {
            var p = _familyPizzas[k];
            p.Pos += p.Dir * FamilyPizzaSpeed * dt;
            p.Life -= dt;
            Enemies.QueryRadius(p.Pos, FamilyPizzaHitRadius, _query);
            int hit = -1;
            foreach (int i in _query)
            {
                ref readonly var e = ref Enemies[i];
                if (e.Hidden || e.Hp <= 0f || p.Hit.Contains(e.Id)) continue;
                hit = i;
                break;
            }
            if (hit >= 0)
            {
                ref var e = ref Enemies[hit];
                p.Hit.Add(e.Id);
                p.Bounces++;
                FamilyPizzaHits++;
                Enemies.DamageFrom(hit, FamilyPizzaDamage, DamageSource.FamilyPizza, p.Pos - p.Dir * 2f);
                if (!e.Immune(EnemyImmunity.Knockback)) e.Knock += p.Dir * 5f;
                Blasts.Add(new BlastEvent(p.Pos, 1.6f, BlastKind.Pizza));
                // Abprallen: zum nächsten Gegner, den sie noch nicht getroffen hat.
                Vector2? next = NextPizzaTarget(p.Pos, p.Hit);
                if (next is { } n && p.Bounces < FamilyPizzaBounces)
                {
                    p.Dir = Vector2.Normalize(n - p.Pos + new Vector2(1e-4f));
                    p.Life = FamilyPizzaBounceRange / FamilyPizzaSpeed + 0.15f;
                }
                else p.Life = 0f;
            }
            if (p.Life > 0f) { _familyPizzas[k] = p; continue; }
            _familyPizzas.RemoveAt(k);
        }
    }

    private Vector2? NextPizzaTarget(Vector2 at, List<ushort> hit)
    {
        Enemies.QueryRadius(at, FamilyPizzaBounceRange, _query);
        float best = float.MaxValue;
        Vector2? target = null;
        foreach (int i in _query)
        {
            ref readonly var e = ref Enemies[i];
            if (e.Hidden || e.Hp <= 0f || hit.Contains(e.Id)) continue;
            float d = Vector2.DistanceSquared(e.Pos, at);
            if (d < best) { best = d; target = e.Pos; }
        }
        return target;
    }
}
