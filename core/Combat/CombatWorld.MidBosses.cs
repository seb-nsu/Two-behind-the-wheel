using System;
using System.Numerics;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>
/// Zwischenbosse je Biom (19.12.2026, ChatGPT-Gutachten Punkt 22): In Minute 7 kommt nur am Strand die
/// Riesen-Strandkorb-Krabbe, in den anderen Biomen ein eigener Zwischenboss. Jeder fragt eine andere Zusammenarbeit
/// von Fahrer und Schütze ab als die Krabbe (Rücken anfahren) und als der Abschlussboss desselben Bioms:
/// <list type="bullet">
/// <item><b>Waschbär Langfinger</b> (Camping): flink und schwer zu treffen, schnappt sich Sprit vom Wagen und flieht zu
/// seinem Bau. Verfolgung: Mit Beute ist er langsamer und verwundbar; Rammen, Haken oder genug Treffer lassen ihn die Beute
/// fallen lassen. Entkommt er, frisst er sie und heilt sich. Stinkwolken (Dixi-Klo) hauen ihn um.</item>
/// <item><b>Mähroboter Robbi</b> (Kleingarten): Stahlgehäuse, mäht mit Ausfallschritten auf den Wagen zu. Ist der Akku leer,
/// fährt er zur Ladestation. Steht der Wagen darauf (oder fährt er drauf, während er lädt), kann er nicht laden und liegt
/// lange offen da. Rasensprenger und der Haken
/// (Not-Aus) legen ihn kurz still.</item>
/// <item><b>Hein und Fiete</b> (Hafen): zwei Fischhändler, die den Wagen in die Zange nehmen und ein Netz zwischen sich
/// werfen (Dachsprung oder raus aus der Linie). Verfehlen sie, verheddern sie sich. Fällt einer, belebt der andere ihn wieder,
/// wenn er nicht schnell genug ebenfalls fällt. Phase 2: Fischwürfe locken die Möwen an.</item>
/// <item><b>Buhuu, das Geisterbahn-Gespenst</b> (Vulkan): nimmt nur im Scheinwerferkegel vollen Schaden und schleicht sich
/// deshalb hinter den Wagen. Lange genug angestrahlt, ist es gebannt und rammbar. Buh-Durchflug mit Vorwarnung, in Phase 2
/// taucht es hinter dem Wagen auf.</item>
/// </list>
/// Sie nutzen den Ablauf der Abschlussbosse (<see cref="BossBrain"/>, Zielkreise, Phase 2 ab halben HP), zählen aber wie die
/// Krabbe als erster Boss: Ihr Sieg gibt die Evolutions-Kiste.
/// </summary>
public sealed partial class CombatWorld
{
    // Waschbär
    public const float RaccoonOrbit = 16f;
    public const float RaccoonProwlScale = 0.7f;
    public const float RaccoonFleeScale = 1.5f;
    public const float RaccoonStumbleScale = 1.8f;
    public const float RaccoonDashSpeed = 26f;
    public const float RaccoonDashRadius = 3.5f;
    public const float RaccoonDashEvery = 6f;
    public const float RaccoonStealFuel = 0.2f;
    public const float RaccoonFleeSpeed = 8.5f;
    public const float RaccoonFleeSeconds = 10f;
    /// <summary>So viel Rohschaden während der Flucht, und er lässt die Beute fallen.</summary>
    public const float RaccoonDropDamage = 220f;
    public const float RaccoonStumbleSeconds = 3f;
    public const float RaccoonFeastHeal = 0.08f;
    // Mähroboter
    public const float MowerShellScale = 0.55f;
    public const float MowerHomeScale = 1f;
    public const float MowerDockScale = 0.3f;
    public const float MowerDrainedScale = 2.2f;
    public const float MowerBatterySeconds = 18f;
    public const float MowerBatterySecondsEnraged = 13f;
    public const float MowerLowBattery = 0.2f;
    public const float MowerDockRadius = 4.5f;
    public const float MowerDockSeconds = 4f;
    public const float MowerDrainedSeconds = 7f;
    public const float MowerLungeEvery = 5f;
    public const float MowerBladeDamage = 16f;
    // Fischhändler
    public const float FishFlank = 13f;
    public const float FishNetEvery = 7f;
    public const float FishNetAim = 1.3f;
    public const float FishTangledSeconds = 3.2f;
    public const float FishTangledScale = 1.7f;
    public const float FishReviveSeconds = 10f;
    public const float FishReviveHp = 0.4f;
    public const float NetSpeedFactor = 0.4f;
    // Gespenst
    public const float GhostLitScale = 1f;
    public const float GhostDarkScale = 0.2f;
    public const float GhostBanishedScale = 2f;
    /// <summary>Halber Öffnungswinkel des Scheinwerferkegels (rad) und seine Reichweite.</summary>
    public const float GhostLightHalfAngle = 0.55f;
    public const float GhostLightRange = 32f;
    /// <summary>So lange am Stück angestrahlt, und es ist gebannt.</summary>
    public const float GhostBanishSeconds = 2f;
    public const float GhostBanishedSeconds = 3.5f;
    public const float GhostBooEvery = 7f;
    public const float GhostBooSpeed = 28f;

    /// <summary>
    /// HP eines Zwischenbosses: Grundwert aus <see cref="EnemyArchetypes"/>, gemessen gegen die Krabbe mit 2500 HP. Bekommt
    /// die Krabbe andere HP (<see cref="Boss1Hp"/>), ziehen die Zwischenbosse im selben Verhältnis mit.
    /// </summary>
    public static float MidBossHp(EnemyArchetype t) => EnemyArchetypes.Get(t).Hp * (Boss1Hp / MidBossCrabReference);
    private const float MidBossCrabReference = 2500f;

    /// <summary>Erster Boss = Zwischenboss des Bioms (aus: überall die Krabbe wie bis 18.12.2026).</summary>
    public bool MidBosses { get; set; } = true;

    /// <summary>Zwischenboss je Biom (Minute 7). Am Strand bleibt es die Krabbe.</summary>
    public static EnemyArchetype MidBossFor(BiomeId biome) => biome switch
    {
        BiomeId.Camping => EnemyArchetype.Raccoon,
        BiomeId.Garden => EnemyArchetype.Mower,
        BiomeId.Harbour => EnemyArchetype.Fishmonger,
        BiomeId.Volcano => EnemyArchetype.Ghost,
        _ => EnemyArchetype.CrabBoss,
    };

    /// <summary>Zwischenboss (statt der Krabbe), damit Anzeige und Rangfolge ihn wie die Krabbe behandeln.</summary>
    public static bool IsMidBoss(EnemyArchetype t) => t is EnemyArchetype.CrabBoss or EnemyArchetype.Raccoon or EnemyArchetype.Mower
        or EnemyArchetype.Fishmonger or EnemyArchetype.Ghost;

    /// <summary>Wie oft der Waschbär Sprit geklaut hat, wie oft er die Beute fallen ließ und wie oft er sie gefressen hat.</summary>
    public int RaccoonSteals { get; private set; }
    public int RaccoonDrops { get; private set; }
    public int RaccoonFeasts { get; private set; }
    /// <summary>Wie oft der Mähroboter mit leerem Akku dalag, weil die Station besetzt war (oder Not-Aus, Wasser).</summary>
    public int MowerDrains { get; private set; }
    public int MowerDocks { get; private set; }
    /// <summary>Netz-Würfe der Fischhändler, die den Wagen trafen bzw. in denen sie sich verhedderten.</summary>
    public int FishNetHits { get; private set; }
    public int FishTangles { get; private set; }
    public int FishRevives { get; private set; }
    /// <summary>Wie oft das Gespenst gebannt war.</summary>
    public int GhostBanishes { get; private set; }

    /// <summary>Zwischenboss erscheint (Minute 7 oder vom Zombiemeister gekauft). Hein und Fiete kommen zu zweit.</summary>
    public bool SpawnMidBoss(EnemyArchetype type, in VehicleSnapshot v, Vector2? at = null)
    {
        if (!IsMidBoss(type) || type == EnemyArchetype.CrabBoss) return false;
        var p = ClampToArena(at ?? v.Pos + v.Forward * 36f, 10f);
        if (type != EnemyArchetype.Fishmonger) return SpawnBrainBoss(type, v, p, out _);
        Vector2 side = new(v.Forward.Y, -v.Forward.X);
        if (!SpawnBrainBoss(type, v, ClampToArena(p + side * 7f, 10f), out var hein)) return false;
        if (!SpawnBrainBoss(type, v, ClampToArena(p - side * 7f, 10f), out var fiete, count: false)) return true;
        Pair(hein, fiete);
        return true;
    }

    private void Pair(ushort a, ushort b)
    {
        _brains[a].Partner = b;
        _brains[b].Partner = a;
        _brains[a].Side = 1f;
        _brains[b].Side = -1f;
        // Hein ist der mit der Mütze (Cap = Erdbeere), Fiete der ohne: der Renderer färbt sie verschieden.
        int ia = Enemies.IndexOfId(a), ib = Enemies.IndexOfId(b);
        if (ia >= 0) Enemies[ia].Gauge = 0f;
        if (ib >= 0) Enemies[ib].Gauge = 0f;
    }

    private void InitMidBoss(ref Enemy e, BossBrain b, Vector2 spawn)
    {
        float scale = MidBossHp(e.Type) / e.Def.Hp;
        e.Hp *= scale;
        e.MaxHp *= scale;
        b.LastHp = e.Hp;
        switch (e.Type)
        {
            case EnemyArchetype.Raccoon:
                e.Move = BossMove.Prowling;
                e.DamageScale = RaccoonProwlScale;
                b.AttackA = 3f; b.AttackB = 6f;
                break;
            case EnemyArchetype.Mower:
                e.Move = BossMove.Mowing;
                e.DamageScale = MowerShellScale;
                e.Gauge = 1f;
                b.Target = spawn;
                b.AttackA = 3f; b.AttackB = 5f;
                Hazards.Spawn(spawn, HazardKind.Dock, MowerDockRadius, 3600f);
                break;
            case EnemyArchetype.Fishmonger:
                e.Move = BossMove.Flanking;
                b.AttackA = 2.5f; b.AttackB = 5f;
                break;
            case EnemyArchetype.Ghost:
                e.Move = BossMove.Haunting;
                e.DamageScale = GhostDarkScale;
                // Es stellt sich mit einem Buh vor.
                b.AttackA = 1.2f; b.AttackB = 6f;
                break;
        }
    }

    private void TickMidBoss(int i, BossBrain b, in VehicleSnapshot v, float dt, float raw)
    {
        ref var e = ref Enemies[i];
        switch (e.Type)
        {
            case EnemyArchetype.Raccoon: TickRaccoon(ref e, b, v, dt, raw); break;
            case EnemyArchetype.Mower: TickMower(ref e, b, v, dt); break;
            case EnemyArchetype.Fishmonger: TickFishmonger(i, b, v, dt); break;
            case EnemyArchetype.Ghost: TickGhost(ref e, b, v, dt); break;
        }
    }

    /// <summary>Greifhaken an einem Zwischenboss.</summary>
    private bool HookMidBoss(int index, BossBrain b)
    {
        ref var e = ref Enemies[index];
        switch (e.Type)
        {
            case EnemyArchetype.Raccoon when e.Move is BossMove.Prowling or BossMove.DashAim or BossMove.Fleeing:
                // Am Schwanz gepackt: Beute fällt, er überschlägt sich.
                DropLoot(ref e, b);
                Stumble(ref e, b, RaccoonStumbleSeconds);
                return true;
            case EnemyArchetype.Mower when e.Move is BossMove.Mowing or BossMove.MowAim or BossMove.Homing:
                // Not-Aus-Knopf auf dem Deckel.
                Drain(ref e, b, MowerDrainedSeconds * 0.5f);
                return true;
            case EnemyArchetype.Fishmonger when e.Move is BossMove.Flanking or BossMove.NetAim:
                // Das Netz hängt an beiden: Wer einen am Haken hat, reißt beide ins Netz.
                Tangle(ref e, b);
                int pi = b.Partner != 0 ? Enemies.IndexOfId(b.Partner) : -1;
                if (pi >= 0 && Enemies[pi].Move is BossMove.Flanking or BossMove.NetAim) Tangle(ref Enemies[pi], _brains[b.Partner]);
                return true;
            case EnemyArchetype.Ghost when e.Move is BossMove.Haunting or BossMove.BooAim:
                // Bettlaken am Haken: festgehalten und sichtbar.
                Banish(ref e, b, GhostBanishedSeconds * 0.7f);
                return true;
        }
        return false;
    }

    // ---------- Waschbär Langfinger ----------

    private void TickRaccoon(ref Enemy e, BossBrain b, in VehicleSnapshot v, float dt, float raw)
    {
        Vector2 to = v.Pos - e.Pos;
        float dist = to.Length();
        if (e.Move is BossMove.Prowling or BossMove.DashAim or BossMove.Fleeing && Hazards.Contains(e.Pos, HazardKind.Stink) && b.AttackC <= 0f)
        {
            // Der Gestank haut ihn um (Dixi-Klo am Campingplatz).
            b.AttackC = 10f;
            DropLoot(ref e, b);
            Stumble(ref e, b, RaccoonStumbleSeconds);
        }
        switch (e.Move)
        {
            case BossMove.Prowling:
                e.State = EnemyState.Idle;
                e.DamageScale = RaccoonProwlScale;
                e.Drive = Orbit(e, to, dist, e.Speed * 0.8f, RaccoonOrbit);
                if (b.AttackA <= 0f && dist < 28f)
                {
                    float aim = e.Enraged ? 0.8f : 1f;
                    b.Target = ClampToArena(v.Pos + v.Velocity * aim * 0.8f, 3f);
                    WarnLine(e.Pos, b.Target, RaccoonDashRadius * 0.7f, aim);
                    Warn(b.Target, RaccoonDashRadius, aim);
                    e.Move = BossMove.DashAim;
                    b.Timer = aim;
                }
                else if (e.Enraged && b.AttackB <= 0f && dist < 30f)
                {
                    // Phase 2: Mülltüten mit Bananenschalen, der Wagen rutscht.
                    b.AttackB = 7f;
                    for (int k = 0; k < 3; k++)
                        Strike(ClampToArena(v.Pos + v.Velocity * 1.1f + (k == 0 ? Vector2.Zero : Rng.InsideCircle(7f)), 3f), 3f, 1.4f, BossStrikeKind.Trash);
                }
                break;
            case BossMove.DashAim:
                e.Drive = Vector2.Zero;
                e.DamageScale = RaccoonProwlScale;
                b.Timer -= dt;
                if (b.Timer > 0f) break;
                e.Move = BossMove.Dashing;
                b.Timer = Vector2.Distance(e.Pos, b.Target) / RaccoonDashSpeed;
                break;
            case BossMove.Dashing:
            {
                b.Timer -= dt;
                Vector2 d = b.Target - e.Pos;
                float len = d.Length();
                e.Drive = len > 0.3f ? d / len * MathF.Min(RaccoonDashSpeed, len / dt) : Vector2.Zero;
                bool reached = Vector2.Distance(v.Pos, e.Pos) <= RaccoonDashRadius + VehicleRadius * 0.5f && !v.Airborne;
                if (!reached && b.Timer > 0f && len > 0.5f) break;
                b.AttackA = e.Enraged ? RaccoonDashEvery * 0.7f : RaccoonDashEvery;
                if (reached) StealFuel(ref e, b, v);
                else
                {
                    BossStrikesDodged++;
                    Stumble(ref e, b, 2.2f);
                }
                break;
            }
            case BossMove.Fleeing:
            {
                e.DamageScale = RaccoonFleeScale;
                b.Timer -= dt;
                b.Shake += raw;
                Vector2 away = dist > 0.5f ? -to / dist : -v.Forward;
                // Nicht in die Arena-Wand: zur Mitte hin abbiegen, sobald er nahe am Rand ist.
                Vector2 inward = -e.Pos / MathF.Max(1f, e.Pos.Length());
                float edge = Math.Clamp((e.Pos.Length() - (ArenaHalfExtent - 25f)) / 15f, 0f, 1f);
                Vector2 dir = Vector2.Normalize(away * (1f - edge) + inward * edge + new Vector2(1e-4f));
                e.Drive = dir * RaccoonFleeSpeed * (e.Enraged ? 1.1f : 1f);
                bool rammed = e.LastHit == DamageSource.Ram && raw > 0f;
                if (rammed || b.Shake >= RaccoonDropDamage)
                {
                    DropLoot(ref e, b);
                    Stumble(ref e, b, RaccoonStumbleSeconds);
                    break;
                }
                if (b.Timer <= 0f)
                {
                    e.Move = BossMove.Feasting;
                    b.Timer = 3f;
                    e.Drive = Vector2.Zero;
                }
                break;
            }
            case BossMove.Feasting:
                e.Drive = Vector2.Zero;
                e.DamageScale = 1.2f;
                b.Timer -= dt;
                if (b.Timer > 0f) break;
                // Beute verputzt: heilt sich und ist wieder flink.
                if (b.Loot > 0f)
                {
                    e.Hp = MathF.Min(e.MaxHp, e.Hp + e.MaxHp * RaccoonFeastHeal);
                    RaccoonFeasts++;
                }
                b.Loot = 0f;
                e.Move = BossMove.Prowling;
                break;
            case BossMove.Stumbled:
                e.Drive = Vector2.Zero;
                e.State = EnemyState.Dazed;
                e.DamageScale = RaccoonStumbleScale;
                b.Timer -= dt;
                if (b.Timer <= 0f)
                {
                    e.State = EnemyState.Idle;
                    e.Move = b.Loot > 0f ? BossMove.Fleeing : BossMove.Prowling;
                    if (e.Move == BossMove.Fleeing) { b.Timer = RaccoonFleeSeconds * 0.5f; b.Shake = 0f; }
                }
                break;
        }
        e.Gauge = Math.Clamp(b.Loot / RaccoonStealFuel, 0f, 1f);
    }

    private void StealFuel(ref Enemy e, BossBrain b, in VehicleSnapshot v)
    {
        e.Drive = Vector2.Zero;
        bool safe = _vehicle.Invulnerable || GodMode || InvulnerableTime > 0f;
        float want = e.Enraged ? RaccoonStealFuel * 1.25f : RaccoonStealFuel;
        float taken = safe ? 0f : MathF.Min(want, Resources.Fuel);
        Resources.AddFuel(-taken);
        // Auch mit leerem Tank haut er ab: Die Verfolgung ist der Witz, nicht die Beute.
        b.Loot = MathF.Max(taken, 0.05f);
        RaccoonSteals++;
        BossStrikeHits++;
        BossHit(6f);
        e.Move = BossMove.Fleeing;
        e.DamageScale = RaccoonFleeScale;
        b.Timer = RaccoonFleeSeconds;
        b.Shake = 0f;
    }

    private void DropLoot(ref Enemy e, BossBrain b)
    {
        if (b.Loot <= 0f) return;
        // Ein Kanister bringt 30 %: wer ihn einholt, bekommt etwas mehr zurück.
        Drops.Spawn(e.Pos + e.Forward * -2f, DropKind.Fuel);
        b.Loot = 0f;
        RaccoonDrops++;
    }

    private static void Stumble(ref Enemy e, BossBrain b, float seconds)
    {
        e.Move = BossMove.Stumbled;
        e.State = EnemyState.Dazed;
        e.Drive = Vector2.Zero;
        e.DamageScale = RaccoonStumbleScale;
        b.Timer = seconds;
    }

    // ---------- Mähroboter Robbi ----------

    private void TickMower(ref Enemy e, BossBrain b, in VehicleSnapshot v, float dt)
    {
        Vector2 to = v.Pos - e.Pos;
        float dist = to.Length();
        Vector2 dir = dist > 0.5f ? to / dist : e.Forward;
        bool carOnDock = !v.Airborne && Vector2.Distance(v.Pos, b.Target) <= MowerDockRadius + VehicleRadius * 0.5f;
        if (e.Move is BossMove.Mowing or BossMove.Homing && b.AttackC <= 0f && Hazards.Contains(e.Pos, HazardKind.Spray))
        {
            // Wasser im Gehäuse: Kurzschluss.
            b.AttackC = 10f;
            Drain(ref e, b, 3f);
        }
        switch (e.Move)
        {
            case BossMove.Mowing:
                e.DamageScale = MowerShellScale;
                e.Gauge -= dt / (e.Enraged ? MowerBatterySecondsEnraged : MowerBatterySeconds);
                e.Drive = dir * e.Speed * (e.Enraged ? 1.3f : 1f) * (dist > 4f ? 1f : 0.3f);
                if (e.Gauge <= MowerLowBattery)
                {
                    e.Move = BossMove.Homing;
                    break;
                }
                if (b.AttackA <= 0f && dist < 16f)
                {
                    b.AttackA = e.Enraged ? MowerLungeEvery * 0.7f : MowerLungeEvery;
                    b.Target2 = ClampToArena(e.Pos + dir * MathF.Min(18f, dist + 6f), 3f);
                    // Schneidwerk: drei Kreise auf der Spur, der Wagen springt drüber oder fährt raus.
                    for (int k = 1; k <= 3; k++)
                        Strike(Vector2.Lerp(e.Pos, b.Target2, k / 3f), 2.6f, 0.8f + k * 0.12f, BossStrikeKind.Blade);
                    e.Move = BossMove.MowAim;
                    b.Timer = 0.8f;
                }
                else if (e.Enraged && b.AttackB <= 0f && dist < 24f)
                {
                    // Phase 2: Steinschlag aus dem Auswurf.
                    b.AttackB = 6f;
                    for (int k = 0; k < 4; k++)
                        Strike(ClampToArena(v.Pos + v.Velocity * 0.9f + Rng.InsideCircle(6f), 3f), 2.2f, 1.3f, BossStrikeKind.Stones);
                }
                break;
            case BossMove.MowAim:
                e.DamageScale = MowerShellScale;
                b.Timer -= dt;
                Vector2 d = b.Target2 - e.Pos;
                float len = d.Length();
                // Kurzes Zögern, dann mit Vollgas über die Spur.
                e.Drive = b.Timer > 0.4f ? Vector2.Zero : len > 0.5f ? d / len * 20f : Vector2.Zero;
                if (b.Timer <= -0.6f || (b.Timer <= 0f && len < 1f)) e.Move = BossMove.Mowing;
                break;
            case BossMove.Homing:
            {
                e.DamageScale = MowerHomeScale;
                Vector2 home = b.Target - e.Pos;
                float hl = home.Length();
                e.Drive = hl > 0.5f ? home / hl * MathF.Min(e.Speed * 1.4f, hl * 3f) : Vector2.Zero;
                if (carOnDock && hl < MowerDockRadius + 3f)
                {
                    // Station besetzt: Akku ist leer, er bleibt liegen.
                    Drain(ref e, b, MowerDrainedSeconds);
                    break;
                }
                if (hl < 1f)
                {
                    e.Move = BossMove.Docked;
                    b.Timer = MowerDockSeconds;
                    MowerDocks++;
                }
                break;
            }
            case BossMove.Docked:
                e.Drive = Vector2.Zero;
                e.DamageScale = MowerDockScale;
                if (carOnDock)
                {
                    // Der Wagen schiebt ihn vom Ladekontakt: Laden bricht ab, der Akku ist leer.
                    Drain(ref e, b, MowerDrainedSeconds);
                    break;
                }
                e.Gauge = MathF.Min(1f, e.Gauge + dt / MowerDockSeconds);
                b.Timer -= dt;
                if (b.Timer <= 0f) { e.Gauge = 1f; e.Move = BossMove.Mowing; b.AttackA = 1.5f; }
                break;
            case BossMove.Drained:
                e.Drive = Vector2.Zero;
                e.State = EnemyState.Dazed;
                e.DamageScale = MowerDrainedScale;
                b.Timer -= dt;
                if (b.Timer <= 0f)
                {
                    // Notstrom: weiter mähen, aber bald wieder zur Station.
                    e.State = EnemyState.Idle;
                    e.Gauge = MathF.Max(e.Gauge, 0.55f);
                    e.Move = BossMove.Mowing;
                    b.AttackA = 2f;
                }
                break;
        }
    }

    private void Drain(ref Enemy e, BossBrain b, float seconds)
    {
        e.Move = BossMove.Drained;
        e.State = EnemyState.Dazed;
        e.Drive = Vector2.Zero;
        e.DamageScale = MowerDrainedScale;
        b.Timer = seconds;
        MowerDrains++;
    }

    // ---------- Hein und Fiete ----------

    private void TickFishmonger(int i, BossBrain b, in VehicleSnapshot v, float dt)
    {
        ref var e = ref Enemies[i];
        int pi = b.Partner != 0 ? Enemies.IndexOfId(b.Partner) : -1;
        Vector2 right = new(v.Forward.Y, -v.Forward.X);
        switch (e.Move)
        {
            case BossMove.Flanking:
            {
                e.DamageScale = 1f;
                e.State = EnemyState.Idle;
                // In die Zange: einer links, einer rechts davon, wo der Wagen in einer Sekunde ist. Wer Tempo oder
                // Richtung ändert, steht beim Wurf nicht mehr zwischen ihnen.
                var slot = ClampToArena(v.Pos + v.Velocity * 1.1f + right * FishFlank * b.Side, 3f);
                Vector2 d = slot - e.Pos;
                float len = d.Length();
                e.Drive = len > 0.5f ? d / len * MathF.Min(e.Speed * (e.Enraged ? 1.2f : 1f), len * 2f) : Vector2.Zero;
                // Nur Hein (Seite +1) gibt das Kommando zum Netz, solange Fiete steht.
                if (b.Side > 0f && pi >= 0 && b.AttackA <= 0f && Enemies[pi].Move == BossMove.Flanking
                    && Vector2.Distance(e.Pos, v.Pos) < 20f && Vector2.Distance(Enemies[pi].Pos, v.Pos) < 20f)
                {
                    // Das Netz fliegt quer über die Stelle, an der der Wagen gleich ist, von Heins zu Fietes Seite.
                    b.AttackA = e.Enraged ? FishNetEvery * 0.7f : FishNetEvery;
                    var c = ClampToArena(v.Pos + v.Velocity * FishNetAim * 0.8f, 3f);
                    b.Target = ClampToArena(c + right * FishFlank * b.Side, 2f);
                    b.Target2 = ClampToArena(c - right * FishFlank * b.Side, 2f);
                    NetLine(b.Target, b.Target2);
                    e.Move = BossMove.NetAim;
                    e.Drive = Vector2.Zero;
                    b.Timer = FishNetAim;
                    ref var p = ref Enemies[pi];
                    p.Move = BossMove.NetAim;
                    p.Drive = Vector2.Zero;
                    _brains[p.Id].Timer = FishNetAim;
                    break;
                }
                if (e.Enraged && b.AttackB <= 0f && Vector2.Distance(e.Pos, v.Pos) < 28f)
                {
                    // Phase 2: Fischwurf; wo er landet, liegt Köder und die Möwen kommen.
                    b.AttackB = 6f;
                    for (int k = 0; k < 2; k++)
                        Strike(ClampToArena(v.Pos + v.Velocity * 1.2f + (k == 0 ? Vector2.Zero : Rng.InsideCircle(6f)), 3f), 2.6f, 1.4f, BossStrikeKind.Fish);
                }
                break;
            }
            case BossMove.NetAim:
                e.Drive = Vector2.Zero;
                e.DamageScale = 1f;
                b.Timer -= dt;
                if (b.Timer > 0f) break;
                // Die Netz-Kreise lösen sich selbst auf; ob einer traf, steht danach in _netHit (Auswertung unten).
                e.Move = BossMove.Flanking;
                break;
            case BossMove.Tangled:
                e.Drive = Vector2.Zero;
                e.State = EnemyState.Dazed;
                e.DamageScale = FishTangledScale;
                b.Timer -= dt;
                if (b.Timer <= 0f) { e.Move = BossMove.Flanking; e.State = EnemyState.Idle; }
                break;
            case BossMove.Mourning:
            {
                e.State = EnemyState.Idle;
                e.DamageScale = 1.3f;
                Vector2 d = b.Target - e.Pos;
                float len = d.Length();
                e.Drive = len > 1.5f ? d / len * e.Speed * 1.3f : Vector2.Zero;
                if (len <= 1.5f) b.Timer -= dt;
                e.Gauge = 1f - Math.Clamp(b.Timer / FishReviveSeconds, 0f, 1f);
                if (b.Timer <= 0f) ReviveFishmonger(i, b, v);
                return;
            }
        }
        // Auswertung des Netzes: Hat es den Wagen nicht erwischt, hängen beide drin.
        if (b.Side > 0f && _netPending && !HasStrike(BossStrikeKind.Net))
        {
            _netPending = false;
            if (_netHit) { FishNetHits++; }
            else
            {
                FishTangles++;
                ref var me = ref Enemies[i];
                Tangle(ref me, b);
                if (pi >= 0)
                {
                    ref var p = ref Enemies[pi];
                    if (p.Move != BossMove.Mourning) Tangle(ref p, _brains[p.Id]);
                }
            }
        }
        Enemies[i].Gauge = 0f;
    }

    private bool _netPending, _netHit;
    private int _fishSkip;

    private bool HasStrike(BossStrikeKind kind)
    {
        foreach (var s in _strikes) if (s.Kind == kind) return true;
        return false;
    }

    private void NetLine(Vector2 a, Vector2 b)
    {
        float len = Vector2.Distance(a, b);
        int n = Math.Max(3, (int)MathF.Ceiling(len / 3.2f));
        for (int k = 0; k <= n; k++)
            Strike(Vector2.Lerp(a, b, k / (float)n), 2f, FishNetAim, BossStrikeKind.Net);
        _netPending = true;
        _netHit = false;
    }

    private static void Tangle(ref Enemy e, BossBrain b)
    {
        e.Move = BossMove.Tangled;
        e.State = EnemyState.Dazed;
        e.Drive = Vector2.Zero;
        e.DamageScale = FishTangledScale;
        b.Timer = FishTangledSeconds;
    }

    /// <summary>
    /// Ein Fischhändler fällt: Lebt der andere noch, kniet er sich zu ihm und belebt ihn in <see cref="FishReviveSeconds"/>
    /// wieder. Das zählt noch nicht als Boss-Sieg. Gibt true zurück, wenn der Tod nur ein „Hinfallen“ war.
    /// </summary>
    private bool FishmongerFell(in EnemyDeath d)
    {
        ushort dead = 0, alive = 0;
        foreach (var (id, b) in _brains)
        {
            int idx = Enemies.IndexOfId(id);
            if (idx < 0 && b.Partner != 0) dead = id;
            else if (idx >= 0 && Enemies[idx].Type == EnemyArchetype.Fishmonger && Enemies[idx].Hp > 0f) alive = id;
        }
        if (dead == 0)
        {
            // Zweiter Bruder aus demselben Tick: Der erste hat den Sieg schon gezählt.
            if (_fishSkip == 0) return false;
            _fishSkip--;
            return true;
        }
        var fallen = _brains[dead];
        _brains.Remove(dead);
        if (alive == 0 || fallen.Partner != alive)
        {
            // Beide auf einmal gefallen (z. B. eine Explosion): ein Sieg, der zweite Tod zählt nicht mehr.
            if (fallen.Partner != 0 && _brains.Remove(fallen.Partner)) _fishSkip++;
            return false;
        }
        var mourner = _brains[alive];
        int ai = Enemies.IndexOfId(alive);
        ref var m = ref Enemies[ai];
        m.Move = BossMove.Mourning;
        m.State = EnemyState.Idle;
        mourner.Target = d.Pos;
        mourner.Timer = FishReviveSeconds;
        mourner.Partner = 0;
        mourner.FallenSide = fallen.Side;
        _netPending = false;
        Drops.Spawn(d.Pos, DropKind.XpGold);
        return true;
    }

    private void ReviveFishmonger(int i, BossBrain b, in VehicleSnapshot v)
    {
        var at = ClampToArena(b.Target + new Vector2(2f, 0f), 3f);
        ushort me = Enemies[i].Id;
        Enemies[i].Move = BossMove.Flanking;
        Enemies[i].Gauge = 0f;
        b.AttackA = 3f;
        if (!SpawnBrainBoss(EnemyArchetype.Fishmonger, v, at, out var back, count: false)) return;
        int bi = Enemies.IndexOfId(back);
        Enemies[bi].Hp = Enemies[bi].MaxHp * FishReviveHp;
        _brains[back].LastHp = Enemies[bi].Hp;
        _brains[back].Partner = me;
        _brains[back].Side = b.FallenSide;
        b.Partner = back;
        FishRevives++;
    }

    // ---------- Buhuu, das Geisterbahn-Gespenst ----------

    /// <summary>Steht der Punkt im Scheinwerferkegel des Wagens?</summary>
    public static bool InHeadlights(in VehicleSnapshot v, Vector2 p) => InHeadlights(v.Pos, v.Forward, p);

    /// <summary>Wie oben, mit Lage und Blickrichtung des Wagens (Anzeige beim Gast).</summary>
    public static bool InHeadlights(Vector2 car, Vector2 forward, Vector2 p)
    {
        Vector2 d = p - car;
        float len = d.Length();
        if (len > GhostLightRange) return false;
        if (len < 2.5f) return true;
        return Vector2.Dot(d / len, forward) >= MathF.Cos(GhostLightHalfAngle);
    }

    private void TickGhost(ref Enemy e, BossBrain b, in VehicleSnapshot v, float dt)
    {
        bool lit = InHeadlights(v, e.Pos);
        switch (e.Move)
        {
            case BossMove.Haunting:
            {
                e.State = EnemyState.Idle;
                e.DamageScale = lit ? GhostLitScale : GhostDarkScale;
                // Angestrahlt füllt sich der Bann, im Dunkeln fällt er langsam wieder ab.
                e.Gauge = Math.Clamp(e.Gauge + (lit ? dt / GhostBanishSeconds : -dt / (GhostBanishSeconds * 1.6f)), 0f, 1f);
                if (e.Gauge >= 1f) { Banish(ref e, b, GhostBanishedSeconds); break; }
                // Es will hinter den Wagen, aus dem Licht.
                var behind = ClampToArena(v.Pos - v.Forward * 11f + new Vector2(MathF.Cos(b.Spin), MathF.Sin(b.Spin)) * 3f, 3f);
                b.Spin += dt * 1.3f;
                Vector2 d = behind - e.Pos;
                float len = d.Length();
                float speed = e.Speed * (e.Enraged ? 1.25f : 1f) * (lit ? 0.75f : 1f);
                e.Drive = len > 0.5f ? d / len * MathF.Min(speed, len * 2f) : Vector2.Zero;
                float dist = Vector2.Distance(v.Pos, e.Pos);
                if (b.AttackA <= 0f && dist < 22f)
                {
                    Vector2 through = dist > 0.5f ? (v.Pos - e.Pos) / dist : -e.Forward;
                    b.Target = ClampToArena(v.Pos + through * 10f, 3f);
                    float aim = e.Enraged ? 0.9f : 1.1f;
                    int n = 5;
                    for (int k = 1; k <= n; k++)
                        Strike(Vector2.Lerp(e.Pos, b.Target, k / (float)n), 2.4f, aim + k * 0.08f, BossStrikeKind.Boo);
                    e.Move = BossMove.BooAim;
                    b.Timer = aim;
                    e.Drive = Vector2.Zero;
                }
                else if (e.Enraged && b.AttackB <= 0f)
                {
                    // Phase 2: verschwindet und taucht hinter dem Wagen wieder auf.
                    b.AttackB = 9f;
                    b.Target2 = ClampToArena(v.Pos - v.Forward * 8f, 3f);
                    Warn(b.Target2, 2.5f, 0.8f);
                    e.Move = BossMove.Vanishing;
                    b.Timer = 0.8f;
                    e.Gauge = MathF.Max(0f, e.Gauge - 0.3f);
                }
                break;
            }
            case BossMove.BooAim:
                e.Drive = Vector2.Zero;
                e.DamageScale = lit ? GhostLitScale : GhostDarkScale;
                b.Timer -= dt;
                if (b.Timer > 0f) break;
                e.Move = BossMove.Booing;
                b.Timer = Vector2.Distance(e.Pos, b.Target) / GhostBooSpeed + 0.4f;
                break;
            case BossMove.Booing:
            {
                e.DamageScale = GhostDarkScale;
                b.Timer -= dt;
                Vector2 d = b.Target - e.Pos;
                float len = d.Length();
                e.Drive = len > 0.3f ? d / len * MathF.Min(GhostBooSpeed, len / dt) : Vector2.Zero;
                if (b.Timer <= 0f || len < 0.5f)
                {
                    e.Move = BossMove.Haunting;
                    b.AttackA = e.Enraged ? GhostBooEvery * 0.7f : GhostBooEvery;
                }
                break;
            }
            case BossMove.Vanishing:
                e.Drive = Vector2.Zero;
                e.DamageScale = GhostDarkScale;
                b.Timer -= dt;
                if (b.Timer > 0f) break;
                e.Pos = b.Target2;
                e.Move = BossMove.Haunting;
                break;
            case BossMove.Banished:
                e.Drive = Vector2.Zero;
                e.State = EnemyState.Dazed;
                e.DamageScale = GhostBanishedScale;
                b.Timer -= dt;
                e.Gauge = 1f;
                if (b.Timer <= 0f)
                {
                    e.State = EnemyState.Idle;
                    e.Move = BossMove.Haunting;
                    e.Gauge = 0f;
                    b.AttackA = MathF.Max(b.AttackA, 2f);
                }
                break;
        }
    }

    private void Banish(ref Enemy e, BossBrain b, float seconds)
    {
        e.Move = BossMove.Banished;
        e.State = EnemyState.Dazed;
        e.Drive = Vector2.Zero;
        e.DamageScale = GhostBanishedScale;
        e.Gauge = 1f;
        b.Timer = seconds;
        GhostBanishes++;
    }

    /// <summary>Nur Vorwarnung (ohne Einschlag) als Linie aus Kreisen, z. B. der Anlauf des Waschbären.</summary>
    private void WarnLine(Vector2 from, Vector2 to, float radius, float seconds)
    {
        float len = Vector2.Distance(from, to);
        int n = Math.Max(1, (int)(len / (radius * 2.2f)));
        for (int k = 1; k < n; k++) Warn(Vector2.Lerp(from, to, k / (float)n), radius, seconds);
    }
}
