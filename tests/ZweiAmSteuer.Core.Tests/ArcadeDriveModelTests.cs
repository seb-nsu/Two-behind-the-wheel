using System;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Events;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Tests;

public class ArcadeDriveModelTests
{
    private const float Dt = 1f / 60f;

    private static void Run(ArcadeDriveModel m, DriverControls c, float seconds)
    {
        int ticks = (int)MathF.Round(seconds / Dt);
        for (int i = 0; i < ticks; i++) m.Step(c, Dt);
    }

    private static readonly DriverControls Gas = new(0f, 1f, 0f, false, false);

    [Fact]
    public void Beschleunigt_bis_Hoechstgeschwindigkeit_und_nicht_darueber()
    {
        var m = new ArcadeDriveModel(DriveTuning.IceCreamTruck);
        Run(m, Gas, 5f);
        Assert.InRange(m.ForwardSpeed, m.Tuning.MaxSpeed - 0.01f, m.Tuning.MaxSpeed + 0.01f);
        Assert.True(m.Velocity.Y < 0f, "Heading 0 fährt nach −Z");
    }

    [Fact]
    public void Bremst_und_faehrt_dann_rueckwaerts()
    {
        var m = new ArcadeDriveModel(DriveTuning.IceCreamTruck);
        Run(m, Gas, 3f);
        Run(m, new DriverControls(0f, 0f, 1f, false, false), 0.6f);
        Assert.True(m.ForwardSpeed < 2f);
        Run(m, new DriverControls(0f, 0f, 1f, false, false), 3f);
        Assert.InRange(m.ForwardSpeed, -m.Tuning.MaxReverseSpeed - 0.01f, -1f);
    }

    [Fact]
    public void Lenkt_im_Stand_nicht()
    {
        var m = new ArcadeDriveModel(DriveTuning.IceCreamTruck);
        Run(m, new DriverControls(1f, 0f, 0f, false, false), 1f);
        Assert.Equal(0f, m.Heading);
    }

    [Fact]
    public void Lenken_nach_links_dreht_positiv()
    {
        var m = new ArcadeDriveModel(DriveTuning.IceCreamTruck);
        Run(m, Gas, 2f);
        Run(m, new DriverControls(-1f, 1f, 0f, false, false), 0.3f);
        Assert.True(m.Heading > 0.2f);
    }

    [Fact]
    public void Hohe_Haftung_ohne_Drift_kaum_Querrutschen()
    {
        var m = new ArcadeDriveModel(DriveTuning.IceCreamTruck);
        Run(m, Gas, 3f);
        Run(m, new DriverControls(1f, 1f, 0f, false, false), 1f);
        Assert.True(MathF.Abs(m.LateralSpeed) < 3f, $"Quer {m.LateralSpeed}");
    }

    [Fact]
    public void Drift_bricht_Heck_aus_und_verbreitert_Rammzone()
    {
        var m = new ArcadeDriveModel(DriveTuning.IceCreamTruck);
        Run(m, Gas, 3f);
        Run(m, new DriverControls(1f, 1f, 0f, true, false), 0.5f);
        Assert.True(m.IsDrifting);
        Assert.True(MathF.Abs(m.LateralSpeed) > 3f, $"Quer {m.LateralSpeed}");
        Assert.Equal(m.Tuning.RamWidthDrifting, m.RamWidth);
    }

    [Fact]
    public void Drift_unter_Ladezeit_gibt_keinen_Turbo()
    {
        var bus = new GameplayEventBus();
        float ended = -1f;
        bus.DriftEnded += t => ended = t;
        var m = new ArcadeDriveModel(DriveTuning.IceCreamTruck, bus);
        Run(m, Gas, 3f);
        Run(m, new DriverControls(1f, 1f, 0f, true, false), 1.0f);
        Run(m, Gas, Dt);
        Assert.False(m.IsDrifting);
        Assert.False(m.IsTurbo);
        Assert.InRange(ended, 0.9f, 1.1f);
    }

    [Fact]
    public void Drift_ueber_1_5_s_gibt_2_s_Turbo_beim_Loslassen()
    {
        var m = new ArcadeDriveModel(DriveTuning.IceCreamTruck);
        Run(m, Gas, 3f);
        Run(m, new DriverControls(0.6f, 1f, 0f, true, false), 1.6f);
        Assert.True(m.IsDrifting, $"Tempo {m.ForwardSpeed}");
        Assert.True(m.DriftCharged);
        Run(m, Gas, Dt);
        Assert.True(m.IsTurbo);
        Assert.InRange(m.TurboTimeLeft, 1.9f, 2.0f);
        Run(m, Gas, 1.5f);
        Assert.True(m.ForwardSpeed > m.Tuning.MaxSpeed * 1.1f, $"Turbo-Tempo {m.ForwardSpeed}");
        Run(m, Gas, 0.6f);
        Assert.False(m.IsTurbo);
    }

    [Fact]
    public void Turbo_ist_immun_gegen_Verlangsamung()
    {
        var m = new ArcadeDriveModel(DriveTuning.IceCreamTruck) { ExternalSpeedMultiplier = 0.5f };
        Assert.Equal(m.Tuning.MaxSpeed * 0.5f, m.CurrentMaxSpeed, 3);
        m.StartTurbo(2f);
        Assert.Equal(m.Tuning.MaxSpeed * m.Tuning.TurboSpeedMultiplier, m.CurrentMaxSpeed, 3);
    }

    [Fact]
    public void Rotate_dreht_Geschwindigkeit_mit()
    {
        var m = new ArcadeDriveModel(DriveTuning.IceCreamTruck);
        Run(m, Gas, 2f);
        float speed = m.ForwardSpeed;
        m.Rotate(MathF.PI / 2f);
        Assert.Equal(speed, m.ForwardSpeed, 3);
        Assert.Equal(0f, m.LateralSpeed, 3);
        Assert.True(m.Velocity.X < 0f, "90° links von −Z ist −X");
    }

    [Fact]
    public void Gleiche_Eingaben_ergeben_gleichen_Zustand()
    {
        var a = new ArcadeDriveModel(DriveTuning.IceCreamTruck);
        var b = new ArcadeDriveModel(DriveTuning.IceCreamTruck);
        var rng = new Random(7);
        for (int i = 0; i < 600; i++)
        {
            var c = new DriverControls((float)rng.NextDouble() * 2 - 1, (float)rng.NextDouble(), 0f, rng.Next(4) == 0, false);
            a.Step(c, Dt);
            b.Step(c, Dt);
        }
        Assert.Equal(a.Velocity, b.Velocity);
        Assert.Equal(a.Heading, b.Heading);
    }

    [Fact]
    public void In_der_Luft_kein_Antrieb()
    {
        var m = new ArcadeDriveModel(DriveTuning.IceCreamTruck) { Velocity = new Vector2(0f, -10f) };
        for (int i = 0; i < 30; i++) m.Step(Gas, Dt, grounded: false);
        Assert.Equal(10f, m.ForwardSpeed, 3);
    }
}
