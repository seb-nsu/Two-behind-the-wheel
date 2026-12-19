using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Input;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Bilder der Arena (<c>--bilder=ordner</c>, mit <c>--biom=camping</c>, <c>--biom=garten</c> <c>--biom=hafen</c> bzw. <c>--biom=vulkan</c> auch Campingplatz, Kleingarten, Hafen und Vulkan-Freizeitpark): stellt den Wagen an
/// feste Orte (Start, Promenade, Strand, Wasserkante, Schwimmmeister) und speichert je ein Bild aus der Spielkamera.
/// Zum Prüfen von Umgebungs-Änderungen; braucht ein Fenster (Cloud: <c>xvfb-run</c>, <c>--rendering-driver opengl3</c>).
/// </summary>
internal sealed class BilderScript : RunScript
{
    private readonly string _dir;

    private static (string Name, Vector3 Pos, float Heading)[]? s_spots;

    /// <summary>Feste Orte je Biom, dahinter die Greif-Poller (Wagen 7 m südlich davon).</summary>
    private static (string Name, Vector3 Pos, float Heading)[] Spots => s_spots ??= BuildSpots();

    private static (string Name, Vector3 Pos, float Heading)[] BuildSpots()
    {
        var biome = ZweiAmSteuer.Net.NetSession.Biome;
        var list = new System.Collections.Generic.List<(string Name, Vector3 Pos, float Heading)>(biome switch
        {
            ZweiAmSteuer.Core.World.BiomeId.Camping => CampingSpots,
            ZweiAmSteuer.Core.World.BiomeId.Garden => GardenSpots,
            ZweiAmSteuer.Core.World.BiomeId.Harbour => HarbourSpots,
            ZweiAmSteuer.Core.World.BiomeId.Volcano => VolcanoSpots,
            _ => BeachSpots,
        });
        var posts = ZweiAmSteuer.Core.World.HookPosts.For(biome);
        for (int i = 0; i < posts.Count; i++)
            list.Add(($"greifpoller_{i + 1}", new Vector3(posts[i].X, 0.3f, posts[i].Y + 7f), 0f));
        return list.ToArray();
    }

    private static readonly (string Name, Vector3 Pos, float Heading)[] VolcanoSpots =
    {
        ("start", new Vector3(0, 0.3f, 0), 3.14f),
        ("eingang", new Vector3(0, 0.3f, 50f), 0f),
        ("lava_bach", new Vector3(60f, 0.3f, -45f), -1.57f),
        ("damm", new Vector3(50f, 0.3f, 60f), -1.57f),
        ("vulkan", new Vector3(60f, 0.3f, -60f), -0.8f),
        ("kirmes", new Vector3(-20f, 0.3f, 40f), 1.57f),
        ("lavasee", new Vector3(-80f, 0.3f, 125f), 0f),
        ("achterbahn", new Vector3(-50f, 0.3f, -5f), 0f),
        ("dinoland", new Vector3(70f, 0.3f, 118f), 1.57f),
    };

    private static readonly (string Name, Vector3 Pos, float Heading)[] HarbourSpots =
    {
        ("start", new Vector3(0, 0.3f, 0), 0f),
        ("kaistrasse", new Vector3(36f, 0.3f, -40f), 0f),
        ("steg", new Vector3(60f, 0.6f, -60f), -1.57f),
        ("seebruecke", new Vector3(110f, 0.6f, 5f), -1.57f),
        ("terminal", new Vector3(-60f, 0.3f, -30f), 0f),
        ("kran", new Vector3(-85f, 0.3f, -50f), 0f),
        ("fischmarkt", new Vector3(-35f, 0.3f, 60f), 3.14f),
        ("fischereihafen", new Vector3(-105f, 0.6f, 60f), 3.14f),
        ("werft", new Vector3(-6f, 0.3f, 100f), 0f),
    };

    private static readonly (string Name, Vector3 Pos, float Heading)[] GardenSpots =
    {
        ("start", new Vector3(0, 0.3f, 0), 0f),
        ("vereinsheim", new Vector3(0f, 0.3f, 50f), 0f),
        ("alte_kolonie", new Vector3(-64f, 0.3f, -40f), 0f),
        ("alte_kolonie_innen", new Vector3(-90f, 0.3f, -62f), 1.57f),
        ("gemuese", new Vector3(64f, 0.3f, -40f), 0f),
        ("laubenpieper", new Vector3(-64f, 0.3f, 100f), 0f),
        ("festwiese", new Vector3(36f, 0.3f, 62f), 0f),
        ("teich", new Vector3(64f, 0.3f, 100f), -1.57f),
        ("ringweg", new Vector3(-118f, 0.3f, 40f), 0f),
        ("obstwiese", new Vector3(140f, 0.3f, -40f), 0f),
    };

    private static readonly (string Name, Vector3 Pos, float Heading)[] CampingSpots =
    {
        ("start", new Vector3(0, 0.3f, 0), 0f),
        ("rezeption", new Vector3(0f, 0.3f, 50f), 0f),
        ("dauercamper", new Vector3(-50f, 0.3f, -40f), 0f),
        ("waschhaus", new Vector3(-50f, 0.3f, -62f), 0f),
        ("zeltwiese", new Vector3(50f, 0.3f, -40f), 0f),
        ("grillplatz", new Vector3(50f, 0.3f, -62f), 0f),
        ("brandecke", new Vector3(-50f, 0.3f, 110f), 0f),
        ("familien", new Vector3(50f, 0.3f, 110f), 0f),
        ("spielplatz", new Vector3(0f, 0.3f, 140f), 0f),
        ("wald", new Vector3(-100f, 0.3f, 10f), 0f),
        ("badesee", new Vector3(96f, 0.3f, 60f), 0f),
        ("steg", new Vector3(112f, 0.3f, 52f), 0f),
    };

    private static readonly (string Name, Vector3 Pos, float Heading)[] BeachSpots =
    {
        ("start", new Vector3(ZweiAmSteuer.Core.World.BeachLayout.ArenaStart.X, 0.3f, ZweiAmSteuer.Core.World.BeachLayout.ArenaStart.Y), 0f),
        ("start_alt", new Vector3(0, 0.3f, 0), 0f),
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

    private Camera3D? _cam;

    private static (string Name, Vector3 From, Vector3 At)[] Views => ZweiAmSteuer.Net.NetSession.Biome switch
    {
        ZweiAmSteuer.Core.World.BiomeId.Camping => CampingViews,
        ZweiAmSteuer.Core.World.BiomeId.Garden => GardenViews,
        ZweiAmSteuer.Core.World.BiomeId.Harbour => HarbourViews,
        ZweiAmSteuer.Core.World.BiomeId.Volcano => VolcanoViews,
        _ => BeachViews,
    };

    private static readonly (string Name, Vector3 From, Vector3 At)[] GardenViews =
    {
        ("uebersicht", new Vector3(0, 250f, 40f), Vector3.Zero),
        ("blick_alte_kolonie", new Vector3(-60f, 45f, -10f), new Vector3(-80f, 0, -80f)),
        ("blick_gemuese", new Vector3(60f, 45f, -10f), new Vector3(80f, 0, -80f)),
        ("blick_laubenpieper", new Vector3(-60f, 45f, 140f), new Vector3(-80f, 0, 80f)),
        ("blick_teich_festwiese", new Vector3(20f, 50f, 140f), new Vector3(70f, 0, 70f)),
        ("blick_start", new Vector3(0f, 40f, 75f), new Vector3(0f, 0, 25f)),
        ("blick_riesenzwerg", new Vector3(-64f, 22f, -50f), new Vector3(-80f, 3f, -80f)),
        ("blick_gartenparty", new Vector3(-64f, 22f, 108f), new Vector3(-80f, 0, 80f)),
        ("blick_wildnis", new Vector3(64f, 22f, -50f), new Vector3(80f, 0, -80f)),
    };

    private static readonly (string Name, Vector3 From, Vector3 At)[] VolcanoViews =
    {
        ("uebersicht", new Vector3(0, 250f, 40f), Vector3.Zero),
        ("blick_vulkan", new Vector3(30f, 45f, -30f), new Vector3(110f, 10f, -110f)),
        ("blick_damm", new Vector3(55f, 18f, 45f), new Vector3(78f, 0, 60f)),
        ("blick_kirmes", new Vector3(-10f, 40f, 90f), new Vector3(-60f, 0, 90f)),
        ("blick_achterbahn", new Vector3(-20f, 30f, 0f), new Vector3(-55f, 0, -40f)),
    };

    private static readonly (string Name, Vector3 From, Vector3 At)[] HarbourViews =
    {
        ("uebersicht", new Vector3(0, 250f, 40f), Vector3.Zero),
        ("blick_stege", new Vector3(30f, 50f, -20f), new Vector3(110f, 0, -40f)),
        ("blick_terminal", new Vector3(-40f, 50f, 10f), new Vector3(-90f, 0, -70f)),
        ("blick_fischereihafen", new Vector3(-50f, 50f, 50f), new Vector3(-105f, 0, 105f)),
        ("blick_leuchtturm", new Vector3(110f, 25f, 30f), new Vector3(154f, 5f, 5f)),
    };

    private static readonly (string Name, Vector3 From, Vector3 At)[] BeachViews =
    {
        ("uebersicht", new Vector3(0, 250f, 40f), Vector3.Zero),
    };

    private static readonly (string Name, Vector3 From, Vector3 At)[] CampingViews =
    {
        ("uebersicht", new Vector3(0, 250f, 40f), Vector3.Zero),
        ("blick_dauercamper", new Vector3(-75f, 45f, -20f), new Vector3(-75f, 0, -80f)),
        ("blick_zeltwiese", new Vector3(75f, 45f, -20f), new Vector3(75f, 0, -80f)),
        ("blick_brandecke", new Vector3(-75f, 45f, 130f), new Vector3(-75f, 0, 75f)),
        ("blick_familien_see", new Vector3(60f, 50f, 140f), new Vector3(100f, 0, 70f)),
        ("blick_wald", new Vector3(-90f, 40f, 30f), new Vector3(-140f, 0, 0f)),
        ("blick_start", new Vector3(0f, 40f, 75f), new Vector3(0f, 0, 25f)),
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
        var views = Views;
        if (i >= Spots.Length && i < Spots.Length + views.Length)
        {
            // Übersichten aus einer freien Kamera: ganze Arena von oben, am Campingplatz dazu Schrägblicke auf die Viertel.
            var v = views[i - Spots.Length];
            if (phase == 1)
            {
                _cam ??= new Camera3D { Fov = 70f, Far = 900f };
                if (_cam.GetParent() == null) Main.AddChild(_cam);
                _cam.GlobalPosition = v.From;
                _cam.LookAt(v.At, v.From.Y > 100f ? Vector3.Forward : Vector3.Up);
                _cam.MakeCurrent();
            }
            if (phase == 20)
                Main.GetViewport().GetTexture().GetImage().SavePng($"{ProjectSettings.GlobalizePath(_dir)}/{i:00}_{v.Name}.png");
            return;
        }
        if (i >= Spots.Length + views.Length)
        {
            GD.Print($"BILDER OK: {Spots.Length + views.Length} Bilder in {_dir}");
            Main.GetTree().Quit(0);
            return;
        }
        if (i >= Spots.Length) return; // Übersicht läuft noch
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
