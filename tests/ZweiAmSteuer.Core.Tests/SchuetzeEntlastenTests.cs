using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>
/// Zweites ChatGPT-Gutachten (18.12.2026): Punkt 10 Überhitzung nur mit Karte (siehe <see cref="HeatTests"/>),
/// Punkt 14 Krabbe in Minute 7 entschärft, Punkt 17 Takt der Kartenwahl mit Doppel-Aufwertung.
/// </summary>
public class SchuetzeEntlastenTests
{
    private const float Dt = 1f / 60f;
    private static readonly VehicleSnapshot Still = new(Vector2.Zero, 0f, Vector2.Zero, 2.2f, false, false, false, 0f);

    private static CardDefinition Card(string id, CardKind kind = CardKind.Standard, int stacks = 5) =>
        new() { Id = id, Kind = kind, MaxStacks = stacks };

    // ---------- Punkt 17: Takt der Kartenwahl ----------

    [Fact]
    public void Erste_Wahl_sofort_danach_erst_nach_dem_Mindestabstand()
    {
        var p = new DraftPacer();
        Assert.False(p.Ready);
        p.Add();
        Assert.True(p.Ready);
        Assert.Equal(1, p.Take());
        p.Add();
        p.Tick(DraftPacer.MinGap - 1f);
        Assert.False(p.Ready);
        p.Tick(1f);
        Assert.True(p.Ready);
    }

    [Fact]
    public void Gesammelte_Aufwertungen_werden_zur_Doppel_Aufwertung()
    {
        var p = new DraftPacer();
        p.Add();
        p.Take();
        p.Add(3); // Level-up und Großbestellung in der Wartezeit
        p.Tick(DraftPacer.MinGap);
        Assert.Equal(2, p.Take());
        Assert.Equal(1, p.Pending);
        Assert.False(p.Ready); // der Rest wartet auf die nächste Wahl
    }

    [Fact]
    public void Ohne_Takt_jede_Aufwertung_einzeln_und_sofort()
    {
        var p = new DraftPacer { Enabled = false };
        p.Add();
        p.Take();
        p.Add(2);
        Assert.True(p.Ready);
        Assert.Equal(1, p.Take());
        Assert.True(p.Ready);
    }

    [Fact]
    public void Doppelt_nur_so_oft_wie_die_Karte_noch_Stufen_hat()
    {
        Assert.Equal(2, DraftPacer.Times(Card("a"), 0, 2));
        Assert.Equal(1, DraftPacer.Times(Card("a"), 4, 2));
        Assert.Equal(1, DraftPacer.Times(Card("b", CardKind.Compromise, 1), 0, 2));
        Assert.Equal(1, DraftPacer.Times(Card("s", CardKind.Special, 1), 0, 2));
        Assert.Equal(1, DraftPacer.Times(Card("a"), 0, 1));
    }

    [Fact]
    public void Doppel_Aufwertung_geht_uebers_Netz()
    {
        var d = new CardDraft();
        d.Begin(new[] { 1, 2, 3 }, solo: false, multiplier: 2);
        var w = new ByteWriter();
        d.Write(w);
        var copy = new CardDraft();
        var r = new ByteReader(w.Written);
        copy.Read(ref r);
        Assert.Equal(2, copy.Multiplier);

        d.Begin(new[] { 1, 2, 3 }, solo: false);
        w.Clear();
        d.Write(w);
        r = new ByteReader(w.Written);
        copy.Read(ref r);
        Assert.Equal(1, copy.Multiplier);
    }

    // ---------- Punkt 14: Krabbe in Minute 7 ----------

    [Fact]
    public void Solange_die_Krabbe_lebt_kommt_nur_halb_so_viel_Gedraenge_nach()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        for (int i = 0; i < 60 * 60; i++) w.Tick(Still, Vector2.Zero, false, Dt);
        int normal = w.TargetEnemyCount;
        w.SpawnBoss(1, Still);
        Assert.True(w.CrabAlive);
        Assert.Equal((int)(normal * CombatWorld.CrabStageCrowd), w.TargetEnemyCount);
    }

    [Fact]
    public void Krabbe_in_Minute_7_hat_weniger_HP_als_die_des_Zombiemeisters()
    {
        Assert.True(CombatWorld.Boss1Hp < CombatWorld.MasterCrabHp);
        var w = new CombatWorld { SpawningEnabled = false };
        w.SpawnBoss(1, Still);
        Assert.Equal(CombatWorld.Boss1Hp, w.Enemies[0].MaxHp);
    }

    // ---------- Punkt 10: Überdruck-Ventil ----------

    [Fact]
    public void Ueberdruck_Ventil_schaltet_die_Ueberhitzung_ein()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        Assert.False(w.HeatEnabled);
        var valve = new CardDefinition
        {
            Id = "ueberdruck_ventil",
            Kind = CardKind.Compromise,
            Effects = new[] { CardEffect.Parse("SoftServeOverheat:flat:1"), CardEffect.Parse("SoftServeFireRate:pct:0.4") },
        };
        var pool = new CardPool(new[] { valve });
        pool.Take(0, w.Stats);
        Assert.True(w.HeatEnabled);
        Assert.Equal(1.4f, w.Stats[StatId.SoftServeFireRate], 3);
    }
}
