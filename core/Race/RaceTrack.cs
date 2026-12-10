using System;
using System.Collections.Generic;
using System.Numerics;

namespace ZweiAmSteuer.Core.Race;

/// <summary>Bodenzone entlang der Strecke: von <see cref="From"/> bis <see cref="To"/> (Anteil der Runde 0..1), quer von <see cref="LatMin"/> bis <see cref="LatMax"/> (Meter, links negativ).</summary>
public readonly record struct SurfaceZone(float From, float To, float LatMin, float LatMax, TrackSurface Surface);

/// <summary>Was auf der Strecke steht (GDD 12.2): Kühlboxen mit Sonderkarten, Sonnencreme-Spuren, Sandburgen, Krabben.</summary>
public enum TrackFeatureKind : byte
{
    /// <summary>Reihe Kühlboxen quer über die Strecke; Durchfahren gibt eine Sonderkarte.</summary>
    ItemRow,
    /// <summary>Sonnencreme-Spur: kurzer Turbo.</summary>
    BoostPad,
    /// <summary>Sandburg: bremst hart und zerfällt, baut sich nach einer Weile wieder auf.</summary>
    SandCastle,
    /// <summary>Strandkrabbe läuft quer über die Strecke hin und her; wer sie trifft, dreht sich.</summary>
    Crab,
    /// <summary>Schanze (Surfbrett, Bretter auf Bierbänken, Schubkarre …): Wagen hebt ab. Höhe steckt in <see cref="RaceTrack.RampAt"/>.</summary>
    Ramp,
    /// <summary>Gummiding (Wasserball, Hüpfburg, Hochzeitstorte, Autoscooter-Poller): Wagen prallen ab, ohne sich zu drehen. Rollt langsam quer.</summary>
    Bumper,
    /// <summary>Fontäne (Lava-Geysir, Sektfontäne, Gartenschlauch …): blubbert kurz vorher und schleudert dann jeden Wagen darüber in die Luft.</summary>
    Geyser,
    /// <summary>Schwenkarm quer über die Fahrbahn (Rasensprenger, Kranhaken): wer getroffen wird, dreht sich.</summary>
    Sweeper,
    /// <summary>Klappbrücke: die beiden Klappen heben sich regelmäßig. Schnelle Wagen springen über den Spalt, langsame fallen ins Wasser.</summary>
    Drawbridge,
}

/// <summary>Ein Ding auf der Strecke: Ort als Anteil der Runde und seitlicher Versatz in Metern.</summary>
public readonly record struct TrackFeature(TrackFeatureKind Kind, float At, float Lateral, float Size = 0f);

/// <summary>
/// Geschlossene Rennstrecke aus einer Mittellinie (GDD 12.2). Die Kontrollpunkte werden mit Catmull-Rom geglättet und
/// alle ~2 m abgetastet. Jede Position lässt sich auf die Strecke projizieren (Fortschritt in Metern, seitlicher Versatz),
/// daraus folgen Rundenzählung, Platzierung, Boden und Randbegrenzung. Enginefrei; Godot baut daraus nur das Bild.
/// </summary>
public sealed partial class RaceTrack
{
    private readonly Vector2[] _points;
    private readonly float[] _dist;
    private readonly List<SurfaceZone> _zones = new();
    private readonly List<TrackFeature> _features = new();
    private readonly List<TrackShortcut> _shortcuts = new();

    public RaceTrack(RaceTrackId id, IReadOnlyList<Vector2> controlPoints, float halfWidth, float sampleSpacing = 2f)
    {
        if (controlPoints.Count < 4) throw new ArgumentException("Mindestens 4 Kontrollpunkte", nameof(controlPoints));
        Id = id;
        HalfWidth = halfWidth;
        var pts = new List<Vector2>();
        int n = controlPoints.Count;
        for (int i = 0; i < n; i++)
        {
            Vector2 p0 = controlPoints[(i - 1 + n) % n], p1 = controlPoints[i], p2 = controlPoints[(i + 1) % n], p3 = controlPoints[(i + 2) % n];
            int steps = Math.Max(2, (int)MathF.Ceiling(Vector2.Distance(p1, p2) / sampleSpacing));
            for (int k = 0; k < steps; k++) pts.Add(CatmullRom(p0, p1, p2, p3, k / (float)steps));
        }
        _points = pts.ToArray();
        _dist = new float[_points.Length + 1];
        for (int i = 0; i < _points.Length; i++)
            _dist[i + 1] = _dist[i] + Vector2.Distance(_points[i], _points[(i + 1) % _points.Length]);
        Length = _dist[_points.Length];
    }

    public RaceTrackId Id { get; }
    public float HalfWidth { get; }
    /// <summary>Länge einer Runde in Metern.</summary>
    public float Length { get; }
    public int SampleCount => _points.Length;
    public IReadOnlyList<SurfaceZone> Zones => _zones;
    public IReadOnlyList<TrackFeature> Features => _features;
    public IReadOnlyList<TrackShortcut> Shortcuts => _shortcuts;

    /// <summary>
    /// Seite des Innenfelds (+1 rechts, −1 links). Bei einer geschlossenen Strecke ohne Kreuzung liegt das Innenfeld
    /// überall auf derselben Seite der Fahrtrichtung, auch in Gegenkurven.
    /// </summary>
    public int InnerSide
    {
        get
        {
            float area = 0f;
            for (int i = 0; i < _points.Length; i++)
            {
                var a = _points[i];
                var b = _points[(i + 1) % _points.Length];
                area += a.X * b.Y - b.X * a.Y;
            }
            // Rechts von (dx, dz) ist (-dz, dx); bei positiver Fläche (gegen den Uhrzeigersinn in X/Z) liegt das Innere rechts.
            return area > 0f ? 1 : -1;
        }
    }

    /// <summary>Grundboden außerhalb aller Zonen.</summary>
    public TrackSurface BaseSurface { get; init; } = TrackSurface.Asphalt;

    public Vector2 Sample(int i) => _points[((i % _points.Length) + _points.Length) % _points.Length];

    public RaceTrack AddZone(SurfaceZone z) { _zones.Add(z); return this; }
    public RaceTrack AddFeature(TrackFeature f) { _features.Add(f); return this; }

    /// <summary>
    /// Abkürzung durchs Innenfeld von <paramref name="from"/> bis <paramref name="to"/> (Anteil der Runde). Der Weg wird so
    /// gebogen, dass er <paramref name="ratio"/> mal so lang ist wie das Stück Strecke, das er ersetzt (soweit die Sehne das
    /// zulässt): So lässt sich einstellen, für welchen Boden sich die Abkürzung lohnt. <paramref name="maxRadius"/> begrenzt,
    /// welche Wagen hindurchpassen (Gasse).
    /// </summary>
    public TrackShortcut AddShortcut(string key, float from, float to, float halfWidth, TrackSurface surface, float ratio, float maxRadius = float.MaxValue, int side = 0)
    {
        float lo = 0f, hi = 0.95f;
        // Bei einer Acht (Strecke kreuzt sich über eine Brücke) gibt es kein einheitliches Innenfeld: Seite dann angeben.
        int s = side != 0 ? side : InnerSide;
        TrackShortcut Make(float bend) => new(this, from, to, s, Array.Empty<Vector2>(), bend, halfWidth, surface, maxRadius, key);
        var sc = Make(0f);
        if (sc.Length < sc.MainSpan * ratio)
        {
            for (int i = 0; i < 18; i++)
            {
                float mid = (lo + hi) / 2f;
                if (Make(mid).Length < sc.MainSpan * ratio) lo = mid; else hi = mid;
            }
            sc = Make(hi);
        }
        _shortcuts.Add(sc);
        return sc;
    }

    /// <summary>Punkt auf der Mittellinie bei <paramref name="s"/> Metern (läuft im Kreis).</summary>
    public Vector2 PointAt(float s)
    {
        int i = IndexAt(s, out float t);
        return Vector2.Lerp(_points[i], _points[(i + 1) % _points.Length], t);
    }

    /// <summary>Fahrtrichtung (Einheitsvektor) bei <paramref name="s"/>.</summary>
    public Vector2 DirectionAt(float s)
    {
        int i = IndexAt(s, out _);
        var d = _points[(i + 1) % _points.Length] - _points[i];
        return d.LengthSquared() > 1e-6f ? Vector2.Normalize(d) : Vector2.UnitX;
    }

    /// <summary>Rechte Seite (in Fahrtrichtung) bei <paramref name="s"/>; positiver Versatz liegt rechts.</summary>
    public Vector2 RightAt(float s)
    {
        var d = DirectionAt(s);
        // Godot-Ebene (X, Z), Y nach oben: rechts von (dx, dz) ist (-dz, dx).
        return new Vector2(-d.Y, d.X);
    }

    /// <summary>Weltpunkt aus Fortschritt und seitlichem Versatz.</summary>
    public Vector2 ToWorld(float s, float lateral) => PointAt(s) + RightAt(s) * lateral;

    /// <summary>Projektion einer Position auf die Strecke.</summary>
    public readonly record struct Projection(float S, float Lateral, int Index);

    /// <summary>
    /// Nächster Punkt der Mittellinie. Mit <paramref name="hint"/> (letzter Index) wird nur in der Nähe gesucht,
    /// sonst über die ganze Strecke.
    /// </summary>
    public Projection Project(Vector2 p, int hint = -1)
    {
        int n = _points.Length;
        int from, count;
        if (hint < 0) { from = 0; count = n; }
        else { from = hint - 25; count = 51; }

        float best = float.MaxValue;
        int bestI = 0;
        float bestT = 0f;
        for (int k = 0; k < count; k++)
        {
            int i = ((from + k) % n + n) % n;
            Vector2 a = _points[i], b = _points[(i + 1) % n];
            Vector2 ab = b - a;
            float len2 = ab.LengthSquared();
            float t = len2 > 1e-6f ? Math.Clamp(Vector2.Dot(p - a, ab) / len2, 0f, 1f) : 0f;
            float d = Vector2.DistanceSquared(p, a + ab * t);
            if (d < best) { best = d; bestI = i; bestT = t; }
        }
        Vector2 a0 = _points[bestI], b0 = _points[(bestI + 1) % n];
        float s = _dist[bestI] + (_dist[bestI + 1] - _dist[bestI]) * bestT;
        Vector2 dir = b0 - a0;
        dir = dir.LengthSquared() > 1e-6f ? Vector2.Normalize(dir) : Vector2.UnitX;
        var right = new Vector2(-dir.Y, dir.X);
        float lateral = Vector2.Dot(p - (a0 + (b0 - a0) * bestT), right);
        return new Projection(Wrap(s), lateral, bestI);
    }

    /// <summary>Boden an Fortschritt und Versatz; spätere Zonen liegen über früheren.</summary>
    public TrackSurface SurfaceAt(float s, float lateral)
    {
        float f = Wrap(s) / Length;
        for (int i = _zones.Count - 1; i >= 0; i--)
        {
            var z = _zones[i];
            if (lateral < z.LatMin || lateral > z.LatMax) continue;
            bool inside = z.From <= z.To ? f >= z.From && f <= z.To : f >= z.From || f <= z.To;
            if (inside) return z.Surface;
        }
        return BaseSurface;
    }

    /// <summary>Wie stark die Strecke auf den nächsten <paramref name="ahead"/> Metern abbiegt (Radiant, mit Vorzeichen: positiv = links).</summary>
    public float TurnAhead(float s, float ahead)
    {
        var d0 = DirectionAt(s);
        var d1 = DirectionAt(s + ahead);
        float a0 = MathF.Atan2(-d0.X, -d0.Y), a1 = MathF.Atan2(-d1.X, -d1.Y);
        return WrapAngle(a1 - a0);
    }

    public float Wrap(float s)
    {
        s %= Length;
        return s < 0f ? s + Length : s;
    }

    /// <summary>Kürzester Abstand entlang der Strecke von <paramref name="from"/> nach <paramref name="to"/> (−L/2..L/2).</summary>
    public float Delta(float from, float to)
    {
        float d = Wrap(to - from);
        return d > Length / 2f ? d - Length : d;
    }

    private int IndexAt(float s, out float t)
    {
        s = Wrap(s);
        int lo = 0, hi = _points.Length - 1;
        while (lo < hi)
        {
            int mid = (lo + hi + 1) / 2;
            if (_dist[mid] <= s) lo = mid; else hi = mid - 1;
        }
        float seg = _dist[lo + 1] - _dist[lo];
        t = seg > 1e-6f ? (s - _dist[lo]) / seg : 0f;
        return lo;
    }

    internal static float WrapAngle(float a)
    {
        while (a > MathF.PI) a -= 2f * MathF.PI;
        while (a < -MathF.PI) a += 2f * MathF.PI;
        return a;
    }

    private static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
    {
        float t2 = t * t, t3 = t2 * t;
        return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }
}
