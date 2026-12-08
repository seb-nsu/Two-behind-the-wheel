using System;
using System.IO;
using System.Linq;
using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Clips;
using ZweiAmSteuer.Core.Clips;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Replay-Test (<c>--replay-test</c>, Plan 5.8): Headless nimmt das Spiel kein Bild auf, deshalb schiebt der Test drei
/// Sekunden künstliche Bilder (ein Quadrat wandert von links nach rechts) und einen Sinuston in den Puffer. Dann:
/// Taste R speichert, beide Clips entstehen (mit FFmpeg als MP4, sonst AVI), der AVI-Weg hat die erwarteten Maße
/// (Hochformat 608 × 1080), ein leerer Puffer meldet sich, der Streamer-Modus blendet Adresse und Steam-Namen aus und
/// schreibt die OBS-Dateien.
/// </summary>
internal sealed class ReplayScript : RunScript
{
    private const string Dir = "user://replay-test";
    private int _frame;
    private int _saveFrame = -1;
    private int _emptyFrame = -1;
    private string _error = "";
    private string _report = "";

    public ReplayScript(Main main) : base(main) { }

    public override bool Fill(uint t, PlayerInputPacket[] packets)
    {
        packets[0] = new PlayerInputPacket { Tick = t };
        packets[1] = new PlayerInputPacket { Tick = t };
        return true;
    }

    private void Fail(string why) => _error = _error.Length == 0 ? why : _error;

    public override void Frame()
    {
        var rec = Game.Current?.Replay;
        if (rec == null) { Finish("kein Game/Replay"); return; }
        _frame++;
        if (_frame == 1)
        {
            Main.Combat.GodMode = true;
            ClipSettings.SetForTest(replay: true, streamer: false);
            ReplayRecorder.OutputDirOverride = Dir;
            string abs = ProjectSettings.GlobalizePath(Dir);
            if (Directory.Exists(abs)) Directory.Delete(abs, recursive: true);
            rec.ClearBuffer();
            FeedSynthetic(rec, seconds: 3.0);
            if (rec.BufferedFrames != 90) Fail($"{rec.BufferedFrames} Bilder im Puffer statt 90");
            if (rec.BufferedBytes <= 0) Fail("Puffer ohne Daten");
            // Taste R wie ein Spieler (InputMap, _Input des Recorders).
            Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.R, Pressed = true });
            Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.R, Pressed = false });
            return;
        }
        if (_saveFrame < 0)
        {
            if (rec.Exporting || rec.LastResult == null)
            {
                if (_frame > 60 * 60) Finish("Export dauert über 60 s");
                return;
            }
            _saveFrame = _frame;
            CheckSaved(rec);
            CheckAviPath(rec);
            CheckStreamer();
            rec.ClearBuffer();
            Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.R, Pressed = true });
            Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.R, Pressed = false });
            _emptyFrame = _frame;
            return;
        }
        if (_frame == _emptyFrame + 5)
        {
            if (rec.ToastText != Loc.T("CLIP_EMPTY")) Fail($"leerer Puffer meldet „{rec.ToastText}“");
            if (rec.Exporting) Fail("Export trotz leerem Puffer");
            Finish(null);
        }
    }

    private static void FeedSynthetic(ReplayRecorder rec, double seconds)
    {
        int frames = (int)Math.Round(seconds * ClipExport.Fps);
        for (int i = 0; i < frames; i++)
        {
            using var img = Image.CreateEmpty(960, 540, false, Image.Format.Rgb8);
            img.Fill(new Color(0.15f, 0.55f, 0.85f));
            float f = (float)i / (frames - 1);
            int x = (int)(f * 900);
            img.FillRect(new Rect2I(x, 230, 60, 60), new Color(1f, 0.6f, 0.75f));
            rec.PushFrame(img, i / (double)ClipExport.Fps, (x + 30) / 960f);
        }
        const int rate = 44100;
        var pcm = new short[(int)(seconds * rate) * 2];
        for (int i = 0; i < pcm.Length / 2; i++)
        {
            short v = (short)(Math.Sin(i * 2 * Math.PI * 440 / rate) * 8000);
            pcm[2 * i] = v;
            pcm[2 * i + 1] = v;
        }
        rec.PushAudio(pcm, rate);
    }

    private void CheckSaved(ReplayRecorder rec)
    {
        var r = rec.LastResult!;
        bool ffmpeg = ReplayRecorder.FindFfmpeg() != null;
        if (r.Files.Count != 2) Fail($"{r.Files.Count} Dateien statt 2 ({r.Error})");
        foreach (var f in r.Files)
            if (!File.Exists(f) || new FileInfo(f).Length < 1000) Fail($"Datei fehlt oder leer: {f}");
        if (!r.Files.Any(f => f.Contains("_hoch")) || !r.Files.Any(f => f.Contains("_quer"))) Fail("hoch/quer fehlt");
        if (ffmpeg && !r.Mp4) Fail($"FFmpeg da, aber kein MP4: {r.Error}");
        if (!ffmpeg && r.Files.Any(f => !f.EndsWith(".avi"))) Fail("ohne FFmpeg kein AVI");
        if (rec.ToastText.Length == 0) Fail("kein Hinweis nach dem Speichern");
        _report += $"ffmpeg={ffmpeg} dateien={string.Join(",", r.Files.Select(Path.GetFileName))} ";
    }

    private void CheckAviPath(ReplayRecorder rec)
    {
        var snap = rec.Snapshot();
        string dir = Path.Combine(ProjectSettings.GlobalizePath(Dir), "avi");
        var r = ReplayRecorder.Export(snap, dir, new DateTime(2026, 12, 8, 12, 0, 0), ffmpeg: null);
        if (r.Files.Count != 2 || r.Mp4) { Fail($"AVI-Weg: {r.Files.Count} Dateien, mp4={r.Mp4}, {r.Error}"); return; }
        string hoch = r.Files.First(f => f.Contains("_hoch"));
        var bytes = File.ReadAllBytes(hoch);
        int avih = IndexOf(bytes, "avih");
        int w = BitConverter.ToInt32(bytes, avih + 8 + 32), h = BitConverter.ToInt32(bytes, avih + 8 + 36);
        int frames = BitConverter.ToInt32(bytes, avih + 8 + 16), streams = BitConverter.ToInt32(bytes, avih + 8 + 24);
        if (w != 608 || h != 1080) Fail($"Hochformat {w}×{h} statt 608×1080");
        if (frames < 88 || frames > 91) Fail($"{frames} Bilder statt 90");
        if (streams != 2) Fail($"{streams} Spuren statt 2 (Bild + Ton)");
        _report += $"avi-hoch={w}x{h} bilder={frames} kb={bytes.Length / 1024} ";
    }

    private void CheckStreamer()
    {
        ClipSettings.SetForTest(replay: true, streamer: true);
        ClipSettings.PrivateNames.Add("Testfreundin");
        Main.Hud.Flash("Verbunden mit Testfreundin (192.168.178.20:7777)", 2.0);
        if (Main.Hud.BannerText.Contains("192.168") || Main.Hud.BannerText.Contains("Testfreundin"))
            Fail($"Streamer-Modus zeigt „{Main.Hud.BannerText}“");
        StreamOverlay.Set("zeit", "12:34");
        if (StreamOverlay.Flush() < 1) Fail("OBS-Datei nicht geschrieben");
        string zeit = $"{StreamOverlay.Dir}/zeit.txt";
        if (!Godot.FileAccess.FileExists(zeit) || Godot.FileAccess.GetFileAsString(zeit) != "12:34") Fail("OBS-Datei falsch");
        ClipSettings.SetForTest(replay: true, streamer: false);
        Main.Hud.Flash("an 10.0.0.1", 1.0);
        if (!Main.Hud.BannerText.Contains("10.0.0.1")) Fail("ohne Streamer-Modus fehlt die Adresse");
        ClipSettings.PrivateNames.Remove("Testfreundin");
    }

    private static int IndexOf(byte[] b, string fcc)
    {
        var p = System.Text.Encoding.ASCII.GetBytes(fcc);
        for (int i = 0; i + 4 <= b.Length; i++) if (b.AsSpan(i, 4).SequenceEqual(p)) return i;
        return -1;
    }

    private void Finish(string? hard)
    {
        if (hard != null) Fail(hard);
        ReplayRecorder.OutputDirOverride = null;
        if (_error.Length == 0) GD.Print($"REPLAY-TEST OK: {_report}");
        else GD.PrintErr($"REPLAY-TEST FEHLER: {_error}. {_report}");
        Main.GetTree().Quit(_error.Length == 0 ? 0 : 1);
    }
}
