using System;
using System.Numerics;

namespace ZweiAmSteuer.Core.Combat;

public enum CustomerState : byte { Waiting, Happy, Grumpy, Gone }

/// <summary>Kunde am Wegesrand: will eine Eissorte durch die Klappe zugeworfen bekommen.</summary>
public struct Customer
{
    public Vector2 Pos;
    public IceFlavor Wants;
    public float Patience;
    public float MaxPatience;
    public CustomerState State;
    /// <summary>Wie lange Happy/Grumpy noch angezeigt wird.</summary>
    public float StateTimer;
    public byte Id;
    /// <summary>Hat die Bimmel gehört (läuft zum Wagen, zählt beim Bedienen als Bimmel-Kunde).</summary>
    public bool Heard;
    /// <summary>VIP-Kunde (Schichtereignis): Gänge, die noch fehlen, mit dem aktuellen. 0 = normaler Kunde.</summary>
    public byte Courses;
    public readonly bool Vip => Courses > 0;
}

/// <summary>Bestellungen durch die Klappe (Entscheidung 04.12.2026): höchstens <see cref="Capacity"/> Kunden gleichzeitig.</summary>
public sealed class CustomerField
{
    public const int Capacity = 4;
    public const float Radius = 1.1f;
    public const float Patience = 25f;
    /// <summary>Falsche Sorte: der Kunde wird ungeduldiger.</summary>
    public const float WrongFlavorPenalty = 8f;
    public const float ShowSeconds = 1.5f;

    private readonly Customer[] _items = new Customer[Capacity];
    private byte _nextId;

    public int Count { get; private set; }
    public ReadOnlySpan<Customer> Items => _items.AsSpan(0, Count);
    public ref Customer this[int i] => ref _items[i];

    public int Waiting
    {
        get { int n = 0; for (int i = 0; i < Count; i++) if (_items[i].State == CustomerState.Waiting) n++; return n; }
    }

    /// <summary>Faktor auf die Geduld neuer Kunden (Schicht „Wochenendschicht“, Plan 7.3). 1 = normal.</summary>
    public float PatienceScale { get; set; } = 1f;

    public bool Spawn(Vector2 pos, IceFlavor wants, float patience = Patience, bool heard = false, byte courses = 0)
    {
        if (Count >= Capacity) return false;
        patience *= PatienceScale;
        _items[Count++] = new Customer { Pos = pos, Wants = wants, Patience = patience, MaxPatience = patience, Id = ++_nextId, Heard = heard, Courses = courses };
        return true;
    }

    /// <summary>Id des zuletzt erschienenen Kunden.</summary>
    public byte LastId => _nextId;

    /// <summary>Index des Kunden mit dieser Id, sonst -1.</summary>
    public int IndexOf(byte id)
    {
        for (int i = 0; i < Count; i++) if (_items[i].Id == id) return i;
        return -1;
    }

    /// <summary>Wartender Kunde, den ein Projektil an dieser Stelle trifft, sonst -1.</summary>
    public int HitTest(Vector2 pos, float radius)
    {
        float r = Radius + radius;
        for (int i = 0; i < Count; i++)
            if (_items[i].State == CustomerState.Waiting && Vector2.DistanceSquared(_items[i].Pos, pos) < r * r) return i;
        return -1;
    }

    /// <summary>Geduld runterzählen, Abgänge entfernen. Meldet Kunden, die ohne Eis gegangen sind.</summary>
    public int Update(float dt)
    {
        int walkedOff = 0;
        for (int i = Count - 1; i >= 0; i--)
        {
            ref var c = ref _items[i];
            if (c.State == CustomerState.Waiting)
            {
                c.Patience -= dt;
                if (c.Patience <= 0f)
                {
                    c.State = CustomerState.Gone;
                    c.StateTimer = ShowSeconds;
                    walkedOff++;
                }
                continue;
            }
            c.StateTimer -= dt;
            if (c.StateTimer <= 0f) _items[i] = _items[--Count];
        }
        return walkedOff;
    }

    public void LoadReplica(ReadOnlySpan<Customer> items)
    {
        Count = Math.Min(items.Length, Capacity);
        items[..Count].CopyTo(_items);
    }

    public void Clear() => Count = 0;
}
