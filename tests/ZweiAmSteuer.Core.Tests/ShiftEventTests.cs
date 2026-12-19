using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Stats;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Schichtereignisse (Gutachten 18.12.2026, Punkt 27): Baustelle, VIP-Kunde, Feierabendwelle, Kühlungsdefekt.</summary>
public class ShiftEventTests
{
    private const float Dt = 1f / 60f;
    private static VehicleSnapshot Still() => new(Vector2.Zero, 0f, Vector2.Zero, 2.2f, false, false, false, 0f);

    private static CombatWorld World(ShiftEvent e, float at = 0.5f)
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.Stats.Add(StatId.WheelCount, new StatModifier(StatModifierKind.Flat, -2f, "t")); // keine Waffelräder
        w.EventPlan = ShiftEventPlan.Of(new PlannedShiftEvent(e, at));
        return w;
    }

    private static void Run(CombatWorld w, float seconds)
    {
        for (int i = 0; i < (int)(seconds / Dt); i++) w.Tick(Still(), Vector2.Zero, false, Dt);
    }

    [Fact]
    public void Fruehschicht_hat_keine_Ereignisse_hoehere_mehr()
    {
        Assert.Equal(0, ShiftEventPlan.For(ShiftLevel.Early, 1).Count);
        Assert.Equal(1, ShiftEventPlan.For(ShiftLevel.Late, 1).Count);
        Assert.Equal(1, ShiftEventPlan.For(ShiftLevel.Night, 1).Count);
        Assert.Equal(2, ShiftEventPlan.For(ShiftLevel.Double, 1).Count);
        Assert.Equal(2, ShiftEventPlan.For(ShiftLevel.Weekend, 1).Count);
        Assert.Equal(3, ShiftEventPlan.For(ShiftLevel.Holiday, 1).Count);
    }

    [Fact]
    public void Plan_ist_fest_je_Seed_ohne_Doppelte_und_zeitlich_sortiert()
    {
        var seen = new System.Collections.Generic.HashSet<ShiftEvent>();
        for (uint seed = 1; seed < 200; seed++)
        {
            var a = ShiftEventPlan.For(ShiftLevel.Holiday, seed);
            var b = ShiftEventPlan.For(ShiftLevel.Holiday, seed);
            Assert.Equal(a.Items.ToArray(), b.Items.ToArray());
            var events = a.Items.ToArray().Select(p => p.Event).ToArray();
            Assert.Equal(events.Length, events.Distinct().Count());
            var times = a.Items.ToArray().Select(p => p.StartAt).ToArray();
            Assert.Equal(times.OrderBy(t => t), times);
            Assert.All(times, t => Assert.InRange(t, 60f, RunDirector.FinalOpensAt - 60f));
            foreach (var e in events) seen.Add(e);
        }
        // Über viele Runden kommt jedes Ereignis vor.
        Assert.Equal(4, seen.Count);
    }

    [Fact]
    public void Ohne_Kunden_kein_VIP_und_keine_Feierabendwelle()
    {
        for (uint seed = 1; seed < 100; seed++)
        {
            var plan = ShiftEventPlan.For(ShiftLevel.Holiday, seed, customers: false);
            Assert.Equal(2, plan.Count);
            Assert.DoesNotContain(plan.Items.ToArray(), p => p.Event is ShiftEvent.Vip or ShiftEvent.RushHour);
        }
    }

    [Fact]
    public void Schicht_legt_den_Plan_auf_den_Kampf()
    {
        var w = new CombatWorld(42);
        new ShiftRules(ShiftLevel.Double).Apply(w);
        Assert.Equal(2, w.EventPlan.Count);
        Assert.Equal(ShiftEventPlan.For(ShiftLevel.Double, 42).Items.ToArray(), w.EventPlan.Items.ToArray());
        new ShiftRules(ShiftLevel.Early).Apply(w);
        Assert.Equal(0, w.EventPlan.Count);

        var school = new CombatWorld(42) { Vehicle = VehicleKind.DrivingSchool };
        new ShiftRules(ShiftLevel.Holiday).Apply(school);
        Assert.DoesNotContain(school.EventPlan.Items.ToArray(), p => p.Event == ShiftEvent.Vip);
    }

    [Fact]
    public void Baustelle_steht_quer_vor_dem_Ziel_bremst_und_zieht_um()
    {
        var w = World(ShiftEvent.Roadworks);
        w.RouteGoal = new Vector2(100f, 0f);
        Run(w, 1f);
        Assert.Equal(ShiftEvent.Roadworks, w.ActiveEvent);
        var works = w.Hazards.Items.ToArray().Where(h => h.Kind == HazardKind.Roadworks).ToArray();
        Assert.Equal(CombatWorld.RoadworksSegments, works.Length);
        // Mitte auf dem Weg zum Ziel (nach rechts), quer dazu aufgereiht.
        var center = works.Aggregate(Vector2.Zero, (s, h) => s + h.Pos) / works.Length;
        Assert.InRange(center.X, CombatWorld.RoadworksMinAhead - 1f, CombatWorld.RoadworksMaxAhead + 1f);
        Assert.InRange(center.Y, -1f, 1f);
        Assert.True(works.Max(h => h.Pos.Y) - works.Min(h => h.Pos.Y) > 15f);
        Assert.Equal(CombatWorld.RoadworksSpeedFactor, w.TrapSpeedFactor(works[0].Pos), 3);
        Assert.Equal(1f, w.TrapSpeedFactor(Vector2.Zero), 3);

        // Nach 30 s steht sie woanders (Ziel jetzt nach unten), nach 90 s ist sie weg.
        w.RouteGoal = new Vector2(0f, 100f);
        Run(w, CombatWorld.RoadworksMoveEvery);
        Assert.Equal(2, w.RoadworksPlaced);
        var moved = w.Hazards.Items.ToArray().Where(h => h.Kind == HazardKind.Roadworks).ToArray();
        Assert.Equal(CombatWorld.RoadworksSegments, moved.Length);
        Assert.True(moved.Average(h => h.Pos.Y) > 20f);
        Run(w, CombatWorld.RoadworksSeconds);
        Assert.Equal(ShiftEvent.None, w.ActiveEvent);
        Assert.DoesNotContain(w.Hazards.Items.ToArray(), h => h.Kind == HazardKind.Roadworks);
        Assert.Equal(3, w.RoadworksPlaced);
        Assert.True(w.LastEventSucceeded);
    }

    [Fact]
    public void VIP_will_drei_Gaenge_und_zahlt_zum_Schluss_extra()
    {
        var w = World(ShiftEvent.Vip);
        int tips = 0;
        w.CustomerServed += t => tips += t;
        Run(w, 1f);
        Assert.Equal(ShiftEvent.Vip, w.ActiveEvent);
        Assert.Equal(1, w.Customers.Count);
        Assert.True(w.Customers[0].Vip);
        Assert.Equal(CombatWorld.VipCourses, w.Customers[0].Courses);
        // Kunde vor den Wagen holen, damit der Werfer ihn sicher trifft.
        w.Customers[0].Pos = new Vector2(0f, -8f);
        var wishes = new System.Collections.Generic.List<IceFlavor>();
        for (int course = 0; course < CombatWorld.VipCourses; course++)
        {
            wishes.Add(w.Customers[0].Wants);
            w.Flavor = w.Customers[0].Wants;
            int before = w.Report.OrdersServed;
            for (int i = 0; i < 90 && w.Report.OrdersServed == before; i++) w.Tick(Still(), new Vector2(0f, -8f), true, Dt);
            Assert.Equal(before + 1, w.Report.OrdersServed);
            // Nicht weiterfeuern, sonst trifft der nächste Gang mit der alten Sorte.
            Run(w, 0.6f);
        }
        // Jeder Gang wünscht sich eine andere Sorte als der vorige.
        Assert.NotEqual(wishes[0], wishes[1]);
        Assert.NotEqual(wishes[1], wishes[2]);
        Assert.Equal(1, w.VipsServed);
        Assert.Equal(CombatWorld.VipCourses, w.VipCoursesServed);
        Assert.Equal(CustomerState.Happy, w.Customers[0].State);
        Assert.Equal(ShiftEvent.None, w.ActiveEvent);
        Assert.True(w.LastEventSucceeded);
        Assert.Equal(CombatWorld.VipCourses * CombatWorld.CustomerTips + CombatWorld.VipBonusTips, tips);
    }

    [Fact]
    public void VIP_geht_ohne_Essen_und_das_Ereignis_scheitert()
    {
        var w = World(ShiftEvent.Vip);
        Run(w, CombatWorld.VipPatience + 2f);
        Assert.Equal(ShiftEvent.None, w.ActiveEvent);
        Assert.False(w.LastEventSucceeded);
        Assert.Equal(1, w.VipsLost);
        Assert.Equal(1, w.EventEndSeq);
    }

    [Fact]
    public void Feierabendwelle_fuellt_alle_Plaetze_mit_kurzer_Geduld()
    {
        var w = World(ShiftEvent.RushHour);
        w.SpawningEnabled = true;
        w.Customers.PatienceScale = 1f;
        Run(w, 12f);
        Assert.True(w.RushActive);
        Assert.Equal(CustomerField.Capacity, w.Customers.Waiting);
        Assert.All(w.Customers.Items.ToArray(), c => Assert.True(c.MaxPatience <= CombatWorld.RushPatience + 0.01f));
        Run(w, CombatWorld.RushSeconds);
        Assert.Equal(ShiftEvent.None, w.ActiveEvent);
        Assert.False(w.LastEventSucceeded); // keiner bedient
    }

    [Fact]
    public void Feierabendwelle_zahlt_Zuschlag_je_Kunde()
    {
        var w = World(ShiftEvent.RushHour);
        int tips = 0;
        w.CustomerServed += t => tips += t;
        Run(w, 1f);
        w.Customers.Spawn(new Vector2(0f, -8f), IceFlavor.Pistachio);
        w.Flavor = IceFlavor.Pistachio;
        for (int i = 0; i < 60 && w.Report.OrdersServed == 0; i++) w.Tick(Still(), new Vector2(0f, -8f), true, Dt);
        Assert.Equal(1, w.RushServed);
        Assert.Equal(CombatWorld.CustomerTips + CombatWorld.RushBonusTips, tips);
    }

    [Fact]
    public void Kuehlungsdefekt_legt_Werkzeugkasten_hin_und_der_repariert()
    {
        var w = World(ShiftEvent.CoolingFault);
        Run(w, 1f);
        Assert.True(w.CoolingFault);
        Assert.Equal(CombatWorld.CoolingFaultMelt, w.ChainMeltFactor);
        var kit = w.Drops.Items.ToArray().Single(d => d.Kind == DropKind.RepairKit);
        float dist = kit.Pos.Length();
        Assert.InRange(dist, CombatWorld.CoolingKitMin - 0.5f, CombatWorld.CoolingKitMax + 0.5f);
        // Hinfahren und einsammeln.
        var at = new VehicleSnapshot(kit.Pos, 0f, Vector2.Zero, 2.2f, false, false, false, 0f);
        for (int i = 0; i < 120 && w.CoolingFault; i++) w.Tick(at, kit.Pos, false, Dt);
        Assert.False(w.CoolingFault);
        Assert.Equal(1, w.CoolingRepairs);
        Assert.True(w.LastEventSucceeded);
        Assert.Equal(1f, w.ChainMeltFactor);
    }

    [Fact]
    public void Kuehlungsdefekt_endet_von_selbst_und_kuehlt_den_Werfer_langsamer()
    {
        var w = World(ShiftEvent.CoolingFault);
        var normal = World(ShiftEvent.None);
        // Überhitzung gibt es seit Punkt 10 nur noch mit dem Überdruck-Ventil; hier für beide an.
        w.HeatAlways = normal.HeatAlways = true;
        Run(w, 1f);
        Run(normal, 1f);
        // Beide heiß schießen, dann loslassen: im Defekt bleibt mehr Hitze übrig.
        for (int i = 0; i < 60; i++)
        {
            w.Tick(Still(), new Vector2(0f, -10f), true, Dt);
            normal.Tick(Still(), new Vector2(0f, -10f), true, Dt);
        }
        Run(w, 0.5f);
        Run(normal, 0.5f);
        Assert.True(w.Heat > normal.Heat, $"{w.Heat} gegen {normal.Heat}");
        Run(w, CombatWorld.CoolingFaultSeconds);
        Assert.False(w.CoolingFault);
        Assert.False(w.LastEventSucceeded);
    }

    [Fact]
    public void Kette_schmilzt_im_Defekt_doppelt()
    {
        var a = new ShiftScore();
        var b = new ShiftScore { MeltFactor = 2f };
        a.Tick(0f, default);
        b.Tick(0f, default);
        a.Tick(0.1f, new ShiftSignals { Served = 1 });
        b.Tick(0.1f, new ShiftSignals { Served = 1 });
        for (int i = 0; i < 60; i++)
        {
            a.Tick(0.1f, new ShiftSignals { Served = 1 });
            b.Tick(0.1f, new ShiftSignals { Served = 1 });
        }
        Assert.Equal(a.CoolingMax - 6f, a.Cooling, 2);
        Assert.Equal(b.CoolingMax - 12f, b.Cooling, 2);
    }

    [Fact]
    public void Ereignisse_warten_aufeinander()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.EventPlan = ShiftEventPlan.Of(new PlannedShiftEvent(ShiftEvent.CoolingFault, 0.5f), new PlannedShiftEvent(ShiftEvent.Roadworks, 5f));
        Run(w, 10f);
        Assert.Equal(ShiftEvent.CoolingFault, w.ActiveEvent);
        Run(w, CombatWorld.CoolingFaultSeconds);
        Assert.Equal(ShiftEvent.Roadworks, w.ActiveEvent);
        Assert.Equal(2, w.EventsStarted);
    }

    [Fact]
    public void Snapshot_traegt_Ereignis_und_VIP_zum_Gast()
    {
        var host = World(ShiftEvent.Vip);
        Run(host, 1f);
        var guestParts = Parts(new CombatWorld());
        var guest = guestParts.Combat;
        var w = new ByteWriter();
        SessionSnapshot.Write(w, 1, 0, 0, new VehicleNetState(), Parts(host));
        SessionSnapshot.Read(w.Written, out _, guestParts, new CombatReplica());
        Assert.Equal(ShiftEvent.Vip, guest.ActiveEvent);
        Assert.InRange(guest.EventTimeLeft, CombatWorld.VipPatience - 2f, CombatWorld.VipPatience);
        Assert.Equal(1, guest.Customers.Count);
        Assert.Equal(CombatWorld.VipCourses, guest.Customers[0].Courses);
        Assert.Equal(host.Customers[0].Wants, guest.Customers[0].Wants);
    }

    private static SessionParts Parts(CombatWorld c) => new()
    {
        Seats = new Input.SeatAssignment(1, 2),
        Combat = c,
        Director = new RunDirector(),
        Draft = new Cards.CardDraft(),
        Special = new Cards.SpecialSlot(),
        Pool = CardTests.TestPool(),
    };
}
