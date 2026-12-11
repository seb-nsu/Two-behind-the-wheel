using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Run;
using V2 = System.Numerics.Vector2;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Bilder zu Paket D der Gutachten-Auswertung (<c>--koop-bilder=ordner</c>, 11.12.2026): Kundenpaar links und rechts,
/// Lieferstopps 2 und 3 (Durchfahrt und Wahl), großer Pfeil zum Schlusskunden, Evolutions-Banner und Endbildschirm
/// „Daran ist es gescheitert“. Braucht ein Fenster (Cloud: <c>xvfb-run</c>, <c>--rendering-driver opengl3</c>).
/// </summary>
internal sealed class KoopBilderScript : RunScript
{
    private readonly string _dir;
    private string _kind2 = "", _kind3 = "";

    public KoopBilderScript(Main main, string dir) : base(main) => _dir = dir;

    public override string? DefaultLanguage => "de";

    public override void Prepare()
    {
        Main.Combat.SpawningEnabled = false;
        Main.Combat.GodMode = true;
        System.IO.Directory.CreateDirectory(ProjectSettings.GlobalizePath(_dir));
    }

    public override bool Fill(uint tick, PlayerInputPacket[] packets)
    {
        packets[0] = new PlayerInputPacket { Tick = tick };
        packets[1] = new PlayerInputPacket { Tick = tick };
        return true;
    }

    private V2 Pos => new(Main.Vehicle.GlobalPosition.X, Main.Vehicle.GlobalPosition.Z);

    /// <summary>Zeit bis <paramref name="time"/> vorspulen (wie F7, nur genauer).</summary>
    private void SkipTo(float time)
    {
        var d = Main.Director;
        if (time > d.Time) d.SkipAhead(time - d.Time, Pos, Main.RunRng, Main.Combat.ArenaHalfExtent);
    }

    /// <summary>Wagen 16 m südlich vor das Ziel stellen, Blick nach Norden: Die Kamera schaut nach vorn, das Ziel liegt oben im Bild.</summary>
    private void LookAt(V2 target) => Main.Vehicle.Teleport(new Vector3(target.X, 0.3f, target.Y + 16f), 0f, 0f);

    public override void Check(uint t)
    {
        var c = Main.Combat;
        var d = Main.Director;
        if (t == 10)
        {
            var v = Main.VehicleSnapForTest();
            c.Customers.Spawn(v.Pos + v.Right * 13f + v.Forward * 6f, IceFlavor.Strawberry);
            c.Customers.Spawn(v.Pos - v.Right * 13f + v.Forward * 3f, IceFlavor.Pistachio);
        }
        if (t == 40) Save("01_kunden_links_rechts");
        if (t == 50) { c.Customers.Clear(); SkipTo(2 * RunDirector.StageLength - RunDirector.StopWindow + 1f); c.Enemies.Clear(); }
        if (t == 55) { _kind2 = d.Kind.ToString(); LookAt(d.ZonePos); }
        if (t == 100) Save($"02_stopp2_{_kind2}");
        if (t == 110) { SkipTo(3 * RunDirector.StageLength - RunDirector.StopWindow + 1f); c.Enemies.Clear(); }
        if (t == 115) { _kind3 = d.Kind.ToString(); LookAt(d.ZonePos); }
        if (t == 160) Save($"03_stopp3_{_kind3}");
        if (t == 170) { c.Enemies.Clear(); SkipTo(RunDirector.FinalOpensAt + 2f); }
        if (t == 175) { c.Enemies.Clear(); Main.Vehicle.Teleport(Main.Vehicle.GlobalPosition, 0f, 0f); }
        if (t == 230) Save("04_final_pfeil");
        if (t == 240)
        {
            int evo = -1;
            for (int i = 0; i < Main.Pool.Count; i++) if (Main.Pool[i].Kind == CardKind.Evolution) { evo = i; break; }
            if (evo >= 0) Main.CelebrateEvolutionForTest(Main.Pool[evo]);
        }
        if (t == 300) Save("05_evolution");
        if (t == 320)
        {
            c.Report.AddHarm(HarmSource.Spit, 140f);
            c.Report.AddHarm(HarmSource.Crowd, 70f);
            c.GodMode = false;
            c.Resources.TakeDamage(c.Resources.MaxHp * 10f);
        }
        if (t == 420)
        {
            Save("06_wrack_grund");
            bool ok = _kind2 != _kind3 && Main.Evolutions == 1 && Main.EndTextForTest().Contains(ZweiAmSteuer.UI.Loc.T("WRECK_CAUSE_2"));
            GD.Print($"KOOP-BILDER {(ok ? "OK" : "FEHLER")}: stopp2={_kind2} stopp3={_kind3} evolutionen={Main.Evolutions} ordner={ProjectSettings.GlobalizePath(_dir)}");
            Main.GetTree().Quit();
        }
    }

    private void Save(string name) => Main.GetViewport().GetTexture().GetImage().SavePng($"{ProjectSettings.GlobalizePath(_dir)}/{name}.png");
}
