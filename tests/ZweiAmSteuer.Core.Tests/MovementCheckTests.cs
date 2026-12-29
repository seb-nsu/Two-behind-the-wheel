using System;
using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Diagnostics;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Bewegungsprüfer: Jede Fehlerart mit einer gebauten Bewegung, dazu saubere Bewegungen ohne Fund.</summary>
public class MovementCheckTests
{
    private const float Dt = 1f / 60f;

    /// <summary>Zwei Sekunden Bewegung durch den Prüfer schicken.</summary>
    private static MovementCheck Run(Func<int, MovementSample> at, int ticks = 120)
    {
        var c = new MovementCheck();
        for (int t = 0; t < ticks; t++) c.Feed((uint)(100 + t), at(t));
        c.Finish();
        return c;
    }

    private static float Hop(int t) => MathF.Abs(MathF.Sin(t * Dt * 9f)) * 0.22f;
    private static MovementSample Walk(int t) => new(1, "Zwerg", new Vector2(3.6f * t * Dt, 0f), Hop(t), new[] { Hop(t) });

    [Fact]
    public void Hoppelnder_Zwerg_ist_sauber()
    {
        var c = Run(Walk);
        Assert.Empty(c.Findings);
        Assert.Equal(120, c.SamplesByKind["Zwerg"]);
    }

    [Fact]
    public void Rutschen_wird_gemeldet()
    {
        var f = Assert.Single(Run(t => Walk(t) with { Pose = new[] { 0f }, Bottom = 0f }).Findings);
        Assert.Equal(MovementFault.Sliding, f.Fault);
        Assert.Equal(3.6f, f.Peak, 1);
        Assert.InRange(f.Seconds, 1.8f, 2.1f);
        Assert.Equal(101u, f.Tick);
    }

    [Fact]
    public void Starre_Haltung_wird_gemeldet_aber_nicht_wenn_sie_festgehalten_wird()
    {
        MovementSample Still(int t) => new(1, "Zwerg", Vector2.Zero, 0f, new[] { 1f });
        Assert.Equal(MovementFault.RigidPose, Assert.Single(Run(Still).Findings).Fault);
        Assert.Empty(Run(t => Still(t) with { Held = true }).Findings);
        Assert.Empty(Run(Still, ticks: 40).Findings); // kurz stillstehen darf jeder
    }

    [Fact]
    public void Schweben_wird_gemeldet_aber_nicht_bei_Fliegern()
    {
        MovementSample High(int t) => Walk(t) with { Bottom = 0.5f + Hop(t) };
        var f = Assert.Single(Run(High).Findings);
        Assert.Equal(MovementFault.Floating, f.Fault);
        Assert.InRange(f.Peak, 0.6f, 0.75f);
        Assert.Empty(Run(t => High(t) with { Airborne = true }).Findings);
    }

    [Fact]
    public void Einsinken_wird_gemeldet_aber_nicht_beim_Graben()
    {
        MovementSample Low(int t) => Walk(t) with { Bottom = -0.6f };
        Assert.Equal(MovementFault.Sinking, Assert.Single(Run(Low).Findings).Fault);
        Assert.Empty(Run(t => Low(t) with { Hidden = true }).Findings);
    }

    [Fact]
    public void Zittern_wird_gemeldet_aber_nicht_als_Ansage()
    {
        MovementSample Shaky(int t) => Walk(t) with { Ground = new Vector2(t % 2 * 0.1f, 0f) };
        var f = Assert.Single(Run(Shaky).Findings);
        Assert.Equal(MovementFault.Jitter, f.Fault);
        Assert.Empty(Run(t => Shaky(t) with { Shakes = true }).Findings);
        Assert.Empty(Run(t => Shaky(t) with { Ground = new Vector2(t % 2 * 0.01f, 0f) }).Findings); // unsichtbar klein
    }

    [Fact]
    public void Sprung_in_einem_Bild_wird_gemeldet()
    {
        var f = Assert.Single(Run(t => Walk(t) with { Ground = new Vector2(3.6f * t * Dt + (t >= 60 ? 4f : 0f), 0f) }).Findings);
        Assert.Equal(MovementFault.Jump, f.Fault);
        Assert.Equal(160u, f.Tick);
    }

    [Fact]
    public void Neue_Figur_mit_alter_Nummer_ist_kein_Sprung()
    {
        var c = new MovementCheck();
        c.Feed(1, Walk(0));
        c.Feed(5, Walk(0) with { Ground = new Vector2(40f, 0f) }); // war zwischendurch weg
        c.Feed(6, Walk(1) with { Kind = "Krabbe", Ground = new Vector2(80f, 0f) });
        c.Finish();
        Assert.Empty(c.Findings);
    }

    [Fact]
    public void Liste_fasst_je_Fehlerart_und_Figur_zusammen()
    {
        var c = new MovementCheck();
        for (int t = 0; t < 120; t++)
            for (int id = 1; id <= 3; id++) c.Feed((uint)t, Walk(t) with { Id = id, Pose = new[] { 0f }, Bottom = 0f });
        c.Finish();
        string line = Assert.Single(c.ToList());
        Assert.StartsWith("Rutschen · Zwerg · 3-mal, längstens 2.0 s, höchstens 3.6", line);
        foreach (MovementFault f in Enum.GetValues<MovementFault>()) Assert.NotEmpty(MovementCheck.Name(f));
    }
}
