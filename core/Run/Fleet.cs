using System;
using System.Collections.Generic;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Run;

/// <summary>
/// Fuhrpark der Firmenzentrale (GDD 9: „Ein Fahrzeug zum Start, weitere werden mit Trinkgeld freigeschaltet“,
/// Plan 6.9, 08.12.2026). Der Eiswagen ist immer da, jeder andere Wagen kostet einmal Trinkgeld.
/// Wagen ohne eigenen Preis (neue, z. B. Pizza-Roller) kosten <see cref="DefaultVehicleCost"/>.
/// </summary>
public sealed partial class MetaProfile
{
    /// <summary>Preis für Wagen, die in <see cref="VehicleCost"/> noch keinen eigenen haben.</summary>
    public const int DefaultVehicleCost = 250;

    /// <summary>
    /// Preis eines Wagens in Trinkgeld (0 = von Anfang an da). Eine gute Runde zu zweit bringt rund 110, solo rund 70
    /// (Bot-Simulation 07.12.2026): der Müllwagen also nach etwa zwei Runden, der Fahrschulwagen nach drei bis vier.
    /// </summary>
    public static int VehicleCost(VehicleKind k) => k switch
    {
        VehicleKind.IceCreamTruck => 0,
        VehicleKind.GarbageTruck => 150,
        VehicleKind.LawnTractor => 200,
        VehicleKind.WeddingLimo => 250,
        VehicleKind.DrivingSchool => 350,
        _ => DefaultVehicleCost,
    };

    private readonly HashSet<VehicleKind> _vehicles = new();

    /// <summary>
    /// Den ersten neuen Wagen gibt es geschenkt, sobald der erste Schlusskunde beliefert ist (Prüfpaket 11.12.2026,
    /// Punkt 25): eine frühe Belohnung über das Spiel statt über das Trinkgeld-Konto.
    /// </summary>
    public const VehicleKind GiftVehicle = VehicleKind.GarbageTruck;

    /// <summary>Die zuletzt gebuchte Runde hat den Geschenk-Wagen freigeschaltet (für den Endbildschirm).</summary>
    public bool VehicleGiftedByLastRun { get; private set; }

    public bool IsVehicleUnlocked(VehicleKind k) =>
        VehicleCost(k) == 0 || _vehicles.Contains(k) || (k == GiftVehicle && FinalDeliveries > 0);

    /// <summary>Aus <see cref="BookRun"/>: Geschenk vermerken, wenn diese Runde den ersten Schlusskunden brachte.</summary>
    private void BookGift(bool wasUnlocked) => VehicleGiftedByLastRun = !wasUnlocked && IsVehicleUnlocked(GiftVehicle);

    /// <summary>Gesperrten Wagen kaufen. False, wenn schon da oder zu teuer.</summary>
    public bool TryUnlockVehicle(VehicleKind k)
    {
        if (IsVehicleUnlocked(k)) return false;
        int cost = VehicleCost(k);
        if (Tips < cost) return false;
        Tips -= cost;
        _vehicles.Add(k);
        return true;
    }

    /// <summary>Nächster freigeschalteter Wagen in Menü-Reihenfolge; bleibt stehen, wenn nur einer da ist.</summary>
    public VehicleKind NextUnlockedVehicle(VehicleKind current)
    {
        var k = current;
        for (int i = 0; i < Vehicles.Playable.Length; i++)
        {
            k = Vehicles.Next(k);
            if (IsVehicleUnlocked(k)) return k;
        }
        return current;
    }

    /// <summary>Wagen, die noch gekauft werden können, in Menü-Reihenfolge.</summary>
    public IEnumerable<VehicleKind> LockedVehicles()
    {
        foreach (var k in Vehicles.Playable)
            if (!IsVehicleUnlocked(k)) yield return k;
    }

    private static string VehicleKey(VehicleKind k) => "wagen_" + Vehicles.Slug(k);

    private void AddFleetValues(Dictionary<string, int> v)
    {
        foreach (var k in _vehicles) v[VehicleKey(k)] = 1;
    }

    private void ReadFleetValues(Func<string, int> get)
    {
        _vehicles.Clear();
        foreach (var k in Vehicles.Playable)
            if (VehicleCost(k) > 0 && get(VehicleKey(k)) > 0) _vehicles.Add(k);
    }
}
