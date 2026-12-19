using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.RegularExpressions;
using Xunit;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Evolutionen je zentrale Waffe und Kartenfamilien (Gutachten 18.12.2026, Punkt 16, GDD 7.4).</summary>
public class BuildTests
{
    private const float Dt = 1f / 60f;
    private static readonly VehicleSnapshot Still = new(Vector2.Zero, 0f, Vector2.Zero, 2.2f, false, false, false, 0f);

    private static void Set(CombatWorld w, StatId id, float value = 1f) => w.Stats.Add(id, new StatModifier(StatModifierKind.Flat, value, "t"));

    private static CombatWorld Quiet()
    {
        var w = new CombatWorld { SpawningEnabled = false, CustomersEnabled = false };
        Set(w, StatId.WheelCount, -2f); // keine Waffelräder, die mitschubsen
        return w;
    }

    private static int Spawn(CombatWorld w, Vector2 pos, float hp = 1000f)
    {
        w.Enemies.Spawn(pos);
        int i = w.Enemies.Count - 1;
        w.Enemies[i].Hp = w.Enemies[i].MaxHp = hp;
        w.Enemies[i].Speed = 0f;
        return i;
    }

    // ---------------- Kartenpool ----------------

    private static CardPool FamilyPool() => new(new[]
    {
        new CardDefinition { Id = "a_drift1", Family = CardFamily.Drift },
        new CardDefinition { Id = "a_drift2", Family = CardFamily.Drift },
        new CardDefinition { Id = "b_frost", Family = CardFamily.FrostRam },
        new CardDefinition { Id = "c1" }, new CardDefinition { Id = "c2" }, new CardDefinition { Id = "c3" },
        new CardDefinition { Id = "c4" }, new CardDefinition { Id = "c5" }, new CardDefinition { Id = "c6" },
    });

    private static int Offered(CardPool pool, string id, uint seed)
    {
        var rng = new DeterministicRandom(seed);
        int idx = pool.IndexOf(id), n = 0;
        for (int k = 0; k < 3000; k++) if (pool.DrawOffer(rng).Contains(idx)) n++;
        return n;
    }

    [Fact]
    public void Familienkarten_kommen_oefter_wenn_man_schon_eine_hat()
    {
        var pool = FamilyPool();
        int before = Offered(pool, "a_drift2", 7);
        int frostBefore = Offered(pool, "b_frost", 7);
        pool.Take(pool.IndexOf("a_drift1"), new RunStats());
        int after = Offered(pool, "a_drift2", 7);
        int frostAfter = Offered(pool, "b_frost", 7);
        Assert.True(after > before * 1.15f, $"vorher {before}, nachher {after}");
        Assert.True(frostAfter <= frostBefore * 1.1f, $"fremde Familie vorher {frostBefore}, nachher {frostAfter}");
        Assert.Equal(1, pool.FamilyCount(CardFamily.Drift));
        Assert.Equal(2, pool.FamilySize(CardFamily.Drift));
        Assert.Equal(0, pool.FamilyCount(CardFamily.None));
    }

    [Fact]
    public void Fuehrende_Familie_erst_ab_zwei_Karten()
    {
        var pool = FamilyPool();
        var stats = new RunStats();
        pool.Take(pool.IndexOf("b_frost"), stats);
        Assert.Equal(CardFamily.None, pool.LeadingFamily());
        pool.Take(pool.IndexOf("a_drift1"), stats);
        pool.Take(pool.IndexOf("a_drift2"), stats);
        Assert.Equal(CardFamily.Drift, pool.LeadingFamily());
    }

    [Fact]
    public void Bimmel_Karten_schon_in_Runde_1()
    {
        // Seit Punkt 13 (Gutachten 18.12.2026) gehört die Bimmel zur ersten Runde, ihre Karten also auch.
        var card = new CardDefinition { Id = "glockenspiel", NeedsChime = true, Family = CardFamily.Chime };
        Assert.False(new OnboardingRules(1).Locks(card));
        Assert.False(new OnboardingRules(2).Locks(card));
        Assert.False(OnboardingRules.Full.Locks(card));
        Assert.False(new OnboardingRules(1).Locks(new CardDefinition { Id = "x" }));
    }

    [Fact]
    public void Neue_Regelkarten_sind_anfangs_gesperrt()
    {
        foreach (string id in new[] { "eisbrecher", "stammkundschaft", "kettenreaktion" })
            Assert.True(MetaProfile.IsLockedAtStart(id), id);
        Assert.False(MetaProfile.IsLockedAtStart("knallzucker"));
    }

    // ---------------- Spieldaten ----------------

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "game", "data", "cards"))) dir = dir.Parent;
        return dir!.FullName;
    }

    private sealed record CardFile(string Id, CardKind Kind, CardFamily Family, bool NeedsChime, string[] Requires);

    private static List<CardFile> CardFiles() => Directory.GetFiles(Path.Combine(Root(), "game", "data", "cards"), "*.tres").Select(f =>
    {
        var kv = File.ReadAllLines(f).Select(l => l.Split(" = ", 2)).Where(p => p.Length == 2).ToDictionary(p => p[0].Trim(), p => p[1].Trim());
        string[] req = kv.TryGetValue("Requires", out var r) ? Regex.Matches(r, "\"([^\"]*)\"").Select(m => m.Groups[1].Value).ToArray() : Array.Empty<string>();
        return new CardFile(kv["Id"].Trim('"'), (CardKind)int.Parse(kv["Kind"]),
            (CardFamily)int.Parse(kv.GetValueOrDefault("Family", "0")), kv.GetValueOrDefault("NeedsChime") == "true", req);
    }).ToList();

    [Fact]
    public void Jede_zentrale_Waffe_hat_eine_Evolution_und_jede_Familie_genug_Karten()
    {
        var cards = CardFiles();
        var ids = cards.Select(c => c.Id).ToHashSet();
        var evolutions = cards.Where(c => c.Kind == CardKind.Evolution).ToList();
        Assert.Equal(6, evolutions.Count);
        // Waffe (mit Stufe) und Passiv-Modul, beides gibt es als Karte.
        foreach (var e in evolutions)
        {
            Assert.Equal(2, e.Requires.Length);
            Assert.All(e.Requires, r => Assert.Contains(r.Split(':')[0], ids));
            Assert.NotEqual(CardFamily.None, e.Family);
        }
        foreach (string weapon in new[] { "softeis_stufe", "waffelrad_plus", "streusel_plus", "moerser_stufe", "lautsprecher_stufe", "greifhaken_katapult" })
            Assert.Contains(evolutions, e => e.Requires.Any(r => r.Split(':')[0] == weapon));
        foreach (var f in Enum.GetValues<CardFamily>().Where(f => f != CardFamily.None))
            Assert.True(cards.Count(c => c.Family == f) >= 3, $"{f} hat zu wenige Karten");
        // Wer die Bimmel braucht, ist in der Bimmel-Familie; Evolutionen mit Bimmel-Voraussetzung brauchen sie auch.
        Assert.All(cards.Where(c => c.NeedsChime), c => Assert.Equal(CardFamily.Chime, c.Family));
        var chimeIds = cards.Where(c => c.NeedsChime).Select(c => c.Id).ToHashSet();
        Assert.All(evolutions.Where(e => e.Requires.Any(r => chimeIds.Contains(r.Split(':')[0]))), e => Assert.True(e.NeedsChime, e.Id));
    }

    // ---------------- Drift ----------------

    [Fact]
    public void Regenbogen_Spur_bremst_und_verletzt()
    {
        var w = Quiet();
        Set(w, StatId.RainbowTrail);
        var drift = new VehicleSnapshot(Vector2.Zero, 0f, new Vector2(0f, -10f), 2.2f, true, false, false, 1f);
        var drive = drift with { Drifting = false };
        for (int i = 0; i < 30; i++) w.Tick(drive, new Vector2(0f, -20f), false, Dt);
        Assert.DoesNotContain(w.Hazards.Items.ToArray(), h => h.Kind == HazardKind.Sprinkles); // nur im Drift
        w.Tick(drift, new Vector2(0f, -20f), false, Dt);
        var spot = w.Hazards.Items.ToArray().Single(h => h.Kind == HazardKind.Sprinkles);
        int e = Spawn(w, spot.Pos, 100f);
        w.Tick(Still with { Pos = new Vector2(50f, 50f) }, new Vector2(50f, 30f), false, Dt);
        Assert.True(w.Enemies[e].SlowTimer > 0f);
        Assert.True(w.Enemies[e].Hp < 100f);
    }

    [Fact]
    public void Driftreifen_daempfen_Kontaktschaden_nur_im_Drift()
    {
        float Loss(bool drifting, bool tyres)
        {
            var w = Quiet();
            if (tyres) w.Stats.Add(StatId.DriftDamageTaken, new StatModifier(StatModifierKind.PercentAdditive, -0.4f, "t"));
            Spawn(w, new Vector2(0f, 1.5f));
            var v = Still with { Drifting = drifting };
            float hp = w.Resources.Hp;
            w.Tick(v, Vector2.Zero, false, Dt);
            return hp - w.Resources.Hp;
        }
        float plain = Loss(true, false);
        Assert.True(plain > 0f);
        Assert.Equal(plain * 0.6f, Loss(true, true), 3);
        Assert.Equal(plain, Loss(false, true), 3);
    }

    // ---------------- Frost und Rammen ----------------

    [Fact]
    public void Eisbrecher_friert_Gerammte_ein_und_der_naechste_Stoss_zersplittert()
    {
        var w = Quiet();
        Set(w, StatId.FrostRam);
        int e = Spawn(w, new Vector2(0f, -2.5f), 500f);
        w.Enemies[e].Type = EnemyArchetype.Gnome;
        int bystander = Spawn(w, new Vector2(2f, -3.5f), 500f);
        var ram = new VehicleSnapshot(Vector2.Zero, 0f, new Vector2(0f, -12f), 2.2f, false, false, false, 1f);
        w.Tick(ram, Vector2.Zero, false, Dt);
        Assert.True(w.Enemies[e].FrozenTimer > 0f);
        Assert.Equal(1, w.RamFreezes);
        w.Enemies[e].Pos = new Vector2(0f, -2.5f);
        w.Enemies[e].Knock = Vector2.Zero;
        w.Enemies[e].RamCooldown = 0f;
        float bystanderHp = w.Enemies[bystander].Hp;
        w.Tick(ram, Vector2.Zero, false, Dt);
        Assert.Contains(w.Blasts, b => b.Kind == BlastKind.Shatter);
        // Der Splitter trifft den Nachbarn und friert ihn ein (er überlebt mit 500 HP).
        int n = Enumerable.Range(0, w.Enemies.Count).Single(i => w.Enemies[i].MaxHp == 500f && w.Enemies[i].Hp > 0f && w.Enemies[i].Hp < bystanderHp + 1f);
        Assert.True(w.Enemies[n].FrozenTimer > 0f);
    }

    [Fact]
    public void Ohne_Eisbrecher_friert_Rammen_nicht_ein()
    {
        var w = Quiet();
        int e = Spawn(w, new Vector2(0f, -2.5f), 500f);
        var ram = new VehicleSnapshot(Vector2.Zero, 0f, new Vector2(0f, -12f), 2.2f, false, false, false, 1f);
        w.Tick(ram, Vector2.Zero, false, Dt);
        Assert.Equal(0f, w.Enemies[e].FrozenTimer);
    }

    // ---------------- Greifhaken ----------------

    [Fact]
    public void Schrottsammler_laedt_mit_jedem_Wurf()
    {
        var w = Quiet();
        Set(w, StatId.HookCharge);
        Set(w, StatId.MortarMounted);
        w.ThrowImpact(ThrowableKind.Barrel, new Vector2(20f, 0f), Vector2.UnitX);
        Assert.Equal(CombatWorld.HookSpecialCharge, w.SpecialCharge, 3);
        Assert.Equal(CombatWorld.HookMortarCharge, w.MortarCharge, 3);
    }

    [Fact]
    public void Abrissbirne_prallt_nach_und_schlaegt_zweimal_ein()
    {
        var w = Quiet();
        Set(w, StatId.WreckingBall);
        int far = Spawn(w, new Vector2(20f + CombatWorld.BounceDistance, 0f), 20f);
        w.ThrowImpact(ThrowableKind.Barrel, new Vector2(20f, 0f), Vector2.UnitX);
        Assert.Equal(1, w.Bounces);
        Assert.Equal(20f, w.Enemies[far].Hp); // erst nach der Verzögerung
        for (int i = 0; i < (int)(CombatWorld.BounceDelay / Dt) + 3; i++) w.Tick(Still, Vector2.Zero, false, Dt);
        Assert.Equal(0, w.Enemies.Count);
        Assert.Equal(1, w.Report.KillsBy(DamageSource.Hook));
    }

    [Fact]
    public void Ohne_Richtung_kein_Nachprall()
    {
        var w = Quiet();
        Set(w, StatId.WreckingBall);
        w.ThrowImpact(ThrowableKind.Barrel, new Vector2(20f, 0f), Vector2.Zero);
        Assert.Equal(0, w.PendingBlasts);
    }

    // ---------------- Bimmel ----------------

    [Fact]
    public void Glockenspiel_verkuerzt_die_Pause()
    {
        var w = Quiet();
        w.Stats.Add(StatId.ChimeCooldown, new StatModifier(StatModifierKind.PercentAdditive, -0.3f, "t"));
        w.Chime(Vector2.Zero);
        Assert.Equal(CombatWorld.ChimeCooldown * 0.7f, w.ChimeCooldownLeft, 3);
    }

    [Fact]
    public void Bimmel_Bass_knallt_im_Takt_der_Melodie()
    {
        var w = Quiet();
        Set(w, StatId.SpeakerMounted);
        Set(w, StatId.ChimeBass);
        int e = Spawn(w, new Vector2(CombatWorld.SpeakerRadius * 1.2f, 0f)); // nur mit dem größeren Radius erreichbar
        w.Chime(Vector2.Zero);
        w.Tick(Still, Vector2.Zero, false, Dt);
        Assert.True(w.Enemies[e].StunTimer > 0f);
        for (int i = 0; i < (int)(CombatWorld.ChimeDuration / Dt); i++) w.Tick(Still, Vector2.Zero, false, Dt);
        Assert.Equal(CombatWorld.ChimeBassWaves, w.BassWaves);
    }

    [Fact]
    public void Bimmel_Bass_braucht_den_Lautsprecher()
    {
        var w = Quiet();
        Set(w, StatId.ChimeBass);
        w.Chime(Vector2.Zero);
        for (int i = 0; i < 120; i++) w.Tick(Still, Vector2.Zero, false, Dt);
        Assert.Equal(0, w.BassWaves);
    }

    [Fact]
    public void Stammkundschaft_laedt_beim_Bimmel_Kunden()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        Set(w, StatId.ChimeRegulars);
        w.Customers.Spawn(new Vector2(0f, -9f), IceFlavor.Strawberry, heard: true);
        for (int i = 0; i < 90; i++) w.Tick(Still, new Vector2(0f, -9f), true, Dt);
        Assert.Equal(1, w.Report.ChimeServes);
        Assert.True(w.SpecialCharge >= CombatWorld.RegularsSpecialCharge - 0.01f, $"Ladung {w.SpecialCharge}");
    }

    // ---------------- Explosionen ----------------

    private static void FireMortar(CombatWorld w, Vector2 target)
    {
        Set(w, StatId.MortarMounted);
        w.MortarCharge = 1f;
        w.Tick(Still, target, false, Dt, special: true);
        for (int i = 0; i < 90; i++) w.Tick(Still, target, false, Dt);
    }

    [Fact]
    public void Knallzucker_vergroessert_den_Moerser()
    {
        var target = new Vector2(15f, 0f);
        var plain = Quiet();
        int a = Spawn(plain, target + new Vector2(CombatWorld.MortarRadius * 1.15f, 0f));
        FireMortar(plain, target);
        Assert.Equal(1000f, plain.Enemies[a].Hp);

        var big = Quiet();
        big.Stats.Add(StatId.BlastRadius, new StatModifier(StatModifierKind.PercentAdditive, 0.3f, "t"));
        int b = Spawn(big, target + new Vector2(CombatWorld.MortarRadius * 1.15f, 0f));
        FireMortar(big, target);
        Assert.True(big.Enemies[b].Hp < 1000f);
    }

    [Fact]
    public void Streubombe_wirft_vier_Nachzuegler()
    {
        var w = Quiet();
        Set(w, StatId.ClusterMortar);
        FireMortar(w, new Vector2(15f, 0f));
        Assert.Equal(CombatWorld.ClusterBomblets, w.Bomblets);
        Assert.Equal(0, w.PendingBlasts);
    }

    [Fact]
    public void Kettenreaktion_laesst_Explosionsopfer_explodieren_und_schubst_den_Wagen()
    {
        var w = Quiet();
        Set(w, StatId.ChainReaction);
        // Viele schwache Gegner neben dem Wagen: ein Fass in der Nähe erledigt sie, einige explodieren nach.
        for (int k = 0; k < 20; k++) Spawn(w, new Vector2(3f + k % 5 * 0.4f, k / 5 * 0.4f), 5f);
        w.Enemies.RebuildGrid();
        w.ThrowImpact(ThrowableKind.Barrel, new Vector2(3.5f, 0.5f), Vector2.Zero);
        w.FlushDeaths();
        Assert.True(w.ChainBlasts > 0, $"kills={w.Resources.Kills} n={w.Enemies.Count}");
        Assert.True(w.PendingBlasts > 0);
        for (int i = 0; i < 20; i++) w.Tick(Still, Vector2.Zero, false, Dt);
        Assert.True(w.ChainShoves > 0, $"chains={w.ChainBlasts}");
        Assert.Equal(w.Resources.MaxHp, w.Resources.Hp); // Risiko ist Schubsen, kein Schaden
    }

    [Fact]
    public void Kettenreaktion_bleibt_endlich()
    {
        var w = Quiet();
        Set(w, StatId.ChainReaction);
        for (int k = 0; k < 300; k++) Spawn(w, new Vector2(30f + k % 20 * 0.8f, k / 20 * 0.8f), 5f);
        w.Enemies.RebuildGrid();
        w.ThrowImpact(ThrowableKind.Barrel, new Vector2(38f, 6f), Vector2.Zero, blastScale: 3f);
        w.FlushDeaths();
        for (int i = 0; i < 600 && w.PendingBlasts > 0; i++) w.Tick(Still, Vector2.Zero, false, Dt);
        Assert.Equal(0, w.PendingBlasts);
        Assert.InRange(w.ChainBlasts, 1, 300);
    }
}
