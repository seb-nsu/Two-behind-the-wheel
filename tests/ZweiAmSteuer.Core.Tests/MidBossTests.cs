using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Zwischenbosse je Biom (19.12.2026, Gutachten Punkt 22): eigene Mechanik statt überall der Krabbe.</summary>
public class MidBossTests
{
    private const float Dt = 1f / 60f;

    private static VehicleSnapshot At(Vector2 pos, Vector2 vel = default, bool airborne = false, float heading = 0f) =>
        new(pos, heading, vel, 2.2f, false, false, airborne, 0f, false);

    private static CombatWorld World(BiomeId biome, Vector2? car = null)
    {
        var w = new CombatWorld { SpawningEnabled = false, Biome = biome };
        w.SpawnBoss(1, At(car ?? Vector2.Zero));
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

    private static int RunUntil(CombatWorld w, VehicleSnapshot v, System.Func<bool> done, float maxSeconds)
    {
        int k = 0;
        for (; k < (int)(maxSeconds * 60) && !done(); k++) w.Tick(v, v.Pos + new Vector2(0f, -10f), false, Dt);
        return k;
    }

    [Theory]
    [InlineData(BiomeId.Beach, EnemyArchetype.CrabBoss)]
    [InlineData(BiomeId.Camping, EnemyArchetype.Raccoon)]
    [InlineData(BiomeId.Garden, EnemyArchetype.Mower)]
    [InlineData(BiomeId.Harbour, EnemyArchetype.Fishmonger)]
    [InlineData(BiomeId.Volcano, EnemyArchetype.Ghost)]
    public void Minute_7_bringt_den_Zwischenboss_des_Bioms(BiomeId biome, EnemyArchetype type)
    {
        var w = World(biome);
        Assert.Equal(type, w.Enemies[Boss(w)].Type);
        Assert.Equal(1, w.BossesSpawned);
        // HP ziehen mit der Krabbe mit (gemessen gegen 2500).
        float hp = type == EnemyArchetype.CrabBoss ? CombatWorld.Boss1Hp : CombatWorld.MidBossHp(type);
        Assert.Equal(hp * w.Enemies.HpScale, w.Enemies[Boss(w)].MaxHp, 1);
        Assert.True(CombatWorld.IsMidBoss(type));
        Assert.Contains(Bestiary.ForBiome(biome), e => e.Type == type && e.Boss);
    }

    [Fact]
    public void Ohne_Zwischenbosse_kommt_ueberall_die_Krabbe()
    {
        var w = new CombatWorld { SpawningEnabled = false, Biome = BiomeId.Garden, MidBosses = false };
        w.SpawnBoss(1, At(Vector2.Zero));
        Assert.Equal(EnemyArchetype.CrabBoss, w.Enemies[0].Type);
    }

    [Fact]
    public void Abschlussboss_hat_Vorrang_vor_dem_Zwischenboss_im_Lebensbalken()
    {
        var w = World(BiomeId.Garden);
        w.SpawnBoss(2, At(Vector2.Zero));
        Assert.Equal(EnemyArchetype.GnomeKing, w.Enemies[w.MainBossIndex()].Type);
    }

    // ---------- Waschbär ----------

    [Fact]
    public void Waschbaer_klaut_Sprit_flieht_und_frisst_ihn_wenn_keiner_hinterherfaehrt()
    {
        var w = World(BiomeId.Camping);
        float hpStart = w.Enemies[Boss(w)].MaxHp;
        w.Enemies[Boss(w)].Hp = hpStart * 0.6f;
        var stand = At(Vector2.Zero);
        RunUntil(w, stand, () => w.RaccoonSteals > 0, 15f);
        Assert.Equal(1, w.RaccoonSteals);
        Assert.True(w.Resources.Fuel < 0.85f, $"Sprit {w.Resources.Fuel}");
        Assert.Equal(BossMove.Fleeing, w.Enemies[Boss(w)].Move);
        Assert.True(w.Enemies[Boss(w)].Gauge > 0.5f);
        // Weit weg stehen bleiben: er entkommt und frisst.
        Run(w, At(new Vector2(-80f, 0f)), CombatWorld.RaccoonFleeSeconds + 3.5f);
        Assert.Equal(1, w.RaccoonFeasts);
        Assert.True(w.Enemies[Boss(w)].Hp > hpStart * 0.6f);
    }

    [Fact]
    public void Waschbaer_laesst_die_Beute_fallen_wenn_der_Schuetze_ihn_trifft()
    {
        var w = World(BiomeId.Camping);
        RunUntil(w, At(Vector2.Zero), () => w.RaccoonSteals > 0, 15f);
        int i = Boss(w);
        Assert.Equal(CombatWorld.RaccoonFleeScale, w.Enemies[i].DamageScale);
        w.Enemies.DamageFrom(i, CombatWorld.RaccoonDropDamage + 1f, DamageSource.SoftServe, null);
        Run(w, At(Vector2.Zero), 0.1f);
        Assert.Equal(1, w.RaccoonDrops);
        Assert.Equal(BossMove.Stumbled, w.Enemies[Boss(w)].Move);
        Assert.Contains(w.Drops.Items.ToArray(), d => d.Kind == DropKind.Fuel);
    }

    [Fact]
    public void Waschbaer_stolpert_wenn_der_Wagen_ausweicht_und_der_Haken_holt_die_Beute()
    {
        var w = World(BiomeId.Camping);
        RunUntil(w, At(Vector2.Zero), () => w.Enemies[Boss(w)].Move == BossMove.DashAim, 10f);
        Run(w, At(new Vector2(25f, 0f)), 2.5f);
        Assert.Equal(0, w.RaccoonSteals);
        Assert.True(w.BossStrikesDodged >= 1);
        Assert.Equal(BossMove.Stumbled, w.Enemies[Boss(w)].Move);
        Assert.True(w.Enemies[Boss(w)].Grounded || w.Enemies[Boss(w)].State == EnemyState.Dazed);

        var w2 = World(BiomeId.Camping);
        RunUntil(w2, At(Vector2.Zero), () => w2.RaccoonSteals > 0, 15f);
        Assert.True(w2.FlipBoss(Boss(w2)));
        Assert.Equal(1, w2.RaccoonDrops);
        Assert.Equal(BossMove.Stumbled, w2.Enemies[Boss(w2)].Move);
    }

    // ---------- Mähroboter ----------

    [Fact]
    public void Maehroboter_faehrt_mit_leerem_Akku_heim_und_laedt()
    {
        var w = World(BiomeId.Garden);
        int i = Boss(w);
        Assert.Contains(w.Hazards.Items.ToArray(), h => h.Kind == HazardKind.Dock);
        Assert.Equal(CombatWorld.MowerShellScale, w.Enemies[i].DamageScale);
        w.Enemies[i].Gauge = CombatWorld.MowerLowBattery + 0.01f;
        w.Enemies[i].Pos += new Vector2(20f, 0f);
        var far = At(new Vector2(-60f, 60f));
        Run(w, far, 1f);
        Assert.Equal(BossMove.Homing, w.Enemies[Boss(w)].Move);
        RunUntil(w, far, () => w.Enemies[Boss(w)].Move == BossMove.Docked, 20f);
        Assert.Equal(1, w.MowerDocks);
        Run(w, far, CombatWorld.MowerDockSeconds + 0.2f);
        Assert.Equal(BossMove.Mowing, w.Enemies[Boss(w)].Move);
        Assert.True(w.Enemies[Boss(w)].Gauge > 0.9f);
    }

    [Fact]
    public void Maehroboter_liegt_offen_da_wenn_der_Wagen_auf_der_Station_steht()
    {
        var w = World(BiomeId.Garden);
        var dock = w.Hazards.Items.ToArray().First(h => h.Kind == HazardKind.Dock).Pos;
        int i = Boss(w);
        w.Enemies[i].Pos = dock + new Vector2(25f, 0f);
        w.Enemies[i].Gauge = CombatWorld.MowerLowBattery - 0.01f;
        RunUntil(w, At(dock), () => w.Enemies[Boss(w)].Move == BossMove.Drained, 15f);
        var e = w.Enemies[Boss(w)];
        Assert.Equal(BossMove.Drained, e.Move);
        Assert.Equal(1, w.MowerDrains);
        float hp = e.Hp;
        w.Enemies.DamageFrom(Boss(w), 100f, DamageSource.SoftServe, null);
        Assert.Equal(hp - 100f * CombatWorld.MowerDrainedScale, w.Enemies[Boss(w)].Hp, 2);
    }

    [Fact]
    public void Maehroboter_Not_Aus_per_Haken_und_Station_verschwindet_mit_ihm()
    {
        var w = World(BiomeId.Garden);
        Assert.True(w.FlipBoss(Boss(w)));
        Assert.Equal(BossMove.Drained, w.Enemies[Boss(w)].Move);
        int i = Boss(w);
        w.Enemies[i].Hp = 1f;
        w.Enemies.DamageFrom(i, 10f, DamageSource.SoftServe, null);
        w.FlushDeaths();
        Assert.DoesNotContain(w.Hazards.Items.ToArray(), h => h.Kind == HazardKind.Dock);
        Assert.Equal(1, w.BossesDefeated);
        Assert.Contains(w.Drops.Items.ToArray(), d => d.Kind == DropKind.EvolutionCrate);
    }

    // ---------- Hein und Fiete ----------

    [Fact]
    public void Fischhaendler_kommen_zu_zweit_und_zaehlen_als_ein_Boss()
    {
        var w = World(BiomeId.Harbour);
        Assert.Equal(2, w.Enemies.Items.ToArray().Count(e => e.Type == EnemyArchetype.Fishmonger));
        Assert.Equal(1, w.BossesSpawned);
    }

    [Fact]
    public void Netz_trifft_den_Wagen_zwischen_den_Brueder_und_bremst_ihn()
    {
        var w = World(BiomeId.Harbour);
        var stand = At(Vector2.Zero);
        RunUntil(w, stand, () => w.Strikes.Any(s => s.Kind == BossStrikeKind.Net), 15f);
        Assert.Contains(w.Strikes, s => s.Kind == BossStrikeKind.Net);
        Run(w, stand, CombatWorld.FishNetAim + 0.3f);
        Assert.Equal(1, w.FishNetHits);
        Assert.True(w.BossSpeedFactor(stand.Pos) < 0.5f);
    }

    [Fact]
    public void Netz_ausgewichen_per_Sprung_dann_verheddern_sich_beide()
    {
        var w = World(BiomeId.Harbour);
        var stand = At(Vector2.Zero);
        RunUntil(w, stand, () => w.Strikes.Any(s => s.Kind == BossStrikeKind.Net), 15f);
        Run(w, At(Vector2.Zero, airborne: true), CombatWorld.FishNetAim + 0.3f);
        Assert.Equal(0, w.FishNetHits);
        Assert.Equal(1, w.FishTangles);
        Assert.All(w.Enemies.Items.ToArray().Where(e => e.Type == EnemyArchetype.Fishmonger), e => Assert.Equal(BossMove.Tangled, e.Move));
    }

    [Fact]
    public void Faellt_einer_belebt_der_andere_ihn_wieder()
    {
        var w = World(BiomeId.Harbour);
        int first = w.Enemies.Items.ToArray().ToList().FindIndex(e => e.Type == EnemyArchetype.Fishmonger);
        w.Enemies[first].Hp = 1f;
        w.Enemies.DamageFrom(first, 10f, DamageSource.SoftServe, null);
        w.FlushDeaths();
        Assert.Equal(0, w.BossesDefeated);
        Assert.True(w.BossAlive);
        var left = w.Enemies.Items.ToArray().Single(e => e.Type == EnemyArchetype.Fishmonger);
        Assert.Equal(BossMove.Mourning, left.Move);
        Run(w, At(new Vector2(0f, 40f)), CombatWorld.FishReviveSeconds + 4f);
        Assert.Equal(1, w.FishRevives);
        var both = w.Enemies.Items.ToArray().Where(e => e.Type == EnemyArchetype.Fishmonger).ToArray();
        Assert.Equal(2, both.Length);
        Assert.Contains(both, e => e.Hp <= e.MaxHp * CombatWorld.FishReviveHp + 1f);
    }

    [Fact]
    public void Fallen_beide_kurz_nacheinander_ist_der_Kampf_gewonnen()
    {
        var w = World(BiomeId.Harbour);
        int won = 0;
        w.BossDefeated += _ => won++;
        for (int k = 0; k < 2; k++)
        {
            int i = w.Enemies.Items.ToArray().ToList().FindIndex(e => e.Type == EnemyArchetype.Fishmonger);
            w.Enemies[i].Hp = 1f;
            w.Enemies.DamageFrom(i, 10f, DamageSource.SoftServe, null);
            w.FlushDeaths();
        }
        Assert.False(w.BossAlive);
        Assert.Equal(1, w.BossesDefeated);
        Assert.Equal(1, won);
        Assert.Contains(w.Drops.Items.ToArray(), d => d.Kind == DropKind.EvolutionCrate);
        Run(w, At(Vector2.Zero), 12f);
        Assert.Equal(0, w.FishRevives);
    }

    [Fact]
    public void Fallen_beide_im_selben_Augenblick_zaehlt_es_einmal()
    {
        var w = World(BiomeId.Harbour);
        int won = 0;
        w.BossDefeated += _ => won++;
        for (int i = 0; i < w.Enemies.Count; i++)
            if (w.Enemies[i].Type == EnemyArchetype.Fishmonger) w.Enemies.DamageFrom(i, 100000f, DamageSource.Explosion, null);
        w.FlushDeaths();
        Assert.False(w.BossAlive);
        Assert.Equal(1, w.BossesDefeated);
        Assert.Equal(1, won);
        Assert.Single(w.Drops.Items.ToArray(), d => d.Kind == DropKind.EvolutionCrate);
    }

    // ---------- Gespenst ----------

    [Fact]
    public void Gespenst_nimmt_nur_im_Scheinwerfer_vollen_Schaden_und_wird_gebannt()
    {
        var w = World(BiomeId.Volcano);
        int i = Boss(w);
        // Wagen schaut nach -Z (Heading 0); Gespenst direkt davor.
        w.Enemies[i].Pos = new Vector2(0f, -15f);
        var car = At(Vector2.Zero);
        Assert.True(CombatWorld.InHeadlights(car, new Vector2(0f, -15f)));
        Assert.False(CombatWorld.InHeadlights(car, new Vector2(0f, 15f)));
        Run(w, car, 0.1f);
        Assert.Equal(CombatWorld.GhostLitScale, w.Enemies[Boss(w)].DamageScale);
        // Hinter den Wagen gesetzt: kaum Schaden.
        w.Enemies[Boss(w)].Pos = new Vector2(0f, 12f);
        w.Enemies[Boss(w)].Gauge = 0f;
        Run(w, car, 0.05f);
        Assert.Equal(CombatWorld.GhostDarkScale, w.Enemies[Boss(w)].DamageScale);
        // Wagen dreht sich mit: der Bann füllt sich, bis es gebannt ist.
        int frames = 0;
        for (; frames < 600 && w.Enemies[Boss(w)].Move != BossMove.Banished; frames++)
        {
            var dir = w.Enemies[Boss(w)].Pos - car.Pos;
            car = At(Vector2.Zero, heading: System.MathF.Atan2(-dir.X, -dir.Y));
            w.Tick(car, new Vector2(0f, -10f), false, Dt);
        }
        Assert.Equal(BossMove.Banished, w.Enemies[Boss(w)].Move);
        Assert.Equal(1, w.GhostBanishes);
        Assert.True(w.Enemies[Boss(w)].Grounded);
        Assert.True(frames / 60f >= CombatWorld.GhostBanishSeconds * 0.9f);
    }

    [Fact]
    public void Gespenst_fliegt_mit_Vorwarnung_durch_den_Wagen()
    {
        var w = World(BiomeId.Volcano);
        var car = At(Vector2.Zero);
        RunUntil(w, car, () => w.Strikes.Any(s => s.Kind == BossStrikeKind.Boo), 12f);
        Assert.Contains(w.Strikes, s => s.Kind == BossStrikeKind.Boo);
        float hp = w.Resources.Hp;
        Run(w, car, 2f);
        Assert.True(w.Resources.Hp < hp);
        Assert.True(w.CreamSplat > 0f);
    }

    [Theory]
    [InlineData(BiomeId.Camping)]
    [InlineData(BiomeId.Garden)]
    [InlineData(BiomeId.Harbour)]
    [InlineData(BiomeId.Volcano)]
    public void Zwischenboss_wird_wuetend_und_kommt_beim_Gast_mit_Ablauf_an(BiomeId biome)
    {
        var w = World(biome);
        int i = Boss(w);
        w.Enemies[i].Hp = w.Enemies[i].MaxHp * 0.4f;
        Run(w, At(Vector2.Zero), 3f);
        var h = w.Enemies[Boss(w)];
        Assert.True(h.Enraged);
        Assert.True(w.BossEnrages >= 1);
        // Netz: Ablauf und Anzeige-Wert gehen mit.
        var host = Parts(w);
        var buffer = new ByteWriter();
        SessionSnapshot.Write(buffer, 10, 9, 0, new VehicleNetState(), host);
        var guest = new CombatWorld();
        SessionSnapshot.Read(buffer.Written, out _, Parts(guest), new CombatReplica());
        var g = guest.Enemies.Items.ToArray().First(e => e.Id == h.Id);
        Assert.Equal(h.Type, g.Type);
        Assert.Equal(h.Move, g.Move);
        Assert.True(g.Enraged);
    }

    private static SessionParts Parts(CombatWorld c) => new()
    {
        Seats = new ZweiAmSteuer.Core.Input.SeatAssignment(1, 2),
        Combat = c,
        Director = new ZweiAmSteuer.Core.Run.RunDirector(),
        Draft = new ZweiAmSteuer.Core.Cards.CardDraft(),
        Special = new ZweiAmSteuer.Core.Cards.SpecialSlot(),
        Pool = CardTests.TestPool(),
    };

    [Fact]
    public void Zombiemeister_kauft_als_ersten_Boss_den_Zwischenboss()
    {
        var w = new CombatWorld { SpawningEnabled = false, Biome = BiomeId.Volcano };
        w.ExecuteMasterOrder(new ZweiAmSteuer.Core.Run.MasterPurchase(ZweiAmSteuer.Core.Run.MasterOrder.Boss, new Vector2(20f, 0f), IceFlavor.None, Vector2.Zero), At(Vector2.Zero));
        Assert.Contains(w.Enemies.Items.ToArray(), e => e.Type == EnemyArchetype.Ghost);
    }
}
