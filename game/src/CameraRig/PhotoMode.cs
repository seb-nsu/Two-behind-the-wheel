using System;
using Godot;
using ZweiAmSteuer.Core.Clips;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.CameraRig;

/// <summary>
/// Fotomodus mit Kamerafahrten (Plan 3.23) für Screenshots und Trailer. <c>P</c> schaltet ihn an und aus. Er hat eine
/// eigene Kamera, das Spiel bleibt stehen („eingefroren“), bis man es mit <c>T</c> weiterlaufen lässt; dann fahren die
/// Spieler mit dem Gamepad weiter, während die Kamera fährt. HUD und Zielmarke sind ausgeblendet.
/// <para>Tasten: Pfeile fliegen, U/O runter/hoch, J/L drehen, I/K neigen, rechte Maustaste ziehen schaut, Mausrad oder
/// +/− zoomt, Umschalt schnell; 1–6 oder V wählt die Kamerafahrt; T Spiel laufen lassen; Z Zeitlupe; F Foto;
/// F1 Tastenhilfe; P oder Esc beendet.</para>
/// <para>Die Tasten liegen bewusst neben WASD, Leertaste, Q, E, H und Tab, damit ein Spieler auf der Tastatur
/// weiterfahren kann, während der Fotomodus läuft.</para>
/// </summary>
public partial class PhotoMode : Node
{
    /// <summary>Zeitlupen-Stufen (Taste Z). Wirkt auf <see cref="Engine.TimeScale"/>, wird beim Verlassen zurückgesetzt.</summary>
    public static readonly float[] SlowSteps = { 1f, 0.5f, 0.25f };
    private const string Folder = "user://bilder";
    private const double HelpSeconds = 5.0;

    private Camera3D _camera = null!;
    private Camera3D? _gameCamera;
    private Node3D? _target;
    private CanvasLayer _overlay = null!;
    private Label _help = null!;
    private Label _status = null!;
    private readonly FreeCamera _free = new();
    private double _helpTime;
    private int _slow;
    private bool _dragging;
    private Vector2 _mouseTurn;
    private float _moveTime;

    /// <summary>Fotomodus an.</summary>
    public bool Active { get; private set; }

    /// <summary>Das Spiel läuft weiter (sonst steht die Simulation).</summary>
    public bool Live { get; private set; }

    public CameraMove Move { get; private set; } = CameraMove.Free;

    /// <summary>Zeitlupen-Faktor (1 = normal).</summary>
    public float Slow => SlowSteps[_slow];

    /// <summary>Kamera des Fotomodus (für Tests).</summary>
    public Camera3D Camera => _camera;

    /// <summary>Letztes gespeichertes Foto (<c>user://</c>-Pfad) oder null.</summary>
    public string? LastPhoto { get; private set; }

    /// <summary>Meldet An/Aus, damit <c>Main</c> HUD und Zielmarke umschaltet.</summary>
    public event Action<bool>? Toggled;

    private string _note = "";
    private double _noteTime;

    /// <summary>Kurze Meldung oben im Fotomodus (Foto gespeichert usw.); das HUD des Spiels ist ja aus.</summary>
    private void Note(string text)
    {
        _note = text;
        _noteTime = 4.0;
        _helpTime = Math.Max(_helpTime, 0.01);
    }

    /// <summary>Letzte Meldung (für Tests).</summary>
    public string LastNote => _note;

    public override void _Ready()
    {
        _camera = new Camera3D { Name = "FotoKamera", Current = false, Fov = 45f };
        AddChild(_camera);
        _overlay = new CanvasLayer { Name = "FotoHilfe", Layer = 20, Visible = false };
        AddChild(_overlay);
        _status = MakeLabel(new Vector2(8, 6), 13);
        _help = MakeLabel(new Vector2(8, 380), 11);
        _overlay.AddChild(_status);
        _overlay.AddChild(_help);
    }

    private static Label MakeLabel(Vector2 pos, int size)
    {
        var l = new Label { Position = pos, Size = new Vector2(944, 150), AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = Control.MouseFilterEnum.Ignore };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", new Color(1f, 0.98f, 0.94f));
        l.AddThemeColorOverride("font_outline_color", new Color(0.1f, 0.08f, 0.14f));
        l.AddThemeConstantOverride("outline_size", 4);
        return l;
    }

    /// <summary>Fotomodus starten: Kamera übernimmt den Blick der Spielkamera, das Spiel steht.</summary>
    public void Enter(Camera3D gameCamera, Node3D target)
    {
        if (Active) return;
        _gameCamera = gameCamera;
        _target = target;
        var t = gameCamera.GlobalTransform;
        var fwd = -t.Basis.Z;
        _free.LookFrom(new System.Numerics.Vector3(t.Origin.X, t.Origin.Y, t.Origin.Z), new System.Numerics.Vector3(fwd.X, fwd.Y, fwd.Z), gameCamera.Fov);
        Move = CameraMove.Free;
        _moveTime = 0f;
        Live = false;
        _slow = 0;
        Active = true;
        _camera.Current = true;
        _overlay.Visible = true;
        _helpTime = HelpSeconds;
        Apply(0f);
        Toggled?.Invoke(true);
    }

    /// <summary>Fotomodus beenden: Spielkamera, normale Zeit.</summary>
    public void Exit()
    {
        if (!Active) return;
        Active = false;
        Live = false;
        _slow = 0;
        Engine.TimeScale = 1.0;
        _camera.Current = false;
        if (_gameCamera != null && IsInstanceValid(_gameCamera)) _gameCamera.Current = true;
        _overlay.Visible = false;
        _dragging = false;
        Toggled?.Invoke(false);
    }

    public override void _ExitTree()
    {
        if (Active) Engine.TimeScale = 1.0;
    }

    /// <summary>Kamerafahrt wählen; die Zeit der Fahrt beginnt neu.</summary>
    public void SetMove(CameraMove move)
    {
        if (move == CameraMove.Free && Move != CameraMove.Free)
        {
            // Frei weiter von dort, wo die Fahrt gerade ist.
            var t = _camera.GlobalTransform;
            var fwd = -t.Basis.Z;
            _free.LookFrom(new System.Numerics.Vector3(t.Origin.X, t.Origin.Y, t.Origin.Z), new System.Numerics.Vector3(fwd.X, fwd.Y, fwd.Z), _camera.Fov);
        }
        Move = move;
        _moveTime = 0f;
        Apply(0f);
    }

    public void ToggleLive() => Live = !Live;

    public void CycleSlow()
    {
        _slow = (_slow + 1) % SlowSteps.Length;
        Engine.TimeScale = SlowSteps[_slow];
    }

    /// <summary>Freie Kamera einen Schritt bewegen (Tasten oder Test).</summary>
    public void FlyFree(System.Numerics.Vector2 move, float lift, System.Numerics.Vector2 turn, bool fast, float dt)
    {
        _free.Step(move, lift, turn, fast, dt);
        if (Move == CameraMove.Free) Apply(0f);
    }

    public override void _Process(double delta)
    {
        // Eingefroren: Die Replay-Taste nimmt kein Standbild auf (wie im Menü).
        bool hold = Active && !Live;
        if (hold != IsInGroup(Clips.ReplayRecorder.HoldGroup))
        {
            if (hold) AddToGroup(Clips.ReplayRecorder.HoldGroup);
            else RemoveFromGroup(Clips.ReplayRecorder.HoldGroup);
        }
        if (!Active) return;
        // Echtzeit für Kamera und Hilfe: Zeitlupe bremst das Spiel, nicht die Kamerasteuerung.
        float real = (float)(delta / Math.Max(Engine.TimeScale, 0.01));
        if (Move == CameraMove.Free)
        {
            var move = new System.Numerics.Vector2(Axis(Key.Right, Key.Left), Axis(Key.Up, Key.Down));
            float lift = Axis(Key.O, Key.U);
            var turn = new System.Numerics.Vector2(Axis(Key.L, Key.J), Axis(Key.I, Key.K)) + new System.Numerics.Vector2(_mouseTurn.X, _mouseTurn.Y);
            _mouseTurn = Vector2.Zero;
            bool fast = Input.IsPhysicalKeyPressed(Key.Shift);
            if (move != System.Numerics.Vector2.Zero || lift != 0f || turn != System.Numerics.Vector2.Zero) _free.Step(move, lift, turn, fast, real);
        }
        Apply(real);
        if (_helpTime > 0) _helpTime -= real;
        if (_noteTime > 0) _noteTime -= real;
        _help.Visible = _helpTime > 0;
        _status.Visible = _helpTime > 0 || _noteTime > 0;
        if (_status.Visible) RefreshTexts();
    }

    private static float Axis(Key plus, Key minus) =>
        (Input.IsPhysicalKeyPressed(plus) ? 1f : 0f) - (Input.IsPhysicalKeyPressed(minus) ? 1f : 0f);

    private void Apply(float dt)
    {
        if (Move == CameraMove.Free)
        {
            var p = _free.Position;
            _camera.GlobalPosition = new Vector3(p.X, p.Y, p.Z);
            _camera.Rotation = new Vector3(_free.Pitch, _free.Yaw, 0f);
            _camera.Fov = _free.Fov;
            return;
        }
        if (_target == null || !IsInstanceValid(_target)) return;
        _moveTime += dt;
        var pos = _target.GlobalPosition;
        var fwd = -_target.GlobalTransform.Basis.Z;
        var pose = CameraMoves.Evaluate(Move, _moveTime, new System.Numerics.Vector3(pos.X, 0f, pos.Z), new System.Numerics.Vector2(fwd.X, fwd.Z));
        var at = new Vector3(pose.Position.X, pose.Position.Y, pose.Position.Z);
        var look = new Vector3(pose.LookAt.X, pose.LookAt.Y, pose.LookAt.Z);
        // Von oben: „oben“ im Bild ist -Z, sonst ist LookAt mit Vector3.Up unbestimmt.
        var up = Move == CameraMove.TopDown ? Vector3.Forward : Vector3.Up;
        _camera.LookAtFromPosition(at, look, up);
        _camera.Fov = pose.Fov;
    }

    private void RefreshTexts()
    {
        _status.Text = Loc.F("PHOTO_STATUS", Loc.T("PHOTO_MOVE_" + Move.ToString().ToUpperInvariant()),
            Loc.T(Live ? "PHOTO_LIVE" : "PHOTO_FROZEN"), (int)Math.Round(Slow * 100f))
            + (_noteTime > 0 ? "\n" + _note : "");
        _help.Text = Loc.T("PHOTO_HELP");
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (!Active) return;
        bool handled = true;
        switch (e)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp, Pressed: true }:
                Zoom(-3f);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelDown, Pressed: true }:
                Zoom(3f);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Right } rmb:
                _dragging = rmb.Pressed;
                handled = false; // rechte Maustaste bleibt für einen Spieler auf Maus und Tastatur nutzbar
                break;
            case InputEventMouseMotion motion when _dragging && Move == CameraMove.Free:
                _mouseTurn += new Vector2(motion.Relative.X, -motion.Relative.Y) * 0.15f;
                handled = false;
                break;
            case InputEventKey { Pressed: true, Echo: false } key:
                handled = OnKey(key.PhysicalKeycode);
                break;
            default:
                handled = false;
                break;
        }
        if (handled) GetViewport().SetInputAsHandled();
    }

    private void Zoom(float deg)
    {
        if (Move != CameraMove.Free) return;
        _free.Zoom(deg);
        Apply(0f);
    }

    private bool OnKey(Key k)
    {
        switch (k)
        {
            case Key.P:
            case Key.Escape:
                Exit();
                return true;
            case >= Key.Key1 and <= Key.Key6:
                SetMove(CameraMoves.All[Math.Min(k - Key.Key1, CameraMoves.All.Length - 1)]);
                _helpTime = Math.Max(_helpTime, 1.5);
                return true;
            case Key.V:
                SetMove(CameraMoves.Next(Move));
                _helpTime = Math.Max(_helpTime, 1.5);
                return true;
            case Key.T:
                ToggleLive();
                _helpTime = Math.Max(_helpTime, 1.5);
                return true;
            case Key.Z:
                CycleSlow();
                _helpTime = Math.Max(_helpTime, 1.5);
                return true;
            case Key.F:
                TakePhoto();
                return true;
            case Key.F1:
                _helpTime = _helpTime > 0 ? 0 : 30;
                return true;
            case Key.Plus or Key.KpAdd or Key.Equal:
                Zoom(-3f);
                return true;
            case Key.Minus or Key.KpSubtract:
                Zoom(3f);
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// Foto speichern: Hilfe aus, ein Bild abwarten, dann das Bild der Ansicht. Das Spiel rendert in 960 × 540 (PS1-Look);
    /// das Foto wird pixelgenau auf mindestens 1920 × 1080 vergrößert, wie Steam es für Screenshots verlangt.
    /// Ohne Fenster (headless) entsteht kein Bild.
    /// </summary>
    public async void TakePhoto(string? folder = null, string? name = null)
    {
        if (DisplayServer.GetName() == "headless")
        {
            Note(Loc.T("PHOTO_FAILED"));
            return;
        }
        bool overlay = _overlay.Visible;
        _overlay.Visible = false;
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var image = GetViewport().GetTexture()?.GetImage();
        _overlay.Visible = overlay && Active;
        if (image == null || image.IsEmpty())
        {
            Note(Loc.T("PHOTO_FAILED"));
            return;
        }
        int factor = UpscaleFactor(image.GetWidth(), image.GetHeight());
        if (factor > 1) image.Resize(image.GetWidth() * factor, image.GetHeight() * factor, Image.Interpolation.Nearest);
        folder ??= Folder;
        DirAccess.MakeDirRecursiveAbsolute(folder);
        string path = $"{folder}/{name ?? $"foto-{DateTime.Now:yyyyMMdd-HHmmss-fff}"}.png";
        if (image.SavePng(path) != Error.Ok)
        {
            Note(Loc.T("PHOTO_FAILED"));
            return;
        }
        LastPhoto = path;
        Note(Loc.F("PHOTO_SAVED", ProjectSettings.GlobalizePath(path)));
    }

    /// <summary>Ganzzahliger Faktor, mit dem ein Bild mindestens 1920 × 1080 groß wird.</summary>
    public static int UpscaleFactor(int width, int height)
    {
        if (width <= 0 || height <= 0) return 1;
        int fx = (1920 + width - 1) / width, fy = (1080 + height - 1) / height;
        return Math.Max(1, Math.Max(fx, fy));
    }
}
