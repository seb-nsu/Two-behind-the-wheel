using System;
using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Run;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Zombiemeister (GDD 12.1): Budget, Katalog, Zeiger, Käufe, Fallen, Computer-Meister, Wertung über zwei Runden.</summary>
public class ZombieMasterTests
{
    private const float Dt = 1f / 60f;

    private static VehicleSnapshot Car(Vector2 pos, Vector2 vel = default) =>
        new(pos, 0f, vel, 2.6f, false, false, false, 1f);

    private static PlayerInputPacket Mouse(Vector2 aim, bool fire = false, InputButtons extra = InputButtons.None) => new()
    {
        AimWorldXZ = aim,
        Primary = fire ? 1f : 0f,
        Buttons = InputButtons.KeyboardMouse | extra,
    };

    [Fact]
    public void Budget_StartsLow_GrowsFaster_AndIsCapped()
    {
        var m = new ZombieMaster();
        Assert.Equal(ZombieMaster.StartBudget, m.Budget);
        Assert.True(ZombieMaster.IncomeAt(600f) > ZombieMaster.IncomeAt(0f) * 2f);
        for (int i = 0; i < 60 * 10; i++) m.Advance(Dt);
        Assert.InRange(m.Budget, ZombieMaster.StartBudget + 14f, ZombieMaster.StartBudget + 16f);
        for (int i = 0; i < 60 * 600; i++) m.Advance(Dt);
        Assert.Equal(ZombieMaster.MaxBudget, m.Budget);
        Assert.True(m.Wasted > 0f);
    }

    [Fact]
    public void Catalog_HasEveryOrderOnce_AndBossIsLockedEarly()
    {
        var orders = ZombieMaster.Catalog.Select(o => o.Order).ToArray();
        Assert.Equal(Enum.GetValues<MasterOrder>().Length, orders.Distinct().Count());
        var m = new ZombieMaster();
        int boss = Array.FindIndex(ZombieMaster.Catalog, o => o.Order == MasterOrder.Boss);
        Assert.False(m.CanBuy(boss, out var why));
        Assert.Equal("ZM_LOCKED", why);
        Assert.All(ZombieMaster.Catalog, o => Assert.StartsWith("ZM_ORDER_", o.NameKey));
    }

    [Fact]
    public void Buying_ClampsToRing_PaysAndCoolsDown()
    {
        var m = new ZombieMaster();
        var car = new Vector2(10f, 10f);
        Assert.True(m.TryBuy(car + new Vector2(1f, 0f), car)); // zu nah: auf Mindestabstand geschoben
        var p = Assert.Single(m.Pending);
        Assert.Equal(MasterOrder.Squad, p.Order);
        Assert.InRange(Vector2.Distance(p.Pos, car), ZombieMaster.MinDistance - 0.01f, ZombieMaster.MinDistance + 0.01f);
        Assert.Equal(ZombieMaster.StartBudget - ZombieMaster.Catalog[0].Cost, m.Budget);
        Assert.False(m.CanBuy(0, out var why));
        Assert.Equal("ZM_COOLDOWN", why);
        m.Advance(ZombieMaster.BuyCooldown + 0.01f);
        Assert.True(m.TryBuy(car + new Vector2(500f, 0f), car));
        Assert.InRange(Vector2.Distance(m.Pending[1].Pos, car), ZombieMaster.MaxDistance - 0.01f, ZombieMaster.MaxDistance + 0.01f);
    }

    [Fact]
    public void TooExpensive_IsRefused()
    {
        var m = new ZombieMaster();
        m.Select(MasterOrder.Inspector);
        for (int i = 0; i < 60 * 241; i++) m.Advance(Dt);
        while (m.Budget >= m.Current.Cost) { Assert.True(m.TryBuy(Vector2.One * 30f, Vector2.Zero)); m.Advance(ZombieMaster.BuyCooldown); }
        Assert.False(m.CanBuy(m.Selected, out var why));
        Assert.Equal("ZM_TOO_EXPENSIVE", why);
    }

    [Fact]
    public void Control_MouseAims_ButtonsCycle_AndFireEdgeBuys()
    {
        var m = new ZombieMaster();
        var car = Vector2.Zero;
        Assert.False(m.Control(Mouse(new Vector2(20f, 0f)), car, 0f, Dt));
        Assert.Equal(new Vector2(20f, 0f), m.Cursor);
        m.Control(Mouse(new Vector2(20f, 0f), extra: InputButtons.Flavor), car, 0f, Dt);
        Assert.Equal(1, m.Selected);
        m.Control(Mouse(new Vector2(20f, 0f)), car, 0f, Dt);
        m.Control(Mouse(new Vector2(20f, 0f), extra: InputButtons.Swap), car, 0f, Dt);
        Assert.Equal(0, m.Selected);
        m.Control(Mouse(new Vector2(20f, 0f), extra: InputButtons.Special), car, 0f, Dt);
        Assert.Equal(IceFlavor.Pistachio, m.Cap);
        Assert.True(m.Control(Mouse(new Vector2(20f, 0f), fire: true), car, 0f, Dt));
        Assert.False(m.Control(Mouse(new Vector2(20f, 0f), fire: true), car, 0f, Dt)); // gehalten kauft nicht erneut
        Assert.Equal(IceFlavor.Pistachio, m.Pending[0].Cap);
    }

    [Fact]
    public void Control_PadStickMovesCursorRelativeToCar()
    {
        var m = new ZombieMaster();
        var stick = new PlayerInputPacket { StickLeft = new Vector2(1f, 0f) };
        for (int i = 0; i < 60; i++) m.Control(stick, Vector2.Zero, 0f, Dt);
        Assert.True(m.Cursor.X > 15f);
        Assert.InRange(m.Cursor.Length(), ZombieMaster.MinDistance, ZombieMaster.MaxDistance + 0.01f);
        // Der Wagen fährt weiter: der Zeiger fährt mit.
        m.Control(default, new Vector2(100f, 0f), 0f, Dt);
        Assert.True(m.Cursor.X > 100f);
    }

    [Fact]
    public void View_KeepsCursorOnTheSharedScreen()
    {
        var m = new ZombieMaster { View = (new Vector2(-23f, -18f), new Vector2(23f, 12.5f)) };
        foreach (var aim in new[] { new Vector2(60f, 60f), new Vector2(-60f, 1f), new Vector2(0f, -60f), new Vector2(0.5f, 60f), Vector2.Zero })
        {
            m.Control(Mouse(aim), Vector2.Zero, 0f, Dt);
            Assert.InRange(m.Cursor.X, -23.01f, 23.01f);
            Assert.InRange(m.Cursor.Y, -18.01f, 12.51f);
            Assert.True(m.Cursor.Length() >= ZombieMaster.MinDistance - 0.01f);
        }
    }

    [Fact]
    public void Damage_FillsTheBudget_OnlyOnce()
    {
        var m = new ZombieMaster();
        Assert.Equal(20f * ZombieMaster.RewardPerHp, m.RewardDamage(20f));
        Assert.Equal(0f, m.RewardDamage(20f));
        Assert.Equal(ZombieMaster.StartBudget + 20f * ZombieMaster.RewardPerHp, m.Budget);
        m.RewardDamage(10_000f);
        Assert.Equal(ZombieMaster.MaxBudget, m.Budget);
    }

    [Fact]
    public void Frenzy_SpeedsUpEnemies_ThenEnds_AndHasItsOwnCooldown()
    {
        var m = new ZombieMaster();
        m.Select(MasterOrder.Frenzy);
        for (int i = 0; i < 60 * 130; i++) m.Advance(Dt);
        Assert.True(m.TryBuy(new Vector2(20f, 0f), Vector2.Zero));
        m.Advance(1f);
        Assert.False(m.CanBuy(m.Selected, out var why));
        Assert.Equal("ZM_COOLDOWN", why);
        for (int i = 0; i < 60 * 25; i++) m.Advance(Dt);
        Assert.True(m.CanBuy(m.Selected));

        var w = new CombatWorld(7) { SpawningEnabled = false };
        w.ExecuteMasterOrder(m.Pending[0], Car(Vector2.Zero));
        w.Tick(Car(Vector2.Zero), new Vector2(0f, -10f), false, Dt);
        Assert.Equal(CombatWorld.FrenzySpeedFactor, w.Enemies.SpeedBoost);
        for (int i = 0; i < 60 * 7; i++) w.Tick(Car(Vector2.Zero), new Vector2(0f, -10f), false, Dt);
        Assert.Equal(1f, w.Enemies.SpeedBoost);
    }

    [Fact]
    public void BossNames_FollowTheBiome()
    {
        foreach (var b in ZweiAmSteuer.Core.World.Biomes.Playable)
        {
            Assert.Equal(CombatWorld.MidBossFor(b), CombatWorld.MasterBossFor(b, 0));
            Assert.Equal(CombatWorld.FinalBossFor(b), CombatWorld.MasterBossFor(b, 1));
        }
    }

    [Fact]
    public void Executing_SpawnsSquadsTrapsAndBoss()
    {
        var w = new CombatWorld(7) { SpawningEnabled = false };
        var v = Car(Vector2.Zero);
        Assert.Equal(6, w.ExecuteMasterOrder(new MasterPurchase(MasterOrder.Squad, new Vector2(20f, 0f), IceFlavor.Blueberry, Vector2.UnitY), v));
        Assert.All(w.Enemies.Items.ToArray(), e => Assert.Equal(IceFlavor.Blueberry, e.Cap));
        Assert.Equal(3, w.ExecuteMasterOrder(new MasterPurchase(MasterOrder.Gulls, new Vector2(0f, 20f), IceFlavor.Blueberry, Vector2.UnitY), v));
        Assert.Contains(w.Enemies.Items.ToArray(), e => e.Type == EnemyArchetype.Gull && e.Cap == IceFlavor.None);
        Assert.Equal(1, w.ExecuteMasterOrder(new MasterPurchase(MasterOrder.Boss, new Vector2(-20f, 0f), IceFlavor.None, Vector2.UnitY), v));
        Assert.True(w.BossAlive);
        Assert.Equal(0, w.ExecuteMasterOrder(new MasterPurchase(MasterOrder.Oil, new Vector2(0f, -15f), IceFlavor.None, Vector2.UnitX), v));
        Assert.Equal(CombatWorld.SlickGripFactor, w.TrapGripFactor(new Vector2(0f, -15f)));
        Assert.Equal(1f, w.TrapGripFactor(new Vector2(0f, -30f)));
        w.ExecuteMasterOrder(new MasterPurchase(MasterOrder.Hose, new Vector2(30f, 30f), IceFlavor.None, Vector2.UnitX), v);
        Assert.Equal(CombatWorld.HoseSpeedFactor, w.TrapSpeedFactor(new Vector2(30f + CombatWorld.HoseRadius * 3f, 30f)));
        Assert.Equal(1f, w.TrapSpeedFactor(new Vector2(30f, 40f)));
        Assert.Equal(10, w.MasterSpawned);
    }

    [Fact]
    public void AmbientSpawn_IsThrottled()
    {
        var normal = new CombatWorld(3);
        var zm = new CombatWorld(3) { AmbientSpawnFactor = ZombieMaster.AmbientSpawnFactor };
        Assert.True(zm.TargetEnemyCount < normal.TargetEnemyCount * 0.5f);
    }

    [Fact]
    public void Slick_BurnsLikeOil()
    {
        var w = new CombatWorld(1);
        w.Hazards.Spawn(Vector2.Zero, HazardKind.Slick, 3f, 10f);
        w.Hazards.Spawn(new Vector2(1f, 0f), HazardKind.Fire, 1f, 2f);
        var fires = new System.Collections.Generic.List<Vector2>();
        w.Hazards.Update(w.Enemies, Dt, fires);
        Assert.Single(fires);
    }

    [Fact]
    public void Bot_SpendsBudget_AndBuysABoss()
    {
        var m = new ZombieMaster();
        var bot = new MasterBot(5);
        var pos = Vector2.Zero;
        for (int i = 0; i < 60 * 60 * 9; i++)
        {
            m.Advance(Dt);
            pos += new Vector2(5f, 0f) * Dt;
            bot.Tick(m, pos, new Vector2(5f, 0f), Dt);
        }
        Assert.True(m.Purchases > 20, $"nur {m.Purchases} Käufe");
        Assert.Equal(1, m.BossesBought);
        Assert.Contains(m.Pending, p => p.Order == MasterOrder.Boss);
        // Der letzte Kauf liegt im erlaubten Ring um den Wagen.
        Assert.InRange(Vector2.Distance(m.Pending[^1].Pos, pos), ZombieMaster.MinDistance - 0.5f, ZombieMaster.MaxDistance + 0.5f);
    }

    [Fact]
    public void SecondBoss_OnlyAfterMinute12()
    {
        var m = new ZombieMaster();
        m.Select(MasterOrder.Boss);
        for (int i = 0; i < 60 * 60 * 7; i++) m.Advance(Dt);
        Assert.True(m.TryBuy(new Vector2(30f, 0f), Vector2.Zero));
        for (int i = 0; i < 60 * 60 * 2; i++) m.Advance(Dt);
        Assert.False(m.CanBuy(m.Selected, out var why));
        Assert.Equal("ZM_BOSS_LIMIT", why);
        for (int i = 0; i < 60 * 60 * 4; i++) m.Advance(Dt);
        Assert.True(m.TryBuy(new Vector2(30f, 0f), Vector2.Zero));
        m.Advance(1f);
        Assert.False(m.CanBuy(m.Selected));
    }

    [Fact]
    public void Match_LongerSurvivalWins_ThenScore()
    {
        Assert.Equal(2, MasterMatch.Winner(new MasterRound(1, 300f, false, 9000), new MasterRound(2, 420f, false, 100)));
        Assert.Equal(1, MasterMatch.Winner(new MasterRound(1, 900f, true, 10), new MasterRound(2, 890f, false, 99999)));
        Assert.Equal(2, MasterMatch.Winner(new MasterRound(1, 900f, true, 10), new MasterRound(2, 880f, true, 20)));
        Assert.Equal(0, MasterMatch.Winner(new MasterRound(1, 500f, false, 50), new MasterRound(2, 500.4f, false, 50)));
    }

    [Fact]
    public void View_RoundTrips_ForTheGuest()
    {
        var m = new ZombieMaster();
        for (int i = 0; i < 600; i++) m.Advance(Dt);
        m.Control(Mouse(new Vector2(20f, -25f)), Vector2.Zero, 0f, Dt);
        m.Cycle(2);
        m.NextCap();
        Assert.True(m.Control(Mouse(new Vector2(20f, -25f), fire: true), Vector2.Zero, 0f, Dt) || m.Purchases == 0);
        var w = new ByteWriter(64);
        m.WriteView(w);
        new MasterRound(2, 612.5f, false, 4321).Write(w);

        var copy = new ZombieMaster();
        var r = new ByteReader(w.Written);
        copy.ReadView(ref r);
        var round = MasterRound.Read(ref r);
        Assert.Equal(0, r.Remaining);
        Assert.Equal(m.Budget, copy.Budget, 3);
        Assert.Equal(m.Time, copy.Time, 3);
        Assert.Equal(m.Selected, copy.Selected);
        Assert.Equal(m.Cap, copy.Cap);
        Assert.Equal(m.Cursor.X, copy.Cursor.X, 1);
        Assert.Equal(m.Cursor.Y, copy.Cursor.Y, 1);
        Assert.Equal(m.Purchases, copy.Purchases);
        Assert.Equal(m.Spent, copy.Spent, 3);
        // Sperrzeit nach dem Kauf kommt mit: der Gast zeigt denselben Grund wie der Host.
        m.CanBuy(m.Selected, out string? hostWhy);
        copy.CanBuy(copy.Selected, out string? guestWhy);
        Assert.Equal(hostWhy, guestWhy);
        Assert.Equal(new MasterRound(2, 612.5f, false, 4321), round);
    }

    [Fact]
    public void Welcome_CarriesModeAndRound()
    {
        var w = new ByteWriter(32);
        Protocol.WriteWelcome(w, 99u, 3, 2, 0, NetGameMode.ZombieMaster, 2);
        var r = new ByteReader(w.Written);
        Assert.Equal(NetMessage.Welcome, (NetMessage)r.Byte());
        Assert.Equal(Protocol.Version, r.UShort());
        var (seed, biome, vehicle, _, mode, arg, _) = Protocol.ReadWelcome(ref r);
        Assert.Equal((99u, (byte)3, (byte)2, NetGameMode.ZombieMaster, (byte)2), (seed, biome, vehicle, mode, arg));
    }
}
