using Godot;
using ZweiAmSteuer.Audio;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Bleibender Teil des Spiels (Review-Paket C-06): Hauptszene, die über alle Runs bestehen bleibt. Sie hält, was
/// einen Neustart überdauern soll (Retro-Look, Musik und Lautstärke-Einstellungen; später der Speicherstand), und darunter
/// genau einen Run (<c>Main.tscn</c>). Ein Neustart tauscht nur diesen Run aus, statt die ganze Szene neu zu laden.
/// Die Netz-Sitzung (<c>NetSession</c>) ist statisch und überlebt den Tausch ohnehin.
/// <para>Startet man <c>Main.tscn</c> direkt (Editor, F6), fehlt <see cref="Game"/>; dann lädt der Neustart wie
/// früher die Szene neu.</para>
/// </summary>
public partial class Game : Node
{
    private const string RunScene = "res://scenes/Main.tscn";

    private PackedScene _runScene = null!;
    private Node? _run;
    private bool _restartQueued;

    public static Game? Current { get; private set; }

    /// <summary>Retro-Look, gemeinsam für alle Runs.</summary>
    public Ps1Look Ps1 { get; private set; } = null!;

    /// <summary>Musik (Aufgabe 3.14), läuft über Neustarts weiter.</summary>
    public MusicPlayer Music { get; private set; } = null!;

    /// <summary>Replay-Taste (Plan 5.8): Puffer der letzten 15 Sekunden, überdauert Neustarts.</summary>
    public Clips.ReplayRecorder Replay { get; private set; } = null!;

    /// <summary>
    /// Rennmodus (GDD 12.2) statt Kampagne: Der nächste Run ist dann <see cref="Race.RaceMain"/> statt <c>Main.tscn</c>.
    /// Das Hauptmenü setzt es, „Zum Hauptmenü“ im Rennen nimmt es zurück.
    /// </summary>
    public static bool RaceMode { get; set; }

    /// <summary>Duell 1:1 oder 2:2 (GDD 12.1) statt Kampagne: Der nächste Run ist <see cref="Duel.DuelMain"/>.</summary>
    public static bool DuelMode { get; set; }

    /// <summary>Wie oft der Run seit dem Programmstart getauscht wurde (für Tests).</summary>
    public static int RunsStarted { get; private set; }

    public override void _EnterTree() => Current = this;

    public override void _ExitTree()
    {
        if (Current == this) Current = null;
        ReleaseManagedReferences();
    }

    /// <summary>
    /// Vor dem Beenden alles freigeben, was C# nicht mehr braucht (Szenen, Netze, Physik-Abfragen). Bleibt das liegen,
    /// gibt der Finalizer-Thread es frei, während die Engine ihre C#-Schicht abbaut, und der Prozess stürzt nach dem
    /// Beenden ab (Linux: „malloc_consolidate“, Segfault). Das trifft Rechner mit sehr großem L3-Cache, weil .NET dort
    /// bis zum Schluss kaum aufräumt. Tests: <c>beenden</c> und <c>beenden-netz</c> in tools/spieltests.
    /// </summary>
    private static void ReleaseManagedReferences()
    {
        // Zweimal: Finalizer geben weitere Objekte frei, die erst der zweite Durchlauf einsammelt.
        for (int i = 0; i < 2; i++)
        {
            System.GC.Collect();
            System.GC.WaitForPendingFinalizers();
        }
    }

    public override void _Ready()
    {
        Ps1 = new Ps1Look { Name = "Ps1Look" };
        AddChild(Ps1);
        AudioSettings.Init();
        Music = new MusicPlayer { Name = "Musik" };
        AddChild(Music);
        Replay = new Clips.ReplayRecorder { Name = "Replay" };
        AddChild(Replay);
        _runScene = GD.Load<PackedScene>(RunScene);
        if (System.Linq.Enumerable.Any(OS.GetCmdlineUserArgs(), a => a == "--renn-test" || a.StartsWith("--renn-bilder") || a.StartsWith("--renn-netz"))) RaceMode = true;
        if (System.Linq.Enumerable.Any(OS.GetCmdlineUserArgs(), a => a == "--duell-test" || a.StartsWith("--duell-bilder") || a.StartsWith("--duell-netz"))) DuelMode = true;
        // Build-Variante (Plan 4.1): Die Demo kennt nur Strand und Eiswagen, auch wenn --biom= etwas anderes sagt.
        var variant = BuildInfo.Variant;
        NetSession.Biome = Core.Release.BuildRules.Clamp(variant, NetSession.Biome);
        NetSession.Vehicle = Core.Release.BuildRules.Clamp(variant, NetSession.Vehicle);
        if (!BuildInfo.IsFull) GD.Print($"Build-Variante: {Core.Release.BuildRules.Slug(variant)}");
        StartRun();
    }

    /// <summary>
    /// Neuen Run beginnen. Läuft verzögert ans Ende des Bilds, weil der Aufruf meist aus dem laufenden Run kommt;
    /// mehrere Aufrufe im selben Bild ergeben einen Neustart.
    /// </summary>
    public void RequestRestart()
    {
        if (_restartQueued) return;
        _restartQueued = true;
        CallDeferred(MethodName.StartRun);
    }

    private void StartRun()
    {
        _restartQueued = false;
        if (_run != null)
        {
            RemoveChild(_run);
            _run.QueueFree();
        }
        _run = RaceMode ? new Race.RaceMain { Name = "Rennen" }
            : DuelMode ? new Duel.DuelMain { Name = "Duell" }
            : _runScene.Instantiate();
        AddChild(_run);
        RunsStarted++;
    }

    /// <summary>Neustart aus einem Run heraus, mit Rückfall auf Szenen-Neuladen ohne <see cref="Game"/>.</summary>
    public static void Restart(Node from)
    {
        if (Current != null) Current.RequestRestart();
        else from.GetTree().ReloadCurrentScene();
    }
}
