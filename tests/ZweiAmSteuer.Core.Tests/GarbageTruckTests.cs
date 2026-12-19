using System;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Stats;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Müllwagen als zweiter Wagen (07.12.2026): Werte, Schussfeld, Mülltrennung am Förderband, Pressladung, Netz.</summary>
public class GarbageTruckTests
{
    private const float Dt = 1f / 60f;

    private static VehicleSnapshot Still(Vector2 pos = default) => new(pos, 0f, Vector2.Zero, 3.2f, false, false, false, 0f);

    private static CombatWorld World()
    {
        var w = new CombatWorld { SpawningEnabled = false, CustomersEnabled = false, Vehicle = VehicleKind.GarbageTruck };
        Vehicles.Apply(VehicleKind.GarbageTruck, w.Stats);
        w.Stats.Add(StatId.WheelCount, new StatModifier(StatModifierKind.Flat, -2f, "t")); // keine Waffelräder
        return w;
    }

    [Fact]
    public void Wagen_setzt_Schussfeld_Sonderwaffe_und_Werte()
    {
        var w = World();
        Assert.Equal(VehicleSpecialWeapon.Press, w.VehicleSpecial);
        Assert.True(w.Arc.Allows(0.5f));
        Assert.False(w.Arc.Allows(MathF.PI / 2f)); // nur nach vorn
        Assert.False(w.Arc.Allows(MathF.PI));
        Assert.False(w.CapsMatter);
        Assert.Equal(100f + Vehicles.GarbageHpBonus, w.Stats[StatId.MaxHp]);
        Assert.Equal(Vehicles.GarbageRamDamage, w.Stats[StatId.RamDamage], 3);
        Assert.Equal(Vehicles.GarbageCollisionTaken, w.Stats[StatId.CollisionDamageTaken], 3);

        // Zurück zum Eiswagen: alles wieder wie vorher.
        w.Vehicle = VehicleKind.IceCreamTruck;
        Vehicles.Apply(VehicleKind.IceCreamTruck, w.Stats);
        Assert.Equal(VehicleSpecialWeapon.IceBall, w.VehicleSpecial);
        Assert.True(w.Arc.Allows(MathF.PI));
        Assert.Equal(100f, w.Stats[StatId.MaxHp]);
    }

    [Fact]
    public void Fahrwerte_panzerhaft_und_langsam()
    {
        var g = Vehicles.Tuning(VehicleKind.GarbageTruck);
        var e = Vehicles.Tuning(VehicleKind.IceCreamTruck);
        Assert.True(g.MaxSpeed < e.MaxSpeed);
        Assert.True(g.Acceleration < e.Acceleration);
        Assert.True(g.TurnRate < e.TurnRate);
        Assert.True(g.RamWidth > e.RamWidth);
        // Panzerhaft: breitere Front und im Drift noch breiter, Rammen tut ihm weniger weh (Bot-Abgleich 07.12.2026:
        // mehr Rammschaden machte ihn deutlich stärker als den Eiswagen).
        Assert.True(g.RamWidthDrifting > e.RamWidthDrifting);
        Assert.True(Vehicles.GarbageCollisionTaken < 1f);
        Assert.True(Vehicles.GarbageHpBonus > 0f);
    }

    [Theory]
    [InlineData("muell", VehicleKind.GarbageTruck)]
    [InlineData("Müllwagen", VehicleKind.GarbageTruck)]
    [InlineData("eis", VehicleKind.IceCreamTruck)]
    [InlineData(null, VehicleKind.IceCreamTruck)]
    public void Wagen_aus_Kommandozeile(string? arg, VehicleKind kind) => Assert.Equal(kind, Vehicles.Parse(arg));

    [Fact]
    public void Wagenwahl_im_Kreis_und_aus_Byte()
    {
        Assert.Equal(VehicleKind.GarbageTruck, Vehicles.Next(VehicleKind.IceCreamTruck));
        Assert.Equal(VehicleKind.LawnTractor, Vehicles.Next(VehicleKind.GarbageTruck));
        Assert.Equal(VehicleKind.WeddingLimo, Vehicles.Next(VehicleKind.LawnTractor));
        Assert.Equal(VehicleKind.PizzaScooter, Vehicles.Next(VehicleKind.WeddingLimo));
        Assert.Equal(VehicleKind.FireEngine, Vehicles.Next(VehicleKind.PizzaScooter));
        Assert.Equal(VehicleKind.DrivingSchool, Vehicles.Next(VehicleKind.FireEngine));
        Assert.Equal(VehicleKind.IceCreamTruck, Vehicles.Next(VehicleKind.DrivingSchool));
        Assert.Equal(VehicleKind.GarbageTruck, Vehicles.FromByte(2));
        Assert.Equal(VehicleKind.IceCreamTruck, Vehicles.FromByte(99));
        Assert.Equal("VEHICLE_GARBAGE", Vehicles.NameKey(VehicleKind.GarbageTruck));
        Assert.Equal("VEHICLE_ICECREAM", Vehicles.NameKey(VehicleKind.IceCreamTruck));
    }

    [Fact]
    public void Muetzen_aendern_den_Schaden_nicht()
    {
        var w = World();
        w.Enemies.Spawn(new Vector2(0f, -8f), cap: IceFlavor.Blueberry);
        w.Enemies[0].Speed = 0f;
        w.Enemies[0].Hp = w.Enemies[0].MaxHp = 1000f;
        w.Flavor = IceFlavor.Strawberry; // falsche Farbe: beim Eiswagen nur halb
        float before = w.Enemies[0].Hp;
        for (int i = 0; i < 30 && w.Enemies[0].Hp == before; i++) w.Tick(Still(), new Vector2(0f, -8f), true, Dt);
        float dealt = before - w.Enemies[0].Hp;
        float expected = CombatWorld.SoftServeDamage * Vehicles.GarbageShotDamage;
        Assert.True(dealt >= expected * 0.99f, $"Schaden {dealt}, erwartet mindestens {expected}");
    }

    [Fact]
    public void Nahe_Kills_landen_auf_dem_Band_ferne_nicht()
    {
        var w = World();
        w.OnEnemyDied(new EnemyDeath(new Vector2(3f, 0f), false, DamageSource.SoftServe, Cap: IceFlavor.Blueberry));
        w.OnEnemyDied(new EnemyDeath(new Vector2(30f, 0f), false, DamageSource.SoftServe, Cap: IceFlavor.Blueberry));
        w.OnEnemyDied(new EnemyDeath(new Vector2(30f, 0f), false, DamageSource.Ram, Cap: IceFlavor.Pistachio)); // Rammen zählt immer
        w.OnEnemyDied(new EnemyDeath(new Vector2(1f, 0f), false, DamageSource.Press)); // Pressladung füttert sich nicht selbst
        Assert.Equal(2, w.BandCount);
        Assert.Equal(IceFlavor.Blueberry, w.Band[0]);
        Assert.Equal(IceFlavor.Pistachio, w.Band[1]);
        w.OnEnemyDied(new EnemyDeath(new Vector2(2f, 0f), true, DamageSource.SoftServe));
        Assert.Equal(2 + CombatWorld.EliteScrap, w.BandCount);
        Assert.NotEqual(IceFlavor.None, w.Band[2]); // graue Mütze bekommt eine Müllfarbe
    }

    [Fact]
    public void Eiswagen_hat_kein_Band()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.OnEnemyDied(new EnemyDeath(Vector2.Zero, false, DamageSource.Ram, Cap: IceFlavor.Blueberry));
        Assert.Equal(0, w.BandCount);
        Assert.True(w.CapsMatter);
    }

    [Fact]
    public void Band_laeuft_im_Takt_richtig_laedt_falsch_nicht()
    {
        var w = World();
        w.PushScrap(IceFlavor.Blueberry);
        w.PushScrap(IceFlavor.Pistachio);
        w.Flavor = IceFlavor.Blueberry;
        Tick(w, CombatWorld.BandInterval - 0.1f);
        Assert.Equal(2, w.BandCount); // noch nicht gefallen
        Tick(w, 0.15f);
        Assert.Equal(1, w.BandCount);
        Assert.Equal(1, w.Sorted);
        Assert.Equal(CombatWorld.PressChargePerSort, w.SpecialCharge, 4);
        Assert.Contains(true, w.SortEvents);
        Tick(w, CombatWorld.BandInterval + 0.05f); // Klappe steht noch auf Blau, Teil ist grün
        Assert.Equal(0, w.BandCount);
        Assert.Equal(1, w.WrongSorts);
        Assert.Equal(CombatWorld.PressChargePerSort, w.SpecialCharge, 4);
    }

    [Fact]
    public void Band_laeuft_ueber_wenn_voll()
    {
        var w = World();
        for (int i = 0; i < CombatWorld.BandCapacity; i++) Assert.True(w.PushScrap(IceFlavor.Pistachio));
        Assert.False(w.PushScrap(IceFlavor.Pistachio));
        Assert.Equal(1, w.BandOverflow);
    }

    [Fact]
    public void Zu_viele_Fehlwuerfe_rufen_das_Ordnungsamt()
    {
        var w = World();
        int called = 0;
        w.SortingInspector += () => called++;
        w.Flavor = IceFlavor.Strawberry;
        for (int i = 0; i < CombatWorld.WrongSortsPerInspector; i++)
        {
            w.PushScrap(IceFlavor.Blueberry);
            Tick(w, CombatWorld.BandInterval + 0.05f);
        }
        Assert.Equal(CombatWorld.WrongSortsPerInspector, w.WrongSorts);
        Assert.Equal(1, called);
        Assert.Equal(1, w.PressInspectors);
        Assert.Contains(w.Enemies.Items.ToArray(), e => e.Inspector);
    }

    [Fact]
    public void Solo_Automatik_stellt_die_Klappe_aufs_vorderste_Teil()
    {
        var w = World();
        w.AutoFlavor = true;
        w.Flavor = IceFlavor.Strawberry;
        w.PushScrap(IceFlavor.Pistachio);
        w.Tick(Still(), new Vector2(0f, -10f), false, Dt);
        Assert.Equal(IceFlavor.Pistachio, w.Flavor);
        Tick(w, CombatWorld.BandInterval + 0.05f);
        Assert.Equal(1, w.Sorted);
    }

    [Fact]
    public void Anwohner_mit_Tonne_laden_die_Pressladung()
    {
        var w = World();
        w.Customers.Spawn(new Vector2(0f, -10f), IceFlavor.Blueberry);
        w.Flavor = IceFlavor.Blueberry;
        int tips = 0;
        w.CustomerServed += t => tips += t;
        for (int i = 0; i < 60 && w.Report.OrdersServed == 0; i++) w.Tick(Still(), new Vector2(0f, -10f), true, Dt);
        Assert.Equal(1, w.Report.OrdersServed);
        Assert.True(tips > 0);
        Assert.Equal(CombatWorld.SpecialChargePerOrder, w.SpecialCharge, 4);
    }

    [Fact]
    public void Lieferstopp_laedt_und_Kills_laden_nicht_direkt()
    {
        var w = World();
        w.OnEnemyDied(new EnemyDeath(new Vector2(50f, 0f), true, DamageSource.SoftServe));
        Assert.Equal(0f, w.SpecialCharge); // Elite weit weg: kein Kill-Ladestrom wie bei der Eiskugel
        w.AddSpecialCharge(CombatWorld.SpecialChargePerDelivery);
        Assert.Equal(0.5f, w.SpecialCharge, 4);
        Assert.False(w.IceBallReady);
        w.AddSpecialCharge(CombatWorld.SpecialChargePerDelivery);
        Assert.True(w.PressReady);
        Assert.True(w.SpecialReady);
        Assert.False(w.IceBallReady);
    }

    [Fact]
    public void Pressladung_walzt_die_Gasse_vor_dem_Wagen()
    {
        var w = World();
        // Fünf in der Gasse vor dem Wagen (Front = −Z), einer seitlich daneben, einer hinter dem Wagen.
        for (int k = 0; k < 5; k++) w.Enemies.Spawn(new Vector2(k % 2 == 0 ? -0.8f : 0.8f, -6f - k * 5f));
        w.Enemies.Spawn(new Vector2(8f, -15f));
        w.Enemies.Spawn(new Vector2(0f, 10f));
        for (int i = 0; i < w.Enemies.Count; i++) w.Enemies[i].Speed = 0f;

        w.Tick(Still(), new Vector2(0f, -10f), false, Dt, special: true);
        Assert.Equal(0, w.PressShots); // nicht geladen

        w.AddSpecialCharge(1f);
        w.Tick(Still(), new Vector2(0f, -10f), false, Dt);
        w.Tick(Still(), new Vector2(30f, 0f), false, Dt, special: true); // Zielpunkt egal: der Block rollt nach vorn
        Assert.Equal(1, w.PressShots);
        Assert.Equal(0f, w.SpecialCharge);
        Assert.Single(w.PressLaunches);
        Assert.Equal(new Vector2(0f, -1f), w.PressLaunches[0].Dir);

        bool burst = false;
        for (int i = 0; i < 150; i++)
        {
            w.Tick(Still(), new Vector2(0f, -10f), false, Dt);
            burst |= w.Blasts.Exists(b => b.Kind == BlastKind.Press);
            w.Blasts.Clear();
        }
        Assert.True(burst);
        Assert.Equal(5, w.Report.KillsBy(DamageSource.Press));
        Assert.Equal(2, w.Enemies.Count);
        Assert.Equal(0, w.BandCount); // die Reste der Pressladung kommen nicht aufs Band
        Assert.Empty(w.PressBlocks.ToArray());
    }

    [Fact]
    public void Zaeher_Gegner_wird_nur_einmal_getroffen()
    {
        var w = World();
        w.Enemies.Spawn(new Vector2(0f, -10f));
        w.Enemies[0].Hp = w.Enemies[0].MaxHp = 1000f;
        w.Enemies[0].Speed = 0f;
        w.AddSpecialCharge(1f);
        w.Tick(Still(), Vector2.Zero, false, Dt, special: true);
        for (int i = 0; i < 40; i++) w.Tick(Still(), Vector2.Zero, false, Dt);
        Assert.Equal(1000f - CombatWorld.PressDamage, w.Enemies[0].Hp, 1);
    }

    [Fact]
    public void Rammbock_Nachlader_laedt_die_Pressladung_nur_teilweise()
    {
        var w = World();
        w.Stats.Add(StatId.RamReload, new StatModifier(StatModifierKind.Flat, 1f, "t"));
        for (int i = 0; i < CombatWorld.RamReloadKills; i++) w.OnEnemyDied(new EnemyDeath(new Vector2(100f, 0f), false, DamageSource.Ram));
        Assert.Equal(CombatWorld.PressChargePerRamReload, w.SpecialCharge, 4);
        Assert.False(w.PressReady);
    }

    [Fact]
    public void Band_und_Wagen_gehen_uebers_Netz()
    {
        var wr = new ByteWriter(64);
        Protocol.WriteWelcome(wr, 77u, 1, (byte)VehicleKind.GarbageTruck);
        var r = new ByteReader(wr.Written);
        r.Byte();
        r.UShort();
        var (seed, _, vehicle, _, _, _, _) = Protocol.ReadWelcome(ref r);
        Assert.Equal(77u, seed);
        Assert.Equal(VehicleKind.GarbageTruck, Vehicles.FromByte(vehicle));

        var host = Parts(World());
        host.Combat.PushScrap(IceFlavor.Blueberry);
        host.Combat.PushScrap(IceFlavor.Strawberry);
        host.Combat.Flavor = IceFlavor.Pistachio;
        for (int i = 0; i < 3; i++) Tick(host.Combat, CombatWorld.BandInterval + 0.02f); // zwei Fehlwürfe
        host.Combat.PushScrap(IceFlavor.Pistachio);
        host.Combat.PushScrap(IceFlavor.Blueberry);
        var w = new ByteWriter();
        SessionSnapshot.Write(w, 10, 9, 0, new VehicleNetState(), host);

        var guest = Parts(new CombatWorld { Vehicle = VehicleKind.GarbageTruck });
        SessionSnapshot.Read(w.Written, out _, guest, new CombatReplica());
        Assert.Equal(2, guest.Combat.BandCount);
        Assert.Equal(IceFlavor.Pistachio, guest.Combat.Band[0]);
        Assert.Equal(IceFlavor.Blueberry, guest.Combat.Band[1]);
        Assert.Equal(host.Combat.WrongSorts, guest.Combat.WrongSorts);
        Assert.Equal(host.Combat.Sorted, guest.Combat.Sorted);
        Assert.Equal(2, guest.Combat.WrongSorts);
    }

    private static SessionParts Parts(CombatWorld c) => new()
    {
        Seats = new SeatAssignment(1, 2),
        Combat = c,
        Director = new RunDirector(),
        Draft = new CardDraft(),
        Special = new SpecialSlot(),
        Pool = CardTests.TestPool(),
    };

    private static void Tick(CombatWorld w, float seconds)
    {
        for (float t = 0f; t < seconds; t += Dt) w.Tick(Still(), new Vector2(0f, -10f), false, Dt);
    }
}
