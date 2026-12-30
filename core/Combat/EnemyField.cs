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
    /// <summary>Boss: Riesen-Strandkorb-Krabbe oder ein Abschlussboss (GDD 10.3).</summary>
    public readonly bool Boss => EnemyArchetypes.All[(int)Type].IsBoss;
    /// <summary>Riesen-Strandkorb-Krabbe: dreht sich langsam, nur am Rücken verwundbar.</summary>
    public readonly bool CrabBoss => Type == EnemyArchetype.CrabBoss;
    /// <summary>Wunsch-Geschwindigkeit eines Abschlussbosses (setzt sein Ablauf, <see cref="EnemyMovement.Boss"/>).</summary>
    public Vector2 Drive;
    /// <summary>Schadens-Faktor (Abschlussbosse: Schild, Glut, Überhitzung). Nur Host.</summary>
    public float DamageScale;
    /// <summary>Was der Abschlussboss gerade tut (<see cref="BossMove"/>); geht ins Netz.</summary>
    public BossMove Move;
    /// <summary>Anzeige-Wert des Abschlussbosses 0..1 (Glut, Schild, Phase 2 im oberen Bit des Netz-Bytes).</summary>
    public float Gauge;
    /// <summary>Abschlussboss in Phase 2 (unter der Hälfte der HP): neue Angriffe.</summary>
    public bool Enraged;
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
    /// <summary>Dünger-Wolke (Kleingarten): solange &gt; 0 schützt kein Panzer (Krabbe, Boss).</summary>
    public float CorrodeTimer;
    /// <summary>Mützenfarbe: die gleiche Eissorte trifft doppelt.</summary>
    public IceFlavor Cap;
    /// <summary>Angriffsablauf (Möwe, Rettungsschwimmer).</summary>
    public EnemyState State;
    /// <summary>Zeit bis zum nächsten Angriff bzw. bis zum Ende des aktuellen Zustands.</summary>
    public float AttackTimer;
    /// <summary>Rest-Panzer (Sandeimer), schluckt Schaden vor den HP.</summary>
    public float Armor;
    public readonly bool Has(EnemyTraits t) => (EnemyArchetypes.All[(int)Type].Traits & t) != 0;
    /// <summary>Fliegt gerade hoch (Möwe außerhalb des Sturzflugs): kein Rammen, keine Waffelräder, kein Kontakt.</summary>
    public readonly bool Aloft => Has(EnemyTraits.Flying) && State is not (EnemyState.WindUp or EnemyState.Dazed);
    /// <summary>Möwe am Boden (Fisch-Köder im Hafen): frisst, kann überfahren werden.</summary>
    public readonly bool Grounded => Has(EnemyTraits.Flying) && State == EnemyState.Dazed;
    /// <summary>Maulwurf unter der Erde (gräbt oder wühlt sich hoch): nicht zu treffen, nicht zu berühren.</summary>
    public readonly bool Hidden => Has(EnemyTraits.Burrowing) && State is EnemyState.Idle or EnemyState.WindUp
        || Move == BossMove.Submerged;
    /// <summary>Klammer-Krake hängt gerade am Wagen: die Lage bestimmt das Fahrzeug, nicht die eigene Bewegung.</summary>
    public readonly bool Clinging => Has(EnemyTraits.Clings) && State == EnemyState.Attack;
    /// <summary>Braucht die Blickrichtung im Snapshot (Boss, Strandkrabbe, Rettungsschwimmer).</summary>
    public readonly bool HasHeading => Def.Movement is EnemyMovement.SlowTurn or EnemyMovement.Charge or EnemyMovement.Swoop or EnemyMovement.Boss;

    public readonly Vector2 Forward => new(-MathF.Sin(Heading), -MathF.Cos(Heading));
}

/// <summary>Gestorbener Gegner, damit der Kampf daraus Drops machen kann.</summary>
public readonly record struct EnemyDeath(Vector2 Pos, bool Elite, DamageSource Source = DamageSource.Other, bool Boss = false,
    EnemyArchetype Type = EnemyArchetype.Gnome, IceFlavor Cap = IceFlavor.None);

/// <summary>Woher der tödliche Treffer kam (Endstatistik, Balance Rammen gegen Schießen).</summary>
public enum DamageSource : byte { Other, Ram, SoftServe, Wheel, Sprinkle, Explosion, Hook, Special, Fire, Mortar, Speaker, Prop, IceBall, Press, Mower, Cans, HayBale, Bouquet, Pizza, Water, FamilyPizza, Foam, Cone, Bale }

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

    public EnemyField() => _grid = new SpatialHashGrid(Capacity);

    public int Count { get; private set; }
    /// <summary>Treffer, die vom Boss-Panzer abgeprallt sind (Anzeige „Klonk!“).</summary>
    public int ArmorHits { get; private set; }
    /// <summary>Abgeschlagene Sandeimer (Anzeige, Ton).</summary>
    public int ArmorPopped { get; private set; }

    /// <summary>Rammen schlägt den Sandeimer sofort ab (Antwort des Fahrers auf den Eimer-Zwerg).</summary>
    public void KnockOffArmor(int i)
    {
        if (_items[i].Armor <= 0f) return;
        _items[i].Armor = 0f;
        ArmorPopped++;
    }
    /// <summary>Suchgitter. Rücken Gegner nach (Tod, Greifhaken), stimmen die Plätze nicht mehr; dann baut der nächste
    /// Zugriff es neu auf. So treffen auch Explosionen außerhalb des Kampf-Ticks den richtigen Gegner.</summary>
    public SpatialHashGrid Grid
    {
        get
        {
            if (_gridStale) RebuildGrid();
            return _grid;
        }
    }

    private readonly SpatialHashGrid _grid;
    private bool _gridStale;
    public ref Enemy this[int i] => ref _items[i];
    public ReadOnlySpan<Enemy> Items => _items.AsSpan(0, Count);

    private ushort _nextId;

    /// <summary>Nächste Kennung. Läuft nach 65.535 Spawns über und überspringt dabei 0 (= „kein Gegner“).</summary>
    private ushort NextId()
    {
        if (++_nextId == 0) _nextId = 1;
        return _nextId;
    }

    /// <summary>Faktor auf die Lebenspunkte neuer Gegner und Bosse (Schicht „Doppelschicht“, Plan 7.3). 1 = normal.</summary>
    public float HpScale { get; set; } = 1f;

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
            Hp = def.Hp * HpScale,
            MaxHp = def.Hp * HpScale,
            Radius = def.Radius,
            Speed = def.Speed,
            Armor = def.Armor,
            DamageScale = 1f,
            Id = NextId(),
        };
        ref var e = ref _items[Count - 1];
        // Versetzter erster Angriff, damit ein Schwarm nicht im Gleichtakt zustößt.
        e.AttackTimer = 1.5f + e.Id % 5 * 0.35f;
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
    /// <summary>Kleine Strandkrabbe dreht schneller als der Boss, aber langsamer als ein Fahrzeug, das sie umkreist.</summary>
    public const float CrabTurnRate = 1.5f;
    // Möwe: Kreisbahn und Sturzflug.
    public const float GullOrbitRadius = 8f;
    public const float GullDiveSeconds = 1.0f;
    /// <summary>
    /// Vorwarnung vor Sturzflug, Satz und Spucken (Prüfbericht 09.12.2026: mindestens 18 Ticks): Der Gegner hält an und
    /// zeigt den Angriff an (Möwe steht in der Luft und kreischt, Krake duckt sich, Spucker bläht sich), erst dann folgt
    /// der Angriff. Der Angriff selbst ist so lang wie vorher.
    /// </summary>
    public const float GullWarnSeconds = 0.3f;
    public const float OctopusWarnSeconds = 0.35f;
    public const float SpitWarnSeconds = 0.3f;
    public const float GullDiveSpeedFactor = 2f;
    // Spucker: Wohlfühlabstand.
    public const float SpitterMinRange = 9f;
    public const float SpitterMaxRange = 15f;
    // Rettungsschwimmer: Anlauf, Sprint, Benommenheit.
    public const float ChargeTriggerRange = 16f;
    public const float ChargeWindUpSeconds = 0.8f;
    public const float ChargeSeconds = 1.1f;
    public const float ChargeSpeed = 15f;
    public const float ChargeDazedSeconds = 1.6f;
    // Maulwurf: taucht so nah am Ziel auf, wühlt sich sichtbar hoch und bleibt eine Weile oben.
    public const float MoleSurfaceRange = 2.0f;
    public const float MoleWindUpSeconds = 0.7f;
    public const float MoleUpSeconds = 3.5f;
    public const float MoleSurfacedSpeedFactor = 0.4f;
    // Quallen-Pfütze: so viele Sekunden Fahrt voraus legt sie sich in die Spur, höchstens so weit vor den Wagen.
    public const float JellyLeadSeconds = 1.3f;
    public const float JellyMaxLead = 14f;
    // Klammer-Krake: benommen nach dem Abschütteln, danach eine Pause, bevor sie wieder zupacken darf.
    public const float OctopusDazedSeconds = 1.8f;
    public const float OctopusRegripSeconds = 2.5f;
    // Klammer-Krake: aus kurzer Entfernung ein Satz auf den Wagen zu (sonst holt sie ihn nie ein).
    public const float OctopusLungeRange = 8f;
    public const float OctopusLungeSeconds = 0.6f;
    public const float OctopusLungeSpeed = 24f;
    public const float OctopusLungeRest = 1.5f;

    /// <summary>Riesen-Strandkorb-Krabbe. Der zweite Boss (Minute 14) ist zäher.</summary>
    public bool SpawnBoss(Vector2 pos, float hp, float heading)
    {
        if (!Spawn(pos, EnemyArchetype.CrabBoss)) return false;
        ref var e = ref _items[Count - 1];
        e.Hp = e.MaxHp = hp * HpScale;
        e.Heading = heading;
        return true;
    }

    /// <summary>
    /// Trifft der Schaden den Panzer? Boss: nur ein Treffer von hinten (±70°) zählt voll.
    /// Strandkrabbe: nur von vorn (±70°) gepanzert, Seite und Rücken zählen voll. Umgedreht zählt alles.
    /// </summary>
    public static bool HitsArmor(in Enemy e, Vector2 from)
    {
        if (e.FlipTimer > 0f || e.CorrodeTimer > 0f) return false;
        bool front = e.Has(EnemyTraits.FrontArmor);
        if (!e.CrabBoss && !front) return false;
        Vector2 d = from - e.Pos;
        float len = d.Length();
        if (len < 1e-3f) return false;
        float dot = Vector2.Dot(d / len, e.Forward);
        return e.CrabBoss ? dot > -0.34f : dot > 0.34f;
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
        _gridStale = false;
        _grid.Clear();
        for (int i = 0; i < Count; i++) _grid.Insert(i, _items[i].Pos);
    }

    /// <summary>Tempo-Faktor für Gegner im <see cref="LureRadius"/> um das Ziel (Bimmel des Eiswagens), 1 = aus.</summary>
    public float LureFactor { get; set; } = 1f;
    public float LureRadius { get; set; }

    /// <summary>Wegfindung um Hindernisse (setzt das Spiel aus den Props der Arena); null = alle laufen Luftlinie.</summary>
    public FlowField? Flow { get; set; }

    /// <summary>Tempo-Faktor für alle Gegner außer Bossen (Zombiemeister: Anpeitschen).</summary>
    public float SpeedBoost { get; set; } = 1f;

    /// <summary>Bewegt alle Gegner auf das Ziel zu, mit Abstoßung untereinander. Die Ziel-Geschwindigkeit nutzt die Quallen-Pfütze.</summary>
    public void Move(Vector2 target, float dt, Vector2 targetVelocity = default)
    {
        RebuildGrid();
        Flow?.Update(target, dt);
        float knockDecay = MathF.Exp(-4f * dt);
        for (int i = 0; i < Count; i++)
        {
            ref var e = ref _items[i];
            Vector2 to = target - e.Pos;
            float dist = to.Length();
            float speed = e.Speed * (e.SlowTimer > 0f ? SlowFactor : 1f);
            if (!e.Boss) speed *= SpeedBoost;
            if (LureFactor != 1f && dist <= LureRadius) speed *= LureFactor;
            bool held = e.FrozenTimer > 0f || e.StunTimer > 0f || e.FlipTimer > 0f;
            // Laufende Gegner folgen dem Flow-Field (um Hecken, Container, Buden herum); Flieger, Quallen, Maulwürfe
            // und Bosse haben eigene Wege und nehmen die Luftlinie.
            bool walks = e.Def.Movement is EnemyMovement.Chase or EnemyMovement.SlowTurn or EnemyMovement.Ranged
                or EnemyMovement.Charge or EnemyMovement.Cling;
            Vector2 way = dist <= 0.5f ? Vector2.Zero : walks && Flow != null ? Flow.Steer(e.Pos, to, dist) : to / dist;
            Vector2 move = dist > 0.5f && !held ? way * speed : Vector2.Zero;
            switch (e.Def.Movement)
            {
                case EnemyMovement.SlowTurn:
                    if (e.FlipTimer > 0f) e.FlipTimer -= dt;
                    // Dreht sich nur langsam: wer sie umrundet, kommt an den Rücken (GDD 10.3) bzw. an die Seite.
                    if (!held && dist > 0.5f)
                    {
                        float rate = e.CrabBoss ? BossTurnRate : CrabTurnRate;
                        float want = MathF.Atan2(-way.X, -way.Y);
                        float diff = MathF.IEEERemainder(want - e.Heading, MathF.Tau);
                        e.Heading += Math.Clamp(diff, -rate * dt, rate * dt);
                        move = e.Forward * speed * MathF.Max(0f, MathF.Cos(diff));
                    }
                    break;
                case EnemyMovement.Swoop:
                    move = held ? Vector2.Zero : Swoop(ref e, to, dist, speed);
                    break;
                case EnemyMovement.Ranged:
                    if (e.State == EnemyState.WindUp)
                    {
                        move = Vector2.Zero; // bläht sich, steht
                        if (dist > 0.5f) e.Heading = MathF.Atan2(-to.X, -to.Y);
                    }
                    else if (!held && dist > 0.5f)
                    {
                        Vector2 dir = to / dist;
                        float side = e.Id % 2 == 0 ? 1f : -1f;
                        move = dist > SpitterMaxRange ? way * speed
                            : dist < SpitterMinRange ? -dir * speed
                            : new Vector2(-dir.Y, dir.X) * side * speed * 0.5f;
                        e.Heading = MathF.Atan2(-to.X, -to.Y);
                    }
                    break;
                case EnemyMovement.Charge:
                    move = Charge(ref e, to, dist, speed, held, way);
                    break;
                case EnemyMovement.Burrow:
                    move = Burrow(ref e, to, dist, speed, held);
                    break;
                case EnemyMovement.Lurk:
                    move = held ? Vector2.Zero : Lurk(e, target, targetVelocity, speed);
                    break;
                case EnemyMovement.Cling:
                    move = Cling(ref e, to, dist, move, held);
                    break;
                case EnemyMovement.Boss:
                    move = held ? Vector2.Zero : e.Drive;
                    break;
            }
            if (e.AttackTimer > 0f) e.AttackTimer -= dt;

            // Abstoßung von Nachbarn, damit der Mob eine Masse bildet statt eines Punkts.
            Grid.Query(e.Pos, 1.6f, _neighbors);
            Vector2 push = Vector2.Zero;
            if (e.Def.Movement == EnemyMovement.Boss) _neighbors.Clear(); // ein Abschlussboss lässt sich von Zwergen nicht schieben
            foreach (int j in _neighbors)
            {
                if (j == i || e.Hidden || _items[j].Hidden) continue; // unter der Erde schiebt niemand
                if (e.Clinging || e.Has(EnemyTraits.Flat) != _items[j].Has(EnemyTraits.Flat)) continue; // am Wagen bzw. flach am Boden: kein Gedränge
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
            if (e.CorrodeTimer > 0f) e.CorrodeTimer -= dt;
            if (e.HitFlash > 0f) e.HitFlash -= dt;
        }
    }

    /// <summary>Möwe: kreist um das Ziel und stößt in Abständen geradeaus herab.</summary>
    private static Vector2 Swoop(ref Enemy e, Vector2 to, float dist, float speed)
    {
        if (e.State == EnemyState.Dazed)
        {
            // Am Köder gelandet: sitzt und frisst, danach steigt sie wieder auf.
            if (e.AttackTimer <= 0f) { e.State = EnemyState.Idle; e.AttackTimer = 2f; }
            return Vector2.Zero;
        }
        if (e.State == EnemyState.WindUp)
        {
            if (e.AttackTimer <= 0f)
            {
                e.State = EnemyState.Idle;
                e.AttackTimer = 3.5f + e.Id % 5 * 0.4f;
            }
            if (e.AttackTimer > GullDiveSeconds)
            {
                // Vorwarnung: steht in der Luft und richtet sich aufs Ziel aus; die Sturzrichtung gilt ab dem Absprung.
                if (dist > 0.5f) e.Heading = MathF.Atan2(-to.X, -to.Y);
                return Vector2.Zero;
            }
            return e.Forward * speed * GullDiveSpeedFactor;
        }
        if (dist < 0.5f) return Vector2.Zero;
        Vector2 radial = to / dist;
        float side = e.Id % 2 == 0 ? 1f : -1f;
        Vector2 tangent = new Vector2(-radial.Y, radial.X) * side;
        if (e.AttackTimer <= 0f && dist < GullOrbitRadius * 2f)
        {
            e.State = EnemyState.WindUp;
            e.AttackTimer = GullWarnSeconds + GullDiveSeconds;
            e.Heading = MathF.Atan2(-to.X, -to.Y);
        }
        return tangent * speed + radial * Math.Clamp((dist - GullOrbitRadius) * 0.8f, -speed, speed);
    }

    /// <summary>Rettungsschwimmer: Anlauf (Richtung folgt dem Ziel), dann Sprint mit fester Richtung, danach benommen.</summary>
    private static Vector2 Charge(ref Enemy e, Vector2 to, float dist, float speed, bool held, Vector2 way)
    {
        if (held) return Vector2.Zero; // eingefroren oder betäubt: Zustand wartet
        float want = dist > 1e-3f ? MathF.Atan2(-to.X, -to.Y) : e.Heading;
        switch (e.State)
        {
            case EnemyState.WindUp:
                e.Heading = want;
                if (e.AttackTimer <= 0f) { e.State = EnemyState.Attack; e.AttackTimer = ChargeSeconds; }
                return Vector2.Zero;
            case EnemyState.Attack:
                if (e.AttackTimer <= 0f) { e.State = EnemyState.Dazed; e.AttackTimer = ChargeDazedSeconds; return Vector2.Zero; }
                return e.Forward * ChargeSpeed;
            case EnemyState.Dazed:
                if (e.AttackTimer <= 0f) { e.State = EnemyState.Idle; e.AttackTimer = 2.5f; }
                return Vector2.Zero;
            default:
                if (dist < 0.5f) return Vector2.Zero;
                e.Heading = want;
                if (e.AttackTimer <= 0f && dist < ChargeTriggerRange)
                {
                    e.State = EnemyState.WindUp;
                    e.AttackTimer = ChargeWindUpSeconds;
                    return Vector2.Zero;
                }
                return way * speed;
        }
    }

    /// <summary>Maulwurf: unter der Erde schnell heran, nah am Ziel hochwühlen (Vorwarnung), oben langsam, dann wieder abtauchen.</summary>
    private static Vector2 Burrow(ref Enemy e, Vector2 to, float dist, float speed, bool held)
    {
        if (held) return Vector2.Zero;
        switch (e.State)
        {
            case EnemyState.WindUp:
                if (e.AttackTimer <= 0f) { e.State = EnemyState.Attack; e.AttackTimer = MoleUpSeconds; }
                return Vector2.Zero;
            case EnemyState.Attack:
                if (e.AttackTimer <= 0f) { e.State = EnemyState.Idle; e.AttackTimer = 2f; }
                return dist > 0.5f ? to / dist * speed * MoleSurfacedSpeedFactor : Vector2.Zero;
            default:
                if (dist < MoleSurfaceRange && e.AttackTimer <= 0f)
                {
                    e.State = EnemyState.WindUp;
                    e.AttackTimer = MoleWindUpSeconds;
                    return Vector2.Zero;
                }
                return dist > 0.5f ? to / dist * speed : Vector2.Zero;
        }
    }

    /// <summary>Quallen-Pfütze: kriecht zu der Stelle, an der der Wagen gleich vorbeikommt, und bleibt dort liegen.</summary>
    private static Vector2 Lurk(in Enemy e, Vector2 target, Vector2 targetVelocity, float speed)
    {
        Vector2 lead = targetVelocity * JellyLeadSeconds;
        float len = lead.Length();
        if (len > JellyMaxLead) lead *= JellyMaxLead / len;
        Vector2 to = target + lead - e.Pos;
        float dist = to.Length();
        return dist > 0.4f ? to / dist * MathF.Min(speed, dist * 4f) : Vector2.Zero;
    }

    /// <summary>
    /// Klammer-Krake: läuft heran (wie ein Zwerg) und springt aus der Nähe auf den Wagen zu, hängt am Wagen (Lage setzt
    /// der Kampf) oder ist nach dem Abschütteln benommen. Ein verfehlter Satz kostet sie eine Pause.
    /// </summary>
    private static Vector2 Cling(ref Enemy e, Vector2 to, float dist, Vector2 chase, bool held)
    {
        switch (e.State)
        {
            case EnemyState.WindUp:
                if (held) return Vector2.Zero;
                if (e.AttackTimer <= 0f) { e.State = EnemyState.Idle; e.AttackTimer = OctopusLungeRest; return chase; }
                if (e.AttackTimer > OctopusLungeSeconds) return Vector2.Zero; // duckt sich vor dem Satz
                return dist > 0.3f ? to / dist * OctopusLungeSpeed : Vector2.Zero;
            case EnemyState.Attack:
                return Vector2.Zero;
            case EnemyState.Dazed:
                if (!held && e.AttackTimer <= 0f) { e.State = EnemyState.Idle; e.AttackTimer = OctopusRegripSeconds; }
                return Vector2.Zero;
            default:
                if (!held && e.AttackTimer <= 0f && dist < OctopusLungeRange)
                {
                    e.State = EnemyState.WindUp;
                    e.AttackTimer = OctopusWarnSeconds + OctopusLungeSeconds;
                }
                return chase;
        }
    }

    /// <summary>Rettungsschwimmer nach einem Treffer am Fahrzeug: Sprint endet, er ist benommen.</summary>
    public static void EndCharge(ref Enemy e)
    {
        e.State = EnemyState.Dazed;
        e.AttackTimer = ChargeDazedSeconds;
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
        if (e.DamageScale > 0f && e.DamageScale != 1f)
        {
            if (e.DamageScale < 0.5f) ArmorHits++;
            amount *= e.DamageScale;
        }
        if (e.Armor > 0f)
        {
            // Sandeimer schluckt zuerst; was übrig bleibt, geht durch (wie der Eimer bei Plants vs. Zombies).
            float absorbed = MathF.Min(e.Armor, amount);
            e.Armor -= absorbed;
            amount -= absorbed;
            if (e.Armor <= 0f) ArmorPopped++;
        }
        e.Hp -= amount;
        e.LastHit = source;
        e.HitFlash = 0.1f;
    }

    /// <summary>Lebende, sichtbare Gegner im Umkreis (Mittelpunkt). Ohne Raster, gilt also auch beim Gast.</summary>
    public int CountWithin(Vector2 center, float radius)
    {
        float r2 = radius * radius;
        int n = 0;
        for (int i = 0; i < Count; i++)
        {
            ref var e = ref _items[i];
            if (e.Hp > 0f && !e.Hidden && Vector2.DistanceSquared(e.Pos, center) <= r2) n++;
        }
        return n;
    }

    /// <summary>Alle Gegner in einem Radius (Abstand zum Rand des Gegners).</summary>
    public void QueryRadius(Vector2 center, float radius, List<int> results)
    {
        Grid.Query(center, radius + 1f, results);
        for (int k = results.Count - 1; k >= 0; k--)
        {
            ref var e = ref _items[results[k]];
            float r = radius + e.Radius;
            if (e.Hp <= 0f || e.Hidden || Vector2.DistanceSquared(e.Pos, center) > r * r) results.RemoveAt(k);
        }
    }

    /// <summary>Entfernt Tote und meldet sie. Am Ende jedes Ticks aufrufen.</summary>
    public void RemoveDead(List<EnemyDeath> deaths)
    {
        for (int i = Count - 1; i >= 0; i--)
        {
            if (_items[i].Hp > 0f) continue;
            deaths.Add(new EnemyDeath(_items[i].Pos, _items[i].Elite, _items[i].LastHit, _items[i].Boss, _items[i].Type, _items[i].Cap));
            _items[i] = _items[--Count];
            _gridStale = true;
        }
    }

    /// <summary>Entfernt einen Gegner ohne Drop (z. B. vom Greifhaken gepackt).</summary>
    public Enemy Take(int i)
    {
        var e = _items[i];
        _items[i] = _items[--Count];
        _gridStale = true;
        return e;
    }

    public void Clear()
    {
        Count = 0;
        _grid.Clear();
        _gridStale = false;
    }
}
