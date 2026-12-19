using System;
using System.Numerics;
using ZweiAmSteuer.Core.Run;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>
/// Schichtereignisse (<see cref="ShiftEvent"/>, Gutachten 18.12.2026, Punkt 27) ausführen: Host und lokal, der Gast
/// bekommt Absperrungen und Kunden über den Snapshot und das laufende Ereignis über <see cref="SetReplicaShiftEvent"/>.
/// Es läuft immer höchstens ein Ereignis; ist das vorige noch nicht vorbei, wartet das nächste.
/// <list type="bullet">
/// <item><b>Baustelle:</b> Eine Absperrung aus <see cref="RoadworksSegments"/> Baken steht quer auf dem Weg zum nächsten
/// Ziel (<see cref="RouteGoal"/>, sonst voraus). Darin fährt der Wagen Schritttempo; drumherum ist schneller. Alle
/// <see cref="RoadworksMoveEvery"/> s zieht sie um, insgesamt <see cref="RoadworksSeconds"/> s.</item>
/// <item><b>VIP-Kunde:</b> Will <see cref="VipCourses"/> Gänge in wechselnden Sorten. Jeder Gang zählt als Kunde (Kette,
/// Trinkgeld) und gibt etwas Geduld zurück; der letzte bringt <see cref="VipBonusTips"/> Trinkgeld extra.</item>
/// <item><b>Feierabendwelle:</b> <see cref="RushSeconds"/> s lang kommen Kunden alle paar Sekunden, bis zu vier
/// warten gleichzeitig, mit kürzerer Geduld und <see cref="RushBonusTips"/> Trinkgeld Zuschlag je Kunde.</item>
/// <item><b>Kühlungsdefekt:</b> Die Kette schmilzt doppelt so schnell und der Werfer kühlt langsamer. In der Nähe liegt
/// ein Werkzeugkasten; wer einen aufsammelt, hat die Kühlung repariert. Sonst ist der Spuk nach
/// <see cref="CoolingFaultSeconds"/> s vorbei.</item>
/// </list>
/// </summary>
public sealed partial class CombatWorld
{
    public const float RoadworksSeconds = 90f;
    public const float RoadworksMoveEvery = 30f;
    public const int RoadworksSegments = 7;
    public const float RoadworksRadius = 2.4f;
    public const float RoadworksSpacing = 3.4f;
    /// <summary>Tempo in der Baustelle (Schotter, Baken): Durchfahren geht, kostet aber.</summary>
    public const float RoadworksSpeedFactor = 0.3f;
    public const float RoadworksMinAhead = 28f;
    public const float RoadworksMaxAhead = 40f;

    public const byte VipCourses = 3;
    public const float VipPatience = 40f;
    /// <summary>Geduld, die ein richtiger Gang zurückgibt (bis zur vollen Geduld).</summary>
    public const float VipCourseRefill = 12f;
    public const int VipBonusTips = 20;
    /// <summary>So lange wartet das Ereignis auf einen freien Platz für den VIP, sonst fällt es aus.</summary>
    public const float VipSpawnWait = 10f;

    public const float RushSeconds = 40f;
    public const float RushIntervalMin = 2.5f;
    public const float RushIntervalMax = 4f;
    public const float RushPatience = 18f;
    public const int RushBonusTips = 2;

    public const float CoolingFaultSeconds = 60f;
    /// <summary>So viel schneller schmilzt die Kette im Kühlungsdefekt.</summary>
    public const float CoolingFaultMelt = 2f;
    /// <summary>Anteil der normalen Abkühlung des Werfers im Kühlungsdefekt.</summary>
    public const float CoolingFaultHeatFactor = 0.6f;
    public const float CoolingKitMin = 25f;
    public const float CoolingKitMax = 40f;

    private readonly DeterministicRandom _eventRng;
    private ShiftEventPlan _eventPlan;
    private int _nextEvent;
    private float _roadworksMove;
    private float _vipSpawnWait;
    private byte _vipId;

    /// <summary>Ereignisse dieser Runde (setzt <see cref="ShiftRules.Apply"/>). Setzen beginnt den Plan von vorn.</summary>
    public ShiftEventPlan EventPlan
    {
        get => _eventPlan;
        set
        {
            _eventPlan = value;
            _nextEvent = 0;
            while (_nextEvent < value.Count && value.Items[_nextEvent].StartAt < Time) _nextEvent++;
        }
    }

    /// <summary>Laufendes Ereignis (auch beim Gast, über den Snapshot).</summary>
    public ShiftEvent ActiveEvent { get; private set; }
    /// <summary>Restzeit des laufenden Ereignisses (VIP: seine Geduld).</summary>
    public float EventTimeLeft { get; private set; }
    /// <summary>Zähler der beendeten Ereignisse (Anzeige erkennt daran ein Ende, auch beim Gast).</summary>
    public byte EventEndSeq { get; private set; }
    public ShiftEvent LastEndedEvent { get; private set; }
    public bool LastEventSucceeded { get; private set; }

    /// <summary>Nächstes Ziel des Wagens (offener Lieferstopp oder Schlusskunde), damit die Baustelle im Weg steht.</summary>
    public Vector2? RouteGoal { get; set; }

    public int EventsStarted { get; private set; }
    public int RoadworksPlaced { get; private set; }
    public int VipCoursesServed { get; private set; }
    public int VipsServed { get; private set; }
    public int VipsLost { get; private set; }
    public int RushServed { get; private set; }
    public int CoolingRepairs { get; private set; }

    public bool CoolingFault => ActiveEvent == ShiftEvent.CoolingFault;
    public bool RushActive => ActiveEvent == ShiftEvent.RushHour;
    /// <summary>Faktor auf das Schmelzen der Kette (Kühlungsdefekt).</summary>
    public float ChainMeltFactor => CoolingFault ? CoolingFaultMelt : 1f;

    /// <summary>Gerade wartende Kunden höchstens (Feierabendwelle: alle Plätze).</summary>
    private int MaxWaitingNow => RushActive ? CustomerField.Capacity : MaxWaitingCustomers;

    /// <summary>Gast: laufendes Ereignis und Ende aus dem Snapshot.</summary>
    public void SetReplicaShiftEvent(ShiftEvent active, float timeLeft, byte endSeq, ShiftEvent lastEnded, bool succeeded)
    {
        ActiveEvent = active;
        EventTimeLeft = timeLeft;
        EventEndSeq = endSeq;
        LastEndedEvent = lastEnded;
        LastEventSucceeded = succeeded;
    }

    private void TickShiftEvents(in VehicleSnapshot v, float dt)
    {
        if (ActiveEvent == ShiftEvent.None)
        {
            if (_nextEvent >= _eventPlan.Count) return;
            var next = _eventPlan.Items[_nextEvent];
            if (Time < next.StartAt) return;
            _nextEvent++;
            StartEvent(next.Event, v);
            return;
        }

        switch (ActiveEvent)
        {
            case ShiftEvent.Roadworks:
                EventTimeLeft -= dt;
                _roadworksMove -= dt;
                if (EventTimeLeft <= 0f) { EndEvent(true); break; }
                if (_roadworksMove <= 0f) PlaceRoadworks(v);
                break;
            case ShiftEvent.Vip:
                TickVip(v, dt);
                break;
            case ShiftEvent.RushHour:
                EventTimeLeft -= dt;
                if (EventTimeLeft <= 0f) EndEvent(RushServed > 0);
                break;
            case ShiftEvent.CoolingFault:
                EventTimeLeft -= dt;
                if (EventTimeLeft <= 0f) EndEvent(false);
                break;
        }
    }

    private void StartEvent(ShiftEvent e, in VehicleSnapshot v)
    {
        ActiveEvent = e;
        EventsStarted++;
        switch (e)
        {
            case ShiftEvent.Roadworks:
                EventTimeLeft = RoadworksSeconds;
                PlaceRoadworks(v);
                break;
            case ShiftEvent.Vip:
                _vipId = 0;
                _vipSpawnWait = VipSpawnWait;
                EventTimeLeft = VipPatience;
                TickVip(v, 0f);
                break;
            case ShiftEvent.RushHour:
                EventTimeLeft = RushSeconds;
                _customerTimer = 0f; // der erste kommt sofort
                break;
            case ShiftEvent.CoolingFault:
                EventTimeLeft = CoolingFaultSeconds;
                float a = _eventRng.Range(0f, MathF.Tau);
                Drops.Spawn(ClampToArena(v.Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * _eventRng.Range(CoolingKitMin, CoolingKitMax), 6f), DropKind.RepairKit);
                break;
        }
    }

    private void EndEvent(bool success)
    {
        LastEndedEvent = ActiveEvent;
        LastEventSucceeded = success;
        EventEndSeq++;
        ActiveEvent = ShiftEvent.None;
        EventTimeLeft = 0f;
    }

    /// <summary>Absperrung quer zum Weg aufstellen (die alte läuft gerade ab).</summary>
    private void PlaceRoadworks(in VehicleSnapshot v)
    {
        _roadworksMove = MathF.Min(RoadworksMoveEvery, EventTimeLeft);
        float ahead = _eventRng.Range(RoadworksMinAhead, RoadworksMaxAhead);
        Vector2 dir;
        if (RouteGoal is { } goal && Vector2.Distance(goal, v.Pos) > ahead + 12f) dir = Vector2.Normalize(goal - v.Pos);
        else if (v.Velocity.LengthSquared() > 4f) dir = Vector2.Normalize(v.Velocity);
        else dir = v.Forward;
        if (!float.IsFinite(dir.X) || dir.LengthSquared() < 0.5f) dir = -Vector2.UnitY;
        var center = ClampToArena(v.Pos + dir * ahead, 10f);
        var across = new Vector2(-dir.Y, dir.X);
        for (int k = 0; k < RoadworksSegments; k++)
        {
            float t = k - (RoadworksSegments - 1) * 0.5f;
            Hazards.Spawn(ClampToArena(center + across * t * RoadworksSpacing, 3f), HazardKind.Roadworks, RoadworksRadius, _roadworksMove);
        }
        RoadworksPlaced++;
    }

    private void TickVip(in VehicleSnapshot v, float dt)
    {
        if (_vipId == 0)
        {
            _vipSpawnWait -= dt;
            if (CustomersEnabled && !IsDrivingSchool && Customers.Count < CustomerField.Capacity)
            {
                float side = _eventRng.NextFloat() < 0.5f ? -1f : 1f;
                var flavor = IceFlavors.FromIndex(_eventRng.NextInt(IceFlavors.Count));
                float lim = ArenaHalfExtent - 6f;
                var p = Vector2.Clamp(v.Pos + (v.Right * side * 0.8f + v.Forward * 0.6f) * _eventRng.Range(28f, 38f), new Vector2(-lim), new Vector2(lim));
                if (Customers.Spawn(p, flavor, VipPatience, false, VipCourses)) _vipId = Customers.LastId;
            }
            if (_vipId == 0 && _vipSpawnWait <= 0f) EndEvent(false);
            return;
        }
        int i = Customers.IndexOf(_vipId);
        if (i < 0) { EndEvent(false); return; }
        ref readonly var c = ref Customers[i];
        EventTimeLeft = c.State == CustomerState.Waiting ? c.Patience : 0f;
        if (c.State == CustomerState.Gone)
        {
            VipsLost++;
            EndEvent(false);
        }
    }

    /// <summary>
    /// Nach einer richtigen Bestellung: Hat der VIP noch Gänge offen, wartet er weiter mit neuem Wunsch. Gibt das
    /// Extra-Trinkgeld der Ereignisse für diesen Kunden zurück.
    /// </summary>
    private int ServedForEvents(ref Customer c)
    {
        int extra = 0;
        if (RushActive)
        {
            RushServed++;
            extra += RushBonusTips;
        }
        if (!c.Vip) return extra;
        VipCoursesServed++;
        if (c.Courses > 1)
        {
            c.Courses--;
            c.State = CustomerState.Waiting;
            c.StateTimer = 0f;
            c.Patience = MathF.Min(c.MaxPatience, c.Patience + VipCourseRefill);
            // Index der Sorte ist (int)Wants − 1; +1 oder +2 ergibt immer eine andere Sorte.
            c.Wants = IceFlavors.FromIndex((int)c.Wants + _eventRng.NextInt(IceFlavors.Count - 1));
            return extra;
        }
        c.Courses = 0;
        VipsServed++;
        if (ActiveEvent == ShiftEvent.Vip && c.Id == _vipId) EndEvent(true);
        return extra + VipBonusTips;
    }

    /// <summary>Ein Werkzeugkasten wurde aufgesammelt: Kühlungsdefekt behoben.</summary>
    private void RepairKitForEvents()
    {
        if (!CoolingFault) return;
        CoolingRepairs++;
        EndEvent(true);
    }
}
