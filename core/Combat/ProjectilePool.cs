using System;
using System.Collections.Generic;
using System.Numerics;

namespace ZweiAmSteuer.Core.Combat;

public enum ProjectileKind : byte
{
    SoftServe,
    Sprinkle,
    /// <summary>Gerammter Sonnenschirm fliegt als Speer (GDD 10.2) und trifft alles im Umkreis des Einschlags.</summary>
    Umbrella,
    /// <summary>Sonnencreme vom Spucker (C-08): trifft nur das Fahrzeug, nie Gegner oder Kunden.</summary>
    Cream,
    /// <summary>Lieferpizza des Pizza-Rollers: fliegt flach wie ein Frisbee, bedient Besteller, Gegner auf der Bahn fangen sie ab.</summary>
    Pizza,
    /// <summary>Wasserstrahl der Feuerwehr: schadet wenig, schiebt weit weg, löscht brennende Gartenlauben.</summary>
    Water,
}

public struct Projectile
{
    public Vector2 Pos;
    public Vector2 Vel;
    public float Life;
    public float Damage;
    public float Radius;
    public ProjectileKind Kind;
    public IceFlavor Flavor;
    /// <summary>Rückstoß beim Treffer (0 = Standard je Art). Wasserstrahl: je nach Wasserdruck.</summary>
    public float Push;
    /// <summary>Lieferpizza: wie heiß sie noch ist (0..1).</summary>
    public float Heat;
}

/// <summary>Projektil-Pool mit fester Größe 600 (GDD 15.1, keine GC-Spitzen).</summary>
public sealed class ProjectilePool
{
    public const int Capacity = 600;
    public const float SoftServeSlowSeconds = 1.5f;
    public const float UmbrellaSplash = 2.6f;

    private readonly Projectile[] _items = new Projectile[Capacity];
    private readonly List<int> _hits = new(32);

    public int Count { get; private set; }
    public ReadOnlySpan<Projectile> Items => _items.AsSpan(0, Count);

    public bool Fire(in Projectile p)
    {
        if (Count >= Capacity) return false;
        _items[Count++] = p;
        return true;
    }

    /// <summary>Ausrutschen: so viel länger gebremst und so stark zur Seite geschubst (Reis der Limousine).</summary>
    public const float SlipSlowFactor = 2.5f;
    public const float SlipKnock = 3f;

    /// <summary>Bewegt Projektile und trifft Gegner (Gitter muss aktuell sein). Gibt die Anzahl Treffer zurück.</summary>
    public int Update(EnemyField enemies, float dt, float damageMultiplier = 1f, float slowSeconds = SoftServeSlowSeconds, float freezeSeconds = 0f,
        CustomerField? customers = null, Action<int, Projectile>? serve = null, bool capsMatter = true, IceFlavor slipFlavor = IceFlavor.None,
        ProjectileKind serveKind = ProjectileKind.SoftServe)
    {
        int hitCount = 0;
        for (int i = Count - 1; i >= 0; i--)
        {
            ref var p = ref _items[i];
            p.Pos += p.Vel * dt;
            p.Life -= dt;
            bool remove = p.Life <= 0f;
            if (p.Kind == ProjectileKind.Cream)
            {
                if (remove) _items[i] = _items[--Count];
                continue;
            }
            if (!remove && customers != null && p.Kind == serveKind)
            {
                int c = customers.HitTest(p.Pos, p.Radius);
                if (c >= 0)
                {
                    serve?.Invoke(c, p);
                    remove = true;
                }
            }
            if (!remove)
            {
                enemies.QueryRadius(p.Pos, p.Radius, _hits);
                if (_hits.Count > 0 && p.Kind == ProjectileKind.Umbrella)
                {
                    enemies.QueryRadius(p.Pos, UmbrellaSplash, _hits);
                    var dir = Vector2.Normalize(p.Vel);
                    foreach (int e in _hits)
                    {
                        enemies.DamageFrom(e, p.Damage, DamageSource.Prop, p.Pos - dir * 3f);
                        if (!enemies[e].Immune(EnemyImmunity.Knockback)) enemies[e].Knock += dir * 8f;
                    }
                    hitCount += _hits.Count;
                    remove = true;
                }
                else if (_hits.Count > 0)
                {
                    int target = _hits[0];
                    var source = p.Kind switch
                    {
                        ProjectileKind.SoftServe => DamageSource.SoftServe,
                        ProjectileKind.Pizza => DamageSource.Pizza,
                        ProjectileKind.Water => DamageSource.Water,
                        _ => DamageSource.Sprinkle,
                    };
                    enemies.DamageFrom(target, p.Damage * damageMultiplier * (capsMatter ? IceFlavors.Multiplier(p.Flavor, enemies[target].Cap, enemies[target].Boss) : 1f), source,
                        p.Pos - Vector2.Normalize(p.Vel) * 3f);
                    if (p.Kind == ProjectileKind.SoftServe)
                    {
                        bool slip = slipFlavor != IceFlavor.None && p.Flavor == slipFlavor;
                        enemies[target].SlowTimer = slip ? slowSeconds * SlipSlowFactor : slowSeconds;
                        if (slip && !enemies[target].Immune(EnemyImmunity.Knockback))
                        {
                            // Ausrutschen (Reis der Limousine): kippt quer zur Flugbahn weg.
                            var v = Vector2.Normalize(p.Vel);
                            enemies[target].Knock += new Vector2(-v.Y, v.X) * ((enemies[target].Id & 1) == 0 ? SlipKnock : -SlipKnock);
                        }
                        if (freezeSeconds > 0f && !enemies[target].Immune(EnemyImmunity.Freeze)) enemies[target].FrozenTimer = freezeSeconds;
                    }
                    if (p.Kind == ProjectileKind.Water && !enemies[target].Immune(EnemyImmunity.Slow)) enemies[target].SlowTimer = MathF.Max(enemies[target].SlowTimer, 0.6f);
                    float push = p.Push > 0f ? p.Push : p.Kind == ProjectileKind.SoftServe ? 2f : 1f;
                    if (!enemies[target].Immune(EnemyImmunity.Knockback)) enemies[target].Knock += Vector2.Normalize(p.Vel) * push;
                    hitCount++;
                    remove = true;
                }
            }
            if (remove) _items[i] = _items[--Count];
        }
        return hitCount;
    }

    /// <summary>Gegner-Geschosse, die das Fahrzeug treffen, verschwinden; zurück kommt ihre Anzahl. Im Sprung fliegen sie durch.</summary>
    public int HitVehicle(Vector2 pos, float radius, bool passThrough = false)
    {
        int hits = 0;
        for (int i = Count - 1; i >= 0; i--)
        {
            ref var p = ref _items[i];
            if (p.Kind != ProjectileKind.Cream) continue;
            float r = radius + p.Radius;
            if (Vector2.DistanceSquared(p.Pos, pos) > r * r) continue;
            if (passThrough) continue;
            _items[i] = _items[--Count];
            hits++;
        }
        return hits;
    }

    public void Clear() => Count = 0;

    /// <summary>Gast: Projektile zwischen zwei Snapshots weiterfliegen lassen (ohne Treffer).</summary>
    public void AdvanceReplica(float dt)
    {
        for (int i = 0; i < Count; i++) _items[i].Pos += _items[i].Vel * dt;
    }

    /// <summary>Gast: Projektile aus einem Host-Snapshot übernehmen (nur zur Anzeige).</summary>
    public void LoadReplica(ReadOnlySpan<Projectile> shots)
    {
        Count = Math.Min(shots.Length, Capacity);
        shots[..Count].CopyTo(_items);
    }
}
