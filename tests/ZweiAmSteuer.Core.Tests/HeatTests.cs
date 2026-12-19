using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Überhitzung und aktives Nachladen des Softeis-Werfers.</summary>
public class HeatTests
{
    private const float Dt = 1f / 60f;
    private static readonly VehicleSnapshot Still = new(Vector2.Zero, 0f, Vector2.Zero, 2.2f, false, false, false, 0f);
    private static readonly Vector2 Aim = new(0f, -10f);

    /// <summary>Werfer mit Überdruck-Ventil: nur dann überhitzt er (Gutachten 18.12.2026, Punkt 10).</summary>
    private static CombatWorld WithValve()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.Stats.Add(StatId.SoftServeOverheat, new StatModifier(StatModifierKind.Flat, 1f, "card:ueberdruck_ventil#1"));
        return w;
    }

    private static CombatWorld HeatUp()
    {
        var w = WithValve();
        for (int i = 0; i < 600 && !w.Overheated; i++) w.Tick(Still, Aim, true, Dt);
        Assert.True(w.Overheated);
        return w;
    }

    [Fact]
    public void Dauerfeuer_ueberhitzt_nach_etwa_vier_Sekunden()
    {
        var w = WithValve();
        int ticks = 0;
        while (!w.Overheated && ticks < 600) { w.Tick(Still, Aim, true, Dt); ticks++; }
        Assert.InRange(ticks / 60f, 3.5f, 5f);
        for (int i = 0; i < 30; i++) w.Tick(Still, Aim, true, Dt);
        Assert.True(w.Overheated); // Halten hilft nicht: kein Schuss, die Hitze fällt nur
        Assert.True(w.Heat < 0.9f);
    }

    [Fact]
    public void Loslassen_kuehlt_ab()
    {
        var w = WithValve();
        for (int i = 0; i < 120; i++) w.Tick(Still, Aim, true, Dt);
        float hot = w.Heat;
        for (int i = 0; i < 60; i++) w.Tick(Still, Aim, false, Dt);
        Assert.False(w.Overheated);
        Assert.True(w.Heat < hot - 0.3f);
    }

    [Fact]
    public void Perfektes_Nachladen_kuehlt_sofort_und_gibt_Bonus()
    {
        var w = HeatUp();
        while (!w.InReloadWindow) w.Tick(Still, Aim, false, Dt);
        w.Tick(Still, Aim, true, Dt);
        Assert.False(w.Overheated);
        Assert.True(w.HotStreak > 0f);
        Assert.Equal(1, w.PerfectReloads);
    }

    [Fact]
    public void Daneben_gedrueckt_klemmt_und_dauert_laenger()
    {
        var normal = HeatUp();
        int normalTicks = 0;
        normal.Tick(Still, Aim, false, Dt);
        while (normal.Overheated) { normal.Tick(Still, Aim, false, Dt); normalTicks++; }

        var jam = HeatUp();
        jam.Tick(Still, Aim, false, Dt);
        jam.Tick(Still, Aim, true, Dt); // viel zu früh
        Assert.True(jam.Jammed);
        Assert.Equal(1, jam.FailedReloads);
        int jamTicks = 0;
        while (jam.Overheated) { jam.Tick(Still, Aim, false, Dt); jamTicks++; }
        Assert.True(jamTicks > normalTicks * 1.5f);
    }

    [Fact]
    public void Kuehlbox_kuehlt_schneller()
    {
        var w = HeatUp();
        w.Stats.Add(StatId.SoftServeCooling, new StatModifier(StatModifierKind.PercentAdditive, 0.5f, "t"));
        int ticks = 0;
        while (w.Overheated) { w.Tick(Still, Aim, false, Dt); ticks++; }
        Assert.InRange(ticks / 60f, 1.4f, 1.9f);
    }

    [Fact]
    public void Ohne_Karte_ueberhitzt_der_Werfer_nicht()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        Assert.False(w.HeatEnabled);
        for (int i = 0; i < 600; i++) w.Tick(Still, Aim, true, Dt);
        Assert.False(w.Overheated);
        Assert.Equal(0, w.Overheats);
    }

    [Fact]
    public void Mit_Hitze_immer_wie_frueher()
    {
        var w = new CombatWorld { SpawningEnabled = false, HeatAlways = true };
        for (int i = 0; i < 600 && !w.Overheated; i++) w.Tick(Still, Aim, true, Dt);
        Assert.True(w.Overheated);
    }
}
