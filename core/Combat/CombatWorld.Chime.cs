using System;
using System.Numerics;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>Was ein Druck auf die Hupe mit der Bimmel gemacht hat.</summary>
public enum ChimeResult : byte
{
    /// <summary>Die Melodie läuft (neu angestimmt).</summary>
    Rung,
    /// <summary>Die Bimmel ist noch nicht wieder bereit: nur ein kurzes Hupen.</summary>
    CoolingDown,
    /// <summary>Der Wagen hat keine Bimmel (Müllwagen): nur Hupen.</summary>
    NoChime,
}

/// <summary>
/// Die Bimmel des Eiswagens als Spielelement (Spielgefühl Maßnahme 5, 07.12.2026, GDD 6.3/11.2.1). Hupe = Bimmel-Melodie:
/// <list type="bullet">
/// <item><b>Lockt Kunden:</b> Wartende Kunden im Umkreis bekommen Geduld zurück und laufen dem Wagen entgegen.
/// Wartet zu wenig Kundschaft, kommt gleich ein neuer Kunde in der Nähe dazu.</item>
/// <item><b>Lockt Gegner:</b> Gegner im Umkreis laufen während der Melodie schneller auf den Wagen zu (bündeln sich, gut zum Rammen
/// und für die Eiskugel, aber gefährlich bei wenig HP).</item>
/// <item><b>Bimmel-Kunde:</b> Wer die Bimmel gehört hat und bedient wird, gibt Extra-Trinkgeld (und Extrapunkte in der Kette).</item>
/// <item><b>Timing:</b> Danach braucht die Bimmel eine Pause. Wer zu früh oder ohne Kundschaft bimmelt, holt nur die Gegner.</item>
/// </list>
/// Solo und Duo gleich: jeder Spieler kann bimmeln. Rechnet auf Host/lokal; der Gast bekommt den Stand über den Snapshot.
/// </summary>
public sealed partial class CombatWorld
{
    public const float ChimeRadius = 50f;
    /// <summary>So lange spielt die Melodie (Kunden laufen, Gegner sind schneller).</summary>
    public const float ChimeDuration = 6f;
    /// <summary>Pause ab dem Anstimmen, bis die Bimmel wieder klingt.</summary>
    public const float ChimeCooldown = 20f;
    /// <summary>Geduld, die ein Kunde beim Hören zurückbekommt (höchstens bis voll).</summary>
    public const float ChimePatienceBonus = 10f;
    public const float ChimeWalkSpeed = 2.5f;
    /// <summary>So nah kommen Kunden höchstens an den Wagen heran (sonst stehen sie unter den Rädern).</summary>
    public const float ChimeWalkStop = 8f;
    /// <summary>Tempo-Faktor der Gegner im Umkreis während der Melodie.</summary>
    public const float ChimeLure = 1.25f;
    /// <summary>Ein gerufener Kunde erscheint nach so vielen Sekunden, näher als sonst.</summary>
    public const float ChimeCallDelay = 1.5f;
    public const float ChimeCallMin = 16f;
    public const float ChimeCallMax = 28f;
    /// <summary>Extra-Trinkgeld eines Bimmel-Kunden (zusätzlich zu <see cref="CustomerTips"/>).</summary>
    public const int ChimeBonusTips = 1;
    /// <summary>Bis hierhin (ab dem Anstimmen) muss ein Bimmel-Kunde bedient sein, sonst war die Bimmel umsonst.</summary>
    public const float ChimeServeWindow = 15f;

    private float _chimeWindow;
    private int _chimeServesAtRing;
    private bool _chimeCall;

    /// <summary>Restzeit der laufenden Melodie, 0 = still.</summary>
    public float ChimeTime { get; private set; }
    /// <summary>Restzeit bis zur nächsten Bimmel, 0 = bereit.</summary>
    public float ChimeCooldownLeft { get; private set; }
    public bool ChimeReady => HasChime && ChimeCooldownLeft <= 0f;
    /// <summary>Nur der Eiswagen hat die Bimmel; andere Wagen bekommen eigene Eigenheiten (GDD 4.2).</summary>
    public bool HasChime => IsIceCreamTruck && ChimeEnabled;
    /// <summary>Bimmel freigegeben (Schalter für Tests; seit 18.12.2026 gehört sie schon zur ersten Runde im Profil).</summary>
    public bool ChimeEnabled { get; set; } = true;
    /// <summary>Zählt hoch, wenn die Melodie angestimmt wird (Ton auf Host und Gast).</summary>
    public byte ChimeSeq { get; private set; }
    /// <summary>Gegner, die bei der letzten Bimmel im Umkreis waren.</summary>
    public int LastChimeLured { get; private set; }
    /// <summary>Kunden, die bei der letzten Bimmel im Umkreis waren oder gerufen wurden.</summary>
    public int LastChimeHeard { get; private set; }

    /// <summary>Ein Bimmel-Kunde wurde bedient.</summary>
    public event Action? ChimeCustomerServed;
    /// <summary>Gebimmelt, aber im Fenster keinen Bimmel-Kunden bedient.</summary>
    public event Action? ChimeWasted;

    /// <summary>Hupe gedrückt (Kante). Stimmt die Melodie an, wenn die Bimmel bereit ist.</summary>
    public ChimeResult Chime(Vector2 truckPos)
    {
        if (!HasChime) { Honk(truckPos); return ChimeResult.NoChime; }
        if (!ChimeReady) return ChimeResult.CoolingDown;
        CalmCustomer(truckPos, true);
        ChimeTime = ChimeDuration;
        ChimeCooldownLeft = ChimeCooldown * Stats[StatId.ChimeCooldown];
        StartChimeBass();
        _chimeWindow = ChimeServeWindow;
        _chimeServesAtRing = Report.ChimeServes;
        ChimeSeq++;
        Report.Chimes++;

        int heard = 0;
        for (int i = 0; i < Customers.Count; i++)
        {
            ref var c = ref Customers[i];
            if (c.State != CustomerState.Waiting || Vector2.DistanceSquared(c.Pos, truckPos) > ChimeRadius * ChimeRadius) continue;
            c.Heard = true;
            c.Patience = MathF.Min(c.MaxPatience, c.Patience + ChimePatienceBonus);
            heard++;
        }
        // Zu wenig Kundschaft: die Bimmel ruft gleich jemanden aus der Nachbarschaft.
        if (CustomersEnabled && SpawningEnabled && Customers.Waiting < MaxWaitingCustomers)
        {
            _chimeCall = true;
            _customerTimer = MathF.Min(_customerTimer, ChimeCallDelay);
            heard++;
        }
        LastChimeHeard = heard;

        int lured = 0;
        float r2 = ChimeRadius * ChimeRadius;
        foreach (ref readonly var e in Enemies.Items)
            if (Vector2.DistanceSquared(e.Pos, truckPos) <= r2) lured++;
        LastChimeLured = lured;
        return ChimeResult.Rung;
    }

    /// <summary>Melodie, Pause und Laufwege der Kunden; vor <see cref="EnemyField.Move"/> (Lockwirkung).</summary>
    private void TickChime(in VehicleSnapshot v, float dt)
    {
        if (ChimeCooldownLeft > 0f) ChimeCooldownLeft = MathF.Max(0f, ChimeCooldownLeft - dt);
        Enemies.LureFactor = ChimeTime > 0f ? ChimeLure : 1f;
        Enemies.LureRadius = ChimeRadius;
        if (ChimeTime > 0f)
        {
            ChimeTime = MathF.Max(0f, ChimeTime - dt);
            for (int i = 0; i < Customers.Count; i++)
            {
                ref var c = ref Customers[i];
                if (!c.Heard || c.State != CustomerState.Waiting) continue;
                Vector2 to = v.Pos - c.Pos;
                float d = to.Length();
                if (d <= ChimeWalkStop) continue;
                c.Pos += to / d * MathF.Min(ChimeWalkSpeed * dt, d - ChimeWalkStop);
            }
        }
        if (_chimeWindow > 0f)
        {
            _chimeWindow -= dt;
            if (_chimeWindow <= 0f && Report.ChimeServes == _chimeServesAtRing)
            {
                Report.ChimesWasted++;
                ChimeWasted?.Invoke();
            }
        }
    }

    /// <summary>Gerufener Kunde: näher am Wagen als sonst, hat die Bimmel schon gehört. False = normaler Kunde.</summary>
    private bool TakeChimeCall(out float rMin, out float rMax)
    {
        rMin = ChimeCallMin;
        rMax = ChimeCallMax;
        if (!_chimeCall) return false;
        _chimeCall = false;
        return true;
    }

    private void OnChimeCustomerServed()
    {
        Report.ChimeServes++;
        OnRegularServed();
        ChimeCustomerServed?.Invoke();
    }

    /// <summary>Gast: Stand der Bimmel vom Host.</summary>
    public void SetReplicaChime(byte seq, float cooldownLeft, bool playing)
    {
        ChimeSeq = seq;
        ChimeCooldownLeft = cooldownLeft;
        ChimeTime = playing ? MathF.Max(ChimeTime, 0.1f) : 0f;
    }
}
