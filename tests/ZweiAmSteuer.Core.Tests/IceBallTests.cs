using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Eiskugel, die Sonderwaffe des Eiswagens (Entscheidung 06.12.2026): Ladung über Zusammenspiel, Flächenschaden, Einfrieren.</summary>
public class IceBallTests
{
    private const float Dt = 1f / 60f;

    private static VehicleSnapshot Still(Vector2 pos = default) => new(pos, 0f, Vector2.Zero, 2.2f, false, false, false, 0f);

    private static CombatWorld World()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.Stats.Add(StatId.WheelCount, new StatModifier(StatModifierKind.Flat, -2f, "t")); // keine Waffelräder
        return w;
    }

    [Fact]
    public void Laedt_nicht_ueber_Zeit()
    {
        var w = World();
        for (int i = 0; i < 60 * 60; i++) w.Tick(Still(), Vector2.Zero, false, Dt);
        Assert.Equal(0f, w.SpecialCharge);
        Assert.False(w.IceBallReady);
    }

    [Fact]
    public void Abschuesse_laden()
    {
        var w = World();
        w.OnEnemyDied(new EnemyDeath(Vector2.Zero, false, DamageSource.Ram));
        Assert.Equal(CombatWorld.IceBallChargePerKill, w.SpecialCharge, 4);
        w.OnEnemyDied(new EnemyDeath(Vector2.Zero, true, DamageSource.SoftServe));
        Assert.Equal(CombatWorld.IceBallChargePerKill + CombatWorld.IceBallChargePerElite, w.SpecialCharge, 4);
        // Kills der Eiskugel selbst laden nicht nach.
        w.OnEnemyDied(new EnemyDeath(Vector2.Zero, false, DamageSource.IceBall));
        Assert.Equal(CombatWorld.IceBallChargePerKill + CombatWorld.IceBallChargePerElite, w.SpecialCharge, 4);
        for (int i = 0; i < 300; i++) w.OnEnemyDied(new EnemyDeath(Vector2.Zero, false, DamageSource.Wheel));
        Assert.Equal(1f, w.SpecialCharge); // gedeckelt
    }

    [Fact]
    public void Bedienter_Kunde_laedt()
    {
        var w = World();
        w.Customers.Spawn(new Vector2(0f, -8f), IceFlavor.Pistachio);
        w.Flavor = IceFlavor.Pistachio;
        for (int i = 0; i < 40 && w.Report.OrdersServed == 0; i++) w.Tick(Still(), new Vector2(0f, -8f), true, Dt);
        Assert.Equal(1, w.Report.OrdersServed);
        Assert.Equal(CombatWorld.SpecialChargePerOrder, w.SpecialCharge, 4);
    }

    [Fact]
    public void Lieferstopps_fuellen_in_zwei_Schritten_und_Kondensator_verdoppelt()
    {
        var w = World();
        w.AddSpecialCharge(CombatWorld.SpecialChargePerDelivery);
        Assert.False(w.IceBallReady);
        w.AddSpecialCharge(CombatWorld.SpecialChargePerDelivery);
        Assert.True(w.IceBallReady);

        var k = World();
        k.Stats.Add(StatId.MortarChargeRate, new StatModifier(StatModifierKind.PercentMultiplicative, 1f, "kondensator"));
        k.AddSpecialCharge(CombatWorld.SpecialChargePerDelivery);
        Assert.True(k.IceBallReady);
    }

    [Fact]
    public void Ohne_Eiskugel_keine_Ladung()
    {
        var w = World();
        w.VehicleSpecial = VehicleSpecialWeapon.None;
        w.AddSpecialCharge(1f);
        Assert.Equal(0f, w.SpecialCharge);
    }

    [Fact]
    public void Schuss_explodiert_an_der_Zielstelle_mit_Flaechenschaden_und_friert_ein()
    {
        var w = World();
        var target = new Vector2(15f, 0f);
        for (int k = 0; k < 5; k++)
        {
            w.Enemies.Spawn(target + new Vector2(k - 2f, 1f));
            w.Enemies[k].Speed = 0f;
        }
        // ein zäher Gegner überlebt und friert ein
        w.Enemies.Spawn(target + new Vector2(0f, -3f));
        w.Enemies[5].Hp = w.Enemies[5].MaxHp = 1000f;
        w.Enemies[5].Speed = 0f;
        // einer außerhalb des Radius bleibt unberührt
        w.Enemies.Spawn(target + new Vector2(CombatWorld.IceBallRadius + 3f, 0f));
        w.Enemies[6].Speed = 0f;

        w.Tick(Still(), target, false, Dt, special: true);
        Assert.Equal(0, w.IceBallShots); // nicht geladen: nichts passiert

        w.AddSpecialCharge(1f);
        w.Tick(Still(), target, false, Dt, special: true);
        Assert.Equal(0, w.IceBallShots); // Taste nur gehalten: keine neue Kante
        w.Tick(Still(), target, false, Dt);
        w.Tick(Still(), target, false, Dt, special: true);
        Assert.Equal(1, w.IceBallShots);
        Assert.Equal(0f, w.SpecialCharge);
        Assert.Single(w.IceBallLaunches);
        Assert.Equal(target, w.IceBallLaunches[0]);
        Assert.Equal(7, w.Enemies.Count); // Kugel fliegt noch

        bool blast = false;
        for (int i = 0; i < 60; i++)
        {
            w.Tick(Still(), target, false, Dt, special: true);
            blast |= w.Blasts.Exists(b => b.Kind == BlastKind.IceBall);
            w.Blasts.Clear();
        }
        Assert.True(blast);
        Assert.Equal(5, w.Report.KillsBy(DamageSource.IceBall));
        Assert.Equal(2, w.Enemies.Count);
        Assert.Equal(1, w.IceBallShots); // gedrückt halten schießt nicht nochmal
        Assert.Equal(0f, w.SpecialCharge); // eigene Kills laden nicht

        int tough = w.Enemies[0].MaxHp >= 1000f ? 0 : 1;
        Assert.True(w.Enemies[tough].FrozenTimer > 0f);
        Assert.True(w.Enemies[tough].Hp < 1000f);
        Assert.Equal(0f, w.Enemies[1 - tough].FrozenTimer);
    }

    [Fact]
    public void Reichweite_begrenzt_und_Eiskugel_vor_Moerser()
    {
        var w = World();
        w.Stats.Add(StatId.MortarMounted, new StatModifier(StatModifierKind.Flat, 1f, "t"));
        w.MortarCharge = 1f;
        w.AddSpecialCharge(1f);
        w.Tick(Still(), new Vector2(100f, 0f), false, Dt, special: true);
        Assert.Equal(1, w.IceBallShots);
        Assert.Equal(0, w.MortarShots); // ein Druck, eine Waffe
        Assert.Equal(CombatWorld.IceBallRange, w.IceBallLaunches[0].X, 2);

        w.Tick(Still(), new Vector2(10f, 0f), false, Dt);
        w.Tick(Still(), new Vector2(10f, 0f), false, Dt, special: true);
        Assert.Equal(1, w.MortarShots); // nächster Druck: Mörser
    }

    [Fact]
    public void Rammbock_Nachlader_fuellt_auch_die_Eiskugel()
    {
        var w = World();
        w.Stats.Add(StatId.RamReload, new StatModifier(StatModifierKind.Flat, 1f, "t"));
        for (int i = 0; i < CombatWorld.RamReloadKills; i++) w.OnEnemyDied(new EnemyDeath(Vector2.Zero, false, DamageSource.Ram));
        Assert.True(w.IceBallReady);
    }
}
