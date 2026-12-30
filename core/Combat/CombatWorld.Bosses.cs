using System;
using System.Collections.Generic;
using System.Numerics;
using ZweiAmSteuer.Core.Stats;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>Was ein Abschlussboss gerade tut. Geht mit 5 Bit ins Netz (Renderer, Anzeige, Fahr-Effekte beim Gast).</summary>
public enum BossMove : byte
{
    None,
    // König der Möwen
    Circling, DiveAim, Diving, Grounded, Calling,
    // Grillkönig
    Walking, Lobbing, Overheated, Gagging,
    // Zwergenkönig
    Guarded, Exposed, Summoning,
    // Hafenkrake
    Submerged, Surfacing, Up, GrabWindUp, Grabbing,
    // Magma-Maskottchen
    Hot, Throwing, StompWindUp, Cooled,
    // Der Kunde (Finalboss Vulkan, 10.12.2026)
    Arriving, Chasing, Snatching, Sulking, Gobbling, Tripped,
    // Zwischenbosse (19.12.2026): Waschbär
    Prowling, DashAim, Dashing, Fleeing, Feasting, Stumbled,
    // Mähroboter
    Mowing, MowAim, Homing, Docked, Drained,
    // Hein und Fiete
    Flanking, NetAim, Tangled, Mourning,
    // Geisterbahn-Gespenst
    Haunting, BooAim, Booing, Vanishing, Banished,
}

/// <summary>Angriff mit Vorwarnung: ein Zielkreis am Boden (<see cref="HazardKind.BossWarning"/>), der nach Ablauf zuschlägt.</summary>
public enum BossStrikeKind : byte { Guano, GasBottle, Thorns, GnomeShell, Tentacle, Surface, Magma, Stomp, Snatch, Return, Tantrum, Trash, Blade, Stones, Net, Fish, Boo }

public struct BossStrike
{
    public Vector2 Pos;
    public float Radius;
    public float Timer;
    public BossStrikeKind Kind;
}

/// <summary>
/// Abschlussbosse je Biom (08.12.2026, Plan 5.1/5.3, GDD 10.3): In Minute 14 kommt statt der zweiten Krabbe der Boss des
/// Bioms. Jeder hat zwei Phasen (ab halben HP wütend, neue Angriffe), Angriffe mit Vorwarnung am Boden und eine Schwäche,
/// die Fahrer und Schütze gemeinsam ausnutzen:
/// <list type="bullet">
/// <item><b>König der Möwen</b> (Strand): kreist hoch, stößt mit Schatten-Vorwarnung herab und klaut Eis (Erfahrung).
/// Verfehlt er, sitzt er benommen am Boden und lässt sich rammen. Ruft Möwen, in Phase 2 Möwenmist (Wagen rutscht, Scheibe
/// verschmiert). Haken, Fontänen und Fischköder holen ihn herunter. Stirbt er, gibt er das Geklaute zurück.</item>
/// <item><b>Grillkönig</b> (Camping): Deckel zu = gepanzert. Wirft Gasflaschen auf Zielkreise und klappt danach überhitzt
/// den Deckel auf (doppelter Schaden). Stinkwolke lässt ihn würgen, der Haken reißt den Deckel auf. Phase 2: Glut-Spur.</item>
/// <item><b>Zwergenkönig</b> (Kleingarten): Leibgarde aus Eimer-Zwergen umkreist ihn, solange einer lebt, prallt fast alles
/// ab. Dünger und der Haken (Krone) nehmen den Schutz. Dornenringe um den Wagen, Phase 2: Böller-Zwerge als Geschosse.</item>
/// <item><b>Hafenkrake</b> (Hafen): taucht ab (unverwundbar) und unter dem Wagen auf, Tentakelschläge in Linien, packt den
/// Wagen und zieht ihn heran (Drift, Turbo, Sprung, Haken oder 150 Schaden befreien). Phase 2: Tintenwolke blendet.</item>
/// <item><b>Vulki, das Magma-Maskottchen</b> (Vulkan): glühend fast unverwundbar, jeder Treffer kühlt, die Eiskugel sofort
/// ganz. Erkaltet nimmt er doppelten Schaden. Lava-Würfe, Stampf-Schockwelle (Dachsprung weicht aus).</item>
/// </list>
/// Der Ablauf läuft nur beim Host; der Gast sieht <see cref="Enemy.Move"/>, <see cref="Enemy.Gauge"/> und die Bodenflächen.
/// </summary>
public sealed partial class CombatWorld
{
    /// <summary>Ab diesem HP-Anteil wird ein Abschlussboss wütend (Phase 2).</summary>
    public const float BossEnrageFraction = 0.5f;

    // König der Möwen
    public const float GullKingOrbit = 13f;
    public const float GullKingDiveSpeed = 30f;
    public const float GullKingAim = 1.4f;
    public const float GullKingAimEnraged = 1.1f;
    public const float GullKingDiveEvery = 7f;
    public const float GullKingDiveRadius = 4.5f;
    public const float GullKingGroundedSeconds = 3.2f;
    public const float GullKingGroundedScale = 1.5f;
    public const float GullKingStealFraction = 0.3f;
    public const float GullKingCallEvery = 16f;
    public const float GullKingGuanoEvery = 9f;
    public const float GuanoGripFactor = 0.35f;
    // Grillkönig
    public const float GrillLidScale = 0.6f;
    public const float GrillOpenScale = 2f;
    public const float GrillLobEvery = 6f;
    public const float GrillOverheatSeconds = 3.2f;
    public const float GrillBottleDamage = 20f;
    public const float EmbersVehicleDps = 8f;
    // Zwergenkönig
    public const float GnomeKingShieldScale = 0.15f;
    public const float GnomeKingExposedScale = 1.3f;
    public const float GnomeKingExposedSeconds = 12f;
    public const int GnomeKingGuards = 8;
    public const float GnomeKingGuardRing = 4.5f;
    public const float ThornSpeedFactor = 0.55f;
    public const float ThornVehicleDps = 4f;
    // Hafenkrake
    public const float KrakenUpSeconds = 9f;
    public const float KrakenDiveSeconds = 4f;
    public const float KrakenGrabRange = 10f;
    public const float KrakenGrabSpeedFactor = 0.35f;
    public const float KrakenGrabBreakDamage = 150f;
    public const float KrakenGrabMaxSeconds = 5f;
    public const float KrakenPull = 7f;
    // Magma-Maskottchen
    public const float MascotHotScale = 0.3f;
    public const float MascotCooledScale = 2f;
    /// <summary>So viel Rohschaden kühlt ihn von voller Glut auf null.</summary>
    public const float MascotCoolDamage = 400f;
    public const float MascotCooledSeconds = 6f;
    public const float MascotStompRadius = 11f;
    public const float MagmaVehicleDps = 10f;

    private sealed class BossBrain
    {
        public float Timer;
        public float AttackA, AttackB, AttackC;
        public Vector2 Target;
        public int Stolen;
        public float LastHp;
        public float LastScale = 1f;
        public float Shake, GrabHp, GrabTime;
        public float Trail;
        public float CrownOff;
        public float Spin;
        public int Volley;
        public readonly List<ushort> Guards = new();
        // Zwischenbosse: zweites Ziel (Ausfallschritt, Teleport), Beute des Waschbären, Partner der Fischhändler.
        public Vector2 Target2;
        public float Loot;
        public ushort Partner;
        public float Side = 1f, FallenSide = 1f;
    }

    private readonly Dictionary<ushort, BossBrain> _brains = new();
    private readonly List<BossStrike> _strikes = new();
    private readonly List<int> _bossQuery = new(64);

    /// <summary>Wartende Angriffe mit Vorwarnung (Tests, Bot).</summary>
    public IReadOnlyList<BossStrike> Strikes => _strikes;
    /// <summary>Einmaliger Stoß auf das Fahrzeug in diesem Tick (m/s), z. B. Schockwelle. Das Spiel addiert ihn direkt.</summary>
    public Vector2 VehicleKick { get; private set; }
    /// <summary>Abschlussboss-Angriffe, die den Wagen getroffen haben.</summary>
    public int BossStrikeHits { get; private set; }
    /// <summary>Abschlussboss-Angriffe, denen der Wagen ausgewichen ist (Zielkreis verlassen oder drübergesprungen).</summary>
    public int BossStrikesDodged { get; private set; }
    /// <summary>Erfahrung, die der König der Möwen insgesamt geklaut hat, und wie oft.</summary>
    public int XpStolen { get; private set; }
    public int GullKingSteals { get; private set; }
    /// <summary>Wie oft ein Abschlussboss wütend wurde (Phase 2), für die Anzeige.</summary>
    public int BossEnrages { get; private set; }
    /// <summary>Wie oft sich der Wagen aus dem Griff der Hafenkrake befreit hat.</summary>
    public int KrakenEscapes { get; private set; }
    /// <summary>Wie oft das Magma-Maskottchen erkaltet ist.</summary>
    public int MascotCooldowns { get; private set; }
    /// <summary>Wie oft der Grillkönig überhitzt war.</summary>
    public int GrillOverheats { get; private set; }

    /// <summary>Abschlussboss je Biom (Minute 14).</summary>
    public static EnemyArchetype FinalBossFor(BiomeId biome) => biome switch
    {
        BiomeId.Camping => EnemyArchetype.GrillKing,
        BiomeId.Garden => EnemyArchetype.GnomeKing,
        BiomeId.Harbour => EnemyArchetype.Kraken,
        BiomeId.Volcano => EnemyArchetype.MagmaMascot,
        _ => EnemyArchetype.GullKing,
    };

    private void MakeRoom(int slots, Vector2 near)
    {
        while (Enemies.Count > EnemyField.Capacity - slots)
        {
            int far = -1;
            float best = -1f;
            for (int i = 0; i < Enemies.Count; i++)
            {
                if (Enemies[i].Boss) continue;
                float d = Vector2.DistanceSquared(Enemies[i].Pos, near);
                if (d > best) { best = d; far = i; }
            }
            if (far < 0) return;
            Enemies.Take(far);
        }
    }

    /// <summary>Abschlussboss erscheint (Minute 14 oder vom Zombiemeister gekauft). <paramref name="at"/> = fester Ort.</summary>
    public bool SpawnFinalBoss(EnemyArchetype type, in VehicleSnapshot v, Vector2? at = null)
    {
        if (!EnemyArchetypes.Get(type).IsBoss || IsMidBoss(type)) return false;
        return SpawnBrainBoss(type, v, ClampToArena(at ?? v.Pos + v.Forward * 36f, 10f), out _);
    }

    /// <summary>Boss mit eigenem Ablauf erscheint an <paramref name="p"/> (Abschluss- und Zwischenbosse).</summary>
    private bool SpawnBrainBoss(EnemyArchetype type, in VehicleSnapshot v, Vector2 p, out ushort id, bool count = true)
    {
        id = 0;
        // Volles Feld in Minute 14: die fernsten Kleingegner weichen (Boss plus Leibgarde des Zwergenkönigs).
        MakeRoom(type == EnemyArchetype.GnomeKing ? 1 + GnomeKingGuards : 1, v.Pos);
        if (!Enemies.Spawn(p, type)) return false;
        int i = Enemies.Count - 1;
        var b = new BossBrain { LastHp = Enemies[i].Hp };
        id = Enemies[i].Id;
        _brains[id] = b;
        if (count) BossesSpawned++;
        ref var e = ref Enemies[i];
        Vector2 to = v.Pos - p;
        e.Heading = MathF.Atan2(-to.X, -to.Y);
        e.Gauge = 0f;
        switch (type)
        {
            case EnemyArchetype.GullKing:
                e.Move = BossMove.Circling;
                b.AttackA = 4f; b.AttackB = 8f; b.AttackC = 3f;
                break;
            case EnemyArchetype.GrillKing:
                e.Move = BossMove.Walking;
                e.DamageScale = GrillLidScale;
                b.AttackA = 4f;
                break;
            case EnemyArchetype.GnomeKing:
                e.Move = BossMove.Guarded;
                b.AttackA = 6f; b.AttackB = 5f;
                SummonGuard(i, b, GnomeKingGuards);
                break;
            case EnemyArchetype.Kraken:
                e.Move = BossMove.Submerged;
                b.Timer = 2.5f;
                break;
            case EnemyArchetype.MagmaMascot:
                e.Move = BossMove.Hot;
                e.Gauge = 1f;
                e.DamageScale = MascotHotScale;
                b.AttackA = 4f; b.AttackB = 8f;
                break;
            case EnemyArchetype.Customer:
                InitCustomer(ref e, b);
                break;
            default:
                InitMidBoss(ref e, b, p);
                break;
        }
        b.LastScale = Enemies[IndexOfBoss(id)].DamageScale;
        return true;
    }

    private int IndexOfBoss(ushort id) => Enemies.IndexOfId(id);

    /// <summary>Greifhaken an einem Abschlussboss: jeder reagiert anders (statt umzudrehen wie die Krabbe).</summary>
    public bool HookBoss(int index)
    {
        ref var e = ref Enemies[index];
        if (!_brains.TryGetValue(e.Id, out var b)) return false;
        if (IsMidBoss(e.Type)) return HookMidBoss(index, b);
        switch (e.Type)
        {
            case EnemyArchetype.GullKing when e.Move is BossMove.Circling or BossMove.DiveAim or BossMove.Calling:
                Ground(ref e, b, GullKingGroundedSeconds);
                return true;
            case EnemyArchetype.GrillKing when e.Move is BossMove.Walking or BossMove.Lobbing:
                Overheat(ref e, b);
                return true;
            case EnemyArchetype.GnomeKing when b.CrownOff <= 0f:
                b.CrownOff = 5f;
                return true;
            case EnemyArchetype.Kraken when e.Move is BossMove.Grabbing or BossMove.GrabWindUp:
                ReleaseGrab(ref e, b);
                Enemies.DamageFrom(index, 60f, DamageSource.Hook, null);
                return true;
            case EnemyArchetype.MagmaMascot when e.Move != BossMove.Cooled:
                e.Gauge = MathF.Max(0f, e.Gauge - 0.3f);
                return true;
            case EnemyArchetype.Customer when e.Move is BossMove.Chasing or BossMove.Snatching:
                // Schnürsenkel zusammengebunden: Er stolpert und liegt kurz offen da.
                e.Move = BossMove.Tripped;
                e.State = EnemyState.Dazed;
                e.Drive = Vector2.Zero;
                e.DamageScale = CustomerTripScale;
                b.Timer = CustomerTripSeconds;
                CustomerTrips++;
                return true;
        }
        return false;
    }

    /// <summary>Tempo-Faktor durch Abschlussbosse (Dornen, Griff der Krake). Liest nur Flächen und Gegner, gilt also auch beim Gast.</summary>
    public float BossSpeedFactor(Vector2 pos)
    {
        float f = Hazards.Contains(pos, HazardKind.Thorns) ? ThornSpeedFactor : 1f;
        if (Hazards.Contains(pos, HazardKind.Net)) f *= NetSpeedFactor;
        foreach (ref readonly var e in Enemies.Items)
            if (e.Type == EnemyArchetype.Kraken && e.Move == BossMove.Grabbing) { f *= KrakenGrabSpeedFactor; break; }
        return f;
    }

    /// <summary>Haftung durch Möwenmist.</summary>
    public float BossGripFactor(Vector2 pos) => Hazards.Contains(pos, HazardKind.Guano) ? GuanoGripFactor : 1f;

    /// <summary>Der stärkste lebende Boss (für den Lebensbalken): der Kunde vor dem Abschlussboss vor der Krabbe.</summary>
    public int MainBossIndex()
    {
        int best = -1;
        for (int i = 0; i < Enemies.Count; i++)
        {
            ref readonly var e = ref Enemies[i];
            if (!e.Boss) continue;
            if (best < 0 || Rank(e) > Rank(Enemies[best])) best = i;
        }
        return best;

        static int Rank(in Enemy e) => e.Type == EnemyArchetype.Customer ? 2 : IsMidBoss(e.Type) ? 0 : 1;
    }

    /// <summary>Vor der Gegner-Bewegung: Abläufe, Angriffe, Phasen.</summary>
    private void TickBosses(in VehicleSnapshot v, float dt)
    {
        VehicleKick = Vector2.Zero;
        TickBossHazards(v, dt);
        TickStrikes(v, dt);
        if (_brains.Count == 0) return;
        for (int i = 0; i < Enemies.Count; i++)
        {
            ref var e = ref Enemies[i];
            if (!e.Boss || e.CrabBoss || e.Hp <= 0f || !_brains.TryGetValue(e.Id, out var b)) continue;
            float lost = MathF.Max(0f, b.LastHp - e.Hp);
            float raw = lost / MathF.Max(0.05f, b.LastScale);
            if (!e.Enraged && e.Hp < e.MaxHp * BossEnrageFraction)
            {
                e.Enraged = true;
                BossEnrages++;
            }
            b.AttackA -= dt; b.AttackB -= dt; b.AttackC -= dt;
            switch (e.Type)
            {
                case EnemyArchetype.GullKing: TickGullKing(ref e, b, v, dt); break;
                case EnemyArchetype.GrillKing: TickGrillKing(ref e, b, v, dt); break;
                case EnemyArchetype.GnomeKing: TickGnomeKing(i, b, v, dt); break;
                case EnemyArchetype.Kraken: TickKraken(ref e, b, v, dt, lost); break;
                case EnemyArchetype.MagmaMascot: TickMascot(ref e, b, v, dt, raw, lost); break;
                case EnemyArchetype.Customer: TickCustomer(ref e, b, v, dt, lost); break;
                default: TickMidBoss(i, b, v, dt, raw); break;
            }
            ref var after = ref Enemies[i];
            if (after.Drive.LengthSquared() > 0.01f && after.Move != BossMove.Submerged)
                after.Heading = MathF.Atan2(-after.Drive.X, -after.Drive.Y);
            else
            {
                Vector2 to = v.Pos - after.Pos;
                if (to.LengthSquared() > 0.01f) after.Heading = MathF.Atan2(-to.X, -to.Y);
            }
            b.LastHp = after.Hp;
            b.LastScale = after.DamageScale;
        }
    }

    /// <summary>Nach der Gegner-Bewegung: die Leibgarde des Zwergenkönigs bleibt bei ihm.</summary>
    private void TickBossesLate(float dt)
    {
        if (_brains.Count == 0) return;
        for (int i = 0; i < Enemies.Count; i++)
        {
            ref readonly var king = ref Enemies[i];
            if (king.Type != EnemyArchetype.GnomeKing || !_brains.TryGetValue(king.Id, out var b) || b.Guards.Count == 0) continue;
            b.Spin += dt * (king.Enraged ? 1.2f : 0.8f);
            int n = b.Guards.Count;
            for (int k = 0; k < n; k++)
            {
                int g = Enemies.IndexOfId(b.Guards[k]);
                if (g < 0) continue;
                float a = b.Spin + k * MathF.Tau / n;
                var slot = king.Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * GnomeKingGuardRing;
                ref var guard = ref Enemies[g];
                guard.Pos += (slot - guard.Pos) * MathF.Min(1f, dt * 5f);
            }
        }
    }

    // ---------- König der Möwen ----------

    private void TickGullKing(ref Enemy e, BossBrain b, in VehicleSnapshot v, float dt)
    {
        Vector2 to = v.Pos - e.Pos;
        float dist = to.Length();
        bool lured = Hazards.Contains(e.Pos, HazardKind.Spray) || (e.State == EnemyState.Dazed && e.Move != BossMove.Grounded);
        if (lured && e.Move is BossMove.Circling or BossMove.DiveAim or BossMove.Calling) Ground(ref e, b, GullKingGroundedSeconds);
        e.DamageScale = e.Move == BossMove.Grounded ? GullKingGroundedScale : 1f;
        switch (e.Move)
        {
            case BossMove.Circling:
                e.State = EnemyState.Idle;
                e.Drive = Orbit(e, to, dist, e.Speed, GullKingOrbit);
                if (b.AttackA <= 0f && dist < 32f)
                {
                    float aim = e.Enraged ? GullKingAimEnraged : GullKingAim;
                    b.Target = ClampToArena(v.Pos + v.Velocity * aim * 0.6f, 4f);
                    Warn(b.Target, GullKingDiveRadius, aim);
                    e.Move = BossMove.DiveAim;
                    b.Timer = aim;
                }
                else if (b.AttackB <= 0f)
                {
                    e.Move = BossMove.Calling;
                    b.Timer = 1f;
                }
                else if (e.Enraged && b.AttackC <= 0f)
                {
                    b.AttackC = GullKingGuanoEvery;
                    for (int k = 0; k < 5; k++)
                    {
                        var p = k == 0 ? v.Pos + v.Velocity * 1.2f : v.Pos + Rng.InsideCircle(10f);
                        Strike(ClampToArena(p, 3f), 3.5f, 1.3f, BossStrikeKind.Guano);
                    }
                }
                break;
            case BossMove.DiveAim:
                b.Timer -= dt;
                e.Drive = Orbit(e, to, dist, e.Speed * 0.5f, GullKingOrbit);
                // Die letzten 0,45 s stößt er herab, damit er mit dem Ende der Vorwarnung ankommt.
                if (b.Timer <= 0.45f)
                {
                    e.Move = BossMove.Diving;
                    e.State = EnemyState.WindUp;
                }
                break;
            case BossMove.Diving:
            {
                b.Timer -= dt;
                Vector2 d = b.Target - e.Pos;
                float len = d.Length();
                float step = MathF.Max(GullKingDiveSpeed, len / MathF.Max(0.05f, b.Timer));
                e.Drive = len > 0.3f ? d / len * MathF.Min(step, len / dt) : Vector2.Zero;
                if (b.Timer > 0f && len > 0.5f) break;
                bool hit = !v.Airborne && Vector2.Distance(v.Pos, b.Target) <= GullKingDiveRadius + VehicleRadius * 0.5f;
                b.AttackA = e.Enraged ? GullKingDiveEvery * 0.7f : GullKingDiveEvery;
                if (hit)
                {
                    StealIce(ref e, b);
                    BossStrikeHits++;
                    e.Move = BossMove.Circling;
                    e.State = EnemyState.Idle;
                    e.Drive = Vector2.Zero;
                }
                else
                {
                    BossStrikesDodged++;
                    Ground(ref e, b, GullKingGroundedSeconds);
                }
                break;
            }
            case BossMove.Grounded:
                e.Drive = Vector2.Zero;
                e.State = EnemyState.Dazed;
                b.Timer -= dt;
                if (b.Timer <= 0f)
                {
                    e.Move = BossMove.Circling;
                    e.State = EnemyState.Idle;
                    e.AttackTimer = 0f;
                }
                break;
            case BossMove.Calling:
                e.Drive = Vector2.Zero;
                b.Timer -= dt;
                if (b.Timer > 0f) break;
                int n = e.Enraged ? 6 : 4;
                for (int k = 0; k < n; k++)
                {
                    float a = k * MathF.Tau / n;
                    Enemies.Spawn(ClampToArena(e.Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 3f, 2f), EnemyArchetype.Gull);
                }
                b.AttackB = GullKingCallEvery;
                e.Move = BossMove.Circling;
                break;
        }
    }

    private static void Ground(ref Enemy e, BossBrain b, float seconds)
    {
        e.Move = BossMove.Grounded;
        e.State = EnemyState.Dazed;
        e.Drive = Vector2.Zero;
        b.Timer = seconds;
    }

    /// <summary>König der Möwen trifft: klaut einen Teil der Erfahrung bis zur nächsten Stufe (nie eine ganze Stufe).</summary>
    private void StealIce(ref Enemy e, BossBrain b)
    {
        if (_vehicle.Invulnerable || GodMode || InvulnerableTime > 0f) return;
        int want = Math.Max(4, (int)(Resources.XpToNext * GullKingStealFraction));
        int taken = Resources.TakeXp(want);
        b.Stolen += taken;
        XpStolen += taken;
        GullKingSteals++;
        BossHit(e.Def.ContactDamage * 0.5f);
    }

    private static Vector2 Orbit(in Enemy e, Vector2 to, float dist, float speed, float radius)
    {
        if (dist < 0.5f) return Vector2.Zero;
        Vector2 radial = to / dist;
        Vector2 tangent = new Vector2(-radial.Y, radial.X);
        return tangent * speed + radial * Math.Clamp((dist - radius) * 1.2f, -speed, speed);
    }

    // ---------- Grillkönig ----------

    private void TickGrillKing(ref Enemy e, BossBrain b, in VehicleSnapshot v, float dt)
    {
        Vector2 to = v.Pos - e.Pos;
        float dist = to.Length();
        Vector2 dir = dist > 0.5f ? to / dist : Vector2.Zero;
        if (b.AttackC <= 0f && e.Move is BossMove.Walking or BossMove.Lobbing && Hazards.Contains(e.Pos, HazardKind.Stink))
        {
            e.Move = BossMove.Gagging;
            b.Timer = 3f;
            b.AttackC = 10f;
        }
        switch (e.Move)
        {
            case BossMove.Walking:
                e.DamageScale = GrillLidScale;
                float speed = e.Speed * (e.Enraged ? 1.25f : 1f);
                e.Drive = dir * (dist > 12f ? speed : speed * 0.3f);
                if (e.Enraged)
                {
                    b.Trail -= dt;
                    if (b.Trail <= 0f)
                    {
                        b.Trail = 0.5f;
                        Hazards.Spawn(e.Pos - e.Forward * 1.5f, HazardKind.Embers, 2.2f, 7f);
                    }
                }
                if (b.AttackA <= 0f && dist < 34f)
                {
                    e.Move = BossMove.Lobbing;
                    b.Timer = 0.8f;
                }
                break;
            case BossMove.Lobbing:
                e.Drive = Vector2.Zero;
                b.Timer -= dt;
                if (b.Timer > 0f) break;
                int n = e.Enraged ? 5 : 3;
                for (int k = 0; k < n; k++)
                {
                    var p = v.Pos + v.Velocity * 1.4f + (k == 0 ? Vector2.Zero : Rng.InsideCircle(6f));
                    Strike(ClampToArena(p, 3f), 4f, 1.6f, BossStrikeKind.GasBottle);
                }
                b.AttackA = e.Enraged ? GrillLobEvery * 0.75f : GrillLobEvery;
                Overheat(ref e, b);
                break;
            case BossMove.Overheated:
            case BossMove.Gagging:
                e.Drive = Vector2.Zero;
                e.DamageScale = GrillOpenScale;
                b.Timer -= dt;
                if (b.Timer <= 0f) e.Move = BossMove.Walking;
                break;
        }
        e.Gauge = e.Move is BossMove.Overheated or BossMove.Gagging ? 1f : 0f;
    }

    private void Overheat(ref Enemy e, BossBrain b)
    {
        e.Move = BossMove.Overheated;
        e.DamageScale = GrillOpenScale;
        e.Drive = Vector2.Zero;
        b.Timer = GrillOverheatSeconds;
        GrillOverheats++;
    }

    // ---------- Zwergenkönig ----------

    private void TickGnomeKing(int index, BossBrain b, in VehicleSnapshot v, float dt)
    {
        b.Guards.RemoveAll(id => Enemies.IndexOfId(id) < 0);
        if (b.CrownOff > 0f) b.CrownOff -= dt;
        ref var e = ref Enemies[index];
        Vector2 to = v.Pos - e.Pos;
        float dist = to.Length();
        Vector2 dir = dist > 0.5f ? to / dist : Vector2.Zero;
        bool shielded = b.Guards.Count > 0 && e.CorrodeTimer <= 0f && b.CrownOff <= 0f;
        e.DamageScale = shielded ? GnomeKingShieldScale * (e.Enraged ? 0.8f : 1f) : GnomeKingExposedScale;
        e.Gauge = shielded ? Math.Min(1f, b.Guards.Count / (float)GnomeKingGuards) : 0f;
        e.Drive = dist > 10f ? dir * e.Speed : Vector2.Zero;
        switch (e.Move)
        {
            case BossMove.Guarded:
                if (b.Guards.Count == 0)
                {
                    e.Move = BossMove.Exposed;
                    b.Timer = GnomeKingExposedSeconds;
                }
                break;
            case BossMove.Exposed:
                b.Timer -= dt;
                e.Drive *= 0.5f;
                if (b.Timer <= 0f) { e.Move = BossMove.Summoning; b.Timer = 1.5f; }
                break;
            case BossMove.Summoning:
                e.Drive = Vector2.Zero;
                b.Timer -= dt;
                if (b.Timer > 0f) break;
                SummonGuard(index, b, e.Enraged ? GnomeKingGuards : GnomeKingGuards - 2);
                ref var k2 = ref Enemies[index];
                k2.Move = BossMove.Guarded;
                return;
        }
        ref var king = ref Enemies[index];
        if (b.AttackA <= 0f && dist < 40f)
        {
            b.AttackA = king.Enraged ? 8f : 11f;
            for (int k = 0; k < 8; k++)
            {
                float a = k * MathF.Tau / 8f;
                Strike(ClampToArena(v.Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 9f, 2f), 2.6f, 1.8f, BossStrikeKind.Thorns);
            }
        }
        if (king.Enraged && b.AttackB <= 0f && dist < 40f)
        {
            b.AttackB = 7f;
            for (int k = 0; k < 4; k++)
                Strike(ClampToArena(v.Pos + v.Velocity * 0.8f + Rng.InsideCircle(8f), 2f), 2f, 1.4f, BossStrikeKind.GnomeShell);
        }
    }

    private void SummonGuard(int kingIndex, BossBrain b, int count)
    {
        var center = Enemies[kingIndex].Pos;
        for (int k = 0; k < count; k++)
        {
            float a = k * MathF.Tau / count;
            var cap = (IceFlavor)(1 + Rng.NextInt(3));
            if (Enemies.Spawn(ClampToArena(center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * GnomeKingGuardRing, 2f), EnemyArchetype.Bucket, cap))
                b.Guards.Add(Enemies[Enemies.Count - 1].Id);
        }
    }

    // ---------- Hafenkrake ----------

    private void TickKraken(ref Enemy e, BossBrain b, in VehicleSnapshot v, float dt, float lost)
    {
        Vector2 to = v.Pos - e.Pos;
        float dist = to.Length();
        e.DamageScale = 1f;
        switch (e.Move)
        {
            case BossMove.Submerged:
                b.Timer -= dt;
                e.Drive = dist > 0.5f ? to / dist * MathF.Min(e.Speed, dist * 2f) : Vector2.Zero;
                if (b.Timer <= 0f && dist < 30f)
                {
                    b.Target = ClampToArena(v.Pos + v.Velocity * 0.6f, 4f);
                    Strike(b.Target, 4.5f, 1.3f, BossStrikeKind.Surface);
                    e.Move = BossMove.Surfacing;
                    b.Timer = 1.3f;
                }
                break;
            case BossMove.Surfacing:
                b.Timer -= dt;
                Vector2 d = b.Target - e.Pos;
                e.Drive = b.Timer > 0.05f ? d / b.Timer : d / MathF.Max(dt, 1e-3f);
                if (b.Timer > 0f) break;
                e.Pos = b.Target;
                e.Drive = Vector2.Zero;
                e.Move = BossMove.Up;
                b.Timer = e.Enraged ? KrakenUpSeconds + 2f : KrakenUpSeconds;
                b.AttackA = 1.2f;
                b.AttackB = Math.Max(b.AttackB, 2.5f);
                if (e.Enraged) Hazards.Spawn(e.Pos, HazardKind.Ink, 7f, 8f);
                break;
            case BossMove.Up:
                e.Drive = Vector2.Zero;
                b.Timer -= dt;
                if (b.Timer <= 0f)
                {
                    e.Move = BossMove.Submerged;
                    b.Timer = e.Enraged ? KrakenDiveSeconds - 1f : KrakenDiveSeconds;
                    break;
                }
                if (b.AttackB <= 0f && dist < KrakenGrabRange && !v.Airborne)
                {
                    e.Move = BossMove.GrabWindUp;
                    b.GrabTime = 0.8f;
                    break;
                }
                if (b.AttackA <= 0f && dist < 22f)
                {
                    b.AttackA = e.Enraged ? 1.8f : 2.6f;
                    TentacleLine(e.Pos, dist > 0.5f ? to / dist : e.Forward);
                    if (e.Enraged)
                    {
                        float side = (b.Volley++ % 2 == 0 ? 1f : -1f) * 0.6f;
                        Vector2 fwd = dist > 0.5f ? to / dist : e.Forward;
                        Vector2 rot = new(fwd.X * MathF.Cos(side) - fwd.Y * MathF.Sin(side), fwd.X * MathF.Sin(side) + fwd.Y * MathF.Cos(side));
                        TentacleLine(e.Pos, rot);
                    }
                }
                break;
            case BossMove.GrabWindUp:
                e.Drive = Vector2.Zero;
                b.GrabTime -= dt;
                if (b.GrabTime > 0f) break;
                if (dist < KrakenGrabRange + 2f && !v.Airborne)
                {
                    e.Move = BossMove.Grabbing;
                    b.GrabHp = e.Hp;
                    b.GrabTime = 0f;
                    b.Shake = 0f;
                }
                else { e.Move = BossMove.Up; b.AttackB = 3f; }
                break;
            case BossMove.Grabbing:
                e.Drive = Vector2.Zero;
                b.GrabTime += dt;
                b.Shake = v.Drifting ? b.Shake + dt : MathF.Max(0f, b.Shake - dt);
                if (dist > 0.5f) VehiclePush -= to / dist * KrakenPull;
                BossHit(3f * dt);
                bool free = b.Shake >= OctopusShakeSeconds || v.Turbo || v.Airborne || e.Hp <= b.GrabHp - KrakenGrabBreakDamage;
                if (free) { ReleaseGrab(ref e, b); KrakenEscapes++; }
                else if (b.GrabTime >= KrakenGrabMaxSeconds)
                {
                    BossHit(12f);
                    ReleaseGrab(ref e, b);
                }
                break;
        }
        e.Gauge = e.Move is BossMove.Up or BossMove.GrabWindUp or BossMove.Grabbing ? Math.Clamp(b.Timer / KrakenUpSeconds, 0f, 1f) : 0f;
    }

    private void ReleaseGrab(ref Enemy e, BossBrain b)
    {
        e.Move = BossMove.Up;
        b.AttackB = e.Enraged ? 6f : 8f;
        b.Shake = 0f;
    }

    private void TentacleLine(Vector2 from, Vector2 dir)
    {
        for (int k = 0; k < 4; k++)
            Strike(ClampToArena(from + dir * (4.5f + k * 3.4f), 2f), 2.2f, 1.1f, BossStrikeKind.Tentacle);
    }

    // ---------- Magma-Maskottchen ----------

    private void TickMascot(ref Enemy e, BossBrain b, in VehicleSnapshot v, float dt, float raw, float lost)
    {
        Vector2 to = v.Pos - e.Pos;
        float dist = to.Length();
        Vector2 dir = dist > 0.5f ? to / dist : Vector2.Zero;
        if (e.Move != BossMove.Cooled)
        {
            // Jeder Treffer kühlt, die Eiskugel sofort ganz; Lava heizt nach.
            e.Gauge -= raw / MascotCoolDamage;
            e.Gauge += dt * (Biome == BiomeId.Volcano && VolcanoLayout.InLava(e.Pos) ? 0.08f : 0.02f);
            e.Gauge = Math.Clamp(e.Gauge, 0f, 1f);
            if (lost > 0f && e.LastHit == DamageSource.IceBall) e.Gauge = 0f;
            if (e.Gauge <= 0f)
            {
                e.Move = BossMove.Cooled;
                b.Timer = MascotCooledSeconds;
                MascotCooldowns++;
            }
        }
        switch (e.Move)
        {
            case BossMove.Hot:
                e.DamageScale = MascotHotScale;
                e.Drive = dist > 6f ? dir * e.Speed * (e.Enraged ? 1.2f : 1f) : Vector2.Zero;
                if (b.AttackB <= 0f && dist < 18f)
                {
                    e.Move = BossMove.StompWindUp;
                    b.Timer = 1.2f;
                    Strike(e.Pos, MascotStompRadius, 1.2f, BossStrikeKind.Stomp);
                    b.Volley = e.Enraged ? 1 : 0;
                }
                else if (b.AttackA <= 0f && dist < 34f)
                {
                    e.Move = BossMove.Throwing;
                    b.Timer = 0.7f;
                }
                break;
            case BossMove.Throwing:
                e.DamageScale = MascotHotScale;
                e.Drive = Vector2.Zero;
                b.Timer -= dt;
                if (b.Timer > 0f) break;
                int n = e.Enraged ? 5 : 3;
                for (int k = 0; k < n; k++)
                    Strike(ClampToArena(v.Pos + v.Velocity * 1.3f + (k == 0 ? Vector2.Zero : Rng.InsideCircle(7f)), 3f), 3f, 1.5f, BossStrikeKind.Magma);
                b.AttackA = e.Enraged ? 4.5f : 6f;
                e.Move = BossMove.Hot;
                break;
            case BossMove.StompWindUp:
                e.DamageScale = MascotHotScale;
                e.Drive = Vector2.Zero;
                b.Timer -= dt;
                if (b.Timer > 0f) break;
                if (b.Volley > 0)
                {
                    b.Volley--;
                    b.Timer = 1.0f;
                    Strike(e.Pos, MascotStompRadius + 3f, 1.0f, BossStrikeKind.Stomp);
                    break;
                }
                b.AttackB = e.Enraged ? 7f : 10f;
                e.Move = BossMove.Hot;
                break;
            case BossMove.Cooled:
                e.DamageScale = MascotCooledScale;
                e.Drive = dir * e.Speed * 0.4f;
                b.Timer -= dt;
                e.Gauge = 0f;
                if (b.Timer <= 0f)
                {
                    // Flammt wieder auf: kleine Hitzewelle um ihn herum.
                    e.Gauge = 1f;
                    e.Move = BossMove.Hot;
                    BossBlast(e.Pos, 5f, 20f, 8f);
                    Blasts.Add(new BlastEvent(e.Pos, 5f, BlastKind.Explosion));
                    if (Vector2.Distance(v.Pos, e.Pos) < 5f + VehicleRadius) BossHit(8f);
                }
                break;
        }
    }

    // ---------- Vorwarnung, Einschlag, Bodenflächen ----------

    private void Warn(Vector2 pos, float radius, float seconds) => Hazards.Spawn(pos, HazardKind.BossWarning, radius, seconds);

    private void Strike(Vector2 pos, float radius, float seconds, BossStrikeKind kind)
    {
        _strikes.Add(new BossStrike { Pos = pos, Radius = radius, Timer = seconds, Kind = kind });
        Warn(pos, radius, seconds);
    }

    private void TickStrikes(in VehicleSnapshot v, float dt)
    {
        for (int k = _strikes.Count - 1; k >= 0; k--)
        {
            var s = _strikes[k];
            s.Timer -= dt;
            if (s.Timer > 0f) { _strikes[k] = s; continue; }
            _strikes.RemoveAt(k);
            ResolveStrike(s, v);
        }
    }

    private void ResolveStrike(in BossStrike s, in VehicleSnapshot v)
    {
        // Wer springt, kommt über Schockwelle, Tentakel und auftauchende Krake hinweg; von oben Fallendes trifft trotzdem.
        bool jumpable = s.Kind is BossStrikeKind.Stomp or BossStrikeKind.Tentacle or BossStrikeKind.Surface or BossStrikeKind.Thorns
            or BossStrikeKind.Tantrum or BossStrikeKind.Snatch or BossStrikeKind.Blade or BossStrikeKind.Net or BossStrikeKind.Boo;
        float dist = Vector2.Distance(v.Pos, s.Pos);
        bool hit = dist <= s.Radius + VehicleRadius * 0.5f && !(jumpable && v.Airborne);
        Vector2 away = dist > 0.1f ? (v.Pos - s.Pos) / dist : v.Forward;
        switch (s.Kind)
        {
            case BossStrikeKind.Guano:
                Hazards.Spawn(s.Pos, HazardKind.Guano, s.Radius, 10f);
                Blasts.Add(new BlastEvent(s.Pos, s.Radius, BlastKind.Splat));
                if (hit) { BossHit(4f); CreamSplat = CreamSplatSeconds; }
                break;
            case BossStrikeKind.GasBottle:
                BossBlast(s.Pos, s.Radius, 60f, 8f);
                Blasts.Add(new BlastEvent(s.Pos, s.Radius, BlastKind.Explosion));
                if (hit) { BossHit(GrillBottleDamage); VehicleKick += away * 6f; }
                break;
            case BossStrikeKind.Thorns:
                Hazards.Spawn(s.Pos, HazardKind.Thorns, s.Radius, 8f);
                Blasts.Add(new BlastEvent(s.Pos, s.Radius, BlastKind.Thorns));
                if (hit) BossHit(6f);
                break;
            case BossStrikeKind.GnomeShell:
                Enemies.Spawn(s.Pos, EnemyArchetype.Kamikaze);
                Blasts.Add(new BlastEvent(s.Pos, s.Radius, BlastKind.Mortar));
                if (hit) BossHit(8f);
                break;
            case BossStrikeKind.Tentacle:
                BossBlast(s.Pos, s.Radius, 40f, 6f);
                Blasts.Add(new BlastEvent(s.Pos, s.Radius, BlastKind.Press));
                if (hit) { BossHit(15f); VehicleKick += away * 5f; }
                break;
            case BossStrikeKind.Surface:
                BossBlast(s.Pos, s.Radius, 80f, 10f);
                Blasts.Add(new BlastEvent(s.Pos, s.Radius, BlastKind.Explosion));
                if (hit) { BossHit(20f); VehicleKick += away * 10f; }
                break;
            case BossStrikeKind.Magma:
                Hazards.Spawn(s.Pos, HazardKind.Magma, s.Radius, 9f);
                BossBlast(s.Pos, s.Radius, 20f, 4f);
                Blasts.Add(new BlastEvent(s.Pos, s.Radius, BlastKind.Magma));
                if (hit) BossHit(8f);
                break;
            case BossStrikeKind.Stomp:
                BossBlast(s.Pos, s.Radius, 40f, 10f);
                Blasts.Add(new BlastEvent(s.Pos, s.Radius, BlastKind.Speaker));
                if (hit) { BossHit(20f); VehicleKick += away * 12f; }
                break;
            case BossStrikeKind.Snatch:
                Blasts.Add(new BlastEvent(s.Pos, s.Radius, BlastKind.Press));
                if (hit) { BossHit(CustomerSnatchDamage); VehicleKick += away * 8f; CustomerSnatches++; }
                break;
            case BossStrikeKind.Return:
                BossBlast(s.Pos, s.Radius, 30f, 5f);
                Blasts.Add(new BlastEvent(s.Pos, s.Radius, BlastKind.Mortar));
                if (hit) { BossHit(CustomerReturnDamage); CreamSplat = MathF.Max(CreamSplat, 0.8f); }
                break;
            case BossStrikeKind.Tantrum:
                BossBlast(s.Pos, s.Radius, 50f, 12f);
                Blasts.Add(new BlastEvent(s.Pos, s.Radius, BlastKind.Speaker));
                if (hit) { BossHit(20f); VehicleKick += away * 12f; }
                break;
            case BossStrikeKind.Trash:
                Hazards.Spawn(s.Pos, HazardKind.Slick, s.Radius, 8f);
                Blasts.Add(new BlastEvent(s.Pos, s.Radius, BlastKind.Mortar));
                if (hit) BossHit(6f);
                break;
            case BossStrikeKind.Blade:
                BossBlast(s.Pos, s.Radius, 60f, 6f);
                Blasts.Add(new BlastEvent(s.Pos, s.Radius, BlastKind.Press));
                if (hit) { BossHit(MowerBladeDamage / 3f); VehicleKick += away * 4f; }
                break;
            case BossStrikeKind.Stones:
                BossBlast(s.Pos, s.Radius, 20f, 3f);
                Blasts.Add(new BlastEvent(s.Pos, s.Radius, BlastKind.Mortar));
                if (hit) BossHit(6f);
                break;
            case BossStrikeKind.Net:
                Blasts.Add(new BlastEvent(s.Pos, s.Radius, BlastKind.Net));
                if (hit && !_netHit)
                {
                    _netHit = true;
                    Hazards.Spawn(v.Pos, HazardKind.Net, 4.5f, 3.5f);
                    BossHit(8f);
                }
                break;
            case BossStrikeKind.Fish:
                Hazards.Spawn(s.Pos, HazardKind.FishBait, s.Radius, 6f);
                Blasts.Add(new BlastEvent(s.Pos, s.Radius, BlastKind.Splat));
                if (hit) BossHit(8f);
                break;
            case BossStrikeKind.Boo:
                Blasts.Add(new BlastEvent(s.Pos, s.Radius, BlastKind.Boo));
                if (hit) { BossHit(3f); CreamSplat = MathF.Max(CreamSplat, 1.4f); } // Schreck: Scheibe beschlagen
                break;
        }
        if (hit) BossStrikeHits++;
        else if (dist <= s.Radius + VehicleRadius * 2f + 6f) BossStrikesDodged++;
    }

    /// <summary>Schaden an Gegnern im Umkreis, aber nicht an Bossen (der Boss trifft sich nicht selbst).</summary>
    private void BossBlast(Vector2 center, float radius, float damage, float knock)
    {
        Enemies.QueryRadius(center, radius, _bossQuery);
        foreach (int i in _bossQuery)
        {
            ref var e = ref Enemies[i];
            if (e.Boss) continue;
            Enemies.DamageFrom(i, damage, DamageSource.Explosion, center);
            Vector2 d = e.Pos - center;
            float len = d.Length();
            if (!e.Immune(EnemyImmunity.Knockback)) e.Knock += (len > 1e-3f ? d / len : Vector2.UnitX) * knock;
        }
    }

    private void BossHit(float amount)
    {
        if (_vehicle.Invulnerable || GodMode || InvulnerableTime > 0f || amount <= 0f) return;
        TakeHit(amount * Stats[StatId.CollisionDamageTaken], Run.HarmSource.Boss);
    }

    /// <summary>Glut, Dornen, Magma und Tinte wirken auf den Wagen (Host).</summary>
    private void TickBossHazards(in VehicleSnapshot v, float dt)
    {
        if (v.Airborne) return;
        if (Hazards.Contains(v.Pos, HazardKind.Embers)) BossHit(EmbersVehicleDps * dt);
        if (Hazards.Contains(v.Pos, HazardKind.Thorns)) BossHit(ThornVehicleDps * dt);
        if (Hazards.Contains(v.Pos, HazardKind.Magma))
        {
            BossHit(MagmaVehicleDps * dt);
            FireRamTimer = Math.Max(FireRamTimer, LavaIgniteSeconds);
        }
        if (Hazards.Contains(v.Pos, HazardKind.Ink)) CreamSplat = Math.Max(CreamSplat, 0.5f);
    }

    /// <summary>Abschlussboss besiegt: Ablauf weg, Leibgarde bleibt als normale Zwerge, Geklautes kommt zurück.</summary>
    private void OnFinalBossDied(in EnemyDeath d)
    {
        // Der Ablauf hängt an der Id; der Tote ist schon aus dem Feld, also über die Brains suchen, die keinen Gegner mehr haben.
        var gone = new List<ushort>();
        foreach (var (id, b) in _brains)
        {
            if (Enemies.IndexOfId(id) >= 0) continue;
            gone.Add(id);
            int gold = (b.Stolen + DropField.XpValue(DropKind.XpGold) - 1) / DropField.XpValue(DropKind.XpGold);
            for (int k = 0; k < gold; k++)
            {
                float a = k * MathF.Tau / Math.Max(1, gold) + 0.3f;
                Drops.Spawn(d.Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 5f, DropKind.XpGold);
            }
        }
        foreach (var id in gone) _brains.Remove(id);
        if (_brains.Count == 0) _strikes.Clear();
        if (d.Type == EnemyArchetype.Mower) Hazards.RemoveKind(HazardKind.Dock);
        if (d.Type == EnemyArchetype.Customer) CustomerSatisfied?.Invoke();
    }
}
