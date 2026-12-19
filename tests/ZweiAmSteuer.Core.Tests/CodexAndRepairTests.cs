using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Testrunde 07.12.2026: Gegner-Codex, Einsatz-Briefing und Heil-Extras (Werkzeugkasten, Pannendienst).</summary>
public class CodexAndRepairTests
{
    private const float Dt = 1f / 60f;

    private static VehicleSnapshot Still(Vector2 pos = default) => new(pos, 0f, Vector2.Zero, 2.2f, false, false, false, 0f);

    [Fact]
    public void Codex_enthaelt_jeden_Gegnertyp_genau_einmal()
    {
        Assert.Equal(EnemyArchetypes.All.Length, Bestiary.CodexOrder.Length);
        Assert.Equal(Bestiary.CodexOrder.Length, Bestiary.CodexOrder.Distinct().Count());
    }

    [Theory]
    [InlineData(BiomeId.Beach)]
    [InlineData(BiomeId.Camping)]
    [InlineData(BiomeId.Garden)]
    [InlineData(BiomeId.Harbour)]
    [InlineData(BiomeId.Volcano)]
    public void Briefing_nennt_alle_Gegner_des_Spawnplans_in_Auftrittsreihenfolge(BiomeId biome)
    {
        var list = Bestiary.ForBiome(biome);
        foreach (var p in CombatWorld.SpawnPlanFor(biome)) Assert.Contains(list, e => e.Type == p.Type);
        Assert.Equal(EnemyArchetype.Gnome, list[0].Type);
        // Im Vulkan steht der Finalboss „Der Kunde“ ganz am Ende, hinter dem Biom-Boss.
        int last = CombatWorld.HasCustomerBoss(biome) ? 2 : 1;
        if (last == 2) Assert.Equal(EnemyArchetype.Customer, list[^1].Type);
        Assert.Equal(CombatWorld.MidBossFor(biome), list[^(last + 1)].Type);
        Assert.Equal(CombatWorld.FinalBossFor(biome), list[^last].Type);
        Assert.True(list[^last].Boss && list[^(last + 1)].Boss);
        Assert.Equal(list.Count, list.Select(e => e.Type).Distinct().Count());
        var timed = list.Where(e => e.From >= 0f && !e.Boss).Select(e => e.From).ToList();
        Assert.Equal(timed.OrderBy(x => x), timed);
    }

    [Fact]
    public void Strand_hat_keine_Maulwurf_freie_Luecke_und_Garten_keine_Quallen()
    {
        Assert.Contains(Bestiary.ForBiome(BiomeId.Beach), e => e.Type == EnemyArchetype.Mole);
        Assert.DoesNotContain(Bestiary.ForBiome(BiomeId.Garden), e => e.Type == EnemyArchetype.Jelly);
        Assert.Contains(BiomeId.Beach, Bestiary.BiomesOf(EnemyArchetype.Jelly));
        Assert.DoesNotContain(BiomeId.Garden, Bestiary.BiomesOf(EnemyArchetype.Jelly));
        Assert.Equal(Biomes.Playable.Length, Bestiary.BiomesOf(EnemyArchetype.Gnome).Count);
    }

    [Fact]
    public void Profil_merkt_sich_gesehene_Gegner_und_speichert_sie()
    {
        var p = new MetaProfile();
        Assert.False(p.HasSeen(EnemyArchetype.Gull));
        Assert.True(p.MarkSeen(EnemyArchetype.Gull));
        Assert.False(p.MarkSeen(EnemyArchetype.Gull));
        p.MarkSeen(EnemyArchetype.CrabBoss);
        Assert.Equal(2, p.CodexCount);
        Assert.Equal(Bestiary.ForBiome(BiomeId.Beach).Count - 2, Bestiary.NewCount(BiomeId.Beach, p.HasSeen));

        var loaded = MetaProfile.FromValues(p.ToValues());
        Assert.True(loaded.HasSeen(EnemyArchetype.Gull));
        Assert.True(loaded.HasSeen(EnemyArchetype.CrabBoss));
        Assert.False(loaded.HasSeen(EnemyArchetype.Mole));
    }

    [Fact]
    public void Unsinnige_Codex_Bits_werden_beim_Laden_verworfen()
    {
        var v = new MetaProfile().ToValues();
        v["codex_gesehen"] = 1 << 30;
        Assert.Equal(0, MetaProfile.FromValues(v).CodexCount);
    }

    [Fact]
    public void Werkzeugkasten_repariert_ein_Fuenftel()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.Resources.TakeDamage(50f);
        w.Drops.Spawn(new Vector2(1f, 0f), DropKind.RepairKit);
        for (int t = 0; t < 30; t++) w.Tick(Still(), Vector2.Zero, false, Dt);
        Assert.Equal(0, w.Drops.Count);
        Assert.Equal(1, w.RepairKitsPicked);
        Assert.Equal(70f, w.Resources.Hp, 1);
        Assert.Equal(0, DropField.XpValue(DropKind.RepairKit));
    }

    [Fact]
    public void Werkzeugkasten_heilt_auch_bei_viel_MaxHP_feste_20()
    {
        // Regression 10.12.2026: Der Kasten heilte 20 % der MaxHP, mit dem Müllwagen (+50 HP) also 30 statt 20.
        var w = new CombatWorld { SpawningEnabled = false };
        w.Stats.Add(ZweiAmSteuer.Core.Stats.StatId.MaxHp, new ZweiAmSteuer.Core.Stats.StatModifier(ZweiAmSteuer.Core.Stats.StatModifierKind.Flat, 50f, "Test"));
        w.Tick(Still(), Vector2.Zero, false, Dt);
        Assert.Equal(150f, w.Resources.MaxHp, 1);
        w.Resources.TakeDamage(w.Resources.Hp - 70f);
        w.Drops.Spawn(new Vector2(1f, 0f), DropKind.RepairKit);
        for (int t = 0; t < 30; t++) w.Tick(Still(), Vector2.Zero, false, Dt);
        Assert.Equal(1, w.RepairKitsPicked);
        Assert.Equal(90f, w.Resources.Hp, 1);
    }

    [Fact]
    public void Werkzeugkasten_faellt_bei_wenig_HP_oefter()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        float full = w.RepairKitChance(tough: false);
        float fullTough = w.RepairKitChance(tough: true);
        w.Resources.TakeDamage(80f);
        Assert.Equal(full * 4f, w.RepairKitChance(tough: false), 4);
        Assert.True(w.RepairKitChance(tough: true) > fullTough);
        Assert.True(fullTough > full);
    }

    [Fact]
    public void Boss_laesst_immer_einen_Werkzeugkasten_fallen()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.OnEnemyDied(new EnemyDeath(Vector2.Zero, false, DamageSource.Other, Boss: true, EnemyArchetype.CrabBoss));
        Assert.Contains(w.Drops.Items.ToArray(), d => d.Kind == DropKind.RepairKit);
    }

    [Fact]
    public void Werkzeugkaesten_aus_Kills_kommen_hoechstens_einmal_pro_Minute()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        int Kits() => w.Drops.Items.ToArray().Count(d => d.Kind == DropKind.RepairKit);
        for (int i = 0; i < 200; i++) w.OnEnemyDied(new EnemyDeath(new Vector2(i, 0f), true, Type: EnemyArchetype.Elite));
        Assert.Equal(1, Kits());
        // Eine Minute später (Wagen weit weg, damit nichts eingesammelt wird) darf der nächste fallen.
        var far = new VehicleSnapshot(new Vector2(0f, 500f), 0f, Vector2.Zero, 2.2f, false, false, false, 0f);
        for (int t = 0; t < 60 * 61; t++) w.Tick(far, Vector2.Zero, false, Dt);
        for (int i = 0; i < 200; i++) w.OnEnemyDied(new EnemyDeath(new Vector2(i, 0f), true, Type: EnemyArchetype.Elite));
        Assert.Equal(2, Kits());
    }

    [Fact]
    public void Pannendienst_repariert_die_Haelfte_und_schuetzt_kurz()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.Resources.TakeDamage(70f);
        var slot = new SpecialSlot();
        slot.Load(0, SpecialEffect.PitCrew);
        Assert.True(slot.Press(0, true, w.Stats, w, Vector2.Zero));
        Assert.Equal(80f, w.Resources.Hp, 1);
        Assert.True(w.InvulnerableTime >= SpecialSlot.PitCrewInvulnerable);
        Assert.Equal(-1, slot.CardIndex);
    }
}
