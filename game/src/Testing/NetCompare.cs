using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Godot;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Vergleicht in den Netztests (zwei Prozesse auf einem Rechner) den Spielzustand von Host und Gast: Der Host schreibt
/// zu jedem Snapshot seinen Zustand in eine Datei neben den Spielständen, der Gast liest seinen eigenen direkt nach dem
/// Übernehmen desselben Snapshots aus und vergleicht Pfad für Pfad (<see cref="SyncState"/>). Der Weg über die Datei
/// ist Absicht: Er läuft am Netzcode vorbei, ein Fehler beim Schreiben oder Lesen der Nachrichten fällt also auf.
/// <para>Ausgabe je Schritt des Testskripts, z. B. <c>[Vergleich] Schritt "Gast fährt": 101 Stände gleich</c>. Bei einer
/// Abweichung stehen Tick, Pfad und beide Werte da, und beide Zustände bleiben als Textdatei liegen.</para>
/// </summary>
internal sealed class NetCompare
{
    /// <summary>So viele Snapshots darf der Gast hinter dem Host liegen (1,5 s), sonst gilt er als eingefroren.</summary>
    private const int FrozenAfter = 45;
    /// <summary>Kaputte Kisten kommen als eigene Nachricht, nicht im Snapshot. Erst nach so vielen Ständen (1 s) zählt ein Unterschied.</summary>
    private const int SettleStates = 30;
    private const int MaxLines = 12;

    private readonly string _path;
    private readonly bool _host;
    private FileStream? _file;
    private readonly List<byte> _rest = new();
    private readonly Dictionary<string, (int Seq, string Line)> _states = new();
    private int _written, _applied = -1;
    private bool _frozen;
    private readonly Dictionary<string, int> _slowDiffs = new();
    private readonly HashSet<string> _reported = new();

    private string _step = "Start";
    private int _stepStates, _stepBad, _maxLag;

    /// <summary>Verglichene Stände und Abweichungen des ganzen Laufs.</summary>
    public int Compared { get; private set; }
    public int Deviations { get; private set; }
    public string Summary => $"verglichen={Compared} abweichungen={Deviations} rueckstand-max={_maxLag}";

    public NetCompare(bool host, int port)
    {
        _host = host;
        string dir = ProjectSettings.GlobalizePath("user://netztest");
        Directory.CreateDirectory(dir);
        _path = Path.Combine(dir, $"stand-{port}.txt");
        if (host) _file = new FileStream(_path, FileMode.Create, System.IO.FileAccess.Write, FileShare.ReadWrite);
    }

    /// <summary>Dinge, die neben dem Snapshot reisen: Welche Kisten sind kaputt? (Nur dieser Teil darf kurz nachhinken.)</summary>
    public static void AddProps(SyncState s)
    {
        for (int i = 0; i < ArenaBuilder.Props.Count; i++)
            if (ArenaBuilder.PropById(i) is not { IsBroken: false }) s.Add($"~kiste/{i}/kaputt", 1);
        s.Add("~kisten/anzahl", ArenaBuilder.Props.Count);
    }

    /// <summary>Host: Zustand zu diesem Snapshot festhalten, bevor er rausgeht.</summary>
    public void Write(string key, SyncState state)
    {
        if (_file == null) return;
        _file.Write(Encoding.UTF8.GetBytes(key + "|" + state.ToLine() + "\n"));
        _file.Flush();
    }

    /// <summary>Neuer Schritt im Testskript: Ergebnis des vorigen ausgeben.</summary>
    public void Step(string name)
    {
        if (name == _step) return;
        EndStep();
        _step = name;
    }

    private void EndStep()
    {
        if (!_host && _stepStates > 0)
            GD.Print($"  [Vergleich] Schritt \"{_step}\": {_stepStates} Stände, {(_stepBad == 0 ? "alle gleich" : $"{_stepBad} mit Abweichung")}");
        _stepStates = _stepBad = 0;
    }

    /// <summary>Gast, jedes Bild: Kommt noch Neues an? Ein eingefrorener Gast merkt selbst nichts, die Verbindung steht ja.</summary>
    public void Watch()
    {
        if (_host || _applied < 0) return;
        ReadNew();
        int lag = _written - 1 - _applied;
        _maxLag = System.Math.Max(_maxLag, lag);
        if (lag > FrozenAfter && !_frozen)
        {
            _frozen = true;
            Report(new() { $"Gast eingefroren: {lag} Snapshots hinter dem Host, obwohl die Verbindung steht" }, null, null);
        }
        else if (lag <= FrozenAfter) _frozen = false;
    }

    /// <summary>Gast: eigenen Zustand gegen den des Hosts zum selben Snapshot halten.</summary>
    public void Compare(string key, SyncState guest)
    {
        ReadNew();
        Compared++;
        _stepStates++;
        if (!_states.TryGetValue(key, out var h))
        {
            Report(new() { $"Stand {key} hat der Host nie verschickt" }, null, guest);
            return;
        }
        if (h.Seq < _applied) Report(new() { $"Stand {key} ist älter als der zuletzt übernommene" }, null, guest);
        _applied = h.Seq;
        var host = SyncState.FromLine(h.Line);
        var now = SyncState.Diff(host, guest);

        var slow = now.Where(l => l.StartsWith('~')).ToList();
        foreach (string gone in _slowDiffs.Keys.Except(slow).ToList()) _slowDiffs.Remove(gone);
        var lines = now.Where(l => !l.StartsWith('~')).ToList();
        foreach (string l in slow)
        {
            int n = _slowDiffs[l] = _slowDiffs.GetValueOrDefault(l) + 1;
            if (n == SettleStates) lines.Add(l + $" (seit {SettleStates} Ständen)");
        }
        if (lines.Count > 0) Report(lines, host, guest, key);
    }

    private void Report(List<string> lines, SyncState? host, SyncState? guest, string key = "")
    {
        Deviations++;
        _stepBad++;
        // Dieselbe Abweichung kommt sonst 30-mal pro Sekunde: jeden Pfad nur einmal ausschreiben.
        var fresh = lines.Where(l => _reported.Add(l.Split(':')[0])).ToList();
        if (fresh.Count == 0) return;
        GD.PrintErr($"  [Vergleich] ABWEICHUNG im Schritt \"{_step}\" {(key == "" ? "" : $"bei Stand {key} ")}({lines.Count} Werte):");
        foreach (string l in fresh.Take(MaxLines)) GD.PrintErr("      " + l);
        if (fresh.Count > MaxLines) GD.PrintErr($"      … und {fresh.Count - MaxLines} weitere");
        if (host == null || guest == null) return;
        string proof = _path.Replace("stand-", "abweichung-");
        File.AppendAllText(proof, $"Schritt {_step}, Stand {key}\n{string.Join('\n', lines)}\nHOST {host.ToLine()}\nGAST {guest.ToLine()}\n\n");
        GD.PrintErr($"      beide Zustände: {proof}");
    }

    /// <summary>Am Ende: letzter Schritt und Gesamturteil. Ohne genug Stände ist der Vergleich nichts wert und zählt als Fehler.</summary>
    public bool Finish(int atLeast)
    {
        EndStep();
        _file?.Dispose();
        _file = null;
        if (_host) return true;
        if (Compared < atLeast) GD.PrintErr($"  [Vergleich] nur {Compared} Stände verglichen, erwartet mindestens {atLeast}");
        return Deviations == 0 && Compared >= atLeast;
    }

    private void ReadNew()
    {
        if (_file == null)
        {
            if (!File.Exists(_path)) return;
            _file = new FileStream(_path, FileMode.Open, System.IO.FileAccess.Read, FileShare.ReadWrite);
            File.Delete(_path.Replace("stand-", "abweichung-"));
        }
        var buffer = new byte[1 << 16];
        int n;
        while ((n = _file.Read(buffer)) > 0)
            for (int i = 0; i < n; i++)
            {
                if (buffer[i] != (byte)'\n') { _rest.Add(buffer[i]); continue; }
                string line = Encoding.UTF8.GetString(_rest.ToArray());
                _rest.Clear();
                int bar = line.IndexOf('|');
                _states[line[..bar]] = (_written++, line[(bar + 1)..]);
            }
    }
}
