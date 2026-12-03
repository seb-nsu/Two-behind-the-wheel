using Xunit;
using ZweiAmSteuer.Core.Events;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Tests;

public class RoofJumpControllerTests
{
    private static void Run(RoofJumpController c, float seconds)
    {
        const float dt = 1f / 60f;
        for (float t = 0; t < seconds - 1e-4f; t += dt) c.Update(dt);
    }

    [Fact]
    public void Anfrage_verfaellt_nach_1_5_s()
    {
        var c = new RoofJumpController();
        bool expired = false;
        c.RequestExpired += () => expired = true;
        Assert.True(c.Press(SeatRole.Driver, solo: false));
        Assert.Equal(RoofJumpState.Requested, c.State);
        Run(c, 1.4f);
        Assert.Equal(RoofJumpState.Requested, c.State);
        Run(c, 0.2f);
        Assert.Equal(RoofJumpState.Ready, c.State);
        Assert.True(expired);
    }

    [Fact]
    public void Eigene_Taste_bestaetigt_nicht()
    {
        var c = new RoofJumpController();
        c.Press(SeatRole.Driver, false);
        Assert.False(c.Press(SeatRole.Driver, false));
        Assert.Equal(RoofJumpState.Requested, c.State);
    }

    [Fact]
    public void Partner_bestaetigt_Sprung_mit_Tausch_Unverwundbarkeit_und_Abklingzeit()
    {
        var c = new RoofJumpController();
        bool? landedSwap = null;
        c.Landed += s => landedSwap = s;
        c.Press(SeatRole.Gunner, false);
        Assert.True(c.Press(SeatRole.Driver, false));
        Assert.True(c.IsJumping);
        Assert.True(c.IsInvulnerable);
        Run(c, 0.65f);
        Assert.True(c.IsJumping);
        Assert.False(c.IsInvulnerable);
        Run(c, 0.2f);
        Assert.Equal(true, landedSwap);
        Assert.Equal(RoofJumpState.Cooldown, c.State);
        Assert.False(c.Press(SeatRole.Driver, false));
        Run(c, 11.0f);
        Assert.Equal(RoofJumpState.Cooldown, c.State); // 12 s ab Sprungbeginn
        Run(c, 0.2f);
        Assert.Equal(RoofJumpState.Ready, c.State);
    }

    [Fact]
    public void Solo_springt_sofort_ohne_Tausch()
    {
        var c = new RoofJumpController();
        bool? landedSwap = null;
        c.Landed += s => landedSwap = s;
        Assert.True(c.Press(SeatRole.Driver, solo: true));
        Assert.True(c.IsJumping);
        Run(c, 0.9f);
        Assert.Equal(false, landedSwap);
    }

    [Fact]
    public void Lieferstopp_Tausch_verbraucht_keine_Abklingzeit()
    {
        var c = new RoofJumpController();
        c.ForceSwapJump();
        Assert.True(c.SwapsRoles);
        Run(c, 0.9f);
        Assert.Equal(RoofJumpState.Ready, c.State);
        Assert.True(c.Press(SeatRole.Driver, false));
    }
}
