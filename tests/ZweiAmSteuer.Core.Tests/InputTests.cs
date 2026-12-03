using System;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Events;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.Core.Tests;

public class InputTests
{
    [Fact]
    public void Paket_uebersteht_Serialisierung()
    {
        var p = new PlayerInputPacket
        {
            Tick = 123456,
            StickLeft = new Vector2(-0.5f, 1f),
            Primary = 0.75f,
            Secondary = 0f,
            AimWorldXZ = new Vector2(12.5f, -40.25f),
            Buttons = InputButtons.Drift | InputButtons.Swap | InputButtons.KeyboardMouse,
        };
        Span<byte> buf = stackalloc byte[PlayerInputPacket.SerializedSize];
        p.WriteTo(buf);
        var q = PlayerInputPacket.ReadFrom(buf);
        Assert.Equal(p.Tick, q.Tick);
        Assert.Equal(p.StickLeft.X, q.StickLeft.X, 3);
        Assert.Equal(p.StickLeft.Y, q.StickLeft.Y, 3);
        Assert.Equal(p.Primary, q.Primary, 3);
        Assert.Equal(p.AimWorldXZ, q.AimWorldXZ);
        Assert.Equal(p.Buttons, q.Buttons);
    }

    [Fact]
    public void Gamepad_Koop_Trigger_bedeuten_je_nach_Sitz_Gas_oder_Feuer()
    {
        var p = new PlayerInputPacket { Primary = 1f, Secondary = 0.8f, StickLeft = new Vector2(0.3f, 0f) };
        var d = ControlInterpreter.AsDriver(p);
        Assert.Equal(1f, d.Throttle);
        Assert.Equal(0.8f, d.Brake);
        Assert.Equal(0.3f, d.Steer);
        var g = ControlInterpreter.AsGunner(p);
        Assert.True(g.Fire);
        Assert.True(g.Hook);
    }

    [Fact]
    public void Tastatur_Fahrer_gibt_mit_W_Gas()
    {
        var p = new PlayerInputPacket { StickLeft = new Vector2(-1f, -1f), Buttons = InputButtons.KeyboardMouse };
        var d = ControlInterpreter.AsDriver(p);
        Assert.Equal(1f, d.Throttle);
        Assert.Equal(0f, d.Brake);
        Assert.Equal(-1f, d.Steer);
    }

    [Fact]
    public void Solo_Gamepad_hat_Auto_Gas_und_Greifhaken_auf_Schultertaste()
    {
        var p = new PlayerInputPacket { Buttons = InputButtons.Solo };
        Assert.Equal(1f, ControlInterpreter.AsDriver(p).Throttle);
        p.Secondary = 1f;
        var d = ControlInterpreter.AsDriver(p);
        Assert.Equal(0f, d.Throttle);
        Assert.Equal(1f, d.Brake);
        Assert.False(ControlInterpreter.AsGunner(p).Hook);
        p.Buttons |= InputButtons.Hook;
        Assert.True(ControlInterpreter.AsGunner(p).Hook);
    }

    [Fact]
    public void Sitztausch_meldet_neuen_Fahrer()
    {
        var bus = new GameplayEventBus();
        (int, int) got = default;
        bus.RoleSwapped += (d, g) => got = (d, g);
        var seats = new SeatAssignment(1, 2, bus);
        seats.Swap();
        Assert.Equal((2, 1), got);
        Assert.Equal(SeatRole.Driver, seats.RoleOf(2));
    }

    [Fact]
    public void Solo_tauscht_nicht()
    {
        var seats = new SeatAssignment(1, 1);
        seats.Swap();
        Assert.True(seats.IsSolo);
        Assert.Equal(1, seats.DriverPeer);
    }

    [Theory]
    [InlineData(CollisionTier.Light, false, false, ImpactOutcome.Break)]
    [InlineData(CollisionTier.Medium, false, false, ImpactOutcome.Block)]
    [InlineData(CollisionTier.Medium, true, false, ImpactOutcome.Break)]
    [InlineData(CollisionTier.Medium, false, true, ImpactOutcome.Break)]
    [InlineData(CollisionTier.Heavy, true, true, ImpactOutcome.Slide)]
    public void Drei_Stufen_Kollision(CollisionTier tier, bool drift, bool turbo, ImpactOutcome expected)
    {
        Assert.Equal(expected, ImpactRules.Resolve(tier, drift, turbo));
    }

    [Fact]
    public void Katapult_zielt_auf_Zentrum()
    {
        var v = ImpactRules.CatapultVelocity(new Vector2(170f, 0f), Vector2.Zero, 30f);
        Assert.Equal(-30f, v.X, 3);
        Assert.Equal(0f, v.Y, 3);
    }
}
