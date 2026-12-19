using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Einstieg über drei Schichten, erste Bestellung im Hof und „Solo entspannt“ (Gutachten 11.12.2026, Punkte 7 und 8).</summary>
public class EinstiegSoloTests
{
    private const float Dt = 1f / 60f;
    private static readonly Vector2 InBarrier = (Courtyard.BarrierMin + Courtyard.BarrierMax) / 2f;

    // ---------- Einstieg über drei Schichten ----------

    [Theory]
    [InlineData(0, 1, true)]
    [InlineData(1, 2, true)]
    [InlineData(2, 3, true)]
    [InlineData(3, 3, false)]
    [InlineData(40, 3, false)]
    public void Stufe_folgt_den_Runden_im_Profil(int runsBefore, int stage, bool fresh)
    {
        var r = OnboardingRules.For(runsBefore, experienced: false);
        Assert.Equal(stage, r.Stage);
        Assert.Equal(fresh, r.Fresh);
    }

    [Fact]
    public void Erfahrene_spielen_immer_mit_allem_und_ohne_Ansage()
    {
        var r = OnboardingRules.For(0, experienced: true);
        Assert.True(r.IsFull);
        Assert.Equal("", r.NewSystemsKey);
        // Profil: geschaffte Schicht oder höhere Schicht gewählt.
        var p = new MetaProfile();
        Assert.Equal(1, OnboardingRules.For(p, ShiftLevel.Early).Stage);
        Assert.True(OnboardingRules.For(p, ShiftLevel.Late).IsFull);
        p.BookShift(ShiftLevel.Early, finalDelivered: true);
        Assert.True(OnboardingRules.For(p, ShiftLevel.Early).IsFull);
    }

    [Fact]
    public void Systeme_kommen_gestaffelt()
    {
        var one = new OnboardingRules(1, true);
        Assert.False(one.DailyGoals);
        Assert.False(one.ChefOrders);
        Assert.False(one.CompromiseCards);
        Assert.False(one.SpecialCards);
        Assert.Equal("ONBOARDING_1", one.NewSystemsKey);

        var two = new OnboardingRules(2, true);
        Assert.True(two.DailyGoals && two.ChefOrders);
        Assert.False(two.CompromiseCards || two.SpecialCards);
        Assert.Equal("ONBOARDING_2", two.NewSystemsKey);

        var three = new OnboardingRules(3, true);
        Assert.True(three.CompromiseCards && three.SpecialCards && three.IsFull);
        Assert.Equal("ONBOARDING_3", three.NewSystemsKey);
        Assert.Equal("", OnboardingRules.Full.NewSystemsKey);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(2, false)]
    [InlineData(3, true)]
    public void Stufe_geht_als_ein_Byte_uebers_Netz(int stage, bool fresh)
    {
        var r = new OnboardingRules(stage, fresh);
        Assert.Equal(r, OnboardingRules.FromByte(r.ToByte()));
        // 0 = unbekannt (alter Host, Duell): alles an, ohne Ansage.
        Assert.Equal(OnboardingRules.Full, OnboardingRules.FromByte(0));
    }

    [Fact]
    public void Welcome_traegt_die_Einstiegsstufe_des_Hosts()
    {
        var w = new ByteWriter(64);
        var stage = OnboardingRules.For(runsBefore: 0, experienced: false);
        Protocol.WriteWelcome(w, 5u, onboarding: stage.ToByte());
        var r = new ByteReader(w.Written);
        Assert.Equal(NetMessage.Welcome, (NetMessage)r.Byte());
        Assert.Equal(Protocol.Version, r.UShort());
        var welcome = Protocol.ReadWelcome(ref r);
        Assert.Equal(stage, OnboardingRules.FromByte(welcome.Onboarding));
        Assert.Equal(0, r.Remaining);
    }

    [Fact]
    public void Rundenablauf_bringt_die_Stufe_zum_Gast()
    {
        var host = new RunDirector { Onboarding = new OnboardingRules(2, true).ToByte() };
        var w = new ByteWriter(256);
        host.Write(w);
        var guest = new RunDirector();
        Assert.True(OnboardingRules.FromByte(guest.Onboarding).IsFull);
        var r = new ByteReader(w.Written);
        guest.Read(ref r);
        Assert.Equal(new OnboardingRules(2, true), OnboardingRules.FromByte(guest.Onboarding));
    }

    [Fact]
    public void Gesperrte_Karten_nach_Art()
    {
        var cards = new[]
        {
            new CardDefinition { Id = "std", Kind = CardKind.Standard },
            new CardDefinition { Id = "kompromiss", Kind = CardKind.Compromise },
            new CardDefinition { Id = "duo", Kind = CardKind.Duo },
            new CardDefinition { Id = "sonder", Kind = CardKind.Special, Special = SpecialEffect.HolyGrenade },
            new CardDefinition { Id = "evo", Kind = CardKind.Evolution },
        };
        Assert.Equal(new[] { "kompromiss", "sonder" }, new OnboardingRules(1).LockedCards(cards).ToArray());
        Assert.Equal(new[] { "kompromiss", "sonder" }, new OnboardingRules(2).LockedCards(cards).ToArray());
        Assert.Empty(new OnboardingRules(3).LockedCards(cards));

        // Im Pool: gesperrte Karten erscheinen nie im Angebot, auch keine Sonderkarte als Ersatz.
        var pool = new CardPool(cards);
        pool.Exclude(new OnboardingRules(1).LockedCards(pool.Cards));
        var rng = new DeterministicRandom(7);
        for (int i = 0; i < 200; i++)
            foreach (int c in pool.DrawOffer(rng))
                Assert.DoesNotContain(pool[c].Kind, new[] { CardKind.Compromise, CardKind.Special });
        Assert.Equal(-1, pool.RandomSpecial(rng));
    }

    [Fact]
    public void Ohne_Bimmel_ist_die_Hupe_nur_eine_Hupe()
    {
        var w = new CombatWorld { SpawningEnabled = false, ChimeEnabled = false };
        Assert.False(w.HasChime);
        Assert.False(w.ChimeReady);
        w.ChimeEnabled = true;
        Assert.True(w.HasChime);
    }

    [Fact]
    public void Chefin_ohne_Zeitauftraege()
    {
        var chef = new ChefRadio { OrdersEnabled = false };
        var rng = new DeterministicRandom(3);
        for (float t = 0f; t < 600f; t += 0.5f) chef.Tick(0.5f, t, default, rng, solo: true);
        Assert.Equal(ChefOrder.None, chef.Order);
        Assert.Equal(0, chef.OrdersDone + chef.OrdersFailed);
    }

    // ---------- Erste Bestellung im Hof ----------

    [Fact]
    public void Hof_mit_Bestellung_hat_vier_Aufgaben_und_hupt_erst_danach()
    {
        var h = new Courtyard();
        h.Begin(withOrder: true);
        Assert.Equal(4, h.Tasks);
        h.Update(InBarrier, true, Dt);
        h.OnBlast(Courtyard.SwitchPos);
        Assert.False(h.ReadyToHonk);
        h.Horn(0, solo: true);
        Assert.False(h.GateOpen); // Bestellung fehlt
        bool done = false;
        h.OrderDone += () => done = true;
        h.OnServed();
        Assert.True(done);
        Assert.Equal(3, h.Done);
        Assert.True(h.ReadyToHonk);
        h.Horn(0, solo: true);
        Assert.True(h.GateOpen);
        Assert.Equal(4, h.Done);
    }

    [Fact]
    public void Hof_ohne_Bestellung_bleibt_bei_drei_Aufgaben()
    {
        var h = new Courtyard();
        h.Begin(withOrder: false);
        Assert.Equal(3, h.Tasks);
        h.OnServed(); // zählt nicht
        Assert.False(h.Served);
        h.Update(InBarrier, true, Dt);
        h.OnBlast(Courtyard.SwitchPos);
        Assert.True(h.ReadyToHonk);
    }

    [Fact]
    public void Hof_Bestellung_geht_ueber_das_Netz()
    {
        var a = new RunDirector();
        a.Hof.Begin(withOrder: true);
        a.Hof.OnServed();
        var w = new ByteWriter(256);
        a.Write(w);
        var b = new RunDirector();
        var r = new ByteReader(w.ToArray());
        b.Read(ref r);
        Assert.True(b.Hof.HasOrder);
        Assert.True(b.Hof.Served);
        Assert.Equal(4, b.Hof.Tasks);
    }

    [Theory]
    [InlineData(VehicleKind.IceCreamTruck, true)]
    [InlineData(VehicleKind.GarbageTruck, true)]
    [InlineData(VehicleKind.WeddingLimo, true)]
    [InlineData(VehicleKind.PizzaScooter, false)]
    [InlineData(VehicleKind.FireEngine, false)]
    [InlineData(VehicleKind.LawnTractor, false)]
    [InlineData(VehicleKind.DrivingSchool, false)]
    public void Hof_Bestellung_nur_fuer_Wagen_mit_Wurf(VehicleKind kind, bool expected)
    {
        var w = new CombatWorld { Vehicle = kind };
        Assert.Equal(expected, w.HasPracticeOrder);
    }

    [Fact]
    public void Hof_Kunde_will_eine_andere_Sorte_und_bringt_keine_Belohnung()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        var pos = new Vector2(0f, -8f);
        w.SpawnPracticeCustomer(pos, Courtyard.CustomerPatience);
        Assert.Equal(1, w.Customers.Count);
        Assert.NotEqual(w.Flavor, w.Customers[0].Wants);
        int served = 0;
        w.PracticeServed += () => served++;
        var still = new VehicleSnapshot(Vector2.Zero, 0f, Vector2.Zero, 2.2f, false, false, false, 0f);

        // Falsche Sorte: kein Zähler im Bericht, Kunde wartet weiter.
        for (int i = 0; i < 120; i++) w.PracticeTick(still, pos, fire: true, Dt);
        Assert.Equal(0, served);
        Assert.Equal(0, w.Report.WrongOrders);
        Assert.Equal(CustomerState.Waiting, w.Customers[0].State);

        // Sorte von Hand wechseln, dann treffen.
        w.PracticeTick(still, pos, fire: false, Dt, flavorButton: true);
        Assert.Equal(w.Customers[0].Wants, w.Flavor);
        for (int i = 0; i < 120 && served == 0; i++) w.PracticeTick(still, pos, fire: true, Dt);
        Assert.Equal(1, served);
        Assert.Equal(0, w.Report.OrdersServed);
        Assert.Equal(0, w.Resources.Xp);
    }

    [Fact]
    public void Hof_Kunde_solo_stellt_die_Sorte_selbst()
    {
        var w = new CombatWorld { SpawningEnabled = false, AutoFlavor = true };
        var pos = new Vector2(0f, -8f);
        w.SpawnPracticeCustomer(pos, Courtyard.CustomerPatience);
        var still = new VehicleSnapshot(Vector2.Zero, 0f, Vector2.Zero, 2.2f, false, false, false, 0f);
        w.PracticeTick(still, pos, fire: false, Dt);
        Assert.Equal(w.Customers[0].Wants, w.Flavor);
    }

    // ---------- Solo entspannt ----------

    [Fact]
    public void Solo_Steuerung_wird_gespeichert()
    {
        var p = new MetaProfile();
        Assert.False(p.SoloDualControl); // entspannt ist Standard
        p.ToggleSoloStyle();
        var q = MetaProfile.FromValues(p.ToValues());
        Assert.True(q.SoloDualControl);
        q.ToggleSoloStyle();
        Assert.False(MetaProfile.FromValues(q.ToValues()).SoloDualControl);
    }

    [Fact]
    public void Automat_zielt_auf_den_naechsten_Gegner_und_feuert()
    {
        var w = new CombatWorld { SpawningEnabled = false, CustomersEnabled = false };
        w.Enemies.Spawn(new Vector2(0f, -12f));
        w.Enemies.Spawn(new Vector2(18f, 0f));
        var g = new AutoGunner();
        var v = new VehicleSnapshot(Vector2.Zero, 0f, Vector2.Zero, 2.2f, false, false, false, 0f);
        var d = g.Decide(w, v, useFlavors: true, lastFire: false, lastFlavorBtn: false, Dt);
        Assert.True(d.Fire);
        Assert.True(g.TargetChanged);
        Assert.True(Vector2.Distance(d.Aim, new Vector2(0f, -12f)) < 1f);
        // Bleibt am Ziel: kein neuer Zielwechsel.
        g.Decide(w, v, true, true, false, Dt);
        Assert.False(g.TargetChanged);
    }

    [Fact]
    public void Automat_ohne_Gegner_haelt_das_Feuer()
    {
        var w = new CombatWorld { SpawningEnabled = false, CustomersEnabled = false };
        var d = new AutoGunner().Decide(w, new VehicleSnapshot(Vector2.Zero, 0f, Vector2.Zero, 2.2f, false, false, false, 0f), true, false, false, Dt);
        Assert.False(d.Fire);
        Assert.False(d.Special);
    }

    [Fact]
    public void Automat_bedient_Kunden_vor_Gegnern()
    {
        var w = new CombatWorld { SpawningEnabled = false, CustomersEnabled = false };
        w.Enemies.Spawn(new Vector2(0f, -6f));
        var cust = new Vector2(10f, 0f);
        w.Customers.Spawn(cust, w.Flavor);
        var g = new AutoGunner();
        var d = g.Decide(w, new VehicleSnapshot(Vector2.Zero, 0f, Vector2.Zero, 2.2f, false, false, false, 0f), true, false, false, Dt);
        Assert.True(g.CustomerAimed);
        Assert.True(d.Fire);
        Assert.True(Vector2.Distance(d.Aim, cust) < 1f);
    }

    [Fact]
    public void Nachfuehrung_dreht_hoechstens_mit_der_Drehrate()
    {
        var g = new AutoGunner();
        var pos = Vector2.Zero;
        var a = g.Smooth(new Vector2(10f, 0f), pos, Dt); // erstes Ziel sofort
        Assert.True(Vector2.Distance(a, new Vector2(10f, 0f)) < 0.01f);
        // Neues Ziel gegenüber: erst nach der Reaktionszeit, dann höchstens TurnRate je Sekunde.
        var target = new Vector2(-10f, 0f);
        int ticks = 0;
        while (Vector2.Distance(g.Smooth(target, pos, Dt), target) > 0.1f && ticks < 600) ticks++;
        float seconds = ticks * Dt;
        Assert.True(seconds >= System.MathF.PI / g.TurnRate - 0.05f, $"zu schnell: {seconds} s");
        Assert.True(seconds < System.MathF.PI / g.TurnRate + g.RetargetDelay + 0.2f, $"zu langsam: {seconds} s");
    }
}
