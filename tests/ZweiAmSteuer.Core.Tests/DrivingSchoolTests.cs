using System;
using System.Collections.Generic;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Events;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Stats;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Fahrschulwagen (08.12.2026): Werte, Schussfeld, Fahrlehrer-Ansagen, Doppelpedal, Pylonen-Parcours, Netz.</summary>
public class DrivingSchoolTests
{
    private const float Dt = 1f / 60f;

    private static VehicleSnapshot Drive(float heading, float speed) =>
        new(Vector2.Zero, heading, new Vector2(-MathF.Sin(heading), -MathF.Cos(heading)) * speed, 2.1f, false, false, false, 1f);

    private static CombatWorld World(bool spawning = false)
    {
        var w = new CombatWorld { SpawningEnabled = spawning, CustomersEnabled = true, Vehicle = VehicleKind.DrivingSchool };
        Vehicles.Apply(VehicleKind.DrivingSchool, w.Stats);
        w.Stats.Add(StatId.WheelCount, new StatModifier(StatModifierKind.Flat, -2f, "t"));
        return w;
    }

    /// <summary>Schild hochhalten: Sortentaste als Kante (einmal loslassen, einmal drücken).</summary>
    private static void Raise(CombatWorld w, VehicleSnapshot v)
    {
        w.Tick(v, Vector2.Zero, false, Dt, flavor: false);
        w.Tick(v, Vector2.Zero, false, Dt, flavor: true);
    }

    [Fact]
    public void Wagen_setzt_Werte_Schussfeld_und_Sonderwaffe()
    {
        var w = World();
        Assert.True(w.IsDrivingSchool);
        Assert.False(w.IsIceCreamTruck);
        Assert.Equal(VehicleSpecialWeapon.Cones, w.VehicleSpecial);
        Assert.True(w.Arc.Allows(0f));
        Assert.True(w.Arc.Allows(-MathF.PI / 2f)); // rechts aus dem Beifahrerfenster
        Assert.False(w.Arc.Allows(2.7f)); // links hinten sitzt der Fahrschüler im Weg
        Assert.False(w.CapsMatter);
        Assert.Equal(100f + Vehicles.SchoolHpBonus, w.Stats[StatId.MaxHp]);
        var s = Vehicles.Tuning(VehicleKind.DrivingSchool);
        var e = Vehicles.Tuning(VehicleKind.IceCreamTruck);
        Assert.True(s.BrakeDeceleration > e.BrakeDeceleration);
        Assert.True(s.Grip > e.Grip);
        Assert.True(s.FullTurnSpeed < e.FullTurnSpeed);
        Assert.Equal(VehicleKind.DrivingSchool, Vehicles.Parse("Fahrschule"));
        Assert.Equal(VehicleKind.DrivingSchool, Vehicles.FromByte(7));
        Assert.Equal("fahrschule", Vehicles.Slug(VehicleKind.DrivingSchool));
        Assert.Equal("VEHICLE_SCHOOL", Vehicles.NameKey(VehicleKind.DrivingSchool));
        Assert.Contains(VehicleKind.DrivingSchool, Vehicles.Playable);
    }

    [Fact]
    public void Rollentausch_kuerzer_und_Doppelpedal_nur_im_Fahrschulwagen()
    {
        Assert.Equal(Vehicles.SchoolSwapCooldown, Vehicles.SwapCooldown(VehicleKind.DrivingSchool));
        Assert.Equal(RoofJumpController.Cooldown, Vehicles.SwapCooldown(VehicleKind.GarbageTruck));
        Assert.True(Vehicles.HasDualBrake(VehicleKind.DrivingSchool));
        Assert.False(Vehicles.HasDualBrake(VehicleKind.IceCreamTruck));

        var jump = new RoofJumpController { CooldownSeconds = Vehicles.SchoolSwapCooldown };
        jump.Press(SeatRole.Driver, solo: true);
        Assert.Equal(Vehicles.SchoolSwapCooldown, jump.CooldownLeft);
    }

    [Fact]
    public void Lehrerbremse_bremst_und_haelt_ohne_Rueckwaerts()
    {
        var d = new DriverControls(0.3f, 1f, 0f, false, false);
        Assert.Equal(d, ControlInterpreter.WithTeacherBrake(d, false, 10f));
        var fast = ControlInterpreter.WithTeacherBrake(d, true, 10f);
        Assert.Equal(1f, fast.Brake);
        Assert.Equal(0f, fast.Throttle);
        Assert.Equal(0.3f, fast.Steer);
        var stopped = ControlInterpreter.WithTeacherBrake(d, true, 0.1f);
        Assert.Equal(0f, stopped.Brake);
        Assert.Equal(0f, stopped.Throttle);

        // Schütze: Drift-Taste = Lehrerbremse, solo nie (dort ist sie der Drift).
        var p = new PlayerInputPacket { Buttons = InputButtons.Drift };
        Assert.True(ControlInterpreter.AsGunner(p).Brake);
        p.Buttons |= InputButtons.Solo;
        Assert.False(ControlInterpreter.AsGunner(p).Brake);
    }

    [Fact]
    public void Ansage_wartet_auf_den_Schuetzen_und_verfaellt()
    {
        var w = World();
        w.ForceSign(DrivingSign.Left);
        Assert.Equal(SignPhase.Pending, w.SignPhase);
        for (int i = 0; i < (int)(CombatWorld.SignPendingSeconds / Dt) + 5; i++) w.Tick(Drive(0f, 10f), Vector2.Zero, false, Dt);
        Assert.Equal(SignPhase.Idle, w.SignPhase);
        Assert.Equal(1, w.SignsExpired);
        Assert.Equal(0, w.SignsPassed + w.SignsFailed);
        Assert.Contains((DrivingSign.Left, SignOutcome.Expired), w.SignResults);
    }

    [Theory]
    [InlineData(DrivingSign.Left, 1f, true)]
    [InlineData(DrivingSign.Right, -1f, true)]
    [InlineData(DrivingSign.Left, -1f, false)]
    [InlineData(DrivingSign.Right, 1f, false)]
    public void Abbiegen_zaehlt_nur_in_die_richtige_Richtung(DrivingSign sign, float turn, bool passes)
    {
        var w = World();
        int tips = 0;
        w.SignPassed += t => tips += t;
        w.ForceSign(sign);
        float heading = 0f;
        Raise(w, Drive(heading, 10f));
        Assert.Equal(SignPhase.Shown, w.SignPhase);
        for (int i = 0; i < 120 && w.SignPhase == SignPhase.Shown; i++)
        {
            heading += turn * 1.5f * Dt;
            w.Tick(Drive(heading, 10f), Vector2.Zero, false, Dt);
        }
        Assert.Equal(SignPhase.Idle, w.SignPhase);
        Assert.Equal(passes ? 1 : 0, w.SignsPassed);
        Assert.Equal(passes ? 0 : 1, w.SignsFailed);
        Assert.Equal(passes ? CombatWorld.SignTips : 0, tips);
        Assert.Equal(passes ? CombatWorld.ConeChargePerSign : 0f, w.SpecialCharge, 3);
    }

    [Fact]
    public void Geradeaus_reicht_nicht()
    {
        var w = World();
        w.ForceSign(DrivingSign.Right);
        Raise(w, Drive(0f, 10f));
        for (int i = 0; i < (int)(CombatWorld.SignWindow / Dt) + 5; i++) w.Tick(Drive(0f, 10f), Vector2.Zero, false, Dt);
        Assert.Equal(1, w.SignsFailed);
    }

    [Fact]
    public void Stopp_zaehlt_nur_wenn_der_Fahrer_selbst_bremst()
    {
        var w = World();
        w.ForceSign(DrivingSign.Stop);
        Raise(w, Drive(0f, 10f));
        for (float s = 10f; s > 0f && w.SignPhase == SignPhase.Shown; s -= 0.5f) w.Tick(Drive(0f, s), Vector2.Zero, false, Dt);
        Assert.Equal(1, w.SignsPassed);

        w.ForceSign(DrivingSign.Stop);
        Raise(w, Drive(0f, 10f));
        w.TeacherBraking = true;
        for (float s = 10f; s > 0f && w.SignPhase == SignPhase.Shown; s -= 0.5f) w.Tick(Drive(0f, s), Vector2.Zero, false, Dt);
        Assert.Equal(1, w.TeacherBrakeStops);
        Assert.Equal(1, w.SignsPassed);
        Assert.Contains((DrivingSign.Stop, SignOutcome.TeacherBraked), w.SignResults);
    }

    [Fact]
    public void Stopp_aus_dem_Stand_zaehlt_nicht()
    {
        var w = World();
        w.ForceSign(DrivingSign.Stop);
        Raise(w, Drive(0f, 0f));
        for (int i = 0; i < 30; i++) w.Tick(Drive(0f, 0f), Vector2.Zero, false, Dt);
        Assert.Equal(0, w.SignsPassed);
    }

    [Fact]
    public void Solo_haelt_die_Automatik_das_Schild_hoch_und_Ansagen_kommen_von_selbst()
    {
        var w = World(spawning: true);
        w.AutoFlavor = true;
        w.ArenaHalfExtent = 200f;
        bool shown = false;
        for (int i = 0; i < (int)((CombatWorld.SignFirstAt + 1f) / Dt); i++)
        {
            w.Tick(Drive(0f, 10f), Vector2.Zero, false, Dt);
            if (w.SignPhase == SignPhase.Pending) Assert.Fail("solo bleibt keine Ansage liegen");
            shown |= w.SignPhase == SignPhase.Shown;
        }
        Assert.True(shown);
        Assert.Equal(0, w.Customers.Waiting); // keine Kunden im Fahrschulwagen
    }

    [Fact]
    public void Andere_Wagen_kennen_keine_Ansagen()
    {
        var w = new CombatWorld { SpawningEnabled = false, Vehicle = VehicleKind.IceCreamTruck };
        w.ForceSign(DrivingSign.Left);
        Assert.Equal(SignPhase.Idle, w.SignPhase);
        Assert.False(w.RaiseSign());
    }

    [Fact]
    public void Pylonen_legen_eine_Reihe_quer_zur_Wurfrichtung()
    {
        var w = World();
        w.AddSpecialCharge(1f);
        Assert.True(w.ConesReady);
        var v = Drive(0f, 0f);
        w.Tick(v, new Vector2(0f, -15f), false, Dt, special: true);
        Assert.Equal(1, w.ConeShots);
        Assert.Equal(CombatWorld.ConeCount, w.Cones.Length);
        Assert.Equal(0f, w.SpecialCharge);
        foreach (var c in w.Cones) Assert.Equal(-15f, c.Pos.Y, 2);
        float width = w.Cones[^1].Pos.X - w.Cones[0].Pos.X;
        Assert.Equal((CombatWorld.ConeCount - 1) * CombatWorld.ConeSpacing, MathF.Abs(width), 2);
        Assert.Contains(w.Blasts, b => b.Kind == BlastKind.Cones);
    }

    [Fact]
    public void Pylonen_ausserhalb_des_Schussfelds_landen_voraus()
    {
        var w = World();
        w.AddSpecialCharge(1f);
        w.Tick(Drive(0f, 0f), new Vector2(-10f, 10f), false, Dt, special: true); // links hinten: gesperrt
        foreach (var c in w.Cones) Assert.Equal(-12f, c.Pos.Y, 2);
    }

    [Fact]
    public void Kegel_halten_Gegner_auf_und_verschleissen()
    {
        var w = World();
        w.AddSpecialCharge(1f);
        var still = Drive(0f, 0f);
        w.Tick(still, new Vector2(0f, -15f), false, Dt, special: true);
        var cone = w.Cones[CombatWorld.ConeCount / 2];
        // Gegner steht genau auf dem mittleren Kegel: wird hinausgeschoben, der Kegel nutzt sich ab.
        w.Enemies.Spawn(cone.Pos + new Vector2(0.1f, 0f));
        w.Tick(still, Vector2.Zero, false, Dt);
        ref readonly var e = ref w.Enemies.Items[0];
        Assert.True(Vector2.Distance(e.Pos, cone.Pos) >= CombatWorld.ConeBlockRadius + e.Radius - 0.3f);
        Assert.True(w.Cones[CombatWorld.ConeCount / 2].Hp < CombatWorld.ConeHp);

        // Ohne Gegner verschwinden sie nach ihrer Lebenszeit.
        w.Enemies.Clear();
        for (int i = 0; i < (int)(CombatWorld.ConeLife / Dt) + 5; i++) w.Tick(still, Vector2.Zero, false, Dt);
        Assert.Equal(0, w.Cones.Length);
    }

    [Fact]
    public void Schwergewicht_wirft_den_Kegel_um()
    {
        var w = World();
        w.AddSpecialCharge(1f);
        var still = Drive(0f, 0f);
        w.Tick(still, new Vector2(0f, -15f), false, Dt, special: true);
        var cone = w.Cones[0];
        w.Enemies.Spawn(cone.Pos, EnemyArchetype.CrabBoss);
        w.Tick(still, Vector2.Zero, false, Dt);
        // Der Krabben-Boss ist breit: er walzt den äußeren Kegel und die Nachbarn in Reichweite um, der Rest steht.
        Assert.InRange(w.Cones.Length, 1, CombatWorld.ConeCount - 1);
    }

    [Fact]
    public void Umgefahrener_Kegel_fliegt_und_trifft()
    {
        var w = World();
        w.AddSpecialCharge(1f);
        w.Tick(Drive(0f, 0f), new Vector2(0f, -4f), false, Dt, special: true);
        Assert.Equal(CombatWorld.ConeCount, w.Cones.Length);
        // Gegner hinter der Kegelreihe, der Wagen fährt hinein.
        for (int k = 0; k < 3; k++) w.Enemies.Spawn(new Vector2(k - 1f, -14f));
        int kills = w.Resources.Kills;
        var pos = Vector2.Zero;
        for (int i = 0; i < 60; i++)
        {
            pos.Y -= 12f * Dt;
            w.Tick(Drive(0f, 12f) with { Pos = pos }, Vector2.Zero, false, Dt);
        }
        Assert.True(w.ConesKicked >= 1);
        Assert.True(w.Resources.Kills > kills || w.Enemies.Count < 3);
    }

    [Fact]
    public void Lehrer_Ansagen_und_Kegel_kommen_beim_Gast_an()
    {
        var host = World();
        host.ForceSign(DrivingSign.Right);
        Raise(host, Drive(0f, 10f));
        host.AddSpecialCharge(1f);
        host.Tick(Drive(0f, 10f), new Vector2(0f, -15f), false, Dt, special: true);
        var w = new ByteWriter();
        SessionSnapshot.Write(w, 10, 9, 0, new VehicleNetState(), Parts(host));
        var guest = new CombatWorld { Vehicle = VehicleKind.DrivingSchool };
        SessionSnapshot.Read(w.Written, out _, Parts(guest), new CombatReplica());
        Assert.Equal(DrivingSign.Right, guest.Sign);
        Assert.Equal(SignPhase.Shown, guest.SignPhase);
        Assert.InRange(guest.SignTimeLeft, host.SignTimeLeft - 0.15f, host.SignTimeLeft + 0.01f);
        Assert.Equal(CombatWorld.ConeCount, guest.Cones.Length);
        Assert.Equal(host.Cones[3].Pos.X, guest.Cones[3].Pos.X, 1);
    }

    private static SessionParts Parts(CombatWorld c) => new()
    {
        Seats = new SeatAssignment(1, 2),
        Combat = c,
        Director = new RunDirector(),
        Draft = new Cards.CardDraft(),
        Special = new Cards.SpecialSlot(),
        Pool = CardTests.TestPool(),
    };
}
