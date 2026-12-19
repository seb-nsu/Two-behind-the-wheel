using System;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Run;

/// <summary>
/// Einsteiger-Tipps der ersten Schichten (Tutorial-Runde 10.12.2026). Jeder Tipp kommt einmal je Profil, genau dann,
/// wenn die Mechanik zum ersten Mal auftaucht. Zahl = Bit in <see cref="MetaProfile.HintsSeen"/>, also nur hinten anfügen.
/// </summary>
public enum HintId : byte
{
    /// <summary>Gleich nach dem Tor: wer was macht (Fahrer rammt, Schütze zielt und feuert).</summary>
    Roles = 0,
    /// <summary>Erster wartender Kunde: was der Schütze mit diesem Wagen zu tun hat (je Wagen ein eigener Text).</summary>
    VehicleTask = 1,
    /// <summary>Bunte Mützen (Eiswagen zu zweit): passende Sorte macht doppelten Schaden.</summary>
    Caps = 2,
    /// <summary>Erstes Kettenglied: Kette, Kühlung, Multiplikator.</summary>
    Chain = 3,
    /// <summary>Erste Kartenwahl zu zweit: Kapitän und Veto.</summary>
    Draft = 4,
    /// <summary>Erster Lieferstopp offen: Pfeil, Zone, Rollentausch, Belohnung.</summary>
    Stop = 5,
    /// <summary>Tank fast leer.</summary>
    Fuel = 6,
    /// <summary>Sonderwaffe zum ersten Mal voll geladen.</summary>
    Special = 7,
    /// <summary>Bimmel bereit und Kundschaft wartet.</summary>
    Chime = 8,
    /// <summary>Greifhaken (nach der ersten Minute).</summary>
    Hook = 9,
    /// <summary>Wagen schwer beschädigt.</summary>
    Repair = 10,
    /// <summary>Erster Boss.</summary>
    Boss = 11,
    /// <summary>Schlusskunde ruft.</summary>
    Final = 12,
    /// <summary>Wagen tauschen per Dachsprung (zu zweit, nach dem ersten Lieferstopp).</summary>
    Swap = 13,
}

/// <summary>Was gerade los ist. Main füllt das jeden Tick aus dem Kampf und der Runde (gleich auf Host, lokal und Gast).</summary>
public struct HintSignals
{
    /// <summary>Sekunden seit dem Tor (Arena-Zeit der Runde).</summary>
    public float Time;
    public bool Solo;
    public VehicleKind Vehicle;
    public bool DraftActive;
    public int CustomersWaiting;
    public int Chain;
    public bool StopOpen;
    public int StopsDone;
    public float Fuel;
    public bool SpecialReady;
    public bool ChimeReady;
    public float HpFraction;
    public bool BossActive;
    public bool FinalOpen;
    /// <summary>Gegner mit farbiger Mütze sind unterwegs.</summary>
    public bool CapsAround;
    /// <summary>In der Bildmitte steht gerade eine große Meldung (<see cref="CenterMessages"/>): der Tipp wartet.</summary>
    public bool MessageShowing;
}

/// <summary>
/// Wählt den nächsten Einsteiger-Tipp. Höchstens einer gleichzeitig, mit Pause dazwischen, damit die ersten Minuten nicht
/// zur Texttafel werden (GDD 11.3: kein Erklärtafel-Tutorial). Dringende Tipps (Kartenwahl, Lieferstopp, Boss,
/// Schlusskunde) kommen sofort und verdrängen einen laufenden. Enginefrei, damit er in xUnit testbar ist.
/// </summary>
public sealed class ShiftHints
{
    /// <summary>So lange steht ein Tipp (Kartenwahl: solange sie läuft, höchstens so lange).</summary>
    public const float ShowSeconds = 9f;
    /// <summary>Ruhe zwischen zwei normalen Tipps.</summary>
    public const float GapSeconds = 10f;
    /// <summary>Erster Tipp nach dem Tor.</summary>
    public const float FirstAt = 2f;
    /// <summary>Ohne Kunden kommt der Wagen-Tipp spätestens hier.</summary>
    public const float VehicleTaskLatest = 55f;
    /// <summary>Greifhaken-Tipp ab hier (erst Fahren und Schießen lernen).</summary>
    public const float HookFrom = 75f;
    /// <summary>Bimmel-Tipp ab hier.</summary>
    public const float ChimeFrom = 90f;
    public const float FuelBelow = 0.3f;
    public const float RepairBelow = 0.4f;

    private int _seen;
    private float _left;
    private float _gap;

    /// <summary>Aus: Es kommt nichts (Einstellung „Einsteiger-Tipps“, Tests, Zombiemeister).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Bitmaske der schon gezeigten Tipps (Profil). Wagen-Tipps zählen je Wagen extra (<see cref="VehicleBit"/>).</summary>
    public int Seen => _seen;

    /// <summary>Der Tipp, der gerade steht, oder null.</summary>
    public HintId? Current { get; private set; }

    /// <summary>Wagen, für den <see cref="HintId.VehicleTask"/> gerade gezeigt wird.</summary>
    public VehicleKind CurrentVehicle { get; private set; }

    /// <summary>Restzeit des laufenden Tipps (für Ausblenden).</summary>
    public float TimeLeft => _left;

    /// <summary>Ein Tipp ist neu erschienen (Profil speichern, Ton).</summary>
    public event Action<HintId>? Shown;

    public ShiftHints(int seen = 0) => _seen = seen;

    /// <summary>Bit für den Wagen-Tipp eines Wagens (ab Bit 16, damit die allgemeinen Tipps Platz haben).</summary>
    public static int VehicleBit(VehicleKind v) => 1 << (16 + Math.Clamp((int)v, 0, 15));

    private static int Bit(HintId id) => 1 << (int)id;

    public bool HasSeen(HintId id) => (_seen & Bit(id)) != 0;

    public bool HasSeenVehicle(VehicleKind v) => (_seen & VehicleBit(v)) != 0;

    /// <summary>Laufenden Tipp wegklicken (nicht nötig, er geht von selbst).</summary>
    public void Dismiss()
    {
        Current = null;
        _left = 0f;
        _gap = GapSeconds;
    }

    public void Tick(float dt, in HintSignals s)
    {
        if (!Enabled)
        {
            Current = null;
            return;
        }
        if (Current is { } cur)
        {
            // Gutachten 18.12.2026: nur eine große Meldung in der Mitte. Der Tipp ist dann ausgeblendet und hält an.
            if (!s.MessageShowing) _left -= dt;
            // Kartenwahl-Tipp verschwindet mit der Wahl.
            if (cur == HintId.Draft && !s.DraftActive) _left = 0f;
            if (_left <= 0f)
            {
                Current = null;
                _gap = GapSeconds;
            }
        }
        else if (_gap > 0f) _gap -= dt;

        // Dringende Tipps sofort, auch über einen laufenden normalen.
        var urgent = Urgent(s);
        if (urgent is { } u && Current != u && !IsUrgent(Current))
        {
            Show(u, s.Vehicle);
            return;
        }
        if (Current != null || _gap > 0f || s.DraftActive || s.MessageShowing) return;
        var next = Next(s);
        if (next is { } n) Show(n, s.Vehicle);
    }

    private static bool IsUrgent(HintId? id) => id is HintId.Draft or HintId.Stop or HintId.Boss or HintId.Final;

    private HintId? Urgent(in HintSignals s)
    {
        if (s.Time < FirstAt) return null;
        if (s.DraftActive && !s.Solo && !HasSeen(HintId.Draft)) return HintId.Draft;
        if (s.FinalOpen && !HasSeen(HintId.Final)) return HintId.Final;
        if (s.BossActive && !HasSeen(HintId.Boss)) return HintId.Boss;
        if (s.StopOpen && !HasSeen(HintId.Stop)) return HintId.Stop;
        return null;
    }

    private HintId? Next(in HintSignals s)
    {
        if (s.Time < FirstAt) return null;
        if (!HasSeen(HintId.Roles)) return HintId.Roles;
        if (!HasSeenVehicle(s.Vehicle) && (s.CustomersWaiting > 0 || s.Time >= VehicleTaskLatest)) return HintId.VehicleTask;
        if (!HasSeen(HintId.Chain) && s.Chain > 0) return HintId.Chain;
        if (!HasSeen(HintId.Caps) && s.CapsAround && !s.Solo && s.Vehicle == VehicleKind.IceCreamTruck) return HintId.Caps;
        if (!HasSeen(HintId.Special) && s.SpecialReady) return HintId.Special;
        if (!HasSeen(HintId.Repair) && s.HpFraction < RepairBelow) return HintId.Repair;
        if (!HasSeen(HintId.Fuel) && s.Fuel < FuelBelow) return HintId.Fuel;
        if (!HasSeen(HintId.Hook) && s.Time >= HookFrom) return HintId.Hook;
        if (!HasSeen(HintId.Chime) && s.ChimeReady && s.CustomersWaiting > 0 && s.Time >= ChimeFrom
            && s.Vehicle != VehicleKind.DrivingSchool) return HintId.Chime;
        if (!HasSeen(HintId.Swap) && !s.Solo && s.StopsDone > 0) return HintId.Swap;
        return null;
    }

    private void Show(HintId id, VehicleKind vehicle)
    {
        Current = id;
        CurrentVehicle = vehicle;
        _left = ShowSeconds;
        _seen |= id == HintId.VehicleTask ? VehicleBit(vehicle) : Bit(id);
        Shown?.Invoke(id);
    }

    /// <summary>Schlüssel in <c>texte.csv</c>: <c>HINT_&lt;NAME&gt;</c>, Rollen solo <c>HINT_ROLES_SOLO</c>, Wagen-Tipp <c>HINT_TASK_&lt;WAGEN&gt;</c>.</summary>
    public static string TextKey(HintId id, VehicleKind vehicle, bool solo) => id switch
    {
        HintId.Roles when solo => "HINT_ROLES_SOLO",
        HintId.VehicleTask => "HINT_TASK_" + vehicle switch
        {
            VehicleKind.GarbageTruck => "GARBAGE",
            VehicleKind.LawnTractor => "TRACTOR",
            VehicleKind.WeddingLimo => "LIMO",
            VehicleKind.PizzaScooter => "PIZZA",
            VehicleKind.FireEngine => "FIRE",
            VehicleKind.DrivingSchool => "SCHOOL",
            _ => solo ? "ICECREAM_SOLO" : "ICECREAM",
        },
        _ => "HINT_" + id.ToString().ToUpperInvariant(),
    };

    /// <summary>Alle Schlüssel, die <see cref="TextKey"/> liefern kann (Test: jeder steht in texte.csv).</summary>
    public static System.Collections.Generic.IEnumerable<string> AllKeys()
    {
        var keys = new System.Collections.Generic.HashSet<string>();
        foreach (HintId id in Enum.GetValues<HintId>())
            foreach (VehicleKind v in Enum.GetValues<VehicleKind>())
                foreach (bool solo in new[] { false, true })
                    keys.Add(TextKey(id, v, solo));
        return keys;
    }
}
