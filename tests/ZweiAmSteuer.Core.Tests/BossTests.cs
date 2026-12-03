using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Aufgabe 3.10: Riesen-Strandkorb-Krabbe und Evolutions-Kiste.</summary>
public class BossTests
{
    private const float Dt = 1f / 60f;

    private static VehicleSnapshot At(Vector2 pos, float heading = 0f) => new(pos, heading, Vector2.Zero, 2.2f, false, false, false, 0f);

    private static CombatWorld WithBoss(out int index)
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.SpawnBoss(1, At(Vector2.Zero));
        index = 0;
        return w;
    }

    [Fact]
    public void Erscheint_vor_dem_Fahrzeug_und_schaut_es_an()
    {
        var w = WithBoss(out int b);
        var e = w.Enemies[b];
        Assert.True(e.Boss);
        Assert.Equal(CombatWorld.Boss1Hp, e.MaxHp);
        Assert.True(Vector2.Dot(e.Forward, Vector2.Normalize(-e.Pos)) > 0.99f);
    }

    [Fact]
    public void Panzer_vorn_Ruecken_verwundbar()
    {
        var w = WithBoss(out int b);
        var e = w.Enemies[b];
        w.Enemies.DamageFrom(b, 100f, DamageSource.SoftServe, e.Pos + e.Forward * 5f);
        Assert.Equal(CombatWorld.Boss1Hp - 100f * EnemyField.BossArmorFactor, w.Enemies[b].Hp, 2);
        w.Enemies.DamageFrom(b, 100f, DamageSource.SoftServe, e.Pos - e.Forward * 5f);
        Assert.Equal(CombatWorld.Boss1Hp - 100f * EnemyField.BossArmorFactor - 100f, w.Enemies[b].Hp, 2);
        Assert.Equal(1, w.Enemies.ArmorHits);
    }

    [Fact]
    public void Umgedreht_ueberall_verwundbar_und_steht_still()
    {
        var w = WithBoss(out int b);
        Assert.True(w.FlipBoss(b));
        var e = w.Enemies[b];
        Vector2 before = e.Pos;
        w.Enemies.DamageFrom(b, 100f, DamageSource.SoftServe, e.Pos + e.Forward * 5f);
        Assert.Equal(CombatWorld.Boss1Hp - 100f, w.Enemies[b].Hp, 2);
        for (int i = 0; i < 60; i++) w.Tick(At(new Vector2(0f, 0f)), Vector2.Zero, false, Dt);
        Assert.True(Vector2.Distance(before, w.Enemies[b].Pos) < 0.01f);
        for (int i = 0; i < (int)(EnemyField.BossFlipSeconds * 60); i++) w.Tick(At(Vector2.Zero), Vector2.Zero, false, Dt);
        Assert.True(w.Enemies[b].FlipTimer <= 0f);
    }

    [Fact]
    public void Dreht_sich_langsam_und_schiebt_das_Fahrzeug()
    {
        var w = WithBoss(out int b);
        // Fahrzeug steht seitlich: Die Krabbe braucht über eine Sekunde, um sich hinzudrehen.
        w.Enemies[b].Heading += 1.5f;
        w.Tick(At(Vector2.Zero), Vector2.Zero, false, Dt);
        Assert.True(System.MathF.Abs(w.Enemies[b].Heading - 1.5f) > 1f);

        var w2 = WithBoss(out int b2);
        w2.Enemies[b2].Pos = new Vector2(0f, -3.5f);
        w2.Enemies.RebuildGrid();
        w2.Tick(At(Vector2.Zero), Vector2.Zero, false, Dt);
        Assert.True(w2.VehiclePush.Y > 1f); // Krabbe steht bei -Z und schiebt nach +Z
        Assert.True(w2.Resources.Hp < w2.Resources.MaxHp);
    }

    [Fact]
    public void Erster_Boss_gibt_Evolutions_Kiste()
    {
        var w = WithBoss(out int b);
        int crates = 0;
        w.CratePicked += () => crates++;
        w.Enemies[b].Hp = 1f;
        w.Enemies.DamageFrom(b, 10f, DamageSource.Mortar, null);
        w.FlushDeaths();
        Assert.Equal(1, w.BossesDefeated);
        var crate = w.Drops.Items.ToArray().Single(d => d.Kind == DropKind.EvolutionCrate);
        w.Tick(At(crate.Pos), Vector2.Zero, false, Dt);
        Assert.Equal(1, crates);

        w.SpawnBoss(2, At(Vector2.Zero));
        int i2 = w.Enemies.Count - 1;
        w.Enemies[i2].Hp = 1f;
        w.Enemies.DamageFrom(i2, 10f, DamageSource.Mortar, null);
        w.FlushDeaths();
        Assert.DoesNotContain(w.Drops.Items.ToArray(), d => d.Kind == DropKind.EvolutionCrate);
        Assert.Equal(2, w.Report.BossesDefeated);
    }

    [Fact]
    public void Kiste_bietet_fehlende_Teile_und_hebt_auf_Stufe_5()
    {
        var pool = new CardPool(new[]
        {
            new CardDefinition { Id = "waffelrad_plus", Kind = CardKind.Standard, MaxStacks = 4 },
            new CardDefinition { Id = "turbo_modul", Kind = CardKind.Standard },
            new CardDefinition { Id = "softeis_stufe", Kind = CardKind.Standard, MaxStacks = 4 },
            new CardDefinition { Id = "kuehlbox", Kind = CardKind.Standard },
            new CardDefinition { Id = "flammenwaffel", Kind = CardKind.Evolution, Requires = new[] { "waffelrad_plus:4", "turbo_modul" } },
            new CardDefinition { Id = "hirnfrost_kanone", Kind = CardKind.Evolution, Requires = new[] { "softeis_stufe:4", "kuehlbox" } },
        });
        var stats = new RunStats();
        pool.Take(pool.IndexOf("turbo_modul"), stats);
        var offer = pool.EvolutionCrateOffer();
        Assert.Equal(3, offer.Length);
        Assert.Contains(pool.IndexOf("waffelrad_plus"), offer);
        Assert.DoesNotContain(pool.IndexOf("turbo_modul"), offer);

        pool.TakeToMax(pool.IndexOf("waffelrad_plus"), stats);
        Assert.True(pool.IsAvailable(pool.IndexOf("flammenwaffel")));
    }

    [Fact]
    public void Bosse_in_Minute_7_und_14()
    {
        var d = new RunDirector();
        var due = new System.Collections.Generic.List<int>();
        d.BossDue += n => due.Add(n);
        var rng = new DeterministicRandom(1);
        d.SkipAhead(7f * 60f - 1f, Vector2.Zero, rng, 150f);
        Assert.Empty(due);
        d.SkipAhead(2f, Vector2.Zero, rng, 150f);
        Assert.Equal(new[] { 1 }, due);
        d.SkipAhead(7f * 60f, Vector2.Zero, rng, 150f);
        Assert.Equal(new[] { 1, 2 }, due);
    }
}
