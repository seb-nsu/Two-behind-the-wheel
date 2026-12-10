using System.Globalization;
using System.Text;
using ZweiAmSteuer.Core.Duel;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Sim;

/// <summary>
/// Bot-Duelle (<c>--modus=duell</c>, GDD 12.1): viele Duelle Computer gegen Computer, je Paarung aller sieben Wagen und
/// mit getauschten Seiten. Misst Siegquoten, Wrack- gegen Punktsiege, Dauer, Punkte und woher sie kommen, Sabotage.
/// </summary>
public static class DuelBatch
{
    private const float Dt = 1f / 60f;

    private sealed record Result(VehicleKind A, VehicleKind B, int Winner, bool Wreck, float Time, int[] Score, int[] Kills, int[] Served,
        int[] Delivered, int[] ShotHits, int[] RamHits, int[] Steals, int[] Oil, int[] Bells, float[] HpLeft, float[] Dealt, int[] Specials);

    public static string Run(int runs)
    {
        // Jeder Wagen gegen jeden, in beiden Aufstellungen (Seite A und B), damit der Startplatz sich herausmittelt.
        var pairs = Vehicles.All.SelectMany(a => Vehicles.All.Select(b => (a, b))).ToArray();
        var all = new List<Result>();
        foreach (var (a, b) in pairs)
        {
            var batch = new Result[runs];
            Parallel.For(0, runs, i => batch[i] = Play(a, b, (uint)(500 + i * 7919)));
            all.AddRange(batch);
        }
        var inv = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        sb.AppendLine($"# Bot-Duelle ({runs} je Paarung, Computer gegen Computer)").AppendLine();
        sb.AppendLine("| Paarung (A gegen B) | Sieg A | Sieg B | Unentschieden | Wrack-Ende | Dauer | Punkte A:B |");
        sb.AppendLine("| :--- | ---: | ---: | ---: | ---: | ---: | ---: |");
        foreach (var g in all.GroupBy(r => (r.A, r.B)))
        {
            int n = g.Count();
            sb.AppendLine(string.Create(inv, $"| {Name(g.Key.A)} – {Name(g.Key.B)} | {Pct(g.Count(r => r.Winner == 0), n)} | {Pct(g.Count(r => r.Winner == 1), n)} | " +
                $"{Pct(g.Count(r => r.Winner < 0), n)} | {Pct(g.Count(r => r.Wreck), n)} | {g.Average(r => r.Time) / 60f:0.0} min | {g.Average(r => r.Score[0]):0}:{g.Average(r => r.Score[1]):0} |"));
        }
        sb.AppendLine().AppendLine("**Je Wagen über alle Paarungen** (ohne Spiegelduelle gleicher Wagen):").AppendLine();
        sb.AppendLine("| Wagen | Duelle | Siege | Niederlagen | Unentschieden | Wrack verursacht | Punkte im Mittel | Sonderwaffen |");
        sb.AppendLine("| :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |");
        foreach (var k in Vehicles.All)
        {
            var mine = all.Where(r => r.A != r.B && (r.A == k || r.B == k)).ToList();
            int n = mine.Count;
            int Side(Result r) => r.A == k ? 0 : 1;
            sb.AppendLine(string.Create(inv, $"| {Name(k)} | {n} | {Pct(mine.Count(r => r.Winner == Side(r)), n)} | {Pct(mine.Count(r => r.Winner == 1 - Side(r)), n)} | " +
                $"{Pct(mine.Count(r => r.Winner < 0), n)} | {Pct(mine.Count(r => r.Wreck && r.Winner == Side(r)), n)} | {(n == 0 ? 0 : mine.Average(r => r.Score[Side(r)])):0} | {(n == 0 ? 0 : mine.Average(r => r.Specials[Side(r)])):0.0} |"));
        }
        sb.AppendLine().AppendLine("**Woher die Punkte kommen (Mittel je Wagen und Duell):**").AppendLine();
        double Avg(Func<Result, int[]> f) => all.Average(r => (f(r)[0] + f(r)[1]) / 2.0);
        sb.AppendLine(string.Create(inv, $"- Zwerge {Avg(r => r.Kills):0.0} × {DuelSimulation.PointsKill}, Kunden {Avg(r => r.Served):0.0} × {DuelSimulation.PointsServed}, " +
            $"Lieferzonen {Avg(r => r.Delivered):0.0} × {DuelSimulation.PointsDelivered}, Schusstreffer {Avg(r => r.ShotHits):0.0}, Schaden am Gegner je {DuelSimulation.DamagePerPoint} HP 1 Punkt, " +
            $"Rammstöße {Avg(r => r.RamHits):0.0} × {DuelSimulation.PointsRamHit}, Sprit geklaut {Avg(r => r.Steals):0.0} × {DuelSimulation.PointsSteal}"));
        sb.AppendLine(string.Create(inv, $"- Sabotage: Ölspuren {Avg(r => r.Oil):0.0}, Bimmeln {Avg(r => r.Bells):0.0}; Rest-HP des Verlierers {all.Where(r => r.Winner >= 0).DefaultIfEmpty().Average(r => r == null ? 0 : r.HpLeft[1 - r.Winner]):0}, Schaden durch den Gegner je Wagen {all.Average(r => (r.Dealt[0] + r.Dealt[1]) / 2f):0} HP"));
        return sb.ToString();
    }

    private static string Name(VehicleKind k) => k switch
    {
        VehicleKind.GarbageTruck => "Müllwagen",
        VehicleKind.LawnTractor => "Traktor",
        VehicleKind.WeddingLimo => "Limousine",
        VehicleKind.PizzaScooter => "Pizza-Roller",
        VehicleKind.FireEngine => "Feuerwehr",
        VehicleKind.DrivingSchool => "Fahrschulwagen",
        _ => "Eiswagen",
    };
    private static string Pct(int k, int n) => n == 0 ? "–" : $"{100 * k / n} %";

    private static Result Play(VehicleKind a, VehicleKind b, uint seed)
    {
        var sim = new DuelSimulation(DuelFormat.OneVsOne, a, b, seed);
        sim.Cars[0].AutoFlavor = sim.Cars[1].AutoFlavor = true;
        var bots = new[] { new DuelBot(seed * 3u + 1u), new DuelBot(seed * 3u + 2u) };
        var c = new DuelControls[2];
        while (sim.Phase != DuelPhase.Finished)
        {
            c[0] = bots[0].Decide(sim, 0, Dt);
            c[1] = bots[1].Decide(sim, 1, Dt);
            sim.Step(c, Dt);
        }
        int[] Both(Func<DuelCar, int> f) => new[] { f(sim.Cars[0]), f(sim.Cars[1]) };
        return new Result(a, b, sim.Winner, sim.EndedByWreck, sim.Time - DuelSimulation.CountdownLength, Both(x => x.Score), Both(x => x.Kills),
            Both(x => x.Served), Both(x => x.Delivered), Both(x => x.ShotHits), Both(x => x.RamHits), Both(x => x.Steals), Both(x => x.OilDrops),
            Both(x => x.Bells), new[] { sim.Cars[0].Hp, sim.Cars[1].Hp }, new[] { sim.Cars[0].DamageDealt, sim.Cars[1].DamageDealt }, Both(x => x.Specials));
    }
}
