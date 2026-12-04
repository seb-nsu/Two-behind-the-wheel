using System;
using System.IO;
using Godot;
using ZweiAmSteuer.Core.Net;

namespace ZweiAmSteuer.Net;

/// <summary>
/// Schreibt die Netz-Messung (<see cref="NetStats"/>) einmal pro Sekunde als CSV nach
/// <c>user://netz-messung-ROLLE-DATUM.csv</c> (Windows: %APPDATA%\Godot\app_userdata\Zwei am Steuer\).
/// Für den echten Steam-Test (Aufgabe 1.18, Review-Paket C-04). Läuft in jeder Online-Sitzung mit.
/// </summary>
public sealed class NetMeter : IDisposable
{
    public const int TicksPerSample = 60;
    private StreamWriter? _file;
    private int _ticks;
    private double _time;

    public NetStats Stats { get; } = new();
    public string? FilePath { get; private set; }

    public void Start(string role)
    {
        if (_file != null) return;
        try
        {
            string dir = ProjectSettings.GlobalizePath("user://");
            Directory.CreateDirectory(dir);
            FilePath = Path.Combine(dir, $"netz-messung-{role}-{DateTime.Now:yyyyMMdd-HHmmss}.csv");
            _file = new StreamWriter(FilePath) { AutoFlush = true };
            _file.WriteLine(NetStats.CsvHeader);
            GD.Print($"Netz-Messung: {FilePath}");
        }
        catch (Exception e)
        {
            GD.PushWarning($"Netz-Messung nicht möglich: {e.Message}");
            _file = null;
        }
    }

    /// <summary>Einmal pro Simulations-Tick aufrufen.</summary>
    public void Tick(double dt, double pingMs, float correction, int enemies, int projectiles)
    {
        _time += dt;
        if (++_ticks < TicksPerSample) return;
        _ticks = 0;
        var s = Stats.Close(_time, pingMs, correction, enemies, projectiles);
        _file?.WriteLine(NetStats.ToCsv(s));
    }

    public void Dispose()
    {
        if (_file == null) return;
        _file.Dispose();
        _file = null;
        GD.Print($"Netz-Messung gespeichert: {FilePath} (max. Snapshot {Stats.MaxSnapshotBytes} B, verloren {Stats.TotalSnapshotsLost})");
    }
}
