using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Typische Koop-Fehler über eine schlechte Leitung (60 ms je Richtung, ±50 ms, 10 % Verlust), siehe <see cref="KoopLeitung"/>.</summary>
public class KoopFehlerTests
{
    private static PlayerInputPacket Fire(Vector2 aim) => new() { Primary = 1f, AimWorldXZ = aim };

    // ---------- doppelt aufgehoben ----------

    [Fact]
    public void Drop_zaehlt_auf_beiden_Seiten_genau_einmal()
    {
        var k = new KoopLeitung();
        k.Host.Combat.Drops.Spawn(new Vector2(20f, 0f), DropKind.XpGreen);
        k.Host.Combat.Drops.Spawn(new Vector2(20f, 0.5f), DropKind.XpBlue);
        k.Schritt("Drops liegen", 20);
        Assert.Equal(2, k.Guest.Combat.Drops.Count);
        Assert.Equal(0, k.Guest.Combat.Resources.Xp);

        k.Car = k.Car with { Pos = new Vector2(20f, 0f) };
        k.Schritt("darüberfahren", 60);
        Assert.Equal(6, k.Host.Combat.Resources.Xp);
        Assert.Equal(6, k.Guest.Combat.Resources.Xp);
        Assert.Equal(0, k.Guest.Combat.Drops.Count);
    }

    [Fact]
    public void Karte_wirkt_beim_Gast_genau_einmal_auch_wenn_der_Snapshot_oft_kommt()
    {
        var k = new KoopLeitung();
        int card = k.Host.Pool.IndexOf("softeis_stufe");
        k.Host.Pool.Take(card, k.Host.Combat.Stats);
        k.Schritt("Karte genommen", 60);
        Assert.Equal(1, k.Guest.Pool.TakenCount(card));
        Assert.Equal(1.25f, k.Guest.Combat.Stats[StatId.SoftServeDamage], 3);
    }

    // ---------- doppelt getroffen ----------

    [Fact]
    public void Tastendruck_des_Gasts_kommt_trotz_Mehrfachversand_einmal_an()
    {
        // Jede Eingabe reist viermal. Der Tausch-Knopf eines Bildes darf trotzdem nur einmal ankommen.
        var k = new KoopLeitung(jitterMs: 50, lossPercent: 10);
        int presses = 0;
        void Count(PlayerInputPacket p) { if (p.Has(InputButtons.Swap)) presses++; }
        for (int i = 0; i < 10; i++)
        {
            k.Tick(new PlayerInputPacket { Buttons = InputButtons.Swap }, Count);
            for (int t = 0; t < 30; t++) k.Tick(default, Count);
        }
        Assert.Equal(10, presses);
    }

    [Fact]
    public void Toter_Gegner_zaehlt_einmal_auch_bei_mehreren_Treffern_im_selben_Bild()
    {
        var k = new KoopLeitung();
        k.Host.Combat.Enemies.Spawn(new Vector2(30f, 0f));
        k.Host.Combat.Enemies[0].Hp = 1f;
        k.Schritt("Gegner steht", 10, host: _ => { });
        for (int n = 0; n < 3; n++)
            k.Host.Combat.Projectiles.Fire(new Projectile { Pos = new Vector2(29.8f, 0f), Vel = new Vector2(28f, 0f), Kind = ProjectileKind.SoftServe, Damage = 10f, Life = 1f });
        k.Schritt("drei Schüsse zugleich", 30);
        k.Host.Combat.FlushDeaths(); // zweites Aufräumen wie nach einer Explosion im selben Bild
        k.Schritt("nachgeräumt", 10);
        Assert.Equal(1, k.Host.Combat.Resources.Kills);
        Assert.Equal(1, k.Guest.Combat.Resources.Kills);
        Assert.Equal(1, k.Guest.Combat.Report.TotalKills);
    }

    /// <summary>Fass, Wurf und Dachsprung laufen außerhalb von CombatWorld.Tick, also nach dem Aufräumen der Toten.</summary>
    [Fact]
    public void Explosion_nach_einem_Tod_trifft_den_nachgerueckten_Gegner()
    {
        var c = new CombatWorld { SpawningEnabled = false };
        c.Enemies.Spawn(new Vector2(60f, 0f));
        c.Enemies.Spawn(new Vector2(30f, 0f));
        c.Enemies[0].Hp = 0f; // stirbt in diesem Tick, Gegner 1 rückt auf Platz 0
        c.Tick(new VehicleSnapshot(Vector2.Zero, 0f, Vector2.Zero, 2f, false, false, false, 0f), Vector2.Zero, false, KoopLeitung.Dt);
        Assert.Equal(1, c.Enemies.Count);
        float before = c.Enemies[0].Hp;
        c.Explode(c.Enemies[0].Pos, 6f, 5f, 0f);
        Assert.True(c.Enemies[0].Hp < before, "Explosion genau auf dem Gegner macht keinen Schaden");
    }

    // ---------- wiederbelebter Gegner ----------

    [Fact]
    public void Besiegter_Gegner_steht_nach_einem_verspaeteten_Snapshot_nicht_wieder_auf()
    {
        var k = new KoopLeitung(oneWayMs: 20, jitterMs: 0, lossPercent: 0);
        k.Host.Combat.Enemies.Spawn(new Vector2(30f, 0f));
        k.Schritt("Gegner lebt", 10);
        while (k.HostTick % Protocol.SnapshotEveryTicks != 0) k.Tick();
        byte[] late = k.SendSnapshot(); // enthält den lebenden Gegner
        Assert.Equal(1, k.Guest.Combat.Enemies.Count);

        k.Host.Combat.Enemies[0].Hp = 0f;
        k.Schritt("Gegner besiegt", 5);
        Assert.Equal(0, k.Guest.Combat.Enemies.Count);
        uint applied = k.Applied;
        k.SendRaw(late);
        k.Schritt("Nachzügler kommt an", 5);
        Assert.Equal(0, k.Guest.Combat.Enemies.Count);
        Assert.True(k.Applied > applied);
    }

    [Fact]
    public void Kampf_ueber_schlechte_Leitung_bleibt_auf_beiden_Seiten_gleich()
    {
        var k = new KoopLeitung();
        for (int n = 0; n < 40; n++) k.Host.Combat.Enemies.Spawn(new Vector2(12f + n % 8 * 2f, n / 8 * 3f - 6f));
        k.Schritt("Horde kommt", 60);
        k.Schritt("Gast schießt", 240, Fire(new Vector2(14f, 0f)));
        k.Host.Combat.Explode(new Vector2(8f, 0f), 8f, 80f, 10f);
        k.Host.Combat.FlushDeaths();
        k.Schritt("Fass explodiert", 60);
        k.Host.Seats.Swap();
        k.Schritt("Sitztausch", 60);
        Assert.True(k.Host.Combat.Resources.Kills > 5, $"zu wenig los: {k.Host.Combat.Resources.Kills} Kills");
        Assert.True(k.Compared > 150, $"nur {k.Compared} Stände verglichen");
    }

    // ---------- eingefrorener Gast ----------

    [Fact]
    public void Gast_bleibt_auch_bei_starkem_Verlust_am_Host_dran()
    {
        var k = new KoopLeitung(oneWayMs: 100, jitterMs: 80, lossPercent: 40);
        k.Schritt("Verbindung steht", 60);
        int start = k.MaxLag;
        k.Schritt("10 Sekunden Verlust", 600);
        Assert.InRange(k.MaxLag, 1, Math.Max(start, 40));
    }

    [Fact]
    public void Gast_nimmt_nach_spaetem_Neustart_sofort_wieder_Snapshots()
    {
        var o = new SnapshotOrder();
        Assert.True(o.Accept(5000, 0, out bool restarted));
        Assert.False(restarted);
        Assert.False(o.Accept(4998, 0, out _)); // überholt
        Assert.False(o.Accept(5000, 0, out _)); // doppelt
        Assert.True(o.Accept(2, 0, out restarted));
        Assert.True(restarted);
        Assert.Equal(2u, o.Latest);
        Assert.True(o.Accept(4, 0, out restarted));
        Assert.False(restarted);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Nachzuegler_der_alten_Runde_friert_den_Gast_nach_fruehem_Neustart_nicht_ein(bool byGuest)
    {
        var k = new KoopLeitung(oneWayMs: 60, jitterMs: 0, lossPercent: 0);
        k.Schritt("alte Runde", 400);
        byte[] late = k.SendSnapshot();
        k.Restart(byGuest);
        k.SendRaw(late);
        k.Schritt("neue Runde", 60);
    }

    [Fact]
    public void Neuere_Runde_gilt_sofort_auch_ohne_Neustart_Nachricht_und_ueber_255_hinaus()
    {
        var o = new SnapshotOrder(255);
        Assert.False(o.Accept(400, 254, out _)); // Nachzügler der alten Runde
        Assert.True(o.Accept(300, 255, out _));
        Assert.True(o.Accept(2, 0, out bool restarted));
        Assert.True(restarted);
        Assert.False(o.Accept(302, 255, out _));
        Assert.True(o.Accept(4, 0, out restarted));
        Assert.False(restarted);
        Assert.Equal((byte)1, o.NextRound);
    }

    [Fact]
    public void Weggegriffener_Gegner_laesst_die_Explosion_den_nachgerueckten_treffen()
    {
        var f = new EnemyField();
        f.Spawn(new Vector2(60f, 0f));
        f.Spawn(new Vector2(30f, 0f));
        f.RebuildGrid();
        f.Take(0); // Greifhaken, Gegner 1 rückt auf Platz 0
        var hit = new List<int>();
        f.QueryRadius(new Vector2(30f, 0f), 2f, hit);
        Assert.Equal(new[] { 0 }, hit);
    }

    // ---------- Gegenproben: Der Vergleich muss diese Fehler finden ----------

    private static string FailureOf(Action a) => Assert.ThrowsAny<Xunit.Sdk.XunitException>(a).Message;

    [Fact]
    public void Vergleich_meldet_doppelt_aufgehobenen_Drop()
    {
        var k = new KoopLeitung();
        k.BreakGuest = () => k.Guest.Combat.Resources.AddXp(5);
        string text = FailureOf(() => k.Schritt("Gast sammelt selbst", 30));
        Assert.Contains("lauf/xp: Host 0 | Gast 5", text);
        Assert.Contains("Gast sammelt selbst", text);
    }

    [Fact]
    public void Vergleich_meldet_doppelten_Treffer()
    {
        var k = new KoopLeitung();
        k.Host.Combat.Enemies.Spawn(new Vector2(30f, 0f));
        k.BreakGuest = () => k.Guest.Combat.Enemies[0].Hp *= 0.5f;
        Assert.Contains("/leben: Host 1 | Gast 0.5", FailureOf(() => k.Schritt("Gast rechnet Schaden", 30)));
    }

    [Fact]
    public void Vergleich_meldet_wiederbelebten_Gegner()
    {
        var k = new KoopLeitung(jitterMs: 0, lossPercent: 0);
        k.BreakGuest = () => { if (k.Guest.Combat.Enemies.Count == 0) k.Guest.Combat.Enemies.Spawn(new Vector2(30f, 0f)); };
        Assert.Contains("Host fehlt", FailureOf(() => k.Schritt("Gast belebt wieder", 30)));
    }

    [Fact]
    public void Vergleich_meldet_eingefrorenen_Gast()
    {
        var k = new KoopLeitung();
        k.Schritt("läuft", 60);
        k.FreezeGuest = true;
        Assert.Contains("eingefroren", FailureOf(() => k.Schritt("Gast steht", 60)));
    }

    [Fact]
    public void Leerer_Vergleich_gilt_nicht_als_gleich()
    {
        Assert.NotEmpty(SyncState.Diff(new SyncState(), new SyncState()));
        var a = new SyncState();
        a.Add("x", 1);
        Assert.NotEmpty(SyncState.Diff(a, new SyncState()));
    }

    [Fact]
    public void Zustand_uebersteht_die_Zeile_in_der_Austauschdatei()
    {
        var k = new KoopLeitung();
        k.Host.Combat.Enemies.Spawn(new Vector2(-3.21f, 4.5f), elite: true);
        var s = SyncState.Of(k.Host, default);
        var back = SyncState.FromLine(s.ToLine());
        Assert.Equal(s.Count, back.Count);
        Assert.Empty(SyncState.Diff(s, back));
        Assert.Throws<FormatException>(() => SyncState.FromLine("kaputt;"));
    }

    [Fact]
    public void Duell_Zustand_ist_nach_dem_Snapshot_gleich()
    {
        var host = new Duel.DuelSimulation(Duel.DuelFormat.OneVsOne, Vehicle.VehicleKind.FireEngine, Vehicle.VehicleKind.LawnTractor);
        var guest = new Duel.DuelSimulation(Duel.DuelFormat.OneVsOne, Vehicle.VehicleKind.FireEngine, Vehicle.VehicleKind.LawnTractor);
        Assert.NotEmpty(SyncState.Diff(SyncState.Of(host), new SyncState()));
        var w = new ByteWriter();
        host.WriteState(w);
        var r = new ByteReader(w.Written);
        guest.ReadState(ref r);
        Assert.Empty(SyncState.Diff(SyncState.Of(host), SyncState.Of(guest)));
        guest.Cars[1].Model.Heading += 1f;
        Assert.StartsWith("wagen1/richtung: Host", Assert.Single(SyncState.Diff(SyncState.Of(host), SyncState.Of(guest))));
    }
}
