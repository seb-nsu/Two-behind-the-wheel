using System;
using System.Collections.Generic;
using System.Numerics;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>
/// 2D-Spatial-Hash auf der XZ-Ebene mit 4 × 4 m Zellen (GDD 15.1). Wird jeden Tick neu gefüllt,
/// arbeitet nur mit festen Arrays (keine Allokation pro Tick) und liefert Kandidaten für Abstandsprüfungen.
/// </summary>
public sealed class SpatialHashGrid
{
    private readonly int[] _head;
    private readonly int[] _next;
    private readonly int _mask;
    private readonly List<int> _visitedBuckets = new(32);

    public SpatialHashGrid(int capacity, float cellSize = 4f, int buckets = 4096)
    {
        if ((buckets & (buckets - 1)) != 0) throw new ArgumentException("Bucket-Anzahl muss Zweierpotenz sein", nameof(buckets));
        CellSize = cellSize;
        _head = new int[buckets];
        _next = new int[capacity];
        _mask = buckets - 1;
        Clear();
    }

    public float CellSize { get; }

    public void Clear() => Array.Fill(_head, -1);

    public void Insert(int index, Vector2 pos)
    {
        int b = Bucket(Cell(pos.X), Cell(pos.Y));
        _next[index] = _head[b];
        _head[b] = index;
    }

    /// <summary>Alle Einträge in Zellen, die den Kreis berühren (Kandidaten, Abstand prüft der Aufrufer).</summary>
    public void Query(Vector2 center, float radius, List<int> results)
    {
        results.Clear();
        _visitedBuckets.Clear();
        int x0 = Cell(center.X - radius), x1 = Cell(center.X + radius);
        int y0 = Cell(center.Y - radius), y1 = Cell(center.Y + radius);
        for (int cx = x0; cx <= x1; cx++)
        {
            for (int cy = y0; cy <= y1; cy++)
            {
                int b = Bucket(cx, cy);
                // Verschiedene Zellen können im selben Bucket landen: jeden Bucket nur einmal lesen.
                if (_visitedBuckets.Contains(b)) continue;
                _visitedBuckets.Add(b);
                for (int i = _head[b]; i >= 0; i = _next[i]) results.Add(i);
            }
        }
    }

    private int Cell(float v) => (int)MathF.Floor(v / CellSize);

    private int Bucket(int cx, int cy) => (int)(((uint)(cx * 73856093) ^ (uint)(cy * 19349663)) & (uint)_mask);
}
