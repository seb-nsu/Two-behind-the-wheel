using System.Linq;
using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.Net;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Feuerwehr-Test (<c>--feuerwehr-test --wagen=feuerwehr</c>, 08.12.2026): Wagen, Fahrwerte und Grundwerte stimmen,
/// nach hinten fliegt nichts, der Wasserstrahl kostet Druck, Pumpen im Takt füllt ihn, eine brennende Laube vorn wird
/// gelöscht, die Löschschaum-Flut schiebt eine Gruppe weg. Mit <c>--capture=ordner</c> (nur mit Fenster) Bilder.
/// </summary>
internal sealed class FeuerwehrScript : RunScript
{
    private Vector3 _start;
    private string _error = "";
    private bool _readyOk, _hudOk, _pressureDropped, _beatOk;
    private int _blockedAt100, _shotsAt100, _servedBefore, _slipping;
    private System.Numerics.Vector2? _target;

    private readonly string? _capture = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--capture="))?["--capture=".Length..];

    public override string? DefaultLanguage => "de";

    public FeuerwehrScript(Main main) : base(main) { }

    public override bool Fill(uint t, PlayerInputPacket[] packets)
    {
        var p1 = new PlayerInputPacket { Tick = t };
        // Erst nach hinten zielen (Leiter, gesperrt), dann nach vorn.
        var p2 = new PlayerInputPacket { Tick = t, AimWorldXZ = _target ?? Ahead(t < 100 ? -12f : 12f) };
        if (t == 1) _start = Main.Vehicle.GlobalPosition;
        if (t is < 120 or > 420) p1.Primary = 0.7f;
        if (t is > 20 and < 200) p2.Primary = 1f;
        // Pumpen im Takt: alle 30 Ticks (0,5 s).
        if (t is >= 200 and <= 290 && t % 30 == 0) p2.Buttons |= InputButtons.Flavor;
        if (t is > 300 and < 400) p2.Primary = 1f; // Laube löschen
        if (t == 440) p2.Buttons |= InputButtons.Special; // Löschschaum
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
            GD.Print($"  t={t} pos={m.Vehicle.GlobalPosition.Round()} tempo={m.Vehicle.Model.Speed * 3.6f:0} km/h schuesse={c.SoftServeShots} gesperrt={c.ShotsBlockedByArc} druck={c.WaterPressure:0.00} takt={c.PumpsInBeat}/{c.Pumps} geloescht={c.FiresOut} zeit={c.Time:0.0}");
        if (t == 2)
        {
            c.GodMode = true;
            c.CustomersEnabled = false;
            c.Stats.Add(ZweiAmSteuer.Core.Stats.StatId.XpGain, new ZweiAmSteuer.Core.Stats.StatModifier(ZweiAmSteuer.Core.Stats.StatModifierKind.Flat, -1f, "test"));
            if (NetSession.Vehicle != VehicleKind.FireEngine) Fail($"Wagen ist {NetSession.Vehicle}");
            if (!c.IsFireEngine || c.VehicleSpecial != VehicleSpecialWeapon.Foam) Fail("Kampf kennt die Feuerwehr nicht");
            if (c.Arc.Allows(Mathf.Pi) || !c.Arc.Allows(0f)) Fail("Schussfeld falsch (hinten frei oder vorn gesperrt)");
            if (!Mathf.IsEqualApprox(m.Vehicle.Model.Tuning.BrakeDeceleration, DriveTuning.FireEngine.BrakeDeceleration)) Fail($"Bremse {m.Vehicle.Model.Tuning.BrakeDeceleration} statt {DriveTuning.FireEngine.BrakeDeceleration}");
            if (!ZweiAmSteuer.UI.Loc.Has("FOAM_READY") || !ZweiAmSteuer.UI.Loc.Has("VEHICLE_FIRE")) Fail("Feuerwehr-Texte fehlen (Import?)");
        }
        if (t == 100)
        {
            _blockedAt100 = c.ShotsBlockedByArc;
            _shotsAt100 = c.SoftServeShots;
        }
        if (t is > 20 and < 200 && m.Hud.SpecialText.Contains("Wasserdruck")) _hudOk = true;
        if (t == 199) _pressureDropped = c.WaterPressure < 0.9f;
        if (t is > 200 and < 300 && c.PumpsInBeat >= 2 && m.Hud.SpecialText.Contains("im Takt")) _beatOk = true;
        if (t == 295)
        {
            // Brennende Gartenlaube vor dem Wagen.
            _servedBefore = c.Report.OrdersServed;
            var at = Ahead(12f);
            c.Customers.Spawn(at, IceFlavor.Strawberry, CombatWorld.FirePatience);
            _target = at;
        }
        if (t == 410)
        {
            c.AddSpecialCharge(1f);
            var g = Ahead(8f);
            _target = g;
            for (int k = 0; k < 8; k++)
                c.Enemies.Spawn(g + new System.Numerics.Vector2((k % 4 - 1.5f) * 1.5f, (k / 4 - 0.5f) * 1.5f), EnemyArchetype.Elite);
        }
        if (t == 435) _readyOk = c.FoamReady && m.Hud.SpecialChargeText.Contains("LÖSCHSCHAUM");
        if (t == 450)
            foreach (ref readonly var e in c.Enemies.Items)
                if (e.SlowTimer > 2f) _slipping++;
        if (_capture != null && t is 120 or 330 or 380 or 445)
            m.GetViewport().GetTexture().GetImage().SavePng($"{_capture}/feuerwehr_{t:000}.png");
        if (t < 520) return;

        float moved = (m.Vehicle.GlobalPosition - _start).Length();
        if (_shotsAt100 > 0 || _blockedAt100 == 0) Fail($"nach hinten {_shotsAt100} Schüsse, {_blockedAt100} gesperrt");
        if (c.SoftServeShots <= _shotsAt100) Fail("nach vorn spritzte nichts");
        if (!_hudOk) Fail("Wasserdruck im HUD nicht zu sehen");
        if (!_pressureDropped) Fail("Strahl kostet keinen Druck");
        if (!_beatOk) Fail($"Pumpen im Takt nicht erkannt ({c.PumpsInBeat}/{c.Pumps})");
        if (c.FiresOut < 1 || c.Report.OrdersServed <= _servedBefore) Fail("Laube nicht gelöscht");
        if (!_readyOk) Fail($"Löschschaum nicht bereit angezeigt ('{m.Hud.SpecialChargeText}')");
        if (c.FoamShots != 1) Fail($"{c.FoamShots} Schaumfluten");
        if (_slipping < 4) Fail($"nur {_slipping} rutschen im Schaum");
        if (moved < 25f) Fail($"nur {moved:0} m gefahren");
        string report = $"wagen={NetSession.Vehicle} bremse={m.Vehicle.Model.Tuning.BrakeDeceleration} hp={c.Resources.MaxHp:0} takt={c.PumpsInBeat}/{c.Pumps} geloescht={c.FiresOut} rutschen={_slipping} gefahren={moved:0} m";
        if (_error.Length == 0) GD.Print($"FEUERWEHR-TEST OK: {report}");
        else GD.PrintErr($"FEUERWEHR-TEST FEHLER: {_error}. {report}");
        m.GetTree().Quit(_error.Length == 0 ? 0 : 1);
    }
}
