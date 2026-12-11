using System;
using System.Numerics;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>
/// Quallen-Pfütze und Klammer-Krake (GDD 10.1, 07.12.2026), die letzten zwei Gegner aus der ursprünglichen Liste.
/// Beide greifen nicht die HP an, sondern das Fahren: die Pfütze die Lenkung, die Krake das Tempo.
/// <list type="bullet">
/// <item>Quallen-Pfütze: legt sich flach in die Fahrspur. Wer drüberfährt, bringt sie zum Platzen, rutscht ein paar
/// Sekunden und lässt eine Glibberlache zurück. Antwort: Fahrer weicht aus oder springt drüber, der Schütze schießt sie
/// vorher ab (die Lache bleibt trotzdem liegen und bremst dann die Zwerge).</item>
/// <item>Klammer-Krake: hängt sich an den Wagen und bremst ihn, jede weitere mehr. Antwort: Fahrer driftet sie ab oder
/// springt, der Schütze reißt sie mit dem Haken ab oder schießt sie vom Dach.</item>
/// </list>
/// </summary>
public sealed partial class CombatWorld
{
    // Quallen-Pfütze
    /// <summary>So lange rutscht der Wagen nach dem Überfahren einer Qualle.</summary>
    public const float JellySlipSeconds = 2.5f;
    /// <summary>Haftung des Wagens, solange er rutscht (1 = normal).</summary>
    public const float JellyGripFactor = 0.15f;
    public const float JellyPuddleRadius = 2.4f;
    public const float JellyPuddleLife = 12f;
    /// <summary>Auf der Glibberlache selbst rutscht der Wagen noch so lange nach.</summary>
    public const float JellyPuddleSlipSeconds = 0.5f;
    // Klammer-Krake
    public const int MaxClinging = 3;
    /// <summary>Jede Krake am Wagen nimmt so viel Höchsttempo, zusammen höchstens bis <see cref="OctopusMinSpeedFactor"/>.</summary>
    public const float OctopusSlowPerCling = 0.18f;
    public const float OctopusMinSpeedFactor = 0.5f;
    /// <summary>So lange muss der Fahrer driften (über <see cref="OctopusShakeMinSpeed"/>), bis alle Kraken abfliegen.</summary>
    public const float OctopusShakeSeconds = 0.7f;
    public const float OctopusShakeMinSpeed = 6f;
    public const float OctopusFlingSpeed = 14f;
    public const float OctopusFlingDamage = 25f;
    /// <summary>Abstand der Krake von der Wagenmitte, solange sie klebt (sitzt sichtbar auf der Karosserie).</summary>
    public const float ClingDistance = 1.5f;

    private float _shake;

    /// <summary>Rest-Sekunden, die der Wagen nach einer geplatzten Qualle rutscht.</summary>
    public float SlipTimer { get; private set; }
    public int JellyBursts { get; private set; }
    /// <summary>Wie oft Kraken abgeschüttelt wurden (Ton, Anzeige „Abgeschüttelt!“).</summary>
    public int OctopusShakes { get; private set; }

    /// <summary>Gast: Rutschen aus dem Snapshot.</summary>
    public void SetReplicaSlip(bool on) => SlipTimer = on ? Math.Max(SlipTimer, 0.2f) : 0f;

    /// <summary>Wie viele Kraken gerade am Wagen hängen. Liest nur die Gegnerliste, gilt also auch beim Gast.</summary>
    public int ClingCount
    {
        get
        {
            int n = 0;
            foreach (ref readonly var e in Enemies.Items) if (e.Clinging) n++;
            return n;
        }
    }

    /// <summary>Tempo-Faktor durch Kraken am Wagen (1 = keine).</summary>
    public float ClingSpeedFactor => MathF.Max(OctopusMinSpeedFactor, 1f - OctopusSlowPerCling * ClingCount);

    /// <summary>Haftungs-Faktor für das Fahrmodell: rutscht nach einer Qualle und auf Glibber.</summary>
    public float VehicleGripFactor(Vector2 pos) =>
        SlipTimer > 0f || Hazards.Contains(pos, HazardKind.Jelly) ? JellyGripFactor : 1f;

    /// <summary>Qualle überfahren: platzt, Wagen rutscht, kleiner Schaden. Die Lache entsteht beim Tod (<see cref="OnSeaCreatureDied"/>).</summary>
    private void BurstJelly(ref Enemy e, in VehicleSnapshot v)
    {
        e.Hp = 0f;
        e.LastHit = DamageSource.Other;
        JellyBursts++;
        SlipTimer = JellySlipSeconds;
        if (!v.Invulnerable && !GodMode && InvulnerableTime <= 0f) TakeHit(e.Def.ContactDamage * Stats[StatId.CollisionDamageTaken], Run.HarmSource.Sea);
    }

    /// <summary>Krake berührt den Wagen: hält sich fest, wenn noch Platz ist und sie nicht gerade abgeschüttelt wurde.</summary>
    private bool TryCling(ref Enemy e, in VehicleSnapshot v, Vector2 offset)
    {
        // Im Sprung (WindUp) packt sie immer zu, sonst erst nach der Pause.
        bool lunging = e.State == EnemyState.WindUp;
        if (!lunging && (e.State != EnemyState.Idle || e.AttackTimer > 0f)) return false;
        if (v.Airborne || ClingCount >= MaxClinging) return false;
        // Lage relativ zum Wagen merken (im Heading-Feld): so sitzt sie beim Lenken fest an derselben Stelle.
        float lx = Vector2.Dot(offset, v.Right), ly = Vector2.Dot(offset, v.Forward);
        e.Heading = MathF.Atan2(lx, ly);
        e.State = EnemyState.Attack;
        e.ContactCooldown = 1f;
        e.Knock = Vector2.Zero;
        return true;
    }

    /// <summary>Kraken am Wagen mitführen, saugen lassen und beim Drift, Sprung oder Turbo abwerfen.</summary>
    private void TickSeaCreatures(in VehicleSnapshot v, float dt)
    {
        if (SlipTimer > 0f) SlipTimer = Math.Max(0f, SlipTimer - dt);
        if (Hazards.Contains(v.Pos, HazardKind.Jelly) && !v.Airborne) SlipTimer = Math.Max(SlipTimer, JellyPuddleSlipSeconds);

        int clinging = ClingCount;
        if (clinging == 0) { _shake = 0f; return; }
        bool shaking = v.Drifting && v.Velocity.Length() >= OctopusShakeMinSpeed;
        _shake = shaking ? _shake + dt : MathF.Max(0f, _shake - dt);
        bool fling = _shake >= OctopusShakeSeconds || v.Airborne || v.Turbo;
        if (fling) { _shake = 0f; OctopusShakes++; }

        for (int i = 0; i < Enemies.Count; i++)
        {
            ref var e = ref Enemies[i];
            if (!e.Clinging) continue;
            Vector2 dir = v.Right * MathF.Sin(e.Heading) + v.Forward * MathF.Cos(e.Heading);
            if (fling)
            {
                e.State = EnemyState.Dazed;
                e.AttackTimer = EnemyField.OctopusDazedSeconds;
                e.Pos = v.Pos + dir * (VehicleRadius + e.Radius + 0.3f);
                e.Knock = dir * OctopusFlingSpeed + v.Velocity * 0.5f;
                Enemies.DamageFrom(i, OctopusFlingDamage * Stats[StatId.RamDamage], DamageSource.Ram, v.Pos);
                continue;
            }
            e.Pos = v.Pos + dir * ClingDistance;
            e.Knock = Vector2.Zero;
            // Saugt: kleiner Schaden je Sekunde, dafür bremst sie (ClingSpeedFactor).
            if (e.ContactCooldown > 0f || e.FrozenTimer > 0f || e.StunTimer > 0f) continue;
            e.ContactCooldown = 1f;
            if (!v.Invulnerable && !GodMode && InvulnerableTime <= 0f) TakeHit(e.Def.ContactDamage * Stats[StatId.CollisionDamageTaken], Run.HarmSource.Sea);
        }
    }

    /// <summary>Tote Qualle hinterlässt eine Glibberlache, egal wie sie gestorben ist.</summary>
    private void OnSeaCreatureDied(in EnemyDeath d)
    {
        if (d.Type == EnemyArchetype.Jelly) Hazards.Spawn(d.Pos, HazardKind.Jelly, JellyPuddleRadius, JellyPuddleLife);
    }
}
