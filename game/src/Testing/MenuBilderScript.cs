using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Bilder zur Testrunde vom 07.12.2026 (<c>--menue-bilder=ordner</c>): Mutanten-Möwen im Anflug und im Sturzflug,
/// Werkzeugkasten am Boden, Hauptmenü, Einsatz-Briefing, Gegner-Codex (bekannt und Schattenriss), Hilfe in der Pause,
/// Firmenzentrale und Kartenpool. Mit <c>--lang=ja</c> usw. in jeder Sprache.
/// Braucht ein Fenster (Cloud: <c>xvfb-run</c>, <c>--rendering-driver opengl3</c>).
/// </summary>
internal sealed class MenuBilderScript : RunScript
{
    private readonly string _dir;
    private int _menuFrame = -1;
    private ulong _lastProcessFrame = ulong.MaxValue;

    public MenuBilderScript(Main main, string dir) : base(main) => _dir = dir;

    public override string? DefaultLanguage => "de";

    public override void Prepare()
    {
        Main.Combat.SpawningEnabled = false;
        Main.Combat.GodMode = true;
        System.IO.Directory.CreateDirectory(ProjectSettings.GlobalizePath(_dir));
        foreach (var t in new[] { EnemyArchetype.Gnome, EnemyArchetype.Elite, EnemyArchetype.Bucket, EnemyArchetype.Gull, EnemyArchetype.Crab })
            Main.Profile.MarkSeen(t);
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
        var at = new System.Numerics.Vector2(Main.Vehicle.GlobalPosition.X, Main.Vehicle.GlobalPosition.Z);
        if (t == 10)
        {
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.05f;
                c.Enemies.Spawn(at + new System.Numerics.Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 12f, EnemyArchetype.Gull);
            }
            for (int i = 0; i < 10; i++) c.Enemies.Spawn(at + new System.Numerics.Vector2(-14f + i * 3f, -16f));
            c.Drops.Spawn(at + new System.Numerics.Vector2(5f, -6f), DropKind.RepairKit);
        }
        if (t is 150 or 190 or 230) Save($"01_moewen_{t}");
        if (t == 240) _menuFrame = 0;
    }

    public override void Frame()
    {
        if (_menuFrame < 0) return;
        ulong pf = Engine.GetProcessFrames();
        if (pf == _lastProcessFrame) return;
        _lastProcessFrame = pf;
        switch (_menuFrame++)
        {
            case 0: Main.OpenMenuForTest(MenuPage.Main); break;
            case 8: Save("02_hauptmenue"); Main.OpenMenuForTest(MenuPage.Main, MenuPage.Briefing); break;
            case 16: Save("03_briefing"); Down(4); break;
            case 24: Save("04_briefing_moewe"); Main.OpenMenuForTest(MenuPage.Main, MenuPage.Codex); break;
            case 32: Down(3); break;
            case 40: Save("05_codex_moewe"); Down(1); break;
            case 48: Save("06_codex_unbekannt"); Main.OpenMenuForTest(MenuPage.Pause, MenuPage.Controls); break;
            case 56: Save("07_hilfe"); Main.OpenMenuForTest(MenuPage.Pause); break;
            case 64: Save("08_pause"); Main.OpenMenuForTest(MenuPage.Main, MenuPage.Workshop); break;
            case 72: Save("09_firmenzentrale"); Main.OpenMenuForTest(MenuPage.Main, MenuPage.Cards); break;
            case 80:
                Save("10_kartenpool");
                GD.Print($"MENUE-BILDER OK: ordner={ProjectSettings.GlobalizePath(_dir)}");
                Main.GetTree().Quit();
                break;
        }
    }

    private static void Down(int n)
    {
        for (int i = 0; i < n; i++)
        {
            Input.ParseInputEvent(new InputEventAction { Action = "ui_down", Pressed = true });
            Input.ParseInputEvent(new InputEventAction { Action = "ui_down", Pressed = false });
        }
    }

    private void Save(string name) => Main.GetViewport().GetTexture().GetImage().SavePng($"{ProjectSettings.GlobalizePath(_dir)}/{name}.png");
}
