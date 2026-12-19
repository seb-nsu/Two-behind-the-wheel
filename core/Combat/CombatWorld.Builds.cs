using System;
using System.Collections.Generic;
using System.Numerics;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>
/// Evolutionen und Kartenfamilien (Gutachten 18.12.2026, Punkt 16, GDD 7.4): Jede zentrale Waffe bekommt eine
/// Evolution, dazu fünf Build-Richtungen, deren Karten die Regeln ändern statt nur Zahlen zu erhöhen.
/// <list type="bullet">
/// <item><b>Drift:</b> Driftreifen (weniger Schaden im Drift), Evolution Regenbogen-Spur (Streuselkanone).</item>
/// <item><b>Frost und Rammen:</b> Eisbrecher (Gerammte frieren ein, Splitter frieren Umstehende ein).</item>
/// <item><b>Greifhaken:</b> Schrottsammler (Würfe laden Sonderwaffe und Mörser), Evolution Abrissbirne (Wurf prallt nach).</item>
/// <item><b>Bimmel:</b> Glockenspiel (kürzere Pause), Evolution Bimmel-Bass (Lautsprecher), Stammkundschaft.</item>
/// <item><b>Explosionen:</b> Knallzucker (größere Explosionen), Evolution Sahne-Streubombe (Mörser), Kettenreaktion
/// (Risiko: Folge-Explosionen schubsen den Wagen).</item>
/// </list>
/// Alles rechnet Host/lokal; der Gast sieht die Folgen über Explosionen (<see cref="Blasts"/>) und Flächen.
/// </summary>
public sealed partial class CombatWorld
{
    /// <summary>Regenbogen-Spur: so oft legt der driftende Wagen ein Stück Spur.</summary>
    public const float RainbowInterval = 0.12f;
    public const float RainbowRadius = 1.4f;
    public const float RainbowLife = 2.5f;
    /// <summary>Eisbrecher: so lange frieren Gerammte ein, die den Stoß überleben (der nächste Stoß zersplittert sie).</summary>
    public const float FrostRamSeconds = 1.5f;
    /// <summary>Eisbrecher: so lange frieren Umstehende ein, die ein Splitter trifft.</summary>
    public const float FrostShardSeconds = 1.2f;
    /// <summary>Schrottsammler: Ladung der Sonderwaffe je Wurf.</summary>
    public const float HookSpecialCharge = 0.06f;
    /// <summary>Schrottsammler: Ladung des Sahne-Mörsers je Wurf.</summary>
    public const float HookMortarCharge = 0.15f;
    /// <summary>Abrissbirne: so weit springt das Geworfene nach dem Aufschlag weiter.</summary>
    public const float BounceDistance = 6f;
    public const float BounceDelay = 0.35f;
    public const float BounceDamage = 30f;
    /// <summary>Bimmel-Bass: so viele Schockwellen pro Melodie, im Abstand von <see cref="ChimeBassInterval"/>.</summary>
    public const int ChimeBassWaves = 4;
    public const float ChimeBassInterval = 1.5f;
    /// <summary>Bimmel-Bass: größere Schockwellen (Faktor auf <see cref="SpeakerRadius"/>).</summary>
    public const float ChimeBassRadius = 1.3f;
    /// <summary>Stammkundschaft: Ladung von Sonderwaffe und Mörser je bedientem Bimmel-Kunden.</summary>
    public const float RegularsSpecialCharge = 0.2f;
    public const float RegularsMortarCharge = 0.25f;
    /// <summary>Sahne-Streubombe: Nachzügler je Granate, Abstand, Verzögerung, Schadensanteil.</summary>
    public const int ClusterBomblets = 4;
    public const float ClusterSpread = 4.5f;
    public const float ClusterDelay = 0.3f;
    public const float ClusterRadius = 3.5f;
    public const float ClusterDamageShare = 0.45f;
    /// <summary>Kettenreaktion: Chance, Radius und Schaden einer Folge-Explosion.</summary>
    public const float ChainChance = 0.35f;
    public const float ChainRadius = 2.6f;
    public const float ChainDamage = 18f;
    public const float ChainDelay = 0.12f;
    /// <summary>
    /// Kettenreaktion, Risiko: eine Folge-Explosion im Radius schubst den Wagen (m/s). Bot-Messung 19.12.2026: 4 HP
    /// Schaden je Folge-Explosion kostete den Explosions-Build gut eine Minute, das war keine Wahl mehr, sondern eine Falle.
    /// </summary>
    public const float ChainShove = 3f;
    /// <summary>Folge-Explosionen, die den Wagen geschubst haben.</summary>
    public int ChainShoves { get; private set; }
    /// <summary>Höchstens so viele Explosionen warten gleichzeitig (Kettenreaktion bleibt endlich).</summary>
    public const int MaxPendingBlasts = 48;

    private readonly struct PendingBlast
    {
        public PendingBlast(Vector2 pos, float delay, float radius, float damage, float knock, DamageSource source, bool shovesTruck)
        {
            Pos = pos; Delay = delay; Radius = radius; Damage = damage; Knock = knock; Source = source; ShovesTruck = shovesTruck;
        }

        public Vector2 Pos { get; }
        public float Delay { get; init; }
        public float Radius { get; }
        public float Damage { get; }
        public float Knock { get; }
        public DamageSource Source { get; }
        public bool ShovesTruck { get; }
    }

    private readonly List<PendingBlast> _pendingBlasts = new(MaxPendingBlasts);
    private float _rainbowTimer;
    private int _bassWaves;
    private float _bassTimer;

    /// <summary>Folge-Explosionen der Kettenreaktion (Anzeige, Tests).</summary>
    public int ChainBlasts { get; private set; }
    /// <summary>Nachprall-Einschläge der Abrissbirne.</summary>
    public int Bounces { get; private set; }
    /// <summary>Nachzügler der Sahne-Streubombe.</summary>
    public int Bomblets { get; private set; }
    /// <summary>Schockwellen des Bimmel-Basses.</summary>
    public int BassWaves { get; private set; }
    /// <summary>Gegner, die der Eisbrecher beim Rammen eingefroren hat.</summary>
    public int RamFreezes { get; private set; }

    /// <summary>Faktor für eigene Explosionen (Knallzucker).</summary>
    private float BlastScale => Stats[StatId.BlastRadius];

    /// <summary>Wartende Explosionen (für Tests).</summary>
    public int PendingBlasts => _pendingBlasts.Count;

    /// <summary>Driftreifen: Faktor auf erlittenen Kontaktschaden.</summary>
    private float DriftHarm(in VehicleSnapshot v) => v.Drifting ? Stats[StatId.DriftDamageTaken] : 1f;

    /// <summary>Spur, Bimmel-Bass und wartende Explosionen; aus <see cref="TickArsenal"/>.</summary>
    private void TickBuilds(in VehicleSnapshot v, float dt)
    {
        if (Stats[StatId.RainbowTrail] >= 0.5f && v.Drifting && !v.Airborne && v.Velocity.LengthSquared() > 16f)
        {
            _rainbowTimer -= dt;
            if (_rainbowTimer <= 0f)
            {
                _rainbowTimer = RainbowInterval;
                Hazards.Spawn(v.Pos - v.Forward * 2.2f, HazardKind.Sprinkles, RainbowRadius, RainbowLife);
            }
        }

        if (_bassWaves > 0)
        {
            if (!SpeakerMounted || Stats[StatId.ChimeBass] < 0.5f) _bassWaves = 0;
            else
            {
                _bassTimer -= dt;
                if (_bassTimer <= 0f)
                {
                    _bassTimer = ChimeBassInterval;
                    _bassWaves--;
                    BassWaves++;
                    SpeakerWave(v.Pos);
                }
            }
        }

        for (int k = 0; k < _pendingBlasts.Count; k++)
        {
            var b = _pendingBlasts[k];
            float left = b.Delay - dt;
            if (left > 0f) { _pendingBlasts[k] = b with { Delay = left }; continue; }
            _pendingBlasts.RemoveAt(k--);
            Explode(b.Pos, b.Radius, b.Damage, b.Knock, b.Source);
            Blasts.Add(new BlastEvent(b.Pos, b.Radius, b.Source == DamageSource.Mortar ? BlastKind.Mortar : BlastKind.Explosion));
            if (!b.ShovesTruck || v.Airborne) continue;
            Vector2 away = v.Pos - b.Pos;
            float reach = b.Radius + VehicleRadius;
            if (away.LengthSquared() > reach * reach) continue;
            VehicleKick += (away.LengthSquared() > 1e-4f ? Vector2.Normalize(away) : v.Forward) * ChainShove;
            ChainShoves++;
        }
    }

    private void QueueBlast(in PendingBlast b)
    {
        if (_pendingBlasts.Count < MaxPendingBlasts) _pendingBlasts.Add(b);
    }

    /// <summary>Sahne-Streubombe: vier Nachzügler rund um den Einschlag.</summary>
    private void QueueCluster(Vector2 center, float shellDamage)
    {
        if (Stats[StatId.ClusterMortar] < 0.5f) return;
        float turn = Time * 1.7f; // jedes Mal etwas gedreht, ohne den Zufall zu verbrauchen
        for (int k = 0; k < ClusterBomblets; k++)
        {
            float a = turn + k * MathF.Tau / ClusterBomblets;
            var p = center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * ClusterSpread * BlastScale;
            QueueBlast(new PendingBlast(p, ClusterDelay + k * 0.06f, ClusterRadius * BlastScale, shellDamage * ClusterDamageShare, 8f, DamageSource.Mortar, false));
            Bomblets++;
        }
    }

    /// <summary>Greifhaken-Familie: Ladung (Schrottsammler) und Nachprall (Abrissbirne) für einen Wurf.</summary>
    private void OnThrowImpact(Vector2 pos, Vector2 dir, float radius)
    {
        if (Stats[StatId.HookCharge] >= 0.5f)
        {
            AddSpecialCharge(HookSpecialCharge);
            if (MortarMounted) MortarCharge = MathF.Min(1f, MortarCharge + HookMortarCharge);
        }
        if (Stats[StatId.WreckingBall] >= 0.5f && dir.LengthSquared() > 1e-4f)
        {
            Bounces++;
            QueueBlast(new PendingBlast(pos + Vector2.Normalize(dir) * BounceDistance, BounceDelay, MathF.Max(2.5f, radius * 0.8f), BounceDamage, 14f, DamageSource.Hook, false));
        }
    }

    /// <summary>Kettenreaktion: wer durch eine Explosion stirbt, explodiert mit etwas Glück selbst.</summary>
    private void MaybeChainBlast(in EnemyDeath d)
    {
        if (Stats[StatId.ChainReaction] < 0.5f || d.Boss) return;
        if (d.Source is not (DamageSource.Explosion or DamageSource.Mortar or DamageSource.Fire or DamageSource.Hook)) return;
        if (_pendingBlasts.Count >= MaxPendingBlasts || Rng.NextFloat() >= ChainChance) return;
        ChainBlasts++;
        QueueBlast(new PendingBlast(d.Pos, ChainDelay, ChainRadius * BlastScale, ChainDamage, 8f, DamageSource.Explosion, true));
    }

    /// <summary>Bimmel-Bass: die Melodie startet die Wellenfolge (erste Welle sofort).</summary>
    private void StartChimeBass()
    {
        if (Stats[StatId.ChimeBass] < 0.5f || !SpeakerMounted) return;
        _bassWaves = ChimeBassWaves;
        _bassTimer = 0f;
    }

    /// <summary>Stammkundschaft: ein bedienter Bimmel-Kunde lädt Sonderwaffe und Mörser.</summary>
    private void OnRegularServed()
    {
        if (Stats[StatId.ChimeRegulars] < 0.5f) return;
        AddSpecialCharge(RegularsSpecialCharge);
        if (MortarMounted) MortarCharge = MathF.Min(1f, MortarCharge + RegularsMortarCharge);
    }

    /// <summary>Eisbrecher: Überlebende eines Stoßes frieren ein.</summary>
    private void FreezeOnRam(ref Enemy e)
    {
        if (Stats[StatId.FrostRam] < 0.5f || e.Hp <= 0f || e.Immune(EnemyImmunity.Freeze)) return;
        e.FrozenTimer = MathF.Max(e.FrozenTimer, FrostRamSeconds);
        RamFreezes++;
    }
}
