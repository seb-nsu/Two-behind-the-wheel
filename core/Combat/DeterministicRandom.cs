namespace ZweiAmSteuer.Core.Combat;

/// <summary>Kleiner deterministischer Zufallsgenerator (xorshift32), gleich auf Host und Gast.</summary>
public sealed class DeterministicRandom
{
    private uint _state;

    public DeterministicRandom(uint seed) => _state = seed == 0 ? 0x9E3779B9u : seed;

    public uint NextUInt()
    {
        uint x = _state;
        x ^= x << 13;
        x ^= x >> 17;
        x ^= x << 5;
        _state = x;
        return x;
    }

    /// <summary>Gleichverteilt in [0, 1).</summary>
    public float NextFloat() => (NextUInt() >> 8) * (1f / 16777216f);

    public float Range(float min, float max) => min + (max - min) * NextFloat();

    /// <summary>Ganze Zahl 0 … n−1.</summary>
    public int NextInt(int n) => n <= 1 ? 0 : (int)(NextUInt() % (uint)n);

    /// <summary>Gleichverteilter Punkt in einem Kreis um den Ursprung.</summary>
    public System.Numerics.Vector2 InsideCircle(float radius)
    {
        float a = Range(0f, System.MathF.Tau);
        float r = radius * System.MathF.Sqrt(NextFloat());
        return new System.Numerics.Vector2(System.MathF.Cos(a), System.MathF.Sin(a)) * r;
    }
}
