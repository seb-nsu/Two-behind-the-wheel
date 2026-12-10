using System;
using System.Collections.Generic;
using System.Numerics;

namespace ZweiAmSteuer.Core.Race;

/// <summary>
/// Abkürzung neben der Rennstrecke (Sebastian 07.12.2026: „Abkürzungen und mehr Aktion“). Eine offene Linie, die an
/// <see cref="FromS"/> seitlich von der Strecke abzweigt und bei <see cref="ToS"/> wieder einmündet. Sie hat einen eigenen
/// Boden: Wer dort zu Hause ist, spart Zeit, alle anderen verlieren auf dem fremden Boden meist mehr, als die kürzere Linie bringt.
/// Gassen (<see cref="MaxRadius"/>) passen nur für schmale Wagen (Pizza-Roller, Mäher).
/// Während ein Wagen auf der Abkürzung ist, läuft sein Fortschritt gleichmäßig von <see cref="FromS"/> nach <see cref="ToS"/>.
/// </summary>
public sealed class TrackShortcut
{
    private readonly Vector2[] _points;
    private readonly float[] _dist;
    private readonly RaceTrack _track;

    internal TrackShortcut(RaceTrack track, float from, float to, int side, IReadOnlyList<Vector2> via, float bend, float halfWidth, TrackSurface surface, float maxRadius, string key)
    {
        _track = track;
        FromS = from * track.Length;
        ToS = to * track.Length;
        if (ToS <= FromS) throw new ArgumentException("Abkürzung darf nicht über die Startlinie führen", nameof(to));
        Side = side;
        HalfWidth = halfWidth;
        Surface = surface;
        MaxRadius = maxRadius;
        Key = key;
        EntryHint = track.HintAt(FromS);
        ExitHint = track.HintAt(ToS);

        // Anfang und Ende liegen auf der Strecke (ein Drittel der Breite zur Abzweigseite), dazu je ein Hilfspunkt kurz dahinter
        // bzw. davor knapp neben der Bande: So zweigt die Abkürzung flach ab wie eine Ausfahrt. Dazwischen der Weg (ohne Angabe gerade).
        var cps = new List<Vector2>
        {
            track.ToWorld(FromS, side * track.HalfWidth * 0.35f),
            track.ToWorld(FromS + 10f, side * (track.HalfWidth + halfWidth * 0.6f)),
        };
        // Ohne Wegpunkte: ein Mittelpunkt zwischen Sehne und Bogen der Strecke; <paramref name="bend"/> 0 = gerade Sehne, 1 = am Rand der Strecke.
        var exitRamp = track.ToWorld(ToS - 10f, side * (track.HalfWidth + halfWidth * 0.6f));
        if (via.Count == 0)
        {
            var chordMid = (cps[1] + exitRamp) / 2f;
            var arcMid = track.ToWorld((FromS + ToS) / 2f, side * (track.HalfWidth + halfWidth + 6f));
            cps.Add(Vector2.Lerp(chordMid, arcMid, Math.Clamp(bend, 0f, 1f)));
        }
        else cps.AddRange(via);
        cps.Add(exitRamp);
        cps.Add(track.ToWorld(ToS, side * track.HalfWidth * 0.35f));
        var pts = new List<Vector2>();
        int n = cps.Count;
        for (int i = 0; i < n - 1; i++)
        {
            Vector2 p0 = cps[Math.Max(i - 1, 0)], p1 = cps[i], p2 = cps[i + 1], p3 = cps[Math.Min(i + 2, n - 1)];
            int steps = Math.Max(2, (int)MathF.Ceiling(Vector2.Distance(p1, p2) / 2f));
            for (int k = 0; k < steps; k++) pts.Add(CatmullRom(p0, p1, p2, p3, k / (float)steps));
        }
        pts.Add(cps[^1]);
        _points = pts.ToArray();
        _dist = new float[_points.Length];
        for (int i = 1; i < _points.Length; i++) _dist[i] = _dist[i - 1] + Vector2.Distance(_points[i - 1], _points[i]);
        Length = _dist[^1];
        MainSpan = ToS - FromS;
    }

    /// <summary>Textschlüssel-Teil (z. B. „PARK“), für Schilder und Meldungen.</summary>
    public string Key { get; }
    public float FromS { get; }
    public float ToS { get; }
    /// <summary>Strecke, die die Abkürzung auf der Hauptlinie ersetzt.</summary>
    public float MainSpan { get; }
    /// <summary>Länge der Abkürzung selbst.</summary>
    public float Length { get; }
    public float HalfWidth { get; }
    public TrackSurface Surface { get; }
    /// <summary>Größter Wagenradius, der hindurchpasst; <see cref="float.MaxValue"/> = alle.</summary>
    public float MaxRadius { get; }
    /// <summary>Seite der Abzweigung (+1 rechts, −1 links).</summary>
    public int Side { get; }
    public bool IsAlley => MaxRadius < 10f;
    internal int EntryHint { get; }
    internal int ExitHint { get; }
    public int SampleCount => _points.Length;
    public Vector2 Sample(int i) => _points[Math.Clamp(i, 0, _points.Length - 1)];

    public bool Fits(float radius) => radius <= MaxRadius;

    /// <summary>Höhe der Abkürzung: gleitet von der Höhe der Abzweigung zur Höhe der Einmündung (Strecken mit Höhe, 5.16).</summary>
    public float HeightAt(float along)
    {
        float t = Length > 0f ? Math.Clamp(along / Length, 0f, 1f) : 0f;
        float h0 = _track.HeightAt(FromS), h1 = _track.HeightAt(ToS);
        return h0 + (h1 - h0) * t;
    }

    private readonly List<(float At, float Lateral, float Size)> _blocks = new();
    /// <summary>Hindernisse auf der Abkürzung (Anteil 0..1 der Länge, Versatz, Größe), z. B. Kistenstapel in der Lagerhalle.</summary>
    public IReadOnlyList<(float At, float Lateral, float Size)> Blocks => _blocks;

    public TrackShortcut Block(float at, float lateral, float size = 1.6f)
    {
        _blocks.Add((at, lateral, size));
        return this;
    }

    /// <summary>Weltpunkt aus Weg auf der Abkürzung und seitlichem Versatz.</summary>
    public Vector2 ToWorld(float along, float lateral) => PointAt(along) + RightAt(along) * lateral;

    /// <summary>Projektion auf die Abkürzung: zurückgelegte Meter darauf, seitlicher Versatz (rechts positiv).</summary>
    public readonly record struct Projection(float Along, float Lateral, float Distance);

    public Projection Project(Vector2 p)
    {
        float best = float.MaxValue, along = 0f, lateral = 0f;
        for (int i = 0; i < _points.Length - 1; i++)
        {
            Vector2 a = _points[i], b = _points[i + 1], ab = b - a;
            float len2 = ab.LengthSquared();
            float t = len2 > 1e-6f ? Math.Clamp(Vector2.Dot(p - a, ab) / len2, 0f, 1f) : 0f;
            var q = a + ab * t;
            float d = Vector2.DistanceSquared(p, q);
            if (d >= best) continue;
            best = d;
            along = _dist[i] + (_dist[i + 1] - _dist[i]) * t;
            var dir = len2 > 1e-6f ? Vector2.Normalize(ab) : Vector2.UnitX;
            lateral = Vector2.Dot(p - q, new Vector2(-dir.Y, dir.X));
        }
        return new Projection(along, lateral, MathF.Sqrt(best));
    }

    public Vector2 PointAt(float along)
    {
        int i = IndexAt(along, out float t);
        return i >= _points.Length - 1 ? _points[^1] : Vector2.Lerp(_points[i], _points[i + 1], t);
    }

    public Vector2 DirectionAt(float along)
    {
        int i = Math.Min(IndexAt(along, out _), _points.Length - 2);
        var d = _points[i + 1] - _points[i];
        return d.LengthSquared() > 1e-6f ? Vector2.Normalize(d) : Vector2.UnitX;
    }

    public Vector2 RightAt(float along)
    {
        var d = DirectionAt(along);
        return new Vector2(-d.Y, d.X);
    }

    /// <summary>Fortschritt auf der Hauptstrecke, der zu <paramref name="along"/> gehört.</summary>
    public float MainS(float along) => FromS + MainSpan * Math.Clamp(along / Length, 0f, 1f);

    private int IndexAt(float along, out float t)
    {
        along = Math.Clamp(along, 0f, Length);
        int lo = 0, hi = _points.Length - 1;
        while (lo < hi)
        {
            int mid = (lo + hi + 1) / 2;
            if (_dist[mid] <= along) lo = mid; else hi = mid - 1;
        }
        if (lo >= _points.Length - 1) { t = 0f; return _points.Length - 1; }
        float seg = _dist[lo + 1] - _dist[lo];
        t = seg > 1e-6f ? (along - _dist[lo]) / seg : 0f;
        return lo;
    }

    private static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
    {
        float t2 = t * t, t3 = t2 * t;
        return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }
}
