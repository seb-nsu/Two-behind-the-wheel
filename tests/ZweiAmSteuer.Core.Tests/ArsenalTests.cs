using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Phase 3, Aufgabe 3.9: Evolutionen, neue Waffen, Kombos, neue Sonderkarten.</summary>
public class ArsenalTests
{
    private const float Dt = 1f / 60f;

    private static VehicleSnapshot Still(Vector2 pos = default) => new(pos, 0f, Vector2.Zero, 2.2f, false, false, false, 0f);

    private static CardPool EvolutionPool() => new(new[]
    {
        new CardDefinition { Id = "waffelrad_plus", Kind = CardKind.Standard, MaxStacks = 4 },
        new CardDefinition { Id = "turbo_modul", Kind = CardKind.Standard },
        new CardDefinition { Id = "magnet", Kind = CardKind.Standard, MaxStacks = 3 },
        new CardDefinition { Id = "sahne_moerser", Kind = CardKind.Standard },
        new CardDefinition { Id = "kondensator", Kind = CardKind.Compromise, Requires = new[] { "sahne_moerser" } },
        new CardDefinition { Id = "flammenwaffel", Kind = CardKind.Evolution, Requires = new[] { "waffelrad_plus:4", "turbo_modul" },
            Effects = new[] { CardEffect.Parse("FlameWaffle:flat:1") } },
    });

    [Fact]
    public void Evolution_erst_mit_Stufe_5_und_Passiv_dann_garantiert()
    {
        var pool = EvolutionPool();
        var stats = new RunStats();
        var rng = new DeterministicRandom(1);
        int evo = pool.IndexOf("flammenwaffel");
        for (int k = 0; k < 50; k++) Assert.DoesNotContain(evo, pool.DrawOffer(rng));

        for (int k = 0; k < 4; k++) pool.Take(pool.IndexOf("waffelrad_plus"), stats);
        Assert.False(pool.IsAvailable(evo));
        pool.Take(pool.IndexOf("turbo_modul"), stats);
        Assert.True(pool.IsAvailable(evo));
        for (int k = 0; k < 20; k++) Assert.Contains(evo, pool.DrawOffer(rng));

        pool.Take(evo, stats);
        Assert.Equal(1f, stats[StatId.FlameWaffle]);
        Assert.DoesNotContain(evo, pool.DrawOffer(rng));
    }

    [Fact]
    public void Kondensator_nur_mit_Moerser()
    {
        var pool = EvolutionPool();
        Assert.False(pool.IsAvailable(pool.IndexOf("kondensator")));
        pool.Take(pool.IndexOf("sahne_moerser"), new RunStats());
        Assert.True(pool.IsAvailable(pool.IndexOf("kondensator")));
    }

    [Fact]
    public void Moerser_laedt_schiesst_auf_Tastendruck_und_landet_spaeter()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.Stats.Add(StatId.MortarMounted, new StatModifier(StatModifierKind.Flat, 1f, "t"));
        var target = new Vector2(15f, 0f);
        w.Enemies.Spawn(target);
        w.Enemies[0].Speed = 0f;
        w.Tick(Still(), target, false, Dt, special: true);
        Assert.Equal(0, w.MortarShots); // noch nicht geladen
        for (int i = 0; i < (int)(CombatWorld.MortarChargeSeconds * 60) + 2; i++) w.Tick(Still(), target, false, Dt);
        Assert.Equal(1f, w.MortarCharge);
        w.Tick(Still(), target, false, Dt, special: true);
        Assert.Equal(1, w.MortarShots);
        Assert.Equal(1, w.Enemies.Count); // Granate fliegt noch
        for (int i = 0; i < 60; i++) w.Tick(Still(), target, false, Dt, special: true);
        Assert.Equal(0, w.Enemies.Count);
        Assert.Equal(1, w.Report.KillsBy(DamageSource.Mortar));
        Assert.Equal(1, w.MortarShots); // gedrückt halten schießt nicht nochmal
    }

    [Fact]
    public void Lautsprecher_betaeubt()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.Stats.Add(StatId.SpeakerMounted, new StatModifier(StatModifierKind.Flat, 1f, "t"));
        w.Stats.Add(StatId.WheelCount, new StatModifier(StatModifierKind.Flat, -2f, "t")); // keine Waffelräder, die schubsen
        w.Enemies.Spawn(new Vector2(6f, 0f));
        w.Enemies[0].Hp = 1000f;
        w.Enemies[0].MaxHp = 1000f;
        w.Enemies[0].Speed = 1f;
        for (int i = 0; i < 200; i++) w.Tick(Still(), Vector2.Zero, false, Dt);
        Assert.DoesNotContain(w.Blasts, b => b.Kind == BlastKind.Speaker); // ohne Turbo kein Knall
        var turbo = new VehicleSnapshot(Vector2.Zero, 0f, Vector2.Zero, 2.2f, false, false, false, 0f, Turbo: true);
        w.Tick(turbo, Vector2.Zero, false, Dt);
        Assert.True(w.Enemies[0].StunTimer > 0f, $"stun={w.Enemies[0].StunTimer} blasts={w.Blasts.Count} pos={w.Enemies[0].Pos}");
        Vector2 before = w.Enemies[0].Pos;
        w.Tick(turbo, Vector2.Zero, false, Dt);
        Assert.True(Vector2.Distance(before, w.Enemies[0].Pos) < 0.01f);
        Assert.Contains(w.Blasts, b => b.Kind == BlastKind.Speaker);
    }

    [Fact]
    public void Lautsprecher_wartet_auf_den_Takt()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.Stats.Add(StatId.SpeakerMounted, new StatModifier(StatModifierKind.Flat, 1f, "t"));
        w.Stats.Add(StatId.WheelCount, new StatModifier(StatModifierKind.Flat, -2f, "t"));
        w.Enemies.Spawn(new Vector2(6f, 0f));
        w.Enemies[0].Hp = 1000f;
        w.Enemies[0].MaxHp = 1000f;
        w.Tick(Still(), Vector2.Zero, false, Dt);
        var turbo = new VehicleSnapshot(Vector2.Zero, 0f, Vector2.Zero, 2.2f, false, false, false, 0f, Turbo: true);
        w.SpeakerBeatWait = 0.1f; // nächste Achtel in 0,1 s
        w.Tick(turbo, Vector2.Zero, false, Dt);
        Assert.True(w.SpeakerPending);
        Assert.Equal(0f, w.Enemies[0].StunTimer);
        int ticks = 1;
        while (w.SpeakerPending && ticks < 60) { w.Tick(turbo, Vector2.Zero, false, Dt); ticks++; }
        Assert.InRange(ticks, 6, 8); // 0,1 s bei 60 Hz
        Assert.True(w.Enemies[0].StunTimer > 0f);
        Assert.Contains(w.Blasts, b => b.Kind == BlastKind.Speaker);
    }

    [Fact]
    public void Lautsprecher_wartet_hoechstens_kurz()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.Stats.Add(StatId.SpeakerMounted, new StatModifier(StatModifierKind.Flat, 1f, "t"));
        w.Tick(Still(), Vector2.Zero, false, Dt);
        var turbo = new VehicleSnapshot(Vector2.Zero, 0f, Vector2.Zero, 2.2f, false, false, false, 0f, Turbo: true);
        w.SpeakerBeatWait = 5f;
        int ticks = 0;
        do { w.Tick(turbo, Vector2.Zero, false, Dt); ticks++; } while (w.SpeakerPending && ticks < 600);
        Assert.True(ticks <= (int)(CombatWorld.SpeakerBeatWaitMax / Dt) + 2, $"ticks={ticks}");
    }

    [Fact]
    public void Streusel_spruehen_nur_im_Drift()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.Stats.Add(StatId.WheelCount, new StatModifier(StatModifierKind.Flat, -2f, "t"));
        for (int i = 0; i < 120; i++) w.Tick(Still(), Vector2.Zero, false, Dt);
        Assert.True(w.SprinkleMounted);
        Assert.Equal(0, w.Projectiles.Count);
        var drift = new VehicleSnapshot(Vector2.Zero, 0f, new Vector2(0f, -10f), 4.5f, true, false, false, 1f);
        w.Tick(drift, Vector2.Zero, false, Dt);
        Assert.True(w.Projectiles.Count > 0); // erste Salve sofort beim Einlenken
    }

    [Fact]
    public void Hirnfrost_friert_ein_und_Rammen_zersplittert()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.Stats.Add(StatId.BrainFreeze, new StatModifier(StatModifierKind.Flat, 1f, "t"));
        w.Enemies.Spawn(new Vector2(0f, -6f));
        w.Enemies[0].Hp = w.Enemies[0].MaxHp = 200f;
        w.Enemies.Spawn(new Vector2(1.5f, -7f));
        w.Enemies[1].Hp = w.Enemies[1].MaxHp = 10f;
        for (int i = 0; i < 20 && w.Enemies[0].FrozenTimer <= 0f; i++) w.Tick(Still(), new Vector2(0f, -6f), true, Dt);
        Assert.True(w.Enemies[0].FrozenTimer > 0f);

        // Ein Standardgegner mit vielen HP: eingefroren zersplittert er beim Rammen trotzdem.
        w.Enemies[0].Type = EnemyArchetype.Gnome;
        var ram = new VehicleSnapshot(new Vector2(0f, -3.5f), 0f, new Vector2(0f, -10f), 2.2f, false, false, false, 1f);
        w.Tick(ram, Vector2.Zero, false, Dt);
        Assert.Equal(0, w.Enemies.Count); // gesplittert, Splitter erledigen den Nachbarn
        Assert.Contains(w.Blasts, b => b.Kind == BlastKind.Shatter);
    }

    [Fact]
    public void Feuer_auf_Oel_gibt_Fettbrand()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.Hazards.Spawn(new Vector2(10f, 0f), HazardKind.Oil, 1.4f, 9f);
        w.Hazards.Spawn(new Vector2(11f, 0f), HazardKind.Fire, 1.1f, 2f);
        w.Enemies.Spawn(new Vector2(12f, 2f));
        w.Tick(Still(), Vector2.Zero, false, Dt);
        Assert.Contains(w.Blasts, b => b.Kind == BlastKind.GreaseFire);
        Assert.Equal(1, w.Report.KillsBy(DamageSource.Fire));
    }

    [Fact]
    public void Frittenfett_zieht_Oelspur_Flammenwaffel_Feuerspur()
    {
        var drive = new VehicleSnapshot(Vector2.Zero, 0f, new Vector2(0f, -12f), 2.2f, false, false, false, 1f);
        var oil = new CombatWorld { SpawningEnabled = false };
        oil.Stats.Add(StatId.OilTrail, new StatModifier(StatModifierKind.Flat, 1f, "t"));
        for (int i = 0; i < 30; i++) oil.Tick(drive, Vector2.Zero, false, Dt);
        Assert.Contains(oil.Hazards.Items.ToArray(), h => h.Kind == HazardKind.Oil);

        var fire = new CombatWorld { SpawningEnabled = false };
        fire.Stats.Add(StatId.FlameWaffle, new StatModifier(StatModifierKind.Flat, 1f, "t"));
        for (int i = 0; i < 30; i++) fire.Tick(drive, Vector2.Zero, false, Dt);
        Assert.Contains(fire.Hazards.Items.ToArray(), h => h.Kind == HazardKind.Fire);
    }

    [Fact]
    public void Geister_Abschleppwagen_verhindert_das_Wrack()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        var slot = new SpecialSlot();
        slot.Load(0, SpecialEffect.GhostTow);
        Assert.False(slot.Press(0, true, w.Stats, w, Vector2.Zero)); // zündet nicht per Hupe
        w.Resources.TakeDamage(1000f);
        Assert.True(w.Resources.IsWrecked);
        slot.Tick(Dt, w.Stats, w);
        Assert.False(w.Resources.IsWrecked);
        Assert.True(w.InvulnerableTime > 0f);
        Assert.Equal(SpecialEffect.GhostTow, slot.Running);
        Assert.Equal(-1, slot.CardIndex);
    }

    [Fact]
    public void Finanzamt_trifft_den_staerksten()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.Enemies.Spawn(new Vector2(5f, 0f));
        var inspectorPos = new Vector2(20f, 0f);
        w.Enemies.SpawnInspector(inspectorPos);
        var slot = new SpecialSlot();
        slot.Load(0, SpecialEffect.TaxStrike);
        Assert.True(slot.Press(0, true, w.Stats, w, Vector2.Zero));
        Assert.Equal(2, w.Enemies.Count);
        var inspector = w.Enemies.Items.ToArray().First(e => e.Inspector);
        Assert.Equal(900f - SpecialSlot.TaxStrikeDamage, inspector.Hp, 1);
        Assert.Equal(8, w.Drops.Items.Length);
    }
}
