using System;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Stats;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Rasenmäher-Traktor (07.12.2026): Werte, Reichweite, Mähwerk, Grasfangkorb, Schnittgut-Wolke, Heuballen und Lieferung (19.12.), Heuballen-Walze, Netz.</summary>
public class TractorTests
{
    private const float Dt = 1f / 60f;
    /// <summary>So viele Kleingegner füllen den Korb.</summary>
    private static readonly int Full = (int)MathF.Ceiling(1f / CombatWorld.BasketPerKill) + 1;

    private static VehicleSnapshot Still(Vector2 pos = default) => new(pos, 0f, Vector2.Zero, 2.4f, false, false, false, 0f);
    private static VehicleSnapshot Rolling(float speed = 6f) => new(Vector2.Zero, 0f, new Vector2(0f, -speed), 2.4f, false, false, false, 1f);

    private static CombatWorld World()
    {
        var w = new CombatWorld { SpawningEnabled = false, CustomersEnabled = false, Vehicle = VehicleKind.LawnTractor };
        Vehicles.Apply(VehicleKind.LawnTractor, w.Stats);
        w.Stats.Add(StatId.WheelCount, new StatModifier(StatModifierKind.Flat, -2f, "t"));
        return w;
    }

    [Fact]
    public void Wagen_setzt_Schussfeld_Sonderwaffe_und_Werte()
    {
        var w = World();
        Assert.True(w.IsTractor);
        Assert.Equal(VehicleSpecialWeapon.HayBale, w.VehicleSpecial);
        Assert.True(w.Arc.Allows(MathF.PI)); // rundum
        Assert.False(w.CapsMatter);
        Assert.False(w.HasChime);
        Assert.Equal(Vehicles.TractorShotRange, w.ShotRangeFactor, 3);
        Assert.Equal(100f + Vehicles.TractorHpBonus, w.Stats[StatId.MaxHp]);
        Assert.Equal(Vehicles.TractorFuel, w.Stats[StatId.FuelConsumption], 3);
        var t = Vehicles.Tuning(VehicleKind.LawnTractor);
        var e = Vehicles.Tuning(VehicleKind.IceCreamTruck);
        Assert.True(t.MaxSpeed < e.MaxSpeed);
        Assert.True(t.TurnRate > e.TurnRate); // sehr wendig
        Assert.True(t.FullTurnSpeed < e.FullTurnSpeed);
    }

    [Theory]
    [InlineData("traktor", VehicleKind.LawnTractor)]
    [InlineData("Rasenmäher", VehicleKind.LawnTractor)]
    [InlineData("3", VehicleKind.LawnTractor)]
    public void Wagen_aus_Kommandozeile(string arg, VehicleKind kind)
    {
        Assert.Equal(kind, Vehicles.Parse(arg));
        Assert.Equal("traktor", Vehicles.Slug(kind));
        Assert.Equal("VEHICLE_TRACTOR", Vehicles.NameKey(kind));
        Assert.Equal(kind, Vehicles.FromByte((byte)kind));
    }

    [Fact]
    public void Schuss_fliegt_kuerzer_als_beim_Eiswagen()
    {
        var w = World();
        w.Tick(Still(), new Vector2(0f, -20f), true, Dt);
        Assert.True(w.Projectiles.Count > 0);
        Assert.Equal(0.8f * Vehicles.TractorShotRange, w.Projectiles.Items[0].Life + Dt, 2);
    }

    [Fact]
    public void Maehwerk_maeht_Kleingegner_vor_dem_Traktor_und_fuellt_den_Korb()
    {
        var w = World();
        w.Enemies.Spawn(new Vector2(0f, -1.5f));
        w.Enemies[0].Speed = 0f;
        for (int i = 0; i < 30; i++) w.Tick(Rolling(3f), new Vector2(0f, -10f), false, Dt);
        Assert.Equal(0, w.Enemies.Count);
        Assert.Equal(1, w.MowKills);
        Assert.Equal(CombatWorld.BasketPerKill, w.Basket, 3);
    }

    [Fact]
    public void Im_Stand_und_bei_grossen_Gegnern_maeht_nichts()
    {
        var w = World();
        w.Enemies.Spawn(new Vector2(0f, -1.5f), EnemyArchetype.Elite);
        w.Enemies.Spawn(new Vector2(0.5f, -1f));
        w.Enemies[0].Speed = w.Enemies[1].Speed = 0f;
        float elite = w.Enemies[0].Hp, gnome = w.Enemies[1].Hp;
        for (int i = 0; i < 30; i++) w.Tick(Still(), new Vector2(0f, 10f), false, Dt);
        Assert.True(gnome == w.Enemies[1].Hp, $"Zwerg {w.Enemies[1].Hp} statt {gnome}, Typ {w.Enemies[1].Type}, Quelle {w.Enemies[1].LastHit}, Zahl {w.Enemies.Count}"); // steht: Mähwerk aus
        for (int i = 0; i < 6; i++) w.Tick(Rolling(3f), new Vector2(0f, 10f), false, Dt); // unter Rammtempo
        Assert.Equal(elite, w.Enemies[0].Hp); // Elite ist zu groß fürs Mähwerk
    }

    [Fact]
    public void Voller_Korb_verstopft_das_Maehwerk()
    {
        var w = World();
        for (int i = 0; i < Full; i++) w.OnEnemyDied(new EnemyDeath(Vector2.Zero, false, DamageSource.Ram));
        Assert.Equal(1f, w.Basket);
        Assert.True(w.MowerClogged);
        Assert.True(w.ClogStarted);
        w.Enemies.Spawn(new Vector2(0f, -1.5f));
        w.Enemies[0].Speed = 0f;
        float hp = w.Enemies[0].Hp;
        for (int i = 0; i < 20; i++) w.Tick(Rolling(3f), new Vector2(0f, 10f), false, Dt);
        Assert.Equal(hp, w.Enemies[0].Hp);
        // Schüsse und Fernkills füllen den Korb nicht.
        var w2 = World();
        w2.OnEnemyDied(new EnemyDeath(Vector2.Zero, false, DamageSource.SoftServe));
        Assert.Equal(0f, w2.Basket);
    }

    [Fact]
    public void Korb_leeren_blendet_bremst_bedient_und_laedt_die_Walze()
    {
        var w = World();
        for (int i = 0; i < Full; i++) w.OnEnemyDied(new EnemyDeath(Vector2.Zero, false, DamageSource.Ram));
        w.Enemies.Spawn(new Vector2(0f, -10f));
        w.Customers.Spawn(new Vector2(2f, -10f), IceFlavor.Blueberry);
        w.Enemies.RebuildGrid();
        Assert.True(w.EmptyBasket(Vector2.Zero, new Vector2(0f, -10f)));
        Assert.Equal(0f, w.Basket);
        Assert.Equal(1, w.BasketsEmptied);
        Assert.True(w.Enemies[0].SlowTimer > 2f);
        Assert.True(w.Enemies[0].StunTimer > 0.4f);
        Assert.Equal(CustomerState.Happy, w.Customers[0].State);
        Assert.Equal(CombatWorld.HayChargePerFullBasket + CombatWorld.SpecialChargePerOrder, w.SpecialCharge, 3);
        Assert.Single(w.ClippingClouds);
        Assert.Equal(CombatWorld.ClippingRadiusFull, w.ClippingClouds[0].Radius, 3);
        // Leerer Korb: nichts.
        Assert.False(w.EmptyBasket(Vector2.Zero, new Vector2(0f, -10f)));
    }

    [Fact]
    public void Wolke_landet_hoechstens_in_Wurfweite()
    {
        var w = World();
        w.OnEnemyDied(new EnemyDeath(Vector2.Zero, true, DamageSource.Ram));
        w.OnEnemyDied(new EnemyDeath(Vector2.Zero, true, DamageSource.Ram));
        Assert.True(w.EmptyBasket(Vector2.Zero, new Vector2(0f, -100f)));
        Assert.Equal(CombatWorld.ClippingRange, w.ClippingClouds[0].Pos.Length(), 2);
    }

    [Fact]
    public void Sortentaste_leert_den_Korb_und_Softeis_bedient_keine_Gaertner()
    {
        var w = World();
        w.CustomersEnabled = false;
        for (int i = 0; i < Full / 2; i++) w.OnEnemyDied(new EnemyDeath(Vector2.Zero, false, DamageSource.Ram));
        var flavor = w.Flavor;
        w.Tick(Still(), new Vector2(0f, -8f), false, Dt, flavor: true);
        Assert.True(w.Basket > 0f); // erst beim Loslassen
        w.Tick(Still(), new Vector2(0f, -8f), false, Dt, flavor: false);
        Assert.Equal(0f, w.Basket);
        Assert.Equal(1, w.BasketsEmptied); // getippt: Wolke, kein Ballen
        Assert.Equal(0, w.BalesPressed);
        Assert.Equal(flavor, w.Flavor); // keine Sorten beim Traktor
        w.Customers.Spawn(new Vector2(0f, -5f), IceFlavor.Strawberry);
        for (int i = 0; i < 30; i++) w.Tick(Still(), new Vector2(0f, -5f), true, Dt);
        Assert.Equal(CustomerState.Waiting, w.Customers[0].State);
    }

    [Fact]
    public void Solo_leert_den_Korb_fuer_Gaertner_und_bei_fast_vollem_Korb()
    {
        var w = World();
        w.AutoFlavor = true;
        for (int i = 0; i < Full / 3; i++) w.OnEnemyDied(new EnemyDeath(Vector2.Zero, false, DamageSource.Ram));
        w.Tick(Still(), new Vector2(0f, -8f), false, Dt);
        Assert.True(w.Basket >= CombatWorld.BasketMinEmpty); // halb voll, kein Gärtner: bleibt
        // Gärtner mit viel Geduld: Zeit für eine Lieferung, die Automatik wartet.
        w.Customers.Spawn(new Vector2(8f, 0f), IceFlavor.Pistachio);
        w.Tick(Still(), new Vector2(0f, -8f), false, Dt);
        Assert.True(w.Basket > 0f);
        // Er will bald gehen: jetzt fliegt die Wolke.
        w.Customers[0].Patience = CombatWorld.AutoMulchPatience - 1f;
        w.Tick(Still(), new Vector2(0f, -8f), false, Dt);
        Assert.Equal(0f, w.Basket);
        Assert.Equal(CustomerState.Happy, w.Customers[0].State);

        // Fast voller Korb, großer Pulk: Heuballen statt Wolke.
        for (int i = 0; i < Full * 9 / 10; i++) w.OnEnemyDied(new EnemyDeath(Vector2.Zero, false, DamageSource.Ram));
        for (int i = 0; i < 6; i++) w.Enemies.Spawn(new Vector2(6f + i * 0.3f, 6f));
        w.Tick(Still(), new Vector2(0f, -8f), false, Dt);
        Assert.Equal(0f, w.Basket);
        Assert.Equal(1, w.BasketsEmptied);
        Assert.Equal(1, w.BalesPressed);
    }

    /// <summary>Taste so viele Ticks halten, dann loslassen.</summary>
    private static void Hold(CombatWorld w, Vector2 aim, float seconds)
    {
        for (float t = 0f; t < seconds; t += Dt) w.Tick(Still(), aim, false, Dt, flavor: true);
        w.Tick(Still(), aim, false, Dt, flavor: false);
    }

    [Fact]
    public void Halten_presst_einen_Heuballen_der_eine_Gasse_walzt()
    {
        var w = World();
        for (int i = 0; i < Full; i++) w.OnEnemyDied(new EnemyDeath(Vector2.Zero, false, DamageSource.Ram));
        for (int i = 0; i < 4; i++)
        {
            w.Enemies.Spawn(new Vector2(0f, -6f - i * 4f));
            w.Enemies[i].Speed = 0f;
            w.Enemies[i].Hp = w.Enemies[i].MaxHp = 50f;
        }
        w.Enemies.Spawn(new Vector2(8f, -10f)); // neben der Bahn
        w.Enemies[4].Speed = 0f;
        for (float t = 0f; t < CombatWorld.BaleHoldSeconds + 0.05f; t += Dt) w.Tick(Still(), new Vector2(0f, -20f), false, Dt, flavor: true);
        Assert.True(w.BalePressing);
        Assert.True(w.Basket > 0.9f); // noch nichts geworfen
        w.Tick(Still(), new Vector2(0f, -20f), false, Dt, flavor: false);
        Assert.False(w.BalePressing);
        Assert.Equal(1, w.BalesPressed);
        Assert.Equal(0, w.BasketsEmptied);
        Assert.Equal(0f, w.Basket);
        Assert.Equal(RollKind.Bale, w.PressLaunches[0].Kind);
        Assert.Equal(CombatWorld.HayChargePerFullBasket, w.SpecialCharge, 2);
        for (int i = 0; i < 120; i++) w.Tick(Still(), new Vector2(0f, -20f), false, Dt);
        Assert.True(w.Report.KillsBy(DamageSource.Bale) >= 4, $"Ballen {w.Report.KillsBy(DamageSource.Bale)}");
        Assert.Equal(1, w.Enemies.Count);
        Assert.Contains(w.Blasts, b => b.Kind == BlastKind.Bale);
        Assert.False(CombatWorld.IsSpecialSource(DamageSource.Bale)); // kein Sonderwaffen-Treffer
    }

    [Fact]
    public void Zu_wenig_im_Korb_fuer_einen_Ballen_gibt_die_Wolke()
    {
        var w = World();
        for (int i = 0; i < Full / 3; i++) w.OnEnemyDied(new EnemyDeath(Vector2.Zero, false, DamageSource.Ram));
        Assert.InRange(w.Basket, CombatWorld.BasketMinEmpty, CombatWorld.BaleMinBasket);
        Hold(w, new Vector2(0f, -8f), 1f);
        Assert.Equal(0, w.BalesPressed);
        Assert.Equal(1, w.BasketsEmptied);
        Assert.False(w.PressBale(Vector2.Zero, new Vector2(0f, -8f)));
    }

    [Fact]
    public void Halber_Ballen_schadet_halb_so_viel()
    {
        float Damage(float fill)
        {
            var w = World();
            for (int i = 0; i * CombatWorld.BasketPerKill < fill - 1e-4f; i++) w.OnEnemyDied(new EnemyDeath(Vector2.Zero, false, DamageSource.Ram));
            w.Enemies.Spawn(new Vector2(0f, -6f));
            w.Enemies[0].Speed = 0f;
            w.Enemies[0].Hp = w.Enemies[0].MaxHp = 1000f;
            Assert.True(w.PressBale(Vector2.Zero, new Vector2(0f, -10f)));
            for (int i = 0; i < 20; i++) w.Tick(Still(), new Vector2(0f, -10f), false, Dt);
            return 1000f - w.Enemies[0].Hp;
        }
        Assert.InRange(Damage(0.51f) / Damage(1f), 0.45f, 0.6f);
    }

    [Fact]
    public void Lieferung_im_Vorbeifahren_mit_Trinkgeld()
    {
        var w = World();
        int tips = 0;
        w.CustomerServed += t => tips += t;
        for (int i = 0; i < Full; i++) w.OnEnemyDied(new EnemyDeath(Vector2.Zero, false, DamageSource.Ram));
        w.Customers.Spawn(new Vector2(0f, -20f), IceFlavor.Pistachio);
        w.Customers.Spawn(new Vector2(3f, 0f), IceFlavor.Strawberry);
        w.Tick(Still(), new Vector2(0f, -8f), false, Dt);
        // nur der nahe bekommt eine Portion
        Assert.Equal(CustomerState.Waiting, w.Customers[0].State);
        Assert.Equal(CustomerState.Happy, w.Customers[1].State);
        Assert.Equal(1, w.MulchDeliveries);
        Assert.Equal(1f - CombatWorld.DeliveryCost, w.Basket, 3);
        Assert.Equal(CombatWorld.CustomerTips + CombatWorld.DeliveryTips, tips);
        Assert.Equal(CombatWorld.SpecialChargePerOrder + CombatWorld.DeliveryCharge, w.SpecialCharge, 3);
        // Die Wolke bedient auch, aber ohne Bonus.
        tips = 0;
        Assert.True(w.EmptyBasket(Vector2.Zero, new Vector2(0f, -16f)));
        Assert.Equal(CustomerState.Happy, w.Customers[0].State);
        Assert.Equal(CombatWorld.CustomerTips, tips);
        // Leerer Korb: keine Lieferung.
        w.Customers.Spawn(new Vector2(0f, 3f), IceFlavor.Blueberry);
        w.Tick(Still(), new Vector2(0f, -8f), false, Dt);
        Assert.Equal(1, w.MulchDeliveries);
    }

    [Fact]
    public void Pressen_kommt_beim_Gast_an()
    {
        var host = World();
        for (int i = 0; i < Full; i++) host.OnEnemyDied(new EnemyDeath(Vector2.Zero, false, DamageSource.Ram));
        for (float t = 0f; t < CombatWorld.BaleHoldSeconds + 0.05f; t += Dt) host.Tick(Still(), new Vector2(0f, -20f), false, Dt, flavor: true);
        var guest = new CombatWorld { Vehicle = VehicleKind.LawnTractor };
        var w = new ByteWriter();
        SessionSnapshot.Write(w, 10, 9, 0, new VehicleNetState(), Parts(host));
        SessionSnapshot.Read(w.Written, out _, Parts(guest), new CombatReplica());
        Assert.True(host.BalePressing);
        Assert.True(guest.BalePressing);
    }

    [Fact]
    public void Heuballen_rollt_in_Zielrichtung_walzt_und_zerplatzt()
    {
        var w = World();
        w.AddSpecialCharge(1f);
        Assert.True(w.HayBaleReady);
        // Ziel hinten: der Traktor schießt rundum, der Ballen rollt nach hinten (+Z).
        for (int i = 0; i < 5; i++)
        {
            w.Enemies.Spawn(new Vector2(0f, 8f + i * 5f));
            w.Enemies[i].Hp = w.Enemies[i].MaxHp = 70f;
        }
        w.Enemies.Spawn(new Vector2(0f, -8f));
        w.Tick(Still(), new Vector2(0f, 20f), false, Dt, special: true);
        Assert.Equal(1, w.HayBaleShots);
        Assert.Equal(0f, w.SpecialCharge);
        Assert.Single(w.PressLaunches);
        Assert.Equal(RollKind.HayBale, w.PressLaunches[0].Kind);
        Assert.True(w.PressLaunches[0].Dir.Y > 0.99f);
        for (int i = 0; i < 200; i++) w.Tick(Still(), new Vector2(0f, 20f), false, Dt);
        Assert.Equal(1, w.Enemies.Count); // vorn steht noch einer
        Assert.True(w.Report.KillsBy(DamageSource.HayBale) >= 5);
        Assert.Contains(w.Blasts, b => b.Kind == BlastKind.HayBale);
        Assert.Contains(w.ClippingClouds, c => c.Radius > CombatWorld.HayBaleBurstRadius);
    }

    [Fact]
    public void Korb_kommt_beim_Gast_an()
    {
        var host = World();
        for (int i = 0; i < Full / 2; i++) host.OnEnemyDied(new EnemyDeath(Vector2.Zero, false, DamageSource.Ram));
        var guest = new CombatWorld { Vehicle = VehicleKind.LawnTractor };
        var w = new ByteWriter();
        SessionSnapshot.Write(w, 10, 9, 0, new VehicleNetState(), Parts(host));
        SessionSnapshot.Read(w.Written, out _, Parts(guest), new CombatReplica());
        Assert.True(host.Basket > 0.4f, $"host {host.Basket}");
        Assert.True(MathF.Abs(host.Basket - guest.Basket) < 0.01f, $"Host {host.Basket}, Gast {guest.Basket}");
    }

    internal static SessionParts Parts(CombatWorld c) => new()
    {
        Seats = new ZweiAmSteuer.Core.Input.SeatAssignment(1, 2),
        Combat = c,
        Director = new ZweiAmSteuer.Core.Run.RunDirector(),
        Draft = new ZweiAmSteuer.Core.Cards.CardDraft(),
        Special = new ZweiAmSteuer.Core.Cards.SpecialSlot(),
        Pool = CardTests.TestPool(),
    };
}
