using System.Linq;
using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.Net;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Limousinen-Test (<c>--limo-test --wagen=limo</c>, 07.12.2026): Wagen, Fahrwerte und Grundwerte stimmen, nach vorn
/// fliegt nichts, der Schütze wirft nach hinten, die Dosenkette scheppert durch Verfolger, der Brautstrauß hält eine
/// Gruppe fest. Mit <c>--capture=ordner</c> (nur mit Fenster) Bilder für die Doku.
/// </summary>
internal sealed class LimoScript : RunScript
{
    private Vector3 _start;
    private string _error = "";
    private bool _readyOk, _hudOk;
    private int _blockedAt100, _shotsAt100, _stunned;
    private System.Numerics.Vector2? _group;

    private readonly string? _capture = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--capture="))?["--capture=".Length..];

    public override string? DefaultLanguage => "de";

    public LimoScript(Main main) : base(main) { }

    public override bool Fill(uint t, PlayerInputPacket[] packets)
    {
        var p1 = new PlayerInputPacket { Tick = t };
        // Erst nach vorn zielen (gesperrt), dann nach hinten.
        var p2 = new PlayerInputPacket { Tick = t, AimWorldXZ = _group ?? Ahead(t < 100 ? 12f : -14f) };
        if (t == 1) _start = Main.Vehicle.GlobalPosition;
        if (t < 400) p1.Primary = 1f;
        if (t is > 20 and < 260) p2.Primary = 1f; // feuern
        if (t == 300) p2.Buttons |= InputButtons.Special; // Brautstrauß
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
            GD.Print($"  t={t} pos={m.Vehicle.GlobalPosition.Round()} tempo={m.Vehicle.Model.Speed * 3.6f:0} km/h schuesse={c.SoftServeShots} gesperrt={c.ShotsBlockedByArc} dosen={c.CansKills} gabe={c.Flavor} kills={c.Resources.Kills} zeit={c.Time:0.0}");
        if (t == 2)
        {
            c.GodMode = true;
            c.CustomersEnabled = false;
            c.Stats.Add(ZweiAmSteuer.Core.Stats.StatId.XpGain, new ZweiAmSteuer.Core.Stats.StatModifier(ZweiAmSteuer.Core.Stats.StatModifierKind.Flat, -1f, "test"));
            if (NetSession.Vehicle != VehicleKind.WeddingLimo) Fail($"Wagen ist {NetSession.Vehicle}");
            if (!c.IsLimo || c.VehicleSpecial != VehicleSpecialWeapon.Bouquet) Fail("Kampf kennt die Limousine nicht");
            if (c.Arc.Allows(0f)) Fail("Schussfeld nicht nur hinten");
            if (!Mathf.IsEqualApprox(m.Vehicle.Model.Tuning.MaxSpeed, DriveTuning.WeddingLimo.MaxSpeed)) Fail($"Höchsttempo {m.Vehicle.Model.Tuning.MaxSpeed} statt {DriveTuning.WeddingLimo.MaxSpeed}");
            if (!ZweiAmSteuer.UI.Loc.Has("BOUQUET_READY") || !ZweiAmSteuer.UI.Loc.Has("VEHICLE_LIMO")) Fail("Limousinen-Texte fehlen (Import?)");
            c.Flavor = CombatWorld.RiceGift;
        }
        if (t == 100)
        {
            _blockedAt100 = c.ShotsBlockedByArc;
            _shotsAt100 = c.SoftServeShots;
        }
        if (t is > 20 and < 200 && m.Hud.Flavors.Active == c.Flavor && m.Hatch.Shown == c.Flavor) _hudOk = true;
        if (t == 150)
        {
            // Verfolger direkt hinter dem Heck: die Dosenkette scheppert sie um.
            for (int k = 0; k < 6; k++) c.Enemies.Spawn(Ahead(-4f - (k % 2) * 1.5f) + new System.Numerics.Vector2((k % 3 - 1) * 0.5f, 0f));
        }
        if (t == 280)
        {
            c.AddSpecialCharge(1f);
            _group = Ahead(-12f);
            for (int k = 0; k < 8; k++)
                c.Enemies.Spawn(_group.Value + new System.Numerics.Vector2((k % 4 - 1.5f) * 2f, (k / 4 - 0.5f) * 2f), EnemyArchetype.Elite);
        }
        if (t == 295) _readyOk = c.BouquetReady && m.Hud.SpecialChargeText.Contains("BRAUTSTRAUSS");
        if (t == 350)
            foreach (ref readonly var e in c.Enemies.Items)
                if (e.StunTimer > 1f) _stunned++;
        if (_capture != null && t is 120 or 200 or 305 or 350)
            m.GetViewport().GetTexture().GetImage().SavePng($"{_capture}/limo_{t:000}.png");
        if (t < 420) return;

        float moved = (m.Vehicle.GlobalPosition - _start).Length();
        if (_shotsAt100 > 0 || _blockedAt100 == 0) Fail($"nach vorn {_shotsAt100} Schüsse, {_blockedAt100} gesperrt");
        if (c.SoftServeShots <= _shotsAt100) Fail("nach hinten flog nichts");
        if (!_hudOk) Fail("Gabe im HUD nicht zu sehen");
        if (c.CansKills < 2) Fail($"Dosenkette erledigte nur {c.CansKills}");
        if (!_readyOk) Fail($"Brautstrauß nicht bereit angezeigt ('{m.Hud.SpecialChargeText}')");
        if (c.BouquetShots != 1) Fail($"{c.BouquetShots} Sträuße");
        if (_stunned < 4) Fail($"nur {_stunned} balgen sich um den Strauß");
        if (moved < 40f) Fail($"nur {moved:0} m gefahren");
        string report = $"wagen={NetSession.Vehicle} tempo={m.Vehicle.Model.Tuning.MaxSpeed} hp={c.Resources.MaxHp:0} dosen={c.CansKills} balgen={_stunned} gefahren={moved:0} m";
        if (_error.Length == 0) GD.Print($"LIMO-TEST OK: {report}");
        else GD.PrintErr($"LIMO-TEST FEHLER: {_error}. {report}");
        m.GetTree().Quit(_error.Length == 0 ? 0 : 1);
    }
}
