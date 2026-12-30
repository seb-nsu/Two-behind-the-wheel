using System;
using System.Collections.Generic;
using System.Numerics;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>Was die Optik zeigen soll: eine Explosion, eine Schockwelle, ein Zersplittern.</summary>
public enum BlastKind : byte { Explosion, GreaseFire, Mortar, Speaker, Shatter, IceBall, Press, HayBale, Bouquet, Clippings, Pizza, Foam, Fire, Extinguish, Cones, WaterSurge, Bale, Splat, Thorns, Magma, Net, Boo }

public readonly record struct BlastEvent(Vector2 Pos, float Radius, BlastKind Kind);

/// <summary>
/// Phase 3, Aufgabe 3.9: Sahne-Mörser (Sonderwaffe des Schützen), Lautsprecher, Ölspur und Flammenwaffel,
/// Hirnfrost (Einfrieren, Zersplittern) und Rammbock-Nachlader.
/// </summary>
public sealed partial class CombatWorld
{
    public const float MortarChargeSeconds = 8f;
    public const float MortarRadius = 6f;
    public const float MortarDamage = 70f;
    public const float MortarFlightSeconds = 0.7f;
    public const float MortarRange = 30f;
    /// <summary>Lautsprecher knallt beim Zünden des Drift-Turbos (Entscheidung 04.12.2026), höchstens so oft.</summary>
    public const float SpeakerCooldown = 1f;
    public const float SpeakerRadius = 9f;
    public const float SpeakerDamage = 14f;
    public const float SpeakerStun = 1.5f;
    public const float BrainFreezeSeconds = 1.6f;
    public const float ShatterRadius = 3.2f;
    public const float ShatterDamage = 18f;
    public const int RamReloadKills = 12;
    private const float OilInterval = 0.2f;
    private const float FireInterval = 0.15f;

    private bool _specialPressed, _specialWasDown;
    private float _speakerTimer;
    private bool _turboWas;
    private float _speakerPending = -1f;

    /// <summary>
    /// Sekunden bis zur nächsten Achtel der laufenden Musik; setzt der Host jedes Bild aus dem Musik-Spieler. 0 ohne
    /// Musik (Simulation, Tests): dann knallt der Lautsprecher sofort wie bisher.
    /// </summary>
    public float SpeakerBeatWait { get; set; }

    /// <summary>Längste Wartezeit auf den Takt (s); Reaktion geht vor Musik.</summary>
    public const float SpeakerBeatWaitMax = 0.3f;

    /// <summary>Lautsprecher-Welle wartet gerade auf den Takt.</summary>
    public bool SpeakerPending => _speakerPending >= 0f;
    private float _oilTimer, _fireTimer;
    private int _ramKillsSinceReload;
    private readonly List<(Vector2 Target, float Time)> _shells = new(8);
    private readonly List<Vector2> _greaseFires = new(16);

    public HazardField Hazards { get; } = new();

    /// <summary>Ladung des Sahne-Mörsers, 0..1. Bei 1 schießt die Sondertaste des Schützen.</summary>
    public float MortarCharge { get; set; }
    public bool MortarMounted => Stats[StatId.MortarMounted] >= 0.5f;
    public bool SpeakerMounted => Stats[StatId.SpeakerMounted] >= 0.5f;
    public int MortarShots { get; private set; }

    /// <summary>Explosionen dieses Ticks für die Optik (Ringe) und fürs Netz. Der Aufrufer leert die Liste.</summary>
    public List<BlastEvent> Blasts { get; } = new(16);

    /// <summary>Gast: Mörser-Ladung vom Host.</summary>
    public void SetReplicaMortar(float charge) => MortarCharge = charge;

    private void TickArsenal(in VehicleSnapshot v, Vector2 aim, float dt)
    {
        // Sahne-Mörser: lädt, schießt auf Tastendruck (Kante) an die Zielstelle, landet nach kurzer Flugzeit.
        bool edge = _specialPressed && !_specialWasDown;
        _specialWasDown = _specialPressed;
        // Eingebaute Sonderwaffe zuerst; ist sie nicht geladen, schießt derselbe Druck den Sahne-Mörser.
        if (edge && (TryFireIceBall(v, aim) || TryFirePress(v) || TryFireHayBale(v, aim) || TryFireBouquet(v, aim) || TryFireFamilyPizza(v, aim) || TryFireFoam(v, aim) || TryFireCones(v, aim))) edge = false;
        TickIceBalls(dt);
        TickPress(dt);
        TickBouquets(dt);
        TickFamilyPizzas(dt);
        TickCones(v, dt);
        if (MortarMounted)
        {
            MortarCharge = MathF.Min(1f, MortarCharge + dt / MortarChargeSeconds * Stats[StatId.MortarChargeRate]);
            if (edge && MortarCharge >= 1f)
            {
                Vector2 to = aim - v.Pos;
                if (to.Length() > MortarRange) to = Vector2.Normalize(to) * MortarRange;
                _shells.Add((v.Pos + to, MortarFlightSeconds));
                MortarCharge = 0f;
                MortarShots++;
                float cost = Stats[StatId.MortarFuelCost];
                if (cost > 0f && Stats[StatId.FuelConsumption] > 0f) Resources.AddFuel(-cost);
            }
        }
        for (int k = _shells.Count - 1; k >= 0; k--)
        {
            var (target, t) = _shells[k];
            t -= dt;
            if (t > 0f) { _shells[k] = (target, t); continue; }
            _shells.RemoveAt(k);
            float shellDamage = MortarDamage * Stats[StatId.MortarDamage];
            Explode(target, MortarRadius * BlastScale, shellDamage, 14f, DamageSource.Mortar);
            Blasts.Add(new BlastEvent(target, MortarRadius * BlastScale, BlastKind.Mortar));
            QueueCluster(target, shellDamage);
        }

        TickSpeaker(v, dt);
        TickBuilds(v, dt);

        // Frittenfett: Ölspur hinter dem Fahrzeug, solange es fährt.
        float speed = v.Velocity.Length();
        if (Stats[StatId.OilTrail] >= 0.5f && speed > 5f && !v.Airborne)
        {
            _oilTimer -= dt;
            if (_oilTimer <= 0f)
            {
                _oilTimer = OilInterval;
                Hazards.Spawn(v.Pos - v.Forward * 2.4f, HazardKind.Oil, 1.4f, 9f);
            }
        }

        // Flammenwaffel: jedes Waffelrad zieht eine Feuerspur.
        if (Stats[StatId.FlameWaffle] >= 0.5f && speed > 3f)
        {
            _fireTimer -= dt;
            if (_fireTimer <= 0f)
            {
                _fireTimer = FireInterval;
                for (int k = 0; k < WheelCount; k++) Hazards.Spawn(WheelPosition(v.Pos, k), HazardKind.Fire, 1.1f, 1.8f);
            }
        }

        _greaseFires.Clear();
        Hazards.Update(Enemies, dt, _greaseFires);
        foreach (var p in _greaseFires)
        {
            Explode(p, HazardField.GreaseFireRadius * BlastScale, HazardField.GreaseFireDamage, 10f, DamageSource.Fire);
            Blasts.Add(new BlastEvent(p, HazardField.GreaseFireRadius * BlastScale, BlastKind.GreaseFire));
        }
    }

    /// <summary>Hirnfrost + Rammen (GDD 8.2): Standardgegner zersplittern sofort, Splitter treffen Umstehende.</summary>
    private float Shatter(int index, float ramDamage)
    {
        ref var e = ref Enemies[index];
        e.FrozenTimer = 0f;
        Vector2 pos = e.Pos;
        bool standard = !e.Immune(EnemyImmunity.Shatter);
        float dmg = standard ? e.Hp + 1f : ramDamage * 2f;
        bool shards = Stats[StatId.FrostRam] >= 0.5f;
        foreach (int j in QueryCopy(pos, ShatterRadius))
        {
            if (j == index) continue;
            Enemies.Damage(j, ShatterDamage, DamageSource.Ram);
            // Eisbrecher: Splitter frieren Umstehende ein, der nächste Stoß zersplittert auch sie.
            ref var o = ref Enemies[j];
            if (shards && o.Hp > 0f && !o.Immune(EnemyImmunity.Freeze)) o.FrozenTimer = MathF.Max(o.FrozenTimer, FrostShardSeconds);
        }
        Blasts.Add(new BlastEvent(pos, ShatterRadius, BlastKind.Shatter));
        return dmg;
    }

    private readonly List<int> _query2 = new(64);
    private List<int> QueryCopy(Vector2 c, float r)
    {
        Enemies.QueryRadius(c, r, _query2);
        return _query2;
    }

    /// <summary>Finanzamt-Luftschlag: trifft den Gegner mit den meisten HP im Umkreis, XP regnet.</summary>
    public void TaxStrike(Vector2 center, float range, float damage)
    {
        int best = -1;
        float bestHp = 0f;
        for (int i = 0; i < Enemies.Count; i++)
        {
            ref readonly var e = ref Enemies[i];
            if (Vector2.DistanceSquared(e.Pos, center) > range * range || e.MaxHp <= bestHp) continue;
            best = i;
            bestHp = e.MaxHp;
        }
        if (best < 0) return;
        Vector2 p = Enemies[best].Pos;
        Enemies.Damage(best, damage, DamageSource.Special);
        for (int k = 0; k < 8; k++)
        {
            float a = k * MathF.Tau / 8f;
            Drops.Spawn(p + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 2.5f, DropKind.XpGreen);
        }
        Blasts.Add(new BlastEvent(p, 3f, BlastKind.Explosion));
        FlushDeaths();
    }

    private void OnRamKill()
    {
        if (Stats[StatId.RamReload] < 0.5f) return;
        if (++_ramKillsSinceReload < RamReloadKills) return;
        _ramKillsSinceReload = 0;
        if (MortarMounted) MortarCharge = 1f;
        // Eiskugel: voll. Müllwagen: Rammen ist sein Alltag (Bot-Test 07.12.2026: voll alle 12 Ramm-Kills hieß
        // eine Pressladung alle 8 s), deshalb nur ein Teil.
        if (VehicleSpecial == VehicleSpecialWeapon.IceBall) SpecialCharge = 1f;
        else if (VehicleSpecial is VehicleSpecialWeapon.Press or VehicleSpecialWeapon.HayBale or VehicleSpecialWeapon.Bouquet or VehicleSpecialWeapon.FamilyPizza or VehicleSpecialWeapon.Foam or VehicleSpecialWeapon.Cones) AddSpecialCharge(PressChargePerRamReload);
    }

    /// <summary>
    /// Lautsprecher: Schockwelle beim Zünden des Drift-Turbos, betäubt kurz. Im Takt (MUSIKLISTE 7): Die Welle wartet
    /// auf die nächste Achtel der Musik (<see cref="SpeakerBeatWait"/>), höchstens <see cref="SpeakerBeatWaitMax"/>.
    /// </summary>
    private void TickSpeaker(in VehicleSnapshot v, float dt)
    {
        bool turboEdge = v.Turbo && !_turboWas;
        _turboWas = v.Turbo;
        if (_speakerTimer > 0f) _speakerTimer -= dt;
        if (!SpeakerMounted)
        {
            _speakerPending = -1f;
            return;
        }
        if (turboEdge && _speakerTimer <= 0f)
        {
            _speakerTimer = SpeakerCooldown;
            _speakerPending = Math.Clamp(SpeakerBeatWait, 0f, SpeakerBeatWaitMax);
        }
        if (_speakerPending < 0f) return;
        _speakerPending -= dt;
        if (_speakerPending > 0f) return;
        _speakerPending = -1f;
        SpeakerWave(v.Pos);
    }

    /// <summary>Eine Schockwelle des Lautsprechers (Drift-Turbo oder Bimmel-Bass); mit Bimmel-Bass größer.</summary>
    private void SpeakerWave(Vector2 pos)
    {
        float radius = SpeakerRadius * (Stats[StatId.ChimeBass] >= 0.5f ? ChimeBassRadius : 1f);
        Enemies.QueryRadius(pos, radius, _query);
        foreach (int i in _query)
        {
            ref var e = ref Enemies[i];
            Enemies.Damage(i, SpeakerDamage * Stats[StatId.SpeakerDamage], DamageSource.Speaker);
            if (!e.Immune(EnemyImmunity.Stun)) e.StunTimer = SpeakerStun;
        }
        Blasts.Add(new BlastEvent(pos, radius, BlastKind.Speaker));
    }
}
