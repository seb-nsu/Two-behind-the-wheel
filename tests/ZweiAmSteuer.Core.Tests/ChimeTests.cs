using System.IO;
using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Run;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Bimmel des Eiswagens als Spielelement (Spielgefühl Maßnahme 5, 07.12.2026).</summary>
public class ChimeTests
{
    private const float Dt = 1f / 60f;
    private static readonly VehicleSnapshot Still = new(Vector2.Zero, 0f, Vector2.Zero, 2.2f, false, false, false, 0f);

    private static void Run(CombatWorld w, float seconds, Vector2 aim = default, bool fire = false)
    {
        for (int i = 0; i < (int)(seconds / Dt); i++) w.Tick(Still, aim, fire, Dt);
    }

    [Fact]
    public void Bimmel_gibt_Geduld_und_holt_Kunden_heran()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.Customers.Spawn(new Vector2(30f, 0f), IceFlavor.Strawberry);
        w.Customers.Spawn(new Vector2(0f, 70f), IceFlavor.Strawberry); // außer Hörweite
        w.Customers[0].Patience = 10f;
        Assert.Equal(ChimeResult.Rung, w.Chime(Vector2.Zero));
        Assert.True(w.Customers[0].Heard);
        Assert.False(w.Customers[1].Heard);
        Assert.Equal(10f + CombatWorld.ChimePatienceBonus, w.Customers[0].Patience, 2);
        Assert.Equal(1, w.LastChimeHeard);

        Run(w, CombatWorld.ChimeDuration + 1f);
        // Läuft mit ChimeWalkSpeed auf den Wagen zu, so lange die Melodie spielt, und bleibt dann stehen.
        float walked = 30f - w.Customers[0].Pos.X;
        Assert.InRange(walked, CombatWorld.ChimeWalkSpeed * CombatWorld.ChimeDuration - 0.5f, CombatWorld.ChimeWalkSpeed * CombatWorld.ChimeDuration + 0.5f);
        Assert.Equal(70f, w.Customers[1].Pos.Y, 3);
    }

    [Fact]
    public void Kunden_bleiben_vor_dem_Wagen_stehen()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.Customers.Spawn(new Vector2(10f, 0f), IceFlavor.Strawberry);
        w.Chime(Vector2.Zero);
        Run(w, CombatWorld.ChimeDuration);
        Assert.Equal(CombatWorld.ChimeWalkStop, w.Customers[0].Pos.X, 2);
    }

    [Fact]
    public void Pause_nach_dem_Bimmeln()
    {
        var w = new CombatWorld { SpawningEnabled = false, CustomersEnabled = false };
        Assert.True(w.ChimeReady);
        Assert.Equal(ChimeResult.Rung, w.Chime(Vector2.Zero));
        byte seq = w.ChimeSeq;
        Assert.Equal(ChimeResult.CoolingDown, w.Chime(Vector2.Zero));
        Assert.Equal(seq, w.ChimeSeq);
        Run(w, CombatWorld.ChimeCooldown - 0.5f);
        Assert.False(w.ChimeReady);
        Run(w, 1f);
        Assert.True(w.ChimeReady);
        Assert.Equal(ChimeResult.Rung, w.Chime(Vector2.Zero));
        Assert.Equal(2, w.Report.Chimes);
    }

    [Fact]
    public void Ohne_Kundschaft_ruft_die_Bimmel_einen_Kunden_in_die_Naehe()
    {
        var w = new CombatWorld { SpawningEnabled = true };
        Assert.Equal(0, w.Customers.Count);
        w.Chime(Vector2.Zero);
        Run(w, CombatWorld.ChimeCallDelay + 0.2f);
        Assert.Equal(1, w.Customers.Count);
        var c = w.Customers[0];
        Assert.True(c.Heard);
        Assert.InRange(c.Pos.Length(), CombatWorld.ChimeCallMin - CombatWorld.ChimeWalkSpeed, CombatWorld.ChimeCallMax);
    }

    [Fact]
    public void Bimmel_Kunde_zahlt_extra()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        int tips = 0, chimed = 0;
        w.CustomerServed += t => tips += t;
        w.ChimeCustomerServed += () => chimed++;
        w.Customers.Spawn(new Vector2(0f, -9f), IceFlavor.Strawberry, heard: true);
        Run(w, 1.5f, new Vector2(0f, -9f), fire: true);
        Assert.Equal(1, w.Report.OrdersServed);
        Assert.Equal(1, w.Report.ChimeServes);
        Assert.Equal(1, chimed);
        Assert.Equal(CombatWorld.CustomerTips + CombatWorld.ChimeBonusTips, tips);
    }

    [Fact]
    public void Bimmel_ohne_Verkauf_ist_verschwendet()
    {
        var w = new CombatWorld { SpawningEnabled = false, CustomersEnabled = false };
        int wasted = 0;
        w.ChimeWasted += () => wasted++;
        w.Chime(Vector2.Zero);
        Run(w, CombatWorld.ChimeServeWindow - 0.5f);
        Assert.Equal(0, wasted);
        Run(w, 1f);
        Assert.Equal(1, wasted);
        Assert.Equal(1, w.Report.ChimesWasted);
    }

    [Fact]
    public void Bimmel_lockt_Gegner_im_Umkreis()
    {
        var a = new CombatWorld { SpawningEnabled = false, CustomersEnabled = false };
        var b = new CombatWorld { SpawningEnabled = false, CustomersEnabled = false };
        a.Enemies.Spawn(new Vector2(30f, 0f));
        b.Enemies.Spawn(new Vector2(30f, 0f));
        a.Enemies.Spawn(new Vector2(0f, 80f)); // außer Hörweite
        b.Enemies.Spawn(new Vector2(0f, 80f));
        b.Chime(Vector2.Zero);
        Assert.Equal(1, b.LastChimeLured);
        Run(a, 2f);
        Run(b, 2f);
        float walkedA = 30f - a.Enemies[0].Pos.X, walkedB = 30f - b.Enemies[0].Pos.X;
        Assert.InRange(walkedB / walkedA, CombatWorld.ChimeLure - 0.02f, CombatWorld.ChimeLure + 0.02f);
        Assert.Equal(a.Enemies[1].Pos.Y, b.Enemies[1].Pos.Y, 3);
        // Nach der Melodie wieder normales Tempo.
        Run(b, CombatWorld.ChimeDuration);
        Assert.Equal(1f, b.Enemies.LureFactor);
    }

    [Fact]
    public void Bimmel_Kunde_gibt_Extrapunkte_in_der_Wertung()
    {
        var plain = new ShiftScore();
        var chimed = new ShiftScore();
        plain.Tick(Dt, new ShiftSignals());
        chimed.Tick(Dt, new ShiftSignals());
        plain.Tick(Dt, new ShiftSignals { Served = 1 });
        chimed.Tick(Dt, new ShiftSignals { Served = 1, ChimeServes = 1 });
        Assert.Equal(plain.Chain, chimed.Chain);
        Assert.True(chimed.Score > plain.Score);
    }

    [Fact]
    public void Muellwagen_hat_keine_Bimmel()
    {
        var w = new CombatWorld { SpawningEnabled = false, Vehicle = ZweiAmSteuer.Core.Vehicle.VehicleKind.GarbageTruck };
        w.Customers.Spawn(new Vector2(20f, 0f), IceFlavor.Strawberry);
        Assert.False(w.ChimeReady);
        Assert.Equal(ChimeResult.NoChime, w.Chime(Vector2.Zero));
        Assert.False(w.Customers[0].Heard);
        Assert.Equal(0, w.Report.Chimes);
    }
}
