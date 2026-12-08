using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using ZweiAmSteuer.Controls;
using ZweiAmSteuer.Core.Clips;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Clips;

/// <summary>Ergebnis eines Clip-Exports: gespeicherte Dateien, ob es MP4 wurde, und ein Fehler, falls einer auftrat.</summary>
public sealed record ClipResult(IReadOnlyList<string> Files, bool Mp4, string? Error);

/// <summary>
/// Replay-Taste (GDD 13, Plan 5.8): nimmt laufend die letzten 15 Sekunden auf und speichert sie auf Knopfdruck (R oder
/// die Teilen-/Aufnahme-Taste am Gamepad) als zwei Clips: quer wie im Spiel und hoch (9:16) mit einem Ausschnitt, der dem
/// Wagen folgt. Mit FFmpeg werden es MP4-Dateien in 1920 × 1080 und 1080 × 1920, sonst AVI-Dateien (Motion-JPEG).
/// <para>Aufnahme: 30-mal je Sekunde das Bild des Fensters (intern 960 × 540, mit HUD), komprimiert auf einem eigenen
/// Thread zu JPEG; der Ton kommt über einen Abgriff am Master-Bus. Solange ein Menü offen ist (Gruppe
/// <see cref="HoldGroup"/>), steht die Aufnahme-Uhr, damit kein Pausenbild im Clip landet. Headless nimmt nichts auf; die
/// Tests schieben Bilder über <see cref="PushFrame"/> hinein.</para>
/// <para>Lebt in <c>Game</c> und überdauert damit Neustarts, Rennen und Duelle.</para>
/// </summary>
public partial class ReplayRecorder : Node
{
    /// <summary>Knoten in dieser Gruppe halten die Aufnahme an (Hauptmenü, Pause).</summary>
    public const string HoldGroup = "replay_hold";
    private const float JpegQuality = 0.85f;
    private const string CaptureEffectName = "ReplayAbgriff";

    public static ReplayRecorder? Current { get; private set; }

    /// <summary>Was der Hochformat-Ausschnitt verfolgt (der Wagen im Kampagnen-Run). Ohne Ziel: Bildmitte.</summary>
    public static Node3D? FocusTarget { get; set; }

    /// <summary>Zielordner statt „Videos/Zwei am Steuer“ (Tests).</summary>
    public static string? OutputDirOverride { get; set; }

    private readonly ClipBuffer _buffer = new(ClipExport.Seconds);
    private readonly object _lock = new();
    private readonly BlockingCollection<(double Time, Image Image, float Focus)> _queue = new(boundedCapacity: 8);
    private Thread? _encoder;
    private AudioEffectCapture? _capture;
    private double _clock;
    private double _nextCapture;
    private ulong _lastTicks;
    private double _overlayTimer;
    private CanvasLayer _toastLayer = null!;
    private Label _toast = null!;
    private double _toastTime;
    private volatile bool _exporting;

    /// <summary>Echte Bildaufnahme aktiv (nicht headless).</summary>
    public bool Capturing { get; private set; }

    /// <summary>Bilder, die verworfen wurden, weil der JPEG-Thread nicht nachkam.</summary>
    public int DroppedFrames { get; private set; }

    /// <summary>Ein Export läuft gerade.</summary>
    public bool Exporting => _exporting;

    /// <summary>Ergebnis des letzten Exports (für Tests und den Hinweis).</summary>
    public ClipResult? LastResult { get; private set; }

    public string ToastText => _toastTime > 0 ? _toast.Text : "";

    public int BufferedFrames { get { lock (_lock) return _buffer.FrameCount; } }

    public long BufferedBytes { get { lock (_lock) return _buffer.FrameBytes; } }

    public override void _EnterTree() => Current = this;

    public override void _ExitTree()
    {
        if (Current == this) Current = null;
        _queue.CompleteAdding();
        _encoder?.Join(500);
        RemoveCapture();
    }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        ClipSettings.Load();
        Capturing = DisplayServer.GetName() != "headless";
        _lastTicks = Time.GetTicksUsec();

        _toastLayer = new CanvasLayer { Name = "ClipHinweis", Layer = 60 };
        AddChild(_toastLayer);
        _toast = new Label
        {
            Position = new Vector2(480, 6), Size = new Vector2(472, 40),
            HorizontalAlignment = HorizontalAlignment.Right, AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _toast.AddThemeFontSizeOverride("font_size", 11);
        _toast.AddThemeColorOverride("font_color", new Color(1f, 0.95f, 0.7f));
        _toast.AddThemeColorOverride("font_outline_color", Colors.Black);
        _toast.AddThemeConstantOverride("outline_size", 4);
        _toastLayer.AddChild(_toast);

        if (Capturing) AddCapture();
        _encoder = new Thread(EncodeLoop) { IsBackground = true, Name = "Replay-JPEG" };
        _encoder.Start();
    }

    public override void _Input(InputEvent e)
    {
        if (!InputMap.HasAction(InputActions.Replay) || !InputActions.Pressed(e, InputActions.Replay)) return;
        RequestSave();
    }

    public override void _Process(double delta)
    {
        if (_toastTime > 0) { _toastTime -= delta; if (_toastTime <= 0) _toast.Text = ""; }
        _overlayTimer += delta;
        if (_overlayTimer >= 1.0) { _overlayTimer = 0; StreamOverlay.Flush(); }

        // Echte Zeit statt delta: Trefferstopp und Kartenwahl verlangsamen das Spiel, der Clip soll das zeigen, wie es war.
        ulong now = Time.GetTicksUsec();
        double dt = Math.Min(0.25, (now - _lastTicks) / 1_000_000.0);
        _lastTicks = now;
        bool hold = GetTree().GetNodeCountInGroup(HoldGroup) > 0;
        if (!ClipSettings.ReplayEnabled || !Capturing || hold)
        {
            _capture?.ClearBuffer();
            return;
        }
        _clock += dt;
        DrainAudio();
        if (_clock < _nextCapture) return;
        _nextCapture = Math.Max(_nextCapture + 1.0 / ClipExport.Fps, _clock - 0.5 / ClipExport.Fps);
        var img = GetViewport().GetTexture().GetImage();
        if (img == null || img.IsEmpty()) return;
        if (!_queue.TryAdd((_clock, img, FocusX())))
        {
            img.Dispose();
            DroppedFrames++;
        }
    }

    /// <summary>Bild von außen einspeisen (Tests, headless). Zeit in Sekunden der Aufnahme-Uhr.</summary>
    public void PushFrame(Image image, double time, float focusX)
    {
        var jpg = image.SaveJpgToBuffer(JpegQuality);
        lock (_lock) _buffer.Add(new ClipFrame(time, jpg, focusX));
    }

    /// <summary>Ton von außen einspeisen (Tests): verschränktes Stereo, 16 Bit.</summary>
    public void PushAudio(short[] interleaved, int sampleRate)
    {
        lock (_lock) _buffer.AddAudio(interleaved, sampleRate);
    }

    /// <summary>Kopie des Puffers (Tests).</summary>
    public ClipSnapshot Snapshot()
    {
        lock (_lock) return _buffer.Snapshot(ClipExport.Fps);
    }

    public void ClearBuffer()
    {
        lock (_lock) _buffer.Clear();
    }

    /// <summary>
    /// Clip speichern (Taste). Der Export läuft im Hintergrund; der Hinweis oben rechts sagt, wann er fertig ist.
    /// False, wenn nichts gespeichert wird (aus, leer, schon beim Speichern).
    /// </summary>
    public bool RequestSave()
    {
        if (_exporting) { Toast(Loc.T("CLIP_BUSY"), 2.0); return false; }
        if (!ClipSettings.ReplayEnabled) { Toast(Loc.T("CLIP_OFF"), 3.0); return false; }
        ClipSnapshot snap;
        lock (_lock) snap = _buffer.Snapshot(ClipExport.Fps);
        if (snap.Frames.Length < 2) { Toast(Loc.T("CLIP_EMPTY"), 2.5); return false; }
        _exporting = true;
        Toast(Loc.F("CLIP_SAVING", (int)Math.Round(snap.Duration)), 60.0);
        string dir = OutputDir();
        var time = DateTime.Now;
        string? ffmpeg = FindFfmpeg();
        Task.Run(() =>
        {
            ClipResult r;
            try { r = Export(snap, dir, time, ffmpeg); }
            catch (Exception e) { r = new ClipResult(Array.Empty<string>(), false, e.Message); }
            Callable.From(() => Done(r)).CallDeferred();
        });
        return true;
    }

    private void Done(ClipResult r)
    {
        _exporting = false;
        LastResult = r;
        if (!IsInstanceValid(this) || !IsInsideTree()) return;
        if (r.Files.Count == 0) { Toast(Loc.F("CLIP_FAILED", r.Error ?? "?"), 5.0); GD.PushWarning($"Clip: {r.Error}"); return; }
        string where = ClipSettings.Clean(Path.GetDirectoryName(r.Files[0]) ?? "");
        Toast(Loc.F(r.Mp4 ? "CLIP_SAVED" : "CLIP_SAVED_AVI", where), 5.0);
        GD.Print($"Clip gespeichert: {string.Join(", ", r.Files)}" + (r.Error != null ? $" ({r.Error})" : ""));
    }

    private void Toast(string text, double seconds)
    {
        _toast.Text = text;
        _toastTime = seconds;
    }

    private float FocusX()
    {
        var cam = GetViewport().GetCamera3D();
        var target = FocusTarget;
        if (cam == null || target == null || !IsInstanceValid(target) || !target.IsInsideTree()) return 0.5f;
        var pos = target.GlobalPosition;
        if (cam.IsPositionBehind(pos)) return 0.5f;
        float width = GetViewport().GetVisibleRect().Size.X;
        return width > 0 ? cam.UnprojectPosition(pos).X / width : 0.5f;
    }

    private void EncodeLoop()
    {
        try
        {
            foreach (var (time, image, focus) in _queue.GetConsumingEnumerable())
            {
                byte[] jpg;
                try { jpg = image.SaveJpgToBuffer(JpegQuality); }
                finally { image.Dispose(); }
                lock (_lock) _buffer.Add(new ClipFrame(time, jpg, focus));
            }
        }
        catch (ObjectDisposedException) { }
        catch (InvalidOperationException) { }
    }

    private void AddCapture()
    {
        int bus = AudioServer.GetBusIndex("Master");
        if (bus < 0) return;
        _capture = new AudioEffectCapture { ResourceName = CaptureEffectName, BufferLength = 0.5f };
        AudioServer.AddBusEffect(bus, _capture);
    }

    private void RemoveCapture()
    {
        if (_capture == null) return;
        int bus = AudioServer.GetBusIndex("Master");
        for (int i = AudioServer.GetBusEffectCount(bus) - 1; i >= 0; i--)
            if (AudioServer.GetBusEffect(bus, i) == _capture) AudioServer.RemoveBusEffect(bus, i);
        _capture = null;
    }

    private void DrainAudio()
    {
        if (_capture == null) return;
        int n = _capture.GetFramesAvailable();
        if (n <= 0) return;
        var frames = _capture.GetBuffer(n);
        var pcm = new short[frames.Length * 2];
        for (int i = 0; i < frames.Length; i++)
        {
            pcm[2 * i] = ToPcm(frames[i].X);
            pcm[2 * i + 1] = ToPcm(frames[i].Y);
        }
        lock (_lock) _buffer.AddAudio(pcm, (int)AudioServer.GetMixRate());
    }

    private static short ToPcm(float v) => (short)Math.Round(Math.Clamp(v, -1f, 1f) * 32767f);

    /// <summary>Zielordner: „Videos/Zwei am Steuer“, sonst <c>user://clips</c>.</summary>
    public static string OutputDir()
    {
        if (OutputDirOverride != null) return ProjectSettings.GlobalizePath(OutputDirOverride);
        string movies = OS.GetSystemDir(OS.SystemDir.Movies);
        if (!string.IsNullOrEmpty(movies) && Directory.Exists(movies)) return Path.Combine(movies, "Zwei am Steuer");
        return ProjectSettings.GlobalizePath("user://clips");
    }

    /// <summary>
    /// FFmpeg suchen: Umgebungsvariable <c>ZAS_FFMPEG</c>, neben der EXE (auch in <c>ffmpeg/</c>), dann im PATH.
    /// Null, wenn keins da ist; dann bleibt es bei AVI.
    /// </summary>
    public static string? FindFfmpeg()
    {
        string exe = OperatingSystem.IsWindows() ? "ffmpeg.exe" : "ffmpeg";
        var candidates = new List<string>();
        if (System.Environment.GetEnvironmentVariable("ZAS_FFMPEG") is { Length: > 0 } env) candidates.Add(env);
        string? exeDir = Path.GetDirectoryName(OS.GetExecutablePath());
        if (!string.IsNullOrEmpty(exeDir))
        {
            candidates.Add(Path.Combine(exeDir, exe));
            candidates.Add(Path.Combine(exeDir, "ffmpeg", exe));
        }
        foreach (var p in (System.Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            candidates.Add(Path.Combine(p.Trim('"'), exe));
        return candidates.FirstOrDefault(File.Exists);
    }

    /// <summary>
    /// Beide Clips aus dem Puffer schreiben (läuft im Hintergrund, auch direkt aus Tests). Erst AVI, mit FFmpeg dann MP4;
    /// klappt die Umwandlung nicht, bleibt die AVI-Datei und <see cref="ClipResult.Error"/> sagt warum.
    /// </summary>
    public static ClipResult Export(ClipSnapshot snap, string dir, DateTime time, string? ffmpeg)
    {
        if (snap.Frames.Length == 0) return new ClipResult(Array.Empty<string>(), false, "leer");
        Directory.CreateDirectory(dir);
        var idx = ClipTimeline.Resample(snap.Frames.Select(f => f.Time).ToArray(), ClipExport.Fps);
        using var first = new Image();
        if (first.LoadJpgFromBuffer(snap.Frames[0].Jpeg) != Error.Ok) return new ClipResult(Array.Empty<string>(), false, "JPEG unlesbar");
        int w = first.GetWidth(), h = first.GetHeight();
        bool hasAudio = snap.Audio.Length >= 2;

        // Quer: die JPEG-Bilder unverändert, nur auf die feste Bildrate verteilt.
        var landscape = idx.Select(i => snap.Frames[i].Jpeg).ToList();
        // Hoch: 9:16-Ausschnitt um den Wagen. Ohne FFmpeg gleich doppelt so groß, damit die AVI nicht winzig ist.
        int scale = ffmpeg == null ? 2 : 1;
        int cw = ClipTimeline.PortraitWidth(w, h);
        var focus = ClipTimeline.SmoothFocus(idx.Select(i => snap.Frames[i].FocusX).ToArray(), 0.9f);
        var portrait = new List<byte[]>(idx.Length);
        Image? src = null;
        int srcIndex = -1;
        try
        {
            for (int k = 0; k < idx.Length; k++)
            {
                if (idx[k] != srcIndex)
                {
                    src?.Dispose();
                    src = new Image();
                    if (src.LoadJpgFromBuffer(snap.Frames[idx[k]].Jpeg) != Error.Ok) continue;
                    srcIndex = idx[k];
                }
                if (src == null || src.IsEmpty()) continue;
                int sw = src.GetWidth(), sh = src.GetHeight();
                int cropW = Math.Min(cw, sw), cropH = Math.Min(h, sh);
                using var region = src.GetRegion(new Rect2I(ClipTimeline.CropLeft(sw, cropW, focus[k]), 0, cropW, cropH));
                if (cropW != cw || cropH != h) region.Resize(cw, h, Image.Interpolation.Nearest);
                if (scale > 1) region.Resize(cw * scale, h * scale, Image.Interpolation.Nearest);
                portrait.Add(region.SaveJpgToBuffer(0.9f));
            }
        }
        finally { src?.Dispose(); }

        var files = new List<string>();
        var errors = new List<string>();
        bool allMp4 = ffmpeg != null;
        foreach (var (shape, frames, fw, fh) in new[]
                 {
                     (ClipShape.Portrait, portrait, cw * scale, h * scale),
                     (ClipShape.Landscape, landscape, w, h),
                 })
        {
            if (frames.Count == 0) { errors.Add($"{shape}: keine Bilder"); allMp4 = false; continue; }
            string baseName = ClipExport.BaseName(time, shape);
            string avi = Path.Combine(dir, baseName + ".avi");
            using (var fs = File.Create(avi))
                MjpegAvi.Write(fs, fw, fh, ClipExport.Fps, frames, hasAudio ? snap.Audio : null, snap.SampleRate);
            if (ffmpeg == null) { files.Add(avi); continue; }
            string mp4 = Path.Combine(dir, baseName + ".mp4");
            string? err = RunFfmpeg(ffmpeg, ClipExport.FfmpegArgs(avi, mp4, shape, hasAudio));
            if (err == null && File.Exists(mp4) && new FileInfo(mp4).Length > 0)
            {
                File.Delete(avi);
                files.Add(mp4);
            }
            else
            {
                errors.Add($"FFmpeg: {err ?? "keine Ausgabe"}");
                files.Add(avi);
                allMp4 = false;
            }
        }
        return new ClipResult(files, allMp4 && files.Count > 0, errors.Count > 0 ? string.Join("; ", errors) : null);
    }

    /// <summary>FFmpeg ausführen, null bei Erfolg, sonst die Fehlermeldung.</summary>
    private static string? RunFfmpeg(string ffmpeg, IReadOnlyList<string> args)
    {
        try
        {
            var psi = new ProcessStartInfo(ffmpeg)
            {
                UseShellExecute = false, RedirectStandardError = true, RedirectStandardOutput = true, CreateNoWindow = true,
            };
            foreach (var a in args) psi.ArgumentList.Add(a);
            using var p = Process.Start(psi);
            if (p == null) return "nicht gestartet";
            var stderr = p.StandardError.ReadToEndAsync();
            p.StandardOutput.ReadToEnd();
            if (!p.WaitForExit(120_000)) { try { p.Kill(); } catch (InvalidOperationException) { } return "Zeitüberschreitung"; }
            return p.ExitCode == 0 ? null : $"Exit {p.ExitCode}: {stderr.Result.Trim()}";
        }
        catch (Exception e) { return e.Message; }
    }
}
