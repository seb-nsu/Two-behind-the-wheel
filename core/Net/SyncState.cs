using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Text;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Duel;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Net;

/// <summary>
/// Spielzustand als flache Liste „Pfad = Wert“, damit die Netztests nach jedem Schritt Host und Gast vergleichen können.
/// Jede Seite liest ihren eigenen Zustand aus (<see cref="Of(SessionParts, in VehicleNetState, CombatReplica?)"/>),
/// <see cref="Diff"/> nennt jede Abweichung mit Pfad und beiden Werten. Nur für Tests, im Spiel läuft das nie.
/// <para>Jeder Eintrag bringt die Toleranz mit, die der Snapshot durch sein Runden ohnehin hat (1 cm, 1/255, halbe
/// Genauigkeit). Was der Snapshot bewusst weglässt (Drops über 70 m, Restzeiten hinter einem Ja/Nein-Bit), steht nicht drin.</para>
/// <para>Idee: Schritt, warten, beide Zustände Pfad für Pfad vergleichen, leere Vergleiche ablehnen, aus
/// cranebeaker/coop-anything, <c>tools/bots/coopbots/core.py</c>, Commit 0d47b39 (MIT). Neu geschrieben.</para>
/// </summary>
public sealed class SyncState
{
    public readonly record struct Entry(double Value, double Tolerance);

    private const double Centimeter = 0.011, Fraction = 1.01 / 255.0;
    private readonly SortedDictionary<string, Entry> _entries = new(StringComparer.Ordinal);

    public int Count => _entries.Count;
    public IReadOnlyDictionary<string, Entry> Entries => _entries;

    public void Add(string path, double value, double tolerance = 0) => _entries[path] = new Entry(value, tolerance);
    public void Add(string path, bool value) => Add(path, value ? 1 : 0);
    private void AddPos(string path, Vector2 p)
    {
        Add(path + "/x", p.X, Centimeter);
        Add(path + "/z", p.Y, Centimeter);
    }
    /// <summary>Werte, die mit halber Genauigkeit reisen: 11 Bit Mantisse, also relativ gerundet.</summary>
    private void AddHalf(string path, double v) => Add(path, v, Math.Max(0.001, Math.Abs(v) / 1000.0));

    /// <summary>Koop-Zustand. <paramref name="replica"/> beim Gast angeben: Seine Gegner gleiten noch zur neuen Stelle,
    /// verglichen wird das Ziel aus dem Snapshot.</summary>
    public static SyncState Of(SessionParts s, in VehicleNetState vehicle, CombatReplica? replica = null)
    {
        var d = new SyncState();
        var c = s.Combat;
        var center = new Vector2(vehicle.Position.X, vehicle.Position.Z);
        d.AddPos("wagen/ort", center);
        d.Add("wagen/hoehe", vehicle.Position.Y, 0.001);
        d.Add("wagen/richtung", vehicle.Heading, 0.001);
        d.Add("wagen/drift", vehicle.Drifting);
        d.Add("wagen/dachsprung", vehicle.RoofJumpState);
        d.Add("sitz/fahrer", s.Seats.DriverPeer);
        d.Add("sitz/schuetze", s.Seats.GunnerPeer);

        d.AddHalf("wagen/hp", c.Resources.Hp);
        d.AddHalf("wagen/hp_max", c.Resources.MaxHp);
        d.AddHalf("wagen/tank", c.Resources.Fuel);
        d.Add("lauf/xp", c.Resources.Xp);
        d.Add("lauf/level", c.Resources.Level);
        d.Add("lauf/kills", c.Resources.Kills);
        d.Add("wagen/unverwundbar", c.InvulnerableTime > 0f);

        var r = s.Director;
        d.Add("lauf/zeit", r.Time, 0.001);
        d.Add("stopp/nummer", r.Stop);
        d.Add("stopp/phase", (int)r.Phase);
        d.Add("stopp/art", (int)r.Kind);
        d.Add("stopp/drin", r.InsideZone);
        d.Add("stopp/geliefert", r.Delivered);
        d.AddPos("stopp/ort", r.ZonePos);
        d.AddHalf("stopp/fortschritt", r.HoldProgress);
        d.Add("stopp/schluss", (int)r.Final);
        d.Add("lauf/trinkgeld", r.Tips);
        d.Add("lauf/fertig", r.Finished);
        d.Add("lauf/einstieg", r.Onboarding);

        d.Add("karten/aktiv", s.Draft.Active);
        d.Add("karten/runde", s.Draft.Round);
        if (s.Draft.Round > 0) d.Add("karten/letzte", s.Draft.LastCard);
        for (int i = 0; i < s.Pool.Count; i++) d.Add($"karten/genommen/{s.Pool[i].Id}", s.Pool.TakenCount(i));
        d.Add("sonderkarte/geladen", (int)s.Special.Loaded);
        d.Add("sonderkarte/laeuft", (int)s.Special.Running);
        // Der Gast rechnet die Kartenwerte selbst nach (Karten nehmen); damit sagt er das Fahren voraus.
        for (int i = 0; i < RunStats.Count; i++) d.Add($"werte/{(StatId)i}", c.Stats[(StatId)i], 0.0005);

        d.Add("bericht/kills", c.Report.TotalKills);
        d.Add("bericht/wechsel", c.Report.Swaps);
        d.Add("bericht/bosse", c.Report.BossesDefeated);
        d.Add("bericht/bestellungen", c.Report.OrdersServed);
        d.Add("bericht/schaden", Math.Floor(c.Report.DamageTaken), 0);
        d.Add("chefin/auftrag", (int)s.Chef.Order);
        d.Add("chefin/zeile", s.Chef.LineSeq);
        d.Add("schicht/kette", s.Shift.Chain);
        d.Add("schicht/punkte", s.Shift.Score);

        d.AddWeapons(c);
        d.AddWorld(c, center, replica);
        return d;
    }

    private void AddWeapons(CombatWorld c)
    {
        Add("waffe/moerser", c.MortarCharge, Fraction);
        Add("waffe/sonderladung", c.SpecialCharge, Fraction);
        Add("waffe/hitze", c.Heat, Fraction);
        Add("waffe/ueberhitzt", c.Overheated);
        Add("waffe/verklemmt", c.Jammed);
        Add("waffe/sorte", (int)c.Flavor);
        // Zähler für Töne reisen nur mit den unteren 8 Bit.
        Add("waffe/schuesse_8bit", c.SoftServeShots & 0xFF);
        Add("waffe/rammen_8bit", c.TotalRamHits & 0xFF);
        Add("wagen/sahne", c.CreamSplat > 0f);
        Add("wagen/rutscht", c.SlipTimer > 0f);
        Add("bimmel/zaehler", c.ChimeSeq);
        Add("band/anzahl", c.Band.Length);
        for (int i = 0; i < c.Band.Length; i++) Add($"band/{i}", (int)c.Band[i]);
        Add("band/sortiert", c.Sorted);
        Add("band/falsch", c.WrongSorts);
        Add("traktor/korb", c.Basket, Fraction);
        Add("pizza/ofen", c.OvenCount);
        Add("feuerwehr/druck", c.WaterPressure, Fraction);
        Add("feuerwehr/duese", (int)c.Nozzle);
        Add("fahrschule/schild", (int)c.Sign);
        Add("fahrschule/kegel", c.Cones.Length);
        Add("ereignis/laeuft", (int)c.ActiveEvent);
        Add("ereignis/zaehler", c.EventEndSeq);
    }

    private void AddWorld(CombatWorld c, Vector2 center, CombatReplica? replica)
    {
        Add("kunden/anzahl", c.Customers.Count);
        foreach (ref readonly var k in c.Customers.Items)
        {
            string p = $"kunden/{k.Id}";
            AddPos(p, k.Pos);
            Add(p + "/will", (int)k.Wants);
            Add(p + "/zustand", (int)k.State);
            Add(p + "/gehoert", k.Heard);
            Add(p + "/gaenge", k.Courses);
            Add(p + "/geduld", k.Patience / Math.Max(1f, k.MaxPatience), Fraction);
        }

        var enemies = c.Enemies.Items;
        Add("gegner/anzahl", enemies.Length);
        for (int i = 0; i < enemies.Length; i++)
        {
            ref readonly var e = ref enemies[i];
            string p = $"gegner/{e.Id}";
            // Zweimal dieselbe Nummer auf einer Seite: Doppelgänger, der sonst in der Liste unterginge.
            if (_entries.ContainsKey(p + "/art")) Add(p + "/doppelt", 1);
            AddPos(p, replica?.TargetOf(i) ?? e.Pos);
            Add(p + "/art", (int)e.Type);
            Add(p + "/leben", Math.Clamp(e.Hp / Math.Max(1f, e.MaxHp), 0f, 1f), Fraction);
            Add(p + "/zustand", (int)e.State & 3);
            Add(p + "/muetze", (int)e.Cap);
            Add(p + "/panzer", e.Armor > 0f);
            Add(p + "/gefroren", e.FrozenTimer > 0f);
        }

        Add("schuesse/anzahl", c.Projectiles.Count);
        for (int i = 0; i < c.Projectiles.Count; i++)
        {
            AddPos($"schuesse/{i}", c.Projectiles.Items[i].Pos);
            Add($"schuesse/{i}/art", (int)c.Projectiles.Items[i].Kind);
        }

        // Drops und Flächen haben keine Nummer: gleiche Auswahl und Reihenfolge wie im Snapshot.
        float near = SessionSnapshot.DropCullRadius * SessionSnapshot.DropCullRadius;
        int n = 0;
        foreach (ref readonly var drop in c.Drops.Items)
        {
            if (replica == null && Vector2.DistanceSquared(drop.Pos, center) > near) continue;
            AddPos($"drops/{n}", drop.Pos);
            Add($"drops/{n}/art", (int)drop.Kind);
            n++;
        }
        Add("drops/anzahl", n);
        n = 0;
        foreach (ref readonly var h in c.Hazards.Items)
        {
            if (replica == null && Vector2.DistanceSquared(h.Pos, center) > near) continue;
            AddPos($"flaechen/{n}", h.Pos);
            Add($"flaechen/{n}/art", (int)h.Kind);
            n++;
        }
        Add("flaechen/anzahl", n);
    }

    /// <summary>Duell-Zustand.</summary>
    public static SyncState Of(DuelSimulation sim)
    {
        var d = new SyncState();
        d.Add("duell/zeit", sim.Time, 0.001);
        d.Add("duell/phase", (int)sim.Phase);
        d.Add("duell/sieger", sim.Winner);
        d.Add("duell/zone_offen", sim.ZoneOpen);
        d.AddPos("duell/zone", sim.ZonePos);
        d.Add("duell/kills", sim.TotalKills);
        for (int t = 0; t < sim.Cars.Length; t++)
        {
            var c = sim.Cars[t];
            string p = $"wagen{t}";
            d.AddPos(p + "/ort", c.Position);
            d.Add(p + "/richtung", c.Heading, 0.001);
            d.AddHalf(p + "/hp", c.Hp);
            d.AddHalf(p + "/tank", c.Fuel);
            d.Add(p + "/punkte", c.Score);
            d.Add(p + "/kills", c.Kills);
            d.Add(p + "/sorte", (int)c.Flavor);
            d.Add(p + "/bedient", c.Served);
            d.Add(p + "/geliefert", c.Delivered);
            d.AddHalf(p + "/sonderladung", c.SpecialCharge);
        }
        int i = 0;
        foreach (var g in sim.Gnomes) { d.AddPos($"zwerge/{i}", g.Pos); d.Add($"zwerge/{i++}/muetze", (int)g.Cap); }
        d.Add("zwerge/anzahl", i);
        d.Add("kunden/anzahl", sim.Customers.Count);
        d.Add("kanister/anzahl", sim.Canisters.Count);
        d.Add("schuesse/anzahl", sim.Shots.Count);
        d.Add("oel/anzahl", sim.Slicks.Count);
        return d;
    }

    /// <summary>Rennen (Protokoll 36): verglichen wird direkt nach dem Snapshot, vor dem Nachrechnen des eigenen Wagens.</summary>
    public static SyncState Of(Race.RaceSimulation sim)
    {
        var d = new SyncState();
        d.Add("rennen/zeit", sim.Time, 0.001);
        d.Add("rennen/phase", (int)sim.Phase);
        foreach (var c in sim.Racers)
        {
            string p = $"wagen{c.Index}";
            d.AddPos(p + "/ort", c.Position);
            d.Add(p + "/richtung", c.Heading, 0.001);
            d.AddHalf(p + "/hoehe", c.Height);
            d.Add(p + "/luft", c.Airborne);
            d.Add(p + "/drift", c.Model.IsDrifting);
            d.Add(p + "/runde", c.Lap);
            d.Add(p + "/platz", c.Place);
            d.Add(p + "/ziel", c.Finished);
            d.Add(p + "/abkuerzung", c.Shortcut);
            d.Add(p + "/karte", (int)c.Item);
            d.Add(p + "/ladungen", c.ItemCharges);
            d.AddHalf(p + "/sonderladung", c.SpecialCharge);
            d.AddHalf(p + "/vorteil", c.PerkMeter);
            d.AddHalf(p + "/dreher", c.SpinTime);
            d.AddHalf(p + "/frost", c.FreezeTime);
            d.AddHalf(p + "/halt", c.StopTime);
            d.AddHalf(p + "/schutz", c.ShieldTime);
            d.Add(p + "/magazin", c.Ammo);
            d.AddHalf(p + "/schlingern", c.Wobble);
        }
        for (int i = 0; i < sim.Objects.Count; i++)
        {
            d.Add($"strecke/{i}/da", sim.Objects[i].Active);
            // Betäubte Krabben und Gummidinge bleiben kurz, wo sie waren; sonst folgt alles aus der Zeit.
            if (sim.Objects[i].Active) d.AddPos($"strecke/{i}/ort", sim.Objects[i].Position);
        }
        d.Add("wuerfe/anzahl", sim.Projectiles.Count);
        for (int i = 0; i < sim.Projectiles.Count; i++) { d.Add($"wuerfe/{i}/art", (int)sim.Projectiles[i].Kind); d.AddPos($"wuerfe/{i}/ort", sim.Projectiles[i].Position); }
        d.Add("fallen/anzahl", sim.Traps.Count);
        for (int i = 0; i < sim.Traps.Count; i++) { d.Add($"fallen/{i}/art", (int)sim.Traps[i].Kind); d.AddPos($"fallen/{i}/ort", sim.Traps[i].Position); }
        d.Add("schuesse/anzahl", sim.Shots.Count);
        return d;
    }

    /// <summary>
    /// Alle Abweichungen, eine Zeile je Pfad: <c>gegner/12/leben: Host 0.5 | Gast 1</c>. Leer = gleich. Zwei leere
    /// Zustände sind ein Fehler, denn ein Vergleich ohne Inhalt beweist nichts.
    /// </summary>
    public static List<string> Diff(SyncState host, SyncState guest)
    {
        if (host.Count == 0 || guest.Count == 0) return new List<string> { "Vergleich ohne Inhalt: eine Seite hat keinen Zustand geliefert" };
        var lines = new List<string>();
        foreach (var (path, h) in host._entries)
        {
            if (!guest._entries.TryGetValue(path, out var g)) lines.Add($"{path}: Host {Show(h.Value)} | Gast fehlt");
            else if (!(Math.Abs(h.Value - g.Value) <= Math.Max(h.Tolerance, g.Tolerance))) lines.Add($"{path}: Host {Show(h.Value)} | Gast {Show(g.Value)}");
        }
        foreach (var (path, g) in guest._entries)
            if (!host._entries.ContainsKey(path)) lines.Add($"{path}: Host fehlt | Gast {Show(g.Value)}");
        return lines;
    }

    private static string Show(double v) => v.ToString("0.####", CultureInfo.InvariantCulture);

    /// <summary>Eine Zeile für die Datei, über die zwei Testprozesse ihren Zustand austauschen.</summary>
    public string ToLine()
    {
        var sb = new StringBuilder(_entries.Count * 24);
        foreach (var (path, e) in _entries)
            sb.Append(path).Append('=').Append(e.Value.ToString("R", CultureInfo.InvariantCulture)).Append('~')
              .Append(e.Tolerance.ToString("R", CultureInfo.InvariantCulture)).Append(';');
        return sb.ToString();
    }

    public static SyncState FromLine(string line)
    {
        var d = new SyncState();
        foreach (string part in line.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            int eq = part.LastIndexOf('='), t = part.LastIndexOf('~');
            if (eq < 0 || t < eq) throw new FormatException($"Zustandszeile unlesbar: {part}");
            d.Add(part[..eq], double.Parse(part[(eq + 1)..t], CultureInfo.InvariantCulture), double.Parse(part[(t + 1)..], CultureInfo.InvariantCulture));
        }
        return d;
    }
}
