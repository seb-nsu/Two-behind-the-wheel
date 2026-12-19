using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Run;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Onboarding im Hof (Aufgabe 3.12).</summary>
public class CourtyardTests
{
    private const float Dt = 1f / 60f;
    private static readonly Vector2 InBarrier = (Courtyard.BarrierMin + Courtyard.BarrierMax) / 2f;

    [Fact]
    public void Ohne_Drift_zaehlt_die_Barriere_nicht()
    {
        var h = new Courtyard();
        h.Begin();
        h.Update(InBarrier, drifting: false, Dt);
        Assert.False(h.Drifted);
        h.Update(InBarrier, drifting: true, Dt);
        Assert.True(h.Drifted);
    }

    [Fact]
    public void Durchfahrt_ohne_Drift_meldet_sich()
    {
        var h = new Courtyard();
        h.Begin();
        int missed = 0;
        h.BarrierWithoutDrift += () => missed++;
        h.Update(InBarrier, drifting: false, Dt);
        h.Update(Courtyard.StartPos, drifting: false, Dt);
        Assert.Equal(1, missed);
        h.Update(InBarrier, drifting: true, Dt);
        h.Update(Courtyard.StartPos, drifting: false, Dt);
        Assert.Equal(1, missed);
    }

    [Fact]
    public void Schalter_nur_bei_Treffer_in_der_Naehe()
    {
        var h = new Courtyard();
        h.Begin();
        h.OnBlast(Courtyard.SwitchPos + new Vector2(10f, 0f));
        Assert.False(h.SwitchHit);
        h.OnBlast(Courtyard.SwitchPos + new Vector2(2f, 1f));
        Assert.True(h.SwitchHit);
    }

    [Fact]
    public void Hupen_erst_nach_beiden_Aufgaben_und_fast_gleichzeitig()
    {
        var h = new Courtyard();
        h.Begin();
        h.Horn(0, solo: false);
        h.Horn(1, solo: false);
        Assert.False(h.Honked); // Aufgaben fehlen noch
        h.Update(InBarrier, true, Dt);
        h.OnBlast(Courtyard.SwitchPos);
        h.Horn(0, solo: false);
        for (int i = 0; i < 60; i++) h.Update(Courtyard.StartPos, false, Dt);
        h.Horn(1, solo: false);
        Assert.False(h.Honked); // eine Sekunde auseinander
        for (int i = 0; i < 10; i++) h.Update(Courtyard.StartPos, false, Dt);
        h.Horn(0, solo: false);
        Assert.True(h.GateOpen);
    }

    [Fact]
    public void Durchs_Tor_startet_die_Runde_und_die_Uhr()
    {
        var d = new RunDirector();
        d.Hof.Begin();
        var rng = new DeterministicRandom(1);
        d.Tick(5f, Vector2.Zero, rng, 175f);
        Assert.Equal(0f, d.Time); // Uhr steht im Hof
        bool left = false;
        d.Hof.Left += () => left = true;
        d.Hof.Update(InBarrier, true, Dt);
        d.Hof.OnBlast(Courtyard.SwitchPos);
        d.Hof.Horn(0, solo: true);
        d.Hof.Update(new Vector2(0f, Courtyard.ExitZ - 1f), false, Dt);
        Assert.True(left);
        Assert.False(d.Hof.Active);
        d.Tick(5f, Vector2.Zero, rng, 175f);
        Assert.Equal(5f, d.Time);
    }

    [Fact]
    public void Hof_Stand_geht_ueber_das_Netz()
    {
        var a = new RunDirector();
        a.Hof.Begin();
        a.Hof.OnBlast(Courtyard.SwitchPos);
        var w = new ByteWriter(256);
        a.Write(w);
        var b = new RunDirector();
        var r = new ByteReader(w.ToArray());
        b.Read(ref r);
        Assert.True(b.Hof.Active);
        Assert.True(b.Hof.SwitchHit);
        Assert.False(b.Hof.Drifted);
    }
}
