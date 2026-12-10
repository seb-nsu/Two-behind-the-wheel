using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Duel;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Duell mit allen sieben Wagen und ihren Sonderwaffen (10.12.2026).</summary>
public class DuelSpecialTests
{
    private const float Dt = 1f / 60f;

    private static DuelSimulation Running(VehicleKind a, VehicleKind b = VehicleKind.IceCreamTruck, uint seed = 1)
    {
        var sim = new DuelSimulation(DuelFormat.OneVsOne, a, b, seed);
        var idle = new DuelControls[2];
        while (sim.Phase == DuelPhase.Countdown) sim.Step(idle, Dt);
        return sim;
    }

    private static void Steps(DuelSimulation sim, int n, DuelControls a = default, DuelControls b = default)
    {
        var c = new[] { a, b };
        for (int i = 0; i < n; i++) sim.Step(c, Dt);
    }

    private static DuelControls Special(Vector2 aim) => new(default, aim, false, false, false, false, false, true);

    public static IEnumerable<object[]> AllKinds() => Vehicles.All.Select(k => new object[] { k });

    [Theory]
    [MemberData(nameof(AllKinds))]
    public void EveryCar_HasItsOwnValues(VehicleKind k)
    {
        var sim = new DuelSimulation(DuelFormat.OneVsOne, k, VehicleKind.IceCreamTruck);
        var c = sim.Cars[0];
        Assert.Equal(k, c.Kind);
        Assert.Equal(Vehicles.Special(k), c.Special);
        Assert.Equal(DuelSimulation.CarHp + Vehicles.HpBonus(k) + DuelSimulation.DuelHpAdjust(k), c.MaxHp);
        Assert.True(c.MaxHp > 120f);
        Assert.Equal(DuelSimulation.SpecialStartCharge, c.SpecialCharge);
    }

    [Theory]
    [MemberData(nameof(AllKinds))]
    public void BotDuel_EveryCar_FiresSpecials_AndEnds(VehicleKind k)
    {
        var sim = new DuelSimulation(DuelFormat.OneVsOne, k, VehicleKind.IceCreamTruck, 7);
        sim.Cars[0].AutoFlavor = sim.Cars[1].AutoFlavor = true;
        var bots = new[] { new DuelBot(11), new DuelBot(12) };
        var c = new DuelControls[2];
        int fired = 0;
        sim.Event += e => { if (e.Kind == DuelEventKind.SpecialFired && e.Team == 0) fired++; };
        for (int i = 0; i < 60 * 60 * 5 && sim.Phase != DuelPhase.Finished; i++)
        {
            c[0] = bots[0].Decide(sim, 0, Dt);
            c[1] = bots[1].Decide(sim, 1, Dt);
            sim.Step(c, Dt);
        }
        Assert.Equal(DuelPhase.Finished, sim.Phase);
        Assert.True(fired >= 1, $"{k}: keine Sonderwaffe");
        Assert.Equal(fired, sim.Cars[0].Specials);
    }

    [Fact]
    public void Charge_GrowsWithOwnPoints_AndCapsAtOne()
    {
        var sim = Running(VehicleKind.IceCreamTruck);
        var car = sim.Cars[0];
        car.SpecialCharge = 0f;
        // Rammen gibt Punkte: Wagen 0 fährt in Wagen 1.
        sim.Place(0, new Vector2(-30f, 10f), -MathF.PI / 2f);
        sim.Place(1, new Vector2(5f, 10f), 0f);
        var gas = new DuelControls(new DriverControls(0f, 1f, 0f, false, false), default, false, false, false, false, false);
        Steps(sim, 60 * 3, gas);
        Assert.True(car.Score > 0);
        Assert.InRange(car.SpecialCharge, 0.001f, 1f);
        Assert.Equal(Math.Min(1f, car.Score / DuelSimulation.SpecialPointsPerCharge), car.SpecialCharge, 3);
    }

    [Fact]
    public void NotReady_DoesNothing()
    {
        var sim = Running(VehicleKind.IceCreamTruck);
        sim.Cars[0].SpecialCharge = 0.5f;
        Steps(sim, 2, Special(sim.Cars[1].Position));
        Assert.Equal(0, sim.Cars[0].Specials);
        Assert.Empty(sim.SpecialShots);
    }

    [Fact]
    public void IceBall_DamagesAndFreezesFoe()
    {
        var sim = Running(VehicleKind.IceCreamTruck);
        sim.Place(0, new Vector2(-10f, 10f), -MathF.PI / 2f);
        sim.Place(1, new Vector2(5f, 10f), 0f);
        sim.Cars[0].SpecialCharge = 1f;
        float hp = sim.Cars[1].Hp;
        Steps(sim, 1, Special(sim.Cars[1].Position));
        Assert.Equal(1, sim.Cars[0].Specials);
        Assert.Equal(0f, sim.Cars[0].SpecialCharge, 3);
        Steps(sim, 60);
        Assert.True(sim.Cars[1].Hp < hp);
        Assert.True(sim.Cars[1].SlowTime > 0f);
        Assert.Equal(DuelSimulation.FreezeSpeed, sim.Cars[1].SlowFactor);
    }

    [Theory]
    [InlineData(VehicleKind.GarbageTruck)]
    [InlineData(VehicleKind.LawnTractor)]
    [InlineData(VehicleKind.PizzaScooter)]
    [InlineData(VehicleKind.FireEngine)]
    public void ForwardSpecials_HitFoeAhead(VehicleKind k)
    {
        var sim = Running(k);
        sim.Place(0, new Vector2(-10f, 10f), -MathF.PI / 2f); // schaut nach +X
        sim.Place(1, new Vector2(1f, 10f), 0f);
        sim.Cars[0].SpecialCharge = 1f;
        float hp = sim.Cars[1].Hp;
        var hits = 0;
        sim.Event += e => { if (e.Kind == DuelEventKind.SpecialHit && e.Team == 0) hits++; };
        Steps(sim, 1, Special(sim.Cars[1].Position));
        Steps(sim, 90);
        Assert.True(hits >= 1, $"{k}: kein Treffer");
        Assert.True(sim.Cars[1].Hp < hp);
    }

    [Theory]
    [InlineData(VehicleKind.DrivingSchool)]
    [InlineData(VehicleKind.WeddingLimo)]
    public void RearSpecials_SlowTheChaser(VehicleKind k)
    {
        var sim = Running(k);
        // Wagen 0 schaut nach +X, der Verfolger steht dahinter und fährt hinein.
        sim.Place(0, new Vector2(10f, 10f), -MathF.PI / 2f);
        sim.Place(1, new Vector2(-6f, 10f), -MathF.PI / 2f);
        sim.Cars[0].SpecialCharge = 1f;
        Steps(sim, 1, Special(sim.Cars[0].Position));
        Assert.NotEmpty(sim.Marks);
        bool slowed = false;
        var gas = new DuelControls(new DriverControls(0f, 0.6f, 0f, false, false), default, false, false, false, false, false);
        for (int i = 0; i < 120 && !slowed; i++)
        {
            Steps(sim, 1, default, gas);
            slowed = sim.Cars[1].SlowTime > 0f;
        }
        Assert.True(slowed, $"{k}: Verfolger nicht gebremst");
    }

    [Fact]
    public void Bouquet_LuresGnomesToChaser()
    {
        var sim = Running(VehicleKind.WeddingLimo, VehicleKind.IceCreamTruck, 3);
        Steps(sim, 60 * 20); // Zwerge entstehen
        Assert.NotEmpty(sim.Gnomes);
        var g = sim.Gnomes[0].Pos;
        sim.Place(0, g + new Vector2(8f, 0f), -MathF.PI / 2f);
        sim.Cars[0].SpecialCharge = 1f;
        Steps(sim, 1, Special(default));
        Assert.Contains(sim.Gnomes, x => x.LureTeam == 1);
    }
}
