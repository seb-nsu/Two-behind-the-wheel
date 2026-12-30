using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Abschlussbosse je Biom (08.12.2026): Spezialangriffe, Phasen und Schwächen.</summary>
public class FinalBossTests
{
    private const float Dt = 1f / 60f;

    private static VehicleSnapshot At(Vector2 pos, Vector2 vel = default, bool airborne = false, bool drifting = false, bool turbo = false) =>
        new(pos, 0f, vel, 2.2f, drifting, false, airborne, 0f, turbo);

    private static CombatWorld World(BiomeId biome)
    {
        var w = new CombatWorld { SpawningEnabled = false, Biome = biome };
        w.SpawnBoss(2, At(Vector2.Zero));
        return w;
    }

    private static int Boss(CombatWorld w)
    {
        int i = w.MainBossIndex();
        Assert.True(i >= 0);
        return i;
    }

    private static void Run(CombatWorld w, VehicleSnapshot v, float seconds)
    {
        for (int k = 0; k < (int)(seconds * 60); k++) w.Tick(v, v.Pos + new Vector2(0f, -10f), false, Dt);
    }

    [Theory]
    [InlineData(BiomeId.Beach, EnemyArchetype.GullKing)]
    [InlineData(BiomeId.Camping, EnemyArchetype.GrillKing)]
    [InlineData(BiomeId.Garden, EnemyArchetype.GnomeKing)]
    [InlineData(BiomeId.Harbour, EnemyArchetype.Kraken)]
    [InlineData(BiomeId.Volcano, EnemyArchetype.MagmaMascot)]
    public void Minute_14_bringt_den_Boss_des_Bioms(BiomeId biome, EnemyArchetype type)
    {
        var w = World(biome);
        var e = w.Enemies[Boss(w)];
        Assert.Equal(type, e.Type);
        Assert.True(e.Boss);
        Assert.False(e.CrabBoss);
        Assert.Equal(1, w.BossesSpawned);
        // Der erste Boss ist der Zwischenboss des Bioms (am Strand die Krabbe).
        var w1 = new CombatWorld { SpawningEnabled = false, Biome = biome };
        w1.SpawnBoss(1, At(Vector2.Zero));
        Assert.Equal(CombatWorld.MidBossFor(biome), w1.Enemies[0].Type);
    }

    [Fact]
    public void Abschlussboss_besiegt_raeumt_den_Weg_frei()
    {
        // KI-Gutachten 18.12.2026, Punkt 15: Horde betäubt und weggestoßen, eine Weile kommen weniger nach.
        var w = World(BiomeId.Camping);
        w.Enemies.Spawn(new Vector2(8f, 0f), EnemyArchetype.Gnome);
        Assert.Equal(0f, w.RoutTimer);
        w.Enemies.Damage(Boss(w), 1e7f);
        Run(w, At(Vector2.Zero), 0.1f);
        Assert.True(w.RoutTimer > 0f);
        int g = Enumerable.Range(0, w.Enemies.Count).First(i => w.Enemies[i].Type == EnemyArchetype.Gnome);
        Assert.True(w.Enemies[g].StunTimer > 0f);
        Assert.True(w.Enemies[g].Pos.X > 8f);
        Run(w, At(Vector2.Zero), CombatWorld.RoutSeconds);
        Assert.Equal(0f, w.RoutTimer);
    }

    [Fact]
    public void Volles_Gegnerfeld_macht_Platz_fuer_Boss_und_Leibgarde()
    {
        var w = new CombatWorld { SpawningEnabled = false, Biome = BiomeId.Garden };
        for (int k = 0; w.Enemies.Count < EnemyField.Capacity; k++) w.Enemies.Spawn(new Vector2(k % 40 - 20, 30f + k / 40), EnemyArchetype.Gnome);
        w.SpawnBoss(2, At(Vector2.Zero));
        int i = Boss(w);
        Assert.Equal(EnemyArchetype.GnomeKing, w.Enemies[i].Type);
        Assert.Equal(EnemyField.Capacity, w.Enemies.Count);
        Assert.Equal(CombatWorld.GnomeKingGuards, w.Enemies.Items.ToArray().Count(e => e.Type == EnemyArchetype.Bucket));
    }

    [Fact]
    public void Ohne_Abschlussbosse_kommt_wieder_die_Krabbe()
    {
        var w = new CombatWorld { SpawningEnabled = false, Biome = BiomeId.Garden, FinalBosses = false };
        w.SpawnBoss(2, At(Vector2.Zero));
        Assert.Equal(EnemyArchetype.CrabBoss, w.Enemies[0].Type);
        Assert.Equal(CombatWorld.Boss2Hp, w.Enemies[0].MaxHp);
    }

    [Fact]
    public void Moewenkoenig_klaut_Eis_wenn_der_Wagen_stehen_bleibt()
    {
        var w = World(BiomeId.Beach);
        w.Resources.AddXp(8);
        int xpBefore = w.Resources.Xp;
        Run(w, At(Vector2.Zero), 4.5f);
        Assert.Contains(w.Hazards.Items.ToArray(), h => h.Kind == HazardKind.BossWarning);
        Run(w, At(Vector2.Zero), 2f);
        Assert.True(w.GullKingSteals >= 1);
        Assert.True(w.Resources.Xp < xpBefore);
        Assert.Equal(xpBefore - w.Resources.Xp, w.XpStolen);
        Assert.Equal(BossMove.Circling, w.Enemies[Boss(w)].Move);
    }

    [Fact]
    public void Moewenkoenig_landet_nach_verfehltem_Sturzflug_und_ist_rammbar()
    {
        var w = World(BiomeId.Beach);
        var at = At(Vector2.Zero);
        // Warten, bis er zielt, dann weit wegfahren.
        int guard = 0;
        while (w.Enemies[Boss(w)].Move != BossMove.DiveAim && guard++ < 600) w.Tick(at, Vector2.Zero, false, Dt);
        Assert.Equal(BossMove.DiveAim, w.Enemies[Boss(w)].Move);
        var away = At(new Vector2(30f, 0f));
        Run(w, away, 1.8f);
        var e = w.Enemies[Boss(w)];
        Assert.Equal(BossMove.Grounded, e.Move);
        Assert.True(e.Grounded);
        Assert.False(e.Aloft);
        Assert.Equal(0, w.GullKingSteals);
        Assert.True(w.BossStrikesDodged >= 1);
        float hp = e.Hp;
        w.Enemies.DamageFrom(Boss(w), 100f, DamageSource.Ram, null);
        Assert.Equal(hp - 100f * CombatWorld.GullKingGroundedScale, w.Enemies[Boss(w)].Hp, 2);
    }

    [Fact]
    public void Moewenkoenig_gibt_das_Geklaute_beim_Tod_zurueck()
    {
        var w = World(BiomeId.Beach);
        w.Resources.AddXp(9);
        Run(w, At(Vector2.Zero), 6.5f);
        Assert.True(w.XpStolen > 0);
        int i = Boss(w);
        w.Enemies[i].Hp = 1f;
        w.Enemies.DamageFrom(i, 10f, DamageSource.SoftServe, null);
        w.FlushDeaths();
        int gold = w.Drops.Items.ToArray().Count(d => d.Kind == DropKind.XpGold);
        Assert.True(gold >= 6 + 1, $"nur {gold} Gold");
        Assert.Equal(1, w.BossesDefeated);
    }

    [Fact]
    public void Moewenkoenig_ruft_Moewen()
    {
        var w = World(BiomeId.Beach);
        Run(w, At(new Vector2(0f, 60f)), 10.5f); // zu weit für den Sturzflug
        Assert.True(w.Enemies.Items.ToArray().Count(e => e.Type == EnemyArchetype.Gull) >= 4);
    }

    [Fact]
    public void Haken_holt_den_Moewenkoenig_herunter()
    {
        var w = World(BiomeId.Beach);
        Run(w, At(new Vector2(0f, 60f)), 0.5f);
        Assert.True(w.FlipBoss(Boss(w)));
        Assert.Equal(BossMove.Grounded, w.Enemies[Boss(w)].Move);
    }

    [Fact]
    public void Grillkoenig_wirft_Gasflaschen_und_ueberhitzt_danach()
    {
        var w = World(BiomeId.Camping);
        Assert.Equal(CombatWorld.GrillLidScale, w.Enemies[Boss(w)].DamageScale);
        float hp = w.Resources.Hp;
        Run(w, At(Vector2.Zero), 5f);
        Assert.Equal(BossMove.Overheated, w.Enemies[Boss(w)].Move);
        Assert.Equal(CombatWorld.GrillOpenScale, w.Enemies[Boss(w)].DamageScale);
        Assert.True(w.GrillOverheats >= 1);
        Run(w, At(Vector2.Zero), 1.7f);
        Assert.True(w.Resources.Hp <= hp - CombatWorld.GrillBottleDamage, $"HP {w.Resources.Hp}");
    }

    [Fact]
    public void Grillkoenig_wuergt_in_der_Stinkwolke_und_der_Haken_reisst_den_Deckel_auf()
    {
        var w = World(BiomeId.Camping);
        int i = Boss(w);
        w.Hazards.Spawn(w.Enemies[i].Pos, HazardKind.Stink, 6f, 5f);
        Run(w, At(new Vector2(0f, 60f)), 0.2f);
        Assert.Equal(BossMove.Gagging, w.Enemies[Boss(w)].Move);

        var w2 = World(BiomeId.Camping);
        Assert.True(w2.FlipBoss(Boss(w2)));
        Assert.Equal(BossMove.Overheated, w2.Enemies[Boss(w2)].Move);
    }

    [Fact]
    public void Grillkoenig_legt_in_Phase_2_eine_Glutspur()
    {
        var w = World(BiomeId.Camping);
        int i = Boss(w);
        w.Enemies[i].Hp = w.Enemies[i].MaxHp * 0.4f;
        Run(w, At(new Vector2(0f, 80f)), 2f);
        Assert.True(w.Enemies[Boss(w)].Enraged);
        Assert.True(w.BossEnrages >= 1);
        Assert.Contains(w.Hazards.Items.ToArray(), h => h.Kind == HazardKind.Embers);
    }

    [Fact]
    public void Zwergenkoenig_ist_durch_seine_Leibgarde_geschuetzt()
    {
        var w = World(BiomeId.Garden);
        Assert.Equal(CombatWorld.GnomeKingGuards, w.Enemies.Items.ToArray().Count(e => e.Type == EnemyArchetype.Bucket));
        Run(w, At(new Vector2(0f, 80f)), 0.1f);
        int i = Boss(w);
        float hp = w.Enemies[i].Hp;
        w.Enemies.DamageFrom(i, 100f, DamageSource.SoftServe, null);
        Assert.Equal(hp - 100f * CombatWorld.GnomeKingShieldScale, w.Enemies[i].Hp, 2);
        // Garde bleibt beim König, auch wenn der Wagen woanders ist.
        Run(w, At(new Vector2(0f, 80f)), 3f);
        var king = w.Enemies[Boss(w)];
        foreach (var g in w.Enemies.Items.ToArray().Where(e => e.Type == EnemyArchetype.Bucket))
            Assert.True(Vector2.Distance(g.Pos, king.Pos) < CombatWorld.GnomeKingGuardRing + 2f);
        // Garde weg: ungeschützt.
        for (int k = 0; k < w.Enemies.Count; k++) if (w.Enemies[k].Type == EnemyArchetype.Bucket) w.Enemies[k].Hp = 0f;
        w.FlushDeaths();
        Run(w, At(new Vector2(0f, 80f)), 0.1f);
        Assert.Equal(BossMove.Exposed, w.Enemies[Boss(w)].Move);
        Assert.Equal(CombatWorld.GnomeKingExposedScale, w.Enemies[Boss(w)].DamageScale);
        // Nach der Pause kommt eine neue Garde.
        Run(w, At(new Vector2(0f, 80f)), CombatWorld.GnomeKingExposedSeconds + 2f);
        Assert.Equal(BossMove.Guarded, w.Enemies[Boss(w)].Move);
        Assert.True(w.Enemies.Items.ToArray().Count(e => e.Type == EnemyArchetype.Bucket) >= 6);
    }

    [Fact]
    public void Duenger_und_Haken_nehmen_dem_Zwergenkoenig_den_Schutz()
    {
        var w = World(BiomeId.Garden);
        Assert.True(w.FlipBoss(Boss(w)));
        Run(w, At(new Vector2(0f, 80f)), 0.1f);
        Assert.Equal(CombatWorld.GnomeKingExposedScale, w.Enemies[Boss(w)].DamageScale);

        var w2 = World(BiomeId.Garden);
        w2.Enemies[Boss(w2)].CorrodeTimer = 2f;
        Run(w2, At(new Vector2(0f, 80f)), 0.1f);
        Assert.Equal(CombatWorld.GnomeKingExposedScale, w2.Enemies[Boss(w2)].DamageScale);
    }

    [Fact]
    public void Zwergenkoenig_laesst_Dornen_um_den_Wagen_wachsen()
    {
        var w = World(BiomeId.Garden);
        Run(w, At(Vector2.Zero), 6.2f);
        Assert.Contains(w.Strikes, s => s.Kind == BossStrikeKind.Thorns);
        Run(w, At(Vector2.Zero), 2f);
        var thorns = w.Hazards.Items.ToArray().Where(h => h.Kind == HazardKind.Thorns).ToArray();
        Assert.Equal(8, thorns.Length);
        Assert.Equal(CombatWorld.ThornSpeedFactor, w.BossSpeedFactor(thorns[0].Pos), 3);
        Assert.Equal(1f, w.BossSpeedFactor(Vector2.Zero), 3);
    }

    [Fact]
    public void Jeder_Boss_Einschlag_meldet_der_Optik_ein_Ereignis()
    {
        // Grafikrunde 30.12.2026: Kot, Dornen, Magma, Netz, Fisch und Schreck schlugen ohne Effekt und Ton ein.
        var seen = new HashSet<BossStrikeKind>();
        foreach (var biome in Enum.GetValues<BiomeId>())
            for (int which = 1; which <= 2; which++)
            {
                var w = new CombatWorld { SpawningEnabled = false, Biome = biome, GodMode = true };
                w.SpawnBoss(which, At(Vector2.Zero));
                for (int k = 0; k < 45 * 60; k++)
                {
                    // Ab der Hälfte in die zweite Phase: Kot und Fisch gibt es nur dort.
                    if (k == 20 * 60)
                        for (int i = 0; i < w.Enemies.Count; i++)
                            if (w.Enemies[i].Boss) w.Enemies[i].Hp = w.Enemies[i].MaxHp * 0.4f;
                    w.Blasts.Clear();
                    var due = w.Strikes.Where(s => s.Timer <= Dt).ToArray();
                    w.Tick(At(Vector2.Zero), new Vector2(0f, -10f), false, Dt);
                    foreach (var s in due)
                    {
                        seen.Add(s.Kind);
                        Assert.True(w.Blasts.Any(b => Vector2.Distance(b.Pos, s.Pos) < 0.01f), $"{s.Kind} ohne Ereignis");
                    }
                }
            }
        Assert.Empty(new[] { BossStrikeKind.Guano, BossStrikeKind.Thorns, BossStrikeKind.Magma, BossStrikeKind.Net, BossStrikeKind.Fish, BossStrikeKind.Boo }.Except(seen));
    }

    [Fact]
    public void Hafenkrake_ist_abgetaucht_unverwundbar_und_taucht_unter_dem_Wagen_auf()
    {
        var w = World(BiomeId.Harbour);
        var e = w.Enemies[Boss(w)];
        Assert.True(e.Hidden);
        Assert.Equal(-1, w.NearestEnemy(e.Pos, 5f));
        float hp = w.Resources.Hp;
        Run(w, At(Vector2.Zero), 4.2f);
        e = w.Enemies[Boss(w)];
        Assert.Equal(BossMove.Up, e.Move);
        Assert.False(e.Hidden);
        Assert.True(Vector2.Distance(e.Pos, Vector2.Zero) < 5f);
        Assert.True(w.Resources.Hp < hp);
    }

    [Fact]
    public void Hafenkrake_packt_den_Wagen_und_Turbo_befreit()
    {
        var w = World(BiomeId.Harbour);
        var at = At(Vector2.Zero);
        int guard = 0;
        while (w.Enemies[Boss(w)].Move != BossMove.Grabbing && guard++ < 900) w.Tick(at, Vector2.Zero, false, Dt);
        Assert.Equal(BossMove.Grabbing, w.Enemies[Boss(w)].Move);
        Assert.Equal(CombatWorld.KrakenGrabSpeedFactor, w.BossSpeedFactor(new Vector2(50f, 50f)), 3);
        w.Tick(At(Vector2.Zero, turbo: true), Vector2.Zero, false, Dt);
        Assert.Equal(BossMove.Up, w.Enemies[Boss(w)].Move);
        Assert.Equal(1, w.KrakenEscapes);
    }

    [Fact]
    public void Haken_befreit_aus_dem_Griff_der_Hafenkrake()
    {
        var w = World(BiomeId.Harbour);
        var at = At(Vector2.Zero);
        int guard = 0;
        while (w.Enemies[Boss(w)].Move != BossMove.Grabbing && guard++ < 900) w.Tick(at, Vector2.Zero, false, Dt);
        Assert.True(w.FlipBoss(Boss(w)));
        Assert.Equal(BossMove.Up, w.Enemies[Boss(w)].Move);
    }

    [Fact]
    public void Magma_Maskottchen_gluehend_zaeh_Treffer_kuehlen_erkaltet_verwundbar()
    {
        var w = World(BiomeId.Volcano);
        var far = At(new Vector2(0f, 80f));
        int i = Boss(w);
        Assert.Equal(1f, w.Enemies[i].Gauge);
        float hp = w.Enemies[i].Hp;
        w.Enemies.DamageFrom(i, 100f, DamageSource.SoftServe, null);
        Assert.Equal(hp - 100f * CombatWorld.MascotHotScale, w.Enemies[i].Hp, 2);
        Run(w, far, 0.05f);
        Assert.True(w.Enemies[Boss(w)].Gauge < 0.85f);
        // Eiskugel kühlt sofort ganz.
        w.Enemies.DamageFrom(Boss(w), 50f, DamageSource.IceBall, null);
        Run(w, far, 0.05f);
        var e = w.Enemies[Boss(w)];
        Assert.Equal(BossMove.Cooled, e.Move);
        Assert.Equal(CombatWorld.MascotCooledScale, e.DamageScale);
        Assert.Equal(1, w.MascotCooldowns);
        Run(w, far, CombatWorld.MascotCooledSeconds + 0.2f);
        Assert.Equal(BossMove.Hot, w.Enemies[Boss(w)].Move);
        Assert.Equal(1f, w.Enemies[Boss(w)].Gauge, 1);
    }

    [Fact]
    public void Stampfer_trifft_am_Boden_aber_nicht_im_Sprung()
    {
        var hit = World(BiomeId.Volcano);
        hit.Enemies[Boss(hit)].Pos = new Vector2(0f, -8f);
        float hp = hit.Resources.Hp;
        int guard = 0;
        while (!hit.Strikes.Any(s => s.Kind == BossStrikeKind.Stomp) && guard++ < 900) hit.Tick(At(Vector2.Zero), Vector2.Zero, false, Dt);
        Assert.Contains(hit.Strikes, s => s.Kind == BossStrikeKind.Stomp);
        Run(hit, At(Vector2.Zero), 1.3f);
        Assert.True(hit.Resources.Hp <= hp - 20f);

        var jump = World(BiomeId.Volcano);
        jump.Enemies[Boss(jump)].Pos = new Vector2(0f, -8f);
        guard = 0;
        while (!jump.Strikes.Any(s => s.Kind == BossStrikeKind.Stomp) && guard++ < 900) jump.Tick(At(Vector2.Zero), Vector2.Zero, false, Dt);
        int before = jump.BossStrikeHits;
        float hp2 = jump.Resources.Hp;
        Run(jump, At(Vector2.Zero, airborne: true), 1.3f);
        Assert.Equal(before, jump.BossStrikeHits);
    }

    [Fact]
    public void Lava_Pfuetze_brennt_und_entzuendet_die_Stossstange()
    {
        var w = new CombatWorld { SpawningEnabled = false, Biome = BiomeId.Volcano };
        w.Hazards.Spawn(Vector2.Zero, HazardKind.Magma, 3f, 5f);
        float hp = w.Resources.Hp;
        Run(w, At(Vector2.Zero), 1f);
        Assert.True(w.Resources.Hp < hp - 8f);
        Assert.True(w.FireRamTimer > 0f);
    }

    [Fact]
    public void Abschlussboss_ueberlebt_das_Netz()
    {
        var host = new SessionParts
        {
            Seats = new ZweiAmSteuer.Core.Input.SeatAssignment(1, 2),
            Combat = new CombatWorld { SpawningEnabled = false, Biome = BiomeId.Volcano },
            Director = new ZweiAmSteuer.Core.Run.RunDirector(),
            Draft = new ZweiAmSteuer.Core.Cards.CardDraft(),
            Special = new ZweiAmSteuer.Core.Cards.SpecialSlot(),
            Pool = CardTests.TestPool(),
        };
        host.Combat.SpawnBoss(2, At(Vector2.Zero));
        host.Combat.Enemies.Spawn(new Vector2(3f, 3f), EnemyArchetype.Gnome);
        int i = Boss(host.Combat);
        host.Combat.Enemies[i].Hp = host.Combat.Enemies[i].MaxHp * 0.4f;
        host.Combat.Tick(At(new Vector2(0f, 60f)), Vector2.Zero, false, Dt);
        var w = new ByteWriter();
        SessionSnapshot.Write(w, 10, 9, 0, new VehicleNetState(), host);
        var guest = new SessionParts
        {
            Seats = new ZweiAmSteuer.Core.Input.SeatAssignment(1, 2),
            Combat = new CombatWorld(),
            Director = new ZweiAmSteuer.Core.Run.RunDirector(),
            Draft = new ZweiAmSteuer.Core.Cards.CardDraft(),
            Special = new ZweiAmSteuer.Core.Cards.SpecialSlot(),
            Pool = CardTests.TestPool(),
        };
        SessionSnapshot.Read(w.Written, out _, guest, new CombatReplica());
        var g = guest.Combat.Enemies.Items.ToArray().Single(e => e.Boss);
        var h = host.Combat.Enemies[Boss(host.Combat)];
        Assert.Equal(EnemyArchetype.MagmaMascot, g.Type);
        Assert.Equal(h.Move, g.Move);
        Assert.True(g.Enraged);
        Assert.Equal(h.Gauge, g.Gauge, 1);
        Assert.Equal(h.MaxHp, g.MaxHp);
        Assert.Contains(guest.Combat.Enemies.Items.ToArray(), e => e.Type == EnemyArchetype.Gnome);
    }

    [Fact]
    public void Zombiemeister_kauft_als_zweiten_Boss_den_Abschlussboss()
    {
        var w = new CombatWorld { SpawningEnabled = false, Biome = BiomeId.Harbour };
        var v = At(Vector2.Zero);
        w.ExecuteMasterOrder(new ZweiAmSteuer.Core.Run.MasterPurchase(ZweiAmSteuer.Core.Run.MasterOrder.Boss, new Vector2(20f, 0f), IceFlavor.None, Vector2.Zero), v);
        w.ExecuteMasterOrder(new ZweiAmSteuer.Core.Run.MasterPurchase(ZweiAmSteuer.Core.Run.MasterOrder.Boss, new Vector2(-20f, 0f), IceFlavor.None, Vector2.Zero), v);
        Assert.Contains(w.Enemies.Items.ToArray(), e => e.Type == EnemyArchetype.Fishmonger);
        Assert.Contains(w.Enemies.Items.ToArray(), e => e.Type == EnemyArchetype.Kraken);
    }
}
