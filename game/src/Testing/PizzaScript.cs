using System.Linq;
using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.Net;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Pizza-Roller-Test (<c>--pizza-test --wagen=pizza</c>, 08.12.2026): Wagen, Fahrwerte und Grundwerte stimmen, nach vorn
/// fliegt nichts, zur rechten Seite schon, der Ofen backt, eine heiße Pizza bedient einen Besteller rechts, die
/// Familienpizza prallt durch eine Gruppe. Mit <c>--capture=ordner</c> (nur mit Fenster) Bilder für die Doku.
/// </summary>
internal sealed class PizzaScript : RunScript
{
    private Vector3 _start;
    private string _error = "";
    private bool _readyOk, _hudOk, _ovenOk;
    private int _blockedAt100, _shotsAt100, _servedBefore;
    private System.Numerics.Vector2? _target;

    private readonly string? _capture = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--capture="))?["--capture=".Length..];

    public override string? DefaultLanguage => "de";

    public PizzaScript(Main main) : base(main) { }

    public override bool Fill(uint t, PlayerInputPacket[] packets)
    {
        var p1 = new PlayerInputPacket { Tick = t };
        // Erst nach vorn zielen (gesperrt), dann nach rechts zum Beiwagen hinaus.
        var p2 = new PlayerInputPacket { Tick = t, AimWorldXZ = _target ?? (t < 100 ? Ahead(12f) : Beside(12f)) };
        if (t == 1) _start = Main.Vehicle.GlobalPosition;
        if (t is < 140 or > 350) p1.Primary = 0.6f; // beim Liefern kurz anhalten
        if (t is > 20 and < 200) p2.Primary = 1f;
        if (t == 295) p2.Buttons |= InputButtons.Flavor; // Pizza werfen (erste ist nach 4,5 s fertig)
        if (t == 380) p2.Buttons |= InputButtons.Special; // Familienpizza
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

    /// <summary>Punkt rechts neben dem Wagen (Beiwagen-Seite).</summary>
    private System.Numerics.Vector2 Beside(float d)
    {
        var v = Main.Vehicle;
        var right = v.GlobalTransform.Basis.X;
        return new System.Numerics.Vector2(v.GlobalPosition.X + right.X * d, v.GlobalPosition.Z + right.Z * d);
    }

    public override void Check(uint t)
    {
        var m = Main;
        var c = m.Combat;
        if (t % 60 == 0)
            GD.Print($"  t={t} pos={m.Vehicle.GlobalPosition.Round()} tempo={m.Vehicle.Model.Speed * 3.6f:0} km/h schuesse={c.SoftServeShots} gesperrt={c.ShotsBlockedByArc} ofen={c.OvenCount} hitze={c.OvenHeat:0.00} geliefert={c.PizzasHot}/{c.PizzasCold} zeit={c.Time:0.0}");
        if (t == 2)
        {
            c.GodMode = true;
            c.CustomersEnabled = false;
            c.Stats.Add(ZweiAmSteuer.Core.Stats.StatId.XpGain, new ZweiAmSteuer.Core.Stats.StatModifier(ZweiAmSteuer.Core.Stats.StatModifierKind.Flat, -1f, "test"));
            if (NetSession.Vehicle != VehicleKind.PizzaScooter) Fail($"Wagen ist {NetSession.Vehicle}");
            if (!c.IsPizza || c.VehicleSpecial != VehicleSpecialWeapon.FamilyPizza) Fail("Kampf kennt den Pizza-Roller nicht");
            if (c.Arc.Allows(0f) || !c.Arc.Allows(-Mathf.Pi / 2f)) Fail("Schussfeld nicht nur rechts");
            if (!Mathf.IsEqualApprox(m.Vehicle.Model.Tuning.MaxSpeed, DriveTuning.PizzaScooter.MaxSpeed)) Fail($"Höchsttempo {m.Vehicle.Model.Tuning.MaxSpeed} statt {DriveTuning.PizzaScooter.MaxSpeed}");
            if (!ZweiAmSteuer.UI.Loc.Has("FAMILYPIZZA_READY") || !ZweiAmSteuer.UI.Loc.Has("VEHICLE_PIZZA")) Fail("Pizza-Texte fehlen (Import?)");
        }
        if (t == 100)
        {
            _blockedAt100 = c.ShotsBlockedByArc;
            _shotsAt100 = c.SoftServeShots;
        }
        if (t is > 20 and < 200 && m.Hud.SpecialText.Contains("Ofen")) _hudOk = true;
        if (t == 290) _ovenOk = c.OvenCount >= 1;
        if (t == 280)
        {
            // Besteller an der Haustür rechts neben dem Roller.
            _servedBefore = c.Report.OrdersServed;
            c.Customers.Spawn(Beside(11f), IceFlavor.Strawberry);
            _target = Beside(11f);
        }
        if (t == 340)
        {
            _target = null;
            c.AddSpecialCharge(1f);
            var g = Beside(9f);
            _target = g;
            for (int k = 0; k < 8; k++)
                c.Enemies.Spawn(g + new System.Numerics.Vector2((k % 4 - 1.5f) * 2.5f, (k / 4 - 0.5f) * 2.5f), EnemyArchetype.Elite);
        }
        if (t == 375) _readyOk = c.FamilyPizzaReady && m.Hud.SpecialChargeText.Contains("FAMILIENPIZZA");
        if (_capture != null && t is 120 or 300 or 385 or 400)
            m.GetViewport().GetTexture().GetImage().SavePng($"{_capture}/pizza_{t:000}.png");
        if (t < 480) return;

        float moved = (m.Vehicle.GlobalPosition - _start).Length();
        if (_shotsAt100 > 0 || _blockedAt100 == 0) Fail($"nach vorn {_shotsAt100} Schüsse, {_blockedAt100} gesperrt");
        if (c.SoftServeShots <= _shotsAt100) Fail("zur Seite flog nichts");
        if (!_hudOk) Fail("Ofen im HUD nicht zu sehen");
        if (!_ovenOk) Fail("Ofen hat nicht gebacken");
        if (c.PizzasHot < 1 || c.Report.OrdersServed <= _servedBefore) Fail($"keine heiße Lieferung (heiß {c.PizzasHot}, kalt {c.PizzasCold}, geworfen {c.PizzasThrown})");
        if (!_readyOk) Fail($"Familienpizza nicht bereit angezeigt ('{m.Hud.SpecialChargeText}')");
        if (c.FamilyPizzaShots != 1) Fail($"{c.FamilyPizzaShots} Familienpizzen");
        if (c.FamilyPizzaHits < 4) Fail($"Familienpizza traf nur {c.FamilyPizzaHits}");
        if (moved < 30f) Fail($"nur {moved:0} m gefahren");
        string report = $"wagen={NetSession.Vehicle} tempo={m.Vehicle.Model.Tuning.MaxSpeed} hp={c.Resources.MaxHp:0} heiss={c.PizzasHot} abpraller={c.FamilyPizzaHits} gefahren={moved:0} m";
        if (_error.Length == 0) GD.Print($"PIZZA-TEST OK: {report}");
        else GD.PrintErr($"PIZZA-TEST FEHLER: {_error}. {report}");
        m.GetTree().Quit(_error.Length == 0 ? 0 : 1);
    }
}
