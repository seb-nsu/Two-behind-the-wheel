using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Combat;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Eissorten, farbige Mützen, Bestellungen durch die Klappe und Waffelräder am Antrieb.</summary>
public class OrdersTests
{
    private const float Dt = 1f / 60f;
    private static readonly VehicleSnapshot Still = new(Vector2.Zero, 0f, Vector2.Zero, 2.2f, false, false, false, 0f);

    [Fact]
    public void Sorte_wechselt_nur_beim_Druecken()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        Assert.Equal(IceFlavor.Strawberry, w.Flavor);
        for (int i = 0; i < 10; i++) w.Tick(Still, Vector2.Zero, false, Dt, flavor: true);
        Assert.Equal(IceFlavor.Pistachio, w.Flavor);
        w.Tick(Still, Vector2.Zero, false, Dt);
        w.Tick(Still, Vector2.Zero, false, Dt, flavor: true);
        Assert.Equal(IceFlavor.Blueberry, w.Flavor);
        w.Tick(Still, Vector2.Zero, false, Dt);
        w.Tick(Still, Vector2.Zero, false, Dt, flavor: true);
        Assert.Equal(IceFlavor.Strawberry, w.Flavor);
    }

    [Fact]
    public void Solo_Sorte_folgt_Muetze_unter_dem_Zielpunkt()
    {
        var w = new CombatWorld { SpawningEnabled = false, CustomersEnabled = false, AutoFlavor = true };
        w.Enemies.Spawn(new Vector2(0f, -10f), cap: IceFlavor.Blueberry);
        w.Enemies.Spawn(new Vector2(10f, 0f), cap: IceFlavor.Pistachio);
        w.Tick(Still, new Vector2(0f, -9f), false, Dt);
        Assert.Equal(IceFlavor.Blueberry, w.Flavor);
        w.Tick(Still, new Vector2(9f, 0f), false, Dt);
        Assert.Equal(IceFlavor.Pistachio, w.Flavor);
        // Zielrichtung ins Leere: Sorte bleibt.
        w.Tick(Still, new Vector2(-30f, 0f), false, Dt);
        Assert.Equal(IceFlavor.Pistachio, w.Flavor);
    }

    [Fact]
    public void Solo_Sorte_von_Hand_haelt_einige_Sekunden()
    {
        // GDD 12: solo automatisch, zusätzlich von Hand per Mausrad (Codex-Prüfung K8).
        var w = new CombatWorld { SpawningEnabled = false, CustomersEnabled = false, AutoFlavor = true };
        w.Enemies.Spawn(new Vector2(0f, -10f), cap: IceFlavor.Blueberry);
        w.Tick(Still, new Vector2(0f, -9f), false, Dt);
        Assert.Equal(IceFlavor.Blueberry, w.Flavor);
        w.Tick(Still, new Vector2(0f, -9f), false, Dt, flavor: true);
        var manual = w.Flavor;
        Assert.NotEqual(IceFlavor.Blueberry, manual);
        // Zielt weiter auf die blaue Mütze: die Hand-Wahl gilt, bis die Haltezeit um ist.
        int holdTicks = (int)(CombatWorld.ManualFlavorHold / Dt) - 2;
        for (int i = 0; i < holdTicks; i++) w.Tick(Still, new Vector2(0f, -9f), false, Dt);
        Assert.Equal(manual, w.Flavor);
        for (int i = 0; i < 5; i++) w.Tick(Still, new Vector2(0f, -9f), false, Dt);
        Assert.Equal(IceFlavor.Blueberry, w.Flavor);
    }

    [Fact]
    public void Solo_Sorte_sucht_entlang_der_Schussrichtung()
    {
        // Pad zielt auf einen Punkt 10 m vor dem Wagen; ein Kunde 18 m weit in derselben Richtung zählt trotzdem.
        var w = new CombatWorld { SpawningEnabled = false, CustomersEnabled = false, AutoFlavor = true };
        w.Customers.Spawn(new Vector2(1f, -18f), IceFlavor.Pistachio);
        Assert.Equal(IceFlavor.Pistachio, w.AutoFlavorFor(Vector2.Zero, new Vector2(0f, -10f)));
        // Hinter dem Wagen oder außer Wurfweite: nichts.
        Assert.Equal(IceFlavor.None, w.AutoFlavorFor(Vector2.Zero, new Vector2(0f, 10f)));
        var far = new CombatWorld { SpawningEnabled = false, CustomersEnabled = false, AutoFlavor = true };
        far.Customers.Spawn(new Vector2(0f, -40f), IceFlavor.Pistachio);
        Assert.Equal(IceFlavor.None, far.AutoFlavorFor(Vector2.Zero, new Vector2(0f, -10f)));
    }

    [Fact]
    public void Solo_Sorte_nimmt_den_ersten_Zwerg_auf_der_Linie()
    {
        var w = new CombatWorld { SpawningEnabled = false, CustomersEnabled = false, AutoFlavor = true };
        w.Enemies.Spawn(new Vector2(0f, -15f), cap: IceFlavor.Pistachio);
        w.Enemies.Spawn(new Vector2(0.5f, -6f), cap: IceFlavor.Blueberry);
        Assert.Equal(IceFlavor.Blueberry, w.AutoFlavorFor(Vector2.Zero, new Vector2(0f, -15f)));
    }

    [Fact]
    public void Solo_Sorte_Kunde_geht_vor_Muetze()
    {
        var w = new CombatWorld { SpawningEnabled = false, CustomersEnabled = false, AutoFlavor = true };
        w.Enemies.Spawn(new Vector2(0f, -10f), cap: IceFlavor.Blueberry);
        w.Customers.Spawn(new Vector2(2f, -10f), IceFlavor.Strawberry);
        Assert.Equal(IceFlavor.Strawberry, w.AutoFlavorFor(Vector2.Zero, new Vector2(0f, -10f)));
    }

    [Theory]
    [InlineData(IceFlavor.Strawberry, IceFlavor.Strawberry, IceFlavors.MildMatchMultiplier)]
    [InlineData(IceFlavor.Pistachio, IceFlavor.Strawberry, IceFlavors.MildWrongMultiplier)]
    [InlineData(IceFlavor.Blueberry, IceFlavor.None, 1f)]
    public void Passende_Sorte_trifft_normale_Gegner_milder(IceFlavor shot, IceFlavor cap, float factor)
    {
        var enemies = new EnemyField();
        enemies.Spawn(new Vector2(0f, -3f), cap: cap);
        enemies[0].Hp = enemies[0].MaxHp = 100f;
        enemies.RebuildGrid();
        var pool = new ProjectilePool();
        pool.Fire(new Projectile { Pos = new Vector2(0f, -2.8f), Vel = new Vector2(0f, -1f), Life = 1f, Damage = 10f, Radius = 0.35f, Kind = ProjectileKind.SoftServe, Flavor = shot });
        pool.Update(enemies, Dt);
        Assert.Equal(100f - 10f * factor, enemies[0].Hp, 2);
    }

    [Fact]
    public void Bosse_bleiben_streng_bei_der_Sorte()
    {
        // KI-Gutachten 18.12.2026, Punkt 11: nur normale Gegner milder, Bosse weiter ×2 / ×0,5.
        Assert.Equal(IceFlavors.MatchMultiplier, IceFlavors.Multiplier(IceFlavor.Pistachio, IceFlavor.Pistachio));
        Assert.Equal(IceFlavors.WrongMultiplier, IceFlavors.Multiplier(IceFlavor.Blueberry, IceFlavor.Pistachio));
        Assert.Equal(IceFlavors.MildMatchMultiplier, IceFlavors.Multiplier(IceFlavor.Pistachio, IceFlavor.Pistachio, strict: false));
    }

    [Fact]
    public void Kunde_mit_richtiger_Sorte_zahlt()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        int tips = 0;
        w.CustomerServed += t => tips += t;
        w.Customers.Spawn(new Vector2(0f, -8f), IceFlavor.Pistachio);
        w.Flavor = IceFlavor.Pistachio;
        int xp = w.Resources.Xp + w.Resources.Level * 1000;
        for (int i = 0; i < 40 && w.Report.OrdersServed == 0; i++) w.Tick(Still, new Vector2(0f, -8f), true, Dt);
        Assert.Equal(1, w.Report.OrdersServed);
        Assert.Equal(CombatWorld.CustomerTips, tips);
        Assert.True(w.Resources.Xp + w.Resources.Level * 1000 > xp);
        Assert.Equal(CustomerState.Happy, w.Customers.Items[0].State);
    }

    [Fact]
    public void Falsche_Sorte_kostet_Geduld_und_Kunde_geht()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.Customers.Spawn(new Vector2(0f, -8f), IceFlavor.Blueberry);
        w.Flavor = IceFlavor.Strawberry;
        for (int i = 0; i < 40 && w.Report.WrongOrders == 0; i++) w.Tick(Still, new Vector2(0f, -8f), true, Dt);
        Assert.Equal(1, w.Report.WrongOrders);
        Assert.True(w.Customers.Items[0].Patience < CustomerField.Patience - CustomerField.WrongFlavorPenalty + 1f);
        for (int i = 0; i < 60 * 30; i++) w.Tick(Still, Vector2.Zero, false, Dt);
        Assert.Equal(1, w.Report.OrdersMissed);
        Assert.Equal(0, w.Customers.Count);
    }

    [Fact]
    public void Kunden_kommen_von_selbst()
    {
        var w = new CombatWorld();
        // Erster Kunde bei 0:40, danach alle 14–22 s: bis 1:05 sind es sicher zwei.
        for (int i = 0; i < 65 * 60; i++) w.Tick(Still, Vector2.Zero, false, Dt);
        Assert.True(w.Customers.Count + w.Report.OrdersMissed >= 2);
    }

    [Fact]
    public void Muetzen_ab_Minute_eins()
    {
        var w = new CombatWorld();
        for (int i = 0; i < 60 * 70; i++) w.Tick(Still, Vector2.Zero, false, Dt);
        int coloured = 0;
        foreach (var e in w.Enemies.Items) if (e.Cap != IceFlavor.None) coloured++;
        Assert.True(coloured > 0);
    }

    [Fact]
    public void Waffelraeder_drehen_im_Stand_kaum()
    {
        Assert.Equal(CombatWorld.WheelIdleFactor, CombatWorld.WheelDriveFactor(0f));
        Assert.Equal(1f, CombatWorld.WheelDriveFactor(16f));
        var w = new CombatWorld { SpawningEnabled = false };
        w.Tick(Still, Vector2.Zero, false, 1f);
        Assert.Equal(CombatWorld.WheelSpin * CombatWorld.WheelIdleFactor, w.WheelAngle, 3);
    }
}
