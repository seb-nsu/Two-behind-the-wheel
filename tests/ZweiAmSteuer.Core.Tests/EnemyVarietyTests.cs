using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Net;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Paket C-08: sechs neue Gegnertypen, jeder mit einer klaren Antwort für Fahrer oder Schütze.</summary>
public class EnemyVarietyTests
{
    private const float Dt = 1f / 60f;

    private static VehicleSnapshot At(Vector2 pos, Vector2 vel = default, bool airborne = false) =>
        new(pos, 0f, vel, 2.2f, false, false, airborne, 0f);

    private static SessionParts Session(CombatWorld combat) => new()
    {
        Seats = new ZweiAmSteuer.Core.Input.SeatAssignment(1, 2),
        Combat = combat,
        Director = new ZweiAmSteuer.Core.Run.RunDirector(),
        Draft = new ZweiAmSteuer.Core.Cards.CardDraft(),
        Special = new ZweiAmSteuer.Core.Cards.SpecialSlot(),
        Pool = CardTests.TestPool(),
    };

    private static CombatWorld Empty() => new() { SpawningEnabled = false };

    private static int Find(CombatWorld w, EnemyArchetype t)
    {
        for (int i = 0; i < w.Enemies.Count; i++) if (w.Enemies[i].Type == t) return i;
        return -1;
    }

    [Fact]
    public void Moewe_ist_nicht_rammbar()
    {
        var w = Empty();
        w.Enemies.Spawn(new Vector2(0f, -2.5f), EnemyArchetype.Gull);
        w.Tick(At(Vector2.Zero, new Vector2(0f, -16f)), Vector2.Zero, false, Dt);
        Assert.Equal(0, w.TotalRamHits);
        Assert.Equal(EnemyArchetypes.Get(EnemyArchetype.Gull).Hp, w.Enemies[0].Hp);
    }

    [Fact]
    public void Moewe_kreist_und_stoesst_herab()
    {
        var w = Empty();
        w.Enemies.Spawn(new Vector2(0f, -10f), EnemyArchetype.Gull);
        float hp = w.Resources.Hp;
        bool dived = false;
        for (int i = 0; i < 600 && w.Resources.Hp >= hp; i++)
        {
            w.Tick(At(Vector2.Zero), Vector2.Zero, false, Dt);
            dived |= w.Enemies[0].State == EnemyState.WindUp;
        }
        Assert.True(dived);
        Assert.True(w.Resources.Hp < hp);
        Assert.Equal(EnemyState.Idle, w.Enemies[0].State); // steigt nach dem Treffer wieder auf
    }

    [Fact]
    public void Moewe_faellt_dem_Softeis_zum_Opfer()
    {
        var w = Empty();
        w.Enemies.Spawn(new Vector2(0f, -6f), EnemyArchetype.Gull);
        for (int i = 0; i < 300 && w.Enemies.Count > 0; i++)
            w.Tick(At(Vector2.Zero), w.Enemies.Count > 0 ? w.Enemies[0].Pos : Vector2.Zero, true, Dt);
        Assert.Equal(0, w.Enemies.Count);
    }

    [Fact]
    public void Strandkrabbe_vorn_gepanzert_seitlich_verwundbar()
    {
        var w = Empty();
        w.Enemies.Spawn(Vector2.Zero, EnemyArchetype.Crab);
        var e = w.Enemies[0];
        float hp = e.Hp;
        w.Enemies.DamageFrom(0, 20f, DamageSource.Ram, e.Pos + e.Forward * 3f);
        Assert.Equal(hp - 20f * EnemyField.BossArmorFactor, w.Enemies[0].Hp, 2);
        var side = new Vector2(e.Forward.Y, -e.Forward.X);
        w.Enemies.DamageFrom(0, 20f, DamageSource.Ram, e.Pos + side * 3f);
        Assert.Equal(hp - 20f * EnemyField.BossArmorFactor - 20f, w.Enemies[0].Hp, 2);
    }

    [Fact]
    public void Strandkrabbe_laesst_sich_mit_dem_Haken_umdrehen()
    {
        var w = Empty();
        w.Enemies.Spawn(Vector2.Zero, EnemyArchetype.Crab);
        Assert.True(w.FlipBoss(0));
        var e = w.Enemies[0];
        w.Enemies.DamageFrom(0, 20f, DamageSource.SoftServe, e.Pos + e.Forward * 3f);
        Assert.Equal(EnemyArchetypes.Get(EnemyArchetype.Crab).Hp - 20f, w.Enemies[0].Hp, 2);
    }

    [Fact]
    public void Spucker_haelt_Abstand_und_blendet_mit_Creme()
    {
        var w = Empty();
        w.Enemies.Spawn(new Vector2(0f, -30f), EnemyArchetype.Spitter);
        float hp = w.Resources.Hp;
        for (int i = 0; i < 900 && w.CreamHits == 0; i++) w.Tick(At(Vector2.Zero), Vector2.Zero, false, Dt);
        float dist = w.Enemies[0].Pos.Length();
        Assert.InRange(dist, EnemyField.SpitterMinRange - 1f, EnemyField.SpitterMaxRange + 1f);
        Assert.True(w.CreamHits > 0);
        Assert.True(w.CreamSplat > 0f);
        Assert.True(w.Resources.Hp < hp);
        for (int i = 0; i < (int)(CombatWorld.CreamSplatSeconds * 60) + 2; i++) w.Tick(At(Vector2.Zero), Vector2.Zero, false, Dt);
        Assert.True(w.CreamSplat < CombatWorld.CreamSplatSeconds);
    }

    [Fact]
    public void Creme_trifft_keine_Gegner_und_fliegt_im_Sprung_vorbei()
    {
        var w = Empty();
        w.Enemies.Spawn(new Vector2(0f, -3f));
        w.Projectiles.Fire(new Projectile { Pos = new Vector2(0f, -5f), Vel = new Vector2(0f, 13f), Life = 2f, Radius = 0.45f, Kind = ProjectileKind.Cream });
        for (int i = 0; i < 40; i++) w.Tick(At(Vector2.Zero, airborne: true), Vector2.Zero, false, Dt);
        Assert.Equal(EnemyArchetypes.Get(EnemyArchetype.Gnome).Hp, w.Enemies[0].Hp);
        Assert.Equal(0, w.CreamHits);
    }

    [Fact]
    public void Boeller_Zwerg_explodiert_bei_Beruehrung()
    {
        var w = Empty();
        w.Enemies.Spawn(new Vector2(0f, -2.3f), EnemyArchetype.Kamikaze);
        w.Enemies.Spawn(new Vector2(1.5f, -3.5f)); // Zwerg daneben bekommt die Explosion ab
        float hp = w.Resources.Hp;
        w.Tick(At(Vector2.Zero), new Vector2(50f, 50f), false, Dt);
        Assert.Equal(-1, Find(w, EnemyArchetype.Kamikaze));
        Assert.Equal(1, w.KamikazeBlasts);
        Assert.Equal(hp - CombatWorld.KamikazeVehicleDamage, w.Resources.Hp, 2);
        w.Tick(At(Vector2.Zero), new Vector2(50f, 50f), false, Dt);
        Assert.Equal(-1, Find(w, EnemyArchetype.Gnome));
    }

    [Fact]
    public void Boeller_Zwerg_aus_der_Ferne_abgeschossen_schadet_nur_dem_Mob()
    {
        var w = Empty();
        w.Tick(At(Vector2.Zero), Vector2.Zero, false, Dt);
        w.Enemies.Spawn(new Vector2(0f, -20f), EnemyArchetype.Kamikaze);
        w.Enemies.Spawn(new Vector2(1f, -20f));
        float hp = w.Resources.Hp;
        w.Enemies.Damage(0, 100f, DamageSource.SoftServe);
        w.FlushDeaths();
        Assert.Equal(hp, w.Resources.Hp);
        Assert.True(w.Enemies[0].Hp <= 0f); // der Zwerg daneben ist mit weg
    }

    [Fact]
    public void Eimer_schluckt_Schaden_Rammen_schlaegt_ihn_ab()
    {
        var w = Empty();
        w.Enemies.Spawn(new Vector2(0f, -20f), EnemyArchetype.Bucket);
        w.Enemies.Damage(0, 30f, DamageSource.SoftServe);
        Assert.Equal(EnemyArchetypes.Get(EnemyArchetype.Bucket).Hp, w.Enemies[0].Hp);
        Assert.Equal(15f, w.Enemies[0].Armor, 2);
        w.Enemies.Damage(0, 20f, DamageSource.SoftServe); // 15 Eimer, 5 durch
        Assert.Equal(15f, w.Enemies[0].Hp, 2);
        Assert.Equal(1, w.Enemies.ArmorPopped);

        var r = Empty();
        r.Enemies.Spawn(new Vector2(0f, -2.5f), EnemyArchetype.Bucket);
        r.Tick(At(Vector2.Zero, new Vector2(0f, -16f)), Vector2.Zero, false, Dt);
        Assert.True(r.Enemies.Count == 0 || r.Enemies[0].Armor <= 0f);
        Assert.Equal(1, r.Enemies.ArmorPopped);
    }

    [Fact]
    public void Rettungsschwimmer_holt_Anlauf_sprintet_und_ist_dann_benommen()
    {
        var w = Empty();
        w.Enemies.Spawn(new Vector2(0f, -12f), EnemyArchetype.Lifeguard);
        float hp = w.Resources.Hp;
        bool windUp = false, charged = false;
        for (int i = 0; i < 600 && w.Resources.Hp >= hp; i++)
        {
            w.Tick(At(Vector2.Zero), new Vector2(50f, 50f), false, Dt);
            windUp |= w.Enemies[0].State == EnemyState.WindUp;
            charged |= w.Enemies[0].State == EnemyState.Attack;
        }
        Assert.True(windUp && charged);
        Assert.Equal(hp - CombatWorld.LifeguardChargeDamage, w.Resources.Hp, 2);
        Assert.Equal(EnemyState.Dazed, w.Enemies[0].State);
    }

    [Fact]
    public void Rettungsschwimmer_verfehlt_wer_ausweicht()
    {
        var w = Empty();
        w.Enemies.Spawn(new Vector2(0f, -12f), EnemyArchetype.Lifeguard);
        var pos = Vector2.Zero;
        for (int i = 0; i < 300 && w.Enemies[0].State != EnemyState.Attack; i++) w.Tick(At(pos), new Vector2(50f, 50f), false, Dt);
        Assert.Equal(EnemyState.Attack, w.Enemies[0].State);
        float hp = w.Resources.Hp;
        // Fahrer zieht zur Seite: der Sprint geht geradeaus ins Leere.
        for (int i = 0; i < 90; i++)
        {
            pos += new Vector2(16f * Dt, 0f);
            w.Tick(At(pos, new Vector2(16f, 0f)), new Vector2(50f, 50f), false, Dt);
        }
        Assert.Equal(hp, w.Resources.Hp);
        Assert.Equal(EnemyState.Dazed, w.Enemies[0].State);
    }

    [Fact]
    public void Spawnplan_schaltet_Typen_nach_und_nach_frei()
    {
        var early = Enumerable.Range(1, 2000).Select(n => CombatWorld.PlannedType(n, 30f, out _)).Distinct().ToHashSet();
        Assert.Equal(new[] { EnemyArchetype.Gnome, EnemyArchetype.Elite }.ToHashSet(), early);
        var late = Enumerable.Range(1, 2000).Select(n => CombatWorld.PlannedType(n, 600f, out _)).ToList();
        foreach (var p in CombatWorld.SpawnPlan) Assert.Contains(p.Type, late);
        // Der Mob bleibt die Masse: mindestens die Hälfte sind normale Zwerge.
        Assert.True(late.Count(t => t == EnemyArchetype.Gnome) > late.Count / 2);
        Assert.Equal(EnemyArchetype.Gull, CombatWorld.PlannedType(31, 600f, out int group));
        Assert.Equal(3, group);
    }

    [Fact]
    public void Runde_mit_allen_Typen_laeuft_und_bleibt_deterministisch()
    {
        static (int, int, float, int) Run()
        {
            var w = new CombatWorld(77) { GodMode = true };
            var pos = Vector2.Zero;
            var seen = new System.Collections.Generic.HashSet<EnemyArchetype>();
            for (int i = 0; i < 60 * 330; i++)
            {
                if (i % 30 == 0) foreach (var e in w.Enemies.Items) seen.Add(e.Type);
                float a = i * 0.004f;
                var vel = new Vector2(System.MathF.Cos(a), System.MathF.Sin(a)) * 10f;
                pos += vel * Dt;
                // Mob ausdünnen wie im Spiel, damit Platz für neue Spawns bleibt.
                if (i % 120 == 0) for (int k = 0; k < w.Enemies.Count; k += 3) w.Enemies.Damage(k, 500f);
                w.FlushDeaths();
                w.Tick(new VehicleSnapshot(pos, System.MathF.Atan2(-vel.X, -vel.Y), vel, 2.2f, false, false, false, 0.5f), pos + vel, true, Dt);
            }
            foreach (var p in CombatWorld.SpawnPlan) Assert.Contains(p.Type, seen);
            return (w.Resources.Kills, w.Enemies.Count, w.Resources.Hp, seen.Count);
        }
        var a = Run();
        Assert.Equal(a, Run());
    }

    [Fact]
    public void Snapshot_traegt_Zustand_Eimer_Blickrichtung_und_Creme()
    {
        var host = new CombatWorld { SpawningEnabled = false };
        host.Enemies.Spawn(new Vector2(0f, -10f), EnemyArchetype.Bucket);
        host.Enemies.Spawn(new Vector2(3f, -10f), EnemyArchetype.Crab);
        host.Enemies.Spawn(new Vector2(6f, -10f), EnemyArchetype.Lifeguard);
        host.Enemies[1].Heading = 1.1f;
        host.Enemies[2].State = EnemyState.WindUp;
        host.Projectiles.Fire(new Projectile { Pos = new Vector2(0f, -4f), Vel = new Vector2(0f, 13f), Life = 2f, Radius = 0.45f, Kind = ProjectileKind.Cream });
        // Creme auf der Scheibe erzeugen.
        for (int i = 0; i < 30 && host.CreamSplat <= 0f; i++) host.Tick(At(Vector2.Zero), new Vector2(50f, 50f), false, Dt);
        Assert.True(host.CreamSplat > 0f);
        host.Enemies[2].State = EnemyState.WindUp;

        var w = new ByteWriter();
        var session = Session(host);
        SessionSnapshot.Write(w, 10, 5, 0, new VehicleNetState(), session);
        var guest = Session(new CombatWorld());
        var replica = new CombatReplica();
        SessionSnapshot.Read(w.Written, out _, guest, replica);
        var g = guest.Combat;
        Assert.Equal(3, g.Enemies.Count);
        Assert.True(g.Enemies[0].Armor > 0f);
        Assert.Equal(EnemyArchetype.Crab, g.Enemies[1].Type);
        Assert.Equal(host.Enemies[1].Heading, g.Enemies[1].Heading, 2);
        Assert.Equal(EnemyState.WindUp, g.Enemies[2].State);
        Assert.True(g.CreamSplat > 0f);
    }

    [Fact]
    public void Maulwurf_unter_der_Erde_unverwundbar_taucht_am_Wagen_auf()
    {
        var w = Empty();
        w.Enemies.Spawn(new Vector2(0f, -15f), EnemyArchetype.Mole);
        // Unter der Erde: weder Schuss noch Explosion treffen.
        Assert.True(w.Enemies[0].Hidden);
        w.Tick(At(Vector2.Zero), Vector2.Zero, false, Dt);
        Assert.Equal(0, w.Explode(w.Enemies[0].Pos, 3f, 100f, 0f));
        Assert.Equal(EnemyArchetypes.Get(EnemyArchetype.Mole).Hp, w.Enemies[0].Hp);
        // Wer stehen bleibt, wird von unten erwischt.
        float hp = w.Resources.Hp;
        bool windUp = false;
        for (int i = 0; i < 600 && w.Enemies[0].State != EnemyState.Attack; i++)
        {
            w.Tick(At(Vector2.Zero), new Vector2(50f, 50f), false, Dt);
            windUp |= w.Enemies[0].State == EnemyState.WindUp;
        }
        Assert.True(windUp);
        w.Tick(At(Vector2.Zero), new Vector2(50f, 50f), false, Dt);
        Assert.Equal(hp - EnemyArchetypes.Get(EnemyArchetype.Mole).ContactDamage, w.Resources.Hp, 2);
        // Oben ist er verwundbar.
        Assert.False(w.Enemies[0].Hidden);
        Assert.Equal(1, w.Explode(w.Enemies[0].Pos, 1f, 5f, 0f));
    }

    [Fact]
    public void Maulwurf_gräbt_sich_nach_dem_Auftauchen_wieder_ein()
    {
        var w = Empty();
        w.Enemies.Spawn(new Vector2(0f, -1f), EnemyArchetype.Mole);
        w.Enemies[0].AttackTimer = 0f;
        var far = new Vector2(0f, 40f);
        int ticks = (int)((EnemyField.MoleWindUpSeconds + EnemyField.MoleUpSeconds) * 60) + 30;
        bool surfaced = false;
        for (int i = 0; i < ticks; i++)
        {
            w.Tick(At(i < 2 ? Vector2.Zero : far), new Vector2(50f, 50f), false, Dt);
            surfaced |= w.Enemies[0].State == EnemyState.Attack;
        }
        Assert.True(surfaced);
        Assert.Equal(EnemyState.Idle, w.Enemies[0].State);
        Assert.True(w.Enemies[0].Hidden);
    }

    [Fact]
    public void Spucker_blaeht_sich_vor_jedem_Schuss_und_steht_dabei()
    {
        var w = Empty();
        w.Enemies.Spawn(new Vector2(0f, -10f), EnemyArchetype.Spitter);
        int warn = 0;
        bool firedAfterWarn = false;
        for (int i = 0; i < 300 && !firedAfterWarn; i++)
        {
            int shots = w.Projectiles.Items.Length;
            bool wasWarning = w.Enemies[0].State == EnemyState.WindUp;
            var before = w.Enemies[0].Pos;
            w.Tick(At(Vector2.Zero), Vector2.Zero, false, Dt);
            if (w.Enemies[0].State == EnemyState.WindUp)
            {
                warn++;
                if (wasWarning) Assert.True(Vector2.Distance(before, w.Enemies[0].Pos) < 0.05f);
            }
            if (w.Projectiles.Items.Length > shots) firedAfterWarn = wasWarning && warn >= 17;
        }
        Assert.True(firedAfterWarn, $"Schuss ohne volle Vorwarnung ({warn} Ticks)");
    }

    [Fact]
    public void Moewe_kuendigt_den_Sturzflug_an()
    {
        var w = Empty();
        w.Enemies.Spawn(new Vector2(0f, -6f), EnemyArchetype.Gull);
        w.Enemies[0].AttackTimer = 0f;
        int warn = 0;
        bool dived = false;
        for (int i = 0; i < 200 && !dived; i++)
        {
            var before = w.Enemies[0].Pos;
            w.Tick(At(Vector2.Zero), Vector2.Zero, false, Dt);
            ref var e = ref w.Enemies[0];
            if (e.State != EnemyState.WindUp) continue;
            if (e.AttackTimer > EnemyField.GullDiveSeconds) warn++;
            else dived = Vector2.Distance(before, e.Pos) > 0.05f;
        }
        Assert.True(dived);
        Assert.True(warn >= 17, $"Vorwarnung nur {warn} Ticks");
    }
}
