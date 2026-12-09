using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Quallen-Pfütze und Klammer-Krake (07.12.2026): beide greifen das Fahren an, nicht nur die HP.</summary>
public class SeaCreatureTests
{
    private const float Dt = 1f / 60f;

    private static VehicleSnapshot At(Vector2 pos, Vector2 vel = default, bool drifting = false, bool airborne = false, bool turbo = false) =>
        new(pos, 0f, vel, 2.2f, drifting, false, airborne, 0f, turbo);

    private static CombatWorld Empty() => new() { SpawningEnabled = false };

    private static readonly Vector2 Away = new(50f, 50f);

    // ------------------------------------------------------------------ Quallen-Pfütze

    [Fact]
    public void Qualle_legt_sich_vor_den_Wagen_in_die_Spur()
    {
        var w = Empty();
        w.Enemies.Spawn(new Vector2(-8f, -10f), EnemyArchetype.Jelly);
        // Wagen steht bei (0, 0) und fährt nach -Z (Heading 0) mit 10 m/s: die Qualle zielt 13 m voraus.
        var vel = new Vector2(0f, -10f);
        for (int i = 0; i < 60 * 6; i++) w.Tick(At(Vector2.Zero, vel), Away, false, Dt);
        Assert.True(Vector2.Distance(w.Enemies[0].Pos, new Vector2(0f, -13f)) < 1f, $"Qualle bei {w.Enemies[0].Pos}");
    }

    [Fact]
    public void Qualle_ist_nicht_rammbar_ueberfahren_laesst_sie_platzen_und_der_Wagen_rutscht()
    {
        var w = Empty();
        w.Enemies.Spawn(new Vector2(0f, -1f), EnemyArchetype.Jelly);
        float hp = w.Resources.Hp;
        w.Tick(At(Vector2.Zero, new Vector2(0f, -16f)), Away, false, Dt);
        Assert.Equal(0, w.TotalRamHits);
        Assert.Equal(0, w.Enemies.Count);
        Assert.Equal(1, w.JellyBursts);
        Assert.Equal(hp - EnemyArchetypes.Get(EnemyArchetype.Jelly).ContactDamage, w.Resources.Hp, 2);
        Assert.Equal(CombatWorld.JellyGripFactor, w.VehicleGripFactor(new Vector2(40f, 40f)));
        // Eine Glibberlache bleibt liegen.
        Assert.Contains(w.Hazards.Items.ToArray(), h => h.Kind == HazardKind.Jelly);
        // Nach dem Rutschen greifen die Reifen wieder (abseits der Lache).
        for (int i = 0; i < (int)(CombatWorld.JellySlipSeconds * 60) + 5; i++) w.Tick(At(new Vector2(40f, 40f)), Away, false, Dt);
        Assert.Equal(1f, w.VehicleGripFactor(new Vector2(40f, 40f)));
    }

    [Fact]
    public void Qualle_im_Sprung_ueberflogen_bleibt_liegen()
    {
        var w = Empty();
        w.Enemies.Spawn(new Vector2(0f, -1f), EnemyArchetype.Jelly);
        w.Tick(At(Vector2.Zero, new Vector2(0f, -16f), airborne: true), Away, false, Dt);
        Assert.Equal(1, w.Enemies.Count);
        Assert.Equal(0f, w.SlipTimer);
    }

    [Fact]
    public void Abgeschossene_Qualle_hinterlaesst_eine_Lache_die_Zwerge_bremst()
    {
        var w = Empty();
        w.Enemies.Spawn(new Vector2(0f, -20f), EnemyArchetype.Jelly);
        w.Enemies.Damage(0, 100f, DamageSource.SoftServe);
        w.FlushDeaths();
        Assert.Equal(0, w.JellyBursts);
        Assert.Contains(w.Hazards.Items.ToArray(), h => h.Kind == HazardKind.Jelly);
        // Ein Zwerg in der Lache wird langsam.
        w.Enemies.Spawn(new Vector2(0f, -20f), EnemyArchetype.Gnome);
        w.Tick(At(new Vector2(0f, 20f)), Away, false, Dt);
        Assert.True(w.Enemies[0].SlowTimer > 0f);
        // Der Wagen in der Lache rutscht ebenfalls.
        w.Tick(At(new Vector2(0f, -20f)), Away, false, Dt);
        Assert.True(w.SlipTimer > 0f);
    }

    [Fact]
    public void Wenig_Haftung_laesst_den_Wagen_quer_weiterrutschen()
    {
        float Lateral(float grip)
        {
            var m = new ArcadeDriveModel(DriveTuning.IceCreamTruck) { Velocity = new Vector2(0f, -15f), ExternalGripMultiplier = grip };
            var c = new DriverControls(Steer: 1f, Throttle: 1f, Brake: 0f, Drift: false, Horn: false);
            for (int i = 0; i < 30; i++) m.Step(c, Dt);
            return System.MathF.Abs(m.LateralSpeed);
        }
        Assert.True(Lateral(CombatWorld.JellyGripFactor) > Lateral(1f) * 3f);
    }

    // ------------------------------------------------------------------ Klammer-Krake

    [Fact]
    public void Krake_klammert_sich_an_bremst_und_saugt()
    {
        var w = Empty();
        w.Enemies.Spawn(new Vector2(1.5f, 0f), EnemyArchetype.Octopus);
        w.Enemies[0].AttackTimer = 0f;
        float hp = w.Resources.Hp;
        w.Tick(At(Vector2.Zero), Away, false, Dt);
        Assert.True(w.Enemies[0].Clinging);
        Assert.Equal(1, w.ClingCount);
        Assert.Equal(1f - CombatWorld.OctopusSlowPerCling, w.ClingSpeedFactor, 3);
        // Sie fährt mit: Wagen woanders, Krake bleibt an derselben Seite.
        for (int i = 0; i < 90; i++) w.Tick(At(new Vector2(20f, 0f)), Away, false, Dt);
        Assert.True(w.Enemies[0].Clinging);
        Assert.Equal(CombatWorld.ClingDistance, Vector2.Distance(w.Enemies[0].Pos, new Vector2(20f, 0f)), 2);
        Assert.True(w.Enemies[0].Pos.X > 20f); // rechts geblieben
        Assert.True(w.Resources.Hp < hp);
        // Rammen geht nicht durch sie hindurch.
        Assert.Equal(0, w.TotalRamHits);
    }

    [Fact]
    public void Krake_springt_aus_kurzer_Entfernung_auf_den_fahrenden_Wagen()
    {
        var w = Empty();
        w.Enemies.Spawn(new Vector2(0f, 6f), EnemyArchetype.Octopus);
        w.Enemies[0].AttackTimer = 0f;
        // Wagen fährt mit 8 m/s davon: zu Fuß (7 m/s) holt sie ihn nicht ein, mit dem Satz (nach 0,35 s Ducken) schon.
        var vel = new Vector2(0f, -8f);
        var pos = Vector2.Zero;
        bool lunged = false;
        for (int i = 0; i < 80 && w.ClingCount == 0; i++)
        {
            pos += vel * Dt;
            w.Tick(At(pos, vel), Away, false, Dt);
            lunged |= w.Enemies[0].State == EnemyState.WindUp;
        }
        Assert.True(lunged);
        Assert.Equal(1, w.ClingCount);
    }

    [Fact]
    public void Verfehlter_Satz_kostet_die_Krake_eine_Pause()
    {
        var w = Empty();
        w.Enemies.Spawn(new Vector2(0f, 5.5f), EnemyArchetype.Octopus);
        w.Enemies[0].AttackTimer = 0f;
        // Wagen mit 40 m/s (Turbo plus Rampe) ist schneller als der Satz.
        var vel = new Vector2(0f, -40f);
        var pos = Vector2.Zero;
        bool lunged = false;
        for (int i = 0; i < (int)((EnemyField.OctopusWarnSeconds + EnemyField.OctopusLungeSeconds) * 60) + 3; i++)
        {
            pos += vel * Dt;
            w.Tick(At(pos, vel), Away, false, Dt);
            lunged |= w.Enemies[0].State == EnemyState.WindUp;
        }
        Assert.True(lunged);
        Assert.Equal(0, w.ClingCount);
        Assert.Equal(EnemyState.Idle, w.Enemies[0].State);
        Assert.True(w.Enemies[0].AttackTimer > 1f);
    }

    [Fact]
    public void Drei_Kraken_bremsen_hoechstens_auf_die_Haelfte_und_eine_vierte_findet_keinen_Platz()
    {
        var w = Empty();
        for (int k = 0; k < 4; k++)
        {
            float a = k * System.MathF.PI / 2f;
            w.Enemies.Spawn(new Vector2(System.MathF.Cos(a), System.MathF.Sin(a)) * 1.8f, EnemyArchetype.Octopus);
            w.Enemies[k].AttackTimer = 0f;
        }
        w.Tick(At(Vector2.Zero), Away, false, Dt);
        Assert.Equal(CombatWorld.MaxClinging, w.ClingCount);
        Assert.Equal(CombatWorld.OctopusMinSpeedFactor, w.ClingSpeedFactor, 3);
    }

    [Fact]
    public void Drift_schuettelt_Kraken_ab()
    {
        var w = Empty();
        w.Enemies.Spawn(new Vector2(-1.5f, 0f), EnemyArchetype.Octopus);
        w.Enemies[0].AttackTimer = 0f;
        w.Tick(At(Vector2.Zero), Away, false, Dt);
        Assert.Equal(1, w.ClingCount);
        // Kurz driften reicht nicht ...
        var vel = new Vector2(0f, -12f);
        var pos = Vector2.Zero;
        for (int i = 0; i < (int)(CombatWorld.OctopusShakeSeconds * 60) - 10; i++) { pos += vel * Dt; w.Tick(At(pos, vel, drifting: true), Away, false, Dt); }
        Assert.Equal(1, w.ClingCount);
        // ... durchgezogen fliegt sie ab, benommen und angeschlagen.
        for (int i = 0; i < 20; i++) { pos += vel * Dt; w.Tick(At(pos, vel, drifting: true), Away, false, Dt); }
        Assert.Equal(0, w.ClingCount);
        Assert.Equal(1, w.OctopusShakes);
        Assert.Equal(EnemyState.Dazed, w.Enemies[0].State);
        Assert.True(w.Enemies[0].Hp < EnemyArchetypes.Get(EnemyArchetype.Octopus).Hp);
        Assert.True(Vector2.Distance(w.Enemies[0].Pos, pos) > CombatWorld.VehicleRadius);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void Dachsprung_und_Turbo_werfen_Kraken_sofort_ab(bool airborne, bool turbo)
    {
        var w = Empty();
        w.Enemies.Spawn(new Vector2(1.5f, 0f), EnemyArchetype.Octopus);
        w.Enemies[0].AttackTimer = 0f;
        w.Tick(At(Vector2.Zero), Away, false, Dt);
        Assert.Equal(1, w.ClingCount);
        w.Tick(At(Vector2.Zero, new Vector2(0f, -10f), airborne: airborne, turbo: turbo), Away, false, Dt);
        Assert.Equal(0, w.ClingCount);
    }

    [Fact]
    public void Abgeschuettelte_Krake_packt_erst_nach_einer_Pause_wieder_zu()
    {
        var w = Empty();
        w.Enemies.Spawn(new Vector2(1.5f, 0f), EnemyArchetype.Octopus);
        w.Enemies[0].AttackTimer = 0f;
        w.Tick(At(Vector2.Zero), Away, false, Dt);
        w.Tick(At(Vector2.Zero, airborne: true), Away, false, Dt);
        Assert.Equal(EnemyState.Dazed, w.Enemies[0].State);
        // Wagen bleibt stehen: benommen, dann Pause, dann klebt sie wieder.
        int ticks = 0;
        while (w.ClingCount == 0 && ticks < 60 * 10) { w.Tick(At(Vector2.Zero), Away, false, Dt); ticks++; }
        Assert.Equal(1, w.ClingCount);
        Assert.True(ticks / 60f >= EnemyField.OctopusDazedSeconds + EnemyField.OctopusRegripSeconds - 0.2f, $"nach {ticks / 60f:0.0} s");
    }

    [Fact]
    public void Krake_am_Wagen_ist_fuer_Schuss_und_Haken_erreichbar()
    {
        var w = Empty();
        w.Enemies.Spawn(new Vector2(0f, -1.5f), EnemyArchetype.Octopus);
        w.Enemies[0].AttackTimer = 0f;
        w.Tick(At(Vector2.Zero), Away, false, Dt);
        Assert.True(w.Enemies[0].Clinging);
        // Der Haken zielt mit NearestEnemy: die Krake am Wagen ist ein gültiges Ziel und lässt sich abnehmen.
        int i = w.NearestEnemy(w.Enemies[0].Pos, 1f);
        Assert.Equal(0, i);
        w.Enemies.Take(i);
        Assert.Equal(0, w.ClingCount);
        Assert.Equal(1f, w.ClingSpeedFactor);
    }

    // ------------------------------------------------------------------ Spawn, Netz

    [Fact]
    public void Strand_hat_mehr_Quallen_Camping_mehr_Kraken()
    {
        int Count(BiomeId biome, EnemyArchetype t)
        {
            int n = 0;
            for (int s = 1; s <= 4000; s++) if (CombatWorld.PlannedType(s, 600f, biome, out _) == t) n++;
            return n;
        }
        Assert.True(Count(BiomeId.Beach, EnemyArchetype.Jelly) > Count(BiomeId.Camping, EnemyArchetype.Jelly));
        Assert.True(Count(BiomeId.Camping, EnemyArchetype.Octopus) > Count(BiomeId.Beach, EnemyArchetype.Octopus));
        // Freigabe: am Strand kommt die Qualle ab 2:00, die Krake ab 4:00.
        Assert.NotEqual(EnemyArchetype.Jelly, CombatWorld.PlannedType(23, 100f, BiomeId.Beach, out _));
        Assert.Equal(EnemyArchetype.Jelly, CombatWorld.PlannedType(23, 130f, BiomeId.Beach, out int group));
        Assert.Equal(2, group);
        Assert.NotEqual(EnemyArchetype.Octopus, CombatWorld.PlannedType(39, 230f, BiomeId.Beach, out _));
        Assert.Equal(EnemyArchetype.Octopus, CombatWorld.PlannedType(39, 250f, BiomeId.Beach, out _));
    }

    [Fact]
    public void Kein_Typ_im_Spawnplan_verdeckt_einen_anderen()
    {
        // Gleiches „jeder n-te“ hieße: der später geprüfte Typ kommt nie (passierte beim Einbau der Krake mit dem Maulwurf).
        foreach (var plan in new[] { CombatWorld.SpawnPlan, CombatWorld.CampingSpawnPlan })
            Assert.Equal(plan.Length, plan.Select(p => p.Every).Distinct().Count());
    }

    [Fact]
    public void Snapshot_traegt_Krake_am_Wagen_und_Rutschen()
    {
        var host = Empty();
        host.Enemies.Spawn(new Vector2(1.5f, 0f), EnemyArchetype.Octopus);
        host.Enemies[0].AttackTimer = 0f;
        host.Enemies.Spawn(new Vector2(0f, -1f), EnemyArchetype.Jelly);
        host.Tick(At(Vector2.Zero, new Vector2(0f, -16f)), Away, false, Dt);
        Assert.Equal(1, host.ClingCount);
        Assert.True(host.SlipTimer > 0f);

        var w = new ByteWriter();
        SessionParts Parts(CombatWorld c) => new()
        {
            Seats = new ZweiAmSteuer.Core.Input.SeatAssignment(1, 2),
            Combat = c,
            Director = new ZweiAmSteuer.Core.Run.RunDirector(),
            Draft = new ZweiAmSteuer.Core.Cards.CardDraft(),
            Special = new ZweiAmSteuer.Core.Cards.SpecialSlot(),
            Pool = CardTests.TestPool(),
        };
        SessionSnapshot.Write(w, 10, 5, 0, new VehicleNetState(), Parts(host));
        var guest = Parts(new CombatWorld());
        SessionSnapshot.Read(w.Written, out _, guest, new CombatReplica());
        var g = guest.Combat;
        Assert.Equal(1, g.ClingCount);
        Assert.Equal(host.ClingSpeedFactor, g.ClingSpeedFactor);
        Assert.True(g.SlipTimer > 0f);
        Assert.Contains(g.Hazards.Items.ToArray(), h => h.Kind == HazardKind.Jelly);
        Assert.Equal(CombatWorld.JellyGripFactor, g.VehicleGripFactor(Vector2.Zero));
    }

    [Fact]
    public void Krake_duckt_sich_vor_dem_Satz_und_bleibt_dabei_stehen()
    {
        var w = Empty();
        w.Enemies.Spawn(new Vector2(0f, 5f), EnemyArchetype.Octopus);
        w.Enemies[0].AttackTimer = 0f;
        var start = w.Enemies[0].Pos;
        int warnTicks = 0;
        for (int i = 0; i < 40; i++)
        {
            w.Tick(At(Vector2.Zero, Vector2.Zero), Away, false, Dt);
            ref var e = ref w.Enemies[0];
            if (e.State == EnemyState.WindUp && e.AttackTimer > EnemyField.OctopusLungeSeconds)
            {
                warnTicks++;
                Assert.True(Vector2.Distance(start, e.Pos) < 0.6f); // steht (nur Schieben durch Nachbarn wäre erlaubt)
            }
            else if (e.State != EnemyState.WindUp) start = e.Pos;
        }
        Assert.True(warnTicks >= 18, $"Vorwarnung nur {warnTicks} Ticks");
    }
}
