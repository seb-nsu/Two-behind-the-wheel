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
    public int FlavorSwitches { get; private set; }
    public CustomerField Customers { get; } = new();
    /// <summary>Bedient: Trinkgeld für den Lauf (zählt der Lieferstopp-Direktor).</summary>
    public event Action<int>? CustomerServed;
    public event Action? CustomerLost;
    /// <summary>Nur für Tests und Bots: keine Kunden.</summary>
    public bool CustomersEnabled { get; set; } = true;

    private void TickOrders(in VehicleSnapshot v, bool flavorButton, float dt)
    {
        if (flavorButton && !_flavorWasDown)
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
