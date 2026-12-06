using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Input;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Bilder der Arena (<c>--bilder=ordner</c>, mit <c>--biom=camping</c> auch der Campingplatz): stellt den Wagen an
/// feste Orte (Start, Promenade, Strand, Wasserkante, Schwimmmeister) und speichert je ein Bild aus der Spielkamera.
/// Zum Prüfen von Umgebungs-Änderungen; braucht ein Fenster (Cloud: <c>xvfb-run</c>, <c>--rendering-driver opengl3</c>).
/// </summary>
internal sealed class BilderScript : RunScript
{
    private readonly string _dir;

    private static readonly (string Name, Vector3 Pos, float Heading)[] Spots =
    {
        ("start", new Vector3(0, 0.3f, 0), 0f),
        ("promenade", new Vector3(-122f, 0.3f, 30f), 0f),
        ("duenen_weg", new Vector3(-100f, 0.3f, 78f), 0f),
        ("strandkoerbe", new Vector3(-70f, 0.3f, 40f), 0f),
        ("schirme", new Vector3(40f, 0.3f, -40f), 0f),
        ("volleyball", new Vector3(-10f, 0.3f, 112f), 0f),
        ("strandbar", new Vector3(55f, 0.3f, 118f), 0f),
        ("rettungsstation", new Vector3(92f, 0.3f, 20f), 0f),
        ("rettungsturm", new Vector3(96f, 0.3f, 56f), 0f),
        ("wasserkante", new Vector3(112f, 0.3f, 60f), 0f),
        ("seebruecke", new Vector3(125f, 0.3f, -90f), 0f),
    };

    public BilderScript(Main main, string dir) : base(main) => _dir = dir;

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

    public override void Check(uint t)
    {
        int i = (int)(t / 40);
        int phase = (int)(t % 40);
        if (i == Spots.Length && phase == 1)
        {
            // Übersicht von oben: ganze Arena in einem Bild.
            var cam = new Camera3D { Fov = 70f, Far = 900f };
            Main.AddChild(cam);
            cam.GlobalPosition = new Vector3(0, 250f, 40f);
            cam.LookAt(new Vector3(0, 0, 0), Vector3.Forward);
            cam.MakeCurrent();
        }
        if (i == Spots.Length && phase == 20)
            Main.GetViewport().GetTexture().GetImage().SavePng($"{ProjectSettings.GlobalizePath(_dir)}/{i:00}_uebersicht.png");
        if (i > Spots.Length)
        {
            GD.Print($"BILDER OK: {Spots.Length + 1} Bilder in {_dir}");
            Main.GetTree().Quit(0);
            return;
        }
        var s = Spots[i];
        if (phase == 1) Main.Vehicle.Teleport(s.Pos, s.Heading, 0f);
        if (i == 4 && phase == 2)
        {
            // Für die Minikarte: ein paar Gegner und Kunden.
            var c = Main.Combat;
            for (int k = 0; k < 40; k++) c.Enemies.Spawn(new System.Numerics.Vector2(s.Pos.X - 30f + k * 1.5f, s.Pos.Z - 25f + (k % 5) * 3f), k % 7 == 0 ? Core.Combat.EnemyArchetype.Crab : Core.Combat.EnemyArchetype.Gnome);
            c.Customers.Spawn(new System.Numerics.Vector2(-60f, 80f), Core.Combat.IceFlavor.Pistachio);
            c.Customers.Spawn(new System.Numerics.Vector2(100f, -120f), Core.Combat.IceFlavor.Strawberry);
            for (int k = 0; k < c.Enemies.Count; k++) c.Enemies[k].StunTimer = 99f;
        }
        if (phase == 39)
            Main.GetViewport().GetTexture().GetImage().SavePng($"{ProjectSettings.GlobalizePath(_dir)}/{i:00}_{s.Name}.png");
    }
}
