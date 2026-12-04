using System;
using System.Collections.Generic;
using System.Numerics;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>Ein Gegner als Struct im flachen Array (GDD 15.1, keine Nodes).</summary>
public struct Enemy
{
    public Vector2 Pos;
    /// <summary>Rückstoß-Geschwindigkeit, klingt ab.</summary>
    public Vector2 Knock;
    public float Hp;
    public float MaxHp;
    public float Radius;
    public float Speed;
    public float SlowTimer;
    public float ContactCooldown;
    public float WheelCooldown;
    /// <summary>Ein Ramm-Stoß trifft denselben Gegner nur einmal, nicht jeden Tick.</summary>
    public float RamCooldown;
    /// <summary>Eingefroren (Hirnfrost-Kanone): steht still, Rammen zersplittert.</summary>
    public float FrozenTimer;
    /// <summary>Betäubt (Lautsprecher): steht still.</summary>
    public float StunTimer;
    public float HitFlash;
    /// <summary>Gegnertyp; Werte und Verhalten stehen in <see cref="EnemyArchetypes"/>.</summary>
    public EnemyArchetype Type;
    /// <summary>Zäher Gegner (Elite, Inspektor, Boss): besserer Drop.</summary>
    public readonly bool Elite => EnemyArchetypes.All[(int)Type].Tough;
    /// <summary>Ordnungsamt-Inspektor (ignorierter Lieferstopp, GDD 5.3).</summary>
    public readonly bool Inspector => Type == EnemyArchetype.Inspector;
    /// <summary>Riesen-Strandkorb-Krabbe (GDD 10.3): dreht sich langsam, nur am Rücken verwundbar.</summary>
    public readonly bool Boss => Type == EnemyArchetype.CrabBoss;
    public readonly EnemyArchetypeDef Def => EnemyArchetypes.All[(int)Type];
    public readonly bool Immune(EnemyImmunity i) => (EnemyArchetypes.All[(int)Type].Immune & i) != 0;
    /// <summary>Feste Nummer über die ganze Lebensdauer (Netz-Interpolation, Rewind). Indizes ändern sich dagegen.</summary>
    public ushort Id;
    /// <summary>Letzte Schadensquelle, für die Endstatistik.</summary>
    public DamageSource LastHit;
    /// <summary>Blickrichtung (nur Boss), gleiche Konvention wie das Fahrzeug.</summary>
    public float Heading;
    /// <summary>Boss vom Greifhaken umgedreht: liegt auf dem Rücken, überall verwundbar.</summary>
    public float FlipTimer;
    /// <summary>Mützenfarbe: die gleiche Eissorte trifft doppelt.</summary>
    public IceFlavor Cap;

    public readonly Vector2 Forward => new(-MathF.Sin(Heading), -MathF.Cos(Heading));
}

/// <summary>Gestorbener Gegner, damit der Kampf daraus Drops machen kann.</summary>
public readonly record struct EnemyDeath(Vector2 Pos, bool Elite, DamageSource Source = DamageSource.Other, bool Boss = false);

/// <summary>Woher der tödliche Treffer kam (Endstatistik, Balance Rammen gegen Schießen).</summary>
public enum DamageSource : byte { Other, Ram, SoftServe, Wheel, Sprinkle, Explosion, Hook, Special, Fire, Mortar, Speaker, Prop }

/// <summary>
/// Gegner-Array für den Gartenzwerg-Mob (Platzhalter-Kapseln, Aufgabe 1.7). Max. 400 aktiv (GDD 15.1).
/// Tote werden am Ende jedes Ticks per Swap-Remove entfernt; Indizes sind also nur innerhalb eines Ticks stabil.
/// </summary>
public sealed class EnemyField
{
    public const int Capacity = 400;
    public const float SlowFactor = 0.55f;

    private readonly Enemy[] _items = new Enemy[Capacity];
    private readonly List<int> _neighbors = new(64);

    public EnemyField() => Grid = new SpatialHashGrid(Capacity);

    public int Count { get; private set; }
    /// <summary>Treffer, die vom Boss-Panzer abgeprallt sind (Anzeige „Klonk!“).</summary>
    public int ArmorHits { get; private set; }
    public SpatialHashGrid Grid { get; }
    public ref Enemy this[int i] => ref _items[i];
    public ReadOnlySpan<Enemy> Items => _items.AsSpan(0, Count);

    private ushort _nextId;

    /// <summary>Nächste Kennung. Läuft nach 65.535 Spawns über und überspringt dabei 0 (= „kein Gegner“).</summary>
    private ushort NextId()
    {
        if (++_nextId == 0) _nextId = 1;
        return _nextId;
    }

    public bool Spawn(Vector2 pos, bool elite = false, IceFlavor cap = IceFlavor.None) =>
        Spawn(pos, elite ? EnemyArchetype.Elite : EnemyArchetype.Gnome, cap);

    /// <summary>Gegner eines Typs mit den Werten aus <see cref="EnemyArchetypes"/>.</summary>
    public bool Spawn(Vector2 pos, EnemyArchetype type, IceFlavor cap = IceFlavor.None)
    {
        if (Count >= Capacity) return false;
        var def = EnemyArchetypes.Get(type);
        _items[Count++] = new Enemy
        {
            Pos = pos,
            Cap = cap,
            Type = type,
            Hp = def.Hp,
            MaxHp = def.Hp,
            Radius = def.Radius,
            Speed = def.Speed,
            Id = NextId(),
        };
        return true;
    }

    /// <summary>Ordnungsamt-Inspektor: zäher Elite-Gegner, droppt wie ein Elite.</summary>
    public bool SpawnInspector(Vector2 pos) => Spawn(pos, EnemyArchetype.Inspector);

    public static float BossRadius => EnemyArchetypes.Get(EnemyArchetype.CrabBoss).Radius;
    public static float BossSpeed => EnemyArchetypes.Get(EnemyArchetype.CrabBoss).Speed;
    public const float BossTurnRate = 0.9f;
    /// <summary>Schaden von vorn/seitlich gegen den Panzer (Rest prallt ab).</summary>
    public const float BossArmorFactor = 0.1f;
    public const float BossFlipSeconds = 4f;

    /// <summary>Riesen-Strandkorb-Krabbe. Der zweite Boss (Minute 14) ist zäher.</summary>
    public bool SpawnBoss(Vector2 pos, float hp, float heading)
    {
        if (!Spawn(pos, EnemyArchetype.CrabBoss)) return false;
        ref var e = ref _items[Count - 1];
        e.Hp = e.MaxHp = hp;
        e.Heading = heading;
        return true;
    }

    /// <summary>Trifft der Schaden den Panzer? Nur ein Treffer von hinten (±70°) oder ein umgedrehter Boss zählt voll.</summary>
    public static bool HitsArmor(in Enemy e, Vector2 from)
    {
        if (!e.Boss || e.FlipTimer > 0f) return false;
        Vector2 d = from - e.Pos;
        float len = d.Length();
        if (len < 1e-3f) return false;
        return Vector2.Dot(d / len, e.Forward) > -0.34f;
    }

    /// <summary>Index eines Gegners nach <see cref="Enemy.Id"/>, -1 wenn nicht (mehr) da.</summary>
    public int IndexOfId(ushort id)
    {
        for (int i = 0; i < Count; i++) if (_items[i].Id == id) return i;
        return -1;
    }

    /// <summary>Gast: Gegnerliste aus einem Host-Snapshot übernehmen (nur zur Anzeige).</summary>
    public void LoadReplica(ReadOnlySpan<Enemy> enemies)
    {
        Count = Math.Min(enemies.Length, Capacity);
        enemies[..Count].CopyTo(_items);
    }

    public void RebuildGrid()
    {
        Grid.Clear();
        for (int i = 0; i < Count; i++) Grid.Insert(i, _items[i].Pos);
    }

    /// <summary>Bewegt alle Gegner auf das Ziel zu, mit Abstoßung untereinander.</summary>
    public void Move(Vector2 target, float dt)
    {
        RebuildGrid();
        float knockDecay = MathF.Exp(-4f * dt);
        for (int i = 0; i < Count; i++)
        {
            ref var e = ref _items[i];
            Vector2 to = target - e.Pos;
            float dist = to.Length();
            float speed = e.Speed * (e.SlowTimer > 0f ? SlowFactor : 1f);
            bool held = e.FrozenTimer > 0f || e.StunTimer > 0f || e.FlipTimer > 0f;
            Vector2 move = dist > 0.5f && !held ? to / dist * speed : Vector2.Zero;
            if (e.Def.Movement == EnemyMovement.SlowTurn)
            {
                if (e.FlipTimer > 0f) e.FlipTimer -= dt;
                // Dreht sich nur langsam: wer sie umrundet, kommt an den Rücken (GDD 10.3).
                if (!held && dist > 0.5f)
                {
                    float want = MathF.Atan2(-to.X, -to.Y);
                    float diff = MathF.IEEERemainder(want - e.Heading, MathF.Tau);
                    e.Heading += Math.Clamp(diff, -BossTurnRate * dt, BossTurnRate * dt);
                    move = e.Forward * speed * MathF.Max(0f, MathF.Cos(diff));
                }
            }

            // Abstoßung von Nachbarn, damit der Mob eine Masse bildet statt eines Punkts.
            Grid.Query(e.Pos, 1.6f, _neighbors);
            Vector2 push = Vector2.Zero;
            foreach (int j in _neighbors)
            {
                if (j == i) continue;
                Vector2 d = e.Pos - _items[j].Pos;
                float min = e.Radius + _items[j].Radius;
                float l2 = d.LengthSquared();
                if (l2 >= min * min || l2 < 1e-6f) continue;
                float l = MathF.Sqrt(l2);
                push += d / l * (min - l);
            }

            e.Pos += (move + e.Knock) * dt + push * 0.5f;
            e.Knock *= knockDecay;
            if (e.SlowTimer > 0f) e.SlowTimer -= dt;
            if (e.ContactCooldown > 0f) e.ContactCooldown -= dt;
            if (e.WheelCooldown > 0f) e.WheelCooldown -= dt;
            if (e.RamCooldown > 0f) e.RamCooldown -= dt;
            if (e.FrozenTimer > 0f) e.FrozenTimer -= dt;
            if (e.StunTimer > 0f) e.StunTimer -= dt;
            if (e.HitFlash > 0f) e.HitFlash -= dt;
        }
    }

    public void Damage(int i, float amount, DamageSource source = DamageSource.Other) => DamageFrom(i, amount, source, null);

    /// <summary>Schaden mit Herkunft: der Boss nimmt von vorn nur <see cref="BossArmorFactor"/>.</summary>
    public void DamageFrom(int i, float amount, DamageSource source, Vector2? from)
    {
        ref var e = ref _items[i];
        if (e.Hp <= 0f) return;
        if (from is { } f && HitsArmor(e, f))
        {
            amount *= BossArmorFactor;
            ArmorHits++;
        }
        e.Hp -= amount;
        e.LastHit = source;
        e.HitFlash = 0.1f;
    }

    /// <summary>Alle Gegner in einem Radius (Abstand zum Rand des Gegners).</summary>
    public void QueryRadius(Vector2 center, float radius, List<int> results)
    {
        Grid.Query(center, radius + 1f, results);
        for (int k = results.Count - 1; k >= 0; k--)
        {
            ref var e = ref _items[results[k]];
            float r = radius + e.Radius;
            if (e.Hp <= 0f || Vector2.DistanceSquared(e.Pos, center) > r * r) results.RemoveAt(k);
        }
    }

    /// <summary>Entfernt Tote und meldet sie. Am Ende jedes Ticks aufrufen.</summary>
    public void RemoveDead(List<EnemyDeath> deaths)
    {
        for (int i = Count - 1; i >= 0; i--)
        {
            if (_items[i].Hp > 0f) continue;
            deaths.Add(new EnemyDeath(_items[i].Pos, _items[i].Elite, _items[i].LastHit, _items[i].Boss));
            _items[i] = _items[--Count];
        }
    }

    /// <summary>Entfernt einen Gegner ohne Drop (z. B. vom Greifhaken gepackt).</summary>
    public Enemy Take(int i)
    {
        var e = _items[i];
        _items[i] = _items[--Count];
        return e;
    }

    public void Clear() => Count = 0;
}
