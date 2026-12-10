using System.Collections.Generic;
using System.Linq;
using Xunit;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Einsteiger-Tipps der ersten Schichten (Tutorial-Runde 10.12.2026).</summary>
public class ShiftHintsTests
{
    private const float Dt = 1f / 60f;

    private static HintSignals Calm(float time, VehicleKind v = VehicleKind.IceCreamTruck, bool solo = false) => new()
    {
        Time = time, Solo = solo, Vehicle = v, Fuel = 1f, HpFraction = 1f,
    };

    /// <summary>Läuft <paramref name="seconds"/> mit festen Signalen (Zeit läuft mit) und sammelt die gezeigten Tipps.</summary>
    private static List<HintId> Run(ShiftHints h, HintSignals s, float seconds)
    {
        var shown = new List<HintId>();
        h.Shown += shown.Add;
        float start = s.Time;
        for (float t = 0f; t < seconds; t += Dt)
        {
            s.Time = start + t;
            h.Tick(Dt, s);
        }
        return shown;
    }

    [Fact]
    public void Erst_die_Rollen_dann_nach_Pause_der_Wagen_Tipp_beim_ersten_Kunden()
    {
        var h = new ShiftHints();
        var s = Calm(0f);
        Assert.Empty(Run(h, s, ShiftHints.FirstAt - 0.1f));
        var shown = Run(h, Calm(ShiftHints.FirstAt), 1f);
        Assert.Equal(new[] { HintId.Roles }, shown);

        // Kunde wartet: Wagen-Tipp erst nach Anzeigezeit und Pause.
        s = Calm(10f);
        s.CustomersWaiting = 1;
        shown = Run(h, s, ShiftHints.ShowSeconds + ShiftHints.GapSeconds + 1f);
        Assert.Equal(new[] { HintId.VehicleTask }, shown);
        Assert.True(h.HasSeenVehicle(VehicleKind.IceCreamTruck));
        Assert.False(h.HasSeenVehicle(VehicleKind.GarbageTruck));
    }

    [Fact]
    public void Wagen_Tipp_kommt_ohne_Kunden_spaetestens_nach_Frist()
    {
        var h = new ShiftHints(1 << (int)HintId.Roles);
        Assert.Empty(Run(h, Calm(20f), ShiftHints.VehicleTaskLatest - 21f));
        Assert.Equal(new[] { HintId.VehicleTask }, Run(h, Calm(ShiftHints.VehicleTaskLatest), 1f));
    }

    [Fact]
    public void Jeder_Tipp_nur_einmal_auch_ueber_Runden()
    {
        var h = new ShiftHints();
        var s = Calm(5f);
        s.Chain = 1;
        s.SpecialReady = true;
        var first = Run(h, s, 120f);
        Assert.Equal(first.Count, first.Distinct().Count());

        var again = new ShiftHints(h.Seen);
        var second = Run(again, s, 120f);
        foreach (var id in first) Assert.DoesNotContain(id, second);
    }

    [Fact]
    public void Dringender_Tipp_verdraengt_normalen_und_wartet_keine_Pause()
    {
        var h = new ShiftHints();
        Run(h, Calm(3f), 0.5f);
        Assert.Equal(HintId.Roles, h.Current);
        var s = Calm(4f);
        s.StopOpen = true;
        h.Tick(Dt, s);
        Assert.Equal(HintId.Stop, h.Current);
        // Ein zweiter dringender verdrängt den ersten nicht.
        s.BossActive = true;
        h.Tick(Dt, s);
        Assert.Equal(HintId.Stop, h.Current);
    }

    [Fact]
    public void Kartenwahl_Tipp_nur_zu_zweit_und_nur_solange_die_Wahl_laeuft()
    {
        var solo = new ShiftHints(1 << (int)HintId.Roles);
        var s = Calm(30f, solo: true);
        s.DraftActive = true;
        Assert.DoesNotContain(HintId.Draft, Run(solo, s, 3f));

        var duo = new ShiftHints(1 << (int)HintId.Roles);
        s.Solo = false;
        Run(duo, s, 1f);
        Assert.Equal(HintId.Draft, duo.Current);
        s.DraftActive = false;
        duo.Tick(Dt, s);
        duo.Tick(Dt, s);
        Assert.Null(duo.Current);
    }

    [Fact]
    public void Waehrend_der_Kartenwahl_kein_normaler_Tipp()
    {
        var h = new ShiftHints((1 << (int)HintId.Roles) | (1 << (int)HintId.Draft));
        var s = Calm(30f, solo: true);
        s.DraftActive = true;
        s.Chain = 3;
        Assert.Empty(Run(h, s, 5f));
    }

    [Fact]
    public void Mützen_Tipp_nur_Eiswagen_zu_zweit()
    {
        int seen = (1 << (int)HintId.Roles) | ShiftHints.VehicleBit(VehicleKind.IceCreamTruck) | ShiftHints.VehicleBit(VehicleKind.GarbageTruck);
        var s = Calm(60f);
        s.CapsAround = true;
        Assert.Contains(HintId.Caps, Run(new ShiftHints(seen), s, 2f));
        s.Solo = true;
        Assert.DoesNotContain(HintId.Caps, Run(new ShiftHints(seen), s, 30f));
        s.Solo = false;
        s.Vehicle = VehicleKind.GarbageTruck;
        Assert.DoesNotContain(HintId.Caps, Run(new ShiftHints(seen), s, 30f));
    }

    [Fact]
    public void Abgeschaltet_kommt_nichts()
    {
        var h = new ShiftHints { Enabled = false };
        var s = Calm(5f);
        s.StopOpen = true;
        Assert.Empty(Run(h, s, 60f));
        Assert.Null(h.Current);
        Assert.Equal(0, h.Seen);
    }

    [Fact]
    public void Profil_merkt_Tipps_und_Einschalten_zeigt_sie_neu()
    {
        var p = new MetaProfile { HintsSeen = 0b1011 | ShiftHints.VehicleBit(VehicleKind.FireEngine) };
        var loaded = MetaProfile.FromValues(p.ToValues());
        Assert.Equal(p.HintsSeen, loaded.HintsSeen);
        Assert.False(loaded.HintsOff);
        loaded.ToggleHints();
        Assert.True(MetaProfile.FromValues(loaded.ToValues()).HintsOff);
        loaded.ToggleHints();
        Assert.False(loaded.HintsOff);
        Assert.Equal(0, loaded.HintsSeen);
    }

    [Fact]
    public void Jeder_Tipp_hat_Texte_in_texte_csv()
    {
        var dir = new System.IO.DirectoryInfo(System.AppContext.BaseDirectory);
        while (dir != null && !System.IO.File.Exists(System.IO.Path.Combine(dir.FullName, "game", "locale", "texte.csv"))) dir = dir.Parent;
        Assert.NotNull(dir);
        var keys = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir!.FullName, "game", "locale", "texte.csv"))
            .Select(l => l.Split(',')[0]).ToHashSet();
        foreach (var key in ShiftHints.AllKeys().Append("HINT_PREFIX").Append("MENU_HINTS_ON").Append("MENU_HINTS_OFF"))
            Assert.True(keys.Contains(key), $"{key} fehlt in texte.csv");
    }

    [Fact]
    public void Wagen_Tipp_Schluessel_je_Wagen_verschieden()
    {
        var keys = System.Enum.GetValues<VehicleKind>().Select(v => ShiftHints.TextKey(HintId.VehicleTask, v, solo: false)).ToList();
        Assert.Equal(keys.Count, keys.Distinct().Count());
        Assert.Equal("HINT_ROLES_SOLO", ShiftHints.TextKey(HintId.Roles, VehicleKind.IceCreamTruck, solo: true));
        Assert.Equal("HINT_TASK_ICECREAM_SOLO", ShiftHints.TextKey(HintId.VehicleTask, VehicleKind.IceCreamTruck, solo: true));
    }
}
