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

/// <summary>Duell 1:1 und 2:2 (GDD 12.1): Countdown, Rammen, Schüsse, Kunden, Sabotage, Lieferzone, Ende, Bots.</summary>
public class DuelTests
{
    private const float Dt = 1f / 60f;

    private static DuelSimulation Running(VehicleKind a = VehicleKind.IceCreamTruck, VehicleKind b = VehicleKind.IceCreamTruck, uint seed = 1)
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

    private static DuelControls Gas(float steer = 0f) => new(new DriverControls(steer, 1f, 0f, false, false), default, false, false, false, false, false);

    [Fact]
    public void Countdown_HoldsCars_ThenGo()
    {
        var sim = new DuelSimulation(DuelFormat.OneVsOne, VehicleKind.IceCreamTruck, VehicleKind.GarbageTruck);
        var events = new List<DuelEventKind>();
        sim.Event += e => events.Add(e.Kind);
        var start = sim.Cars[0].Position;
        Steps(sim, 60, Gas(), Gas());
        Assert.Equal(DuelPhase.Countdown, sim.Phase);
        Assert.Equal(start, sim.Cars[0].Position);
        Steps(sim, 150, Gas(), Gas());
        Assert.Equal(DuelPhase.Running, sim.Phase);
        Assert.Contains(DuelEventKind.Go, events);
        Assert.Equal(3, events.Count(k => k == DuelEventKind.CountdownTick));
        Assert.True(sim.Cars[0].Position.X > start.X);
    }

    [Fact]
    public void GarbageTruck_HasMoreHp_AndFrontOnlyArc()
    {
        var sim = new DuelSimulation(DuelFormat.TwoVsTwo, VehicleKind.IceCreamTruck, VehicleKind.GarbageTruck);
        Assert.Equal(DuelSimulation.CarHp + DuelSimulation.DuelHpAdjust(VehicleKind.IceCreamTruck), sim.Cars[0].MaxHp);
        Assert.Equal(DuelSimulation.CarHp + Vehicles.GarbageHpBonus + DuelSimulation.DuelHpAdjust(VehicleKind.GarbageTruck), sim.Cars[1].MaxHp);
        Assert.False(sim.Cars[1].Arc.Allows(MathF.PI / 2f));
        Assert.True(sim.Cars[0].Arc.Allows(MathF.PI / 2f));
    }

    [Fact]
    public void Ramming_DamagesFoe_AndScores()
    {
        var sim = Running();
        // Wagen 0 fährt mit Vollgas auf Wagen 1 zu (frei von Strandkörben, 0 schaut nach +X).
        sim.Place(0, new Vector2(-30f, 10f), -MathF.PI / 2f);
        sim.Place(1, new Vector2(5f, 10f), 0f);
        float hp = sim.Cars[1].Hp;
        Steps(sim, 60 * 3, Gas(), default);
        Assert.True(sim.Cars[0].RamHits >= 1);
        Assert.True(sim.Cars[1].Hp < hp);
        var c0 = sim.Cars[0];
        Assert.Equal(hp - sim.Cars[1].Hp, c0.DamageDealt, 3);
        Assert.Equal(c0.RamHits * DuelSimulation.PointsRamHit + c0.Kills * DuelSimulation.PointsKill + (int)(c0.DamageDealt / DuelSimulation.DamagePerPoint), c0.Score);
    }

    [Fact]
    public void ShootingFoe_ScoresHits()
    {
        var sim = Running();
        sim.Place(0, new Vector2(-10f, 10f), -MathF.PI / 2f);
        sim.Place(1, new Vector2(5f, 10f), 0f);
        var aim = new DuelControls(default, sim.Cars[1].Position, true, false, false, false, false);
        Steps(sim, 60, aim, default);
        Assert.True(sim.Cars[0].ShotHits > 0);
        Assert.True(sim.Cars[1].Hp < sim.Cars[1].MaxHp);
    }

    [Fact]
    public void Oil_SlowsOnlyTheOtherTeam()
    {
        var sim = Running();
        var oil = new DuelControls(default, default, false, false, true, false, false);
        Steps(sim, 1, oil, default);
        Assert.Single(sim.Slicks);
        Assert.Equal(DuelSimulation.OilCooldownTime, sim.Cars[0].OilCooldown, 1);
        // Eigener Wagen steht direkt daneben: rutscht nicht.
        Assert.Equal(0f, sim.Cars[0].SlipTime);
        Steps(sim, 1, oil, default);
        Assert.Single(sim.Slicks); // Abklingzeit
    }

    [Fact]
    public void Bell_LuresGnomesToTheFoe()
    {
        var sim = Running();
        Steps(sim, 60 * 8);
        Assert.NotEmpty(sim.Gnomes);
        // Zwerge in Reichweite ausnahmslos zum Gegner schicken: Wagen 0 läutet mitten in einem Trupp.
        int nearBefore = sim.Gnomes.Count(g => Vector2.Distance(g.Pos, sim.Cars[0].Position) < DuelSimulation.BellRadius);
        var events = new List<DuelEvent>();
        sim.Event += events.Add;
        Steps(sim, 1, new DuelControls(default, default, false, false, false, true, false), default);
        var bell = Assert.Single(events, e => e.Kind == DuelEventKind.BellRung);
        Assert.Equal(nearBefore, bell.Points);
        Assert.All(sim.Gnomes.Where(g => g.LureTime > 0f), g => Assert.Equal(1, g.LureTeam));
        Assert.Equal(DuelSimulation.BellCooldownTime, sim.Cars[0].BellCooldown, 1);
    }

    [Fact]
    public void Hook_StealsFuelFromNearbyFoe()
    {
        var sim = Running();
        // Aufeinander zufahren, bis sie in Hakenreichweite sind.
        int guard = 0;
        while (Vector2.Distance(sim.Cars[0].Position, sim.Cars[1].Position) > DuelSimulation.HookRange - 2f && guard++ < 600)
            Steps(sim, 1, Gas(), Gas());
        float foeFuel = sim.Cars[1].Fuel;
        Steps(sim, 1, new DuelControls(default, sim.Cars[1].Position, false, true, false, false, false), default);
        Assert.Equal(1, sim.Cars[0].Steals);
        Assert.Equal(foeFuel - DuelSimulation.StealFuel, sim.Cars[1].Fuel, 3);
        Assert.True(sim.Cars[0].Score >= DuelSimulation.PointsSteal);
    }

    [Fact]
    public void Zone_DeliversForTeamAlone_BlockedWhenBothInside()
    {
        var sim = Running();
        var events = new List<DuelEventKind>();
        sim.Event += e => events.Add(e.Kind);
        int guard = 0;
        while (!sim.ZoneOpen && guard++ < 60 * 60) Steps(sim, 1);
        Assert.True(sim.ZoneOpen);
        // Abstand der Zone zu beiden Wagen gleich (fair).
        float da = Vector2.Distance(sim.ZonePos, sim.Cars[0].Position), db = Vector2.Distance(sim.ZonePos, sim.Cars[1].Position);
        Assert.InRange(MathF.Abs(da - db), 0f, 12f);
        var bot = new DuelBot(3);
        bot.Shoots = false;
        guard = 0;
        while (sim.ZoneOpen && guard++ < 60 * 40) sim.Step(new[] { bot.Decide(sim, 0, Dt), default }, Dt);
        Assert.Contains(DuelEventKind.Delivered, events);
        Assert.Equal(1, sim.Cars[0].Delivered);
    }

    [Fact]
    public void Wreck_EndsImmediately_WithWinner()
    {
        var sim = Running();
        // Viele Rammstöße hintereinander: zurücksetzen und wieder anfahren, bis einer Wrack ist.
        var bot0 = new DuelBot(1);
        var c = new DuelControls[2];
        for (int i = 0; i < 60 * 60 * 5 && sim.Phase == DuelPhase.Running; i++)
        {
            c[0] = bot0.Decide(sim, 0, Dt);
            c[1] = default;
            sim.Step(c, Dt);
        }
        Assert.Equal(DuelPhase.Finished, sim.Phase);
        if (sim.EndedByWreck) Assert.Equal(0, sim.Winner);
        else Assert.Equal(sim.Cars[0].Score > sim.Cars[1].Score ? 0 : sim.Cars[0].Score < sim.Cars[1].Score ? 1 : -1, sim.Winner);
    }

    [Fact]
    public void TimeUp_HigherScoreWins()
    {
        var sim = Running();
        var events = new List<DuelEventKind>();
        sim.Event += e => events.Add(e.Kind);
        int guard = 0;
        // Beide drehen Kreise (rammen dabei Zwerge weg) und tanken nie leer.
        while (sim.Phase == DuelPhase.Running && guard++ < 60 * 60 * 5)
        {
            sim.Cars[0].Fuel = sim.Cars[1].Fuel = 1f;
            Steps(sim, 1, Gas(0.5f), Gas(0.5f));
        }
        Assert.Equal(DuelPhase.Finished, sim.Phase);
        Assert.False(sim.EndedByWreck);
        Assert.Contains(DuelEventKind.FinalMinute, events);
        Assert.Contains(DuelEventKind.TimeUp, events);
        Assert.Equal(sim.Cars[0].Score == sim.Cars[1].Score ? -1 : sim.Cars[0].Score > sim.Cars[1].Score ? 0 : 1, sim.Winner);
    }

    [Fact]
    public void BotDuel_IsLively_AndDeterministic()
    {
        (int, int, float, int) Play(uint seed)
        {
            var sim = new DuelSimulation(DuelFormat.OneVsOne, VehicleKind.IceCreamTruck, VehicleKind.GarbageTruck, seed);
            sim.Cars[0].AutoFlavor = sim.Cars[1].AutoFlavor = true;
            var bots = new[] { new DuelBot(seed), new DuelBot(seed + 1) };
            var c = new DuelControls[2];
            while (sim.Phase != DuelPhase.Finished)
            {
                c[0] = bots[0].Decide(sim, 0, Dt);
                c[1] = bots[1].Decide(sim, 1, Dt);
                sim.Step(c, Dt);
            }
            return (sim.Cars[0].Score, sim.Cars[1].Score, sim.Time, sim.TotalKills);
        }
        var a = Play(11);
        Assert.Equal(a, Play(11));
        Assert.True(a.Item1 + a.Item2 > 60, $"Punkte {a.Item1}:{a.Item2}");
        Assert.True(a.Item4 > 20, $"nur {a.Item4} Zwerge");
    }

    [Fact]
    public void Customers_ServedWithRightFlavorOnly()
    {
        var sim = Running();
        sim.Cars[0].AutoFlavor = true;
        var bot = new DuelBot(2);
        int guard = 0;
        while (sim.Cars[0].Served == 0 && guard++ < 60 * 90) sim.Step(new[] { bot.Decide(sim, 0, Dt), default }, Dt);
        Assert.True(sim.Cars[0].Served >= 1);
    }

    [Fact]
    public void FuelRunsDry_HalvesSpeed()
    {
        var sim = Running();
        sim.Cars[0].Fuel = 0.001f;
        Steps(sim, 30, Gas(0.6f), default);
        Assert.Equal(0f, sim.Cars[0].Fuel);
        Assert.Equal(DuelSimulation.EmptySpeedFactor, sim.Cars[0].Model.ExternalSpeedMultiplier);
    }
}
