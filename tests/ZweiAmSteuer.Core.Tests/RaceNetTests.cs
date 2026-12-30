using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Race;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Rennen online (Protokoll 36): Steuerung als Paket, Snapshot, Vorausrechnen des eigenen Wagens, Ereignisse.</summary>
public class RaceNetTests
{
    private const float Dt = 1f / 60f;

    private static RaceSimulation Sim(RaceTrackId track, int humans = 2) =>
        new(RaceTracks.Create(track), RaceVehicles.All.Select(v => v.Id).ToArray(), humans, laps: 3, seed: 9) { ShotsEnabled = true };

    [Fact]
    public void Steuerung_uebersteht_das_Paket()
    {
        for (int bits = 0; bits < 32; bits++)
        {
            bool horn = (bits & 1) != 0;
            var c = new RaceControls(new DriverControls(-0.5f, 0.75f, 0.25f, (bits & 2) != 0, horn), new Vector2(3f, -4f),
                (bits & 4) != 0, (bits & 8) != 0, horn, (bits & 16) != 0);
            var buf = new byte[PlayerInputPacket.SerializedSize];
            RaceSimulation.Pack(c, 7).WriteTo(buf);
            var p = PlayerInputPacket.ReadFrom(buf);
            var back = RaceSimulation.Unpack(p);
            Assert.Equal(7u, p.Tick);
            Assert.Equal(c.Drive.Steer, back.Drive.Steer, 3);
            Assert.Equal(c.Drive.Throttle, back.Drive.Throttle, 3);
            Assert.Equal(c.Drive.Brake, back.Drive.Brake, 3);
            Assert.Equal((c.Drive.Drift, c.Aim, c.UseItem, c.FireSpecial, c.Perk, c.Fire), (back.Drive.Drift, back.Aim, back.UseItem, back.FireSpecial, back.Perk, back.Fire));
        }
    }

    [Fact]
    public void Einstellung_passt_in_ein_Byte()
    {
        foreach (var t in RaceTracks.Playable)
            foreach (var v in RaceVehicles.All)
                foreach (bool cup in new[] { false, true })
                    foreach (bool same in new[] { false, true })
                    {
                        var s = new RaceNetSetup(t, v.Id, cup, same);
                        Assert.Equal(s, RaceNetSetup.Parse(s.ToByte()));
                    }
        foreach (var v in RaceVehicles.All) Assert.Equal(v.Id, RaceVehicles.IdOf(RaceVehicles.KindOf(v.Id)));
        // Unbekannte Werte dürfen den Gast nicht abstürzen lassen.
        var odd = RaceNetSetup.Parse(0x3F);
        Assert.True(RaceTracks.IsPlayable(odd.Track) && Enum.IsDefined(odd.GuestCar));
    }

    [Fact]
    public void Strecken_passen_in_den_Netz_Wertebereich()
    {
        foreach (var t in RaceTracks.Playable)
        {
            var track = RaceTracks.Create(t);
            Assert.True(track.SampleCount < short.MaxValue);
            for (int i = 0; i < track.SampleCount; i++)
                Assert.True(MathF.Max(MathF.Abs(track.Sample(i).X), MathF.Abs(track.Sample(i).Y)) < 310f, $"{t} Punkt {i}");
        }
    }

    [Theory]
    [InlineData(RaceTrackId.Harbour)]
    [InlineData(RaceTrackId.ThemePark)]
    public void Gast_Kopie_gleicht_dem_Host_nach_jedem_Snapshot(RaceTrackId track)
    {
        var host = Sim(track);
        var guest = Sim(track);
        var bots = Enumerable.Range(0, 6).Select(i => new RaceBot((uint)(i + 3))).ToArray();
        var c = new RaceControls[6];
        var w = new ByteWriter();
        int largest = 0, thrown = 0;
        for (int t = 0; t < 60 * 60; t++)
        {
            for (int i = 0; i < 6; i++) c[i] = bots[i].Decide(host, i, Dt);
            host.Step(c, Dt);
            if (t % 2 != 0) { guest.Extrapolate(1, Dt); continue; }
            w.Clear();
            host.WriteState(w);
            largest = Math.Max(largest, w.Length);
            thrown += host.Projectiles.Count;
            var r = new ByteReader(w.Written);
            guest.ReadState(ref r);
            Assert.Equal(0, r.Remaining);
            var diff = SyncState.Diff(SyncState.Of(host), SyncState.Of(guest));
            Assert.True(diff.Count == 0, $"Tick {t}: " + string.Join("; ", diff.Take(5)));
        }
        Assert.True(thrown > 0);
        Assert.True(largest < 1300, $"{largest} Bytes");
        Assert.Equal(host.Order.Select(o => o.Index), guest.Order.Select(o => o.Index));
    }

    [Fact]
    public void Fallen_und_Wuerfe_behalten_beim_Gast_ihr_Objekt()
    {
        var host = Sim(RaceTrackId.Promenade);
        var guest = Sim(RaceTrackId.Promenade);
        host.SkipCountdown();
        host.Give(0, RaceItem.GnomeCrew);
        host.Step(new[] { new RaceControls(default, default, true, false, false) }, Dt);
        void Send()
        {
            var w = new ByteWriter();
            host.WriteState(w);
            var r = new ByteReader(w.Written);
            guest.ReadState(ref r);
        }
        Send();
        var first = Assert.Single(guest.Traps);
        host.Step(new RaceControls[6], Dt);
        Send();
        Assert.Same(first, Assert.Single(guest.Traps));
    }

    /// <summary>Gast rechnet den eigenen Wagen 10 Ticks voraus; ohne fremde Einwirkung landet er da, wo der Host später ist.</summary>
    [Fact]
    public void Eigener_Wagen_wird_richtig_vorausgerechnet()
    {
        var ids = new[] { RaceVehicleId.IceCream, RaceVehicleId.PizzaScooter };
        RaceSimulation Two() => new(RaceTracks.Camping(), ids, humans: 2, seed: 4) { RubberBand = false };
        var host = Two();
        var guest = Two();
        host.SkipCountdown();
        host.Teleport(0, 400f, 0f);
        int events = 0;
        guest.Event += _ => events++;
        var bot = new RaceBot(5);
        var sent = new List<RaceControls>();
        const int Ahead = 10;
        float worst = 0f;
        for (int t = 0; t < 60 * 12; t++)
        {
            var mine = bot.Decide(host, 1, Dt) with { UseItem = false, FireSpecial = false };
            sent.Add(mine);
            host.Step(new[] { default, mine }, Dt);
            if (t < 60 || t % 30 != 0) continue;
            var w = new ByteWriter();
            host.WriteState(w);
            var r = new ByteReader(w.Written);
            guest.ReadState(ref r);
            var probe = bot.Decide(host, 1, 0f) with { UseItem = false, FireSpecial = false };
            for (int k = 0; k < Ahead; k++) { guest.PredictOwn(1, probe, Dt); host.Step(new[] { default, probe }, Dt); }
            t += Ahead;
            worst = MathF.Max(worst, Vector2.Distance(host.Racers[1].Position, guest.Racers[1].Position));
        }
        Assert.True(worst < 0.6f, $"{worst:0.00} m daneben");
        Assert.Equal(0, events);
    }

    [Fact]
    public void Ereignisse_und_Punktestand_ueberstehen_das_Netz()
    {
        var events = new List<RaceEvent>
        {
            new(RaceEventKind.Go, -1), new(RaceEventKind.Hit, 3, 1, RaceItem.None, new Vector2(1.5f, -2f), RaceHit.Freeze),
            new(RaceEventKind.ItemUsed, 1, -1, RaceItem.Ticket),
        };
        var w = new ByteWriter();
        RaceSimulation.WriteEvents(w, events);
        var gp = GrandPrix.StartingAt(RaceTrackId.Camping, 6);
        gp.Add(new[] { 2, 1, 0, 3, 4, 5 });
        gp.WriteState(w);
        var back = new List<RaceEvent>();
        var r = new ByteReader(w.Written);
        RaceSimulation.ReadEvents(ref r, back);
        Assert.Equal(events, back);
        var gp2 = GrandPrix.StartingAt(RaceTrackId.Camping, 6);
        gp2.ReadState(ref r);
        Assert.Equal(gp.Standings(), gp2.Standings());
        Assert.Equal((gp.Done, gp.TotalOf(2), gp.LastOf(1)), (gp2.Done, gp2.TotalOf(2), gp2.LastOf(1)));
    }
}
