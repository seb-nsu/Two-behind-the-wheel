using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Duel;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Duell online (Protokoll 27): Steuerung als Netzpaket, Snapshot und Ereignisse.</summary>
public class DuelNetTests
{
    private const float Dt = 1f / 60f;

    [Fact]
    public void Controls_SurviveThePacket()
    {
        var c = new DuelControls(new DriverControls(-0.5f, 0.75f, 0.25f, true, true), new Vector2(12.5f, -7.25f),
            Fire: true, Hook: false, Oil: true, Bell: true, Flavor: false, Special: true);
        var p = DuelSimulation.Pack(c, 42);
        var buf = new byte[PlayerInputPacket.SerializedSize];
        p.WriteTo(buf);
        var back = DuelSimulation.Unpack(PlayerInputPacket.ReadFrom(buf));
        Assert.Equal(42u, PlayerInputPacket.ReadFrom(buf).Tick);
        Assert.Equal(c.Drive.Steer, back.Drive.Steer, 3);
        Assert.Equal(c.Drive.Throttle, back.Drive.Throttle, 3);
        Assert.Equal(c.Drive.Brake, back.Drive.Brake, 3);
        Assert.Equal((c.Drive.Drift, c.Drive.Horn, c.Fire, c.Hook, c.Oil, c.Bell, c.Flavor, c.Special),
            (back.Drive.Drift, back.Drive.Horn, back.Fire, back.Hook, back.Oil, back.Bell, back.Flavor, back.Special));
        Assert.Equal(c.Aim, back.Aim);
    }

    [Fact]
    public void Snapshot_CopiesWhatTheGuestShows()
    {
        var host = new DuelSimulation(DuelFormat.OneVsOne, VehicleKind.PizzaScooter, VehicleKind.WeddingLimo, 7);
        var bots = new[] { new DuelBot(1), new DuelBot(2) };
        var controls = new DuelControls[2];
        var events = new List<DuelEvent>();
        host.Event += events.Add;
        for (int i = 0; i < 60 * 70; i++)
        {
            for (int t = 0; t < 2; t++) controls[t] = bots[t].Decide(host, t, Dt);
            host.Step(controls, Dt);
        }
        Assert.True(host.Gnomes.Count > 5);

        var w = new ByteWriter(4096);
        host.WriteState(w);
        Assert.InRange(w.Length, 200, 2500);
        var guest = new DuelSimulation(DuelFormat.OneVsOne, VehicleKind.PizzaScooter, VehicleKind.WeddingLimo, 999);
        var r = new ByteReader(w.Written);
        guest.ReadState(ref r);
        Assert.Equal(0, r.Remaining);

        Assert.Equal(host.Time, guest.Time, 0.001);
        Assert.Equal(host.Phase, guest.Phase);
        Assert.Equal(host.ZoneOpen, guest.ZoneOpen);
        Assert.Equal(host.TotalKills, guest.TotalKills);
        for (int t = 0; t < 2; t++)
        {
            var a = host.Cars[t];
            var b = guest.Cars[t];
            Assert.Equal(a.Position.X, b.Position.X, 0.01);
            Assert.Equal(a.Position.Y, b.Position.Y, 0.01);
            Assert.Equal(a.Heading, b.Heading, 0.0001);
            Assert.Equal(a.Hp, b.Hp, 0.25);
            Assert.Equal(a.Score, b.Score);
            Assert.Equal(a.Kills, b.Kills);
            Assert.Equal(a.SpecialCharge, b.SpecialCharge, 0.005);
            Assert.Equal(a.Flavor, b.Flavor);
        }
        Assert.Equal(host.Gnomes.Count, guest.Gnomes.Count);
        Assert.Equal(host.Gnomes.Select(g => g.Cap), guest.Gnomes.Select(g => g.Cap));
        Assert.Equal(host.Customers.Count, guest.Customers.Count);
        Assert.Equal(host.Canisters.Count, guest.Canisters.Count);
        Assert.Equal(host.Shots.Count, guest.Shots.Count);
        Assert.Equal(host.Slicks.Count, guest.Slicks.Count);
        Assert.Equal(host.SpecialShots.Count, guest.SpecialShots.Count);
        Assert.Equal(host.Marks.Count, guest.Marks.Count);

        // Ereignisse kommen vollständig an.
        var ew = new ByteWriter(1024);
        DuelSimulation.WriteEvents(ew, events.Take(40).ToList());
        var er = new ByteReader(ew.Written);
        var back = new List<DuelEvent>();
        DuelSimulation.ReadEvents(ref er, back);
        Assert.Equal(events.Take(40).Select(e => (e.Kind, e.Team, e.Other, e.Points)), back.Select(e => (e.Kind, e.Team, e.Other, e.Points)));
    }
}
