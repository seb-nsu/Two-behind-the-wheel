using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Input;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Bilder von HUD und Kartenwahl (<c>--hud-bilder=ordner</c>, 10.12.2026): Run mit Gegnern, Kette und Karten im Gepäck,
/// dann eine Kartenwahl mit drei Kartenarten, Stimmen und Veto, zuletzt ein Boss mit Lebensbalken.
/// Braucht ein Fenster (Cloud: <c>xvfb-run</c>, <c>--rendering-driver opengl3</c>).
/// </summary>
internal sealed class HudBilderScript : RunScript
{
    private readonly string _dir;

    public HudBilderScript(Main main, string dir) : base(main) => _dir = dir;

    public override string? DefaultLanguage => "de";

    public override void Prepare()
    {
        Main.Combat.SpawningEnabled = false;
        Main.Combat.GodMode = true;
        System.IO.Directory.CreateDirectory(ProjectSettings.GlobalizePath(_dir));
        ZweiAmSteuer.UI.HudPresenter.ShowTech = false;
    }

    public override bool Fill(uint tick, PlayerInputPacket[] packets)
    {
        packets[0] = new PlayerInputPacket { Tick = tick };
        packets[1] = new PlayerInputPacket { Tick = tick };
        // P2 streicht die rechte Karte (Veto = Sonder-Taste während der Wahl).
        if (tick == 205) packets[1].Buttons |= InputButtons.Special;
        // Dachsprung mit Tausch (Gutachten 18.12.2026, Punkt 20): P1 fragt, P2 bestätigt.
        if (_bossAt > 0 && tick == _bossAt + 170) packets[0].Buttons |= InputButtons.Swap;
        if (_bossAt > 0 && tick == _bossAt + 175) packets[1].Buttons |= InputButtons.Swap;
        return true;
    }

    public override void Check(uint t)
    {
        var m = Main;
        var c = m.Combat;
        var at = new System.Numerics.Vector2(m.Vehicle.GlobalPosition.X, m.Vehicle.GlobalPosition.Z);
        if (t == 10)
        {
            // Ohne Stufenaufstieg (der würde eine Kartenwahl öffnen): Werte direkt setzen.
            c.Resources.LoadReplica(62f, 100f, 0.73f, 17, 4, 137);
            foreach (var id in new[] { "panzerung", "magnet", "turbo_modul", "softeis_tempo" })
                if (m.Pool.IndexOf(id) is >= 0 and var i) m.Pool.SetTakenCount(i, id == "panzerung" ? 2 : 1);
            for (int i = 0; i < 30; i++)
            {
                float a = i * 0.7f;
                c.Enemies.Spawn(at + new System.Numerics.Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (16f + i % 6 * 3f));
            }
        }
        if (t == 150) Save("01_hud");
        // Einsteiger-Tipp im Tafel-Stil (PR 63), sonst kämen sie nur zu ihrer Zeit.
        if (t is >= 170 and <= 180) m.Hud.SetHint(ZweiAmSteuer.UI.Loc.T("HINT_CHAIN"), 3f);
        if (t == 180) Save("05_tipp");
        if (t == 200)
        {
            int[] offer =
            {
                m.Pool.IndexOf("panzerung"),
                m.Pool.IndexOf("frittenfett"),
                m.Pool.IndexOf("handgranate"),
            };
            m.Draft.Begin(offer, solo: false);
            // P1 geht auf die mittlere Karte und stimmt ab, P2 steht rechts.
            m.Draft.Input(0, new ZweiAmSteuer.Core.Cards.DraftInput(false, true, true, false));
            m.Draft.Input(1, new ZweiAmSteuer.Core.Cards.DraftInput(false, true, false, false));
            m.Draft.Input(1, new ZweiAmSteuer.Core.Cards.DraftInput(false, true, false, false));
        }
        if (t == 203) Save("02_karten");
        if (t == 208) Save("03_karten_veto");
        if (t > 208 && _bossAt == 0 && !m.Draft.Active)
        {
            _bossAt = t;
            c.SpawnBoss(1, m.VehicleSnapForTest());
        }
        if (_bossAt > 0 && t == _bossAt + 150)
        {
            Save("04_boss");
            // Eine große Meldung: Gefahr steht, der Hinweis wartet; das Banner rückt unter die Boss-Tafel.
            m.Hud.Flash(ZweiAmSteuer.UI.Loc.T("BOSS_SPAWN"), 2.0, ZweiAmSteuer.Core.Run.MessagePriority.Danger);
            m.Hud.Flash(ZweiAmSteuer.UI.Loc.F("LEVEL_UP", 5), 1.2);
        }
        if (_bossAt > 0 && t == _bossAt + 160) Save("06_meldung_gefahr");
        if (_bossAt > 0 && t == _bossAt + 176 + 22) Save("07_dachsprung");
        if (_bossAt > 0 && t == _bossAt + 176 + 60) Save("08_rollenkarte");
        if (_bossAt > 0 && t == _bossAt + 176 + 61)
        {
            GD.Print($"HUD-BILDER OK: ordner={ProjectSettings.GlobalizePath(_dir)}");
            m.GetTree().Quit();
        }
    }

    private uint _bossAt;

    private void Save(string name) => Main.GetViewport().GetTexture().GetImage().SavePng($"{ProjectSettings.GlobalizePath(_dir)}/{name}.png");
}
