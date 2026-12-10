using System;
using System.Numerics;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>
/// Finalboss „Der Kunde“ (Plan 7.2, GDD 10.3, 10.12.2026): Im Vulkan-Freizeitpark ist die Schlussbestellung kein Halten in
/// der Zone, sondern ein riesiger Mutant, der seine Bestellung will. Er erscheint, sobald der Wagen am Ziel ankommt, und die
/// Runde endet erst, wenn er satt ist (seine HP sind der Hunger). Er wechselt zwischen zwei Phasen:
/// <list type="bullet">
/// <item><b>Verfolgung:</b> Er rennt dem Wagen hinterher und grapscht nach ihm (Zielkreis vor ihm). Der Fahrer hält Abstand,
/// der Schütze füttert ihn von hinten. Er will eine bestimmte Sorte (Wunschblase, wechselt alle 9 s): die richtige Sorte
/// zählt doppelt, die falsche halb (beim Eiswagen über die Mützen-Regel). Der Greifhaken bindet ihm die Schnürsenkel
/// zusammen: Er stolpert und nimmt kurz doppelten Schaden.</item>
/// <item><b>Abwehr (Reklamation):</b> Er bleibt stehen, verschränkt die Arme (fast alles prallt ab), wirft Retouren auf den
/// Wagen und schickt einen Beschwerde-Trupp (Spucker). Die Bimmel (andere Wagen: die Hupe) oder ein Treffer mit der Sonderwaffe
/// beendet das Schmollen sofort: Er reißt den Mund auf und nimmt ein paar Sekunden lang zweieinhalbfachen Schaden.</item>
/// </list>
/// Ab halben HP ist er König: Wünsche wechseln schneller, er rennt schneller, wirft auch beim Verfolgen Retouren, und jede
/// Reklamation beginnt mit einem Wutanfall (Schockwelle, Dachsprung weicht aus).
/// </summary>
public sealed partial class CombatWorld
{
    public const float CustomerChaseSeconds = 12f;
    public const float CustomerSulkSeconds = 8f;
    public const float CustomerGobbleSeconds = 4.5f;
    public const float CustomerTripSeconds = 3f;
    public const float CustomerArriveSeconds = 1.6f;
    public const float CustomerWishEvery = 9f;
    public const float CustomerWishEveryEnraged = 6f;
    public const float CustomerSulkScale = 0.25f;
    public const float CustomerGobbleScale = 2f;
    public const float CustomerTripScale = 2f;
    public const float CustomerSnatchRange = 8f;
    public const float CustomerSnatchDamage = 18f;
    public const float CustomerReturnDamage = 10f;
    public const float CustomerTantrumRadius = 12f;
    /// <summary>Abklingzeit der Hupe gegen das Schmollen (Wagen ohne Bimmel).</summary>
    public const float CustomerHornCooldown = 12f;
    public const int CustomerComplaintTroop = 4;

    /// <summary>Wie oft der Kunde nach dem Wagen gegrapscht und getroffen hat.</summary>
    public int CustomerSnatches { get; private set; }
    /// <summary>Wie oft er geschmollt (Reklamation) hat.</summary>
    public int CustomerSulks { get; private set; }
    /// <summary>Wie oft Bimmel, Hupe oder Sonderwaffe ihn zum Schlingen gebracht haben.</summary>
    public int CustomerGobbles { get; private set; }
    /// <summary>Wie oft er über die zusammengebundenen Schnürsenkel gestolpert ist.</summary>
    public int CustomerTrips { get; private set; }

    /// <summary>Der Kunde ist satt (besiegt): Das Spiel liefert die Schlussbestellung aus.</summary>
    public event Action? CustomerSatisfied;

    /// <summary>In welchem Biom die Schlussbestellung der Finalboss ist (Finale im Vulkan-Freizeitpark).</summary>
    public static bool HasCustomerBoss(World.BiomeId biome) => biome == World.BiomeId.Volcano;

    /// <summary>Der Kunde erscheint an der Schlussbestellung (<paramref name="at"/>), mit einem Aufprall als Vorwarnung.</summary>
    public bool SpawnCustomer(in VehicleSnapshot v, Vector2 at) => SpawnFinalBoss(EnemyArchetype.Customer, v, at);

    private void InitCustomer(ref Enemy e, BossBrain b)
    {
        e.Move = BossMove.Arriving;
        e.DamageScale = CustomerSulkScale;
        e.Cap = CapsMatter ? IceFlavors.FromIndex(Rng.NextInt(IceFlavors.Count)) : IceFlavor.None;
        b.Timer = CustomerArriveSeconds;
        b.AttackA = 2.5f;
        b.AttackB = CustomerWishEvery;
        Strike(e.Pos, 7f, CustomerArriveSeconds, BossStrikeKind.Tantrum);
    }

    /// <summary>Was die Sonderwaffe des Wagens an Schaden macht (zählt als „etwas Ordentliches in den Mund“).</summary>
    public static bool IsSpecialSource(DamageSource s) => s is DamageSource.IceBall or DamageSource.Press or DamageSource.HayBale
        or DamageSource.Bouquet or DamageSource.FamilyPizza or DamageSource.Foam or DamageSource.Cone;

    private void TickCustomer(ref Enemy e, BossBrain b, in VehicleSnapshot v, float dt, float lost)
    {
        Vector2 to = v.Pos - e.Pos;
        float dist = to.Length();
        Vector2 dir = dist > 0.5f ? to / dist : e.Forward;
        if (e.Move != BossMove.Arriving && b.AttackB <= 0f)
        {
            b.AttackB = e.Enraged ? CustomerWishEveryEnraged : CustomerWishEvery;
            if (e.Cap != IceFlavor.None) e.Cap = IceFlavors.FromIndex((int)e.Cap + Rng.NextInt(IceFlavors.Count - 1));
        }
        if (lost > 0f && IsSpecialSource(e.LastHit) && e.Move is BossMove.Chasing or BossMove.Snatching or BossMove.Sulking)
            Gobble(ref e, b);
        switch (e.Move)
        {
            case BossMove.Arriving:
                e.Drive = Vector2.Zero;
                e.DamageScale = CustomerSulkScale;
                b.Timer -= dt;
                if (b.Timer <= 0f) Chase(ref e, b);
                break;
            case BossMove.Chasing:
            {
                e.DamageScale = 1f;
                e.State = EnemyState.Idle;
                float speed = e.Speed * (e.Enraged ? 1.2f : 1f);
                e.Drive = dir * (dist > 5f ? speed : speed * 0.4f);
                b.Shake -= dt;
                if (e.Enraged)
                {
                    b.Trail -= dt;
                    if (b.Trail <= 0f) { b.Trail = 5f; ReturnVolley(e, v, 3); }
                }
                if (b.AttackA <= 0f && dist < CustomerSnatchRange && !v.Airborne)
                {
                    e.Move = BossMove.Snatching;
                    b.Timer = 0.7f;
                    b.Target = ClampToArena(e.Pos + dir * 4.5f, 3f);
                    Strike(b.Target, 4f, 0.7f, BossStrikeKind.Snatch);
                }
                else if (b.Shake <= 0f) Sulk(ref e, b);
                break;
            }
            case BossMove.Snatching:
                e.Drive = Vector2.Zero;
                b.Timer -= dt;
                if (b.Timer > 0f) break;
                b.AttackA = e.Enraged ? 2.5f : 3.5f;
                e.Move = BossMove.Chasing;
                break;
            case BossMove.Sulking:
                e.Drive = Vector2.Zero;
                e.DamageScale = CustomerSulkScale;
                b.Timer -= dt;
                b.Trail -= dt;
                if (b.Trail <= 0f)
                {
                    b.Trail = e.Enraged ? 1.8f : 2.4f;
                    ReturnVolley(e, v, e.Enraged ? 5 : 3);
                }
                if (b.Timer <= 0f) Chase(ref e, b);
                break;
            case BossMove.Gobbling:
                e.Drive = Vector2.Zero;
                e.DamageScale = CustomerGobbleScale;
                b.Timer -= dt;
                if (b.Timer <= 0f) Chase(ref e, b);
                break;
            case BossMove.Tripped:
                e.Drive = Vector2.Zero;
                e.State = EnemyState.Dazed;
                e.DamageScale = CustomerTripScale;
                b.Timer -= dt;
                if (b.Timer <= 0f) Chase(ref e, b);
                break;
        }
        e.Gauge = e.Move switch
        {
            BossMove.Sulking => Math.Clamp(b.Timer / CustomerSulkSeconds, 0f, 1f),
            BossMove.Gobbling => Math.Clamp(b.Timer / CustomerGobbleSeconds, 0f, 1f),
            _ => 0f,
        };
    }

    private void Chase(ref Enemy e, BossBrain b)
    {
        e.Move = BossMove.Chasing;
        e.State = EnemyState.Idle;
        e.DamageScale = 1f;
        b.Shake = CustomerChaseSeconds;
        b.Trail = 3f;
    }

    private void Sulk(ref Enemy e, BossBrain b)
    {
        e.Move = BossMove.Sulking;
        e.Drive = Vector2.Zero;
        e.DamageScale = CustomerSulkScale;
        b.Timer = CustomerSulkSeconds;
        b.Trail = 1f;
        CustomerSulks++;
        int n = e.Enraged ? CustomerComplaintTroop + 2 : CustomerComplaintTroop;
        MakeRoom(n, e.Pos);
        for (int k = 0; k < n; k++)
        {
            float a = k * MathF.Tau / n + 0.4f;
            Enemies.Spawn(ClampToArena(e.Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 5f, 2f), EnemyArchetype.Spitter);
        }
        if (e.Enraged) Strike(e.Pos, CustomerTantrumRadius, 1.2f, BossStrikeKind.Tantrum);
    }

    private void Gobble(ref Enemy e, BossBrain b)
    {
        e.Move = BossMove.Gobbling;
        e.State = EnemyState.Idle;
        e.Drive = Vector2.Zero;
        e.DamageScale = CustomerGobbleScale;
        b.Timer = CustomerGobbleSeconds;
        CustomerGobbles++;
    }

    /// <summary>Retouren: zurückgeschickte Eisbecher fallen in einer Reihe quer zur Fahrt auf den Wagen.</summary>
    private void ReturnVolley(in Enemy e, in VehicleSnapshot v, int n)
    {
        Vector2 aim = v.Pos + v.Velocity * 1.1f;
        Vector2 d = aim - e.Pos;
        Vector2 side = d.LengthSquared() > 0.01f ? Vector2.Normalize(new Vector2(-d.Y, d.X)) : Vector2.UnitX;
        for (int k = 0; k < n; k++)
            Strike(ClampToArena(aim + side * ((k - (n - 1) * 0.5f) * 4.2f), 2f), 2.6f, 1.3f, BossStrikeKind.Return);
    }

    /// <summary>
    /// Bimmel oder Hupe in der Nähe des schmollenden Kunden: Er vergisst die Reklamation und reißt den Mund auf.
    /// Beim Eiswagen nur, wenn die Bimmel wirklich klingt; andere Wagen hupen mit eigener Abklingzeit.
    /// </summary>
    private bool CalmCustomer(Vector2 truckPos, bool chime)
    {
        for (int i = 0; i < Enemies.Count; i++)
        {
            ref var e = ref Enemies[i];
            if (e.Type != EnemyArchetype.Customer || !_brains.TryGetValue(e.Id, out var b)) continue;
            if (!chime && b.AttackC > 0f) return false;
            if (e.Move != BossMove.Sulking || Vector2.Distance(e.Pos, truckPos) > ChimeRadius) return false;
            if (!chime) b.AttackC = CustomerHornCooldown;
            Gobble(ref e, b);
            return true;
        }
        return false;
    }

    /// <summary>Hupe eines Wagens ohne Bimmel (Kante): wirkt nur auf den schmollenden Kunden.</summary>
    public bool Honk(Vector2 truckPos) => CalmCustomer(truckPos, false);
}
