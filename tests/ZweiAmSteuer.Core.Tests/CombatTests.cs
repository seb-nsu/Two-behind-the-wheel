using System;
using System.Collections.Generic;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Combat;

namespace ZweiAmSteuer.Core.Tests;

public class CombatTests
{
    private const float Dt = 1f / 60f;

    private static VehicleSnapshot Still(Vector2 pos = default) =>
        new(pos, 0f, Vector2.Zero, 2.2f, false, false, false, 0f);

    [Fact]
    public void Gegner_Kennung_laeuft_ueber_ohne_null()
    {
        var field = new EnemyField();
        var deaths = new List<EnemyDeath>();
        for (int i = 0; i < 70_000; i++)
        {
            Assert.True(field.Spawn(Vector2.Zero));
            Assert.NotEqual(0, field[0].Id);
            field[0].Hp = 0f;
            field.RemoveDead(deaths);
        }
    }

    [Fact]
    public void Gitter_findet_alle_Nachbarn_und_keine_Duplikate()
    {
        var grid = new SpatialHashGrid(1000, 4f, 64); // kleine Tabelle erzwingt Bucket-Kollisionen
        var rng = new DeterministicRandom(3);
        var pts = new Vector2[1000];
        for (int i = 0; i < pts.Length; i++)
        {
            pts[i] = new Vector2(rng.Range(-100, 100), rng.Range(-100, 100));
            grid.Insert(i, pts[i]);
        }
        var res = new List<int>();
        var center = new Vector2(5, -7);
        grid.Query(center, 6f, res);
        Assert.Equal(res.Count, new HashSet<int>(res).Count);
        for (int i = 0; i < pts.Length; i++)
            if (Vector2.Distance(pts[i], center) <= 6f) Assert.Contains(i, res);
    }

    [Fact]
    public void Gegner_laufen_aufs_Fahrzeug_zu_und_stapeln_sich_nicht()
    {
        var f = new EnemyField();
        var rng = new DeterministicRandom(11);
        for (int i = 0; i < 50; i++)
        {
            float a = rng.Range(0f, MathF.Tau);
            f.Spawn(new Vector2(MathF.Cos(a), MathF.Sin(a)) * rng.Range(26f, 38f));
        }
        for (int t = 0; t < 600; t++) f.Move(Vector2.Zero, Dt);
        float minPair = float.MaxValue;
        for (int i = 0; i < f.Count; i++)
        {
            Assert.True(f[i].Pos.Length() < 25f);
            for (int j = i + 1; j < f.Count; j++) minPair = MathF.Min(minPair, Vector2.Distance(f[i].Pos, f[j].Pos));
        }
        Assert.True(minPair > 0.3f, $"engster Abstand {minPair}");
    }

    [Fact]
    public void Kapazitaet_400_wird_eingehalten()
    {
        var f = new EnemyField();
        for (int i = 0; i < 500; i++) f.Spawn(Vector2.Zero);
        Assert.Equal(EnemyField.Capacity, f.Count);
    }

    [Fact]
    public void Softeis_trifft_verlangsamt_und_toetet_mit_Drop()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.Enemies.Spawn(new Vector2(-10f, 0f));
        bool slowed = false;
        for (int t = 0; t < 120 && w.Resources.Kills == 0; t++)
        {
            w.Tick(Still(), new Vector2(-10f, 0f), fire: true, Dt);
            if (w.Enemies.Count > 0 && w.Enemies[0].SlowTimer > 0f) slowed = true;
        }
        Assert.True(slowed);
        Assert.Equal(1, w.Resources.Kills);
        Assert.True(w.Drops.Count >= 1);
    }

    [Fact]
    public void Ausgabe_Klappe_rechts_gibt_Bonus()
    {
        var arc = FiringArc.IceCreamTruck;
        Assert.True(arc.Allows(MathF.PI)); // rundum
        Assert.Equal(1.3f, arc.DamageMultiplier(-MathF.PI / 2f)); // rechts (negativ = rechts)
        Assert.Equal(1f, arc.DamageMultiplier(MathF.PI / 2f));
        Assert.False(FiringArc.FrontOnly.Allows(MathF.PI));
    }

    [Fact]
    public void Schuss_ausserhalb_des_Schussfelds_wird_nicht_abgegeben()
    {
        var w = new CombatWorld { SpawningEnabled = false, Arc = FiringArc.FrontOnly };
        w.Tick(Still(), new Vector2(0f, 10f), fire: true, Dt); // Ziel hinten (+Z)
        Assert.Equal(1, w.ShotsBlockedByArc);
    }

    [Fact]
    public void Rammen_toetet_Kleingegner_nur_im_Drift_oder_Turbo()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.Enemies.Spawn(new Vector2(0f, -2.5f));
        var normal = new VehicleSnapshot(Vector2.Zero, 0f, new Vector2(0f, -16f), 2.2f, false, false, false, 1f);
        w.Tick(normal, Vector2.Zero, false, Dt);
        Assert.Equal(1, w.RamHitsThisTick);
        Assert.Equal(0, w.Resources.Kills);

        // Derselbe Gegner wird nicht jeden Tick erneut getroffen.
        w.Tick(normal, Vector2.Zero, false, Dt);
        Assert.Equal(0, w.RamHitsThisTick);

        var w2 = new CombatWorld { SpawningEnabled = false };
        w2.Enemies.Spawn(new Vector2(0f, -2.5f));
        var drift = normal with { Drifting = true };
        w2.Tick(drift, Vector2.Zero, false, Dt);
        Assert.Equal(1, w2.Resources.Kills);
    }

    [Fact]
    public void Kontaktschaden_ausser_bei_Unverwundbarkeit()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.Enemies.Spawn(new Vector2(1.5f, 0f));
        w.Enemies[0].Hp = 1000f;
        var inv = Still() with { Invulnerable = true };
        w.Tick(inv, Vector2.Zero, false, Dt);
        Assert.Equal(100f, w.Resources.Hp);
        for (int t = 0; t < 70; t++) w.Tick(Still(), Vector2.Zero, false, Dt);
        Assert.True(w.Resources.Hp < 100f);
    }

    [Fact]
    public void Drops_werden_eingesammelt_und_geben_XP_und_Treibstoff()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.Resources.ConsumeFuel(1f, 100f);
        float fuel = w.Resources.Fuel;
        w.Drops.Spawn(new Vector2(4f, 0f), DropKind.XpGreen);
        w.Drops.Spawn(new Vector2(-4f, 0f), DropKind.Fuel);
        for (int t = 0; t < 60; t++) w.Tick(Still(), Vector2.Zero, false, Dt);
        Assert.Equal(0, w.Drops.Count);
        Assert.Equal(5, w.Resources.Xp);
        Assert.True(w.Resources.Fuel > fuel + 0.29f);
    }

    [Fact]
    public void Staubsauger_zieht_nur_XP_im_Kegel()
    {
        var d = new DropField();
        d.Spawn(new Vector2(0f, -10f), DropKind.XpBlue);   // vorn
        d.Spawn(new Vector2(0f, 10f), DropKind.XpBlue);    // hinten
        d.Spawn(new Vector2(1f, -10f), DropKind.Fuel);     // kein XP
        Assert.Equal(1, d.Vacuum(Vector2.Zero, new Vector2(0f, -1f), HookController.VacuumRange, 0.6f));
    }

    [Fact]
    public void Leerer_Tank_bedeutet_Reserve_Stottern()
    {
        var r = new RunResources();
        r.ConsumeFuel(1f, 1000f);
        Assert.True(r.IsReserve);
        Assert.True(r.IsLowFuel);
        r.AddFuel(0.3f);
        Assert.False(r.IsLowFuel);
    }

    [Fact]
    public void Level_up_bei_genug_XP()
    {
        var r = new RunResources();
        int levels = 0;
        r.LevelUp += _ => levels++;
        r.AddXp(15 + 28); // Kurve 15, 28, 43, …
        Assert.Equal(3, r.Level);
        Assert.Equal(2, levels);
    }

    [Fact]
    public void Spawner_haelt_300_im_Stresstest()
    {
        var w = new CombatWorld { StressTest = true };
        var v = Still() with { Invulnerable = true };
        for (int t = 0; t < 120; t++) w.Tick(v, Vector2.Zero, false, Dt);
        Assert.Equal(300, w.Enemies.Count);
    }

    [Fact]
    public void Kampf_ist_deterministisch()
    {
        var a = new CombatWorld(5);
        var b = new CombatWorld(5);
        for (int t = 0; t < 600; t++)
        {
            var v = new VehicleSnapshot(new Vector2(MathF.Sin(t * 0.01f) * 20f, 0f), t * 0.01f, new Vector2(0f, -10f), 2.2f, false, false, false, 1f);
            a.Tick(v, new Vector2(5f, 5f), t % 3 == 0, Dt);
            b.Tick(v, new Vector2(5f, 5f), t % 3 == 0, Dt);
        }
        Assert.Equal(a.Enemies.Count, b.Enemies.Count);
        Assert.Equal(a.Resources.Kills, b.Resources.Kills);
        Assert.Equal(a.Enemies[0].Pos, b.Enemies[0].Pos);
    }

    [Fact]
    public void Greifhaken_Antippen_ist_Staubsauger()
    {
        var h = new HookController();
        h.Press(HookTargetKind.None);
        h.Update(0.1f);
        Assert.Equal(HookAction.Vacuum, h.Release());
    }

    private static HookAction Grab(HookController h, HookTargetKind kind = HookTargetKind.Throwable)
    {
        h.Press(kind);
        Assert.Equal(HookState.Pulling, h.State);
        HookAction a = HookAction.None;
        for (int i = 0; i < 60 && a == HookAction.None; i++) a = h.Update(Dt);
        h.Release(); // Taste nach dem Packen loslassen: das Stück bleibt am Dach
        return a;
    }

    [Fact]
    public void Greifhaken_packt_aufs_Dach_und_wirft_erst_beim_naechsten_Druck()
    {
        var h = new HookController();
        h.Press(HookTargetKind.Throwable);
        Assert.Equal(HookAction.None, h.Release()); // Loslassen beim Ziehen wirft nicht mehr
        HookAction a = HookAction.None;
        for (int i = 0; i < 60 && a == HookAction.None; i++) a = h.Update(Dt);
        Assert.Equal(HookAction.Grabbed, a);
        Assert.Equal(1, h.Carried);
        h.Press(HookTargetKind.None);
        Assert.Equal(HookState.Charging, h.State);
        h.Update(0.1f);
        Assert.Equal(HookAction.Throw, h.Release());
        Assert.Equal(0, h.Carried);
    }

    [Fact]
    public void Greifhaken_beim_Packen_kurz_halten_laesst_das_Fass_am_Dach()
    {
        // Sebastian 06.12.2026: Kleben bleibt, aber mit mehr Zeit. Bis kurz vor 1,5 s halten klebt noch nichts.
        var h = new HookController();
        h.Press(HookTargetKind.Throwable);
        float held = 0f;
        HookAction a = HookAction.None;
        while (held < HookController.GrabToBumperTime - 0.1f) { var x = h.Update(Dt); if (x != HookAction.None) a = x; held += Dt; }
        Assert.Equal(HookAction.Grabbed, a);
        Assert.False(h.HasBumperBomb);
        Assert.Equal(HookAction.None, h.Release());
        Assert.Equal(1, h.Carried);
        for (int i = 0; i < 300; i++) Assert.Equal(HookAction.None, h.Update(Dt)); // bleibt am Dach, beliebig lange
    }

    [Fact]
    public void Greifhaken_beim_Packen_lange_halten_klebt_an_die_Stossstange()
    {
        var h = new HookController();
        h.Press(HookTargetKind.Throwable);
        HookAction a = HookAction.None;
        for (int i = 0; i < 200 && a != HookAction.AttachBumper; i++) a = h.Update(Dt);
        Assert.Equal(HookAction.AttachBumper, a);
        Assert.True(h.HasBumperBomb);
        Assert.Equal(0, h.Carried);
    }

    [Fact]
    public void Drueberfahren_laedt_bis_alle_Plaetze_voll_sind()
    {
        // Sebastian 06.12.2026: Der Fahrer belädt den Wagen, der Schütze wirft.
        var h = new HookController();
        for (int k = 0; k < HookController.MaxSlots; k++) Assert.True(h.LoadByDriving());
        Assert.False(h.LoadByDriving());
        Assert.Equal(HookController.MaxSlots, h.Carried);
        h.Press(HookTargetKind.Throwable);
        Assert.Equal(HookAction.Throw, h.Release());
        Assert.Equal(HookController.MaxSlots - 1, h.Carried);
        Assert.True(h.LoadByDriving());
    }

    [Fact]
    public void Greifhaken_mit_Ladung_wirft_statt_neu_zu_greifen()
    {
        // Sebastian 06.12.2026: Hängt etwas am Wagen, wirft der nächste Druck, auch mit neuem Fass oder Gegner im Visier.
        var h = new HookController();
        Assert.True(h.WouldGrab(HookTargetKind.Throwable));
        Assert.Equal(HookAction.Grabbed, Grab(h));
        h.Release();
        Assert.Equal(1, h.Carried);
        Assert.False(h.WouldGrab(HookTargetKind.Throwable));
        Assert.False(h.WouldGrab(HookTargetKind.Enemy));
        h.Press(HookTargetKind.Enemy);
        Assert.Equal(HookState.Charging, h.State);
        Assert.Equal(HookAction.Throw, h.Release());
        Assert.Equal(0, h.Carried);
        Assert.True(h.WouldGrab(HookTargetKind.Throwable));
    }

    [Fact]
    public void Greifhaken_lange_halten_mit_Ladung_macht_Stossstangen_Bombe()
    {
        var h = new HookController();
        Grab(h);
        h.Press(HookTargetKind.None);
        HookAction a = HookAction.None;
        for (int i = 0; i < 120 && a != HookAction.AttachBumper; i++) a = h.Update(Dt);
        Assert.Equal(HookAction.AttachBumper, a);
        Assert.True(h.HasBumperBomb);
        Assert.Equal(0, h.Carried);
        Assert.Equal(HookAction.None, h.Release());
        h.BumperDetonated();
        Assert.False(h.HasBumperBomb);
    }

    [Fact]
    public void Gegner_halten_wird_keine_Stossstangen_Bombe()
    {
        var h = new HookController();
        Grab(h, HookTargetKind.Enemy);
        h.OldestIsThrowable = false;
        h.Press(HookTargetKind.None);
        for (int i = 0; i < 120; i++) h.Update(Dt);
        Assert.Equal(HookState.Charging, h.State);
        Assert.Equal(HookAction.Throw, h.Release());
    }

    [Fact]
    public void Wurf_landet_genau_auf_dem_Zielpunkt()
    {
        var car = new Vector2(10f, 5f);
        var start = new System.Numerics.Vector3(10f, 3f, 5f);
        var aim = new Vector2(10f, -15f); // 20 m vor dem Wagen
        var (landing, vel, t) = HookController.Lob(car, start, aim, 20f);
        Assert.Equal(aim.X, landing.X, 3);
        Assert.Equal(aim.Y, landing.Y, 3);
        Assert.InRange(t, 0.7f, 0.9f); // sichtbarer Bogen statt Strich
        // Nachrechnen: nach t ist der Wurf auf Landehöhe und am Ziel.
        float x = start.X + vel.X * t, z = start.Z + vel.Z * t, y = start.Y + vel.Y * t - 10f * t * t;
        Assert.Equal(aim.X, x, 2);
        Assert.Equal(aim.Y, z, 2);
        Assert.Equal(0.4f, y, 2);
    }

    [Fact]
    public void Wurf_ist_auf_Wurfweite_begrenzt()
    {
        var (far, _, _) = HookController.Lob(Vector2.Zero, new System.Numerics.Vector3(0f, 3f, 0f), new Vector2(0f, -200f), 20f);
        Assert.Equal(HookController.MaxThrowRange, far.Length(), 2);
        var (near, _, _) = HookController.Lob(Vector2.Zero, new System.Numerics.Vector3(0f, 3f, 0f), new Vector2(1f, 0f), 20f);
        Assert.Equal(HookController.MinThrowRange, near.Length(), 2);
    }

    [Fact]
    public void Kuehlbox_friert_ein_und_Wasserball_betaeubt()
    {
        var w = new CombatWorld(3) { SpawningEnabled = false };
        w.Enemies.Spawn(new Vector2(1f, 0f), EnemyArchetype.Gnome);
        w.Enemies.Spawn(new Vector2(20f, 0f), EnemyArchetype.Gnome);
        w.Enemies.RebuildGrid();
        w.ThrowImpact(ThrowableKind.Cooler, Vector2.Zero, Vector2.UnitX);
        Assert.True(w.Enemies[0].FrozenTimer > 0f);
        Assert.Equal(0f, w.Enemies[1].FrozenTimer);
        w.Enemies.Spawn(new Vector2(19f, 1f), EnemyArchetype.Elite);
        w.Enemies.RebuildGrid();
        w.ThrowImpact(ThrowableKind.BeachBall, new Vector2(20f, 0f), Vector2.UnitX);
        Assert.True(w.Enemies[2].StunTimer > 0f);
    }

    [Fact]
    public void Pad_Wurf_sucht_die_dichteste_Gruppe_in_Stickrichtung()
    {
        var w = new CombatWorld(3) { SpawningEnabled = false };
        w.Enemies.Spawn(new Vector2(0f, -10f), EnemyArchetype.Gnome); // einzeln, nah
        for (int k = 0; k < 5; k++) w.Enemies.Spawn(new Vector2(k * 0.8f, -25f), EnemyArchetype.Gnome); // Gruppe, weit
        for (int k = 0; k < 8; k++) w.Enemies.Spawn(new Vector2(25f + k * 0.5f, 0f), EnemyArchetype.Gnome); // größer, aber seitlich
        w.Enemies.RebuildGrid();
        var t = w.PadThrowTarget(Vector2.Zero, new Vector2(0f, -1f));
        Assert.InRange(t.Y, -26f, -24f);
        // Ohne Gegner in Richtung: feste Weite.
        var empty = w.PadThrowTarget(Vector2.Zero, new Vector2(-1f, 0f));
        Assert.Equal(-CombatWorld.PadThrowDefault, empty.X, 3);
    }

    [Fact]
    public void Sonnencreme_Wurf_hinterlaesst_Rutschspur()
    {
        var w = new CombatWorld(3) { SpawningEnabled = false };
        w.ThrowImpact(ThrowableKind.Sunscreen, new Vector2(5f, 5f), Vector2.UnitY);
        Assert.True(w.Hazards.Contains(new Vector2(5f, 5f), HazardKind.Sunscreen));
    }

    [Fact]
    public void Anker_Schwung_endet_nach_Hoechstdauer()
    {
        var h = new HookController();
        h.Press(HookTargetKind.Anchor);
        HookAction a = HookAction.None;
        for (int i = 0; i < 200 && a == HookAction.None; i++) a = h.Update(Dt);
        Assert.Equal(HookAction.EndSwing, a);
    }
}
