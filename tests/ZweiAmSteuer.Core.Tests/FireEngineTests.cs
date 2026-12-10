using System;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Stats;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Feuerwehr-Oldtimer (08.12.2026): Werte, Schussfeld, Wasserdruck, Pumpen im Takt, Lauben löschen, Feuer-Zwerge, Schaum.</summary>
public class FireEngineTests
{
    private const float Dt = 1f / 60f;

    private static VehicleSnapshot Still() => new(Vector2.Zero, 0f, Vector2.Zero, 2.8f, false, false, false, 0f);

    private static CombatWorld World()
    {
        var w = new CombatWorld { SpawningEnabled = false, CustomersEnabled = false, Vehicle = VehicleKind.FireEngine };
        Vehicles.Apply(VehicleKind.FireEngine, w.Stats);
        w.Stats.Add(StatId.WheelCount, new StatModifier(StatModifierKind.Flat, -2f, "t"));
        return w;
    }

    [Fact]
    public void Wagen_setzt_Schussfeld_Sonderwaffe_und_Werte()
    {
        var w = World();
        Assert.True(w.IsFireEngine);
        Assert.Equal(VehicleSpecialWeapon.Foam, w.VehicleSpecial);
        Assert.True(w.Arc.Allows(0f));
        Assert.True(w.Arc.Allows(MathF.PI / 2f));
        Assert.False(w.Arc.Allows(MathF.PI)); // hinten die Leiter
        Assert.False(w.CapsMatter);
        Assert.False(w.HasChime);
        Assert.Equal(100f + Vehicles.FireHpBonus, w.Stats[StatId.MaxHp]);
        var f = Vehicles.Tuning(VehicleKind.FireEngine);
        var e = Vehicles.Tuning(VehicleKind.IceCreamTruck);
        Assert.True(f.BrakeDeceleration > e.BrakeDeceleration * 1.5f, "starke Bremse");
        Assert.Equal(e.MaxSpeed, f.MaxSpeed);
        Assert.Equal(VehicleKind.FireEngine, Vehicles.Parse("feuerwehr"));
        Assert.Equal(VehicleKind.FireEngine, Vehicles.FromByte(6));
        Assert.Equal("feuerwehr", Vehicles.Slug(VehicleKind.FireEngine));
        Assert.Equal("VEHICLE_FIRE", Vehicles.NameKey(VehicleKind.FireEngine));
    }

    [Fact]
    public void Wasserstrahl_schiebt_weit_und_kostet_Druck()
    {
        var w = World();
        w.Enemies.Spawn(new Vector2(0f, -8f));
        w.Enemies[0].Speed = 0f;
        w.Enemies[0].Hp = w.Enemies[0].MaxHp = 1000f;
        for (int i = 0; i < 30 && w.Enemies[0].Hp >= 1000f; i++) w.Tick(Still(), new Vector2(0f, -8f), true, Dt);
        Assert.True(w.Enemies[0].Hp < 1000f);
        Assert.True(w.WaterPressure < 1f);
        Assert.True(w.Report.KillsBy(DamageSource.Water) == 0);
        // Rückstoß deutlich stärker als beim Softeis (2)
        Assert.True(w.Enemies[0].Knock.Length() > 3f, $"Schub {w.Enemies[0].Knock.Length()}");
    }

    [Fact]
    public void Ohne_Druck_nur_ein_Rinnsal()
    {
        var full = World();
        var empty = World();
        empty.SetWaterPressure(0f);
        foreach (var w in new[] { full, empty })
        {
            w.Enemies.Spawn(new Vector2(0f, -8f));
            w.Enemies[0].Speed = 0f;
            w.Enemies[0].Hp = w.Enemies[0].MaxHp = 1000f;
            for (int i = 0; i < 30 && w.Enemies[0].Hp >= 1000f; i++) w.Tick(Still(), new Vector2(0f, -8f), true, Dt);
        }
        float hitFull = 1000f - full.Enemies[0].Hp, hitEmpty = 1000f - empty.Enemies[0].Hp;
        Assert.Equal(CombatWorld.WaterMinJet, hitEmpty / hitFull, 2);
    }

    [Fact]
    public void Pumpen_im_Takt_bringt_mehr()
    {
        var beat = World();
        var hectic = World();
        beat.SetWaterPressure(0f);
        hectic.SetWaterPressure(0f);
        // im Takt: alle 0,5 s; hektisch: alle 0,1 s, gleich viele Stöße
        for (int k = 0; k < 4; k++)
        {
            beat.Tick(Still(), Vector2.Zero, false, Dt, flavor: true);
            for (int i = 0; i < 29; i++) beat.Tick(Still(), Vector2.Zero, false, Dt);
            hectic.Tick(Still(), Vector2.Zero, false, Dt, flavor: true);
            for (int i = 0; i < 5; i++) hectic.Tick(Still(), Vector2.Zero, false, Dt);
        }
        Assert.Equal(3, beat.PumpsInBeat);
        Assert.Equal(0, hectic.PumpsInBeat);
        Assert.True(beat.WaterPressure > hectic.WaterPressure * 2f, $"Takt {beat.WaterPressure}, hektisch {hectic.WaterPressure}");
    }

    [Fact]
    public void Solo_pumpt_von_selbst_bis_drei_Viertel()
    {
        var w = World();
        w.AutoFlavor = true;
        w.SetWaterPressure(0f);
        for (int i = 0; i < 60 * 12; i++) w.Tick(Still(), Vector2.Zero, false, Dt);
        Assert.InRange(w.WaterPressure, CombatWorld.AutoPumpUntil, CombatWorld.AutoPumpUntil + CombatWorld.AutoPumpAmount + 0.01f);
    }

    [Fact]
    public void Solo_springen_halb_so_viele_Feuer_Zwerge_aus_der_Laube()
    {
        int Gnomes(bool solo)
        {
            var w = World();
            w.AutoFlavor = solo;
            w.SpawningEnabled = true;
            w.Customers.Spawn(new Vector2(0f, -30f), IceFlavor.Strawberry, CombatWorld.FirePatience);
            for (int i = 0; i < 60 * 30; i++) w.Tick(Still(), Vector2.Zero, false, Dt);
            return w.FireGnomes;
        }
        Assert.Equal(CombatWorld.FireGnomeInterval * 2f, CombatWorld.SoloFireGnomeInterval);
        int duo = Gnomes(false), solo = Gnomes(true);
        Assert.True(duo >= 4, $"zu zweit {duo}");
        Assert.InRange(solo, duo / 2 - 1, duo / 2 + 1);
    }

    [Fact]
    public void Rammbuegel_und_dickes_Blech()
    {
        var w = World();
        Assert.Equal(Vehicles.FireRamDamage, w.Stats[StatId.RamDamage], 3);
        Assert.Equal(Vehicles.FireCollisionTaken, w.Stats[StatId.CollisionDamageTaken], 3);
        Assert.True(Vehicles.RamDamage(VehicleKind.FireEngine) > 1f);
    }

    [Fact]
    public void Brennende_Laube_spuckt_Feuer_Zwerge_und_Wasser_loescht()
    {
        var w = World();
        w.SpawningEnabled = true; // Feuer-Zwerge brauchen Spawn
        w.Customers.Spawn(new Vector2(0f, -10f), IceFlavor.Strawberry, CombatWorld.FirePatience);
        bool seen = false;
        for (int i = 0; i < 60 * 5; i++)
        {
            w.Tick(Still(), Vector2.Zero, false, Dt);
            foreach (var e in w.Enemies.Items) seen |= e.Type == EnemyArchetype.Kamikaze;
        }
        Assert.True(w.FireGnomes >= 1);
        Assert.True(seen, "Feuer-Zwerg ist ein Böller-Zwerg");

        var x = World();
        int tips = 0;
        x.CustomerServed += t => tips += t;
        x.Customers.Spawn(new Vector2(0f, -10f), IceFlavor.Strawberry, CombatWorld.FirePatience);
        for (int i = 0; i < 60 * 4 && x.Customers[0].State == CustomerState.Waiting; i++)
        {
            x.SetWaterPressure(1f);
            x.Tick(Still(), new Vector2(0f, -10f), true, Dt);
        }
        Assert.Equal(CustomerState.Happy, x.Customers[0].State);
        Assert.Equal(1, x.FiresOut);
        Assert.Equal(CombatWorld.CustomerTips, tips);
        Assert.Equal(CombatWorld.SpecialChargePerOrder + CombatWorld.FoamChargePerFire, x.SpecialCharge, 3);
    }

    [Fact]
    public void Abgebrannte_Laube_zaehlt_als_verpasst()
    {
        var w = World();
        w.Customers.Spawn(new Vector2(0f, -10f), IceFlavor.Strawberry, 1f);
        for (int i = 0; i < 90; i++) w.Tick(Still(), Vector2.Zero, false, Dt);
        Assert.Equal(1, w.Report.OrdersMissed);
    }

    [Fact]
    public void Schaum_schiebt_bremst_und_loescht_im_Kegel()
    {
        var w = World();
        w.Enemies.Spawn(new Vector2(0f, -6f));
        w.Enemies.Spawn(new Vector2(0f, 6f)); // hinter dem Wagen: nicht im Kegel
        for (int k = 0; k < 2; k++) { w.Enemies[k].Speed = 0f; w.Enemies[k].Hp = w.Enemies[k].MaxHp = 1000f; }
        w.Customers.Spawn(new Vector2(2f, -10f), IceFlavor.Strawberry, CombatWorld.FirePatience);
        w.SetWaterPressure(0.1f);
        w.AddSpecialCharge(1f);
        Assert.True(w.FoamReady);
        w.Tick(Still(), new Vector2(0f, -10f), false, Dt, special: true);
        Assert.Equal(1, w.FoamShots);
        Assert.Equal(1f, w.WaterPressure);
        Assert.Equal(CustomerState.Happy, w.Customers[0].State);
        var front = w.Enemies.Items.ToArray();
        Assert.Contains(front, e => e.SlowTimer >= CombatWorld.FoamSlipSeconds - 0.1f && e.Hp < 1000f);
        Assert.Contains(front, e => e.Hp >= 1000f);
    }
}
