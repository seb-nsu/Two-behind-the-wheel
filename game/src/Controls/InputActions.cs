using Godot;

namespace ZweiAmSteuer.Controls;

/// <summary>
/// Benannte Aktionen für System- und Testtasten (Review-Paket C-10). Werden beim Start in Godots InputMap
/// eingetragen, damit eine spätere Tastenbelegung im Menü sie umbelegen kann, ohne Code zu ändern.
/// Das Fahren und Zielen liest <see cref="LocalInputReader"/> weiter direkt je Gerät, weil die InputMap zwei
/// Gamepads nicht sauber trennt.
/// <para>Testtasten (F3 Fahrwerte, F4 Geräte, F6 Stresstest, F7 Minute überspringen) gibt es nur im Debug-Build
/// oder mit <c>--testtasten</c>, damit sie in einer Demo nicht als Schummeltasten auftauchen.</para>
/// </summary>
public static class InputActions
{
    public const string Pause = "zas_pause";
    public const string Restart = "zas_restart";
    public const string ToMenu = "zas_to_menu";
    public const string SkipHof = "zas_skip_hof";
    public const string CameraAngle = "zas_camera_angle";
    /// <summary>Hilfe: Pause mit der Steuerungs-Seite (Testrunde 07.12.2026). Die Kamera liegt seitdem auf C.</summary>
    public const string Help = "zas_help";
    public const string ToggleSolo = "zas_toggle_solo";
    public const string TogglePs1 = "zas_toggle_ps1";
    public const string ToggleLanguage = "zas_toggle_language";
    public const string HostSteam = "zas_host_steam";
    public const string HostLan = "zas_host_lan";
    public const string JoinLan = "zas_join_lan";
    public const string LeaveSession = "zas_leave_session";
    public const string NetDetails = "zas_net_details";
    public const string DebugTuning = "zas_debug_tuning";
    public const string DebugDevices = "zas_debug_devices";
    public const string DebugStress = "zas_debug_stress";
    public const string DebugSkipMinute = "zas_debug_skip_minute";
    /// <summary>Replay-Taste (Plan 5.8): letzte 15 Sekunden als Clip speichern. Am Pad die Teilen-/Aufnahme-Taste.</summary>
    public const string Replay = "zas_replay";
    /// <summary>Fotomodus mit Kamerafahrten (Plan 3.23). Die Tasten im Fotomodus liest <c>PhotoMode</c> selbst.</summary>
    public const string PhotoMode = "zas_photo_mode";
    /// <summary>Endbildschirm von Demo und Friend's Pass (Plan 4.10): Vollversion auf die Wunschliste.</summary>
    public const string Wishlist = "zas_wishlist";
    /// <summary>Endbildschirm von Demo und Friend's Pass (Plan 4.10): Duo-Karte als Bild speichern.</summary>
    public const string ShareCard = "zas_share_card";

    /// <summary>Testtasten erlaubt (Debug-Build oder <c>--testtasten</c>).</summary>
    public static bool TestKeys { get; private set; }

    public static void Register(bool testKeysArg)
    {
        TestKeys = OS.IsDebugBuild() || testKeysArg;
        Add(Pause, Key.Escape, JoyButton.Start);
        Add(Restart, Key.Backspace, JoyButton.Back);
        Add(ToMenu, Key.M, JoyButton.Y); // nur in der Pause, sonst ist Y der Mörser
        Add(SkipHof, Key.Enter);
        Add(CameraAngle, Key.C);
        Add(Help, Key.F1);
        Add(ToggleSolo, Key.F2);
        Add(TogglePs1, Key.F5);
        Add(ToggleLanguage, Key.F8);
        Add(HostSteam, Key.F9);
        Add(HostLan, Key.F10);
        Add(JoinLan, Key.F11);
        Add(LeaveSession, Key.F12);
        Add(NetDetails, Key.N);
        Add(DebugTuning, Key.F3);
        Add(DebugDevices, Key.F4);
        Add(DebugStress, Key.F6);
        Add(DebugSkipMinute, Key.F7);
        Add(Replay, Key.R, JoyButton.Misc1);
        Add(PhotoMode, Key.P);
        // Nur auf dem Endbildschirm ausgewertet; Enter überspringt sonst den Hof, X und LB sind im Spiel Waffen.
        Add(Wishlist, Key.Enter, JoyButton.X);
        Add(ShareCard, Key.B, JoyButton.LeftShoulder);
    }

    private static void Add(string action, Key key, JoyButton? pad = null)
    {
        if (InputMap.HasAction(action)) return;
        InputMap.AddAction(action);
        InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = key });
        if (pad is { } b) InputMap.ActionAddEvent(action, new InputEventJoypadButton { ButtonIndex = b, Device = -1 });
    }

    /// <summary>Einmaliger Druck (kein Wiederholen), für <c>_UnhandledInput</c>.</summary>
    public static bool Pressed(InputEvent e, string action) => e.IsActionPressed(action, allowEcho: false, exactMatch: true);
}
