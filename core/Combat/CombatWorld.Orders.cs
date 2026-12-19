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
    /// <summary>
    /// So weit seitlich der Schusslinie darf ein Kunde stehen, damit die Automatik seine Sorte nimmt. Gesucht wird
    /// entlang der Schussrichtung bis zur Wurfweite (Codex-Prüfung K8): Das Pad zielt immer auf einen Punkt 10 m vor
    /// dem Wagen, ein Kreis um diesen Punkt fand Kunden dahinter nie.
    /// </summary>
    public const float AutoFlavorCustomerRadius = 3f;
    /// <summary>So weit seitlich der Schusslinie darf ein Zwerg mit Mütze stehen.</summary>
    public const float AutoFlavorEnemyRadius = 1.5f;
    /// <summary>Wurfweite des Softeis-Werfers (Tempo × Lebensdauer + Abstand vom Wagen), Suchlänge der Automatik.</summary>
    public const float AutoFlavorRange = SoftServeSpeed * 0.8f + 1.5f;
    /// <summary>Solo: Nach einem Druck auf Mausrad oder Sorten-Taste ruht die Automatik so lange (GDD 12).</summary>
    public const float ManualFlavorHold = 4f;
    /// <summary>Restzeit, in der solo die von Hand gewählte Sorte gilt.</summary>
    public float ManualFlavorTimer { get; private set; }
    public int FlavorSwitches { get; private set; }
    public CustomerField Customers { get; } = new();
    /// <summary>Bedient: Trinkgeld für den Lauf (zählt der Lieferstopp-Direktor).</summary>
    public event Action<int>? CustomerServed;
    public event Action? CustomerLost;
    /// <summary>Nur für Tests und Bots: keine Kunden.</summary>
    public bool CustomersEnabled { get; set; } = true;

    private void TickOrders(in VehicleSnapshot v, Vector2 aim, bool flavorButton, float dt)
    {
        bool pressed = flavorButton && !_flavorWasDown;
        bool released = !flavorButton && _flavorWasDown;
        _flavorWasDown = flavorButton;
        if (IsDrivingSchool)
        {
            // Fahrschulwagen: die Taste hält das Schild des Fahrlehrers hoch (solo hält die Automatik es sofort hoch).
            if (pressed) RaiseSign();
            TickInstructor(v, dt);
        }
        else if (IsTractor && (flavorButton || released))
        {
            // Traktor: tippen wirft den Korb als Mulch-Wolke auf den Zielpunkt, halten presst einen Heuballen.
            BasketButton(v.Pos, aim, flavorButton, released, dt);
            if (AutoFlavor) ManualFlavorTimer = ManualFlavorHold;
        }
        else if (pressed && IsPizza)
        {
            // Pizza-Roller: die Taste wirft die älteste Pizza aus dem Ofen als Frisbee auf den Zielpunkt.
            ThrowPizza(v, aim);
            if (AutoFlavor) ManualFlavorTimer = ManualFlavorHold;
        }
        else if (pressed && IsFireEngine)
        {
            // Feuerwehr: die Taste wechselt die Düse (breit, gebündelt, Stoß).
            CycleNozzle();
            if (AutoFlavor) ManualFlavorTimer = ManualFlavorHold;
        }
        else if (pressed)
        {
            // Von Hand geht immer, auch solo (GDD 12: „automatisch, zusätzlich von Hand per Mausrad“).
            Flavor = IceFlavors.Next(Flavor);
            FlavorSwitches++;
            if (AutoFlavor) ManualFlavorTimer = ManualFlavorHold;
        }
        else if (AutoFlavor)
        {
            if (ManualFlavorTimer > 0f) ManualFlavorTimer = MathF.Max(0f, ManualFlavorTimer - dt);
            else
            {
                if (IsTractor) AutoEmptyBasket(v.Pos, aim);
                if (IsPizza) AutoThrowPizza(v);
                if (IsFireEngine) AutoNozzle(v, dt);
                var want = IsTractor || IsPizza || IsFireEngine ? IceFlavor.None : IsGarbageTruck ? AutoBinFor(v.Pos, aim) : IsLimo ? AutoGiftFor(v.Pos, aim) : AutoFlavorFor(v.Pos, aim);
                if (want != IceFlavor.None && want != Flavor)
                {
                    Flavor = want;
                    FlavorSwitches++;
                }
            }
        }

        _troopTimer -= dt;
        if (_troopTimer <= 0f)
        {
            _troopTimer = TroopSeconds;
            _troopFlavor = IceFlavors.FromIndex((int)Rng.Range(0f, IceFlavors.Count));
        }

        TickBand(dt);

        int lost = Customers.Update(dt);
        for (int i = 0; i < lost; i++)
        {
            Report.OrdersMissed++;
            CustomerLost?.Invoke();
        }

        // Fahrschulwagen: keine Kunden, die Ansagen des Fahrlehrers ersetzen sie.
        if (!CustomersEnabled || !SpawningEnabled || IsDrivingSchool) return;
        _customerTimer -= dt;
        if (_customerTimer > 0f) return;
        // Feierabendwelle: eigener Zufall, damit die übrige Runde mit und ohne Ereignis gleich verläuft.
        _customerTimer = RushActive ? _eventRng.Range(RushIntervalMin, RushIntervalMax) : Rng.Range(CustomerIntervalMin, CustomerIntervalMax);
        // Von der Bimmel gerufen: näher am Wagen und hat sie schon gehört.
        bool called = TakeChimeCall(out float callMin, out float callMax);
        int waiting = Customers.Waiting;
        if (waiting >= MaxWaitingNow) return;
        float patience = IsFireEngine ? FirePatience : CustomerField.Patience; // Feuerwehr: Lauben brennen länger
        if (RushActive) patience = MathF.Min(patience, RushPatience);
        var flavor = IceFlavors.FromIndex((int)Rng.Range(0f, IceFlavors.Count));
        if (called)
        {
            float a = Rng.Range(0f, MathF.Tau);
            SpawnCustomerAt(v.Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * Rng.Range(callMin, callMax), flavor, patience, true);
            return;
        }
        // Zwei Kunden auf verschiedenen Seiten (Gutachten 11.12.2026, Punkt 6): Der Schütze wählt, wen er bedient,
        // und damit, wohin der Fahrer lenkt. Wartet schon einer, kommt der neue auf die andere Seite.
        float side = waiting == 1 ? -WaitingSide(v) : Rng.NextFloat() < 0.5f ? -1f : 1f;
        SpawnCustomerAt(SidePos(v, side), flavor, patience, false);
        if (waiting == 0 && PairedCustomers && !RushActive)
        {
            // Index der Sorte ist (int)flavor − 1; +1 oder +2 ergibt immer eine andere Sorte.
            var other = IceFlavors.FromIndex((int)flavor + Math.Min(1, (int)Rng.Range(0f, 2f)));
            SpawnCustomerAt(SidePos(v, -side), other, patience, false);
        }
    }

    /// <summary>Kunden kommen als Paar links und rechts des Wagens (Standard). Aus nur für Bot-Vergleiche.</summary>
    public bool PairedCustomers { get; set; } = true;

    private void SpawnCustomerAt(Vector2 p, IceFlavor flavor, float patience, bool heard)
    {
        float lim = ArenaHalfExtent - 6f;
        Customers.Spawn(Vector2.Clamp(p, new Vector2(-lim), new Vector2(lim)), flavor, patience, heard);
    }

    /// <summary>Stelle 24–42 m vom Wagen auf einer Seite (+1 rechts, −1 links), eher schräg voraus als hinten.</summary>
    private Vector2 SidePos(in VehicleSnapshot v, float side)
    {
        float t = Rng.Range(-0.35f, 1.05f); // von leicht zurück bis gut 60° voraus
        Vector2 dir = v.Right * side * MathF.Cos(t) + v.Forward * MathF.Sin(t);
        return v.Pos + dir * Rng.Range(24f, 42f);
    }

    /// <summary>Seite des (ersten) wartenden Kunden: +1 rechts, −1 links.</summary>
    private float WaitingSide(in VehicleSnapshot v)
    {
        foreach (ref readonly var c in Customers.Items)
            if (c.State == CustomerState.Waiting) return Vector2.Dot(c.Pos - v.Pos, v.Right) >= 0f ? 1f : -1f;
        return 1f;
    }

    /// <summary>
    /// Sorte, die die Solo-Automatik wählt (None = nichts ändern): erst ein wartender Kunde nahe der Schusslinie vom
    /// Wagen <paramref name="origin"/> Richtung <paramref name="aim"/> in Wurfweite, sonst der erste Zwerg mit Mütze,
    /// den der Schuss auf dieser Linie träfe.
    /// </summary>
    public IceFlavor AutoFlavorFor(Vector2 origin, Vector2 aim, bool customersOnly = false)
    {
        Vector2 dir = aim - origin;
        if (dir.LengthSquared() < 0.01f) return IceFlavor.None;
        dir = Vector2.Normalize(dir);
        float bestAlong = float.MaxValue;
        IceFlavor want = IceFlavor.None;
        foreach (ref readonly var c in Customers.Items)
        {
            if (c.State != CustomerState.Waiting) continue;
            if (OnLine(origin, dir, c.Pos, AutoFlavorCustomerRadius, out float along) && along < bestAlong)
            {
                bestAlong = along;
                want = c.Wants;
            }
        }
        if (want != IceFlavor.None || customersOnly) return want;
        foreach (ref readonly var e in Enemies.Items)
        {
            if (e.Cap == IceFlavor.None) continue;
            if (OnLine(origin, dir, e.Pos, AutoFlavorEnemyRadius, out float along) && along < bestAlong)
            {
                bestAlong = along;
                want = e.Cap;
            }
        }
        return want;
    }

    private static bool OnLine(Vector2 origin, Vector2 dir, Vector2 p, float maxSide, out float along)
    {
        Vector2 to = p - origin;
        along = Vector2.Dot(to, dir);
        if (along < 0f || along > AutoFlavorRange) return false;
        float side = MathF.Abs(to.X * dir.Y - to.Y * dir.X);
        return side <= maxSide;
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

    /// <summary>Ein Geschoss hat einen Kunden getroffen: Softeis, Lieferpizza (Pizza-Roller) oder Wasser (Feuerwehr).</summary>
    private void Serve(int i, Projectile p)
    {
        if (IsPizza) { DeliverPizza(i, p.Heat); return; }
        if (IsFireEngine) { Douse(i, p.Heat); return; }
        Serve(i, p.Flavor);
    }

    /// <summary>Kunde bekommt diese Sorte (Softeis, Gabe, Tonne, Mulch).</summary>
    private void Serve(int i, IceFlavor flavor)
    {
        ref var c = ref Customers[i];
        if (flavor != c.Wants)
        {
            c.Patience = MathF.Max(0.01f, c.Patience - CustomerField.WrongFlavorPenalty);
            c.StateTimer = 0.6f; // kurz „Bäh!“ zeigen, bleibt aber wartend
            if (!_practicing) Report.WrongOrders++;
            return;
        }
        c.State = CustomerState.Happy;
        c.StateTimer = CustomerField.ShowSeconds;
        if (_practicing)
        {
            // Hof: nur die Freude zeigen, keine Belohnung (die Runde hat noch nicht begonnen).
            PracticeServed?.Invoke();
            return;
        }
        Report.OrdersServed++;
        AddSpecialCharge(SpecialChargePerOrder + (IsLimo ? BouquetChargePerGuest : 0f));
        if (IsLimo) GuestsServed++;
        Resources.AddFuel(CustomerFuel);
        _xpRemainder += CustomerXp * Stats[StatId.XpGain];
        int whole = (int)_xpRemainder;
        _xpRemainder -= whole;
        if (whole > 0) Resources.AddXp(whole);
        if (c.Heard) OnChimeCustomerServed();
        int eventTips = ServedForEvents(ref c);
        CustomerServed?.Invoke(CustomerTips + (c.Heard ? ChimeBonusTips : 0) + _serveBonusTips + eventTips);
    }

}
