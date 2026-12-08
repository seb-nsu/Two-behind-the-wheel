using System;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Stats;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Pizza-Roller (08.12.2026): Werte, Schussfeld rechts, Ofen, Lieferung als Frisbee, heiß/kalt, Familienpizza.</summary>
public class PizzaScooterTests
{
    private const float Dt = 1f / 60f;

    /// <summary>Steht, Nase nach −Z; rechts (Beiwagen) liegt +X.</summary>
    private static VehicleSnapshot Still() => new(Vector2.Zero, 0f, Vector2.Zero, 1.8f, false, false, false, 0f);

    private static CombatWorld World()
    {
        var w = new CombatWorld { SpawningEnabled = false, CustomersEnabled = false, Vehicle = VehicleKind.PizzaScooter };
        Vehicles.Apply(VehicleKind.PizzaScooter, w.Stats);
        w.Stats.Add(StatId.WheelCount, new StatModifier(StatModifierKind.Flat, -2f, "t"));
        return w;
    }

    private static void Press(CombatWorld w, Vector2 aim, bool special = false)
    {
        w.Tick(Still(), aim, false, Dt, special, flavor: !special);
        w.Tick(Still(), aim, false, Dt);
    }

    [Fact]
    public void Wagen_setzt_Schussfeld_Sonderwaffe_und_Werte()
    {
        var w = World();
        Assert.True(w.IsPizza);
        Assert.Equal(VehicleSpecialWeapon.FamilyPizza, w.VehicleSpecial);
        Assert.True(w.Arc.Allows(-MathF.PI / 2f)); // rechts
        Assert.True(w.Arc.Allows(-MathF.PI / 2f + 1.1f));
        Assert.False(w.Arc.Allows(0f)); // nicht nach vorn
        Assert.False(w.Arc.Allows(MathF.PI / 2f)); // nicht nach links
        Assert.False(w.Arc.Allows(MathF.PI));
        Assert.False(w.CapsMatter);
        Assert.False(w.HasChime);
        Assert.Equal(100f + Vehicles.PizzaHpBonus, w.Stats[StatId.MaxHp]);
        Assert.True(w.Stats[StatId.SoftServeDamage] > 1f, "Peperoni treffen kräftig");
        var p = Vehicles.Tuning(VehicleKind.PizzaScooter);
        var e = Vehicles.Tuning(VehicleKind.IceCreamTruck);
        Assert.True(p.MaxSpeed > Vehicles.Tuning(VehicleKind.WeddingLimo).MaxSpeed, "schnellster Wagen");
        Assert.True(p.Acceleration > e.Acceleration);
        Assert.True(p.Grip < e.Grip, "kippt leicht: wenig Haftung");
        Assert.Equal(VehicleKind.PizzaScooter, Vehicles.Parse("Pizza"));
        Assert.Equal(VehicleKind.PizzaScooter, Vehicles.FromByte(5));
        Assert.Equal("pizza", Vehicles.Slug(VehicleKind.PizzaScooter));
        Assert.Equal("VEHICLE_PIZZA", Vehicles.NameKey(VehicleKind.PizzaScooter));
        Assert.Contains(VehicleKind.PizzaScooter, Vehicles.Playable);
    }

    [Fact]
    public void Hauptschuss_nur_zur_Seite()
    {
        var w = World();
        for (int i = 0; i < 10; i++) w.Tick(Still(), new Vector2(0f, -10f), true, Dt);
        Assert.Equal(0, w.Projectiles.Count);
        for (int i = 0; i < 10; i++) w.Tick(Still(), new Vector2(-10f, 0f), true, Dt);
        Assert.Equal(0, w.Projectiles.Count);
        for (int i = 0; i < 10; i++) w.Tick(Still(), new Vector2(10f, 0f), true, Dt);
        Assert.True(w.Projectiles.Count > 0);
    }

    [Fact]
    public void Ofen_backt_bis_voll_und_Pizzen_kuehlen_ab()
    {
        var w = World();
        Assert.Equal(0, w.OvenCount);
        int ticks = (int)(CombatWorld.OvenBakeSeconds * 60f) + 2;
        for (int i = 0; i < ticks; i++) w.Tick(Still(), Vector2.Zero, false, Dt);
        Assert.Equal(1, w.OvenCount);
        Assert.True(w.OvenHeat > 0.95f);
        for (int i = 0; i < ticks * 4; i++) w.Tick(Still(), Vector2.Zero, false, Dt);
        Assert.Equal(CombatWorld.OvenCapacity, w.OvenCount);
        Assert.True(w.OvenHeat < 0.7f, $"älteste kühlt ab: {w.OvenHeat}");
        Assert.Equal(0f, w.OvenBake);
    }

    [Fact]
    public void Heisse_Pizza_bedient_Besteller_mit_Bonus()
    {
        var w = World();
        int tips = 0;
        w.CustomerServed += t => tips += t;
        w.FillOven(1f);
        w.Customers.Spawn(new Vector2(12f, 0f), IceFlavor.Strawberry);
        Press(w, new Vector2(12f, 0f));
        Assert.Equal(CombatWorld.OvenCapacity - 1, w.OvenCount);
        for (int i = 0; i < 60 && w.Customers[0].State == CustomerState.Waiting; i++) w.Tick(Still(), Vector2.Zero, false, Dt);
        Assert.Equal(CustomerState.Happy, w.Customers[0].State);
        Assert.Equal(1, w.PizzasHot);
        Assert.Equal(CombatWorld.CustomerTips + CombatWorld.PizzaHotTips, tips);
        Assert.Equal(CombatWorld.SpecialChargePerOrder + CombatWorld.PizzaHotCharge, w.SpecialCharge, 3);
    }

    [Fact]
    public void Kalte_Pizza_bedient_ohne_Bonus()
    {
        var w = World();
        int tips = 0;
        w.CustomerServed += t => tips += t;
        w.FillOven(0.2f);
        w.Customers.Spawn(new Vector2(12f, 0f), IceFlavor.Blueberry);
        Press(w, new Vector2(12f, 0f));
        for (int i = 0; i < 60 && w.Customers[0].State == CustomerState.Waiting; i++) w.Tick(Still(), Vector2.Zero, false, Dt);
        Assert.Equal(CustomerState.Happy, w.Customers[0].State);
        Assert.Equal(1, w.PizzasCold);
        Assert.Equal(CombatWorld.CustomerTips, tips);
    }

    [Fact]
    public void Peperoni_bedient_nicht_und_Pizza_nicht_nach_links()
    {
        var w = World();
        w.Customers.Spawn(new Vector2(10f, 0f), IceFlavor.Strawberry);
        for (int i = 0; i < 40; i++) w.Tick(Still(), new Vector2(10f, 0f), true, Dt);
        Assert.Equal(CustomerState.Waiting, w.Customers[0].State);

        w.FillOven();
        Assert.False(w.ThrowPizza(Still(), new Vector2(-10f, 0f)));
        Assert.Equal(CombatWorld.OvenCapacity, w.OvenCount);
    }

    [Fact]
    public void Gegner_fangen_die_Pizza_ab()
    {
        var w = World();
        w.FillOven();
        w.Enemies.Spawn(new Vector2(5f, 0f));
        w.Enemies[0].Speed = 0f;
        w.Enemies[0].Hp = w.Enemies[0].MaxHp = 1000f;
        w.Customers.Spawn(new Vector2(12f, 0f), IceFlavor.Strawberry);
        Press(w, new Vector2(12f, 0f));
        for (int i = 0; i < 60; i++) w.Tick(Still(), Vector2.Zero, false, Dt);
        Assert.Equal(CustomerState.Waiting, w.Customers[0].State);
        Assert.True(w.Enemies[0].Hp < 1000f - CombatWorld.PizzaDamage * 0.9f);
    }

    [Fact]
    public void Solo_wirft_von_selbst_zum_Besteller()
    {
        var w = World();
        w.AutoFlavor = true;
        w.FillOven();
        w.Customers.Spawn(new Vector2(14f, 2f), IceFlavor.Strawberry);
        for (int i = 0; i < 90 && w.Customers[0].State == CustomerState.Waiting; i++) w.Tick(Still(), new Vector2(0f, -10f), false, Dt);
        Assert.Equal(CustomerState.Happy, w.Customers[0].State);
    }

    [Fact]
    public void Familienpizza_prallt_von_Gegner_zu_Gegner()
    {
        var w = World();
        for (int k = 0; k < 8; k++)
        {
            w.Enemies.Spawn(new Vector2(6f + k * 3f, (k % 2) * 2f));
            w.Enemies[k].Speed = 0f;
        }
        w.AddSpecialCharge(1f);
        Assert.True(w.FamilyPizzaReady);
        Press(w, new Vector2(6f, 0f), special: true);
        Assert.Equal(1, w.FamilyPizzaShots);
        Assert.Equal(0f, w.SpecialCharge);
        for (int i = 0; i < 240; i++) w.Tick(Still(), Vector2.Zero, false, Dt);
        Assert.True(w.FamilyPizzaHits >= 6, $"Treffer {w.FamilyPizzaHits}");
        Assert.True(w.Report.KillsBy(DamageSource.FamilyPizza) >= 6);
    }

    [Fact]
    public void Familienpizza_nach_vorn_fliegt_nach_rechts()
    {
        var w = World();
        w.Enemies.Spawn(new Vector2(8f, 0f));
        w.Enemies[0].Speed = 0f;
        w.AddSpecialCharge(1f);
        Press(w, new Vector2(0f, -20f), special: true);
        for (int i = 0; i < 60; i++) w.Tick(Still(), Vector2.Zero, false, Dt);
        Assert.Equal(1, w.FamilyPizzaHits);
    }
}
