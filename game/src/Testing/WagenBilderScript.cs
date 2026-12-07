using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Run;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Bilder vom Wagen als Unikat und vom Schlusskunden (<c>--wagen-bilder=ordner</c>, 07.12.2026): Wagen ohne Schmuck,
/// mit allen Trophäen, beschädigt, dazu der Schlusskunde im Final-Sprint. Braucht ein Fenster
/// (Cloud: <c>xvfb-run</c>, <c>--rendering-driver opengl3</c>).
/// </summary>
internal sealed class WagenBilderScript : RunScript
{
    private readonly string _dir;
    private Camera3D? _cam;

    private static readonly (string Name, TruckTrophy Trophies, int Stars, float Hp, Vector3 Cam)[] Shots =
    {
        ("wagen_neu", TruckTrophy.None, 0, 1f, new Vector3(7f, 5f, -8f)),
        ("wagen_trophaeen_vorn", All(), 3, 1f, new Vector3(7f, 5f, -8f)),
        ("wagen_trophaeen_hinten", All(), 3, 1f, new Vector3(-7f, 6f, 8f)),
        ("wagen_delle", All(), 2, 0.6f, new Vector3(-7f, 4.5f, -7f)),
        ("wagen_wrackreif", TruckTrophy.GnomeOrnament | TruckTrophy.TipJar, 1, 0.15f, new Vector3(7f, 4.5f, -8f)),
    };

    private static TruckTrophy All()
    {
        var all = TruckTrophy.None;
        foreach (var t in ShiftScore.AllTrophies) all |= t;
        return all;
    }

    public WagenBilderScript(Main main, string dir) : base(main) => _dir = dir;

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

    private string File(int i, string name) => $"{ProjectSettings.GlobalizePath(_dir)}/{i:00}_{name}.png";

    public override void Check(uint t)
    {
        int i = (int)(t / 40);
        int phase = (int)(t % 40);
        var v = Main.Vehicle;
        if (i < Shots.Length)
        {
            var s = Shots[i];
            if (phase == 1)
            {
                v.Teleport(new Vector3(0, 0.3f, 0), 0f, 0f);
                v.Dressing.Override = (s.Trophies, s.Stars, s.Hp);
                _cam ??= new Camera3D { Fov = 40f, Far = 400f };
                if (_cam.GetParent() == null) Main.AddChild(_cam);
                _cam.MakeCurrent();
            }
            if (phase >= 1 && _cam != null)
            {
                var at = v.GlobalPosition + new Vector3(0, 1.4f, 0);
                _cam.GlobalPosition = at + s.Cam;
                _cam.LookAt(at, Vector3.Up);
            }
            if (phase == 39) Main.GetViewport().GetTexture().GetImage().SavePng(File(i, s.Name));
            return;
        }
        if (i == Shots.Length)
        {
            // Schlusskunde: Runde bis Minute 14 vorspulen, Kamera schräg über Wagen und Ziel.
            if (phase == 1)
            {
                v.Dressing.Override = null;
                var pos = new System.Numerics.Vector2(v.GlobalPosition.X, v.GlobalPosition.Z);
                Main.Director.SkipAhead(RunDirector.FinalOpensAt + 1f - Main.Director.Time, pos, Main.RunRng, Main.Combat.ArenaHalfExtent);
                var f = Main.Director.FinalPos;
                v.Teleport(new Vector3(f.X, 0.3f, f.Y + 22f), Mathf.Pi, 0f);
            }
            if (phase >= 2 && _cam != null)
            {
                var f = Main.Director.FinalPos;
                var at = new Vector3(f.X, 3f, f.Y + 8f);
                _cam.Fov = 55f;
                _cam.GlobalPosition = at + new Vector3(14f, 16f, 26f);
                _cam.LookAt(at, Vector3.Up);
            }
            if (phase == 39) Main.GetViewport().GetTexture().GetImage().SavePng(File(i, "schlusskunde"));
            return;
        }
        GD.Print($"WAGEN-BILDER OK: {Shots.Length + 1} Bilder in {_dir}");
        Main.GetTree().Quit(0);
    }
}
