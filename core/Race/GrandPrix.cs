using System;
using System.Collections.Generic;
using System.Linq;

namespace ZweiAmSteuer.Core.Race;

/// <summary>
/// Großer Preis (30.12.2026): alle Strecken nacheinander, Punkte je Platz, am Ende der Pokal. Plätze sind Wagen-Nummern
/// der Startliste, die über den ganzen Großen Preis gleich bleibt. Bei Punktgleichstand zählt der bessere letzte Lauf.
/// </summary>
public sealed class GrandPrix
{
    /// <summary>Punkte für Platz 1 bis 6.</summary>
    public static readonly int[] Points = { 10, 8, 6, 4, 2, 1 };

    private readonly int[] _total;
    private readonly int[] _last;

    public GrandPrix(IReadOnlyList<RaceTrackId> tracks, int cars)
    {
        if (tracks.Count == 0) throw new ArgumentException("Mindestens eine Strecke", nameof(tracks));
        Tracks = tracks.ToArray();
        _total = new int[cars];
        _last = new int[cars];
    }

    /// <summary>Alle fahrbaren Strecken, beginnend mit <paramref name="first"/>.</summary>
    public static GrandPrix StartingAt(RaceTrackId first, int cars)
    {
        var order = new List<RaceTrackId> { first };
        for (var t = RaceTracks.Next(first, 1); t != first; t = RaceTracks.Next(t, 1)) order.Add(t);
        return new GrandPrix(order, cars);
    }

    public IReadOnlyList<RaceTrackId> Tracks { get; }
    /// <summary>Gefahrene Rennen.</summary>
    public int Done { get; private set; }
    public bool Finished => Done >= Tracks.Count;
    public RaceTrackId Current => Tracks[Math.Min(Done, Tracks.Count - 1)];

    public int TotalOf(int car) => _total[car];
    /// <summary>Punkte aus dem letzten Rennen.</summary>
    public int LastOf(int car) => _last[car];

    /// <summary>Punkte für einen Platz (1-basiert).</summary>
    public static int PointsFor(int place) => place >= 1 && place <= Points.Length ? Points[place - 1] : 0;

    /// <summary>Ergebnis eintragen: Wagen-Nummern in Zielreihenfolge.</summary>
    public void Add(IReadOnlyList<int> order)
    {
        if (Finished) return;
        for (int i = 0; i < order.Count; i++)
        {
            _last[order[i]] = PointsFor(i + 1);
            _total[order[i]] += _last[order[i]];
        }
        Done++;
    }

    /// <summary>Wagen-Nummern nach Gesamtpunkten.</summary>
    public IReadOnlyList<int> Standings() =>
        Enumerable.Range(0, _total.Length).OrderByDescending(i => _total[i]).ThenByDescending(i => _last[i]).ThenBy(i => i).ToArray();

    /// <summary>Punktestand fürs Netz (der Host zählt, der Gast übernimmt).</summary>
    public void WriteState(Net.ByteWriter w)
    {
        w.Byte((byte)Done);
        foreach (int t in _total) w.Byte((byte)Math.Min(t, 255));
        foreach (int l in _last) w.Byte((byte)l);
    }

    public void ReadState(ref Net.ByteReader r)
    {
        Done = r.Byte();
        for (int i = 0; i < _total.Length; i++) _total[i] = r.Byte();
        for (int i = 0; i < _last.Length; i++) _last[i] = r.Byte();
    }

    /// <summary>Gesamtplatz eines Wagens (1-basiert).</summary>
    public int PlaceOf(int car) => Standings().ToList().IndexOf(car) + 1;
}

/// <summary>Trinkgeld aus dem Rennmodus fürs Konto der Firmenzentrale. Ein Rennen dauert rund 2 Minuten, eine Schicht 15.</summary>
public static class RaceTips
{
    private static readonly int[] Race = { 15, 10, 7, 4, 2, 1 };
    private static readonly int[] Cup = { 60, 35, 20, 0, 0, 0 };
    /// <summary>Zugabe für eine neue Bestzeit.</summary>
    public const int Record = 5;

    public static int ForRace(int place) => place >= 1 && place <= Race.Length ? Race[place - 1] : 0;
    /// <summary>Zusätzlich am Ende eines Großen Preises.</summary>
    public static int ForGrandPrix(int place) => place >= 1 && place <= Cup.Length ? Cup[place - 1] : 0;
}
