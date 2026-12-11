using System.Linq;
using Xunit;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Run;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Aufgabe 3.11: Zusatzaufträge der Chefin und Blame-Tracker.</summary>
public class ChefRadioTests
{
    private const float Dt = 1f / 60f;

    private static ChefRadio StartOrder(out float time, out DeterministicRandom rng, bool solo = false)
    {
        var c = new ChefRadio();
        rng = new DeterministicRandom(3);
        time = ChefRadio.OrderTimes[0];
        c.Tick(Dt, time, new ChefSignals { DriverPeer = 1 }, rng, solo);
        return c;
    }

    [Fact]
    public void Auftrag_kommt_zur_Zeit_und_wird_angesagt()
    {
        var c = new ChefRadio();
        var rng = new DeterministicRandom(3);
        c.Tick(Dt, 10f, new ChefSignals { DriverPeer = 1 }, rng, false);
        Assert.Equal(ChefOrder.None, c.Order);
        c.Tick(Dt, ChefRadio.OrderTimes[0], new ChefSignals { DriverPeer = 1 }, rng, false);
        Assert.NotEqual(ChefOrder.None, c.Order);
        Assert.Equal(ChefLine.OrderGiven, c.Line);
        Assert.Equal(c.Order, c.LineOrder);
    }

    [Fact]
    public void Jeder_Auftrag_ist_erfuellbar_und_belohnt()
    {
        for (uint seed = 0; seed < 30; seed++)
        {
            var c = new ChefRadio();
            var rng = new DeterministicRandom(seed);
            int rewards = 0;
            c.OrderCompleted += _ => rewards++;
            var s = new ChefSignals { DriverPeer = 1 };
            c.Tick(Dt, ChefRadio.OrderTimes[0], s, rng, false);
            var order = c.Order;
            for (int i = 0; i < 60 * 40 && c.Order != ChefOrder.None; i++)
            {
                switch (order)
                {
                    case ChefOrder.RunOverGnomes: if (i % 10 == 0) s.RamKills++; break;
                    case ChefOrder.SwapNow: if (i == 30) s.Swaps++; break;
                    case ChefOrder.HookThrows: if (i % 60 == 0) s.HookThrows++; break;
                    case ChefOrder.DriftTime: s.Drifting = true; break;
                }
                c.Tick(Dt, ChefRadio.OrderTimes[0] + i * Dt, s, rng, false);
            }
            Assert.Equal(1, rewards);
            Assert.Equal(ChefLine.OrderDone, c.Line);
        }
    }

    [Fact]
    public void Bremsen_vermasselt_Keine_Bremse()
    {
        for (uint seed = 0; seed < 50; seed++)
        {
            var c = new ChefRadio();
            var rng = new DeterministicRandom(seed);
            c.Tick(Dt, ChefRadio.OrderTimes[0], new ChefSignals { DriverPeer = 1 }, rng, false);
            if (c.Order != ChefOrder.NoBrake) continue;
            c.Tick(Dt, 101f, new ChefSignals { DriverPeer = 1, Braking = true }, rng, false);
            Assert.Equal(ChefOrder.None, c.Order);
            Assert.Equal(1, c.OrdersFailed);
            return;
        }
        Assert.Fail("Kein Keine-Bremse-Auftrag gezogen");
    }

    [Fact]
    public void Solo_kein_Platztausch()
    {
        for (uint seed = 0; seed < 100; seed++)
        {
            var c = StartOrder(out _, out _, solo: true);
            var c2 = new ChefRadio();
            c2.Tick(Dt, ChefRadio.OrderTimes[0], new ChefSignals { DriverPeer = 1 }, new DeterministicRandom(seed), true);
            Assert.NotEqual(ChefOrder.SwapNow, c2.Order);
        }
    }

    [Fact]
    public void Blame_Tracker_rechnet_dem_Fahrer_zu()
    {
        var c = new ChefRadio();
        var rng = new DeterministicRandom(1);
        c.Tick(Dt, 1f, new ChefSignals { DriverPeer = 1 }, rng, false);
        c.Tick(Dt, 1f, new ChefSignals { DriverPeer = 1, DamageTaken = 30f }, rng, false);
        Assert.Equal(ChefLine.HeavyDamage, c.Line);
        Assert.Equal(1, c.LinePeer);
        c.Tick(Dt, 1f, new ChefSignals { DriverPeer = 2, DamageTaken = 35f, Reserve = true }, rng, false);
        Assert.Equal(30f, c.DamageWhileDriving[1]);
        Assert.Equal(5f, c.DamageWhileDriving[2]);
        Assert.Equal(1, c.ReserveWhileDriving[2]);
        Assert.Equal(1, c.WorstDriver);
    }

    [Fact]
    public void Funk_uebersteht_das_Netz()
    {
        var a = StartOrder(out _, out _);
        a.OnVeto(2);
        var w = new ByteWriter();
        a.Write(w);
        var b = new ChefRadio();
        var r = new ByteReader(w.Written);
        b.Read(ref r);
        Assert.Equal(a.Order, b.Order);
        Assert.Equal(a.LineSeq, b.LineSeq);
        Assert.Equal(a.Line, b.Line);
        Assert.Equal(0, r.Remaining);
    }

    private static ChefRadio Quiet(out DeterministicRandom rng, ChefSignals s)
    {
        var c = new ChefRadio();
        rng = new DeterministicRandom(5);
        c.Tick(Dt, 30f, s, rng, false);
        return c;
    }

    [Fact]
    public void Kette_Meilenstein_und_Riss_werden_kommentiert()
    {
        var s = new ChefSignals { DriverPeer = 1, Chain = 9 };
        var c = Quiet(out var rng, s);
        s.Chain = 10;
        c.Tick(Dt, 31f, s, rng, false);
        Assert.Equal(ChefLine.ChainMilestone, c.Line);
        Assert.Equal(10, c.LineValue);
        // Riss nach der Abklingzeit: Länge der verlorenen Kette steht im Spruch.
        s.Chain = 14;
        for (int i = 0; i < (int)(ChefRadio.LineCooldown / Dt) + 2; i++) c.Tick(Dt, 32f, s, rng, false);
        s.Chain = 0;
        c.Tick(Dt, 45f, s, rng, false);
        Assert.Equal(ChefLine.ChainBroken, c.Line);
        Assert.Equal(14, c.LineValue);
        Assert.Equal(ChefMood.Angry, ChefRadio.Mood(c.Line));
    }

    [Fact]
    public void Bimmel_Kunde_und_verschwendete_Bimmel()
    {
        var s = new ChefSignals { DriverPeer = 1 };
        var c = Quiet(out var rng, s);
        s.ChimeServes = 1;
        c.Tick(Dt, 31f, s, rng, false);
        Assert.Equal(ChefLine.ChimeCustomer, c.Line);
        Assert.Equal(ChefMood.Pleased, ChefRadio.Mood(c.Line));
        byte seq = c.LineSeq;
        s.ChimesWasted = 1;
        c.Tick(Dt, 31.1f, s, rng, false);
        Assert.Equal(seq, c.LineSeq); // Abklingzeit: nicht jeder Anlass wird kommentiert
    }

    [Fact]
    public void Dauerhupen_nervt_die_Chefin()
    {
        var s = new ChefSignals { DriverPeer = 2 };
        var c = Quiet(out var rng, s);
        for (int h = 1; h <= ChefRadio.HonksToNag; h++)
        {
            s.Honks = h;
            c.Tick(Dt, 31f, s, rng, false);
        }
        Assert.Equal(ChefLine.Honking, c.Line);
    }

    [Fact]
    public void Funkstille_bringt_Smalltalk_ohne_Wiederholung()
    {
        var s = new ChefSignals { DriverPeer = 1 };
        var c = Quiet(out var rng, s);
        var seen = new System.Collections.Generic.HashSet<int>();
        float t = ChefRadio.SmalltalkFrom;
        byte last = c.LineSeq;
        while (seen.Count < ChefRadio.SmalltalkCount && t < 5000f)
        {
            c.Tick(1f, t, s, rng, false);
            t += 1f;
            if (c.LineSeq == last) continue;
            last = c.LineSeq;
            if (c.Line != ChefLine.Smalltalk) continue; // Zusatzaufträge kommen dazwischen
            Assert.True(seen.Add(c.LineValue), $"Smalltalk {c.LineValue} doppelt");
        }
        Assert.Equal(ChefRadio.SmalltalkCount, seen.Count);
        // Zwei Zusatzaufträge schieben die Funkstille je einmal hinaus.
        Assert.True(t < ChefRadio.SmalltalkFrom + (ChefRadio.SmalltalkCount + 3) * ChefRadio.SmalltalkAfter, $"erst nach {t} s");
    }

    [Fact]
    public void Schlusskunde_wird_immer_kommentiert()
    {
        var c = Quiet(out _, new ChefSignals { DriverPeer = 1 });
        c.OnVeto(1);
        c.OnFinal(true);
        Assert.Equal(ChefLine.FinalDelivered, c.Line);
        c.OnFinal(false);
        Assert.Equal(ChefLine.FinalMissed, c.Line);
    }

    [Fact]
    public void Jeder_Funkspruch_hat_Texte_in_allen_Varianten()
    {
        var dir = new System.IO.DirectoryInfo(System.AppContext.BaseDirectory);
        while (dir != null && !System.IO.File.Exists(System.IO.Path.Combine(dir.FullName, "game", "locale", "texte.csv"))) dir = dir.Parent;
        Assert.NotNull(dir);
        var keys = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir!.FullName, "game", "locale", "texte.csv"))
            .Select(l => l.Split(',')[0]).ToHashSet();
        foreach (var line in System.Enum.GetValues<ChefLine>())
        {
            int n = ChefRadio.Variants(line);
            if (line == ChefLine.None) { Assert.Equal(0, n); continue; }
            for (int seq = 0; seq < n; seq++)
            {
                if (line == ChefLine.OrderGiven)
                {
                    foreach (var o in System.Enum.GetValues<ChefOrder>().Where(o => o != ChefOrder.None))
                        Assert.Contains(ChefRadio.TextKey(line, seq, 0, o), keys);
                    continue;
                }
                string key = ChefRadio.TextKey(line, seq, seq, ChefOrder.None);
                Assert.True(keys.Contains(key), $"{line}: {key} fehlt in texte.csv");
            }
        }
    }

    [Fact]
    public void Jede_Sprachaufnahme_steht_im_Sprechskript()
    {
        var dir = new System.IO.DirectoryInfo(System.AppContext.BaseDirectory);
        while (dir != null && !System.IO.File.Exists(System.IO.Path.Combine(dir.FullName, "tools", "funk", "chefin_skript.csv"))) dir = dir.Parent;
        Assert.NotNull(dir);
        var ids = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir!.FullName, "tools", "funk", "chefin_skript.csv"))
            .Skip(1).Select(l => l.Split(',')[0]).ToHashSet();
        Assert.Contains(ChefRadio.GoalsVoiceId, ids);
        Assert.Contains(ChefRadio.FinalCallVoiceId, ids);
        foreach (var line in System.Enum.GetValues<ChefLine>().Where(l => l != ChefLine.None))
        {
            var orders = line == ChefLine.OrderGiven ? System.Enum.GetValues<ChefOrder>().Where(o => o != ChefOrder.None).ToArray() : new[] { ChefOrder.None };
            for (int seq = 0; seq < ChefRadio.Variants(line); seq++)
                foreach (var o in orders)
                    foreach (int peer in new[] { 0, 1, 2 })
                        foreach (int value in new[] { seq, 10, 20, 30, 47 })
                            foreach (var id in ChefRadio.VoiceIds(line, seq, value, o, peer))
                                Assert.True(ids.Contains(id), $"{line}: Aufnahme {id} fehlt im Sprechskript");
        }
    }

    [Theory]
    [InlineData("de")]
    [InlineData("en")]
    public void SprechskriptInSprache_JedeAufnahmeLiegtAlsDateiVor(string lang)
    {
        var dir = new System.IO.DirectoryInfo(System.AppContext.BaseDirectory);
        while (dir != null && !System.IO.File.Exists(System.IO.Path.Combine(dir.FullName, "tools", "funk", "chefin_skript.csv"))) dir = dir.Parent;
        Assert.NotNull(dir);
        var ids = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir!.FullName, "tools", "funk", "chefin_skript.csv"))
            .Skip(1).Select(l => l.Split(',')[0]);
        string voiceDir = System.IO.Path.Combine(dir.FullName, "game", "audio", "voice", lang);
        var missing = ids.Where(id => !System.IO.File.Exists(System.IO.Path.Combine(voiceDir, id + ".ogg"))).ToList();
        Assert.True(missing.Count == 0, $"{lang}: Aufnahmen fehlen: {string.Join(", ", missing)}");
    }

    [Fact]
    public void Sprachaufnahme_nennt_Spieler_und_Kette_wenn_moeglich()
    {
        Assert.Equal(new[] { "chef_damage_2_p2", "chef_damage_2_x" }, ChefRadio.VoiceIds(ChefLine.HeavyDamage, 1, 0, ChefOrder.None, 2));
        Assert.Equal(new[] { "chef_damage_2_x" }, ChefRadio.VoiceIds(ChefLine.HeavyDamage, 1, 0, ChefOrder.None, 0));
        Assert.Equal(new[] { "chef_chain_1_20", "chef_chain_1_x" }, ChefRadio.VoiceIds(ChefLine.ChainMilestone, 0, 20, ChefOrder.None, 0));
        Assert.Equal(new[] { "chef_chain_1_x" }, ChefRadio.VoiceIds(ChefLine.ChainMilestone, 0, 40, ChefOrder.None, 0));
        Assert.Equal(new[] { "chef_chain_broken_3_x" }, ChefRadio.VoiceIds(ChefLine.ChainBroken, 2, 14, ChefOrder.None, 1));
        Assert.Equal(new[] { "chef_smalltalk_4" }, ChefRadio.VoiceIds(ChefLine.Smalltalk, 0, 3, ChefOrder.None, 0));
        Assert.Empty(ChefRadio.VoiceIds(ChefLine.None, 0, 0, ChefOrder.None, 0));
    }

    [Fact]
    public void Neue_Felder_uebersteht_das_Netz()
    {
        var s = new ChefSignals { DriverPeer = 1, Chain = 9 };
        var a = Quiet(out var rng, s);
        s.Chain = 20;
        a.Tick(Dt, 31f, s, rng, false);
        var w = new ByteWriter();
        a.Write(w);
        var b = new ChefRadio();
        var r = new ByteReader(w.Written);
        b.Read(ref r);
        Assert.Equal(ChefLine.ChainMilestone, b.Line);
        Assert.Equal(20, b.LineValue);
        Assert.Equal(0, r.Remaining);
    }

    [Fact]
    public void Im_entscheidenden_Moment_schweigt_die_Chefin_und_haelt_Auftraege_zurueck()
    {
        var c = new ChefRadio();
        var rng = new DeterministicRandom(3);
        var busy = new ChefSignals { DriverPeer = 1, Busy = true };
        c.Tick(Dt, 10f, busy, rng, false);
        byte seq = c.LineSeq;
        busy.CustomersLost = 1;
        c.Tick(Dt, ChefRadio.OrderTimes[0], busy, rng, false);
        Assert.Equal(ChefOrder.None, c.Order);
        Assert.Equal(seq, c.LineSeq);

        // Vorbei: der Auftrag kommt nach.
        c.Tick(Dt, ChefRadio.OrderTimes[0] + 1f, new ChefSignals { DriverPeer = 1, CustomersLost = 1 }, rng, false);
        Assert.NotEqual(ChefOrder.None, c.Order);
        Assert.Equal(ChefLine.OrderGiven, c.Line);
    }
}
