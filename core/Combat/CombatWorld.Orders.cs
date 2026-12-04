using System;
using System.Numerics;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>
/// Aufgaben des Schützen neben dem Zielen (Entscheidung 04.12.2026): Eissorte wechseln gegen farbige Mützen und
/// Bestellungen von Kunden am Wegesrand durch die Klappe werfen. Kunden stehen verteilt in der Arena, der Fahrer
/// muss den Schützen also in Wurfweite bringen.
/// </summary>
public sealed partial class CombatWorld
{
    /// <summary>Ab hier tragen Zwerge farbige Mützen.</summary>
    public const float FlavorCapsFrom = 45f;
    /// <summary>Ein Trupp in einer Farbe kommt so lange, dann wechselt die Farbe.</summary>
    public const float TroopSeconds = 12f;
    public const float FirstCustomerAt = 40f;
    public const float CustomerIntervalMin = 14f;
    public const float CustomerIntervalMax = 22f;
    public const int MaxWaitingCustomers = 2;
    public const float CustomerFuel = 0.08f;
    public const int CustomerXp = 12;
    public const int CustomerTips = 3;

    private bool _flavorWasDown;
    private IceFlavor _troopFlavor = IceFlavor.Strawberry;
    private float _troopTimer = TroopSeconds;
    private float _customerTimer = FirstCustomerAt;

    public IceFlavor Flavor { get; set; } = IceFlavor.Strawberry;

    /// <summary>
    /// Solo-Doppelsteuerung (entschieden 04.12.2026, docs/SOLO-PRUEFUNG.md): Die Sorte stellt sich selbst auf den
    /// Wunsch eines Kunden nahe am Zielpunkt oder die Mütze des Zwergs unter dem Zielpunkt ein. Im Duo aus.
    /// </summary>
    public bool AutoFlavor { get; set; }
    /// <summary>So nah am Zielpunkt muss ein Kunde stehen, damit die Automatik seine Sorte nimmt.</summary>
    public const float AutoFlavorCustomerRadius = 6f;
    /// <summary>So nah am Zielpunkt muss ein Zwerg mit Mütze stehen.</summary>
    public const float AutoFlavorEnemyRadius = 4f;
    public int FlavorSwitches { get; private set; }
    public CustomerField Customers { get; } = new();
    /// <summary>Bedient: Trinkgeld für den Lauf (zählt der Lieferstopp-Direktor).</summary>
    public event Action<int>? CustomerServed;
    public event Action? CustomerLost;
    /// <summary>Nur für Tests und Bots: keine Kunden.</summary>
    public bool CustomersEnabled { get; set; } = true;

    private void TickOrders(in VehicleSnapshot v, Vector2 aim, bool flavorButton, float dt)
    {
        if (AutoFlavor)
        {
            var want = AutoFlavorFor(aim);
            if (want != IceFlavor.None && want != Flavor)
            {
                Flavor = want;
                FlavorSwitches++;
            }
        }
        else if (flavorButton && !_flavorWasDown)
        {
            Flavor = IceFlavors.Next(Flavor);
            FlavorSwitches++;
        }
        _flavorWasDown = flavorButton;

        _troopTimer -= dt;
        if (_troopTimer <= 0f)
        {
            _troopTimer = TroopSeconds;
            _troopFlavor = IceFlavors.FromIndex((int)Rng.Range(0f, IceFlavors.Count));
        }

        int lost = Customers.Update(dt);
        for (int i = 0; i < lost; i++)
        {
            Report.OrdersMissed++;
            CustomerLost?.Invoke();
        }

        if (!CustomersEnabled || !SpawningEnabled) return;
        _customerTimer -= dt;
        if (_customerTimer > 0f) return;
        _customerTimer = Rng.Range(CustomerIntervalMin, CustomerIntervalMax);
        if (Customers.Waiting >= MaxWaitingCustomers) return;
        float a = Rng.Range(0f, MathF.Tau);
        float r = Rng.Range(24f, 42f);
        var p = v.Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r;
        float lim = ArenaHalfExtent - 6f;
        p = Vector2.Clamp(p, new Vector2(-lim), new Vector2(lim));
        Customers.Spawn(p, IceFlavors.FromIndex((int)Rng.Range(0f, IceFlavors.Count)));
    }

    /// <summary>Sorte, die die Solo-Automatik für diesen Zielpunkt wählt (None = nichts ändern).</summary>
    public IceFlavor AutoFlavorFor(Vector2 aim)
    {
        float best = AutoFlavorCustomerRadius * AutoFlavorCustomerRadius;
        IceFlavor want = IceFlavor.None;
        foreach (ref readonly var c in Customers.Items)
        {
            if (c.State != CustomerState.Waiting) continue;
            float d = Vector2.DistanceSquared(c.Pos, aim);
            if (d < best) { best = d; want = c.Wants; }
        }
        if (want != IceFlavor.None) return want;
        best = AutoFlavorEnemyRadius * AutoFlavorEnemyRadius;
        foreach (ref readonly var e in Enemies.Items)
        {
            if (e.Cap == IceFlavor.None) continue;
            float d = Vector2.DistanceSquared(e.Pos, aim);
            if (d < best) { best = d; want = e.Cap; }
        }
        return want;
    }

    /// <summary>Mützenfarbe für einen neuen Zwerg: meist die des aktuellen Trupps.</summary>
    private IceFlavor NextCap()
    {
        if (Time < FlavorCapsFrom) return IceFlavor.None;
        float roll = Rng.NextFloat();
        if (roll < 0.2f) return IceFlavor.None;
        if (roll < 0.75f) return _troopFlavor;
        return IceFlavors.FromIndex((int)Rng.Range(0f, IceFlavors.Count));
    }

    /// <summary>Ein Softeis hat einen Kunden getroffen.</summary>
    private void Serve(int i, IceFlavor flavor)
    {
        ref var c = ref Customers[i];
        if (flavor != c.Wants)
        {
            c.Patience = MathF.Max(0.01f, c.Patience - CustomerField.WrongFlavorPenalty);
            c.StateTimer = 0.6f; // kurz „Bäh!“ zeigen, bleibt aber wartend
            Report.WrongOrders++;
            return;
        }
        c.State = CustomerState.Happy;
        c.StateTimer = CustomerField.ShowSeconds;
        Report.OrdersServed++;
        Resources.AddFuel(CustomerFuel);
        _xpRemainder += CustomerXp * Stats[StatId.XpGain];
        int whole = (int)_xpRemainder;
        _xpRemainder -= whole;
        if (whole > 0) Resources.AddXp(whole);
        CustomerServed?.Invoke(CustomerTips);
    }

}
