using System;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Tests;

public class BodySpringTests
{
    private const float Dt = 1f / 60f;
    private static readonly Vector2 Fwd = new(0f, -1f), Right = new(1f, 0f);

    [Fact]
    public void Kurve_neigt_nach_aussen_und_federt_zurueck()
    {
        var s = new BodySpring();
        // Kreisfahrt nach rechts: Beschleunigung zeigt nach rechts.
        var v = new Vector2(0f, -10f);
        for (int i = 0; i < 30; i++)
        {
            v += Right * 15f * Dt;
            s.Step(v, Fwd, Right, Dt);
        }
        Assert.True(s.Roll < -0.05f);
        for (int i = 0; i < 180; i++) s.Step(v, Fwd, Right, Dt);
        Assert.True(MathF.Abs(s.Roll) < 0.01f);
    }

    [Fact]
    public void Bremsen_nickt_nach_vorn_begrenzt()
    {
        var s = new BodySpring();
        var v = new Vector2(0f, -20f);
        s.Step(v, Fwd, Right, Dt);
        float minPitch = 0f;
        for (int i = 0; i < 20; i++)
        {
            v -= Fwd * 30f * Dt;
            s.Step(v, Fwd, Right, Dt);
            minPitch = Math.Max(minPitch, s.Pitch);
        }
        Assert.True(minPitch > 0.05f);
        Assert.True(minPitch <= s.MaxTilt * 1.6f);
    }

    [Fact]
    public void Stoss_schwingt_nach()
    {
        var s = new BodySpring();
        s.Kick(3f);
        bool overshoot = false;
        float max = 0f;
        for (int i = 0; i < 120; i++)
        {
            s.Step(Vector2.Zero, Fwd, Right, Dt);
            max = Math.Max(max, s.Squash);
            if (s.Squash < -0.005f) overshoot = true;
        }
        Assert.True(max > 0.1f);
        Assert.True(overshoot); // federt über die Ruhelage hinaus
        Assert.True(MathF.Abs(s.Squash) < 0.05f);
    }

    [Fact]
    public void Stauchen_ist_schneller_als_Neigen_und_neigen_schwingt_kaum_nach()
    {
        var s = new BodySpring();
        Assert.True(s.SquashStiffness > s.Stiffness * 4f);
        // Neigen nach einem seitlichen Stoß: höchstens ein kleiner Überschwinger (z 0,65).
        s.Kick(0f, 1f);
        float max = 0f, min = 0f;
        for (int i = 0; i < 120; i++)
        {
            s.Step(Vector2.Zero, Fwd, Right, Dt);
            max = Math.Max(max, s.Roll);
            min = Math.Min(min, s.Roll);
        }
        Assert.True(max > 0.02f);
        Assert.True(-min < max * 0.15f);
    }
}
