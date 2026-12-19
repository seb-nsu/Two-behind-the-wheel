using System;
using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Stats;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Feuerwehr-Oldtimer (08.12.2026): Werte, Schussfeld, Wasserdruck, Düsen (19.12.), Lauben löschen, Feuer-Zwerge, Schaum.</summary>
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
    public void Taste_wechselt_Duese_im_Kreis()
    {
        var w = World();
        Assert.Equal(WaterNozzle.Wide, w.Nozzle);
        w.Tick(Still(), Vector2.Zero, false, Dt, flavor: true);
        Assert.Equal(WaterNozzle.Focused, w.Nozzle);
        w.Tick(Still(), Vector2.Zero, false, Dt, flavor: false);
        w.Tick(Still(), Vector2.Zero, false, Dt, flavor: true);
        Assert.Equal(WaterNozzle.Surge, w.Nozzle);
        w.Tick(Still(), Vector2.Zero, false, Dt, flavor: true); // gehalten: kein zweiter Wechsel
        Assert.Equal(WaterNozzle.Surge, w.Nozzle);
        w.Tick(Still(), Vector2.Zero, false, Dt, flavor: false);
        w.Tick(Still(), Vector2.Zero, false, Dt, flavor: true);
        Assert.Equal(WaterNozzle.Wide, w.Nozzle);
        Assert.Equal(3, w.NozzleSwitches);
    }

    [Fact]
    public void Druck_fuellt_sich_von_selbst_mit_Stoss_Duese_schneller()
    {
        var normal = World();
        var surge = World();
        surge.SetNozzle(WaterNozzle.Surge);
        foreach (var w in new[] { normal, surge })
        {
            w.SetWaterPressure(0f);
            for (int i = 0; i < 60 * 2; i++) w.Tick(Still(), Vector2.Zero, false, Dt);
        }
        Assert.Equal(CombatWorld.PressureRefill * 2f, normal.WaterPressure, 2);
        Assert.Equal(CombatWorld.PressureRefill * CombatWorld.SurgeRefillFactor * 2f, surge.WaterPressure, 2);
    }

    /// <summary>Ein unbeweglicher Gegner 8 m vor dem Wagen, eine Sekunde Dauerfeuer mit der Düse: Schaden und Schub.</summary>
    private static (float Damage, float Push) OneSecond(WaterNozzle nozzle, float distance = 8f)
    {
        var w = World();
        w.SetNozzle(nozzle);
        w.Enemies.Spawn(new Vector2(0f, -distance));
        w.Enemies[0].Speed = 0f;
        w.Enemies[0].Hp = w.Enemies[0].MaxHp = 1000f;
        float push = 0f;
        for (int i = 0; i < 60; i++)
        {
            w.Tick(Still(), new Vector2(0f, -distance), true, Dt);
            push = MathF.Max(push, w.Enemies[0].Knock.Length());
            w.Enemies[0].Pos = new Vector2(0f, -distance);
        }
        return (1000f - w.Enemies[0].Hp, push);
    }

    [Fact]
    public void Gebuendelt_trifft_haerter_breit_schiebt_mehr()
    {
        var wide = OneSecond(WaterNozzle.Wide);
        var focused = OneSecond(WaterNozzle.Focused);
        Assert.True(focused.Damage > wide.Damage * 2.5f, $"gebündelt {focused.Damage}, breit {wide.Damage}");
        Assert.True(wide.Push > focused.Push * 2f, $"Schub breit {wide.Push}, gebündelt {focused.Push}");
    }

    [Fact]
    public void Breit_trifft_drei_Gegner_nebeneinander()
    {
        var w = World();
        for (int k = -1; k <= 1; k++)
        {
            w.Enemies.Spawn(new Vector2(MathF.Sin(k * CombatWorld.WideSpread) * 6f, -MathF.Cos(k * CombatWorld.WideSpread) * 6f));
            w.Enemies[k + 1].Speed = 0f;
            w.Enemies[k + 1].Hp = w.Enemies[k + 1].MaxHp = 1000f;
        }
        for (int i = 0; i < 30; i++) w.Tick(Still(), new Vector2(0f, -6f), true, Dt);
        Assert.All(w.Enemies.Items.ToArray(), e => Assert.True(e.Hp < 1000f));
        Assert.True(w.WideShots >= 1);
    }

    [Fact]
    public void Gebuendelt_reicht_weiter()
    {
        // knapp über der Reichweite des breiten Fächers, gut in der des gebündelten Strahls
        float d = CombatWorld.SoftServeSpeed * 0.8f * 1.2f + 1.5f;
        Assert.Equal(0f, OneSecond(WaterNozzle.Wide, d).Damage);
        Assert.True(OneSecond(WaterNozzle.Focused, d).Damage > 0f);
    }

    [Fact]
    public void Stoss_braucht_halben_Druck_und_verbraucht_alles()
    {
        var w = World();
        w.SetNozzle(WaterNozzle.Surge);
        w.SetWaterPressure(0.3f);
        w.Enemies.Spawn(new Vector2(0f, -5f));
        w.Enemies.Spawn(new Vector2(1.5f, -6f));
        w.Enemies.Spawn(new Vector2(0f, 6f)); // hinten: nicht im Kegel
        for (int k = 0; k < 3; k++) { w.Enemies[k].Speed = 0f; w.Enemies[k].Hp = w.Enemies[k].MaxHp = 1000f; }
        w.Tick(Still(), new Vector2(0f, -6f), true, Dt);
        Assert.Equal(0, w.Surges);
        Assert.Equal(0, w.Projectiles.Count); // Stoß-Düse spritzt nicht
        int ticks = 0;
        while (w.Surges == 0 && ticks++ < 600) w.Tick(Still(), new Vector2(0f, -6f), true, Dt);
        Assert.Equal(1, w.Surges);
        Assert.True(w.WaterPressure < 0.01f);
        var hit = w.Enemies.Items.ToArray();
        Assert.Equal(2, hit.Count(e => e.Hp < 1000f));
        Assert.Contains(hit, e => e.Knock.Length() > 5f && e.StunTimer > 0f);
    }

    [Fact]
    public void Voller_Stoss_ist_staerker_als_halber()
    {
        float Hit(float pressure)
        {
            var w = World();
            w.Enemies.Spawn(new Vector2(0f, -4f));
            w.Enemies[0].Hp = w.Enemies[0].MaxHp = 1000f;
            w.Enemies.RebuildGrid();
            w.WaterSurge(Vector2.Zero, new Vector2(0f, -1f), pressure);
            return 1000f - w.Enemies[0].Hp;
        }
        Assert.Equal(2f, Hit(1f) / Hit(0.5f), 2);
    }

    [Fact]
    public void Gebuendelt_loescht_schneller_als_breit()
    {
        int TicksToDouse(WaterNozzle n)
        {
            var w = World();
            w.SetNozzle(n);
            w.Customers.Spawn(new Vector2(0f, -10f), IceFlavor.Strawberry, CombatWorld.FirePatience);
            int t = 0;
            for (; t < 60 * 10 && w.Customers[0].State == CustomerState.Waiting; t++)
            {
                w.SetWaterPressure(1f);
                w.Tick(Still(), new Vector2(0f, -10f), true, Dt);
            }
            return t;
        }
        int wide = TicksToDouse(WaterNozzle.Wide), focused = TicksToDouse(WaterNozzle.Focused);
        Assert.True(focused * 2 < wide, $"gebündelt {focused}, breit {wide}");
    }

    [Fact]
    public void Stoss_loescht_Laube_ein_gutes_Stueck()
    {
        var w = World();
        w.Customers.Spawn(new Vector2(0f, -6f), IceFlavor.Strawberry, CombatWorld.FirePatience);
        w.WaterSurge(Vector2.Zero, new Vector2(0f, -1f), 1f);
        Assert.Equal(CombatWorld.SurgeDouse, w.DousedOf(w.Customers[0].Id), 2);
        w.WaterSurge(Vector2.Zero, new Vector2(0f, -1f), 1f);
        Assert.Equal(CustomerState.Happy, w.Customers[0].State);
    }

    [Fact]
    public void Solo_waehlt_die_Duese_nach_Lage()
    {
        var w = World();
        w.AutoFlavor = true;
        // Laube in Reichweite vorn: gebündelt
        w.Customers.Spawn(new Vector2(0f, -12f), IceFlavor.Strawberry, CombatWorld.FirePatience);
        w.Tick(Still(), Vector2.Zero, false, Dt);
        Assert.Equal(WaterNozzle.Focused, w.Nozzle);
        // Laube weg, Pulk ringsum bei vollem Druck: Stoß
        var x = World();
        x.AutoFlavor = true;
        for (int k = 0; k < 6; k++)
        {
            x.Enemies.Spawn(new Vector2(MathF.Cos(k) * 4f, MathF.Sin(k) * 4f));
            x.Enemies[k].Speed = 0f;
        }
        x.Tick(Still(), Vector2.Zero, false, Dt);
        Assert.Equal(WaterNozzle.Surge, x.Nozzle);
        // Nichts los: breit
        var y = World();
        y.AutoFlavor = true;
        y.SetNozzle(WaterNozzle.Focused);
        y.Tick(Still(), Vector2.Zero, false, Dt);
        Assert.Equal(WaterNozzle.Wide, y.Nozzle);
    }

    [Fact]
    public void Hof_kennt_die_Duesen_schon()
    {
        var w = World();
        w.PracticeTick(Still(), Vector2.Zero, false, Dt, flavorButton: true);
        Assert.Equal(WaterNozzle.Focused, w.Nozzle);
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

    [Fact]
    public void Duese_kommt_beim_Gast_an()
    {
        var host = World();
        host.SetNozzle(WaterNozzle.Surge);
        host.SetWaterPressure(0.6f);
        var guest = new CombatWorld { Vehicle = VehicleKind.FireEngine };
        var w = new ByteWriter();
        SessionSnapshot.Write(w, 10, 9, 0, new VehicleNetState(), TractorTests.Parts(host));
        SessionSnapshot.Read(w.Written, out _, TractorTests.Parts(guest), new CombatReplica());
        Assert.Equal(WaterNozzle.Surge, guest.Nozzle);
        Assert.Equal(0.6f, guest.WaterPressure, 2);
    }
}
