using System.Globalization;
using System.Text;
using ZweiAmSteuer.Core.Race;

namespace ZweiAmSteuer.Sim;

/// <summary>
/// Bot-Rennen (<c>--modus=rennen</c>): viele Rennen mit Computerfahrern auf allen Wagen. Misst Siegquoten je Wagen,
/// Startplatz-Einfluss (Wagen werden durch die Startaufstellung rotiert), Zeitabstände, Kartenverbrauch, Treffer
/// und Rennen, die nicht fertig werden oder bei denen ein Wagen hängen bleibt.
/// </summary>
public static class RaceBatch
{
    private const float Dt = 1f / 60f;
    /// <summary>Mit Schüssen fahren (<c>--schuesse</c>, wie im Koop-Rennen).</summary>
    public static bool Shots;

    private sealed class Result
    {
        public RaceVehicleId[] Cars = Array.Empty<RaceVehicleId>();
        public float[] FinishTime = Array.Empty<float>();
        public int[] Place = Array.Empty<int>();
        public int[] Turbos = Array.Empty<int>(), Ready = Array.Empty<int>(), PerkUse = Array.Empty<int>(), Hits = Array.Empty<int>(), Used = Array.Empty<int>(), Got = Array.Empty<int>(), Stalls = Array.Empty<int>(), Specials = Array.Empty<int>(), Overtakes = Array.Empty<int>(), Shortcuts = Array.Empty<int>();
        public Dictionary<RaceItem, int> ItemUsed = new(), ItemGot = new();
        public Dictionary<RaceHit, int> HitKinds = new();
        /// <summary>Sprünge, Tricks, Platscher, Abpraller, Geysire (Strecken mit Höhe, 10.12.2026).</summary>
        public Dictionary<RaceEventKind, int> Fun = new();
        public float MaxStuck;
        public float RaceTime;
        public bool Finished;
        public float Gap1To2, GapFirstToLast;
        public float BestLapMin = float.MaxValue;
        public int FirstPlaceChanges;
        public float[] TopSpeedKmh = Array.Empty<float>();
    }

    public static string Run(int runs, string trackName, bool rubber, int laps, float skill) => Run(runs, trackName, () => RaceTracks.Create(RaceTrackId.Promenade), rubber, laps, skill);

    public static string Run(int runs, string trackName, Func<RaceTrack> track, bool rubber, int laps, float skill)
    {
        var all = RaceVehicles.All.Select(v => v.Id).ToArray();
        var results = new Result[runs];
        Parallel.For(0, runs, i =>
        {
            // Wagen rotieren durch die Startplätze, damit Wagen- und Startplatzeinfluss trennbar sind.
            int shift = i % all.Length;
            var cars = all.Skip(shift).Concat(all.Take(shift)).ToArray();
            results[i] = One(track, cars, (uint)(500 + i * 31), rubber, laps, skill, humans: 0);
        });
        var sb = new StringBuilder();
        sb.AppendLine($"# Bot-Rennen: {trackName}, {runs} Rennen, {laps} Runden, Gummiband {(rubber ? "an" : "aus")}, Bot-Können {skill.ToString("0.0", CultureInfo.InvariantCulture)}");
        sb.AppendLine();
        Summary(sb, results, all);
        return sb.ToString();
    }

    public static string Vergleich(int runs, int laps, string? only = null)
    {
        var sb = new StringBuilder();
        if (only != null)
        {
            // --strecke=NAME: eine bestimmte Strecke, z. B. die Heimstrecke von Mäher oder Müllwagen, sobald sie gebaut ist.
            // --strecke=neutral: nur die reinen Fahrwerte (Promenade-Linie, überall Asphalt, keine Karten).
            if (only.Equals("neutral", StringComparison.OrdinalIgnoreCase))
                return Run(runs, "Neutral", Neutral, true, laps, 1f);
            if (!Enum.TryParse<RaceTrackId>(only, true, out var id) || !RaceTracks.IsPlayable(id))
                return $"Strecke „{only}“ ist noch nicht fahrbar. Fahrbar: {string.Join(", ", RaceTracks.Playable)}\n";
            return Kurven(RaceTracks.Create(id), sb).AppendLine(Run(runs, id.ToString(), () => RaceTracks.Create(id), true, laps, 1f)).ToString();
        }
        Kurven(RaceTracks.Promenade(), sb);
        // Gummiband wirkt nur gegen Menschen (RaceSimulation.RubberBandFactor), in reinen Bot-Rennen ist es egal.
        sb.AppendLine(Run(runs, "Promenade", true, laps, 1f));
        sb.AppendLine(Run(runs, "Neutral (Promenade nur Asphalt, ohne Hindernisse und Karten): reine Fahrwerte", Neutral, true, laps, 1f));
        sb.AppendLine(Gleiche(runs, laps));
        sb.AppendLine(MenschGegenBots(runs, laps));
        return sb.ToString();
    }

    /// <summary>Gleiche Linie wie die Promenade, aber überall Asphalt und ohne Kühlboxen, Burgen, Krabben: zeigt die reinen Fahrwerte.</summary>
    private static RaceTrack Neutral()
    {
        var p = RaceTracks.Promenade();
        var pts = Enumerable.Range(0, p.SampleCount / 5).Select(i => p.Sample(i * 5)).ToArray();
        return new RaceTrack(RaceTrackId.Promenade, pts, p.HalfWidth);
    }

    private static StringBuilder Kurven(RaceTrack tr, StringBuilder sb)
    {
        float mx = 0; int over = 0, tot = 0;
        for (float q = 0; q < tr.Length; q += 2f) { float tt = MathF.Abs(tr.TurnAhead(q + 4f, 26f)); mx = MathF.Max(mx, tt); tot++; if (tt > 0.55f) over++; }
        sb.AppendLine($"Strecke: Länge {tr.Length:0} m, größte Kurve im 26-m-Fenster {mx:0.00} rad, Anteil > 0,55 rad: {100f * over / tot:0} %");
        return sb;
    }

    /// <summary>Alle Fahrer im gleichen Wagen: zeigt, wie stark Startplatz, Karten und Gummiband allein wirken.</summary>
    private static string Gleiche(int runs, int laps)
    {
        var sb = new StringBuilder();
        sb.AppendLine("## Alle im gleichen Wagen (Eiswagen), Startplatz als einziger Unterschied");
        var res = new Result[runs];
        Parallel.For(0, runs, i => res[i] = One(() => RaceTracks.Create(RaceTrackId.Promenade), Enumerable.Repeat(RaceVehicleId.IceCream, 6).ToArray(), (uint)(900 + i * 17), true, laps, 1f, 0));
        sb.AppendLine("Mittlere Endplatzierung je Startplatz (1 = vorn): " + string.Join(" / ", Enumerable.Range(0, 6).Select(s => res.Average(r => r.Place[s]).ToString("0.00", CultureInfo.InvariantCulture))));
        sb.AppendLine($"Sieger je Startplatz: " + string.Join(" / ", Enumerable.Range(0, 6).Select(s => res.Count(r => r.Place[s] == 1))));
        return sb.ToString();
    }

    /// <summary>Slot 0 wird als Mensch mit schwächerem Bot (Können 0,6) gespielt; Menschen starten hinten, Gummiband hilft nur Bots?</summary>
    private static string MenschGegenBots(int runs, int laps)
    {
        var sb = new StringBuilder();
        sb.AppendLine("## Ein „Mensch“ (Bot, Können 0,6, Startplatz hinten) gegen fünf Bots (Können 1,0)");
        var all = RaceVehicles.All.Select(v => v.Id).ToArray();
        var places = new List<int>();
        var times = new List<float>();
        var botBest = new List<float>();
        var objs = new Result[runs];
        Parallel.For(0, runs, i =>
        {
            var cars = all.Skip(i % 6).Concat(all.Take(i % 6)).ToArray();
            objs[i] = One(() => RaceTracks.Create(RaceTrackId.Promenade), cars, (uint)(1300 + i * 13), true, laps, 1f, humans: 1, humanSkill: 0.6f);
        });
        // Der Mensch bekommt den Index 0 (Wagen cars[0]); IsHuman setzt in der Simulation die Aufstellung hinten.
        foreach (var r in objs) { places.Add(r.Place[0]); times.Add(r.FinishTime[0]); }
        sb.AppendLine($"Mittlerer Platz des schwachen „Menschen“: {places.Average().ToString("0.00", CultureInfo.InvariantCulture)} von 6; Siege {places.Count(p => p == 1)}, letzter Platz {places.Count(p => p == 6)} von {runs}");
        sb.AppendLine($"Zeitrückstand auf den Sieger (Mittel): {objs.Average(r => r.FinishTime[0] - r.FinishTime.Min()).ToString("0.0", CultureInfo.InvariantCulture)} s");
        return sb.ToString();
    }

    private static void Summary(StringBuilder sb, Result[] rs, RaceVehicleId[] all)
    {
        var inv = CultureInfo.InvariantCulture;
        int n = rs.Length;
        sb.AppendLine($"Rennen fertig: {rs.Count(r => r.Finished)}/{n}; Rennzeit Sieger Ø {rs.Average(r => r.FinishTime.Min()).ToString("0.0", inv)} s (min {rs.Min(r => r.FinishTime.Min()).ToString("0.0", inv)}, max {rs.Max(r => r.FinishTime.Min()).ToString("0.0", inv)}); Rennende Ø {rs.Average(r => r.RaceTime).ToString("0.0", inv)} s");
        sb.AppendLine($"Abstand 1.→2. Ø {rs.Average(r => r.Gap1To2).ToString("0.0", inv)} s; 1.→Letzter Ø {rs.Average(r => r.GapFirstToLast).ToString("0.0", inv)} s; Führungswechsel Ø {rs.Average(r => r.FirstPlaceChanges).ToString("0.0", inv)}; längster Stillstand eines Wagens {rs.Max(r => r.MaxStuck).ToString("0.0", inv)} s");
        sb.AppendLine();
        sb.AppendLine("| Wagen | Siege | Ø Platz | Ø Zeit s | Treffer kassiert | Karten benutzt | Sonderwaffe | Drift-Turbos | Waffe bereit | Perk genutzt | Startschäden | Abkürzungen |");
        sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|");
        foreach (var id in all)
        {
            var rows = rs.SelectMany(r => Enumerable.Range(0, 6).Where(s => r.Cars[s] == id).Select(s => (r, s))).ToList();
            sb.AppendLine($"| {id} | {rows.Count(x => x.r.Place[x.s] == 1)} ({100f * rows.Count(x => x.r.Place[x.s] == 1) / n:0}%) | {rows.Average(x => x.r.Place[x.s]).ToString("0.00", inv)} | {rows.Average(x => x.r.FinishTime[x.s]).ToString("0.0", inv)} | {rows.Average(x => x.r.Hits[x.s]).ToString("0.0", inv)} | {rows.Average(x => x.r.Used[x.s]).ToString("0.0", inv)} | {rows.Average(x => x.r.Specials[x.s]).ToString("0.0", inv)} | {rows.Average(x => x.r.Turbos[x.s]).ToString("0.0", inv)} | {rows.Average(x => x.r.Ready[x.s]).ToString("0.0", inv)} | {rows.Average(x => x.r.PerkUse[x.s]).ToString("0.0", inv)} | {rows.Average(x => x.r.Stalls[x.s]).ToString("0.00", inv)} | {rows.Average(x => x.r.Shortcuts[x.s]).ToString("0.0", inv)} |");
        }
        sb.AppendLine();
        sb.AppendLine("Ø Endplatz je Startplatz (Slot 0 = vorn): " + string.Join(" / ", Enumerable.Range(0, 6).Select(s => rs.Average(r => r.Place[s]).ToString("0.00", inv))));
        sb.AppendLine();
        sb.AppendLine("Karten (Ø je Rennen, aufgenommen / benutzt): " + string.Join(", ", Enum.GetValues<RaceItem>().Where(i => i != RaceItem.None).Select(i => $"{i} {rs.Average(r => r.ItemGot.GetValueOrDefault(i)).ToString("0.0", inv)}/{rs.Average(r => r.ItemUsed.GetValueOrDefault(i)).ToString("0.0", inv)}")));
        sb.AppendLine("Höhe und Streckendinge (Ø je Rennen, alle Wagen): " + string.Join(", ", new[] { (RaceEventKind.Jump, "Sprünge"), (RaceEventKind.TrickLanded, "Trick-Landungen"), (RaceEventKind.Launched, "Geysir-Würfe"), (RaceEventKind.Bounce, "Abpraller"), (RaceEventKind.Splash, "ins Wasser") }.Select(k => $"{k.Item2} {rs.Average(r => r.Fun.GetValueOrDefault(k.Item1)).ToString("0.0", inv)}")));
        sb.AppendLine("Trefferarten (Ø je Rennen): " + string.Join(", ", Enum.GetValues<RaceHit>().Select(h => $"{h} {rs.Average(r => r.HitKinds.GetValueOrDefault(h)).ToString("0.0", inv)}")));
    }

    private static Result One(Func<RaceTrack> makeTrack, RaceVehicleId[] cars, uint seed, bool rubber, int laps, float skill, int humans, float humanSkill = 1f)
    {
        var sim = new RaceSimulation(makeTrack(), cars, humans, laps, seed) { RubberBand = rubber, ShotsEnabled = Shots };
        int n = cars.Length;
        var bots = Enumerable.Range(0, n).Select(i => new RaceBot((uint)(seed * 7 + i), i < humans ? humanSkill : skill)).ToArray();
        var r = new Result
        {
            Cars = cars,
            FinishTime = new float[n], Place = new int[n], Turbos = new int[n], Ready = new int[n], PerkUse = new int[n], Hits = new int[n], Used = new int[n], Got = new int[n], Stalls = new int[n], Specials = new int[n], Overtakes = new int[n], Shortcuts = new int[n],
            TopSpeedKmh = new float[n],
        };
        sim.Event += e =>
        {
            switch (e.Kind)
            {
                case RaceEventKind.Hit: r.Hits[e.Racer]++; r.HitKinds[e.Hit] = r.HitKinds.GetValueOrDefault(e.Hit) + 1; break;
                case RaceEventKind.ItemUsed: r.Used[e.Racer]++; r.ItemUsed[e.Item] = r.ItemUsed.GetValueOrDefault(e.Item) + 1; break;
                case RaceEventKind.ItemGot: r.Got[e.Racer]++; r.ItemGot[e.Item] = r.ItemGot.GetValueOrDefault(e.Item) + 1; break;
                case RaceEventKind.Stalled: r.Stalls[e.Racer]++; break;
                case RaceEventKind.SpecialFired: r.Specials[e.Racer]++; break;
                case RaceEventKind.DriftTurbo: r.Turbos[e.Racer]++; break;
                case RaceEventKind.SpecialReady: r.Ready[e.Racer]++; break;
                case RaceEventKind.PerkUsed: r.PerkUse[e.Racer]++; break;
                case RaceEventKind.Overtake: r.Overtakes[e.Racer]++; break;
                case RaceEventKind.Shortcut: r.Shortcuts[e.Racer]++; break;
                case RaceEventKind.Jump or RaceEventKind.TrickLanded or RaceEventKind.Splash or RaceEventKind.Bounce or RaceEventKind.Launched:
                    lock (r.Fun) r.Fun[e.Kind] = r.Fun.GetValueOrDefault(e.Kind) + 1;
                    break;
            }
        };
        var c = new RaceControls[n];
        var still = new float[n];
        int leader = -1;
        int maxTicks = 60 * 600;
        for (int t = 0; t < maxTicks && sim.Phase != RacePhase.Finished; t++)
        {
            for (int i = 0; i < n; i++) c[i] = bots[i].Decide(sim, i, Dt);
            sim.Step(c, Dt);
            if (sim.Phase == RacePhase.Running)
            {
                for (int i = 0; i < n; i++)
                {
                    var rc = sim.Racers[i];
                    if (!rc.Finished && rc.Velocity.Length() < 1.5f && !rc.Disabled) still[i] += Dt; else still[i] = 0f;
                    r.MaxStuck = MathF.Max(r.MaxStuck, still[i]);
                }
                int first = sim.Order[0].Index;
                if (first != leader) { if (leader >= 0) r.FirstPlaceChanges++; leader = first; }
            }
        }
        r.Finished = sim.Phase == RacePhase.Finished;
        r.RaceTime = sim.Time;
        for (int i = 0; i < n; i++)
        {
            var rc = sim.Racers[i];
            r.FinishTime[i] = rc.Finished ? rc.FinishTime : sim.Time + 60f;
            r.Place[i] = rc.Place;
        }
        var order = sim.Order.OrderBy(x => x.Place).ToArray();
        r.Gap1To2 = order.Length > 1 ? order[1].FinishTime - order[0].FinishTime : 0f;
        r.GapFirstToLast = order[^1].FinishTime - order[0].FinishTime;
        return r;
    }
}
