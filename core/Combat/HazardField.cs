using System;
using System.Collections.Generic;
using System.Numerics;

namespace ZweiAmSteuer.Core.Combat;

public enum HazardKind : byte
{
    /// <summary>Brennbare Ölspur (Frittenfett-Einspritzung).</summary>
    Oil,
    /// <summary>Feuer (Flammenwaffel). Schadet Gegnern; Feuer auf Öl = Fettbrand-Explosion (GDD 8.2).</summary>
    Fire,
    /// <summary>Sonnencreme-Lache (Strandpromenade, GDD 10.2): Gegner rutschen und werden langsam, der Wagen wird schneller. Brennt wie Öl.</summary>
    Sunscreen,
    /// <summary>Stinkwolke aus einem Dixi-Klo (Campingplatz, GDD 10.2): Gegner darin stehen betäubt. Brennt nicht.</summary>
    Stink,
    /// <summary>Glibber einer geplatzten Quallen-Pfütze: der Wagen rutscht, Gegner werden langsam. Brennt nicht.</summary>
    Jelly,
    /// <summary>Ölfleck des Zombiemeisters (GDD 12.1): der Wagen rutscht wie auf Glibber. Brennt wie Öl.</summary>
    Slick,
    /// <summary>Gartenschlauch-Sperre des Zombiemeisters (GDD 12.1): Wasserwand, der Wagen fährt darin nur halb so schnell.</summary>
    Hose,
}

public struct Hazard
{
    public Vector2 Pos;
    public float Radius;
    public float Life;
    public HazardKind Kind;
}

/// <summary>Flächen am Boden (Öl, Feuer). Feste Kapazität, Swap-Remove wie die anderen Felder.</summary>
public sealed class HazardField
{
    public const int Capacity = 256;
    public const float FireDps = 14f;
    public const float GreaseFireRadius = 4.5f;
    public const float GreaseFireDamage = 45f;
    /// <summary>So lange bleibt ein Gegner nach dem Ausrutschen langsam.</summary>
    public const float SunscreenSlowSeconds = 0.5f;
    /// <summary>So lange steht ein Gegner nach dem Verlassen der Stinkwolke noch benommen.</summary>
    public const float StinkStunSeconds = 0.6f;

    private readonly Hazard[] _items = new Hazard[Capacity];
    private readonly List<int> _query = new(64);
    public int Count { get; private set; }
    public ReadOnlySpan<Hazard> Items => _items.AsSpan(0, Count);

    public void Clear() => Count = 0;

    public void Spawn(Vector2 pos, HazardKind kind, float radius, float life)
    {
        if (Count == Capacity)
        {
            // Älteste Fläche (Index 0 ist nicht garantiert die älteste, reicht aber für Optik und Wirkung).
            _items[0] = _items[--Count];
        }
        _items[Count++] = new Hazard { Pos = pos, Kind = kind, Radius = radius, Life = life };
    }

    /// <summary>Feuer schadet Gegnern; berührt Feuer Öl, explodiert das Öl. Gibt die Fettbrand-Mittelpunkte zurück.</summary>
    public void Update(EnemyField enemies, float dt, List<Vector2> greaseFires)
    {
        for (int i = Count - 1; i >= 0; i--)
        {
            ref var h = ref _items[i];
            h.Life -= dt;
            if (h.Life <= 0f) { _items[i] = _items[--Count]; continue; }
            if (h.Kind is HazardKind.Sunscreen or HazardKind.Jelly)
            {
                enemies.QueryRadius(h.Pos, h.Radius, _query);
                foreach (int e in _query)
                {
                    ref var en = ref enemies[e];
                    if (en.Immune(EnemyImmunity.Slow)) continue;
                    en.SlowTimer = Math.Max(en.SlowTimer, SunscreenSlowSeconds);
                }
                continue;
            }
            if (h.Kind == HazardKind.Stink)
            {
                enemies.QueryRadius(h.Pos, h.Radius, _query);
                foreach (int e in _query)
                {
                    ref var en = ref enemies[e];
                    if (en.Immune(EnemyImmunity.Stun)) continue;
                    en.StunTimer = Math.Max(en.StunTimer, StinkStunSeconds);
                }
                continue;
            }
            if (h.Kind != HazardKind.Fire) continue;

            enemies.QueryRadius(h.Pos, h.Radius, _query);
            foreach (int e in _query) enemies.Damage(e, FireDps * dt, DamageSource.Fire);

            for (int j = Count - 1; j >= 0; j--)
            {
                ref var o = ref _items[j];
                if (o.Kind is not (HazardKind.Oil or HazardKind.Sunscreen or HazardKind.Slick) || o.Life <= 0f) continue;
                float r = o.Radius + h.Radius;
                if (Vector2.DistanceSquared(o.Pos, h.Pos) > r * r) continue;
                greaseFires.Add(o.Pos);
                o.Life = 0f; // wird im nächsten Durchlauf entfernt
            }
        }
    }

    /// <summary>Liegt der Punkt in einer Fläche dieser Art?</summary>
    public bool Contains(Vector2 pos, HazardKind kind)
    {
        for (int i = 0; i < Count; i++)
        {
            ref readonly var h = ref _items[i];
            if (h.Kind == kind && Vector2.DistanceSquared(h.Pos, pos) <= h.Radius * h.Radius) return true;
        }
        return false;
    }

    /// <summary>Gast: Anzeige-Stand übernehmen.</summary>
    public void LoadReplica(ReadOnlySpan<Hazard> items)
    {
        Count = Math.Min(items.Length, Capacity);
        items[..Count].CopyTo(_items);
    }
}
