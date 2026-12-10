using System;
using System.Collections.Generic;
using System.Numerics;

namespace ZweiAmSteuer.Core.Race;

/// <summary>Bauwerk entlang der Strecke (Umsetzungsplan 5.16): Brücke (hoch, mit Geländer statt Böschung) oder Tunnel (Decke über der Fahrbahn).</summary>
public enum TrackStructureKind : byte
{
    Bridge,
    Tunnel,
}

/// <summary>Brücke oder Tunnel von <see cref="From"/> bis <see cref="To"/> (Anteil der Runde 0..1).</summary>
public readonly record struct TrackStructure(TrackStructureKind Kind, float From, float To);

/// <summary>
/// Höhe der Strecke (Umsetzungsplan 5.16, Sebastian 10.12.2026: „Höhe gleich mitbauen“). <c>core/Race</c> bleibt 2D: Die Höhe ist
/// eine Zusatzspur entlang der Mittellinie, dazu Schanzen quer auf der Fahrbahn. Sie wirkt über die Steigung aufs Tempo und
/// lässt Wagen an Kuppen und Schanzen abheben (siehe <see cref="RaceSimulation"/>). Die Strecke darf sich selbst kreuzen,
/// wenn die beiden Stellen weit genug übereinander liegen (Brücke über die eigene Strecke).
/// </summary>
public sealed partial class RaceTrack
{
    /// <summary>Länge einer Schanze in Fahrtrichtung und ihre Höhe an der Kante.</summary>
    public const float RampLength = 7f;
    public const float RampRise = 2.2f;
    /// <summary>So weit müssen zwei Stellen übereinander liegen, damit sie sich kreuzen dürfen (Brücke über die eigene Strecke).</summary>
    public const float CrossingClearance = 6f;

    private float[]? _height;
    private readonly List<TrackStructure> _structures = new();
    private readonly List<(float S, float Lateral, float HalfWidth)> _ramps = new();

    public IReadOnlyList<TrackStructure> Structures => _structures;

    /// <summary>Hat die Strecke ein Höhenprofil?</summary>
    public bool HasHeight => _height != null;

    /// <summary>
    /// Höhenprofil aus Stützstellen: abwechselnd Anteil der Runde (aufsteigend, 0..1) und Höhe in Metern. Zwischen zwei Stützstellen
    /// läuft die Höhe weich (Kosinus), an jeder Stützstelle ist die Strecke kurz waagerecht: Kuppen und Senken. Vor der ersten und
    /// nach der letzten Stützstelle geht es über die Startlinie hinweg weiter.
    /// </summary>
    public RaceTrack Heights(params float[] atHeight)
    {
        if (atHeight.Length < 2 || atHeight.Length % 2 != 0) throw new ArgumentException("Paare aus Anteil und Höhe", nameof(atHeight));
        int k = atHeight.Length / 2;
        var at = new float[k];
        var h = new float[k];
        for (int i = 0; i < k; i++)
        {
            at[i] = atHeight[i * 2];
            h[i] = atHeight[i * 2 + 1];
            if (i > 0 && at[i] <= at[i - 1]) throw new ArgumentException("Stützstellen aufsteigend angeben", nameof(atHeight));
        }
        _height = new float[_points.Length + 1];
        for (int i = 0; i <= _points.Length; i++)
        {
            float f = _dist[i] / Length;
            // Nächste Stützstelle links und rechts (im Kreis).
            int next = 0;
            while (next < k && at[next] <= f) next++;
            int prev = next - 1;
            float a0, a1, h0, h1;
            if (prev < 0) { a0 = at[k - 1] - 1f; h0 = h[k - 1]; } else { a0 = at[prev]; h0 = h[prev]; }
            if (next >= k) { a1 = at[0] + 1f; h1 = h[0]; } else { a1 = at[next]; h1 = h[next]; }
            float t = a1 > a0 ? (f - a0) / (a1 - a0) : 0f;
            _height[i] = h0 + (h1 - h0) * (1f - MathF.Cos(MathF.PI * Math.Clamp(t, 0f, 1f))) / 2f;
        }
        return this;
    }

    /// <summary>Kurze, steile Kuppe (Buckel) um <paramref name="at"/>: Wer schnell ist, hebt ab. Wird zum Profil addiert.</summary>
    public RaceTrack Hump(float at, float height, float length = 14f)
    {
        _height ??= new float[_points.Length + 1];
        float c = at * Length;
        for (int i = 0; i <= _points.Length; i++)
        {
            float d = MathF.Abs(Delta(c, _dist[i]));
            if (d >= length / 2f) continue;
            _height[i] += height * (1f + MathF.Cos(MathF.PI * d / (length / 2f))) / 2f;
        }
        return this;
    }

    /// <summary>Schanze quer auf der Fahrbahn: Keil von <see cref="RampLength"/> m, der an der Kante <see cref="RampRise"/> m hoch ist.</summary>
    public RaceTrack Ramp(float at, float lateral, float halfWidth = 2.6f)
    {
        _ramps.Add((at * Length, lateral, halfWidth));
        AddFeature(new TrackFeature(TrackFeatureKind.Ramp, at, lateral, halfWidth));
        return this;
    }

    public RaceTrack Bridge(float from, float to) { _structures.Add(new TrackStructure(TrackStructureKind.Bridge, from, to)); return this; }
    public RaceTrack Tunnel(float from, float to) { _structures.Add(new TrackStructure(TrackStructureKind.Tunnel, from, to)); return this; }

    /// <summary>Index der Mittellinie bei <paramref name="s"/>, als Startwert für <see cref="Project"/> (eindeutig auch an Kreuzungen).</summary>
    public int HintAt(float s) => IndexAt(s, out _);

    /// <summary>Höhe der Mittellinie bei <paramref name="s"/> Metern, kubisch (Hermite) zwischen den Abtastpunkten: glatt, auch in der Steigung.</summary>
    public float HeightAt(float s)
    {
        if (_height == null) return 0f;
        int i = IndexAt(s, out float t);
        var (h1, h2, m1, m2, seg) = Hermite(i);
        float t2 = t * t, t3 = t2 * t;
        return (2f * t3 - 3f * t2 + 1f) * h1 + (t3 - 2f * t2 + t) * seg * m1 + (-2f * t3 + 3f * t2) * h2 + (t3 - t2) * seg * m2;
    }

    /// <summary>
    /// Steigung (Höhe je Meter in Fahrtrichtung) bei <paramref name="s"/>, als Ableitung von <see cref="HeightAt"/>. Sie ändert
    /// sich stetig: So hebt ein Wagen nur an echten Kuppen ab (Tempo² × Krümmung > Schwerkraft), nicht an jedem Abtastpunkt.
    /// </summary>
    public float SlopeAt(float s)
    {
        if (_height == null) return 0f;
        int i = IndexAt(s, out float t);
        var (h1, h2, m1, m2, seg) = Hermite(i);
        if (seg <= 1e-6f) return 0f;
        float t2 = t * t;
        float d = (6f * t2 - 6f * t) * h1 + (3f * t2 - 4f * t + 1f) * seg * m1 + (-6f * t2 + 6f * t) * h2 + (3f * t2 - 2f * t) * seg * m2;
        return d / seg;
    }

    /// <summary>Höhen an Anfang und Ende des Abschnitts <paramref name="i"/> und die Steigungen dort (aus den Nachbarn, mit echten Abständen).</summary>
    private (float H1, float H2, float M1, float M2, float Seg) Hermite(int i)
    {
        int n = _points.Length;
        float H(int k) => _height![((k % n) + n) % n];
        float D(int k) { k = ((k % n) + n) % n; return _dist[k + 1] - _dist[k]; }
        float d0 = D(i - 1), d1 = D(i), d2 = D(i + 1);
        float m1 = d0 + d1 > 1e-6f ? (H(i + 1) - H(i - 1)) / (d0 + d1) : 0f;
        float m2 = d1 + d2 > 1e-6f ? (H(i + 2) - H(i)) / (d1 + d2) : 0f;
        return (H(i), H(i + 1), m1, m2, d1);
    }

    /// <summary>Boden unter einem Punkt der Fahrbahn: Profil plus Schanzen.</summary>
    public float GroundAt(float s, float lateral) => HeightAt(s) + RampAt(s, lateral);

    /// <summary>Steigung einer Schanze an dieser Stelle (0 = keine).</summary>
    public float RampSlopeAt(float s, float lateral) => RampAt(s, lateral) > 0f ? RampRise / RampLength : 0f;

    /// <summary>Höhe einer Schanze an dieser Stelle (0 = keine).</summary>
    public float RampAt(float s, float lateral)
    {
        foreach (var (rs, lat, half) in _ramps)
        {
            if (MathF.Abs(lateral - lat) > half) continue;
            float d = Delta(rs, s);
            if (d < 0f || d > RampLength) continue;
            return RampRise * d / RampLength;
        }
        return 0f;
    }

    public bool IsTunnel(float s) => InStructure(s, TrackStructureKind.Tunnel);
    public bool IsBridge(float s) => InStructure(s, TrackStructureKind.Bridge);

    private bool InStructure(float s, TrackStructureKind kind)
    {
        float f = Wrap(s) / Length;
        foreach (var st in _structures)
            if (st.Kind == kind && f >= st.From && f <= st.To) return true;
        return false;
    }

    /// <summary>Höchste und tiefste Stelle des Profils (für Tests und Kamera).</summary>
    public (float Min, float Max) HeightRange()
    {
        if (_height == null) return (0f, 0f);
        float lo = float.MaxValue, hi = float.MinValue;
        foreach (float h in _height) { lo = MathF.Min(lo, h); hi = MathF.Max(hi, h); }
        return (lo, hi);
    }
}
