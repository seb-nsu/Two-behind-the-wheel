using System.Linq;
using Xunit;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Fuhrpark der Firmenzentrale (08.12.2026): Eiswagen frei, andere Wagen per Trinkgeld, gespeichert im Profil.</summary>
public class FleetTests
{
    [Fact]
    public void Nur_der_Eiswagen_ist_von_Anfang_an_da()
    {
        var p = new MetaProfile();
        Assert.True(p.IsVehicleUnlocked(VehicleKind.IceCreamTruck));
        foreach (var k in Vehicles.Playable.Where(k => k != VehicleKind.IceCreamTruck))
        {
            Assert.False(p.IsVehicleUnlocked(k));
            Assert.True(MetaProfile.VehicleCost(k) > 0);
        }
        Assert.Equal(Vehicles.Playable.Length - 1, p.LockedVehicles().Count());
        // Der Fahrschulwagen ist der teuerste.
        Assert.Equal(Vehicles.Playable.Max(MetaProfile.VehicleCost), MetaProfile.VehicleCost(VehicleKind.DrivingSchool));
        Assert.Equal(MetaProfile.DefaultVehicleCost, MetaProfile.VehicleCost((VehicleKind)99));
    }

    [Fact]
    public void Freischalten_kostet_Trinkgeld_einmal()
    {
        var p = new MetaProfile { Tips = 100 };
        Assert.False(p.TryUnlockVehicle(VehicleKind.GarbageTruck)); // 150
        Assert.Equal(100, p.Tips);
        p.Tips = 500;
        Assert.True(p.TryUnlockVehicle(VehicleKind.GarbageTruck));
        Assert.Equal(500 - MetaProfile.VehicleCost(VehicleKind.GarbageTruck), p.Tips);
        Assert.True(p.IsVehicleUnlocked(VehicleKind.GarbageTruck));
        Assert.False(p.TryUnlockVehicle(VehicleKind.GarbageTruck)); // schon da
        Assert.False(p.TryUnlockVehicle(VehicleKind.IceCreamTruck));
    }

    [Fact]
    public void Wagenwahl_springt_nur_zwischen_freien_Wagen()
    {
        var p = new MetaProfile();
        Assert.Equal(VehicleKind.IceCreamTruck, p.NextUnlockedVehicle(VehicleKind.IceCreamTruck));
        p.Tips = 1000;
        p.TryUnlockVehicle(VehicleKind.DrivingSchool);
        Assert.Equal(VehicleKind.DrivingSchool, p.NextUnlockedVehicle(VehicleKind.IceCreamTruck));
        Assert.Equal(VehicleKind.IceCreamTruck, p.NextUnlockedVehicle(VehicleKind.DrivingSchool));
        p.TryUnlockVehicle(VehicleKind.LawnTractor);
        Assert.Equal(VehicleKind.LawnTractor, p.NextUnlockedVehicle(VehicleKind.IceCreamTruck));
    }

    [Fact]
    public void Fuhrpark_wird_gespeichert()
    {
        var p = new MetaProfile { Tips = 1000 };
        p.TryUnlockVehicle(VehicleKind.WeddingLimo);
        p.TryUnlockVehicle(VehicleKind.DrivingSchool);
        var v = p.ToValues();
        Assert.Equal(1, v["wagen_limo"]);
        Assert.False(v.ContainsKey("wagen_eis"));
        var back = MetaProfile.FromValues(v);
        Assert.True(back.IsVehicleUnlocked(VehicleKind.WeddingLimo));
        Assert.True(back.IsVehicleUnlocked(VehicleKind.DrivingSchool));
        Assert.False(back.IsVehicleUnlocked(VehicleKind.GarbageTruck));
        Assert.Equal(p.Tips, back.Tips);
    }

    [Fact]
    public void Erster_Schlusskunde_schenkt_den_Muellwagen()
    {
        var p = new MetaProfile();
        p.BookRun(new RunSummary(false, 40, 2, false, false, 100, 'C', default, 900f));
        Assert.False(p.IsVehicleUnlocked(MetaProfile.GiftVehicle));
        Assert.False(p.VehicleGiftedByLastRun);

        p.BookRun(new RunSummary(false, 40, 3, true, false, 200, 'B', default, 900f));
        Assert.True(p.IsVehicleUnlocked(VehicleKind.GarbageTruck));
        Assert.True(p.VehicleGiftedByLastRun);
        Assert.Equal(80, p.Tips);

        // Nur einmal melden, und nach dem Laden bleibt er da.
        p.BookRun(new RunSummary(false, 40, 3, true, false, 200, 'B', default, 900f));
        Assert.False(p.VehicleGiftedByLastRun);
        var q = MetaProfile.FromValues(p.ToValues());
        Assert.True(q.IsVehicleUnlocked(VehicleKind.GarbageTruck));
        Assert.False(q.TryUnlockVehicle(VehicleKind.GarbageTruck));
    }
}
