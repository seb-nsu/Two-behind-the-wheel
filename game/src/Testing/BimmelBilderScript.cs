using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Bilder der Bimmel (<c>--bimmel-bilder=ordner</c>, 07.12.2026): Kunden und Gegner im Umkreis, Schallwelle beim Anstimmen,
/// Kunden mit Noten auf dem Weg zum Wagen, Funkspruch der Chefin. Braucht ein Fenster (Cloud: <c>xvfb-run</c>, <c>--rendering-driver opengl3</c>).
/// </summary>
internal sealed class BimmelBilderScript : RunScript
{
    private readonly string _dir;
    private const uint Ring = 90;

    public BimmelBilderScript(Main main, string dir) : base(main) => _dir = dir;

    public override string? DefaultLanguage => "de";

    public override void Prepare()
    {
        Main.Combat.SpawningEnabled = false;
        Main.Combat.GodMode = true;
        System.IO.Directory.CreateDirectory(ProjectSettings.GlobalizePath(_dir));
    }

    public override bool Fill(uint tick, PlayerInputPacket[] packets)
    {
        var p1 = new PlayerInputPacket { Tick = tick };
        if (tick == Ring) p1.Buttons |= InputButtons.Horn;
        packets[0] = p1;
        packets[1] = new PlayerInputPacket { Tick = tick };
        return true;
    }

    public override void Check(uint t)
    {
        var c = Main.Combat;
        var at = new System.Numerics.Vector2(Main.Vehicle.GlobalPosition.X, Main.Vehicle.GlobalPosition.Z);
        if (t == 10)
        {
            c.Customers.Spawn(at + new System.Numerics.Vector2(20f, -6f), IceFlavor.Strawberry);
            c.Customers.Spawn(at + new System.Numerics.Vector2(-19f, -9f), IceFlavor.Pistachio);
            for (int i = 0; i < 24; i++)
            {
                float a = i * 0.9f;
                c.Enemies.Spawn(at + new System.Numerics.Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (28f + i % 5 * 3f));
            }
        }
        if (t == Ring + 6) Save("01_bimmel_welle");
        if (t == Ring + 240) Save("02_bimmel_kunden_kommen");
        if (t == Ring + 250)
        {
            // Funkspruch zum Bimmel-Kunden (Text und Farbe), ohne auf einen Treffer zu warten.
            Main.Hud.Radio(Loc("CHEF_PREFIX", Loc("CHEF_CHIME_3")), 5.0, ZweiAmSteuer.Core.Run.ChefMood.Pleased);
        }
        if (t == Ring + 270)
        {
            Save("03_funk_chefin");
            GD.Print($"BIMMEL-BILDER OK: gelaeutet={c.Report.Chimes} gehoert={c.LastChimeHeard} gelockt={c.LastChimeLured} ordner={ProjectSettings.GlobalizePath(_dir)}");
            Main.GetTree().Quit();
        }
    }

    private static string Loc(string key, params object[] args) => ZweiAmSteuer.UI.Loc.F(key, args);

    private void Save(string name) => Main.GetViewport().GetTexture().GetImage().SavePng($"{ProjectSettings.GlobalizePath(_dir)}/{name}.png");
}
