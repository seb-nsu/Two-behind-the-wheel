using System;
using System.Linq;
using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.Net;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Fahrschulwagen-Test (<c>--fahrschule-test --wagen=fahrschule</c>, 08.12.2026): Wagen, Fahrwerte, kurzer Rollentausch,
/// Fuhrpark (Freischalten per Trinkgeld), Fahrlehrer-Ansagen (Links befolgt, Stopp befolgt, Stopp mit Lehrerbremse zählt
/// nicht), Doppelpedal hält den Wagen an, Pylonen-Parcours legt sieben Kegel, ein umgefahrener Kegel fliegt.
/// Mit <c>--capture=ordner</c> (nur mit Fenster) Bilder für die Doku.
/// </summary>
internal sealed class FahrschuleScript : RunScript
{
    private Vector3 _start;
    private string _error = "";
    private bool _pendingHud, _shownHud, _signDrawn, _readyOk;
    private int _passedAfterLeft, _passedAfterStop, _teacherAfter;
    private float _speedUnderTeacher = 99f;
    private System.Numerics.Vector2? _conesAt;

    private readonly string? _capture = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--capture="))?["--capture=".Length..];

    public override string? DefaultLanguage => "de";

    public FahrschuleScript(Main main) : base(main) { }

    public override bool Fill(uint t, PlayerInputPacket[] packets)
    {
        var p1 = new PlayerInputPacket { Tick = t };
        var p2 = new PlayerInputPacket { Tick = t, AimWorldXZ = _conesAt ?? Ahead(12f) };
        if (t == 1) _start = Main.Vehicle.GlobalPosition;
        p1.Primary = 1f;
        // Links abbiegen, sobald das Schild oben ist.
        if (t is > 72 and < 200) p1.StickLeft = new System.Numerics.Vector2(-1f, 0f);
        // Stopp: der Fahrer bremst selbst.
        if (t is > 226 and < 300) { p1.Primary = 0f; p1.Secondary = 1f; }
        // Stopp: der Fahrer gibt weiter Gas, der Fahrlehrer tritt auf seine Bremse.
        if (t is > 336 and < 420) p2.Buttons |= InputButtons.Drift;
        if (t is 70 or 225 or 335) p2.Buttons |= InputButtons.Flavor; // Schild hoch
        if (t == 470) p2.Buttons |= InputButtons.Special; // Pylonen-Parcours
        packets[0] = p1;
        packets[1] = p2;
        return true;
    }

    private void Fail(string why) => _error = _error.Length == 0 ? why : _error;

    private System.Numerics.Vector2 Ahead(float d)
    {
        var v = Main.Vehicle;
        var fwd = -v.GlobalTransform.Basis.Z;
        return new System.Numerics.Vector2(v.GlobalPosition.X + fwd.X * d, v.GlobalPosition.Z + fwd.Z * d);
    }

    public override void Check(uint t)
    {
        var m = Main;
        var c = m.Combat;
        if (t % 60 == 0)
            GD.Print($"  t={t} pos={m.Vehicle.GlobalPosition.Round()} tempo={m.Vehicle.Model.Speed * 3.6f:0} km/h schild={c.Sign}/{c.SignPhase} bestanden={c.SignsPassed} daneben={c.SignsFailed} lehrer={c.TeacherBrakeStops} kegel={c.Cones.Length} umgefahren={c.ConesKicked} zeit={c.Time:0.0}");
        if (t == 2)
        {
            c.GodMode = true;
            c.Stats.Add(ZweiAmSteuer.Core.Stats.StatId.XpGain, new ZweiAmSteuer.Core.Stats.StatModifier(ZweiAmSteuer.Core.Stats.StatModifierKind.Flat, -1f, "test"));
            if (NetSession.Vehicle != VehicleKind.DrivingSchool) Fail($"Wagen ist {NetSession.Vehicle}");
            if (!c.IsDrivingSchool || c.VehicleSpecial != VehicleSpecialWeapon.Cones) Fail("Kampf kennt den Fahrschulwagen nicht");
            if (!c.Arc.Allows(0f) || !c.Arc.Allows(-MathF.PI / 2f) || c.Arc.Allows(2.7f)) Fail("Schussfeld nicht vorn und rechts");
            if (!Mathf.IsEqualApprox(m.Vehicle.Model.Tuning.MaxSpeed, DriveTuning.DrivingSchool.MaxSpeed)) Fail($"Höchsttempo {m.Vehicle.Model.Tuning.MaxSpeed} statt {DriveTuning.DrivingSchool.MaxSpeed}");
            if (!Mathf.IsEqualApprox(m.Vehicle.RoofJump.CooldownSeconds, Vehicles.SchoolSwapCooldown)) Fail($"Tausch-Abklingzeit {m.Vehicle.RoofJump.CooldownSeconds}");
            if (!ZweiAmSteuer.UI.Loc.Has("CONES_READY") || !ZweiAmSteuer.UI.Loc.Has("VEHICLE_SCHOOL")) Fail("Fahrschul-Texte fehlen (Import?)");
            CheckFleet(m);
        }
        if (t == 60) c.ForceSign(DrivingSign.Left);
        if (t == 65 && m.Hud.SpecialText.Contains("Prüfungsbogen")) _pendingHud = true;
        if (t == 80)
        {
            if (m.Hud.SpecialText.Contains("SCHILD OBEN")) _shownHud = true;
            if (m.Renderer.SignShown == "←") _signDrawn = true;
        }
        if (t == 210) _passedAfterLeft = c.SignsPassed;
        if (t == 220) c.ForceSign(DrivingSign.Stop);
        if (t == 310) _passedAfterStop = c.SignsPassed;
        if (t == 330) c.ForceSign(DrivingSign.Stop);
        if (t is > 390 and < 420) _speedUnderTeacher = Mathf.Min(_speedUnderTeacher, m.Vehicle.Model.Speed);
        if (t == 430) _teacherAfter = c.TeacherBrakeStops;
        if (t == 460)
        {
            c.AddSpecialCharge(1f);
            _conesAt = Ahead(14f);
            for (int k = 0; k < 6; k++)
                c.Enemies.Spawn(Ahead(22f) + new System.Numerics.Vector2((k % 3 - 1) * 1.5f, (k / 3) * 1.5f));
        }
        if (t == 465) _readyOk = c.ConesReady && m.Hud.SpecialChargeText.Contains("PYLONEN");
        if (t == 475)
        {
            if (c.Cones.Length != CombatWorld.ConeCount) Fail($"{c.Cones.Length} Kegel statt {CombatWorld.ConeCount}");
        }
        if (t == 476 && m.Renderer.ConesShown != CombatWorld.ConeCount) Fail($"{m.Renderer.ConesShown} Kegel gezeichnet");
        if (_capture != null && t is 80 or 230 or 478 or 520)
            m.GetViewport().GetTexture().GetImage().SavePng($"{_capture}/fahrschule_{t:000}.png");
        if (t < 620) return;

        float moved = (m.Vehicle.GlobalPosition - _start).Length();
        if (!_pendingHud) Fail("Prüfungsbogen nicht im HUD");
        if (!_shownHud) Fail("hochgehaltenes Schild nicht im HUD");
        if (!_signDrawn) Fail($"Schild über dem Wagen fehlt ('{m.Renderer.SignShown}')");
        if (_passedAfterLeft != 1) Fail($"Links nicht bestanden ({_passedAfterLeft})");
        if (_passedAfterStop != 2) Fail($"Stopp vom Fahrer nicht bestanden ({_passedAfterStop})");
        if (_teacherAfter != 1) Fail($"Stopp mit Lehrerbremse nicht erkannt ({_teacherAfter})");
        if (_speedUnderTeacher > 1.5f) Fail($"Lehrerbremse hält den Wagen nicht an ({_speedUnderTeacher:0.0} m/s)");
        if (!_readyOk) Fail($"Pylonen nicht bereit angezeigt ('{m.Hud.SpecialChargeText}')");
        if (c.ConeShots != 1) Fail($"{c.ConeShots} Parcours gelegt");
        if (c.ConesKicked < 1) Fail("kein Kegel umgefahren");
        if (moved < 30f) Fail($"nur {moved:0} m gefahren");
        string report = $"wagen={NetSession.Vehicle} tempo={m.Vehicle.Model.Tuning.MaxSpeed} hp={c.Resources.MaxHp:0} bestanden={c.SignsPassed} lehrer={c.TeacherBrakeStops} umgefahren={c.ConesKicked} gefahren={moved:0} m";
        if (_error.Length == 0) GD.Print($"FAHRSCHULE-TEST OK: {report}");
        else GD.PrintErr($"FAHRSCHULE-TEST FEHLER: {_error}. {report}");
        m.GetTree().Quit(_error.Length == 0 ? 0 : 1);
    }

    /// <summary>Fuhrpark im leeren Testprofil: gesperrt mit Preis, zu teuer bleibt gesperrt, mit Trinkgeld frei.</summary>
    private void CheckFleet(Main m)
    {
        var p = m.Profile;
        if (p.IsVehicleUnlocked(VehicleKind.DrivingSchool)) Fail("Fahrschulwagen im leeren Profil schon frei");
        if (!m.VehicleMenuTextForTest().Contains(MetaProfile.VehicleCost(VehicleKind.DrivingSchool).ToString())) Fail($"Wagen-Eintrag nennt den Preis nicht: {m.VehicleMenuTextForTest()}");
        m.BuyVehicleForTest("fahrschule");
        if (p.IsVehicleUnlocked(VehicleKind.DrivingSchool)) Fail("ohne Trinkgeld freigeschaltet");
        p.Tips = 400;
        m.BuyVehicleForTest("fahrschule");
        if (!p.IsVehicleUnlocked(VehicleKind.DrivingSchool) || p.Tips != 400 - MetaProfile.VehicleCost(VehicleKind.DrivingSchool)) Fail($"Kauf ging schief (Konto {p.Tips})");
        if (!m.FleetTextForTest("fahrschule").Contains("Fuhrpark")) Fail($"Fuhrpark-Text: {m.FleetTextForTest("fahrschule")}");
    }
}
