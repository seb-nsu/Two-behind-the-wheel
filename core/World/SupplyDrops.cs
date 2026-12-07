using System;
using System.Numerics;
using ZweiAmSteuer.Core.Combat;

namespace ZweiAmSteuer.Core.World;

/// <summary>Ein Nachschub-Abwurf: <paramref name="Count"/> Wurfgegenstände einer Sorte an <paramref name="Pos"/>.</summary>
public readonly record struct SupplyDrop(Vector2 Pos, DepotKind Kind, int Count);

/// <summary>
/// Nachschub während der Runde (Sebastian, 06.12.2026): Neben den festen Lagerplätzen fallen in unregelmäßigen Abständen
/// Wurfgegenstände irgendwo auf die Karte, damit es sich nicht lohnt, an einem Fass-Lager zu campen. Abwürfe landen nie
/// direkt am Wagen (man soll hinfahren) und nicht in unerreichbarer Ferne. Nur der Host würfelt; der Gast bekommt den
/// Abwurf als Netz-Ereignis.
/// </summary>
public sealed class SupplyDrops
{
    public const float FirstDelay = 25f;
    public const float MinInterval = 20f;
    public const float MaxInterval = 32f;
    public const float MinDistance = 35f;
    public const float MaxDistance = 100f;
    /// <summary>So lange zeigt die Minikarte einen Abwurf an.</summary>
    public const float MarkerTime = 25f;

    private float _timer = FirstDelay;

    /// <summary>Wie viele Abwürfe es in dieser Runde gab.</summary>
    public int Dropped { get; private set; }

    /// <summary>Letzter Abwurf und wie lange er noch auf der Minikarte steht.</summary>
    public SupplyDrop? Last { get; private set; }
    public float LastAge { get; private set; } = float.MaxValue;

    /// <summary>
    /// Läuft die Uhr ab, wird ein Abwurf gewürfelt. <paramref name="isFree"/> sagt, ob dort Platz ist (Strand bzw.
    /// Campingplatz); <paramref name="camping"/> tauscht Fässer gegen Gasflaschen und lässt Strandsachen weg.
    /// </summary>
    public SupplyDrop? Tick(float dt, Vector2 vehicle, float halfExtent, DeterministicRandom rng, Func<Vector2, bool> isFree, bool camping = false) =>
        Tick(dt, vehicle, halfExtent, rng, isFree, camping ? BiomeId.Camping : BiomeId.Beach);

    /// <summary>Wie oben, Sorten nach Biom: Kleingarten wirft Düngersäcke, Benzinfässer und Kühlboxen ab.</summary>
    public SupplyDrop? Tick(float dt, Vector2 vehicle, float halfExtent, DeterministicRandom rng, Func<Vector2, bool> isFree, BiomeId biome)
    {
        LastAge += dt;
        _timer -= dt;
        if (_timer > 0f) return null;
        _timer = rng.Range(MinInterval, MaxInterval);
        if (!TryPick(vehicle, halfExtent, rng, isFree, out var pos)) return null;
        var drop = new SupplyDrop(pos, PickKind(rng, biome), 0);
        drop = drop with { Count = drop.Kind == DepotKind.BeachBalls ? 2 : 3 };
        Dropped++;
        Last = drop;
        LastAge = 0f;
        return drop;
    }

    /// <summary>Gast: Abwurf vom Host übernehmen (nur für die Minikarte).</summary>
    public void Receive(SupplyDrop drop)
    {
        Dropped++;
        Last = drop;
        LastAge = 0f;
    }

    public bool MarkerVisible => Last != null && LastAge < MarkerTime;

    private static DepotKind PickKind(DeterministicRandom rng, BiomeId biome)
    {
        float r = rng.NextFloat();
        if (biome == BiomeId.Camping) return r < 0.6f ? DepotKind.Propane : DepotKind.Coolers;
        if (biome == BiomeId.Volcano) return r < 0.4f ? DepotKind.Magma : r < 0.8f ? DepotKind.Barrels : DepotKind.Coolers;
        if (biome == BiomeId.Harbour) return r < 0.45f ? DepotKind.FishBarrels : r < 0.8f ? DepotKind.Barrels : DepotKind.Coolers;
        if (biome == BiomeId.Garden) return r < 0.5f ? DepotKind.Fertilizer : r < 0.8f ? DepotKind.Barrels : DepotKind.Coolers;
        if (r < 0.45f) return DepotKind.Barrels;
        if (r < 0.65f) return DepotKind.Coolers;
        if (r < 0.82f) return DepotKind.Sunscreen;
        return DepotKind.BeachBalls;
    }

    private static bool TryPick(Vector2 vehicle, float halfExtent, DeterministicRandom rng, Func<Vector2, bool> isFree, out Vector2 pos)
    {
        float lim = halfExtent - 20f;
        for (int tries = 0; tries < 40; tries++)
        {
            float a = rng.Range(0f, MathF.Tau), d = rng.Range(MinDistance, MaxDistance);
            var p = vehicle + new Vector2(MathF.Cos(a), MathF.Sin(a)) * d;
            if (MathF.Abs(p.X) > lim || MathF.Abs(p.Y) > lim || !isFree(p)) continue;
            pos = p;
            return true;
        }
        pos = default;
        return false;
    }
}

/// <summary>
/// Langsamer Nachschub an den festen Lagerplätzen (Sebastian, 06.12.2026): Fehlt an einem Lagerplatz etwas, kommt
/// alle <see cref="RefillTime"/> Sekunden ein Teil zurück, bis der Haufen wieder voll ist. Wer ein Lager leer räumt,
/// muss also eine Weile woanders suchen.
/// </summary>
public sealed class DepotRefill
{
    public const float RefillTime = 45f;

    private readonly Depot[] _depots;
    private readonly float[] _timers;

    public DepotRefill(Depot[] depots)
    {
        _depots = depots;
        _timers = new float[depots.Length];
    }

    public int Refilled { get; private set; }

    /// <summary>
    /// <paramref name="present"/> sagt, wie viele Teile an Lagerplatz i noch liegen. Gibt den Lagerplatz zurück, der in
    /// diesem Tick ein Teil zurückbekommt (höchstens einer pro Tick), sonst −1.
    /// </summary>
    public int Tick(float dt, Func<int, int> present)
    {
        int result = -1;
        for (int i = 0; i < _depots.Length; i++)
        {
            if (present(i) >= _depots[i].Count) { _timers[i] = 0f; continue; }
            _timers[i] += dt;
            if (result < 0 && _timers[i] >= RefillTime)
            {
                _timers[i] = 0f;
                result = i;
                Refilled++;
            }
        }
        return result;
    }
}
