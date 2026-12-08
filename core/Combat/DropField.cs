using System;
using System.Numerics;

namespace ZweiAmSteuer.Core.Combat;

public enum DropKind : byte
{
    XpBlue,
    XpGreen,
    XpGold,
    /// <summary>Benzinkanister, +30 % Tank.</summary>
    Fuel,
    /// <summary>Kleiner Reserve-Kanister, +10 % Tank (Gummiband-Schutz).</summary>
    ReserveFuel,
    /// <summary>Evolutions-Kiste (Belohnung des 1. Bosses, GDD 7.1).</summary>
    EvolutionCrate,
    /// <summary>Werkzeugkasten: repariert den Wagen um <see cref="CombatWorld.RepairKitFraction"/> (Testrunde 07.12.2026).</summary>
    RepairKit,
}

public struct Drop
{
    public Vector2 Pos;
    public DropKind Kind;
    public bool Attracted;
}

/// <summary>
/// XP-Eiswürfel und Kanister auf dem Boden (GDD 8.1, Aufgabe 1.10). Das Fahrzeug sammelt im Nahbereich selbst ein;
/// angezogene Drops (Magnet-Radius oder XP-Staubsauger) fliegen zum Fahrzeug.
/// </summary>
public sealed class DropField
{
    public const int Capacity = 1200;
    public const float PickupRadius = 2.4f;
    public const float MagnetRadius = 5f;
    public const float AttractSpeed = 24f;

    private readonly Drop[] _items = new Drop[Capacity];

    public int Count { get; private set; }
    public ReadOnlySpan<Drop> Items => _items.AsSpan(0, Count);

    public static int XpValue(DropKind k) => k switch
    {
        DropKind.XpBlue => 1,
        DropKind.XpGreen => 5,
        DropKind.XpGold => 12,
        _ => 0,
    };

    /// <summary>Alle Drops entfernen (Testskripte).</summary>
    public void Clear() => Count = 0;

    public bool Spawn(Vector2 pos, DropKind kind)
    {
        if (Count >= Capacity)
        {
            // Voll: ältesten kleinen XP-Drop überschreiben statt nichts zu droppen.
            if (kind is DropKind.XpBlue) return false;
            _items[0] = new Drop { Pos = pos, Kind = kind };
            return true;
        }
        _items[Count++] = new Drop { Pos = pos, Kind = kind };
        return true;
    }

    /// <summary>XP-Staubsauger (GDD 6): zieht alle XP-Drops in einem Kegel an.</summary>
    public int Vacuum(Vector2 origin, Vector2 dir, float range, float halfAngle)
    {
        int n = 0;
        float cosHalf = MathF.Cos(halfAngle);
        for (int i = 0; i < Count; i++)
        {
            ref var d = ref _items[i];
            if (XpValue(d.Kind) == 0) continue;
            Vector2 to = d.Pos - origin;
            float len = to.Length();
            if (len > range || len < 1e-3f) continue;
            if (Vector2.Dot(to / len, dir) < cosHalf) continue;
            if (!d.Attracted) n++;
            d.Attracted = true;
        }
        return n;
    }

    /// <summary>Zieht an und sammelt ein. Ruft <paramref name="onPickup"/> pro eingesammeltem Drop auf.</summary>
    public void Update(Vector2 vehiclePos, float dt, Action<DropKind> onPickup, float magnetRadius = MagnetRadius)
    {
        for (int i = Count - 1; i >= 0; i--)
        {
            ref var d = ref _items[i];
            Vector2 to = vehiclePos - d.Pos;
            float dist = to.Length();
            if (dist <= PickupRadius)
            {
                var kind = d.Kind;
                _items[i] = _items[--Count];
                onPickup(kind);
                continue;
            }
            if (dist <= magnetRadius) d.Attracted = true;
            if (d.Attracted) d.Pos += to / dist * MathF.Min(dist, AttractSpeed * dt);
        }
    }

    /// <summary>Gast: Drops aus einem Host-Snapshot übernehmen (nur zur Anzeige).</summary>
    public void LoadReplica(ReadOnlySpan<Drop> drops)
    {
        Count = Math.Min(drops.Length, Capacity);
        drops[..Count].CopyTo(_items);
    }
}
