using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Strandpromenade (Aufgabe 3.8): Schirm-Speer, Sonnencreme, Sandburg, Wasser.</summary>
public class BeachTests
{
    private const float Dt = 1f / 60f;
    private static readonly VehicleSnapshot Far = new(new Vector2(0f, 80f), 0f, Vector2.Zero, 2.2f, false, false, false, 0f);

    [Fact]
    public void Schirm_Speer_trifft_eine_Gruppe()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        for (int k = 0; k < 4; k++) w.Enemies.Spawn(new Vector2(10f + (k % 2) * 0.8f, (k / 2) * 0.8f));
        w.ThrowUmbrella(Vector2.Zero, new Vector2(1f, 0f));
        for (int i = 0; i < 30; i++) w.Tick(Far, Vector2.Zero, false, Dt);
        Assert.Equal(4, w.Report.KillsBy(DamageSource.Prop));
    }

    [Fact]
    public void Sonnencreme_bremst_Gegner_und_macht_den_Wagen_schneller()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.SpillSunscreen(new Vector2(20f, 0f), new Vector2(1f, 0f));
        Assert.Equal(3, w.Hazards.Items.ToArray().Count(h => h.Kind == HazardKind.Sunscreen));
        w.Enemies.Spawn(new Vector2(20f, 0f));
        w.Tick(Far, Vector2.Zero, false, Dt);
        Assert.True(w.Enemies[0].SlowTimer > 0f);
        Assert.Equal(CombatWorld.SunscreenSpeedFactor, w.SurfaceSpeedFactor(new Vector2(21f, 0f), inWater: false));
        Assert.Equal(1f, w.SurfaceSpeedFactor(new Vector2(-50f, 0f), inWater: false));
        Assert.Equal(CombatWorld.WaterSpeedFactor, w.SurfaceSpeedFactor(new Vector2(-50f, 0f), inWater: true));
    }

    [Fact]
    public void Sonnencreme_brennt_wie_Oel()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.SpillSunscreen(new Vector2(20f, 0f), Vector2.Zero);
        w.Hazards.Spawn(new Vector2(20f, 0f), HazardKind.Fire, 1f, 2f);
        w.Tick(Far, Vector2.Zero, false, Dt);
        Assert.DoesNotContain(w.Hazards.Items.ToArray(), h => h.Kind == HazardKind.Sunscreen && h.Life > 0f);
    }

    [Fact]
    public void Sandburg_gibt_Trinkgeld_und_Eiswuerfel()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        int tips = w.CrackSandcastle(new Vector2(30f, 30f));
        Assert.Equal(CombatWorld.SandcastleTips, tips);
        Assert.Equal(5, w.Drops.Count);
        Assert.Contains(w.Drops.Items.ToArray(), d => d.Kind == DropKind.XpGold);
    }

    [Fact]
    public void Wasser_und_Freiflaechen()
    {
        Assert.True(BeachLayout.IsInWater(new Vector2(140f, 0f)));
        Assert.False(BeachLayout.IsInWater(new Vector2(0f, 0f)));
        Assert.True(BeachLayout.IsReserved(new Vector2(0f, -60f)));
        Assert.False(BeachLayout.IsReserved(new Vector2(60f, -60f)));
    }

    [Fact]
    public void Untergrund_kann_schneller_machen_Turbo_bleibt_vorn()
    {
        var m = new ArcadeDriveModel(new DriveTuning());
        float baseMax = m.CurrentMaxSpeed;
        m.ExternalSpeedMultiplier = CombatWorld.SunscreenSpeedFactor;
        Assert.Equal(baseMax * 1.25f, m.CurrentMaxSpeed, 3);
        m.ExternalSpeedMultiplier = 3f;
        Assert.Equal(baseMax * 1.5f, m.CurrentMaxSpeed, 3);
    }
}
