using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Clips;
using ZweiAmSteuer.Core.Input;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Beispiel-Clip mit echter Aufnahme (<c>--replay-clip=ordner</c>, braucht ein Fenster; in der Cloud mit
/// <c>xvfb-run … --rendering-driver opengl3</c>): Ein Bot fährt Schlangenlinien und schießt, nach 18 Sekunden Echtzeit
/// drückt das Skript die Replay-Taste und beendet sich, sobald beide Clips im Ordner liegen. Prüft nebenbei, dass die
/// Aufnahme wirklich Bilder liefert (nicht nur die künstlichen aus <c>--replay-test</c>).
/// </summary>
internal sealed class ReplayLiveScript : RunScript
{
    private readonly string _dir;
    private ulong _startMs;
    private bool _pressed;

    public ReplayLiveScript(Main main, string dir) : base(main) => _dir = dir;

    public override bool AimsAhead => true;

    public override void Prepare()
    {
        ReplayRecorder.OutputDirOverride = _dir;
        ClipSettings.SetForTest(replay: true, streamer: false);
        Main.Combat.GodMode = true;
        _startMs = Time.GetTicksMsec();
    }

    public override bool Fill(uint t, PlayerInputPacket[] packets)
    {
        var p1 = new PlayerInputPacket { Tick = t, Primary = 1f };
        p1.StickLeft = new System.Numerics.Vector2(Mathf.Sin(t / 70f) * 0.8f, 0f);
        if (t % 400 is > 250 and < 300) p1.Buttons |= InputButtons.Drift;
        var p2 = new PlayerInputPacket { Tick = t, Primary = 1f };
        if (t % 600 == 300) { p1.Buttons |= InputButtons.Horn; p2.Buttons |= InputButtons.Horn; }
        packets[0] = p1;
        packets[1] = p2;
        return true;
    }

    public override void Frame()
    {
        var rec = Game.Current?.Replay;
        if (rec == null) { Quit("REPLAY-CLIP FEHLER: kein Game/Replay", 1); return; }
        ulong ms = Time.GetTicksMsec() - _startMs;
        if (!_pressed && ms > 18_000)
        {
            _pressed = true;
            GD.Print($"Replay: {rec.BufferedFrames} Bilder ({rec.BufferedBytes / 1024} KB), verworfen {rec.DroppedFrames}, Aufnahme {rec.Capturing}");
            if (!rec.Capturing || rec.BufferedFrames < 60) { Quit($"REPLAY-CLIP FEHLER: nur {rec.BufferedFrames} Bilder aufgenommen", 1); return; }
            rec.RequestSave();
            return;
        }
        if (_pressed && !rec.Exporting && rec.LastResult is { } r)
        {
            bool ok = r.Files.Count == 2;
            Quit($"REPLAY-CLIP {(ok ? "OK" : "FEHLER")}: {string.Join(", ", r.Files)} {r.Error}", ok ? 0 : 1);
        }
        if (ms > 120_000) Quit("REPLAY-CLIP FEHLER: Zeitüberschreitung", 1);
    }

    private void Quit(string line, int code)
    {
        if (code == 0) GD.Print(line); else GD.PrintErr(line);
        ReplayRecorder.OutputDirOverride = null;
        Main.GetTree().Quit(code);
    }
}
