using System.Linq;
using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Gegner-Galerie (C-08): stellt jeden Gegnertyp in einer Reihe vor den Wagen und speichert ein Bild.
/// Zum Prüfen neuer Blockbench-Modelle: <c>godot --path game -- --gegner-galerie=C:/pfad/zum/ordner</c>
/// (braucht ein Fenster; in der Cloud mit <c>xvfb-run</c> und <c>--rendering-driver opengl3</c>).
/// </summary>
internal sealed class GalleryScript : RunScript
{
    private readonly string _dir;

    public GalleryScript(Main main, string dir) : base(main) => _dir = dir;

    public override string? DefaultLanguage => "de";

    public override void Prepare()
    {
        Main.Combat.SpawningEnabled = false;
        Main.Combat.GodMode = true;
    }

    public override bool Fill(uint tick, PlayerInputPacket[] packets)
    {
        packets[0] = new PlayerInputPacket { Tick = tick };
        packets[1] = new PlayerInputPacket { Tick = tick };
        return true;
    }

    public override void Check(uint t)
    {
        var c = Main.Combat;
        var v = Main.Vehicle.GlobalPosition;
        var here = new System.Numerics.Vector2(v.X, v.Z);
        if (t == 5)
        {
            c.Enemies.Clear();
            var row = new[]
            {
                EnemyArchetype.Gnome, EnemyArchetype.Bucket, EnemyArchetype.Kamikaze, EnemyArchetype.Elite, EnemyArchetype.Crab,
                EnemyArchetype.Spitter, EnemyArchetype.Lifeguard, EnemyArchetype.Mole, EnemyArchetype.Mole, EnemyArchetype.Gull,
            };
            for (int k = 0; k < row.Length; k++)
                c.Enemies.Spawn(here + new System.Numerics.Vector2(-11.7f + k * 2.6f, -5.5f), row[k], k == 0 ? IceFlavor.Strawberry : IceFlavor.Pistachio);
            c.Enemies[8].State = EnemyState.Attack; // ein Maulwurf aufgetaucht, einer als Erdhügel
            c.Enemies[8].AttackTimer = 10f;
            // Zweite Reihe neben dem Wagen: Quallen-Pfütze, Klammer-Krake frei und eine am Wagen (rechte Seite).
            c.Enemies.Spawn(here + new System.Numerics.Vector2(-6f, -1f), EnemyArchetype.Jelly);
            c.Enemies.Spawn(here + new System.Numerics.Vector2(-9f, 1.5f), EnemyArchetype.Octopus);
            c.Enemies.Spawn(here + new System.Numerics.Vector2(2f, 0f), EnemyArchetype.Octopus);
            c.Enemies[c.Enemies.Count - 1].State = EnemyState.Attack;
            c.Enemies[c.Enemies.Count - 1].Heading = System.MathF.PI / 2f;
            for (int k = 0; k < c.Enemies.Count; k++) c.Enemies[k].StunTimer = 0.4f; // stehen still fürs Bild
        }
        if (t == 18)
        {
            for (int k = 0; k < c.Enemies.Count; k++) c.Enemies[k].StunTimer = 0f;
            System.IO.Directory.CreateDirectory(_dir);
        }
        if (t != 20) return;
        string file = $"{_dir}/gegner_galerie.png";
        Main.GetViewport().GetTexture().GetImage().SavePng(file);
        GD.Print($"GALERIE OK: {c.Enemies.Count} Gegner, Bild {file}");
        Main.GetTree().Quit(0);
    }
}
