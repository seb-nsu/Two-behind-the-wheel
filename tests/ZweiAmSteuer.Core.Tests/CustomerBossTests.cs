using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Finalboss „Der Kunde“ (Plan 7.2, 10.12.2026): Schlussbestellung im Vulkan, Verfolgung und Reklamation.</summary>
public class CustomerBossTests
{
    private const float Dt = 1f / 60f;

    private static VehicleSnapshot At(Vector2 pos, Vector2 vel = default, bool airborne = false) =>
        new(pos, 0f, vel, 2.2f, false, false, airborne, 0f);

    private static CombatWorld World(VehicleKind kind = VehicleKind.IceCreamTruck)
    {
        var w = new CombatWorld { SpawningEnabled = false, Biome = BiomeId.Volcano, Vehicle = kind };
        Assert.True(w.SpawnCustomer(At(Vector2.Zero), new Vector2(0f, 20f)));
        return w;
    }

    private static int Boss(CombatWorld w)
    {
        int i = w.MainBossIndex();
        Assert.True(i >= 0);
        Assert.Equal(EnemyArchetype.Customer, w.Enemies[i].Type);
        return i;
    }

    private static void Run(CombatWorld w, VehicleSnapshot v, float seconds)
    {
        for (int k = 0; k < (int)(seconds * 60); k++) w.Tick(v, v.Pos + new Vector2(0f, -10f), false, Dt);
    }

    private static void Until(CombatWorld w, VehicleSnapshot v, BossMove move, float max = 30f)
    {
        for (int k = 0; k < (int)(max * 60) && w.Enemies[Boss(w)].Move != move; k++) w.Tick(v, v.Pos + new Vector2(0f, -10f), false, Dt);
        Assert.Equal(move, w.Enemies[Boss(w)].Move);
    }

    [Fact]
    public void Kunde_landet_mit_Vorwarnung_und_verfolgt_dann_den_Wagen()
    {
        var w = World();
        var e = w.Enemies[Boss(w)];
        Assert.Equal(BossMove.Arriving, e.Move);
        Assert.Contains(w.Strikes, s => s.Kind == BossStrikeKind.Tantrum);
        Assert.NotEqual(IceFlavor.None, e.Cap);
        var v = At(new Vector2(0f, -30f));
        Run(w, v, CombatWorld.CustomerArriveSeconds + 0.2f);
        e = w.Enemies[Boss(w)];
        Assert.Equal(BossMove.Chasing, e.Move);
        float before = Vector2.Distance(e.Pos, v.Pos);
        Run(w, v, 1f);
        Assert.True(Vector2.Distance(w.Enemies[Boss(w)].Pos, v.Pos) < before - 5f, "rennt dem Wagen hinterher");
    }

    [Fact]
    public void Wunschsorte_zaehlt_doppelt_falsche_halb()
    {
        var w = World();
        int i = Boss(w);
        var wish = w.Enemies[i].Cap;
        Assert.Equal(IceFlavors.MatchMultiplier, IceFlavors.Multiplier(wish, w.Enemies[i].Cap));
        Assert.Equal(IceFlavors.WrongMultiplier, IceFlavors.Multiplier(IceFlavors.Next(wish), w.Enemies[i].Cap));
        // Der Wunsch wechselt nach spätestens 9 s auf eine andere Sorte.
        Run(w, At(new Vector2(0f, -60f)), CombatWorld.CustomerWishEvery + 0.5f);
        Assert.NotEqual(wish, w.Enemies[Boss(w)].Cap);
    }

    [Fact]
    public void Andere_Wagen_haben_keine_Wunschsorte()
    {
        var w = World(VehicleKind.LawnTractor);
        Assert.Equal(IceFlavor.None, w.Enemies[Boss(w)].Cap);
    }

    [Fact]
    public void Grapschen_trifft_den_Wagen_der_zu_nah_bleibt_und_Sprung_weicht_aus()
    {
        var w = World();
        var v = At(new Vector2(0f, 14f));
        Until(w, v, BossMove.Snatching, 6f);
        float hp = w.Resources.Hp;
        Run(w, v, 1f);
        Assert.Equal(1, w.CustomerSnatches);
        Assert.True(w.Resources.Hp < hp);

        var w2 = World();
        var v2 = At(new Vector2(0f, 14f));
        Until(w2, v2, BossMove.Snatching, 6f);
        Run(w2, At(new Vector2(0f, 14f), airborne: true), 1f);
        Assert.Equal(0, w2.CustomerSnatches);
    }

    [Fact]
    public void Nach_der_Verfolgung_schmollt_er_mit_Beschwerde_Trupp_und_prallt_ab()
    {
        var w = World();
        var far = At(new Vector2(0f, -120f));
        Until(w, far, BossMove.Sulking, CombatWorld.CustomerArriveSeconds + CombatWorld.CustomerChaseSeconds + 1f);
        Assert.Equal(1, w.CustomerSulks);
        Assert.True(w.Enemies.Items.ToArray().Count(e => e.Type == EnemyArchetype.Spitter) >= CombatWorld.CustomerComplaintTroop);
        int i = Boss(w);
        float hp = w.Enemies[i].Hp;
        w.Enemies.Damage(i, 100f);
        Assert.Equal(hp - 100f * CombatWorld.CustomerSulkScale, w.Enemies[i].Hp, 1);
        // Retouren fallen auf den Wagen.
        Run(w, far, 1.2f);
        Assert.Contains(w.Strikes, s => s.Kind == BossStrikeKind.Return);
        // Ohne Bimmel ist die Reklamation irgendwann vorbei.
        Until(w, far, BossMove.Chasing, CombatWorld.CustomerSulkSeconds + 1f);
    }

    [Fact]
    public void Bimmel_beendet_das_Schmollen_und_er_schlingt()
    {
        var w = World();
        var v = At(new Vector2(0f, -15f));
        Until(w, At(new Vector2(0f, -120f)), BossMove.Sulking, 20f);
        int i = Boss(w);
        var pos = w.Enemies[i].Pos + new Vector2(0f, -20f);
        Assert.Equal(ChimeResult.Rung, w.Chime(pos));
        i = Boss(w);
        Assert.Equal(BossMove.Gobbling, w.Enemies[i].Move);
        Assert.Equal(1, w.CustomerGobbles);
        float hp = w.Enemies[i].Hp;
        w.Enemies.Damage(i, 100f);
        Assert.Equal(hp - 100f * CombatWorld.CustomerGobbleScale, w.Enemies[i].Hp, 1);
        Until(w, v, BossMove.Chasing, CombatWorld.CustomerGobbleSeconds + 0.5f);
    }

    [Fact]
    public void Hupe_beruhigt_ihn_bei_Wagen_ohne_Bimmel_mit_Abklingzeit()
    {
        var w = World(VehicleKind.GarbageTruck);
        var far = At(new Vector2(0f, -120f));
        Until(w, far, BossMove.Sulking, 20f);
        var near = w.Enemies[Boss(w)].Pos + new Vector2(0f, -20f);
        Assert.Equal(ChimeResult.NoChime, w.Chime(near));
        Assert.Equal(BossMove.Gobbling, w.Enemies[Boss(w)].Move);
        // Nächstes Schmollen: Die Hupe ist noch nicht wieder bereit, falls es schnell geht.
        Assert.False(w.Honk(near));
    }

    [Fact]
    public void Hupe_von_weit_weg_hilft_nicht()
    {
        var w = World(VehicleKind.GarbageTruck);
        Until(w, At(new Vector2(0f, -120f)), BossMove.Sulking, 20f);
        Assert.False(w.Honk(new Vector2(150f, 150f)));
        Assert.Equal(BossMove.Sulking, w.Enemies[Boss(w)].Move);
    }

    [Fact]
    public void Sonderwaffe_in_den_Mund_laesst_ihn_schlingen()
    {
        var w = World();
        var far = At(new Vector2(0f, -120f));
        Until(w, far, BossMove.Sulking, 20f);
        w.Enemies.Damage(Boss(w), 90f, DamageSource.IceBall);
        Run(w, far, Dt * 2f);
        Assert.Equal(BossMove.Gobbling, w.Enemies[Boss(w)].Move);
    }

    [Fact]
    public void Greifhaken_laesst_ihn_stolpern()
    {
        var w = World();
        Until(w, At(new Vector2(0f, -60f)), BossMove.Chasing, 3f);
        int i = Boss(w);
        Assert.True(w.FlipBoss(i));
        Assert.Equal(BossMove.Tripped, w.Enemies[i].Move);
        Assert.Equal(EnemyState.Dazed, w.Enemies[i].State);
        Assert.Equal(1, w.CustomerTrips);
        float hp = w.Enemies[i].Hp;
        w.Enemies.Damage(i, 100f);
        Assert.Equal(hp - 100f * CombatWorld.CustomerTripScale, w.Enemies[i].Hp, 1);
        // Schmollend hilft der Haken nicht.
        var w2 = World();
        Until(w2, At(new Vector2(0f, -120f)), BossMove.Sulking, 20f);
        Assert.False(w2.FlipBoss(Boss(w2)));
    }

    [Fact]
    public void Als_Koenig_wirft_er_auch_beim_Verfolgen_und_tobt_beim_Schmollen()
    {
        var w = World();
        int i = Boss(w);
        w.Enemies[i].Hp = w.Enemies[i].MaxHp * 0.4f;
        var far = At(new Vector2(0f, -120f));
        Run(w, far, CombatWorld.CustomerArriveSeconds + 3.5f);
        Assert.True(w.Enemies[Boss(w)].Enraged);
        Assert.Contains(w.Strikes, s => s.Kind == BossStrikeKind.Return);
        Until(w, far, BossMove.Sulking, 20f);
        Assert.Contains(w.Strikes, s => s.Kind == BossStrikeKind.Tantrum && s.Radius == CombatWorld.CustomerTantrumRadius);
    }

    [Fact]
    public void Lebensbalken_zeigt_den_Kunden_auch_wenn_Vulki_noch_lebt()
    {
        var w = new CombatWorld { SpawningEnabled = false, Biome = BiomeId.Volcano };
        w.SpawnBoss(2, At(Vector2.Zero));
        Assert.Equal(EnemyArchetype.MagmaMascot, w.Enemies[w.MainBossIndex()].Type);
        w.SpawnCustomer(At(Vector2.Zero), new Vector2(30f, 30f));
        Assert.Equal(EnemyArchetype.Customer, w.Enemies[w.MainBossIndex()].Type);
    }

    [Fact]
    public void Satt_meldet_er_sich_einmal()
    {
        var w = World();
        int satisfied = 0;
        w.CustomerSatisfied += () => satisfied++;
        int i = Boss(w);
        w.Enemies[i].DamageScale = 1f;
        w.Enemies.Damage(i, 1e6f);
        Run(w, At(new Vector2(0f, -60f)), 0.1f);
        Assert.Equal(1, satisfied);
        Assert.False(w.BossAlive);
    }

    [Fact]
    public void Im_Vulkan_ist_die_Schlussbestellung_der_Kunde()
    {
        var d = new RunDirector { CustomerBoss = true };
        var rng = new DeterministicRandom(7);
        int arrived = 0;
        float scoredAt = -1f;
        d.CustomerArrived += () => arrived++;
        d.FinalDelivered += t => scoredAt = t;
        d.SkipAhead(RunDirector.FinalOpensAt + 1f, Vector2.Zero, rng, 175f);
        Assert.Equal(FinalPhase.Open, d.Final);
        d.Tick(0.1f, d.FinalPos, rng, 175f);
        Assert.Equal(FinalPhase.Boss, d.Final);
        Assert.True(d.CustomerBossActive);
        Assert.Equal(1, arrived);
        float arrivedAt = d.CustomerArrivedAt;
        // Die Nachspielzeit gilt nicht mehr, solange er gefüttert wird.
        d.SkipAhead(RunDirector.OvertimeLength + 30f, d.FinalPos, rng, 175f);
        Assert.False(d.Finished);
        Assert.False(d.InOvertime);
        Assert.Equal(RunDirector.CustomerPatience - (d.Time - arrivedAt), d.TimeLeft, 1);
        int tips = d.Tips;
        d.SatisfyCustomer();
        Assert.True(d.Finished);
        Assert.Equal(FinalPhase.Delivered, d.Final);
        Assert.Equal(arrivedAt, scoredAt);
        Assert.Equal(tips + RunDirector.TipsFinalDelivery + RunDirector.TipsCustomerBoss, d.Tips);
    }

    [Fact]
    public void Ungefuettert_geht_der_Kunde_nach_seiner_Geduld()
    {
        var d = new RunDirector { CustomerBoss = true };
        var rng = new DeterministicRandom(3);
        int missed = 0;
        d.FinalMissed += () => missed++;
        d.SkipAhead(RunDirector.FinalOpensAt + 1f, Vector2.Zero, rng, 175f);
        d.Tick(0.1f, d.FinalPos, rng, 175f);
        d.SkipAhead(RunDirector.CustomerPatience + 1f, d.FinalPos, rng, 175f);
        Assert.Equal(FinalPhase.Missed, d.Final);
        Assert.True(d.Finished);
        Assert.Equal(1, missed);
        d.SatisfyCustomer();
        Assert.Equal(FinalPhase.Missed, d.Final);
    }

    [Fact]
    public void Ohne_Finalboss_bleibt_die_Schlussbestellung_wie_bisher()
    {
        var d = new RunDirector();
        var rng = new DeterministicRandom(7);
        d.SkipAhead(RunDirector.FinalOpensAt + 1f, Vector2.Zero, rng, 175f);
        d.Tick(0.1f, d.FinalPos, rng, 175f);
        Assert.Equal(FinalPhase.Open, d.Final);
        Assert.True(d.InsideFinal);
        d.SatisfyCustomer();
        Assert.Equal(FinalPhase.Open, d.Final);
    }

    [Fact]
    public void Kunde_und_Schlussbestellung_ueberleben_das_Netz()
    {
        SessionParts Parts(CombatWorld c) => new()
        {
            Seats = new ZweiAmSteuer.Core.Input.SeatAssignment(1, 2),
            Combat = c,
            Director = new RunDirector { CustomerBoss = true },
            Draft = new ZweiAmSteuer.Core.Cards.CardDraft(),
            Special = new ZweiAmSteuer.Core.Cards.SpecialSlot(),
            Pool = CardTests.TestPool(),
        };
        var host = Parts(World());
        var rng = new DeterministicRandom(5);
        host.Director.SkipAhead(RunDirector.FinalOpensAt + 1f, Vector2.Zero, rng, 175f);
        host.Director.Tick(0.1f, host.Director.FinalPos, rng, 175f);
        Run(host.Combat, At(new Vector2(0f, -120f)), 16f);
        var w = new ByteWriter();
        SessionSnapshot.Write(w, 10, 9, 0, new VehicleNetState(), host);
        var guest = Parts(new CombatWorld());
        SessionSnapshot.Read(w.Written, out _, guest, new CombatReplica());
        var g = guest.Combat.Enemies.Items.ToArray().Single(e => e.Boss);
        var h = host.Combat.Enemies[Boss(host.Combat)];
        Assert.Equal(EnemyArchetype.Customer, g.Type);
        Assert.Equal(h.Move, g.Move);
        Assert.Equal(h.Cap, g.Cap);
        Assert.Equal(FinalPhase.Boss, guest.Director.Final);
        Assert.Equal(host.Director.CustomerArrivedAt, guest.Director.CustomerArrivedAt);
    }
}
