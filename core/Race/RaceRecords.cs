using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ZweiAmSteuer.Core.Race;

/// <summary>Bestwert einer Strecke: Zeit und mit welchem Wagen.</summary>
public readonly record struct RaceRecord(float Seconds, RaceVehicleId Vehicle);

/// <summary>
/// Bestzeiten des Rennmodus (30.12.2026): je Strecke das schnellste Rennen über drei Runden und die schnellste Runde.
/// Enginefrei; das Spiel hält die Datei <c>user://rennzeiten.txt</c>. Format: Kopfzeile, dann je Zeile
/// <c>Strecke;rennen|runde;Sekunden;Wagen</c>. Unlesbare Zeilen fallen weg, der Rest bleibt.
/// </summary>
public sealed class RaceRecords
{
    private const string Header = "rennzeiten v1";
    private readonly Dictionary<RaceTrackId, RaceRecord> _race = new(), _lap = new();
    /// <summary>Gewonnene Große Preise.</summary>
    public int Cups { get; private set; }

    public RaceRecord? BestRace(RaceTrackId t) => _race.TryGetValue(t, out var r) ? r : null;
    public RaceRecord? BestLap(RaceTrackId t) => _lap.TryGetValue(t, out var r) ? r : null;

    /// <summary>Rennen eintragen. Gibt zurück, ob Rennzeit bzw. Rundenzeit neue Bestwerte sind.</summary>
    public (bool Race, bool Lap) Submit(RaceTrackId track, RaceVehicleId vehicle, float raceSeconds, float lapSeconds) =>
        (Better(_race, track, raceSeconds, vehicle), Better(_lap, track, lapSeconds, vehicle));

    public void AddCup() => Cups++;

    private static bool Better(Dictionary<RaceTrackId, RaceRecord> list, RaceTrackId track, float seconds, RaceVehicleId vehicle)
    {
        if (!(seconds > 0f) || !float.IsFinite(seconds)) return false;
        if (list.TryGetValue(track, out var old) && old.Seconds <= seconds) return false;
        list[track] = new RaceRecord(seconds, vehicle);
        return true;
    }

    public string Serialize()
    {
        var sb = new StringBuilder(Header).Append('\n');
        sb.Append("pokale;").Append(Cups.ToString(CultureInfo.InvariantCulture)).Append('\n');
        foreach (var (kind, list) in new[] { ("rennen", _race), ("runde", _lap) })
            foreach (var t in Enum.GetValues<RaceTrackId>())
                if (list.TryGetValue(t, out var r))
                    sb.Append(t).Append(';').Append(kind).Append(';').Append(r.Seconds.ToString("0.000", CultureInfo.InvariantCulture)).Append(';').Append(r.Vehicle).Append('\n');
        return sb.ToString();
    }

    public static RaceRecords Parse(string text)
    {
        var rec = new RaceRecords();
        foreach (string raw in text.Split('\n'))
        {
            var p = raw.Trim().Split(';');
            if (p.Length == 2 && p[0] == "pokale" && int.TryParse(p[1], NumberStyles.None, CultureInfo.InvariantCulture, out int cups)) { rec.Cups = cups; continue; }
            if (p.Length != 4 || p[1] is not ("rennen" or "runde")) continue;
            if (!Enum.TryParse<RaceTrackId>(p[0], out var track) || !Enum.IsDefined(track)) continue;
            if (!Enum.TryParse<RaceVehicleId>(p[3], out var car) || !Enum.IsDefined(car)) continue;
            if (!float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float s)) continue;
            Better(p[1] == "rennen" ? rec._race : rec._lap, track, s, car);
        }
        return rec;
    }
}
