using System;
using System.Collections.Generic;
using System.Numerics;
using ZweiAmSteuer.Core.Combat;

namespace ZweiAmSteuer.Core.Net;

/// <summary>
/// 150 ms Rewind-Toleranz für Schüsse und Greifhaken des Gasts (GDD 15.2). Der Host merkt sich die Gegner-Positionen
/// der letzten Ticks. Zielt der Gast auf einen Gegner, wie er ihn (verzögert) gesehen hat, sucht der Host diesen Gegner
/// in der Vergangenheit und verschiebt den Zielpunkt dorthin, wo derselbe Gegner jetzt steht.
/// </summary>
public sealed class LagCompensation
{
    /// <summary>9 Ticks bei 60 Hz = 150 ms.</summary>
    public const int MaxRewindTicks = 9;
    /// <summary>So nah muss der Zielpunkt damals an einem Gegner gelegen haben.</summary>
    public const float MatchRadius = 2.5f;

    private sealed class Frame
    {
        public uint Tick;
        public int Count;
        public readonly ushort[] Ids = new ushort[EnemyField.Capacity];
        public readonly Vector2[] Pos = new Vector2[EnemyField.Capacity];
    }

    private readonly Frame[] _frames = new Frame[MaxRewindTicks + 1];

    public LagCompensation()
    {
        for (int i = 0; i < _frames.Length; i++) _frames[i] = new Frame();
    }

    public int Compensated { get; private set; }

    /// <summary>Am Ende jedes Host-Ticks aufrufen.</summary>
    public void Record(uint tick, EnemyField enemies)
    {
        var f = _frames[tick % (uint)_frames.Length];
        f.Tick = tick;
        f.Count = enemies.Count;
        var items = enemies.Items;
        for (int i = 0; i < items.Length; i++)
        {
            f.Ids[i] = items[i].Id;
            f.Pos[i] = items[i].Pos;
        }
    }

    /// <summary>
    /// Zielpunkt eines Spielers, der die Welt bei <paramref name="viewTick"/> gesehen hat, auf jetzt umrechnen.
    /// Ohne Treffer in der Vergangenheit bleibt der Zielpunkt unverändert.
    /// </summary>
    public Vector2 CompensateAim(Vector2 aim, uint viewTick, uint nowTick, EnemyField current)
    {
        if (viewTick == 0 || viewTick >= nowTick) return aim;
        uint rewind = Math.Min(nowTick - viewTick, MaxRewindTicks);
        var f = _frames[(nowTick - rewind) % (uint)_frames.Length];
        if (f.Tick != nowTick - rewind) return aim;

        int best = -1;
        float bestD = MatchRadius * MatchRadius;
        for (int i = 0; i < f.Count; i++)
        {
            float d = Vector2.DistanceSquared(f.Pos[i], aim);
            if (d < bestD) { bestD = d; best = i; }
        }
        if (best < 0) return aim;
        int now = current.IndexOfId(f.Ids[best]);
        if (now < 0) return aim;
        Compensated++;
        return aim + (current[now].Pos - f.Pos[best]);
    }
}
