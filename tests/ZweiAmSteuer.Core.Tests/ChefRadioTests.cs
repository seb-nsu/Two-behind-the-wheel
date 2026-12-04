using Xunit;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Run;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Aufgabe 3.11: Zusatzaufträge der Chefin und Blame-Tracker.</summary>
public class ChefRadioTests
{
    private const float Dt = 1f / 60f;

    private static ChefRadio StartOrder(out float time, out DeterministicRandom rng, bool solo = false)
    {
        var c = new ChefRadio();
        rng = new DeterministicRandom(3);
        time = ChefRadio.OrderTimes[0];
        c.Tick(Dt, time, new ChefSignals { DriverPeer = 1 }, rng, solo);
        return c;
    }

    [Fact]
    public void Auftrag_kommt_zur_Zeit_und_wird_angesagt()
    {
        var c = new ChefRadio();
        var rng = new DeterministicRandom(3);
        c.Tick(Dt, 10f, new ChefSignals { DriverPeer = 1 }, rng, false);
        Assert.Equal(ChefOrder.None, c.Order);
        c.Tick(Dt, ChefRadio.OrderTimes[0], new ChefSignals { DriverPeer = 1 }, rng, false);
        Assert.NotEqual(ChefOrder.None, c.Order);
        Assert.Equal(ChefLine.OrderGiven, c.Line);
        Assert.Equal(c.Order, c.LineOrder);
    }

    [Fact]
    public void Jeder_Auftrag_ist_erfuellbar_und_belohnt()
    {
        for (uint seed = 0; seed < 30; seed++)
        {
            var c = new ChefRadio();
            var rng = new DeterministicRandom(seed);
            int rewards = 0;
            c.OrderCompleted += _ => rewards++;
            var s = new ChefSignals { DriverPeer = 1 };
            c.Tick(Dt, ChefRadio.OrderTimes[0], s, rng, false);
            var order = c.Order;
            for (int i = 0; i < 60 * 40 && c.Order != ChefOrder.None; i++)
            {
                switch (order)
                {
                    case ChefOrder.RunOverGnomes: if (i % 10 == 0) s.RamKills++; break;
                    case ChefOrder.SwapNow: if (i == 30) s.Swaps++; break;
                    case ChefOrder.HookThrows: if (i % 60 == 0) s.HookThrows++; break;
                    case ChefOrder.DriftTime: s.Drifting = true; break;
                }
                c.Tick(Dt, ChefRadio.OrderTimes[0] + i * Dt, s, rng, false);
            }
            Assert.Equal(1, rewards);
            Assert.Equal(ChefLine.OrderDone, c.Line);
        }
    }

    [Fact]
    public void Bremsen_vermasselt_Keine_Bremse()
    {
        for (uint seed = 0; seed < 50; seed++)
        {
            var c = new ChefRadio();
            var rng = new DeterministicRandom(seed);
            c.Tick(Dt, ChefRadio.OrderTimes[0], new ChefSignals { DriverPeer = 1 }, rng, false);
            if (c.Order != ChefOrder.NoBrake) continue;
            c.Tick(Dt, 101f, new ChefSignals { DriverPeer = 1, Braking = true }, rng, false);
            Assert.Equal(ChefOrder.None, c.Order);
            Assert.Equal(1, c.OrdersFailed);
            return;
        }
        Assert.Fail("Kein Keine-Bremse-Auftrag gezogen");
    }

    [Fact]
    public void Solo_kein_Platztausch()
    {
        for (uint seed = 0; seed < 100; seed++)
        {
            var c = StartOrder(out _, out _, solo: true);
            var c2 = new ChefRadio();
            c2.Tick(Dt, ChefRadio.OrderTimes[0], new ChefSignals { DriverPeer = 1 }, new DeterministicRandom(seed), true);
            Assert.NotEqual(ChefOrder.SwapNow, c2.Order);
        }
    }

    [Fact]
    public void Blame_Tracker_rechnet_dem_Fahrer_zu()
    {
        var c = new ChefRadio();
        var rng = new DeterministicRandom(1);
        c.Tick(Dt, 1f, new ChefSignals { DriverPeer = 1 }, rng, false);
        c.Tick(Dt, 1f, new ChefSignals { DriverPeer = 1, DamageTaken = 30f }, rng, false);
        Assert.Equal(ChefLine.HeavyDamage, c.Line);
        Assert.Equal(1, c.LinePeer);
        c.Tick(Dt, 1f, new ChefSignals { DriverPeer = 2, DamageTaken = 35f, Reserve = true }, rng, false);
        Assert.Equal(30f, c.DamageWhileDriving[1]);
        Assert.Equal(5f, c.DamageWhileDriving[2]);
        Assert.Equal(1, c.ReserveWhileDriving[2]);
        Assert.Equal(1, c.WorstDriver);
    }

    [Fact]
    public void Funk_uebersteht_das_Netz()
    {
        var a = StartOrder(out _, out _);
        a.OnVeto(2);
        var w = new ByteWriter();
        a.Write(w);
        var b = new ChefRadio();
        var r = new ByteReader(w.Written);
        b.Read(ref r);
        Assert.Equal(a.Order, b.Order);
        Assert.Equal(a.LineSeq, b.LineSeq);
        Assert.Equal(a.Line, b.Line);
        Assert.Equal(0, r.Remaining);
    }
}
