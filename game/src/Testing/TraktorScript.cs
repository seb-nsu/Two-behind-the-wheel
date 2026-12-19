using System.Linq;
using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.Net;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Traktor-Test (<c>--traktor-test --wagen=traktor</c>, 07.12.2026): Wagen, Fahrwerte und Grundwerte stimmen, das
/// Mähwerk mäht einen Trupp, der Korb füllt sich (HUD), der Schütze leert ihn getippt als Schnittgut-Wolke und presst ihn gehalten zum Heuballen (19.12.), die Heuballen-Walze
/// rollt in Zielrichtung durch eine Reihe. Mit <c>--capture=ordner</c> (nur mit Fenster) Bilder für die Doku.
/// </summary>
internal sealed class TraktorScript : RunScript
{
    private Vector3 _start;
    private string _error = "";
    private bool _hudOk, _readyOk, _pressOk;
    private float _basketBefore;

    private readonly string? _capture = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--capture="))?["--capture=".Length..];

    public override string? DefaultLanguage => "de";

    public TraktorScript(Main main) : base(main) { }

    public override bool Fill(uint t, PlayerInputPacket[] packets)
    {
        var p1 = new PlayerInputPacket { Tick = t };
        var p2 = new PlayerInputPacket { Tick = t, AimWorldXZ = Ahead(12f) };
        if (t == 1) _start = Main.Vehicle.GlobalPosition;
        if (t < 400) p1.Primary = t < 180 ? 0.5f : 1f; // erst langsam (mähen), dann geradeaus
        if (t == 200) p2.Buttons |= InputButtons.Flavor; // Korb leeren (getippt: Mulch-Wolke)
        if (t is >= 215 and <= 245) p2.Buttons |= InputButtons.Flavor; // gehalten: Heuballen pressen
        if (t == 350) p2.Buttons |= InputButtons.Special; // Heuballen-Walze (nach dem kleinen Ballen)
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
            GD.Print($"  t={t} pos={m.Vehicle.GlobalPosition.Round()} tempo={m.Vehicle.Model.Speed * 3.6f:0} km/h korb={c.Basket:0.00} gemaeht={c.MowKills} geleert={c.BasketsEmptied} kills={c.Resources.Kills} zeit={c.Time:0.0}");
        if (t == 2)
        {
            c.GodMode = true;
            c.CustomersEnabled = false;
            c.Stats.Add(ZweiAmSteuer.Core.Stats.StatId.XpGain, new ZweiAmSteuer.Core.Stats.StatModifier(ZweiAmSteuer.Core.Stats.StatModifierKind.Flat, -1f, "test"));
            if (NetSession.Vehicle != VehicleKind.LawnTractor) Fail($"Wagen ist {NetSession.Vehicle}");
            if (!c.IsTractor || c.VehicleSpecial != VehicleSpecialWeapon.HayBale) Fail("Kampf kennt den Traktor nicht");
            if (!c.Arc.Allows(Mathf.Pi)) Fail("Schussfeld nicht rundum");
            if (!Mathf.IsEqualApprox(m.Vehicle.Model.Tuning.TurnRate, DriveTuning.LawnTractor.TurnRate)) Fail($"Lenkrate {m.Vehicle.Model.Tuning.TurnRate} statt {DriveTuning.LawnTractor.TurnRate}");
            if (!ZweiAmSteuer.UI.Loc.Has("HAYBALE_READY") || !ZweiAmSteuer.UI.Loc.Has("VEHICLE_TRACTOR")) Fail("Traktor-Texte fehlen (Import?)");
        }
        if (t == 40)
        {
            // Trupp Kleingegner direkt vor dem Mähwerk.
            for (int k = 0; k < 10; k++) c.Enemies.Spawn(Ahead(5f + k * 1.0f) + new System.Numerics.Vector2((k % 3 - 1) * 0.6f, 0f));
        }
        if (t is > 60 and < 200 && m.Hud.SpecialText.Contains("Grasfangkorb") && c.Basket > 0f) _hudOk = true;
        if (t == 190)
        {
            _basketBefore = c.Basket;
            for (int k = 0; k < 5; k++) c.Enemies.Spawn(Ahead(12f) + new System.Numerics.Vector2(k * 0.5f, 0f));
        }
        if (t == 212)
            for (int k = 0; k < 40; k++) c.OnEnemyDied(new EnemyDeath(System.Numerics.Vector2.Zero, false, DamageSource.Ram));
        if (t == 240) _pressOk = c.BalePressing && m.Hud.SpecialText.Contains("gepresst");
        if (t == 340)
        {
            c.AddSpecialCharge(1f);
            for (int k = 0; k < 6; k++) c.Enemies.Spawn(Ahead(8f + k * 3.5f));
        }
        if (t == 345) _readyOk = c.HayBaleReady && m.Hud.SpecialChargeText.Contains("HEUBALLEN");
        if (_capture != null && t is 120 or 205 or 250 or 362 or 380)
            m.GetViewport().GetTexture().GetImage().SavePng($"{_capture}/traktor_{t:000}.png");
        if (t < 480) return;

        float moved = (m.Vehicle.GlobalPosition - _start).Length();
        int hayKills = c.Report.KillsBy(DamageSource.HayBale);
        if (!_hudOk) Fail("Korb im HUD nicht zu sehen");
        if (c.MowKills < 3) Fail($"Mähwerk mähte nur {c.MowKills}");
        if (_basketBefore < CombatWorld.BasketMinEmpty) Fail($"Korb vor dem Leeren nur {_basketBefore:0.00}");
        if (c.BasketsEmptied != 1) Fail($"Korb {c.BasketsEmptied}-mal geleert");
        if (!_pressOk) Fail("Pressen nicht im HUD");
        if (c.BalesPressed != 1) Fail($"{c.BalesPressed} Heuballen aus dem Korb");
        if (!_readyOk) Fail($"Heuballen nicht bereit angezeigt ('{m.Hud.SpecialChargeText}')");
        if (c.HayBaleShots != 1) Fail($"{c.HayBaleShots} Heuballen");
        if (hayKills < 3) Fail($"Heuballen erledigte nur {hayKills}");
        if (moved < 25f) Fail($"nur {moved:0} m gefahren");
        string report = $"wagen={NetSession.Vehicle} tempo={m.Vehicle.Model.Tuning.MaxSpeed} hp={c.Resources.MaxHp:0} gemaeht={c.MowKills} korb={_basketBefore:0.00} heuballen={hayKills} gefahren={moved:0} m";
        if (_error.Length == 0) GD.Print($"TRAKTOR-TEST OK: {report}");
        else GD.PrintErr($"TRAKTOR-TEST FEHLER: {_error}. {report}");
        m.GetTree().Quit(_error.Length == 0 ? 0 : 1);
    }
}
