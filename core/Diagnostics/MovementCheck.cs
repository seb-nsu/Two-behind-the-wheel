using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace ZweiAmSteuer.Core.Diagnostics;

public enum MovementFault : byte
{
    /// <summary>Kommt vorwärts, ohne sich dabei zu bewegen (kein Hoppeln, kein Wackeln).</summary>
    Sliding,
    /// <summary>Steht wie eingefroren da, obwohl nichts sie festhält. Entspricht der T-Pose bei Skelett-Figuren.</summary>
    RigidPose,
    /// <summary>Unterkante bleibt über dem Boden, ohne zu fliegen, zu springen oder zu klettern.</summary>
    Floating,
    /// <summary>Steckt im Boden.</summary>
    Sinking,
    /// <summary>Position springt von Bild zu Bild hin und her.</summary>
    Jitter,
    /// <summary>Ein Satz in einem einzigen Bild, schneller als jede erlaubte Bewegung.</summary>
    Jump,
}

/// <summary>Eine Figur in einem Bild, so wie sie gezeichnet wird.</summary>
/// <param name="Pose">Haltung ohne Ort: Drehung, Stauchung, Höhe über dem Boden, Lage der Einzelteile.</param>
/// <param name="Bottom">Höhe der Unterkante über dem Boden.</param>
/// <param name="Held">Gewollter Stillstand (eingefroren, betäubt): zählt nicht als starre Haltung.</param>
/// <param name="Airborne">Darf über dem Boden sein (fliegt, klettert, springt).</param>
/// <param name="Hidden">Darf im Boden stecken (gräbt).</param>
/// <param name="Shakes">Zittert als Ansage, das ist Absicht.</param>
public readonly record struct MovementSample(int Id, string Kind, Vector2 Ground, float Bottom, float[] Pose,
    bool Held = false, bool Airborne = false, bool Hidden = false, bool Shakes = false);

/// <param name="Peak">Größter Wert: m/s beim Rutschen, m beim Schweben und Sprung, Richtungswechsel beim Zittern.</param>
public readonly record struct MovementFinding(MovementFault Fault, string Kind, int Id, uint Tick, float Seconds, float Peak);

/// <summary>
/// Findet Rutschen, starre Haltung, Schweben, Zittern und Sprünge in den gezeichneten Lagen (nicht in der Logik).
/// Bild für Bild mit <see cref="Feed"/> füttern, am Ende <see cref="Finish"/>.
/// <para>Die Fehlerarten und die Idee „erst ab einer Mindestdauer zählen“ stammen aus cranebeaker/coop-anything,
/// <c>tools/animcheck</c>, Commit 0d47b39 (MIT). Neu geschrieben: Die Vorlage braucht Animationsnamen und Knochen, dieses
/// Spiel bewegt seine Figuren per Code als Ganzes. Statt „spielt eine Laufanimation?“ gilt hier „ändert sich die Haltung?“.</para>
/// </summary>
public sealed class MovementCheck
{
    public const float SlideSpeed = 0.8f, SlideSeconds = 0.4f;
    public const float RigidSeconds = 1.0f;
    public const float FloatHeight = 0.12f, FloatSeconds = 0.5f;
    public const float SinkDepth = 0.35f;
    public const int JitterWindow = 8, JitterReversals = 5;
    /// <summary>Kleinere Schritte sieht bei 960×540 niemand.</summary>
    public const float JitterStep = 0.02f;
    public const float JumpDistance = 1.5f;
    private const float PoseEpsilon = 0.0015f;

    private sealed class Track
    {
        public string Kind = "";
        public uint LastTick;
        public Vector2 Ground;
        public float[] Pose = Array.Empty<float>();
        public readonly Queue<Vector2> Steps = new();
        public readonly Dictionary<MovementFault, (uint Since, float Peak)> Open = new();
    }

    private readonly Dictionary<int, Track> _tracks = new();
    private readonly List<MovementFinding> _findings = new();
    private readonly float _dt;

    public MovementCheck(float dt = 1f / 60f) => _dt = dt;

    public int Samples { get; private set; }
    public IReadOnlyList<MovementFinding> Findings => _findings;
    /// <summary>Wie viele Bilder je Art gesehen wurden: Ohne Bilder heißt „keine Funde“ nichts.</summary>
    public Dictionary<string, int> SamplesByKind { get; } = new();

    public void Feed(uint tick, in MovementSample s)
    {
        Samples++;
        SamplesByKind[s.Kind] = SamplesByKind.GetValueOrDefault(s.Kind) + 1;
        if (!_tracks.TryGetValue(s.Id, out var t) || t.Kind != s.Kind || tick != t.LastTick + 1)
        {
            if (t != null) CloseAll(s.Id, t);
            _tracks[s.Id] = new Track { Kind = s.Kind, LastTick = tick, Ground = s.Ground, Pose = s.Pose };
            return;
        }
        Vector2 step = s.Ground - t.Ground;
        float moved = step.Length();
        bool still = SamePose(t.Pose, s.Pose);
        t.LastTick = tick;
        t.Ground = s.Ground;
        t.Pose = s.Pose;

        if (moved > JumpDistance)
        {
            _findings.Add(new MovementFinding(MovementFault.Jump, s.Kind, s.Id, tick, 0f, moved));
            t.Steps.Clear();
            CloseAll(s.Id, t);
            return;
        }
        Watch(s.Id, t, MovementFault.Sliding, tick, still && !s.Held && moved / _dt > SlideSpeed, moved / _dt, SlideSeconds);
        Watch(s.Id, t, MovementFault.RigidPose, tick, still && !s.Held && moved / _dt <= SlideSpeed, 0f, RigidSeconds);
        Watch(s.Id, t, MovementFault.Floating, tick, !s.Airborne && s.Bottom > FloatHeight, s.Bottom, FloatSeconds);
        Watch(s.Id, t, MovementFault.Sinking, tick, !s.Hidden && s.Bottom < -SinkDepth, -s.Bottom, FloatSeconds);

        t.Steps.Enqueue(step);
        if (t.Steps.Count > JitterWindow) t.Steps.Dequeue();
        int turns = s.Shakes ? 0 : Reversals(t.Steps);
        Watch(s.Id, t, MovementFault.Jitter, tick, turns >= JitterReversals, turns, 0f);
    }

    private static bool SamePose(float[] a, float[] b)
    {
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (MathF.Abs(a[i] - b[i]) > PoseEpsilon) return false;
        return true;
    }

    /// <summary>Richtungswechsel im Fenster. Zählt nur Schritte, die zurück gehen und groß genug sind, um sichtbar zu sein.</summary>
    private static int Reversals(Queue<Vector2> steps)
    {
        int n = 0;
        Vector2 prev = Vector2.Zero;
        foreach (var s in steps)
        {
            if (s.Length() >= JitterStep && prev.Length() >= JitterStep && Vector2.Dot(s, prev) < -0.5f * s.Length() * prev.Length()) n++;
            prev = s;
        }
        return n;
    }

    private void Watch(int id, Track t, MovementFault fault, uint tick, bool on, float value, float minSeconds)
    {
        if (on)
        {
            t.Open[fault] = t.Open.TryGetValue(fault, out var o) ? (o.Since, MathF.Max(o.Peak, value)) : (tick, value);
            return;
        }
        Close(id, t, fault, tick, minSeconds);
    }

    private void Close(int id, Track t, MovementFault fault, uint tick, float minSeconds)
    {
        if (!t.Open.Remove(fault, out var o)) return;
        float seconds = (tick - o.Since) * _dt;
        if (seconds + 1e-4f >= minSeconds) _findings.Add(new MovementFinding(fault, t.Kind, id, o.Since, seconds, o.Peak));
    }

    private static float MinSeconds(MovementFault f) => f switch
    {
        MovementFault.Sliding => SlideSeconds,
        MovementFault.RigidPose => RigidSeconds,
        MovementFault.Floating or MovementFault.Sinking => FloatSeconds,
        _ => 0f,
    };

    private void CloseAll(int id, Track t)
    {
        foreach (var f in t.Open.Keys.ToArray()) Close(id, t, f, t.LastTick + 1, MinSeconds(f));
    }

    /// <summary>Offene Funde abschließen (am Ende des Laufs).</summary>
    public void Finish()
    {
        foreach (var (id, t) in _tracks) CloseAll(id, t);
        _tracks.Clear();
    }

    /// <summary>Ergebnis als Liste, je Fehlerart und Figur eine Zeile, das Längste zuerst.</summary>
    public List<string> ToList()
    {
        var lines = new List<string>();
        foreach (var g in _findings.GroupBy(f => (f.Fault, f.Kind)).OrderBy(g => g.Key.Fault).ThenByDescending(g => g.Max(f => f.Seconds)))
        {
            var worst = g.OrderByDescending(f => f.Seconds).ThenByDescending(f => f.Peak).First();
            string unit = g.Key.Fault switch { MovementFault.Sliding => " m/s", MovementFault.Jitter => " Wechsel", MovementFault.RigidPose => "", _ => " m" };
            string peak = g.Key.Fault == MovementFault.RigidPose ? "" : FormattableString.Invariant($", höchstens {g.Max(f => f.Peak):0.00}{unit}");
            lines.Add(FormattableString.Invariant($"{Name(g.Key.Fault)} · {g.Key.Kind} · {g.Count()}-mal, längstens {worst.Seconds:0.0} s{peak}, zuerst bei Tick {g.Min(f => f.Tick)}"));
        }
        return lines;
    }

    public static string Name(MovementFault f) => f switch
    {
        MovementFault.Sliding => "Rutschen",
        MovementFault.RigidPose => "Starre Haltung",
        MovementFault.Floating => "Schweben",
        MovementFault.Sinking => "Einsinken",
        MovementFault.Jitter => "Zittern",
        _ => "Sprung",
    };
}
