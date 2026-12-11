using System.Linq;
using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.Net;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Müllwagen-Test (<c>--muell-test --wagen=muell</c>, 07.12.2026): Wagen, Fahrwerte und Grundwerte stimmen, er
/// rammt einen Trupp, die Reste landen auf dem Förderband (HUD zeigt es), der Schütze sortiert, die Pressladung
/// rollt nach vorn durch eine Reihe. Mit <c>--capture=ordner</c> (nur mit Fenster) Bilder für die Doku.
/// </summary>
internal sealed class MuellScript : RunScript
{
    private Vector3 _start;
    private string _error = "";
    private bool _bandOk, _readyOk;
    private int _sortedBefore;

    private readonly string? _capture = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--capture="))?["--capture=".Length..];

    public override string? DefaultLanguage => "de";

    public MuellScript(Main main) : base(main) { }

    public override bool Fill(uint t, PlayerInputPacket[] packets)
    {
        var p1 = new PlayerInputPacket { Tick = t };
        var p2 = new PlayerInputPacket { Tick = t };
        if (t == 1) _start = Main.Vehicle.GlobalPosition;
        if (t < 400) p1.Primary = 1f; // geradeaus
        if (t == 300) p2.Buttons |= InputButtons.Special; // Pressladung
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
            GD.Print($"  t={t} pos={m.Vehicle.GlobalPosition.Round()} tempo={m.Vehicle.Model.Speed * 3.6f:0} km/h band={c.BandCount} sortiert={c.Sorted} klappe={c.Flavor} kills={c.Resources.Kills} solo={m.Solo} hof={m.Director.Hof.Active} zeit={c.Time:0.0} timer={c.BandProgress:0.00}");
        if (t == 2)
        {
            c.GodMode = true;
            c.CustomersEnabled = false;
            // Keine Level-ups: die Kartenwahl bremst sonst die Zeit (Zeitlupe), und das Band liefe kaum.
            c.Stats.Add(ZweiAmSteuer.Core.Stats.StatId.XpGain, new ZweiAmSteuer.Core.Stats.StatModifier(ZweiAmSteuer.Core.Stats.StatModifierKind.Flat, -1f, "test"));
            if (NetSession.Vehicle != VehicleKind.GarbageTruck) Fail($"Wagen ist {NetSession.Vehicle}");
            if (c.Vehicle != VehicleKind.GarbageTruck || c.VehicleSpecial != VehicleSpecialWeapon.Press) Fail("Kampf kennt den Müllwagen nicht");
            if (c.Arc.Allows(Mathf.Pi / 2f)) Fail("Schussfeld nicht nur vorn");
            if (!Mathf.IsEqualApprox(m.Vehicle.Model.Tuning.MaxSpeed, DriveTuning.GarbageTruck.MaxSpeed)) Fail($"Höchsttempo {m.Vehicle.Model.Tuning.MaxSpeed} statt {DriveTuning.GarbageTruck.MaxSpeed}");
            if (c.Resources.MaxHp < 100f + Vehicles.GarbageHpBonus - 0.1f) Fail($"nur {c.Resources.MaxHp} HP");
            if (!ZweiAmSteuer.UI.Loc.Has("PRESS_READY") || !ZweiAmSteuer.UI.Loc.Has("VEHICLE_GARBAGE")) Fail("Müllwagen-Texte fehlen (Import?)");
        }
        if (t == 60)
        {
            // Trupp in Blau mitten auf der Fahrbahn: der Wagen rammt ihn, die Reste gehen aufs Band.
            for (int k = 0; k < 6; k++) c.Enemies.Spawn(Ahead(9f + k * 1.2f) + new System.Numerics.Vector2((k % 3 - 1) * 0.8f, 0f), cap: IceFlavor.Blueberry);
            c.Flavor = IceFlavor.Blueberry;
            _sortedBefore = c.Sorted;
        }
        // Seit 11.12.2026 am Wagen: offene Tonne leuchtet, Teile schweben darüber; die HUD-Leiste bleibt aus.
        if (t is > 60 and < 200 && m.Hatch.PiecesShown > 0 && m.Hatch.Shown == c.Flavor && !m.Hud.BandShown.Visible) _bandOk = true;
        if (t == 280)
        {
            c.AddSpecialCharge(1f);
            for (int k = 0; k < 6; k++) c.Enemies.Spawn(Ahead(8f + k * 3.5f));
        }
        if (t == 295) _readyOk = c.PressReady && m.Hud.SpecialChargeText.Contains("PRESS");
        if (_capture != null && t is 90 or 240 or 312 or 330)
            m.GetViewport().GetTexture().GetImage().SavePng($"{_capture}/muell_{t:000}.png");
        if (t < 420) return;

        float moved = (m.Vehicle.GlobalPosition - _start).Length();
        int pressKills = c.Report.KillsBy(DamageSource.Press);
        if (!_bandOk) Fail("Band blieb leer (Tonne am Wagen)");
        if (c.Sorted <= _sortedBefore) Fail("nichts sortiert");
        if (!_readyOk) Fail($"Pressladung nicht bereit angezeigt ('{m.Hud.SpecialChargeText}')");
        if (c.PressShots != 1) Fail($"{c.PressShots} Pressladungen");
        if (pressKills < 3) Fail($"Pressladung erledigte nur {pressKills}");
        if (moved < 30f) Fail($"nur {moved:0} m gefahren");
        string report = $"wagen={NetSession.Vehicle} tempo={m.Vehicle.Model.Tuning.MaxSpeed} hp={c.Resources.MaxHp:0} sortiert={c.Sorted} fehlwuerfe={c.WrongSorts} ramm={c.Report.KillsBy(DamageSource.Ram)} press={pressKills} gefahren={moved:0} m";
        if (_error.Length == 0) GD.Print($"MUELL-TEST OK: {report}");
        else GD.PrintErr($"MUELL-TEST FEHLER: {_error}. {report}");
        m.GetTree().Quit(_error.Length == 0 ? 0 : 1);
    }
}
