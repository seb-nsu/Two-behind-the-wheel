using System;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Stats;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Hochzeitslimousine (07.12.2026): Werte, Schussfeld hinten, Gaben, Reis, Gäste, Dosenkette, Brautstrauß.</summary>
public class WeddingLimoTests
{
    private const float Dt = 1f / 60f;

    private static VehicleSnapshot Still() => new(Vector2.Zero, 0f, Vector2.Zero, 2.1f, false, false, false, 0f);
    /// <summary>Fährt mit Tempo nach vorn (−Z), hinten liegt +Z.</summary>
    private static VehicleSnapshot Cruising(float speed = 14f) => new(Vector2.Zero, 0f, new Vector2(0f, -speed), 2.1f, false, false, false, 1f);

    private static CombatWorld World()
    {
        var w = new CombatWorld { SpawningEnabled = false, CustomersEnabled = false, Vehicle = VehicleKind.WeddingLimo };
        Vehicles.Apply(VehicleKind.WeddingLimo, w.Stats);
        w.Stats.Add(StatId.WheelCount, new StatModifier(StatModifierKind.Flat, -2f, "t"));
        return w;
    }

    [Fact]
    public void Wagen_setzt_Schussfeld_Sonderwaffe_und_Werte()
    {
        var w = World();
        Assert.True(w.IsLimo);
        Assert.Equal(VehicleSpecialWeapon.Bouquet, w.VehicleSpecial);
        Assert.True(w.Arc.Allows(MathF.PI));
        Assert.True(w.Arc.Allows(MathF.PI - 1.2f));
        Assert.False(w.Arc.Allows(0f)); // nicht nach vorn
        Assert.False(w.Arc.Allows(MathF.PI / 2f));
        Assert.False(w.CapsMatter);
        Assert.False(w.HasChime);
        Assert.Equal(100f + Vehicles.LimoHpBonus, w.Stats[StatId.MaxHp]);
        Assert.Equal(Vehicles.LimoRamDamage, w.Stats[StatId.RamDamage], 3);
        Assert.True(Vehicles.CollisionTaken(VehicleKind.WeddingLimo) < 1f, "schwere Karosse");
        var l = Vehicles.Tuning(VehicleKind.WeddingLimo);
        var e = Vehicles.Tuning(VehicleKind.IceCreamTruck);
        Assert.True(l.MaxSpeed > e.MaxSpeed);
        Assert.True(l.TurnRate < e.TurnRate);
        Assert.True(l.FullTurnSpeed > e.FullTurnSpeed);
        Assert.True(l.Grip < e.Grip);
        Assert.Equal(VehicleKind.WeddingLimo, Vehicles.Parse("Limousine"));
        Assert.Equal("limo", Vehicles.Slug(VehicleKind.WeddingLimo));
        Assert.Equal("VEHICLE_LIMO", Vehicles.NameKey(VehicleKind.WeddingLimo));
    }

    [Fact]
    public void Nach_vorn_fliegt_nichts()
    {
        var w = World();
        for (int i = 0; i < 10; i++) w.Tick(Still(), new Vector2(0f, -10f), true, Dt);
        Assert.Equal(0, w.Projectiles.Count);
        Assert.True(w.ShotsBlockedByArc > 0);
        for (int i = 0; i < 10; i++) w.Tick(Still(), new Vector2(0f, 10f), true, Dt);
        Assert.True(w.Projectiles.Count > 0);
    }

    [Fact]
    public void Reis_laesst_ausrutschen_Rosen_nicht()
    {
        var w = World();
        w.Enemies.Spawn(new Vector2(0f, 6f));
        w.Enemies[0].Speed = 0f;
        w.Enemies[0].Hp = w.Enemies[0].MaxHp = 1000f;
        w.Flavor = CombatWorld.RiceGift;
        for (int i = 0; i < 30 && w.Enemies[0].SlowTimer <= 0f; i++) w.Tick(Still(), new Vector2(0f, 6f), true, Dt);
        float rice = w.Enemies[0].SlowTimer;
        Assert.True(MathF.Abs(w.Enemies[0].Knock.X) > 1f, "Reis schubst zur Seite");

        var w2 = World();
        w2.Enemies.Spawn(new Vector2(0f, 6f));
        w2.Enemies[0].Speed = 0f;
        w2.Enemies[0].Hp = w2.Enemies[0].MaxHp = 1000f;
        w2.Flavor = IceFlavor.Strawberry;
        for (int i = 0; i < 30 && w2.Enemies[0].SlowTimer <= 0f; i++) w2.Tick(Still(), new Vector2(0f, 6f), true, Dt);
        Assert.True(rice > w2.Enemies[0].SlowTimer * 2f, $"Reis {rice}, Rosen {w2.Enemies[0].SlowTimer}");
    }

    [Fact]
    public void Gast_will_seine_Gabe_und_laedt_den_Strauss_mehr()
    {
        var w = World();
        w.Customers.Spawn(new Vector2(0f, 6f), IceFlavor.Blueberry);
        w.Flavor = IceFlavor.Blueberry;
        for (int i = 0; i < 30 && w.Customers[0].State == CustomerState.Waiting; i++) w.Tick(Still(), new Vector2(0f, 6f), true, Dt);
        Assert.Equal(CustomerState.Happy, w.Customers[0].State);
        Assert.Equal(1, w.GuestsServed);
        Assert.Equal(CombatWorld.SpecialChargePerOrder + CombatWorld.BouquetChargePerGuest, w.SpecialCharge, 3);
    }

    [Fact]
    public void Solo_waehlt_die_Gabe_des_Gasts_sonst_Reis()
    {
        var w = World();
        w.AutoFlavor = true;
        w.Flavor = IceFlavor.Strawberry;
        w.Tick(Still(), new Vector2(0f, 10f), false, Dt);
        Assert.Equal(CombatWorld.RiceGift, w.Flavor);
        w.Customers.Spawn(new Vector2(0f, 10f), IceFlavor.Blueberry);
        w.Tick(Still(), new Vector2(0f, 10f), false, Dt);
        Assert.Equal(IceFlavor.Blueberry, w.Flavor);
    }

    [Fact]
    public void Dosenkette_trifft_nur_hinter_dem_Heck_und_nur_mit_Tempo()
    {
        var w = World();
        w.Enemies.Spawn(new Vector2(0f, 4.5f)); // hinten
        w.Enemies.Spawn(new Vector2(0f, -4.5f)); // vorn
        w.Enemies[0].Speed = w.Enemies[1].Speed = 0f;
        float hp = w.Enemies[0].Hp;
        w.Tick(Still(), new Vector2(0f, -10f), false, Dt);
        Assert.Equal(hp, w.Enemies[0].Hp);
        for (int i = 0; i < 60; i++) w.Tick(Cruising(), new Vector2(0f, -10f), false, Dt);
        Assert.Equal(1, w.Enemies.Count);
        Assert.True(w.Enemies[0].Pos.Y < 0f); // der vordere lebt
        Assert.Equal(1, w.CansKills);
        Assert.Equal(CombatWorld.BouquetChargePerCansKill, w.SpecialCharge, 4);
    }

    [Fact]
    public void Brautstrauss_zieht_zusammen_und_haelt_fest()
    {
        var w = World();
        w.AddSpecialCharge(1f);
        Assert.True(w.BouquetReady);
        for (int i = 0; i < 6; i++)
        {
            w.Enemies.Spawn(new Vector2(-6f + i * 2.4f, 18f));
            w.Enemies[i].Hp = w.Enemies[i].MaxHp = 500f;
        }
        w.Tick(Still(), new Vector2(0f, 18f), false, Dt, special: true);
        Assert.Equal(1, w.BouquetShots);
        Assert.Single(w.BouquetLaunches);
        Assert.Equal(0f, w.SpecialCharge);
        for (int i = 0; i < 50; i++) w.Tick(Still(), new Vector2(0f, 18f), false, Dt);
        Assert.Contains(w.Blasts, b => b.Kind == BlastKind.Bouquet);
        for (int i = 0; i < w.Enemies.Count; i++)
        {
            Assert.True(w.Enemies[i].StunTimer > 2f);
            Assert.True(w.Enemies[i].Hp < 500f);
        }
    }

    [Fact]
    public void Strauss_nach_vorn_landet_hinter_dem_Heck()
    {
        var w = World();
        w.AddSpecialCharge(1f);
        w.Tick(Still(), new Vector2(0f, -15f), false, Dt, special: true);
        Assert.True(w.LastBouquetTarget.Y > 10f);
    }

    [Fact]
    public void Brautstrauss_wirft_hoechstens_bis_zur_Reichweite()
    {
        var w = World();
        w.AddSpecialCharge(1f);
        w.Tick(Still(), new Vector2(0f, 80f), false, Dt, special: true);
        Assert.Equal(CombatWorld.BouquetRange, w.LastBouquetTarget.Length(), 2);
    }
}
