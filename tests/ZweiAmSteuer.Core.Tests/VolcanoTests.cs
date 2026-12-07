using System.Linq;
using System.Numerics;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.World;
using Xunit;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Vulkan-Freizeitpark (Biom 5, 07.12.2026): Layout, Lava, Feuer-Rammbock, Piñata-Karte, Gegnermix.</summary>
public class VolcanoTests
{
    private const float Dt = 1f / 60f;
    private static readonly VehicleSnapshot Far = new(new Vector2(-150f, -150f), 0f, Vector2.Zero, 2.2f, false, false, false, 1f);

    private static VehicleSnapshot At(Vector2 pos, float speed = 0f, bool airborne = false) =>
        new(pos, 0f, new Vector2(0f, -speed), 2.2f, false, false, airborne, 1f);

    [Fact]
    public void Vulkan_ist_Biom_fuenf_und_oeffnet_nach_25_Stopps()
    {
        Assert.Equal(BiomeId.Volcano, Biomes.Parse("vulkan"));
        Assert.Equal(BiomeId.Volcano, Biomes.Parse("Freizeitpark"));
        Assert.Equal(BiomeId.Volcano, Biomes.FromByte(5));
        Assert.Contains(BiomeId.Volcano, Biomes.Playable);
        Assert.Equal("BIOME_VOLCANO", Biomes.NameKey(BiomeId.Volcano));
        Assert.Same(VolcanoLayout.Depots, Biomes.Depots(BiomeId.Volcano));
        Assert.Equal(5, ZweiAmSteuer.Core.Audio.MusicCatalog.ForBiome((int)BiomeId.Volcano).Biome);
        Assert.Equal(25, MetaProfile.StopsToUnlock(BiomeId.Volcano));
        Assert.True(MetaProfile.StopsToUnlock(BiomeId.Volcano) > MetaProfile.StopsToUnlock(BiomeId.Harbour));
        Assert.True(Biomes.IsWater(BiomeId.Volcano, VolcanoLayout.LavaLake));
        Assert.True(Biomes.IsWater(BiomeId.Volcano, VolcanoLayout.Volcano));
        Assert.False(Biomes.IsWater(BiomeId.Volcano, Vector2.Zero));
    }

    [Fact]
    public void Lava_bricht_an_Bruecken_und_Daemmen_ab()
    {
        Assert.True(VolcanoLayout.InLava(new Vector2(78f, -70f)));
        Assert.True(VolcanoLayout.InLava(VolcanoLayout.LavaLake));
        Assert.False(VolcanoLayout.InLava(Vector2.Zero));
        // Steinbrücke: der Ostbach hat am Hauptweg eine Lücke, unter dem Start-Korridor fließt der Nordbach im Tunnel.
        Assert.False(VolcanoLayout.InLava(new Vector2(78f, 0f)));
        Assert.False(VolcanoLayout.InLava(new Vector2(0f, -78f)));
        // Jeder Damm überspannt Lava, auf dem Damm ist keine Lava.
        foreach (var r in VolcanoLayout.Rails)
        {
            Assert.True(VolcanoLayout.NearLava(r.Center, 0f), r.ToString());
            Assert.False(VolcanoLayout.InLava(r.Center), r.ToString());
            Assert.Equal(VolcanoLayout.RailHeight, r.HeightAt(r.Center));
            var foot = r.Center + r.Direction * (VolcanoLayout.Rail.HalfLength - 0.01f);
            Assert.InRange(r.HeightAt(foot), 0f, 0.05f);
            for (int s = -1; s <= 1; s += 2)
            {
                var (pad, facing) = r.Pad(s);
                Assert.False(VolcanoLayout.NearLava(pad, 1f), $"{r} Pad {s}");
                Assert.False(VolcanoLayout.InVolcano(pad), $"{r} Pad {s}");
                Assert.True(Vector2.Dot(r.Center - pad, facing) > 0f);
            }
        }
        // Kein Hauptweg führt durch Lava (nur Brücken und Dämme).
        foreach (var l in VolcanoLayout.Paths)
            for (float t = l.From; t <= l.To; t += 1f)
            {
                var p = l.AlongZ ? new Vector2(l.Center, t) : new Vector2(t, l.Center);
                Assert.False(VolcanoLayout.InLava(p), p.ToString());
                Assert.False(VolcanoLayout.InVolcano(p), p.ToString());
            }
        Assert.Equal(VolcanoLayout.AshSpeedFactor, VolcanoLayout.GroundSpeed(VolcanoLayout.Volcano + new Vector2(-40f, 10f)));
        Assert.Equal(1f, VolcanoLayout.GroundSpeed(Vector2.Zero));
    }

    [Fact]
    public void Lager_Pinatas_und_Abwuerfe_liegen_frei()
    {
        foreach (var d in VolcanoLayout.Depots)
        {
            Assert.False(VolcanoLayout.NearLava(d.Pos, 1.5f), d.ToString());
            Assert.False(VolcanoLayout.IsReserved(d.Pos), d.ToString());
            Assert.False(VolcanoLayout.OnPath(d.Pos), d.ToString());
            Assert.False(VolcanoLayout.InVolcano(d.Pos, 2f), d.ToString());
            Assert.False(VolcanoLayout.OnRail(d.Pos, 2f), d.ToString());
        }
        foreach (var p in VolcanoLayout.Pinatas.Concat(VolcanoLayout.Dinos))
        {
            Assert.False(VolcanoLayout.NearLava(p, 2f), p.ToString());
            Assert.False(VolcanoLayout.OnPath(p), p.ToString());
            Assert.False(VolcanoLayout.IsReserved(p), p.ToString());
            Assert.False(VolcanoLayout.OnRail(p, 2f), p.ToString());
        }
        Assert.True(VolcanoLayout.Depots.Where(d => d.Kind == DepotKind.Magma).Sum(d => d.Count) >= 15);
        var supply = new SupplyDrops();
        var rng = new DeterministicRandom(11);
        var drops = new System.Collections.Generic.List<SupplyDrop>();
        for (int i = 0; i < 60 * 600; i++)
            if (supply.Tick(Dt, new Vector2(-30f, 60f), 175f, rng, p => Biomes.FreeForDrop(BiomeId.Volcano, p), BiomeId.Volcano) is { } d) drops.Add(d);
        Assert.True(drops.Count >= 10);
        Assert.All(drops, d => Assert.True(VolcanoLayout.FreeForDrop(d.Pos)));
        Assert.Contains(drops, d => d.Kind == DepotKind.Magma);
    }

    [Fact]
    public void Lava_kostet_HP_und_zuendet_die_Stossstange()
    {
        var w = new CombatWorld { SpawningEnabled = false, Biome = BiomeId.Volcano };
        float hp = w.Resources.Hp;
        var lava = new Vector2(78f, -70f);
        for (int i = 0; i < 60; i++) w.Tick(At(lava), Vector2.Zero, false, Dt);
        Assert.InRange(hp - w.Resources.Hp, CombatWorld.LavaDamagePerSecond * 0.9f, CombatWorld.LavaDamagePerSecond * 1.1f);
        Assert.True(w.FireRamTimer > CombatWorld.LavaIgniteSeconds - 0.1f);
        Assert.True(w.LavaSeconds > 0.9f);
        // Im Sprung über die Lava passiert nichts.
        float before = w.Resources.Hp;
        for (int i = 0; i < 30; i++) w.Tick(At(lava, airborne: true), Vector2.Zero, false, Dt);
        Assert.Equal(before, w.Resources.Hp);
        // Am Strand ist dieselbe Stelle keine Lava.
        var beach = new CombatWorld { SpawningEnabled = false };
        float bhp = beach.Resources.Hp;
        for (int i = 0; i < 30; i++) beach.Tick(At(lava), Vector2.Zero, false, Dt);
        Assert.Equal(bhp, beach.Resources.Hp);
        Assert.Equal(0f, beach.FireRamTimer);
    }

    [Fact]
    public void Gegner_verbrennen_in_der_Lava_Bosse_nicht()
    {
        var w = new CombatWorld { SpawningEnabled = false, Biome = BiomeId.Volcano };
        w.Enemies.Spawn(new Vector2(78f, -60f));
        w.Enemies.SpawnBoss(new Vector2(78f, -40f), 2000f, 0f);
        float bossHp = w.Enemies[1].Hp;
        for (int i = 0; i < 60 * 4 && w.LavaKills == 0; i++)
        {
            // Gegner bleiben in der Lava stehen (Ziel liegt im Bach).
            w.Tick(At(new Vector2(78f, -50f)) with { Invulnerable = true }, Vector2.Zero, false, Dt);
        }
        Assert.Equal(1, w.LavaKills);
        Assert.Contains(w.Enemies.Items.ToArray(), e => e.Boss && e.Hp >= bossHp - 1f);
    }

    [Fact]
    public void Magma_Fass_macht_den_Feuer_Rammbock()
    {
        var plain = new CombatWorld { SpawningEnabled = false, GodMode = true };
        var fire = new CombatWorld { SpawningEnabled = false, GodMode = true };
        fire.MagmaBarrel(new Vector2(10f, 10f));
        Assert.Equal(CombatWorld.MagmaRamSeconds, fire.FireRamTimer);
        Assert.Contains(fire.Blasts, b => b.Kind == BlastKind.Explosion);
        foreach (var w in new[] { plain, fire })
        {
            w.Enemies.Spawn(new Vector2(0f, -2f), EnemyArchetype.Bucket);
            w.Enemies.RebuildGrid();
            w.Tick(At(Vector2.Zero, speed: 14f), Vector2.Zero, false, Dt);
        }
        float plainDmg = plain.Enemies.Items.ToArray().Select(e => e.MaxHp - e.Hp).DefaultIfEmpty(999f).First();
        float fireDmg = fire.Enemies.Items.ToArray().Select(e => e.MaxHp - e.Hp).DefaultIfEmpty(999f).First();
        Assert.True(fireDmg > plainDmg * 1.5f || fire.Enemies.Count == 0, $"{plainDmg} / {fireDmg}");
        Assert.Equal(1, fire.FireRamHits);
        Assert.Contains(fire.Hazards.Items.ToArray(), h => h.Kind == HazardKind.Fire);
        // Läuft ab.
        for (int i = 0; i < (int)((CombatWorld.MagmaRamSeconds + 0.2f) / Dt); i++) fire.Tick(Far, Vector2.Zero, false, Dt);
        Assert.Equal(0f, fire.FireRamTimer);
    }

    [Fact]
    public void Pinata_zieht_eine_freie_Sonderkarte()
    {
        var cards = new[] { "a", "b" }.Select(id => new CardDefinition { Id = id, MaxStacks = 3 }).ToList();
        cards.Add(new CardDefinition { Id = "s1", Kind = CardKind.Special, Special = SpecialEffect.HolyGrenade });
        cards.Add(new CardDefinition { Id = "s2", Kind = CardKind.Special, Special = SpecialEffect.SugarRush });
        var pool = new CardPool(cards);
        var rng = new DeterministicRandom(5);
        for (int i = 0; i < 40; i++) Assert.Equal(CardKind.Special, pool[pool.RandomSpecial(rng)].Kind);
        pool.Exclude(new[] { "s1" });
        for (int i = 0; i < 40; i++) Assert.Equal("s2", pool[pool.RandomSpecial(rng)].Id);
        pool.Exclude(new[] { "s1", "s2" });
        Assert.Equal(-1, pool.RandomSpecial(rng));
    }

    [Fact]
    public void Gegnermix_im_Vulkan_ist_voller_und_ohne_Meeresgetier()
    {
        var volcano = Enumerable.Range(1, 3000).Select(n => CombatWorld.PlannedType(n, 600f, BiomeId.Volcano, out _)).ToList();
        var beach = Enumerable.Range(1, 3000).Select(n => CombatWorld.PlannedType(n, 600f, BiomeId.Beach, out _)).ToList();
        Assert.DoesNotContain(EnemyArchetype.Crab, volcano);
        Assert.DoesNotContain(EnemyArchetype.Jelly, volcano);
        Assert.DoesNotContain(EnemyArchetype.Octopus, volcano);
        Assert.Contains(EnemyArchetype.Kamikaze, volcano);
        Assert.Contains(EnemyArchetype.Spitter, volcano);
        Assert.True(volcano.Count(t => t == EnemyArchetype.Bucket) > beach.Count(t => t == EnemyArchetype.Bucket));
        Assert.True(CombatWorld.CrowdFactor(BiomeId.Volcano) > 1f);
        Assert.Equal(BiomeId.Volcano, Biomes.Next(BiomeId.Harbour));
    }
}
