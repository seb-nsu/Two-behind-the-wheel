using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Stats;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Schwierigkeitsstufen „Schichten“ (Plan 7.3).</summary>
public class ShiftLevelTests
{
    [Fact]
    public void Fruehschicht_aendert_nichts()
    {
        var w = new CombatWorld(7);
        var before = w.TargetEnemyCount;
        new ShiftRules(ShiftLevel.Early).Apply(w);
        Assert.Equal(before, w.TargetEnemyCount);
        Assert.Equal(1f, w.Stats[StatId.CollisionDamageTaken]);
        Assert.Equal(1f, w.Enemies.HpScale);
        Assert.Equal(1f, w.Customers.PatienceScale);
        Assert.Equal(RunDirector.RepairOnDelivery, new ShiftRules(ShiftLevel.Early).RepairOnDelivery);
        Assert.Empty(new ShiftRules(ShiftLevel.Early).ActiveRules());
    }

    [Fact]
    public void Jede_Stufe_behaelt_die_Regeln_darunter()
    {
        var holiday = new ShiftRules(ShiftLevel.Holiday);
        Assert.Equal(new[] { ShiftLevel.Late, ShiftLevel.Night, ShiftLevel.Double, ShiftLevel.Weekend, ShiftLevel.Holiday }, holiday.ActiveRules());
        Assert.Equal(ShiftRules.LateEnemyFactor, holiday.EnemyCountFactor);
        Assert.True(holiday.Dark);
        Assert.Equal(ShiftRules.DoubleEnemyHpFactor, holiday.EnemyHpFactor);
        Assert.Equal(ShiftRules.WeekendPatienceFactor, holiday.PatienceFactor);
        Assert.Equal(ShiftRules.HolidayDamageFactor, holiday.DamageTakenFactor);

        var night = new ShiftRules(ShiftLevel.Night);
        Assert.True(night.Dark);
        Assert.Equal(1f, night.EnemyHpFactor);
        Assert.False(new ShiftRules(ShiftLevel.Late).Dark);
    }

    [Fact]
    public void Spaetschicht_bringt_mehr_Gegner()
    {
        var normal = new CombatWorld(7);
        var late = new CombatWorld(7);
        new ShiftRules(ShiftLevel.Late).Apply(late);
        for (int i = 0; i < 600; i++)
        {
            normal.Tick(default, Vector2.Zero, false, 0.1f);
            late.Tick(default, Vector2.Zero, false, 0.1f);
        }
        Assert.True(late.TargetEnemyCount >= normal.TargetEnemyCount * 1.2f, $"{late.TargetEnemyCount} gegen {normal.TargetEnemyCount}");
    }

    [Fact]
    public void Doppelschicht_macht_Gegner_und_Bosse_zaeher()
    {
        var w = new CombatWorld(7);
        new ShiftRules(ShiftLevel.Double).Apply(w);
        Assert.True(w.Enemies.Spawn(new Vector2(10, 10), EnemyArchetype.Gnome));
        float gnome = EnemyArchetypes.Get(EnemyArchetype.Gnome).Hp;
        Assert.Equal(gnome * ShiftRules.DoubleEnemyHpFactor, w.Enemies.Items[0].MaxHp, 3);
        Assert.Equal(w.Enemies.Items[0].MaxHp, w.Enemies.Items[0].Hp);
        Assert.True(w.Enemies.SpawnBoss(new Vector2(20, 20), 1000f, 0f));
        Assert.Equal(1000f * ShiftRules.DoubleEnemyHpFactor, w.Enemies.Items[1].MaxHp, 3);
    }

    [Fact]
    public void Wochenendschicht_macht_Kunden_ungeduldig()
    {
        var w = new CombatWorld(7);
        new ShiftRules(ShiftLevel.Weekend).Apply(w);
        Assert.True(w.Customers.Spawn(new Vector2(5, 5), IceFlavor.Strawberry));
        Assert.Equal(CustomerField.Patience * ShiftRules.WeekendPatienceFactor, w.Customers[0].MaxPatience, 3);
    }

    [Fact]
    public void Feiertagsschicht_mehr_Schaden_und_halbe_Reparatur()
    {
        var w = new CombatWorld(7);
        Vehicles.Apply(VehicleKind.GarbageTruck, w.Stats);
        float truck = w.Stats[StatId.CollisionDamageTaken];
        var rules = new ShiftRules(ShiftLevel.Holiday);
        rules.Apply(w);
        Assert.Equal(truck * ShiftRules.HolidayDamageFactor, w.Stats[StatId.CollisionDamageTaken], 3);
        Assert.Equal(RunDirector.RepairOnDelivery * 0.5f, rules.RepairOnDelivery, 4);
    }

    [Fact]
    public void Zuruecksetzen_auf_Fruehschicht_nimmt_die_Regeln_heraus()
    {
        var w = new CombatWorld(7);
        new ShiftRules(ShiftLevel.Holiday).Apply(w);
        new ShiftRules(ShiftLevel.Early).Apply(w);
        Assert.Equal(1f, w.Stats[StatId.CollisionDamageTaken]);
        Assert.Equal(1f, w.Stats[StatId.EnemySpawnRate]);
        Assert.Equal(1f, w.Enemies.HpScale);
        Assert.Equal(1f, w.Customers.PatienceScale);
    }

    [Theory]
    [InlineData(ShiftLevel.Early, 100, 100)]
    [InlineData(ShiftLevel.Late, 100, 115)]
    [InlineData(ShiftLevel.Holiday, 100, 175)]
    [InlineData(ShiftLevel.Late, 7, 9)]
    [InlineData(ShiftLevel.Holiday, 0, 0)]
    public void Schichtzulage_aufs_Trinkgeld(ShiftLevel level, int tips, int expected)
    {
        Assert.Equal(expected, new ShiftRules(level).TipsWithBonus(tips));
    }

    [Fact]
    public void Naechste_Schicht_oeffnet_erst_nach_Schlusslieferung_auf_der_hoechsten()
    {
        var p = new MetaProfile();
        Assert.Equal(ShiftLevel.Early, p.MaxShiftUnlocked);
        Assert.Equal(ShiftLevel.Early, p.NextShift(ShiftLevel.Early));

        p.BookRun(new RunSummary(true, 50, 3, false, true, 4000, 'C', default, 600f));
        Assert.False(p.ShiftUnlockedByLastRun);
        Assert.Equal(ShiftLevel.Early, p.MaxShiftUnlocked);

        p.BookRun(new RunSummary(true, 50, 3, true, false, 9000, 'B', default, 860f));
        Assert.True(p.ShiftUnlockedByLastRun);
        Assert.Equal(ShiftLevel.Late, p.MaxShiftUnlocked);
        Assert.Equal(ShiftLevel.Late, p.NextShift(ShiftLevel.Early));
        Assert.Equal(ShiftLevel.Early, p.NextShift(ShiftLevel.Late));

        // Noch einmal Frühschicht geschafft: nichts Neues.
        p.BookRun(new RunSummary(false, 50, 3, true, false, 9000, 'B', default, 860f));
        Assert.False(p.ShiftUnlockedByLastRun);

        p.BookRun(new RunSummary(false, 50, 3, true, false, 9000, 'B', default, 860f, Shift: ShiftLevel.Late));
        Assert.Equal(ShiftLevel.Night, p.MaxShiftUnlocked);
    }

    [Fact]
    public void Hohe_Schicht_eines_Gastgebers_oeffnet_nur_eine_Stufe()
    {
        var p = new MetaProfile();
        p.BookRun(new RunSummary(false, 10, 3, true, false, 9000, 'B', default, 860f, Shift: ShiftLevel.Holiday));
        Assert.True(p.ShiftUnlockedByLastRun);
        Assert.Equal(ShiftLevel.Late, p.MaxShiftUnlocked);
    }

    [Fact]
    public void Hoechste_Schicht_bleibt_die_Feiertagsschicht()
    {
        var p = new MetaProfile();
        for (var l = ShiftLevel.Early; l <= ShiftLevel.Holiday; l++)
            p.BookRun(new RunSummary(true, 10, 3, true, false, 9000, 'B', default, 860f, Shift: l));
        Assert.Equal(ShiftLevel.Holiday, p.MaxShiftUnlocked);
        Assert.False(p.ShiftUnlockedByLastRun);
        Assert.Equal(ShiftLevel.Early, p.NextShift(ShiftLevel.Holiday));
    }

    [Fact]
    public void Wahl_und_Stand_ueberstehen_Speichern_und_bleiben_im_offenen_Bereich()
    {
        var p = new MetaProfile();
        p.BookRun(new RunSummary(true, 10, 3, true, false, 9000, 'B', default, 860f));
        p.BookRun(new RunSummary(true, 10, 3, true, false, 9000, 'B', default, 860f, Shift: ShiftLevel.Late));
        p.ChosenShift = ShiftLevel.Night;
        var q = MetaProfile.FromValues(p.ToValues());
        Assert.Equal(ShiftLevel.Night, q.MaxShiftUnlocked);
        Assert.Equal(ShiftLevel.Night, q.ChosenShift);

        // Altes Profil ohne Schichtwerte: Frühschicht, nichts geschafft.
        var old = MetaProfile.FromValues(new System.Collections.Generic.Dictionary<string, int> { ["trinkgeld"] = 5 });
        Assert.Equal(-1, old.ShiftCleared);
        Assert.Equal(ShiftLevel.Early, old.ChosenShift);

        // Manipulierte Wahl über der offenen Stufe wird gekappt.
        var hacked = MetaProfile.FromValues(new System.Collections.Generic.Dictionary<string, int> { ["schicht_wahl"] = 5, ["schicht_geschafft"] = 1 });
        Assert.Equal(ShiftLevel.Late, hacked.ChosenShift);
        var tooHigh = MetaProfile.FromValues(new System.Collections.Generic.Dictionary<string, int> { ["schicht_geschafft"] = 99 });
        Assert.Equal(ShiftLevel.Holiday, tooHigh.MaxShiftUnlocked);
    }

    [Fact]
    public void Bestenliste_merkt_sich_die_Schicht()
    {
        var board = new LeaderboardBoard(false, BiomeId.Garden);
        var lb = new LocalLeaderboard();
        lb.Submit(board, new LeaderboardEntry(7000, 'B', BiomeId.Garden, VehicleKind.LawnTractor, 860, 3, 20, 2, 900, true, 1_765_000_000, ShiftLevel.Double));
        var back = LocalLeaderboard.Parse(lb.Serialize());
        Assert.Equal(ShiftLevel.Double, back.Top(board)[0].Shift);

        var details = back.Top(board)[0].ToDetails();
        Assert.Equal(ShiftLevel.Double, LeaderboardEntry.FromDetails(7000, details)!.Shift);
        // Ältere Details ohne Schicht: Frühschicht.
        Assert.Equal(ShiftLevel.Early, LeaderboardEntry.FromDetails(7000, details.Take(12).ToArray())!.Shift);
    }

    [Fact]
    public void Alte_Bestenliste_ohne_Schicht_ist_Fruehschicht()
    {
        const string old = "bestenliste v1\nsolo_beach;5000;B;1;840;3;20;2;900;1;1765000000\n";
        var lb = LocalLeaderboard.Parse(old);
        var e = Assert.Single(lb.Top(new LeaderboardBoard(true, BiomeId.Beach)));
        Assert.Equal(ShiftLevel.Early, e.Shift);
    }

    [Fact]
    public void Welcome_traegt_die_Schicht()
    {
        var wr = new ByteWriter(64);
        Protocol.WriteWelcome(wr, 99u, (byte)BiomeId.Beach, (byte)VehicleKind.IceCreamTruck, (byte)ShiftLevel.Weekend);
        var r = new ByteReader(wr.Written);
        r.Byte();
        Assert.Equal(Protocol.Version, r.UShort());
        var (_, _, _, shift, _, _, _) = Protocol.ReadWelcome(ref r);
        Assert.Equal((byte)ShiftLevel.Weekend, shift);
    }
}
