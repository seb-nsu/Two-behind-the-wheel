using System.Globalization;
using System.Numerics;
using System.Text;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Stats;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Sim;

/// <summary>
/// Bot-Simulation (Umsetzungsplan 3.16): ganze 15-Minuten-Runden ohne Godot, mit Bots auf beiden Plätzen.
/// Misst, wie viel Fahrer und Schütze zum Ergebnis beitragen und wie viel sie zu tun haben.
/// Nicht simuliert: Greifhaken, Dachsprung, Rampen und Hindernisse (liegen auf der Godot-Seite).
/// </summary>
public static class Program
{
    public static int Main(string[] args)
    {
        int runs = Arg(args, "--runs", 8);
        if (args.Contains("--modus=rennen"))
        {
            // Bot-Rennen statt Kampagnen-Runden (siehe RaceBatch).
            RaceBatch.Shots = args.Contains("--schuesse");
            var text = RaceBatch.Vergleich(runs, Arg(args, "--runden", 3), args.FirstOrDefault(a => a.StartsWith("--strecke="))?[10..]);
            Console.WriteLine(text);
            var dir = args.FirstOrDefault(a => a.StartsWith("--out="))?[6..] ?? Path.Combine(FindRepoRoot(), "tools/Simulation/out");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "bericht-rennen.md"), text);
            return 0;
        }
        if (args.Contains("--modus=duell"))
        {
            // Bot-Duelle (GDD 12.1, siehe DuelBatch).
            var text = DuelBatch.Run(runs);
            Console.WriteLine(text);
            var dir = args.FirstOrDefault(a => a.StartsWith("--out="))?[6..] ?? Path.Combine(FindRepoRoot(), "tools/Simulation/out");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "bericht-duell.md"), text);
            return 0;
        }
        string root = FindRepoRoot();
        var cards = CardFiles.Load(Path.Combine(root, "game/data/cards"));
        // --ohne-karte=id,id: diese Karten fehlen im Pool (Vergleich einzelner Karten).
        string? without = args.FirstOrDefault(a => a.StartsWith("--ohne-karte="))?[13..];
        if (without != null) cards = cards.Where(c => !without.Split(',').Contains(c.Id)).ToList();
        var scenarios = Scenario.All;
        string? only = args.FirstOrDefault(a => a.StartsWith("--only="))?[7..];
        if (only != null) scenarios = scenarios.Where(s => only.Split(',').Contains(s.Name)).ToArray();

        bool god = args.Contains("--unverwundbar");
        // --ohne-bimmel: Bots läuten die Bimmel nie (Vergleich, Spielgefühl Maßnahme 5).
        Run.ChimeEnabled = !args.Contains("--ohne-bimmel");
        // --mit-hitze: Softeis-Werfer überhitzt immer, wie bis 18.12.2026 (seitdem nur mit dem Überdruck-Ventil, Gutachten Punkt 10).
        Run.HeatAlways = args.Contains("--mit-hitze");
        // --wie-vorher: Kunden einzeln, alle Lieferstopps als Boxenstopp (Vergleich zu Paket D vom 11.12.2026) und jede
        // Kartenwahl sofort ohne Takt (Vergleich zu Punkt 17 vom 18.12.2026).
        Run.Before = args.Contains("--wie-vorher");
        // --werkstatt=N: alle vier Werkstatt-Verbesserungen auf Stufe N (Firmenzentrale, Plan 5.5).
        int workshop = Math.Clamp(Arg(args, "--werkstatt", 0), 0, ZweiAmSteuer.Core.Run.MetaProfile.MaxLevel);
        // --startpool: Karten wie bei einem neuen Profil (gesperrte Karten der Firmenzentrale fehlen).
        bool startPool = args.Contains("--startpool");
        // --biom=camping: Gegnermix des Campingplatzes (Hindernisse simuliert der Bot nicht).
        var biome = ZweiAmSteuer.Core.World.Biomes.Parse(args.FirstOrDefault(a => a.StartsWith("--biom="))?[7..]);
        // --wagen=muell|traktor|limo|pizza|feuerwehr: anderer Wagen statt Eiswagen (Fahrwerte, Schussfeld, Schützen-Aufgabe, Sonderwaffe).
        var vehicle = Vehicles.Parse(args.FirstOrDefault(a => a.StartsWith("--wagen="))?[8..]);
        // --boss-ab=SEKUNDEN: der Abschlussboss des Bioms kommt schon zu dieser Zeit (Messung Kampfdauer, z. B. mit --unverwundbar).
        Run.FinalBossAt = Arg(args, "--boss-ab", 0);
        // --zwischenboss-ab=SEKUNDEN: dasselbe für den Zwischenboss des Bioms (19.12.2026).
        Run.MidBossAt = Arg(args, "--zwischenboss-ab", 0);
        if (Run.MidBossAt > 0) Run.FinalBossAt = Run.MidBossAt;
        // --ohne-finalboss: Im Vulkan bleibt die Schlussbestellung ein normaler Schlusskunde (Vergleich zum Finalboss „Der Kunde“).
        Run.CustomerBossEnabled = !args.Contains("--ohne-finalboss");
        // --modus=zombiemeister: Solo-Fahrer (automatische Sorte) gegen den Computer-Meister (GDD 12.1); feste Bosse aus,
        // der normale Gegnerstrom läuft mit 35 %, der Meister kauft Trupps, Fallen und ab Minute 6 den Boss.
        Run.ZombieMasterMode = args.Contains("--modus=zombiemeister");
        if (Run.ZombieMasterMode) scenarios = scenarios.Where(s => s.Name == "solo-auto-sorte").ToArray();
        // --schicht=N: Schwierigkeitsstufe (Plan 7.3). Die Nachtschicht wirkt nur auf die Darstellung, Bots merken sie nicht.
        Run.Shift = ZweiAmSteuer.Core.Run.ShiftRules.Clamp(Arg(args, "--schicht", 0));
        Run.NoEvents = args.Contains("--ohne-ereignisse");
        // --build=drift|frost|haken|bimmel|explosion: Bots nehmen Karten dieser Familie bevorzugt (Gutachten 18.12.2026, Punkt 16).
        Run.BuildFocus = ParseFamily(args.FirstOrDefault(a => a.StartsWith("--build="))?[8..]);
        var results = new List<RunResult>();
        foreach (var sc in scenarios)
        {
            var batch = new RunResult[runs];
            Parallel.For(0, runs, i => batch[i] = new Run(sc, cards, (uint)(1000 + i * 7919), god, biome, workshop, vehicle, startPool).Play());
            results.AddRange(batch);
            Console.Error.WriteLine($"{sc.Name}: fertig");
            if (Run.ZombieMasterMode)
                Console.Error.WriteLine(string.Create(CultureInfo.InvariantCulture,
                    $"  Zombiemeister: Fahrer übersteht {batch.Count(r => !r.Wrecked)}/{batch.Length}, Zeit Ø {batch.Average(r => r.Seconds) / 60f:0.0} min " +
                    $"(Spanne {batch.Min(r => r.Seconds) / 60f:0.0}–{batch.Max(r => r.Seconds) / 60f:0.0}), Käufe Ø {batch.Average(r => r.MasterPurchases):0}, " +
                    $"ausgegeben Ø {batch.Average(r => r.MasterSpent):0}, verfallen Ø {batch.Average(r => r.MasterWasted):0}, Bosse gekauft Ø {batch.Average(r => r.MasterBosses):0.0}, " +
                    $"vom Meister gesetzte Gegner Ø {batch.Average(r => r.MasterSpawned):0}"));
            if (Run.FinalBossAt > 0)
            {
                var killed = batch.Where(r => r.BossKill >= 0f).ToArray();
                Console.Error.WriteLine($"  {(Run.MidBossAt > 0 ? "Zwischenboss " + CombatWorld.MidBossFor(biome) : "Abschlussboss " + CombatWorld.FinalBossFor(biome))}: besiegt {killed.Length}/{batch.Length}, " +
                    $"Dauer Ø {(killed.Length > 0 ? killed.Average(r => r.BossKill) : 0f):0} s, Treffer Zielkreise Ø {batch.Average(r => r.BossStrikeHits):0.0}, ausgewichen Ø {batch.Average(r => r.BossDodged):0.0}, Rest-HP {string.Join(" ", batch.Select(r => r.BossHpLeft.ToString("0.00")))}, Abstand {string.Join(" ", batch.Select(r => r.BossDist.ToString("0")))}, Zeit {string.Join(" ", batch.Select(r => r.BossWindow.ToString("0")))}");
            }
            if (batch.Any(r => r.EventsStarted > 0))
                Console.Error.WriteLine(string.Create(CultureInfo.InvariantCulture,
                    $"  Schichtereignisse: gestartet Ø {batch.Average(r => r.EventsStarted):0.0}, Baustellen Ø {batch.Average(r => r.RoadworksPlaced):0.0} (in den Baken Ø {batch.Average(r => r.RoadworksTime):0.0} s), " +
                    $"VIP satt {batch.Sum(r => r.VipsServed)}/verloren {batch.Sum(r => r.VipsLost)}, Feierabendwelle bedient Ø {batch.Average(r => r.RushServed):0.0}, Kühlung repariert {batch.Sum(r => r.CoolingRepairs)}"));
            var met = batch.Where(r => r.CustomerAt >= 0f).ToArray();
            if (met.Length > 0)
            {
                var fed = met.Where(r => r.CustomerSecs >= 0f).ToArray();
                Console.Error.WriteLine($"  Finalboss Der Kunde: erreicht {met.Length}/{batch.Length}, satt {fed.Length}/{met.Length}, " +
                    $"Dauer Ø {(fed.Length > 0 ? fed.Average(r => r.CustomerSecs) : 0f):0} s ({string.Join(" ", met.Select(r => r.CustomerSecs.ToString("0")))}), " +
                    $"Schmollen Ø {met.Average(r => r.CustomerSulks):0.0}, Schlingen Ø {met.Average(r => r.CustomerGobbles):0.0}, Grapscher Ø {met.Average(r => r.CustomerSnatches):0.0}, " +
                    $"Rest-HP {string.Join(" ", met.Select(r => r.CustomerHpLeft.ToString("0.00")))}, Schaden im Kampf Ø {met.Average(r => r.CustomerDamage):0}, Wrack im Kampf {met.Count(r => r.Wrecked && r.CustomerSecs < 0f)}");
            }
        }

        string report = Report.Build(results, scenarios, runs, god, workshop, vehicle);
        Console.WriteLine(report);
        // --out=ORDNER: z. B. für CI-Artefakte. Ohne Angabe der eingecheckte Referenzbericht unter tools/Simulation/out.
        string outDir = args.FirstOrDefault(a => a.StartsWith("--out="))?[6..] ?? Path.Combine(root, "tools/Simulation/out");
        Directory.CreateDirectory(outDir);
        string suffix = (Run.BuildFocus != CardFamily.None ? "-build-" + Run.BuildFocus.ToString().ToLowerInvariant() : "") + (Run.ZombieMasterMode ? "-zombiemeister" : "") + (vehicle == VehicleKind.IceCreamTruck ? "" : "-" + Vehicles.Slug(vehicle)) + (god ? "-unverwundbar" : "") + (workshop > 0 ? $"-werkstatt{workshop}" : "") + (Run.ChimeEnabled ? "" : "-ohne-bimmel") + (Run.HeatAlways ? "-mit-hitze" : "") + (Run.Before ? "-wie-vorher" : "") + (startPool ? "-startpool" : "") + (Run.Shift > 0 ? $"-schicht{(int)Run.Shift}" : "") + (Run.NoEvents ? "-ohne-ereignisse" : "");
        File.WriteAllText(Path.Combine(outDir, $"bericht{suffix}.md"), report);
        File.WriteAllText(Path.Combine(outDir, $"runs{suffix}.csv"), Report.Csv(results));
        return 0;
    }

    private static int Arg(string[] args, string name, int fallback)
    {
        var a = args.FirstOrDefault(x => x.StartsWith(name + "="));
        return a == null ? fallback : int.Parse(a[(name.Length + 1)..], CultureInfo.InvariantCulture);
    }

    private static CardFamily ParseFamily(string? s) => s switch
    {
        "drift" => CardFamily.Drift,
        "frost" or "rammen" => CardFamily.FrostRam,
        "haken" or "greifhaken" => CardFamily.Hook,
        "bimmel" => CardFamily.Chime,
        "explosion" or "explosionen" => CardFamily.Blast,
        _ => CardFamily.None,
    };

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "game/data/cards"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Repo-Wurzel nicht gefunden");
    }
}

public enum DriverBot { Smart, Circle, Idle }
public enum GunnerBot { Smart, Basic, HoldForward, Random, Idle }

/// <summary>
/// Solo-Doppelsteuerung (GDD 12): ein Mensch hält beide Sticks. Pad = heutige Belegung (Sorte auf dem Steuerkreuz,
/// dafür muss der linke Daumen vom Lenk-Stick), AutoFlavor = Sorte wechselt solo von selbst (CombatWorld.AutoFlavor, entschieden 04.12.2026).
/// </summary>
/// Relaxed = „Solo entspannt“ (11.12.2026): der Mensch fährt nur (normales Gas), der Kern-Schütze (AutoGunner) zielt mit
/// menschlicher Nachführung, Sorten automatisch.
public enum SoloMode { None, Pad, AutoFlavor, Relaxed }

public sealed record Scenario(string Name, string Label, DriverBot Driver, GunnerBot Gunner, SoloMode Solo = SoloMode.None)
{
    public static readonly Scenario[] All =
    {
        new("duo", "Beide spielen gut", DriverBot.Smart, GunnerBot.Smart),
        new("schuetze-ohne-sorten", "Schütze zielt gut, ignoriert Sorten und Kunden", DriverBot.Smart, GunnerBot.Basic),
        new("schuetze-fest", "Schütze hält Dauerfeuer nach vorn", DriverBot.Smart, GunnerBot.HoldForward),
        new("schuetze-zufall", "Schütze zielt zufällig", DriverBot.Smart, GunnerBot.Random),
        new("nur-fahrer", "Schütze tut nichts", DriverBot.Smart, GunnerBot.Idle),
        new("fahrer-kreis", "Fahrer fährt nur Kreise", DriverBot.Circle, GunnerBot.Smart),
        new("nur-schuetze", "Fahrer tut nichts", DriverBot.Idle, GunnerBot.Smart),
        new("solo", "Solo-Doppelsteuerung (heutige Belegung)", DriverBot.Smart, GunnerBot.Smart, SoloMode.Pad),
        new("solo-ohne-sorten", "Solo, ignoriert Sorten und Kunden", DriverBot.Smart, GunnerBot.Basic, SoloMode.Pad),
        new("solo-auto-sorte", "Solo mit automatischer Sorte", DriverBot.Smart, GunnerBot.Smart, SoloMode.AutoFlavor),
        new("solo-entspannt", "Solo entspannt (nur fahren, Wagen schießt selbst)", DriverBot.Smart, GunnerBot.Smart, SoloMode.Relaxed),
    };
}

public sealed class RunResult
{
    public required Scenario Scenario { get; init; }
    public uint Seed { get; init; }
    /// <summary>Messung mit --boss-ab: Sekunden bis zum Sieg über den Abschlussboss (-1 = nicht geschafft), Treffer seiner Zielkreise.</summary>
    public float BossKill = -1f;
    public int BossStrikeHits, BossDodged;
    public float BossHpLeft = -1f, BossDist, BossWindow;
    /// <summary>Finalboss „Der Kunde“: Ankunft (Rundenzeit), Kampfdauer bis satt (-1 = nicht satt), Rest-HP, Schaden am Wagen.</summary>
    public float CustomerAt = -1f, CustomerSecs = -1f, CustomerHpLeft = 1f, CustomerDamage;
    public int CustomerSulks, CustomerGobbles, CustomerSnatches;
    public float Seconds;
    public bool Wrecked;
    public int ShiftScore, BestChain, Stars, FinalPoints;
    /// <summary>Schlusslieferung im Final-Sprint: erreicht (Kunde hat gerufen), ausgeliefert, Bonus, Lieferzeit.</summary>
    public bool FinalReached, FinalDelivered;
    public int FinalBonus;
    public float FinalAt;
    /// <summary>Trophäen am Wagen (Wagen als Unikat); Würfe mit dem Haken simuliert der Bot nicht.</summary>
    public int Trophies;
    /// <summary>Trinkgeld der Runde (für die Werkstatt-Preise).</summary>
    public int Tips;
    public ZweiAmSteuer.Core.Run.TruckTrophy TrophyMask;
    public char Rank = 'D';
    /// <summary>Zombiemeister (--modus=zombiemeister): Käufe, ausgegeben, über dem Deckel verfallen, gekaufte Bosse, gesetzte Gegner.</summary>
    public int MasterPurchases, MasterBosses, MasterSpawned;
    public float MasterSpent, MasterWasted;
    /// <summary>Schichtereignisse (Gutachten 18.12.2026, Punkt 27).</summary>
    public int EventsStarted, RoadworksPlaced, VipsServed, VipsLost, RushServed, CoolingRepairs;
    public float RoadworksTime;
    public int Kills, Level, Delivered, Missed, Bosses, Specials, MortarShots, IceBallShots, Overheats, PerfectReloads, Served, Lost, FlavorSwitches;
    /// <summary>Bimmel geläutet / Bimmel-Kunden bedient / Bimmel ohne Verkauf.</summary>
    public int Chimes, ChimeServes, ChimesWasted;
    /// <summary>Müllwagen: Pressladungen, richtig / falsch sortiert, Überlauf, Ordnungsamt wegen Fehlwürfen.</summary>
    public int PressShots, Sorted, WrongSorts, Overflow, SortInspectors;
    /// <summary>Traktor: Heuballen, gemäht, Körbe geleert, Sekunden verstopft. Limousine: Sträuße, Dosenketten-Kills, bediente Gäste.</summary>
    public int HayBaleShots, MowKills, BasketsEmptied, ClogSeconds, BouquetShots, CansKills, GuestsServed, SignsPassed, SignsFailed, ConeShots, ConesKicked;
    /// <summary>Pizza-Roller: Familienpizzen, Abpraller, heiß / kalt geliefert. Feuerwehr: Schaumfluten, gelöschte Lauben, Feuer-Zwerge, Salven je Düse, Druckstöße, Düsenwechsel. Traktor: Heuballen aus dem Korb, Lieferungen.</summary>
    public int FamilyPizzaShots, FamilyPizzaHits, PizzasHot, PizzasCold, FoamShots, FiresOut, FireGnomes, WideShots, FocusedShots, Surges, NozzleSwitches, BalesPressed, MulchDeliveries;
    public float DamageTaken;
    /// <summary>Kartenwahlen der Runde (Level-up, Lieferstopp, Kiste) und davon durch Level-up (Gutachten 18.12.2026, Punkt 17).</summary>
    public int Drafts, LevelDrafts;
    /// <summary>Schaden am Wagen je Quelle (<see cref="HarmSource"/>) und ob beim Wrack gerade ein Boss lebte (Punkt 14).</summary>
    public readonly float[] HarmBy = new float[WreckAdvice.SourceCount];
    public bool BossAliveAtEnd;
    /// <summary>Evolutionen und Build-Richtung (Gutachten 18.12.2026, Punkt 16).</summary>
    public int Evolutions, ChainBlasts, Bomblets, BassWaves, RamFreezes;
    public CardFamily Family;
    public readonly int[] KillsBy = new int[RunReport.SourceCount];
    /// <summary>Eingabe-Wechsel pro Rolle (Lenkstufe, Gas/Bremse, Drift; Zielwechsel, Feuer, Mörser, Hupe).</summary>
    public int DriverActions, GunnerActions;
    /// <summary>Summe der Zielpunkt-Drehung um das Fahrzeug (rad), als Maß für Maus-/Stick-Arbeit.</summary>
    public float AimTravel;
    /// <summary>Sekunden mit einem Gegner in Schussweite / mit Dauerfeuer.</summary>
    public float TargetTime, FireTime;
    /// <summary>Schaden genommen beim Rammen, in der Lieferzone, langsam (&lt;6 m/s), sonst.</summary>
    public float LossRam, LossZone, LossSlow, LossOther;
    /// <summary>Quallen-Pfütze und Klammer-Krake: überfahren, Sekunden rutschend, abgeschüttelt, Sekunden mit Krake am Wagen.</summary>
    public int JellyBursts, OctopusShakes;
    public float SlipTime, ClingTime;

    public int DriverKills => KillsBy[(int)DamageSource.Ram] + KillsBy[(int)DamageSource.Mower] + KillsBy[(int)DamageSource.Cans];
    public int GunnerKills => KillsBy[(int)DamageSource.SoftServe] + KillsBy[(int)DamageSource.Mortar] + KillsBy[(int)DamageSource.IceBall] + KillsBy[(int)DamageSource.Press]
        + KillsBy[(int)DamageSource.HayBale] + KillsBy[(int)DamageSource.Bouquet] + KillsBy[(int)DamageSource.Pizza] + KillsBy[(int)DamageSource.Water]
        + KillsBy[(int)DamageSource.FamilyPizza] + KillsBy[(int)DamageSource.Foam];
    public int AutoKills => Kills - DriverKills - GunnerKills;
}

/// <summary>Eine Runde: verdrahtet wie <c>Main.Run.cs</c>, Kartenwahl und Sonderkarten automatisch.</summary>
public sealed class Run
{
    private const float Dt = 1f / 60f;
    private const float Arena = 150f;
    private const float GunRange = 21f;

    private readonly Scenario _sc;
    private readonly CombatWorld _combat;
    private readonly RunDirector _director = new();
    private readonly ShiftScore _shift = new();
    private int _turbos;
    private int _bonusTipsBooked;
    private bool _wasTurbo;
    private readonly CardPool _pool;
    private readonly SpecialSlot _special = new();
    private readonly ArcadeDriveModel _model;
    private readonly DriveTuning _base;
    private readonly bool _garbage, _tractor, _limo, _pizza, _fire, _school;
    private readonly DeterministicRandom _rng;
    private readonly DeterministicRandom _botRng;
    private readonly RunResult _r;
    private Vector2 _pos;
    private int _pendingCrates, _statsVersion = -1;
    private readonly DraftPacer _drafts = new();

    // Bot-Zustand
    private bool _drift;
    private int _lastSteerBucket, _lastPedal;
    private bool _lastFire, _lastSpecial;
    private float _lastAimAngle, _randomAimTimer;
    private Vector2 _randomAim;

    private readonly ZweiAmSteuer.Core.World.BiomeId _biome;
    public static int FinalBossAt;
    /// <summary>--zwischenboss-ab: misst statt des Abschlussbosses den Zwischenboss (FinalBossAt trägt dieselbe Zeit).</summary>
    public static int MidBossAt;
    public static bool CustomerBossEnabled = true;
    public static bool ZombieMasterMode;
    private readonly ZombieMaster? _zm;
    private readonly MasterBot? _zmBot;
    public static ZweiAmSteuer.Core.Run.ShiftLevel Shift;
    /// <summary>--ohne-ereignisse: Schicht ohne Schichtereignisse (Vergleich, wie die Schichten vor dem 19.12.2026 waren).</summary>
    public static bool NoEvents;
    private float _roadworksTime;
    private readonly ZweiAmSteuer.Core.Run.ShiftRules _rules = new(Shift);
    private float _bossSpawnedAt = -1f;

    public Run(Scenario sc, List<CardDefinition> cards, uint seed, bool god = false, ZweiAmSteuer.Core.World.BiomeId biome = ZweiAmSteuer.Core.World.BiomeId.Beach, int workshop = 0,
        VehicleKind vehicle = VehicleKind.IceCreamTruck, bool startPool = false)
    {
        _sc = sc;
        _biome = biome;
        _combat = new CombatWorld(seed) { GodMode = god, AutoFlavor = sc.Solo is SoloMode.AutoFlavor or SoloMode.Relaxed, Biome = biome, Vehicle = vehicle, HeatAlways = HeatAlways, PairedCustomers = !Before };
        _director.VariedStops = !Before;
        _drafts.Enabled = !Before;
        Vehicles.Apply(vehicle, _combat.Stats);
        _combat.Resources.SetMaxHp(_combat.Stats[StatId.MaxHp]);
        _garbage = vehicle == VehicleKind.GarbageTruck;
        _tractor = vehicle == VehicleKind.LawnTractor;
        _limo = vehicle == VehicleKind.WeddingLimo;
        _pizza = vehicle == VehicleKind.PizzaScooter;
        _fire = vehicle == VehicleKind.FireEngine;
        _school = vehicle == VehicleKind.DrivingSchool;
        _base = Vehicles.Tuning(vehicle);
        _model = new ArcadeDriveModel(_base);
        _pool = new CardPool(cards);
        // Bimmel-Karten nur mit Bimmel (wie im Spiel, Main.Onboarding).
        var excluded = (startPool ? MetaProfile.LockedAtStart : Array.Empty<string>())
            .Concat(cards.Where(c => c.NeedsChime && (vehicle != VehicleKind.IceCreamTruck || !ChimeEnabled)).Select(c => c.Id))
            // Den Greifhaken simulieren die Bots nicht: seine Karten wären für sie tote Karten im Angebot.
            .Concat(cards.Where(c => c.Family == CardFamily.Hook).Select(c => c.Id));
        _pool.Exclude(excluded);
        _rng = new DeterministicRandom(seed ^ 0xA5A5u);
        _botRng = new DeterministicRandom(seed ^ 0x5A5Au);
        _r = new RunResult { Scenario = sc, Seed = seed };
        _combat.ArenaHalfExtent = Arena;
        _director.Avoid = p => ZweiAmSteuer.Core.World.Biomes.IsWater(biome, p);
        _combat.ScatterFuelCanisters(25);

        _combat.Resources.LevelUp += _ => { _drafts.Add(); _r.LevelDrafts++; };
        _combat.CratePicked += () => _pendingCrates++;
        if (ZombieMasterMode)
        {
            _zm = new ZombieMaster();
            _zmBot = new MasterBot(seed ^ 0x2EEu);
            _combat.AmbientSpawnFactor = ZombieMaster.AmbientSpawnFactor;
        }
        _director.BossDue += n => { if (_zm == null) _combat.SpawnBoss(n, Snap(0f)); };
        _director.StopCompleted += _ =>
        {
            _combat.Resources.Refuel();
            _combat.Resources.Repair(_rules.RepairFor(_director.Reward));
            _combat.Report.Delivered++;
            _combat.AddSpecialCharge(CombatWorld.SpecialChargePerDelivery);
            _drafts.Add(ShiftRules.DraftsFor(_director.Reward));
        };
        _director.StopMissed += _ =>
        {
            _combat.Report.Missed++;
            _combat.SpawnInspector(Snap(0f));
        };
        _director.FinalOpened += () => _combat.Rush = CombatWorld.FinalRush;
        _director.FinalDelivered += t => { _shift.DeliverFinal(t); _combat.Rush = 1f; };
        _director.FinalMissed += () => _combat.Rush = 1f;
        // Finalboss „Der Kunde“ (Vulkan) wie im Spiel (Main.Customer.cs).
        _director.FinalOpened += () => _director.CustomerBoss = CustomerBossEnabled && !ZombieMasterMode && CombatWorld.HasCustomerBoss(biome);
        _director.CustomerArrived += () =>
        {
            var away = _director.FinalPos - _pos;
            if (away.LengthSquared() < 0.01f) away = _model.Forward;
            if (!_combat.SpawnCustomer(Snap(0f), _director.FinalPos + Vector2.Normalize(away) * 16f)) _director.SatisfyCustomer();
            _r.CustomerAt = _director.Time;
            _customerDamageAt = _combat.Report.DamageTaken;
        };
        _combat.CustomerSatisfied += () =>
        {
            _r.CustomerSecs = _director.Time - _r.CustomerAt;
            _director.SatisfyCustomer();
        };
        _special.Fired += _ => _r.Specials++;
        _shift.PickGoals(new DeterministicRandom(seed ^ 0xA11CEu));
        // Trinkgeld wie im Spiel (Main.Run.cs, Main.Shift.cs), für die Schätzung „Trinkgeld je Runde“ der Werkstatt.
        _combat.CustomerServed += tips => _director.Tips += tips;
        _combat.SignPassed += tips => _director.Tips += tips;
        _shift.GoalCompleted += _ => _director.Tips += ShiftScore.TipsPerStar;
        if (workshop > 0)
        {
            var profile = new MetaProfile { Tips = 100000 };
            foreach (var u in MetaProfile.All) for (int l = 0; l < workshop; l++) profile.TryBuy(u);
            profile.Apply(_combat.Stats);
            _combat.Resources.SetMaxHp(_combat.Stats[StatId.MaxHp]);
            _shift.WindowBonus = profile.CoolingBonus;
        }
        _rules.Apply(_combat);
        if (NoEvents) _combat.EventPlan = ShiftEventPlan.Empty;
    }

    private VehicleSnapshot Snap(float throttle) =>
        new(_pos, _model.Heading, _model.Velocity, _model.RamWidth, _model.IsDrifting, false, false, throttle, _model.IsTurbo);

    public RunResult Play()
    {
        while (!_director.Finished && (_director.Time < RunDirector.RunLength + RunDirector.OvertimeLength + 1f || _director.CustomerBossActive))
        {
            _drafts.Tick(Dt);
            Draft();
            ApplyStats();
            bool reserve = _combat.Resources.IsReserve;
            _model.ExternalSpeedMultiplier = (reserve ? 0.5f : 1f) * _combat.ClingSpeedFactor * _combat.TrapSpeedFactor(_pos);
            _model.ExternalGripMultiplier = _combat.VehicleGripFactor(_pos) * _combat.TrapGripFactor(_pos);
            if (_combat.Hazards.Contains(_pos, HazardKind.Roadworks)) _roadworksTime += Dt;
            _model.DriftTurboEnabled = !reserve;

            var drive = DriverControls();
            _model.Step(drive, Dt);
            _pos += _model.Velocity * Dt;
            ClampToArena();

            var (aim, fire, mortar, flavor) = GunnerControls();
            var snap = Snap(drive.Throttle);
            _combat.RouteGoal = _director.RouteGoal;
            float hpBefore = _combat.Resources.Hp;
            _combat.Tick(snap, aim, fire, Dt, mortar, flavor);
            if (_zm != null && _zmBot != null)
            {
                _zm.Advance(Dt);
                _zmBot.Tick(_zm, _pos, _model.Velocity, Dt);
                _zm.RewardDamage(_combat.Report.DamageTaken);
                foreach (var p in _zm.Pending) _combat.ExecuteMasterOrder(p, snap);
                _zm.Pending.Clear();
            }
            float lost = hpBefore - _combat.Resources.Hp;
            if (lost > 0f)
            {
                if (_combat.RamHitsThisTick > 0) _r.LossRam += lost;
                else if (_director.InsideZone || _director.InsideFinal) _r.LossZone += lost;
                else if (_model.Speed < 6f) _r.LossSlow += lost;
                else _r.LossOther += lost;
            }
            if (_combat.VehiclePush != Vector2.Zero) _model.Velocity += _combat.VehiclePush * Dt * 6f;
            if (_combat.VehicleKick != Vector2.Zero) _model.Velocity += _combat.VehicleKick;
            if (_combat.VehicleGripFactor(_pos) < 1f) _r.SlipTime += Dt;
            if (_combat.ClingCount > 0) _r.ClingTime += Dt;
            Horn();
            Chime();
            _special.Tick(Dt, _combat.Stats, _combat, _pos);
            _combat.Blasts.Clear();
            _director.Tick(Dt, _pos, _rng, _combat.ArenaHalfExtent);
            if (_model.IsTurbo && !_wasTurbo) _turbos++;
            _wasTurbo = _model.IsTurbo;
            _shift.MeltFactor = _combat.ChainMeltFactor;
            _shift.Tick(Dt, new ShiftSignals
            {
                Served = _combat.Report.OrdersServed, RamKills = _combat.Report.KillsBy(DamageSource.Ram), DriftTurbos = _turbos,
                Delivered = _combat.Report.Delivered, Bosses = _combat.BossesDefeated, DamageTaken = _combat.Report.DamageTaken,
                ChimeServes = _combat.Report.ChimeServes,
            });
            if (_shift.BonusTips > _bonusTipsBooked) { _director.Tips += _shift.BonusTips - _bonusTipsBooked; _bonusTipsBooked = _shift.BonusTips; }
            _combat.Report.Seconds += Dt;
            if (FinalBossAt > 0) MeasureFinalBoss();
            if (_director.CustomerBossActive) MeasureCustomer();
            if (fire) _r.FireTime += Dt;
            if (_combat.Resources.IsWrecked) { _r.Wrecked = true; break; }
        }
        Finish();
        return _r;
    }

    private float _customerDamageAt;

    private void MeasureCustomer()
    {
        foreach (var e in _combat.Enemies.Items)
            if (e.Type == EnemyArchetype.Customer) _r.CustomerHpLeft = e.Hp / e.MaxHp;
        _r.CustomerSulks = _combat.CustomerSulks;
        _r.CustomerGobbles = _combat.CustomerGobbles;
        _r.CustomerSnatches = _combat.CustomerSnatches;
        _r.CustomerDamage = _combat.Report.DamageTaken - _customerDamageAt;
    }

    private void MeasureFinalBoss()
    {
        if (_bossSpawnedAt < 0f)
        {
            if (_director.Time < FinalBossAt) return;
            if (MidBossAt > 0) _combat.SpawnBoss(1, Snap(0f));
            else _combat.SpawnFinalBoss(CombatWorld.FinalBossFor(_biome), Snap(0f));
            _bossSpawnedAt = _director.Time;
            return;
        }
        if (_r.BossKill >= 0f) return;
        _r.BossWindow = _director.Time - _bossSpawnedAt;
        _r.BossStrikeHits = _combat.BossStrikeHits;
        _r.BossDodged = _combat.BossStrikesDodged;
        var type = MidBossAt > 0 ? CombatWorld.MidBossFor(_biome) : CombatWorld.FinalBossFor(_biome);
        foreach (var e in _combat.Enemies.Items) if (e.Type == type) { _r.BossHpLeft = e.Hp / e.MaxHp; _r.BossDist = Vector2.Distance(e.Pos, _pos); }
        if (!_combat.Enemies.Items.ToArray().Any(e => e.Type == type && e.Hp > 0f)) _r.BossKill = _director.Time - _bossSpawnedAt;
    }

    private void ClampToArena()
    {
        var v = _model.Velocity;
        if (MathF.Abs(_pos.X) > Arena) { _pos.X = Math.Clamp(_pos.X, -Arena, Arena); v.X = 0f; }
        if (MathF.Abs(_pos.Y) > Arena) { _pos.Y = Math.Clamp(_pos.Y, -Arena, Arena); v.Y = 0f; }
        _model.Velocity = v;
    }

    private void ApplyStats()
    {
        var st = _combat.Stats;
        if (st.Version == _statsVersion) return;
        _statsVersion = st.Version;
        var b = _base;
        float speed = st[StatId.MoveSpeed], brake = st[StatId.BrakePower];
        _model.Tuning = b with
        {
            MaxSpeed = b.MaxSpeed * speed,
            MaxReverseSpeed = b.MaxReverseSpeed * Math.Min(1f, speed),
            Acceleration = b.Acceleration * Math.Max(1f, speed),
            BrakeDeceleration = b.BrakeDeceleration * brake,
            TurboDuration = b.TurboDuration * st[StatId.TurboDuration],
        };
    }

    /// <summary>Kartenwahl sofort (das Spiel läuft beim Draft mit 10 % Tempo, das lassen wir weg).</summary>
    private void Draft()
    {
        while (_pendingCrates > 0)
        {
            _pendingCrates--;
            var crate = _pool.EvolutionCrateOffer();
            if (crate.Length > 0) _pool.TakeToMax(crate[0], _combat.Stats);
            else _drafts.Add();
        }
        // Takt der Kartenwahl wie im Spiel (Gutachten 18.12.2026, Punkt 17): höchstens eine Wahl je DraftPacer.MinGap,
        // gesammelte Aufwertungen werden zur Doppel-Aufwertung. Ohne Takt (--wie-vorher) jede sofort.
        while (_drafts.Ready)
        {
            int times = _drafts.Take();
            var offer = _pool.DrawOffer(_rng);
            if (offer.Length == 0) return;
            _r.Drafts++;
            int pick = PickCard(offer);
            var card = _pool[pick];
            int n = DraftPacer.Times(card, _pool.TakenCount(pick), times);
            _drafts.Refund(times - n);
            for (int k = 0; k < n; k++) _pool.Take(pick, _combat.Stats);
            if (card.Kind == CardKind.Special) _special.Load(pick, card.Special);
            if (_drafts.Enabled) break;
        }
    }

    /// <summary>Familie, die die Bots bevorzugen (<c>--build=</c>); None = zufällig wie bisher.</summary>
    public static CardFamily BuildFocus;

    /// <summary>Evolution vor allem, Sonderkarte nur bei leerem Slot, sonst zufällig (mit --build bevorzugt aus der Familie).</summary>
    private int PickCard(int[] offer)
    {
        foreach (int i in offer) if (_pool[i].Kind == CardKind.Evolution) return i;
        var choices = offer.Where(i => _pool[i].Kind != CardKind.Special || _special.CardIndex < 0).ToArray();
        if (choices.Length == 0) choices = offer;
        if (BuildFocus != CardFamily.None)
        {
            // Zuerst Familienkarten, dann die Waffen, die eine Familien-Evolution braucht (Stufen), sonst zufällig.
            var family = choices.Where(i => _pool[i].Family == BuildFocus).ToArray();
            if (family.Length == 0) family = choices.Where(i => _pool.EvolutionFor(i) is int e && e >= 0 && _pool[e].Family == BuildFocus).ToArray();
            if (family.Length > 0) choices = family;
        }
        return choices[(int)(_botRng.NextFloat() * choices.Length) % choices.Length];
    }

    /// <summary>Für den Vergleich mit/ohne Bimmel (--ohne-bimmel).</summary>
    public static bool ChimeEnabled = true;
    public static bool HeatAlways;
    public static bool Before;

    /// <summary>
    /// Bimmel (Spielgefühl Maßnahme 5): läuten, wenn ein Kunde weiter weg wartet oder kaum Kundschaft da ist,
    /// aber nicht mit wenig HP (die Melodie lockt auch Gegner). Bimmeln kann im Duo jeder; gezählt als Fahrer-Aktion.
    /// </summary>
    private void Chime()
    {
        if (_sc.Gunner != GunnerBot.Smart) return;
        // Finalboss schmollt: Bimmel (Eiswagen) bzw. Hupe (andere Wagen) bringt ihn zum Schlingen.
        if (Sulking() is { } sulk && Vector2.Distance(sulk, _pos) < CombatWorld.ChimeRadius - 5f)
        {
            if (!_combat.HasChime ? _combat.Honk(_pos) : ChimeEnabled && _combat.ChimeReady && _combat.Chime(_pos) == ChimeResult.Rung)
                _r.DriverActions++;
            return;
        }
        if (!ChimeEnabled || !_combat.ChimeReady) return;
        if (_combat.Resources.Hp < _combat.Resources.MaxHp * 0.35f) return;
        bool far = false;
        foreach (var c in _combat.Customers.Items)
            if (c.State == CustomerState.Waiting && Vector2.Distance(c.Pos, _pos) is > 14f and < CombatWorld.ChimeRadius) far = true;
        if (!far && _combat.Customers.Waiting > 0) return;
        _combat.Chime(_pos);
        _r.DriverActions++;
    }

    private void Horn()
    {
        if (_special.CardIndex < 0 || _special.Loaded == SpecialEffect.GhostTow) return;
        int near = CountEnemies(_pos, 12f);
        bool want = near >= 25 || _combat.Resources.Hp < _combat.Resources.MaxHp * 0.3f || _combat.Enemies.Items.ToArray().Any(e => e.Boss || e.Inspector);
        // Pannendienst lohnt nur mit Schaden.
        if (_special.Loaded == SpecialEffect.PitCrew) want = _combat.Resources.Hp < _combat.Resources.MaxHp * 0.45f;
        if (!want) return;
        // Beide drücken (im Spiel innerhalb von 0,35 s); je ein Druck pro Spieler.
        _special.Press(0, true, _combat.Stats, _combat, _pos);
        _r.DriverActions++;
        _r.GunnerActions++;
    }

    // ----------------------------------------------------------------- Fahrer

    private DriverControls DriverControls()
    {
        DriverControls c = _sc.Driver switch
        {
            DriverBot.Idle => default,
            DriverBot.Circle => new DriverControls(0.6f, 1f, 0f, false, false),
            _ => SmartDriver(),
        };
        // Fahrschulwagen: der Fahrer-Bot befolgt das hochgehaltene Schild (bester Fall, Menschen verpassen auch mal eins).
        if (_school && _sc.Driver != DriverBot.Idle && _combat.SignPhase == SignPhase.Shown)
            c = _combat.Sign switch
            {
                DrivingSign.Left => c with { Steer = -1f, Throttle = 1f, Brake = 0f },
                DrivingSign.Right or DrivingSign.Fork => c with { Steer = 1f, Throttle = 1f, Brake = 0f },
                DrivingSign.Stop => c with { Throttle = 0f, Brake = _model.ForwardSpeed > 0.5f ? 1f : 0f },
                _ => c,
            };
        if (_sc.Solo is SoloMode.Pad or SoloMode.AutoFlavor)
        {
            // Auto-Gas: Solo gibt es nur den linken Trigger (lupfen, dann bremsen), kein dosiertes Gas.
            if (c.Brake > ControlInterpreter.AutoThrottleDeadZone)
            {
                var (throttle, brake) = ControlInterpreter.AutoThrottle(ControlInterpreter.AutoThrottleLiftZone + c.Brake * (1f - ControlInterpreter.AutoThrottleLiftZone));
                c = c with { Throttle = throttle, Brake = brake };
            }
            else c = c with { Throttle = 1f };
            // Linker Daumen auf dem Steuerkreuz (Sortenwechsel): kein Lenken in dieser Zeit.
            if (_thumbOff > 0f) { _thumbOff -= Dt; c = c with { Steer = 0f }; }
        }
        int bucket = (int)MathF.Round(c.Steer * 2f);
        int pedal = c.Brake > 0.05f ? -1 : c.Throttle > 0.05f ? 1 : 0;
        if (bucket != _lastSteerBucket) _r.DriverActions++;
        if (pedal != _lastPedal) _r.DriverActions++;
        if (c.Drift != _drift) _r.DriverActions++;
        _lastSteerBucket = bucket;
        _lastPedal = pedal;
        _drift = c.Drift;
        return c;
    }

    private DriverControls SmartDriver()
    {
        Vector2 target = AroundLava(DriverTarget(out bool careful));
        Vector2 to = target - _pos;
        float want = ArcadeDriveModel.AngleOf(to.LengthSquared() > 1e-4f ? to : _model.Forward);
        float diff = FiringArc.Wrap(want - _model.Heading);
        // Positiver Gierwinkel dreht nach links, positives Lenken nach rechts.
        float steer = Math.Clamp(-diff * 2.2f, -1f, 1f);
        float speed = _model.ForwardSpeed;
        bool drift = MathF.Abs(diff) > 0.7f && speed > _model.Tuning.DriftMinSpeed;
        if (_drift && MathF.Abs(diff) > 0.25f && speed > _model.Tuning.DriftMinSpeed * 0.6f) drift = true;
        // Von der Hafenkrake gepackt: mit vollem Einschlag driften, bis sie loslässt.
        if (Grabbed()) return new DriverControls(_grabSteer, 1f, 0f, true, false);
        float brake = careful && to.Length() < 6f && speed > 6f ? 1f : 0f;
        return new DriverControls(steer, brake > 0f ? 0f : 1f, brake, drift, false);
    }

    /// <summary>Wohin fährt der Fahrer: Lieferzone, Benzin, Boss-Rücken, sonst in den dichtesten Pulk (oder weg, wenn kaputt).</summary>
    private Vector2 DriverTarget(out bool careful)
    {
        careful = false;
        var res = _combat.Resources;
        if (MathF.Abs(_pos.X) > Arena - 15f || MathF.Abs(_pos.Y) > Arena - 15f) return Vector2.Zero;

        if (_director.Phase == StopPhase.Open)
        {
            Vector2 toZone = _director.ZonePos - _pos;
            if (toZone.Length() > _director.ZoneRadiusNow - 2f || _director.Kind == StopKind.DriveThru) { careful = true; return _director.ZonePos; }
            // In der Zone kreisen statt stehen (der Pulk kommt nach).
            Vector2 tangent = new(-toZone.Y, toZone.X);
            return _director.ZonePos + Vector2.Normalize(tangent + new Vector2(1e-3f)) * 5f;
        }
        // Schlusskunde: direkt hin (Bots lassen den zweiten Boss links liegen), dort kreisen.
        if (_director.Final == FinalPhase.Open)
        {
            Vector2 toFinal = _director.FinalPos - _pos;
            if (toFinal.Length() > RunDirector.FinalZoneRadius - 3f) { careful = true; return _director.FinalPos; }
            Vector2 tangent = new(-toFinal.Y, toFinal.X);
            return _director.FinalPos + Vector2.Normalize(tangent + new Vector2(1e-3f)) * 6f;
        }
        // Zwischenboss mit Ablauf (Beute, Ladestation, Scheinwerfer) geht vor Kunden; Zielkreisen weicht er trotzdem aus.
        if (MidBossTarget(out bool park) is { } mid && !InStrike()) { careful = park; return mid; }
        // Kunden: den Schützen in Wurfweite bringen.
        if (res.Fuel >= 0.25f)
        {
            float bestC = 55f;
            Vector2? customer = null;
            foreach (var c in _combat.Customers.Items)
            {
                if (c.State != CustomerState.Waiting) continue;
                float d = Vector2.Distance(c.Pos, _pos);
                if (d < bestC) { bestC = d; customer = c.Pos; }
            }
            // Müllwagen: Schussfeld nur vorn, also mit der Nase auf den Anwohner zu.
            // Limousine: wirft nur nach hinten, also dicht vorbei und weiter.
            // Pizza-Roller: wirft nur nach rechts, also dicht vorbei. Feuerwehr: Strahl vorn, auf Spritzweite heran.
            if (customer is { } cp && bestC > (_garbage ? 6f : _limo || _pizza ? 4f : _fire ? 12f : 14f)) return cp;
        }
        if (res.Fuel < 0.25f)
        {
            int f = NearestDrop(DropKind.Fuel, 120f);
            if (f >= 0) return _combat.Drops.Items[f].Pos;
        }

        // Zielkreise der Abschlussbosse: raus aus dem Kreis, quer zur Fahrtrichtung.
        foreach (var st in _combat.Strikes)
        {
            Vector2 away = _pos - st.Pos;
            if (away.Length() > st.Radius + 3f) continue;
            Vector2 side = new(-_model.Forward.Y, _model.Forward.X);
            if (Vector2.Dot(side, away) < 0f) side = -side;
            return _pos + (side + _model.Forward * 0.5f) * 20f;
        }

        if (KiteCustomer() is { } kite) { careful = true; return kite; }

        var enemies = _combat.Enemies.Items;
        for (int i = 0; i < enemies.Length; i++)
        {
            if (!enemies[i].Boss || enemies[i].CrabBoss) continue;
            // Abschlussboss: nur rammen, wenn er gerade verwundbar ist, sonst Pulks räumen und der Schütze arbeitet.
            if (Vector2.Distance(enemies[i].Pos, _pos) < 60f && BossOpen(enemies[i])) return enemies[i].Pos;
        }
        for (int i = 0; i < enemies.Length; i++)
        {
            if (!enemies[i].CrabBoss || Vector2.Distance(enemies[i].Pos, _pos) > 40f) continue;
            // Boss: von hinten angreifen (GDD 10.3), im Bogen um die Schere herum.
            var e = enemies[i];
            Vector2 back = e.Pos - e.Forward * 7f;
            Vector2 side = new(-e.Forward.Y, e.Forward.X);
            bool infront = Vector2.Dot(_pos - e.Pos, e.Forward) > 0f;
            return infront ? e.Pos + side * 12f * MathF.Sign(Vector2.Dot(_pos - e.Pos, side) + 0.01f) : back;
        }

        // Müllwagen: rammt Kleingegner mit einem Stoß und füttert so das Band; er sucht Pulks.
        // Traktor: mäht Kleingegner und füllt so den Korb; sucht ebenfalls Pulks.
        return Steer(rammingAllowed: _model.IsTurbo || _garbage);
    }

    private static bool BossOpen(in Enemy e) => e.Move is BossMove.Grounded or BossMove.Overheated or BossMove.Gagging
        or BossMove.Exposed or BossMove.Guarded or BossMove.Cooled or BossMove.Up or BossMove.Gobbling or BossMove.Tripped
        or BossMove.Stumbled or BossMove.Feasting or BossMove.Drained or BossMove.Tangled or BossMove.Banished;

    /// <summary>
    /// Zwischenbosse (19.12.2026) wie ein Mensch: dem Waschbären mit Beute hinterher, beim Mähroboter auf dem Weg zur
    /// Station die Station besetzen, das Gespenst mit der Nase anfahren (Scheinwerfer). Zielkreise weicht der Bot vorher aus.
    /// </summary>
    private bool InStrike()
    {
        foreach (var st in _combat.Strikes) if (Vector2.Distance(_pos, st.Pos) <= st.Radius + 3f) return true;
        return false;
    }

    private Vector2? MidBossTarget(out bool park)
    {
        park = false;
        foreach (var e in _combat.Enemies.Items)
        {
            if (Vector2.Distance(e.Pos, _pos) > 70f) continue;
            switch (e.Type)
            {
                case EnemyArchetype.Raccoon when e.Move == BossMove.Fleeing:
                    return e.Pos;
                case EnemyArchetype.Mower when e.Move is BossMove.Homing or BossMove.Docked or BossMove.Drained:
                    // Auf der Station parken (bremsen statt durchfahren), solange er heim will, lädt oder leer daliegt.
                    park = true;
                    foreach (var h in _combat.Hazards.Items) if (h.Kind == HazardKind.Dock) return h.Pos;
                    break;
                case EnemyArchetype.Ghost when e.Move is BossMove.Haunting or BossMove.Vanishing:
                    return e.Pos;
            }
        }
        return null;
    }

    private Vector2? Sulking()
    {
        foreach (var e in _combat.Enemies.Items)
            if (e.Type == EnemyArchetype.Customer && e.Move == BossMove.Sulking) return e.Pos;
        return null;
    }

    /// <summary>Der Kunde verfolgt: Abstand halten und im Kreis um ihn fahren, damit der Schütze füttern kann.</summary>
    private Vector2? KiteCustomer()
    {
        foreach (var e in _combat.Enemies.Items)
        {
            if (e.Type != EnemyArchetype.Customer || e.Move is not (BossMove.Chasing or BossMove.Snatching or BossMove.Arriving or BossMove.Sulking)) continue;
            Vector2 from = _pos - e.Pos;
            float d = from.Length();
            if (d > 45f) return e.Pos;
            Vector2 radial = d > 0.5f ? from / d : _model.Forward;
            Vector2 tangent = new(-radial.Y, radial.X);
            if (Vector2.Dot(tangent, _model.Forward) < 0f) tangent = -tangent;
            float want = e.Move == BossMove.Sulking ? 26f : 20f;
            return e.Pos + radial * want + tangent * 14f;
        }
        return null;
    }

    private float _grabSteer = 1f;

    private Vector2? HotMascot()
    {
        foreach (var e in _combat.Enemies.Items)
            if (e.Type == EnemyArchetype.MagmaMascot && e.Move != BossMove.Cooled && e.Gauge > 0.5f
                && Vector2.Distance(e.Pos, _pos) < CombatWorld.IceBallRange) return e.Pos;
        return null;
    }

    private bool Grabbed()
    {
        foreach (var e in _combat.Enemies.Items)
            if (e.Type == EnemyArchetype.Kraken && e.Move == BossMove.Grabbing) return true;
        _grabSteer = -_grabSteer;
        return false;
    }

    /// <summary>
    /// Vulkan-Freizeitpark: Ein Mensch fährt nicht in die Lava, sondern drumherum oder über Brücke und Damm. Führt der
    /// Weg zum Ziel in den nächsten 14 m durch Lava, nimmt der Bot die freie Richtung, die dem Ziel am nächsten liegt.
    /// </summary>
    private Vector2 AroundLava(Vector2 target)
    {
        if (_biome != ZweiAmSteuer.Core.World.BiomeId.Volcano) return target;
        Vector2 to = target - _pos;
        if (to.LengthSquared() < 1e-4f) return target;
        Vector2 dir = Vector2.Normalize(to);
        if (LavaFree(dir)) return target;
        float bestScore = float.MinValue;
        Vector2 best = dir;
        for (int k = 0; k < 24; k++)
        {
            Vector2 d = ArcadeDriveModel.DirectionOf(k * MathF.Tau / 24f);
            if (!LavaFree(d)) continue;
            float score = Vector2.Dot(d, dir) - 0.3f * MathF.Abs(FiringArc.Wrap(ArcadeDriveModel.AngleOf(d) - _model.Heading));
            if (score > bestScore) { bestScore = score; best = d; }
        }
        return _pos + best * 20f;
    }

    private bool LavaFree(Vector2 dir)
    {
        for (float t = 3f; t <= 14f; t += 2.75f)
            if (ZweiAmSteuer.Core.World.VolcanoLayout.InLava(_pos + dir * t)) return false;
        return true;
    }

    /// <summary>
    /// Wie ein Mensch: 16 Richtungen prüfen, wie viele Zwerge im Fahrschlauch (6 m breit, 22 m lang) stehen.
    /// Normal fährt der Fahrer durch Lücken (ein Zwerg überlebt einen Stoß bei 16 m/s und schlägt zurück),
    /// mit Turbo oder im Drift sucht er dagegen kleine Pulks zum Abräumen.
    /// </summary>
    private Vector2 Steer(bool rammingAllowed)
    {
        var enemies = _combat.Enemies.Items;
        float bestScore = float.MinValue;
        Vector2 bestDir = _model.Forward;
        for (int k = 0; k < 16; k++)
        {
            float a = _model.Heading + (k - 8) * MathF.Tau / 16f;
            Vector2 dir = ArcadeDriveModel.DirectionOf(a);
            Vector2 right = new(-dir.Y, dir.X);
            int inLane = 0, tough = 0;
            foreach (var e in enemies)
            {
                Vector2 d = e.Pos - _pos;
                float f = Vector2.Dot(d, dir);
                if (f < 0f || f > 22f || MathF.Abs(Vector2.Dot(d, right)) > 3f + e.Radius) continue;
                if (e.Aloft || e.Hidden || e.Clinging) continue; // Möwe in der Luft, Maulwurf unter der Erde, Krake am Wagen: nichts zu rammen
                // Meiden wie einen Elite: Böller-Zwerg (explodiert), Krabbe von vorn (Panzer), sprintender Rettungsschwimmer.
                // Quallen-Pfütze umfahren wie ein Mensch, der das Glibbern einmal erlebt hat.
                bool avoid = e.Elite || e.Type is EnemyArchetype.Kamikaze or EnemyArchetype.Jelly || EnemyField.HitsArmor(e, _pos)
                    || (e.Type == EnemyArchetype.Lifeguard && e.State == EnemyState.Attack);
                if (avoid) tough++; else inLane++;
            }
            float turn = MathF.Abs(FiringArc.Wrap(a - _model.Heading));
            float score = (rammingAllowed ? Math.Min(inLane, 12) * 2f : -inLane * 3f) - tough * 15f;
            score -= turn * 2.5f;
            // Weg von der Bande, Richtung Mitte.
            Vector2 ahead = _pos + dir * 30f;
            float edge = MathF.Max(MathF.Abs(ahead.X), MathF.Abs(ahead.Y)) - (Arena - 30f);
            if (edge > 0f) score -= edge * 1.5f;
            if (_biome == ZweiAmSteuer.Core.World.BiomeId.Volcano && !LavaFree(dir)) score -= 60f;
            if (score > bestScore) { bestScore = score; bestDir = dir; }
        }
        return _pos + bestDir * 20f;
    }

    // ----------------------------------------------------------------- Schütze

    private (Vector2 aim, bool fire, bool mortar, bool flavor) GunnerControls()
    {
        Vector2 aim;
        bool fire, mortar = false, flavor = false;
        switch (_sc.Gunner)
        {
            case GunnerBot.Idle:
                aim = _pos + _model.Forward * 10f;
                fire = false;
                break;
            case GunnerBot.HoldForward:
                aim = _pos + _model.Forward * 10f;
                fire = true;
                break;
            case GunnerBot.Random:
                _randomAimTimer -= Dt;
                if (_randomAimTimer <= 0f)
                {
                    _randomAimTimer = 1.5f;
                    float a = _botRng.Range(0f, MathF.Tau);
                    _randomAim = new Vector2(MathF.Cos(a), MathF.Sin(a)) * 10f;
                }
                aim = _pos + _randomAim;
                fire = true;
                break;
            default:
                (aim, fire, mortar, flavor) = SmartGunner(_sc.Gunner == GunnerBot.Smart);
                break;
        }
        if (_sc.Solo == SoloMode.Relaxed) (aim, flavor) = (_gunner.Smooth(aim, _pos, Dt), false);
        else if (_sc.Solo != SoloMode.None) (aim, flavor) = SoloLimits(aim, flavor);

        if (NearestEnemy(GunRange) >= 0) _r.TargetTime += Dt;
        Vector2 rel = aim - _pos;
        float angle = MathF.Atan2(rel.Y, rel.X);
        _r.AimTravel += MathF.Abs(FiringArc.Wrap(angle - _lastAimAngle));
        _lastAimAngle = angle;
        if (fire != _lastFire) _r.GunnerActions++;
        if (mortar && !_lastSpecial) _r.GunnerActions++;
        _lastFire = fire;
        _lastSpecial = mortar;
        if (flavor && !_lastFlavorBtn) _r.GunnerActions++;
        _lastFlavorBtn = flavor;
        return (aim, fire, mortar, flavor);
    }

    private bool _lastFlavorBtn;

    // Solo: geteilte Aufmerksamkeit. Annahmen (nicht gemessen, siehe docs/SOLO-PRUEFUNG.md):
    // der rechte Stick dreht höchstens 300 °/s, ein neues Ziel wird erst nach 0,35 s angenommen,
    // ein Druck aufs Steuerkreuz nimmt den linken Daumen 0,3 s vom Lenk-Stick.
    private const float SoloAimTurnRate = 300f * MathF.PI / 180f;
    private const float SoloRetargetDelay = 0.35f;
    private const float SoloThumbOffSeconds = 0.3f;
    private float _thumbOff, _soloAimAngle, _soloRetarget;
    private Vector2 _soloAimTarget;

    private (Vector2 aim, bool flavor) SoloLimits(Vector2 aim, bool flavor)
    {
        // Neues Ziel erst nach Reaktionszeit übernehmen.
        _soloRetarget -= Dt;
        if (Vector2.Distance(aim, _soloAimTarget) > 4f)
        {
            if (_soloRetarget <= 0f) { _soloAimTarget = aim; _soloRetarget = SoloRetargetDelay; }
        }
        else _soloAimTarget = aim;
        Vector2 rel = _soloAimTarget - _pos;
        float want = MathF.Atan2(rel.Y, rel.X);
        float diff = FiringArc.Wrap(want - _soloAimAngle);
        float step = SoloAimTurnRate * Dt;
        _soloAimAngle = FiringArc.Wrap(_soloAimAngle + Math.Clamp(diff, -step, step));
        float len = MathF.Max(rel.Length(), 4f);
        aim = _pos + new Vector2(MathF.Cos(_soloAimAngle), MathF.Sin(_soloAimAngle)) * len;

        // Solo-Regel (entschieden 04.12.2026): CombatWorld.AutoFlavor stellt die Sorte selbst ein.
        if (_sc.Solo == SoloMode.AutoFlavor) return (aim, false);
        if (flavor && !_lastFlavorBtn) _thumbOff = SoloThumbOffSeconds;
        return (aim, flavor);
    }


    /// <summary>Zielt auf die nächste Bedrohung, bevorzugt Boss-Rücken und Elite; Mörser auf den dichtesten Pulk.</summary>
    private (Vector2 aim, bool fire, bool mortar, bool flavor) SmartGunner(bool useFlavors)
    {
        // Seit 11.12.2026 im Kern (AutoGunner), weil „Solo entspannt“ im Spiel denselben Schützen nutzt.
        var d = _gunner.Decide(_combat, Snap(0f), useFlavors, _lastFire, _lastFlavorBtn, Dt);
        if (_gunner.TargetChanged) _r.GunnerActions++;
        return (d.Aim, d.Fire, d.Special, d.Flavor);
    }

    private readonly AutoGunner _gunner = new();

    // ----------------------------------------------------------------- Hilfen

    private int CountEnemies(Vector2 c, float r)
    {
        int n = 0;
        foreach (var e in _combat.Enemies.Items) if (Vector2.DistanceSquared(e.Pos, c) < r * r) n++;
        return n;
    }

    private int NearestEnemy(float range)
    {
        int idx = -1;
        float best = range * range;
        var items = _combat.Enemies.Items;
        for (int i = 0; i < items.Length; i++)
        {
            float d = Vector2.DistanceSquared(items[i].Pos, _pos);
            if (d < best) { best = d; idx = i; }
        }
        return idx;
    }

    private int NearestDrop(DropKind kind, float range)
    {
        int idx = -1;
        float best = range * range;
        var items = _combat.Drops.Items;
        for (int i = 0; i < items.Length; i++)
        {
            if (items[i].Kind != kind) continue;
            float d = Vector2.DistanceSquared(items[i].Pos, _pos);
            if (d < best) { best = d; idx = i; }
        }
        return idx;
    }

    private void Finish()
    {
        if (_zm != null)
        {
            _r.MasterPurchases = _zm.Purchases;
            _r.MasterBosses = _zm.BossesBought;
            _r.MasterSpent = _zm.Spent;
            _r.MasterWasted = _zm.Wasted;
            _r.MasterSpawned = _combat.MasterSpawned;
        }
        var rep = _combat.Report;
        _r.Seconds = rep.Seconds;
        _r.Kills = rep.TotalKills;
        for (int s = 0; s < RunReport.SourceCount; s++) _r.KillsBy[s] = rep.KillsBy((DamageSource)s);
        _r.Level = _combat.Resources.Level;
        _r.Delivered = rep.Delivered;
        _r.Missed = rep.Missed;
        _r.Bosses = _combat.BossesDefeated;
        _r.DamageTaken = rep.DamageTaken;
        for (int s = 0; s < WreckAdvice.SourceCount; s++) _r.HarmBy[s] = rep.HarmBy((HarmSource)s);
        _r.BossAliveAtEnd = _combat.BossAlive;
        _r.Evolutions = _pool.EvolutionsTaken();
        _r.Family = _pool.LeadingFamily();
        _r.ChainBlasts = _combat.ChainBlasts;
        _r.Bomblets = _combat.Bomblets;
        _r.BassWaves = _combat.BassWaves;
        _r.RamFreezes = _combat.RamFreezes;
        _r.MortarShots = _combat.MortarShots;
        _r.IceBallShots = _combat.IceBallShots;
        _r.Overheats = _combat.Overheats;
        _r.PerfectReloads = _combat.PerfectReloads;
        _r.Served = rep.OrdersServed;
        _r.EventsStarted = _combat.EventsStarted;
        _r.RoadworksPlaced = _combat.RoadworksPlaced;
        _r.VipsServed = _combat.VipsServed;
        _r.VipsLost = _combat.VipsLost;
        _r.RushServed = _combat.RushServed;
        _r.CoolingRepairs = _combat.CoolingRepairs;
        _r.RoadworksTime = _roadworksTime;
        _r.Chimes = rep.Chimes;
        _r.ChimeServes = rep.ChimeServes;
        _r.ChimesWasted = rep.ChimesWasted;
        _r.Lost = rep.OrdersMissed;
        _r.FlavorSwitches = _combat.FlavorSwitches;
        _r.PressShots = _combat.PressShots;
        _r.Sorted = _combat.Sorted;
        _r.WrongSorts = _combat.WrongSorts;
        _r.Overflow = _combat.BandOverflow;
        _r.SortInspectors = _combat.PressInspectors;
        _r.HayBaleShots = _combat.HayBaleShots;
        _r.MowKills = _combat.MowKills;
        _r.BasketsEmptied = _combat.BasketsEmptied;
        _r.ClogSeconds = _combat.ClogSeconds;
        _r.BouquetShots = _combat.BouquetShots;
        _r.CansKills = _combat.CansKills;
        _r.GuestsServed = _combat.GuestsServed;
        _r.FamilyPizzaShots = _combat.FamilyPizzaShots;
        _r.FamilyPizzaHits = _combat.FamilyPizzaHits;
        _r.PizzasHot = _combat.PizzasHot;
        _r.PizzasCold = _combat.PizzasCold;
        _r.FoamShots = _combat.FoamShots;
        _r.FiresOut = _combat.FiresOut;
        _r.FireGnomes = _combat.FireGnomes;
        _r.WideShots = _combat.WideShots;
        _r.FocusedShots = _combat.FocusedShots;
        _r.Surges = _combat.Surges;
        _r.NozzleSwitches = _combat.NozzleSwitches;
        _r.BalesPressed = _combat.BalesPressed;
        _r.MulchDeliveries = _combat.MulchDeliveries;
        _r.SignsPassed = _combat.SignsPassed;
        _r.SignsFailed = _combat.SignsFailed;
        _r.ConeShots = _combat.ConeShots;
        _r.ConesKicked = _combat.ConesKicked;
        _r.ShiftScore = _shift.Score;
        _r.BestChain = _shift.BestChain;
        _r.Stars = _shift.Stars;
        _r.FinalPoints = _shift.FinalPoints(rep.Delivered);
        _r.Rank = ShiftScore.Rank(_r.FinalPoints);
        _r.FinalReached = _director.Final != FinalPhase.None;
        _r.FinalDelivered = _director.Final == FinalPhase.Delivered;
        _r.FinalBonus = _shift.FinalBonus;
        _r.FinalAt = _director.DeliveredAt;
        _r.Trophies = _shift.TrophyCount;
        _r.Tips = _rules.TipsWithBonus(_director.Tips); // mit Schichtzulage wie im Spiel
        _r.TrophyMask = _shift.Trophies;
        _r.JellyBursts = _combat.JellyBursts;
        _r.OctopusShakes = _combat.OctopusShakes;
    }
}

public static class Report
{
    public static string Build(List<RunResult> all, Scenario[] scenarios, int runs, bool god, int workshop = 0, VehicleKind vehicle = VehicleKind.IceCreamTruck)
    {
        var sb = new StringBuilder();
        var ci = new NumberFormatInfo { NumberDecimalSeparator = ",", NumberGroupSeparator = "." };
        string wagen = vehicle switch
        {
            VehicleKind.GarbageTruck => ", Müllwagen",
            VehicleKind.LawnTractor => ", Rasenmäher-Traktor",
            VehicleKind.WeddingLimo => ", Hochzeitslimousine",
            VehicleKind.PizzaScooter => ", Pizza-Roller",
            VehicleKind.FireEngine => ", Feuerwehr-Oldtimer",
            VehicleKind.DrivingSchool => ", Fahrschulwagen",
            _ => "",
        };
        sb.AppendLine($"# Bot-Simulation: Fahrer gegen Schütze ({runs} Runden je Szenario{wagen}{(god ? ", Fahrzeug unverwundbar" : "")}{(workshop > 0 ? $", Werkstatt Stufe {workshop}" : "")}{(Run.Shift > 0 ? $", Schicht {(int)Run.Shift} ({Run.Shift})" : "")})");
        sb.AppendLine();
        sb.AppendLine("| Szenario | überlebt | Zeit | Kills | Level | Lieferungen | Bosse | Schaden genommen | Kills Fahrer | Kills Schütze | Kills automatisch | Aktionen/min Fahrer | Aktionen/min Schütze | Zielbewegung °/s | Feuer an |");
        sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
        foreach (var sc in scenarios)
        {
            var rs = all.Where(r => r.Scenario == sc).ToList();
            if (rs.Count == 0) continue;
            float kills = rs.Sum(r => (float)r.Kills);
            float min = rs.Sum(r => r.Seconds) / 60f;
            string Pct(Func<RunResult, int> f) => (kills == 0 ? 0 : rs.Sum(f) / kills * 100f).ToString("0", ci) + " %";
            sb.AppendLine(string.Join(" | ", new[]
            {
                $"| {sc.Label}",
                $"{rs.Count(r => !r.Wrecked)}/{rs.Count}",
                $"{rs.Average(r => r.Seconds) / 60f:0.0} min".Replace('.', ','),
                rs.Average(r => r.Kills).ToString("0", ci),
                rs.Average(r => r.Level).ToString("0.0", ci),
                rs.Average(r => r.Delivered).ToString("0.0", ci),
                rs.Average(r => r.Bosses).ToString("0.0", ci),
                rs.Average(r => r.DamageTaken).ToString("0", ci),
                Pct(r => r.DriverKills),
                Pct(r => r.GunnerKills),
                Pct(r => r.AutoKills),
                (rs.Sum(r => r.DriverActions) / min).ToString("0", ci),
                (rs.Sum(r => r.GunnerActions) / min).ToString("0", ci),
                (rs.Sum(r => r.AimTravel) / (min * 60f) * 180f / MathF.PI).ToString("0", ci),
                (rs.Sum(r => r.FireTime) / (min * 60f) * 100f).ToString("0", ci) + " % |",
            }));
        }
        sb.AppendLine();
        sb.AppendLine("Evolutionen und Build-Richtung (Mittel je Runde): Evolutionen / Runden mit Build (2+ Karten einer Familie) / häufigste Familie / Kettenreaktionen / Streubomben / Bass-Wellen / Ramm-Einfrierer");
        sb.AppendLine();
        foreach (var sc in scenarios)
        {
            var rs = all.Where(r => r.Scenario == sc).ToList();
            if (rs.Count == 0) continue;
            var top = rs.Where(r => r.Family != CardFamily.None).GroupBy(r => r.Family).OrderByDescending(g => g.Count()).FirstOrDefault();
            sb.AppendLine($"- {sc.Label}: {rs.Average(r => r.Evolutions):0.0} / {rs.Count(r => r.Family != CardFamily.None)}/{rs.Count} / {(top == null ? "–" : $"{top.Key} ({top.Count()})")} / {rs.Average(r => r.ChainBlasts):0} / {rs.Average(r => r.Bomblets):0} / {rs.Average(r => r.BassWaves):0} / {rs.Average(r => r.RamFreezes):0}");
        }
        sb.AppendLine();
        sb.AppendLine("Schaden genommen nach Lage (Mittel je Runde): Rammen / Lieferzone / langsam / sonst");
        sb.AppendLine();
        foreach (var sc in scenarios)
        {
            var rs = all.Where(r => r.Scenario == sc).ToList();
            if (rs.Count == 0) continue;
            sb.AppendLine($"- {sc.Label}: {rs.Average(r => r.LossRam):0} / {rs.Average(r => r.LossZone):0} / {rs.Average(r => r.LossSlow):0} / {rs.Average(r => r.LossOther):0}");
        }
        sb.AppendLine();
        sb.AppendLine("Quallen-Pfütze und Klammer-Krake (Mittel je Runde): überfahren / Sekunden rutschend / abgeschüttelt / Sekunden mit Krake am Wagen");
        sb.AppendLine();
        foreach (var sc in scenarios)
        {
            var rs = all.Where(r => r.Scenario == sc).ToList();
            if (rs.Count == 0) continue;
            sb.AppendLine($"- {sc.Label}: {rs.Average(r => r.JellyBursts):0.0} / {rs.Average(r => r.SlipTime):0} / {rs.Average(r => r.OctopusShakes):0.0} / {rs.Average(r => r.ClingTime):0}");
        }
        sb.AppendLine();
        sb.AppendLine("Schicht-Wertung (Richtung A): Punkte / beste Kette / Tagesaufträge / Endpunkte, Ränge:");
        sb.AppendLine();
        foreach (var sc in scenarios)
        {
            var rs = all.Where(r => r.Scenario == sc).ToList();
            if (rs.Count == 0) continue;
            string ranks = string.Join(" ", "SABCD".Select(c => $"{c}:{rs.Count(r => r.Rank == c)}"));
            sb.AppendLine($"- {sc.Label}: {rs.Average(r => r.ShiftScore):0} / {rs.Average(r => r.BestChain):0.0} / {rs.Average(r => r.Stars):0.0} / {rs.Average(r => r.FinalPoints):0}, {ranks}");
        }
        sb.AppendLine();
        sb.AppendLine("Final-Sprint: Kunde erreicht (lebend bis 14:00) / ausgeliefert / Mittel Schlusswertung / Mittel Lieferzeit:");
        sb.AppendLine();
        foreach (var sc in scenarios)
        {
            var rs = all.Where(r => r.Scenario == sc).ToList();
            if (rs.Count == 0) continue;
            var del = rs.Where(r => r.FinalDelivered).ToList();
            string at = del.Count == 0 ? "–" : $"{(int)del.Average(r => r.FinalAt) / 60}:{(int)del.Average(r => r.FinalAt) % 60:00}";
            sb.AppendLine($"- {sc.Label}: {rs.Count(r => r.FinalReached)}/{rs.Count} / {del.Count}/{rs.Count} / {(del.Count == 0 ? 0 : del.Average(r => r.FinalBonus)):0} / {at}");
        }
        sb.AppendLine();
        sb.AppendLine("Wagen als Unikat: Trophäen je Runde (Mittel), Anteil der Runden je Trophäe (Zwerg / Waffel / Krabbe / Trinkgeldglas / Flammen):");
        sb.AppendLine();
        foreach (var sc in scenarios)
        {
            var rs = all.Where(r => r.Scenario == sc).ToList();
            if (rs.Count == 0) continue;
            string Share(ZweiAmSteuer.Core.Run.TruckTrophy t) => $"{rs.Count(r => (r.TrophyMask & t) != 0) * 100 / rs.Count} %";
            sb.AppendLine($"- {sc.Label}: {rs.Average(r => r.Trophies):0.0}; {Share(ZweiAmSteuer.Core.Run.TruckTrophy.GnomeOrnament)} / {Share(ZweiAmSteuer.Core.Run.TruckTrophy.GiantWaffle)} / {Share(ZweiAmSteuer.Core.Run.TruckTrophy.CrabClaw)} / {Share(ZweiAmSteuer.Core.Run.TruckTrophy.TipJar)} / {Share(ZweiAmSteuer.Core.Run.TruckTrophy.FlameDecals)}");
        }
        sb.AppendLine();
        sb.AppendLine("Firmenzentrale: Trinkgeld je Runde (Mittel / Minimum / Maximum):");
        sb.AppendLine();
        foreach (var sc in scenarios)
        {
            var rs = all.Where(r => r.Scenario == sc).ToList();
            if (rs.Count == 0) continue;
            sb.AppendLine($"- {sc.Label}: {rs.Average(r => r.Tips):0} / {rs.Min(r => r.Tips)} / {rs.Max(r => r.Tips)}");
        }
        sb.AppendLine();
        sb.AppendLine("Kunden bedient / verpasst (Mittel je Runde), Sortenwechsel pro Minute:");
        sb.AppendLine();
        foreach (var sc in scenarios)
        {
            var rs = all.Where(r => r.Scenario == sc).ToList();
            if (rs.Count == 0) continue;
            float min = rs.Sum(r => r.Seconds) / 60f;
            sb.AppendLine($"- {sc.Label}: {rs.Average(r => r.Served):0.0} / {rs.Average(r => r.Lost):0.0}, {rs.Sum(r => r.FlavorSwitches) / min:0.0}");
        }
        sb.AppendLine();
        sb.AppendLine("Bimmel geläutet / Bimmel-Kunden / ohne Verkauf (Mittel je Runde):");
        sb.AppendLine();
        foreach (var sc in scenarios)
        {
            var rs = all.Where(r => r.Scenario == sc).ToList();
            if (rs.Count == 0) continue;
            sb.AppendLine($"- {sc.Label}: {rs.Average(r => r.Chimes):0.0} / {rs.Average(r => r.ChimeServes):0.0} / {rs.Average(r => r.ChimesWasted):0.0}");
        }
        sb.AppendLine();
        if (vehicle == VehicleKind.GarbageTruck)
        {
            sb.AppendLine("Müllwagen: Pressladungen / richtig sortiert / Fehlwürfe / Überlauf / Ordnungsamt wegen Fehlwürfen (Mittel je Runde), Sonderwaffe alle … s:");
            sb.AppendLine();
            foreach (var sc in scenarios)
            {
                var rs = all.Where(r => r.Scenario == sc).ToList();
                if (rs.Count == 0) continue;
                float shots = rs.Sum(r => (float)r.PressShots);
                string every = shots == 0 ? "–" : (rs.Sum(r => r.Seconds) / shots).ToString("0", ci);
                sb.AppendLine($"- {sc.Label}: {rs.Average(r => r.PressShots):0.0} / {rs.Average(r => r.Sorted):0} / {rs.Average(r => r.WrongSorts):0} / {rs.Average(r => r.Overflow):0} / {rs.Average(r => r.SortInspectors):0.0}, alle {every} s");
            }
            sb.AppendLine();
        }
        if (vehicle == VehicleKind.LawnTractor)
        {
            sb.AppendLine("Traktor: Heuballen-Walze / gemäht / Mulch-Wolken / Heuballen aus dem Korb / Lieferungen / Sekunden verstopft (Mittel je Runde), Sonderwaffe alle … s:");
            sb.AppendLine();
            foreach (var sc in scenarios)
            {
                var rs = all.Where(r => r.Scenario == sc).ToList();
                if (rs.Count == 0) continue;
                float shots = rs.Sum(r => (float)r.HayBaleShots);
                string every = shots == 0 ? "–" : (rs.Sum(r => r.Seconds) / shots).ToString("0", ci);
                sb.AppendLine($"- {sc.Label}: {rs.Average(r => r.HayBaleShots):0.0} / {rs.Average(r => r.MowKills):0} / {rs.Average(r => r.BasketsEmptied):0.0} / {rs.Average(r => r.BalesPressed):0.0} / {rs.Average(r => r.MulchDeliveries):0.0} / {rs.Average(r => r.ClogSeconds):0}, alle {every} s");
            }
            sb.AppendLine();
        }
        if (vehicle == VehicleKind.WeddingLimo)
        {
            sb.AppendLine("Limousine: Brautsträuße / Dosenketten-Kills / bediente Gäste (Mittel je Runde), Sonderwaffe alle … s:");
            sb.AppendLine();
            foreach (var sc in scenarios)
            {
                var rs = all.Where(r => r.Scenario == sc).ToList();
                if (rs.Count == 0) continue;
                float shots = rs.Sum(r => (float)r.BouquetShots);
                string every = shots == 0 ? "–" : (rs.Sum(r => r.Seconds) / shots).ToString("0", ci);
                sb.AppendLine($"- {sc.Label}: {rs.Average(r => r.BouquetShots):0.0} / {rs.Average(r => r.CansKills):0} / {rs.Average(r => r.GuestsServed):0.0}, alle {every} s");
            }
            sb.AppendLine();
        }
        if (vehicle == VehicleKind.PizzaScooter)
        {
            sb.AppendLine("Pizza-Roller: Familienpizzen / Abpraller / heiß geliefert / kalt geliefert (Mittel je Runde), Sonderwaffe alle … s:");
            sb.AppendLine();
            foreach (var sc in scenarios)
            {
                var rs = all.Where(r => r.Scenario == sc).ToList();
                if (rs.Count == 0) continue;
                float shots = rs.Sum(r => (float)r.FamilyPizzaShots);
                string every = shots == 0 ? "–" : (rs.Sum(r => r.Seconds) / shots).ToString("0", ci);
                sb.AppendLine($"- {sc.Label}: {rs.Average(r => r.FamilyPizzaShots):0.0} / {rs.Average(r => r.FamilyPizzaHits):0} / {rs.Average(r => r.PizzasHot):0.0} / {rs.Average(r => r.PizzasCold):0.0}, alle {every} s");
            }
            sb.AppendLine();
        }
        if (vehicle == VehicleKind.FireEngine)
        {
            sb.AppendLine("Feuerwehr: Schaumfluten / gelöschte Lauben / Feuer-Zwerge / Salven breit / Strahlen gebündelt / Druckstöße / Düsenwechsel (Mittel je Runde), Sonderwaffe alle … s:");
            sb.AppendLine();
            foreach (var sc in scenarios)
            {
                var rs = all.Where(r => r.Scenario == sc).ToList();
                if (rs.Count == 0) continue;
                float shots = rs.Sum(r => (float)r.FoamShots);
                string every = shots == 0 ? "–" : (rs.Sum(r => r.Seconds) / shots).ToString("0", ci);
                sb.AppendLine($"- {sc.Label}: {rs.Average(r => r.FoamShots):0.0} / {rs.Average(r => r.FiresOut):0.0} / {rs.Average(r => r.FireGnomes):0.0} / {rs.Average(r => r.WideShots):0} / {rs.Average(r => r.FocusedShots):0} / {rs.Average(r => r.Surges):0.0} / {rs.Average(r => r.NozzleSwitches):0}, alle {every} s");
            }
            sb.AppendLine();
        }
        if (vehicle == VehicleKind.DrivingSchool)
        {
            sb.AppendLine("Fahrschulwagen: Ansagen befolgt / daneben / Pylonen-Parcours / umgefahrene Kegel (Mittel je Runde), Sonderwaffe alle … s:");
            sb.AppendLine();
            foreach (var sc in scenarios)
            {
                var rs = all.Where(r => r.Scenario == sc).ToList();
                if (rs.Count == 0) continue;
                float shots = rs.Sum(r => (float)r.ConeShots);
                string every = shots == 0 ? "–" : (rs.Sum(r => r.Seconds) / shots).ToString("0", ci);
                sb.AppendLine($"- {sc.Label}: {rs.Average(r => r.SignsPassed):0.0} / {rs.Average(r => r.SignsFailed):0.0} / {rs.Average(r => r.ConeShots):0.0} / {rs.Average(r => r.ConesKicked):0}, alle {every} s");
            }
            sb.AppendLine();
        }
        sb.AppendLine("Kartenwahl (Gutachten 18.12.2026, Punkt 17): Wahlen je Runde / davon Level-up / alle wie viele Sekunden (Median der Runden):");
        sb.AppendLine();
        foreach (var sc in scenarios)
        {
            var rs = all.Where(r => r.Scenario == sc).ToList();
            if (rs.Count == 0) continue;
            var gaps = rs.Where(r => r.Drafts > 0).Select(r => r.Seconds / r.Drafts).OrderBy(x => x).ToList();
            string median = gaps.Count == 0 ? "–" : gaps[gaps.Count / 2].ToString("0", ci);
            sb.AppendLine($"- {sc.Label}: {rs.Average(r => r.Drafts):0.0} / {rs.Average(r => r.LevelDrafts):0.0} / {median} s");
        }
        sb.AppendLine();
        sb.AppendLine("Wracks (Punkt 14): Anzahl / davon zwischen Minute 6:30 und 8:30 / davon mit lebender Krabbe / Schaden je Quelle im Mittel der Wracks:");
        sb.AppendLine();
        foreach (var sc in scenarios)
        {
            var rs = all.Where(r => r.Scenario == sc && r.Wrecked).ToList();
            if (rs.Count == 0) { sb.AppendLine($"- {sc.Label}: 0"); continue; }
            int mid = rs.Count(r => r.Seconds is >= 390f and <= 510f);
            int boss = rs.Count(r => r.BossAliveAtEnd);
            var harm = Enum.GetValues<HarmSource>().Select(h => (h, v: rs.Average(r => r.HarmBy[(int)h]))).Where(x => x.v >= 1f)
                .OrderByDescending(x => x.v).Select(x => $"{x.h} {x.v:0}");
            sb.AppendLine($"- {sc.Label}: {rs.Count} / {mid} / {boss} / {string.Join(", ", harm)}");
        }
        sb.AppendLine();
        sb.AppendLine("Überhitzungen / perfekt nachgeladen pro Minute:");
        sb.AppendLine();
        foreach (var sc in scenarios)
        {
            var rs = all.Where(r => r.Scenario == sc).ToList();
            if (rs.Count == 0) continue;
            float min = rs.Sum(r => r.Seconds) / 60f;
            sb.AppendLine($"- {sc.Label}: {rs.Sum(r => r.Overheats) / min:0.0} / {rs.Sum(r => r.PerfectReloads) / min:0.0}");
        }
        sb.AppendLine();
        sb.AppendLine("Kills nach Quelle (Summe aller Runden):");
        sb.AppendLine();
        foreach (var sc in scenarios)
        {
            var rs = all.Where(r => r.Scenario == sc).ToList();
            if (rs.Count == 0) continue;
            var parts = Enum.GetValues<DamageSource>()
                .Select(s => (s, n: rs.Sum(r => r.KillsBy[(int)s])))
                .Where(x => x.n > 0)
                .OrderByDescending(x => x.n)
                .Select(x => $"{x.s} {x.n}");
            sb.AppendLine($"- {sc.Label}: {string.Join(", ", parts)}");
        }
        return sb.ToString();
    }

    public static string Csv(List<RunResult> all)
    {
        var sb = new StringBuilder();
        sb.Append("scenario,seed,seconds,wrecked,kills,level,delivered,missed,bosses,specials,mortar_shots,ice_ball_shots,overheats,perfect_reloads,served,lost,flavor_switches,damage_taken,driver_actions,gunner_actions,aim_travel_rad,target_time,fire_time");
        foreach (var s in Enum.GetValues<DamageSource>()) sb.Append(",kills_").Append(s.ToString().ToLowerInvariant());
        sb.AppendLine();
        foreach (var r in all)
        {
            sb.Append(FormattableString.Invariant(
                $"{r.Scenario.Name},{r.Seed},{r.Seconds:0.0},{r.Wrecked},{r.Kills},{r.Level},{r.Delivered},{r.Missed},{r.Bosses},{r.Specials},{r.MortarShots},{r.IceBallShots},{r.Overheats},{r.PerfectReloads},{r.Served},{r.Lost},{r.FlavorSwitches},{r.DamageTaken:0},{r.DriverActions},{r.GunnerActions},{r.AimTravel:0.0},{r.TargetTime:0.0},{r.FireTime:0.0}"));
            foreach (int k in r.KillsBy) sb.Append(',').Append(k);
            sb.AppendLine();
        }
        return sb.ToString();
    }
}
