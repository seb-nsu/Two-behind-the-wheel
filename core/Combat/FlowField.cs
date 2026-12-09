using System;
using System.Collections.Generic;
using System.Numerics;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>
/// Flow-Field für die Horde (Grafik- und Gegnerplan 09.12.2026): Gegner laufen um Hindernisse (Hecken, Container,
/// Buden, Wohnwagen) herum, statt sich an ihnen festzulaufen. Ein Raster (1,5 m) um das Ziel herum, gefüllt per
/// Dijkstra vom Ziel aus (8 Nachbarn, Kosten 10/14, keine Ecken schneiden). Ein Gegner fragt nur seine Zelle ab, das
/// kostet pro Gegner und Tick fast nichts; das Feld wird höchstens alle <see cref="RebuildSeconds"/> neu gerechnet
/// und nur, wenn es überhaupt Hindernisse gibt. Wo der gerade Weg kaum länger ist als der Weg im Feld, läuft der
/// Gegner direkt (kein Zickzack über offene Flächen).
/// </summary>
public sealed class FlowField
{
    public const float CellSize = 1.5f;
    /// <summary>So weit reicht das Feld um das Ziel; weiter weg laufen Gegner direkt (sie sind ohnehin nicht zu sehen).</summary>
    public const float Radius = 60f;
    /// <summary>Hindernisse werden um einen Gegner-Radius vergrößert, damit niemand an der Kante hängen bleibt.</summary>
    public const float Inflate = 0.45f;
    public const float RebuildSeconds = 0.25f;
    /// <summary>Ist der Weg im Feld höchstens so viel länger als die Luftlinie, geht der Gegner direkt.</summary>
    public const float DetourTolerance = 1.12f;
    /// <summary>So weit voraus muss die Luftlinie frei sein, damit ein Gegner sie nimmt.</summary>
    public const float LookAhead = 4f;

    private const ushort Unreached = ushort.MaxValue;
    private readonly float _half;
    private readonly int _n;
    private readonly byte[] _blocked;
    private readonly ushort[] _dist;
    private readonly PriorityQueue<int, int> _open = new();
    private int _x0, _z0, _x1, _z1;     // Fenster des letzten Laufs (Zellen, inklusive)
    private int _targetCell = -1;
    private float _timer;
    private bool _dirty;

    public FlowField(float arenaHalf)
    {
        _half = arenaHalf;
        _n = Math.Max(1, (int)MathF.Ceiling(2f * arenaHalf / CellSize));
        _blocked = new byte[_n * _n];
        _dist = new ushort[_n * _n];
        Array.Fill(_dist, Unreached);
    }

    /// <summary>Zellen, die gerade gesperrt sind (0 = keine Hindernisse, dann rechnet das Feld gar nicht).</summary>
    public int BlockedCells { get; private set; }
    /// <summary>Wie oft das Feld gerechnet wurde (Tests, Messung).</summary>
    public int Rebuilds { get; private set; }

    /// <summary>Sperrt ein gedrehtes Rechteck (Mitte, halbe Größe, Drehung um Y wie im Spiel). Mehrfach sperren zählt mit.</summary>
    public void AddBox(Vector2 center, Vector2 halfSize, float yaw) => Rasterize(center, halfSize, yaw, +1);

    /// <summary>Gibt ein mit <see cref="AddBox"/> gesperrtes Rechteck wieder frei (Prop zerbrochen oder gepackt).</summary>
    public void RemoveBox(Vector2 center, Vector2 halfSize, float yaw) => Rasterize(center, halfSize, yaw, -1);

    public bool IsBlocked(Vector2 pos) => CellOf(pos) is var c and >= 0 && _blocked[c] > 0;

    /// <summary>Einmal pro Tick vor der Bewegung: rechnet das Feld neu, wenn das Ziel die Zelle wechselt oder die Zeit um ist.</summary>
    public void Update(Vector2 target, float dt)
    {
        if (BlockedCells == 0) return;
        _timer -= dt;
        int cell = CellOf(target);
        if (cell < 0) return;
        if (cell == _targetCell && _timer > 0f && !_dirty) return;
        _timer = RebuildSeconds;
        _dirty = false;
        _targetCell = cell;
        Rebuild(cell);
    }

    /// <summary>
    /// Laufrichtung (Einheitsvektor) von <paramref name="pos"/> zum Ziel. <paramref name="to"/> ist Ziel minus Position,
    /// <paramref name="dist"/> seine Länge. Ohne Feld, außerhalb des Felds oder auf freier Strecke: Luftlinie.
    /// </summary>
    public Vector2 Steer(Vector2 pos, Vector2 to, float dist)
    {
        Vector2 direct = dist > 1e-4f ? to / dist : Vector2.Zero;
        if (BlockedCells == 0 || _targetCell < 0 || dist < 2f * CellSize || dist > Radius) return direct;
        int cell = CellOf(pos);
        if (cell < 0 || _blocked[cell] > 0 || _dist[cell] == Unreached || !InWindow(cell)) return direct;
        float path = _dist[cell] / 10f * CellSize;
        if (path <= dist * DetourTolerance + CellSize && ClearAhead(pos, direct, dist)) return direct;

        int cx = cell % _n, cz = cell / _n;
        int best = -1;
        int bestD = _dist[cell];
        for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dz == 0) continue;
                int nx = cx + dx, nz = cz + dz;
                if (!Passable(nx, nz)) continue;
                if (dx != 0 && dz != 0 && (!Passable(cx + dx, cz) || !Passable(cx, cz + dz))) continue;
                int nd = _dist[nz * _n + nx];
                if (nd < bestD) { bestD = nd; best = nz * _n + nx; }
            }
        if (best < 0) return direct;
        Vector2 aim = CellCenter(best) - pos;
        float len = aim.Length();
        return len > 1e-4f ? aim / len : direct;
    }

    /// <summary>Die nächsten Meter auf der Luftlinie frei? Sonst schneidet ein Gegner an einer Ecke durch das Hindernis.</summary>
    private bool ClearAhead(Vector2 pos, Vector2 dir, float dist)
    {
        float reach = MathF.Min(dist, LookAhead);
        for (float t = CellSize * 0.5f; t <= reach; t += CellSize * 0.5f)
            if (CellOf(pos + dir * t) is var c and >= 0 && _blocked[c] > 0) return false;
        return true;
    }

    private bool Passable(int x, int z) =>
        x >= _x0 && x <= _x1 && z >= _z0 && z <= _z1 && _blocked[z * _n + x] == 0 && _dist[z * _n + x] != Unreached;

    private bool InWindow(int cell)
    {
        int x = cell % _n, z = cell / _n;
        return x >= _x0 && x <= _x1 && z >= _z0 && z <= _z1;
    }

    private void Rebuild(int start)
    {
        Rebuilds++;
        // Altes Fenster zurücksetzen, neues um das Ziel legen.
        for (int z = _z0; z <= _z1; z++)
            Array.Fill(_dist, Unreached, z * _n + _x0, Math.Max(0, _x1 - _x0 + 1));
        int r = (int)MathF.Ceiling(Radius / CellSize) + 1;
        int sx = start % _n, sz = start / _n;
        _x0 = Math.Max(0, sx - r); _x1 = Math.Min(_n - 1, sx + r);
        _z0 = Math.Max(0, sz - r); _z1 = Math.Min(_n - 1, sz + r);

        _open.Clear();
        _dist[start] = 0;
        _open.Enqueue(start, 0);
        while (_open.TryDequeue(out int c, out int d))
        {
            if (d > _dist[c]) continue;
            int cx = c % _n, cz = c / _n;
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dz == 0) continue;
                    int nx = cx + dx, nz = cz + dz;
                    if (nx < _x0 || nx > _x1 || nz < _z0 || nz > _z1) continue;
                    int n = nz * _n + nx;
                    if (_blocked[n] > 0) continue;
                    bool diag = dx != 0 && dz != 0;
                    if (diag && (_blocked[cz * _n + nx] > 0 || _blocked[nz * _n + cx] > 0)) continue;
                    int nd = d + (diag ? 14 : 10);
                    if (nd >= Unreached || nd >= _dist[n]) continue;
                    _dist[n] = (ushort)nd;
                    _open.Enqueue(n, nd);
                }
        }
    }

    private void Rasterize(Vector2 center, Vector2 halfSize, float yaw, int delta)
    {
        var h = halfSize + new Vector2(Inflate);
        float c = MathF.Cos(yaw), s = MathF.Sin(yaw);
        // Achsen des Rechtecks in der XZ-Ebene (Drehung um Y wie in Godot: x' = x·cos + z·sin, z' = −x·sin + z·cos).
        var ax = new Vector2(c, -s);
        var az = new Vector2(s, c);
        float ex = MathF.Abs(ax.X) * h.X + MathF.Abs(az.X) * h.Y;
        float ez = MathF.Abs(ax.Y) * h.X + MathF.Abs(az.Y) * h.Y;
        int x0 = Math.Max(0, (int)MathF.Floor((center.X - ex + _half) / CellSize));
        int x1 = Math.Min(_n - 1, (int)MathF.Floor((center.X + ex + _half) / CellSize));
        int z0 = Math.Max(0, (int)MathF.Floor((center.Y - ez + _half) / CellSize));
        int z1 = Math.Min(_n - 1, (int)MathF.Floor((center.Y + ez + _half) / CellSize));
        for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                var p = CellCenter(z * _n + x) - center;
                // Zelle gesperrt, wenn ihre Mitte im (vergrößerten) Rechteck liegt.
                if (MathF.Abs(Vector2.Dot(p, ax)) > h.X || MathF.Abs(Vector2.Dot(p, az)) > h.Y) continue;
                int i = z * _n + x;
                int before = _blocked[i];
                int after = Math.Clamp(before + delta, 0, 255);
                _blocked[i] = (byte)after;
                if (before == 0 && after > 0) BlockedCells++;
                else if (before > 0 && after == 0) BlockedCells--;
            }
        _dirty = true;
    }

    private int CellOf(Vector2 p)
    {
        int x = (int)MathF.Floor((p.X + _half) / CellSize);
        int z = (int)MathF.Floor((p.Y + _half) / CellSize);
        return x < 0 || z < 0 || x >= _n || z >= _n ? -1 : z * _n + x;
    }

    private Vector2 CellCenter(int cell) =>
        new((cell % _n + 0.5f) * CellSize - _half, (cell / _n + 0.5f) * CellSize - _half);
}
