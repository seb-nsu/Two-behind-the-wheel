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
    /// <summary>Ätzende Dünger-Wolke (Kleingarten, GDD 10.2): schmilzt Panzer (Sandeimer, Krabben- und Boss-Panzer) und ätzt leicht.</summary>
    Acid,
    /// <summary>Fontäne aus Rasensprenger oder Hydrant (Kleingarten): holt Möwen vom Himmel, Gegner am Boden werden nass und langsam.</summary>
    Spray,
    /// <summary>Fisch-Köder aus einem Fischfass (Hafen, GDD 10.2): lockt Möwen an, die dort landen und überfahren werden können.</summary>
    FishBait,
    /// <summary>Ölfleck des Zombiemeisters (GDD 12.1): der Wagen rutscht wie auf Glibber. Brennt wie Öl.</summary>
    Slick,
    /// <summary>Gartenschlauch-Sperre des Zombiemeisters (GDD 12.1): Wasserwand, der Wagen fährt darin nur halb so schnell.</summary>
    Hose,
    /// <summary>Vorwarnung eines Abschlussboss-Angriffs: hier schlägt es ein, wenn die Fläche abläuft. Wirkt selbst nicht.</summary>
    BossWarning,
    /// <summary>Möwenmist des Königs der Möwen: der Wagen rutscht.</summary>
    Guano,
    /// <summary>Glühende Kohle des Grillkönigs: schadet Wagen und Gegnern.</summary>
    Embers,
    /// <summary>Dornenranken des Zwergenkönigs: der Wagen wird langsam und zerkratzt.</summary>
    Thorns,
    /// <summary>Tintenwolke der Hafenkrake: verschmiert die Scheibe des Schützen.</summary>
    Ink,
    /// <summary>Lava-Pfütze des Magma-Maskottchens: wie Lava, entzündet die Stoßstange.</summary>
    Magma,
    /// <summary>Baken einer Baustelle (Schichtereignis): der Wagen fährt darin Schritttempo.</summary>
    Roadworks,
    /// <summary>Fischernetz von Hein und Fiete: der Wagen hängt darin fest und fährt langsam.</summary>
    Net,
    /// <summary>Ladestation des Mähroboters: wirkt selbst nicht; steht der Wagen darauf, kann er nicht laden.</summary>
    Dock,
    /// <summary>Regenbogen-Spur (Evolution der Streuselkanone): Streusel am Boden bremsen und verletzen Gegner.</summary>
    Sprinkles,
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
    /// <summary>Lava-Pfütze des Magma-Maskottchens: so schnell verbrennen Gegner am Boden darin.</summary>
    public const float MagmaEnemyDps = 18f;
    /// <summary>Regenbogen-Spur: Schaden je Sekunde für Gegner am Boden darin.</summary>
    public const float SprinkleDps = 16f;
    public const float GreaseFireRadius = 4.5f;
    public const float GreaseFireDamage = 45f;
    /// <summary>So lange bleibt ein Gegner nach dem Ausrutschen langsam.</summary>
    public const float SunscreenSlowSeconds = 0.5f;
    /// <summary>So lange steht ein Gegner nach dem Verlassen der Stinkwolke noch benommen.</summary>
    public const float StinkStunSeconds = 0.6f;
    /// <summary>Ätzschaden je Sekunde in der Dünger-Wolke.</summary>
    public const float AcidDps = 6f;
    /// <summary>So lange bleibt der Panzer nach dem Verlassen der Wolke weich.</summary>
    public const float AcidCorrodeSeconds = 2.5f;
    /// <summary>Schaden je Sekunde für Fliegendes im Sprühwasser (Möwe hat 14 HP: nach gut einer halben Sekunde unten).</summary>
    public const float SprayFlyingDps = 26f;
    /// <summary>So weit riechen Möwen den Fisch-Köder.</summary>
    public const float BaitLureRadius = 22f;
    /// <summary>So lange frisst eine Möwe nach dem Landen noch, wenn der Köder weg ist.</summary>
    public const float BaitFeedSeconds = 1.5f;
    /// <summary>Möwen, die ein Köder auf den Boden geholt hat.</summary>
    public int GullsLured { get; private set; }
    /// <summary>Fliegende Gegner, die das Sprühwasser vom Himmel geholt hat (Anzeige, Tests).</summary>
    public int SprayDowned { get; private set; }

    private readonly Hazard[] _items = new Hazard[Capacity];
    private readonly List<int> _query = new(64);
    public int Count { get; private set; }
    public ReadOnlySpan<Hazard> Items => _items.AsSpan(0, Count);

    public void Clear() => Count = 0;

    /// <summary>Alle Flächen einer Art entfernen (Ladestation, wenn der Mähroboter besiegt ist).</summary>
    public void RemoveKind(HazardKind kind)
    {
        for (int i = Count - 1; i >= 0; i--)
            if (_items[i].Kind == kind) _items[i] = _items[--Count];
    }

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
            if (h.Kind == HazardKind.Acid)
            {
                enemies.QueryRadius(h.Pos, h.Radius, _query);
                foreach (int e in _query)
                {
                    enemies.KnockOffArmor(e);
                    ref var en = ref enemies[e];
                    en.CorrodeTimer = Math.Max(en.CorrodeTimer, AcidCorrodeSeconds);
                    enemies.Damage(e, AcidDps * dt, DamageSource.Prop);
                }
                continue;
            }
            if (h.Kind == HazardKind.Spray)
            {
                enemies.QueryRadius(h.Pos, h.Radius, _query);
                foreach (int e in _query)
                {
                    ref var en = ref enemies[e];
                    if (en.Has(EnemyTraits.Flying))
                    {
                        bool alive = en.Hp > 0f;
                        enemies.Damage(e, SprayFlyingDps * dt, DamageSource.Prop);
                        if (alive && en.Hp <= 0f) SprayDowned++;
                    }
                    else if (!en.Immune(EnemyImmunity.Slow)) en.SlowTimer = Math.Max(en.SlowTimer, SunscreenSlowSeconds);
                }
                continue;
            }
            if (h.Kind == HazardKind.FishBait)
            {
                // Möwen im weiten Umkreis fliegen zum Köder, wer ihn erreicht, landet und frisst (benommen, rammbar).
                enemies.QueryRadius(h.Pos, BaitLureRadius, _query);
                foreach (int e in _query)
                {
                    ref var en = ref enemies[e];
                    if (!en.Has(EnemyTraits.Flying)) continue;
                    var to = h.Pos - en.Pos;
                    float d = to.Length();
                    if (d <= h.Radius)
                    {
                        if (en.State != EnemyState.Dazed) GullsLured++;
                        en.State = EnemyState.Dazed;
                        en.AttackTimer = Math.Max(en.AttackTimer, BaitFeedSeconds);
                    }
                    // Doppelt so schnell wie der eigene Flug, damit der Köder gegen den Zug zum Wagen gewinnt.
                    else if (en.State != EnemyState.Dazed) en.Pos += to / d * MathF.Min(d, 2f * en.Speed * dt);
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
            if (h.Kind == HazardKind.Sprinkles)
            {
                // Streusel kleben: Gegner werden langsam und nehmen Schaden, Fliegendes bleibt unberührt.
                enemies.QueryRadius(h.Pos, h.Radius, _query);
                foreach (int e in _query)
                {
                    ref var en = ref enemies[e];
                    if (en.Aloft) continue;
                    if (!en.Immune(EnemyImmunity.Slow)) en.SlowTimer = Math.Max(en.SlowTimer, SunscreenSlowSeconds);
                    enemies.Damage(e, SprinkleDps * dt, DamageSource.Sprinkle);
                }
                continue;
            }
            if (h.Kind == HazardKind.Magma)
            {
                // Wie Lava: Gegner am Boden verbrennen, Bosse und Fliegendes nicht.
                enemies.QueryRadius(h.Pos, h.Radius, _query);
                foreach (int e in _query)
                {
                    ref var en = ref enemies[e];
                    if (en.Boss || en.Aloft) continue;
                    enemies.Damage(e, MagmaEnemyDps * dt, DamageSource.Fire);
                }
                continue;
            }
            if (h.Kind is not (HazardKind.Fire or HazardKind.Embers)) continue;

            enemies.QueryRadius(h.Pos, h.Radius, _query);
            foreach (int e in _query)
            {
                if (h.Kind == HazardKind.Embers && enemies[e].Boss) continue; // der Grillkönig steht in seiner eigenen Glut
                enemies.Damage(e, FireDps * dt, DamageSource.Fire);
            }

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
