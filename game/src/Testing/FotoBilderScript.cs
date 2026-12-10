using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Clips;
using ZweiAmSteuer.Core.Input;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Screenshot-Serie mit dem Fotomodus (Plan 3.23, 3.28): <c>--foto-bilder=ordner</c>. Der Wagen fährt Kreise durch eine
/// volle Horde (Stresstest, 300 Gegner), der Schütze feuert. Dann hält der Fotomodus jede Kamerafahrt kurz laufen,
/// friert ein und speichert ein Foto (1920 × 1080). Braucht ein Fenster (Cloud: <c>xvfb-run</c>,
/// <c>--rendering-driver opengl3</c>); mit <c>--biom=…</c> und <c>--wagen=…</c> für andere Biome und Wagen.
/// </summary>
internal sealed class FotoBilderScript : RunScript
{
    private const uint Warmup = 900, PerShot = 150;
    private readonly string _dir;
    private int _shot = -1;
    private uint _shotStart;

    public FotoBilderScript(Main main, string dir) : base(main) => _dir = dir;

    public override bool AimsAhead => true;

    public override bool Fill(uint t, PlayerInputPacket[] packets)
    {
        float steer = Mathf.Sin(t / 140f) * 0.6f;
        packets[0] = new PlayerInputPacket { Tick = t, StickLeft = new System.Numerics.Vector2(steer, 0f), Primary = 0.85f };
        packets[1] = new PlayerInputPacket { Tick = t, Primary = 1f };
        return true;
    }

    public override void Frame()
    {
        var m = Main;
        var photo = m.Photo;
        uint t = (uint)Engine.GetPhysicsFrames();
        if (t == 5)
        {
            m.Combat.GodMode = true;
            m.Combat.StressTest = true;
        }
        if (t < Warmup) return;
        if (_shot < 0)
        {
            m.TogglePhoto();
            photo.ToggleLive();
            _shot = 0;
            _shotStart = t;
            photo.SetMove(CameraMoves.All[1]);
            return;
        }
        var moves = CameraMoves.All;
        int index = 1 + _shot; // Frei zuletzt, dann aus der Kreisfahrt heraus
        uint into = t - _shotStart;
        if (into == PerShot - 30 && photo.Live) photo.ToggleLive();
        if (into == PerShot - 20)
        {
            var move = moves[index % moves.Length];
            photo.TakePhoto(_dir, $"{_shot + 1:00}_{move.ToString().ToLowerInvariant()}");
        }
        if (into < PerShot) return;
        _shot++;
        _shotStart = t;
        if (_shot >= moves.Length)
        {
            GD.Print($"FOTO-BILDER OK: {moves.Length} Fotos in {ProjectSettings.GlobalizePath(_dir)}, letztes {photo.LastPhoto}");
            m.GetTree().Quit(0);
            return;
        }
        if (!photo.Live) photo.ToggleLive();
        var next = moves[(1 + _shot) % moves.Length];
        if (next == CameraMove.Free)
        {
            // Frei: tief über dem Sand, schräg auf den Wagen.
            var car = m.Vehicle.GlobalPosition;
            photo.SetMove(CameraMove.Chase);
            photo.SetMove(CameraMove.Free);
            photo.FlyFree(System.Numerics.Vector2.Zero, 0.4f, new System.Numerics.Vector2(0.3f, 0f), false, 0.5f);
            GD.Print($"Freie Kamera bei Wagen {car}");
        }
        else photo.SetMove(next);
    }
}
