using System;
using System.Linq;
using Xunit;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Tests;

public class CardTests
{
    private static readonly DraftInput Confirm = new(false, false, true, false);
    private static readonly DraftInput Right = new(false, true, false, false);
    private static readonly DraftInput Veto = new(false, false, false, true);

    internal static CardPool TestPool() => new(new[]
    {
        new CardDefinition { Id = "softeis_stufe", Kind = CardKind.Standard, MaxStacks = 5, Effects = new[] { CardEffect.Parse("SoftServeDamage:pct:0.25") } },
        new CardDefinition { Id = "magnet", Kind = CardKind.Standard, MaxStacks = 3, Effects = new[] { CardEffect.Parse("PickupRadius:pct:0.4") } },
        new CardDefinition { Id = "panzerung", Kind = CardKind.Standard, MaxStacks = 3, Effects = new[] { CardEffect.Parse("MaxHp:flat:25") } },
        new CardDefinition { Id = "schwerer_unterboden", Kind = CardKind.Compromise, Effects = new[] { CardEffect.Parse("RamDamage:mul:1"), CardEffect.Parse("FuelConsumption:pct:0.3") } },
        new CardDefinition { Id = "zweiter_tank", Kind = CardKind.Compromise, Effects = new[] { CardEffect.Parse("FuelConsumption:mul:-0.5"), CardEffect.Parse("SprinkleMounted:flat:-1") } },
        new CardDefinition { Id = "handgranate", Kind = CardKind.Special, Special = SpecialEffect.HolyGrenade },
    });

    [Fact]
    public void Effekt_Kurzform_wird_gelesen()
    {
        var e = CardEffect.Parse("MoveSpeed:pct:0.35");
        Assert.Equal(StatId.MoveSpeed, e.Stat);
        Assert.Equal(StatModifierKind.PercentAdditive, e.Kind);
        Assert.Equal(0.35f, e.Value, 4);
        Assert.Equal(e, CardEffect.Parse(e.ToString()));
        Assert.Throws<FormatException>(() => CardEffect.Parse("Unsinn:pct:1"));
        Assert.Throws<FormatException>(() => CardEffect.Parse("MoveSpeed:prozent:1"));
    }

    [Fact]
    public void Einigkeit_rastet_sofort_ein_Teamgeist()
    {
        var d = new CardDraft();
        d.Begin(new[] { 4, 7, 9 }, solo: false);
        d.Input(0, Right);
        Assert.Null(d.Input(0, Confirm));
        d.Input(1, Right);
        var r = d.Input(1, Confirm);
        Assert.NotNull(r);
        Assert.Equal(7, r!.Value.CardIndex);
        Assert.Equal(DraftResolution.TeamSpirit, r.Value.Resolution);
        Assert.False(d.Active);
        Assert.Equal(0, d.Captain); // Token unverändert
    }

    [Fact]
    public void Uneinigkeit_Kapitaen_entscheidet_und_Token_wechselt()
    {
        var d = new CardDraft();
        d.Begin(new[] { 4, 7, 9 }, solo: false);
        d.Input(0, Confirm);           // Kapitän (Spieler 0) will Karte 4
        d.Input(1, Right);
        d.Input(1, Confirm);           // Partner will Karte 7
        Assert.Null(d.Update(5.9f));   // noch Zeit
        var r = d.Update(0.2f);
        Assert.Equal(4, r!.Value.CardIndex);
        Assert.Equal(DraftResolution.Captain, r.Value.Resolution);
        Assert.Equal(1, d.Captain);

        // Nächste Wahl: jetzt setzt sich Spieler 1 durch.
        d.Begin(new[] { 1, 2, 3 }, solo: false);
        d.Input(0, Confirm);
        d.Input(1, Right); d.Input(1, Right); d.Input(1, Confirm);
        r = d.Update(6f);
        Assert.Equal(3, r!.Value.CardIndex);
        Assert.Equal(0, d.Captain);
    }

    [Fact]
    public void Ohne_Uhr_wartet_auf_beide_und_steht_still()
    {
        var d = new CardDraft { Limit = 0f };
        d.Begin(new[] { 4, 7, 9 }, solo: false);
        Assert.True(d.Untimed);
        Assert.Equal(0f, d.CurrentTimeScale);
        d.Input(0, Confirm);
        Assert.Null(d.Update(60f));    // wartet auf den Partner, egal wie lange
        d.Input(1, Right);
        d.Input(1, Confirm);           // uneinig
        var r = d.Update(0.01f);
        Assert.Equal(4, r!.Value.CardIndex);
        Assert.Equal(DraftResolution.Captain, r.Value.Resolution);
        Assert.Equal(1, d.Captain);
    }

    [Fact]
    public void Erste_Wahl_ohne_Uhr_danach_mit_eingestellter_Zeit()
    {
        var d = new CardDraft { Limit = CardDraft.LongDuration, FirstWithoutTimer = true };
        d.Begin(new[] { 4, 7, 9 }, solo: true);
        Assert.True(d.Untimed);
        Assert.NotNull(d.Input(0, Confirm));
        d.Begin(new[] { 4, 7, 9 }, solo: true);
        Assert.False(d.Untimed);
        Assert.Equal(CardDraft.TimeScale, d.CurrentTimeScale);
        Assert.Null(d.Update(CardDraft.Duration + 1f)); // 12 s statt 6 s
        Assert.NotNull(d.Update(6f));
    }

    [Fact]
    public void Profil_merkt_sich_Bedenkzeit()
    {
        var p = new MetaProfile();
        Assert.Equal(CardDraft.Duration, p.CardTimeSeconds);
        p.CycleCardTime();
        Assert.Equal(CardDraft.LongDuration, p.CardTimeSeconds);
        p.CycleCardTime();
        Assert.Equal(0f, p.CardTimeSeconds);
        var copy = MetaProfile.FromValues(p.ToValues());
        Assert.Equal(2, copy.CardTime);
        p.CycleCardTime();
        Assert.Equal(0, p.CardTime);
    }

    [Fact]
    public void Profil_merkt_sich_Rollentausch_am_Stopp()
    {
        var p = new MetaProfile();
        Assert.False(p.StopSwapOff);
        p.ToggleStopSwap();
        Assert.True(MetaProfile.FromValues(p.ToValues()).StopSwapOff);
        p.ToggleStopSwap();
        Assert.False(p.StopSwapOff);
    }

    [Fact]
    public void Karte_nennt_ihre_offene_Evolution()
    {
        var pool = new CardPool(new[]
        {
            new CardDefinition { Id = "waffelrad", Kind = CardKind.Standard, MaxStacks = 5 },
            new CardDefinition { Id = "turbo", Kind = CardKind.Standard },
            new CardDefinition { Id = "magnet", Kind = CardKind.Standard },
            new CardDefinition { Id = "flammenwaffel", Kind = CardKind.Evolution, Requires = new[] { "waffelrad:5", "turbo" } },
        });
        int evo = pool.IndexOf("flammenwaffel");
        Assert.Equal(evo, pool.EvolutionFor(pool.IndexOf("waffelrad")));
        Assert.Equal(evo, pool.EvolutionFor(pool.IndexOf("turbo")));
        Assert.Equal(-1, pool.EvolutionFor(pool.IndexOf("magnet")));
        Assert.Equal(-1, pool.EvolutionFor(evo));
    }

    [Fact]
    public void Eine_Stimme_oder_keine()
    {
        var d = new CardDraft();
        d.Begin(new[] { 4, 7, 9 }, solo: false);
        d.Input(1, Right); d.Input(1, Confirm);
        var r = d.Update(6f);
        Assert.Equal(7, r!.Value.CardIndex);
        Assert.Equal(DraftResolution.SingleVote, r.Value.Resolution);
        Assert.Equal(0, d.Captain); // Token nicht benutzt

        d.Begin(new[] { 4, 7, 9 }, solo: false);
        d.Input(0, Right); d.Input(0, Right);
        r = d.Update(6f);
        Assert.Equal(9, r!.Value.CardIndex); // Cursor des Kapitäns
        Assert.Equal(DraftResolution.Timeout, r.Value.Resolution);
    }

    [Fact]
    public void Veto_streicht_Karte_einmal_pro_Run()
    {
        var d = new CardDraft();
        d.Begin(new[] { 4, 7, 9 }, solo: false);
        d.Input(0, Confirm);              // Kapitän will die Kompromiss-Karte 4 durchdrücken
        Assert.Null(d.Input(1, Veto));    // Partner streicht sie (Cursor steht auf Platz 0)
        Assert.Equal(-1, d.Offer[0]);
        Assert.Equal(CardDraft.NoVote, d.VoteOf(0)); // Stimme auf gestrichener Karte fällt weg
        Assert.False(d.VetoAvailable(1));
        Assert.NotEqual(0, d.CursorOf(0));
        Assert.NotEqual(0, d.CursorOf(1));

        d.Input(1, Veto); // zweites Veto wirkt nicht
        Assert.Equal(2, d.RemainingCards);
        var r = d.Update(6f);
        Assert.NotEqual(4, r!.Value.CardIndex);

        d.Begin(new[] { 1, 2, 3 }, solo: false);
        Assert.False(d.VetoAvailable(1)); // gilt für den ganzen Run
        Assert.True(d.VetoAvailable(0));
        d.ResetRun();
        Assert.True(d.VetoAvailable(1));
    }

    [Fact]
    public void Letzte_Karte_kann_nicht_gestrichen_werden()
    {
        var d = new CardDraft();
        d.Begin(new[] { 5 }, solo: false);
        d.Input(0, Veto);
        Assert.Equal(5, d.Offer[0]);
        Assert.True(d.VetoAvailable(0));
    }

    [Fact]
    public void Solo_eine_Stimme_reicht()
    {
        var d = new CardDraft();
        d.Begin(new[] { 4, 7, 9 }, solo: true);
        var r = d.Input(0, Confirm);
        Assert.Equal(DraftResolution.Solo, r!.Value.Resolution);
        Assert.Equal(4, r.Value.CardIndex);
    }

    [Fact]
    public void Eingabe_Kanten_aus_Paketen()
    {
        var a = new Input.PlayerInputPacket();
        var b = new Input.PlayerInputPacket { StickLeft = new System.Numerics.Vector2(1f, 0f), Buttons = Input.InputButtons.Drift };
        var i = DraftInput.FromPackets(a, b);
        Assert.True(i.Right && i.Confirm && !i.Left && !i.Veto);
        var held = DraftInput.FromPackets(b, b);
        Assert.False(held.Right || held.Confirm);
    }

    [Fact]
    public void Kartenwahl_uebersteht_Netz()
    {
        var d = new CardDraft();
        d.Begin(new[] { 4, 7, 9 }, solo: false);
        d.Input(1, Right); d.Input(1, Confirm); d.Input(0, Veto); d.Update(1.5f);
        var w = new Net.ByteWriter();
        d.Write(w);
        var copy = new CardDraft();
        var r = new Net.ByteReader(w.Written);
        copy.Read(ref r);
        Assert.True(copy.Active);
        Assert.Equal(d.Offer.ToArray(), copy.Offer.ToArray());
        Assert.Equal(d.VoteOf(1), copy.VoteOf(1));
        Assert.Equal(d.CursorOf(0), copy.CursorOf(0));
        Assert.Equal(d.VetoAvailable(0), copy.VetoAvailable(0));
        Assert.Equal(d.TimeLeft, copy.TimeLeft, 2);
    }

    [Fact]
    public void Angebot_drei_verschiedene_und_Stufen_begrenzt()
    {
        var pool = TestPool();
        var rng = new DeterministicRandom(42);
        for (int k = 0; k < 200; k++)
        {
            var offer = pool.DrawOffer(rng);
            Assert.Equal(3, offer.Length);
            Assert.Equal(3, offer.Distinct().Count());
        }
        int armor = pool.IndexOf("panzerung");
        var stats = new RunStats();
        for (int k = 0; k < 3; k++) pool.Take(armor, stats);
        Assert.False(pool.IsAvailable(armor));
        Assert.Equal(175f, stats[StatId.MaxHp], 2);
        for (int k = 0; k < 100; k++) Assert.DoesNotContain(armor, pool.DrawOffer(rng));
    }

    [Fact]
    public void Sonderkarten_kommen_etwa_jedes_zehnte_Mal()
    {
        var pool = TestPool();
        int special = pool.IndexOf("handgranate");
        var rng = new DeterministicRandom(7);
        int hits = Enumerable.Range(0, 2000).Count(_ => pool.DrawOffer(rng).Contains(special));
        Assert.InRange(hits, 140, 260);
    }

    [Fact]
    public void Kompromiss_Karte_wirkt_auf_den_Kampf()
    {
        var pool = TestPool();
        var world = new CombatWorld();
        pool.Take(pool.IndexOf("zweiter_tank"), world.Stats);
        Assert.False(world.SprinkleMounted);
        Assert.Equal(0.5f, world.Stats[StatId.FuelConsumption], 3);

        // Halber Verbrauch: nach 60 s Vollgas ist weniger als halb so viel weg wie ohne Karte.
        var v = new VehicleSnapshot(System.Numerics.Vector2.Zero, 0f, System.Numerics.Vector2.Zero, 2f, false, false, false, 1f);
        world.SpawningEnabled = false;
        for (int t = 0; t < 3600; t++) world.Tick(v, System.Numerics.Vector2.Zero, false, 1f / 60f);
        Assert.InRange(1f - world.Resources.Fuel, 0.15f, 0.25f);
        Assert.Equal(0, world.Projectiles.Count); // keine Streusel-Salven
    }

    [Fact]
    public void Handgranate_braucht_beide_Hupen()
    {
        var world = new CombatWorld();
        world.SpawningEnabled = false;
        for (int i = 0; i < 20; i++) world.Enemies.Spawn(new System.Numerics.Vector2(i, 5f));
        var slot = new SpecialSlot();
        slot.Load(5, SpecialEffect.HolyGrenade);
        Assert.False(slot.Press(0, false, world.Stats, world, System.Numerics.Vector2.Zero));
        slot.Tick(0.5f, world.Stats, world); // zu spät für den Partner
        Assert.False(slot.Press(1, false, world.Stats, world, System.Numerics.Vector2.Zero));
        slot.Tick(0.1f, world.Stats, world);
        Assert.True(slot.Press(0, false, world.Stats, world, System.Numerics.Vector2.Zero));
        Assert.Equal(0, world.Enemies.Count);
        Assert.Equal(20, world.Resources.Kills);
        Assert.True(world.InvulnerableTime > 2.9f);
        Assert.Equal(-1, slot.CardIndex);
    }

    [Fact]
    public void Zuckerschock_danach_Fresskoma()
    {
        var world = new CombatWorld();
        var slot = new SpecialSlot();
        slot.Load(1, SpecialEffect.SugarRush);
        Assert.True(slot.Press(0, true, world.Stats, world, System.Numerics.Vector2.Zero));
        Assert.Equal(2f, world.Stats[StatId.MoveSpeed], 3);
        Assert.Equal(0f, world.Stats[StatId.FuelConsumption], 3);
        for (int k = 0; k < 10 * 60 + 1; k++) slot.Tick(1f / 60f, world.Stats, world);
        Assert.True(slot.FoodComa);
        Assert.Equal(0.4f, world.Stats[StatId.MoveSpeed], 3);
        Assert.Equal(1f, world.Stats[StatId.FuelConsumption], 3);
        for (int k = 0; k < 3 * 60 + 1; k++) slot.Tick(1f / 60f, world.Stats, world);
        Assert.Equal(SpecialEffect.None, slot.Running);
        Assert.Equal(1f, world.Stats[StatId.MoveSpeed], 3);
    }
}
