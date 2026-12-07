using Godot;
using ZweiAmSteuer.Controls;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Run;
using ZweiAmSteuer.UI;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Zombiemeister (GDD 12.1, 07.12.2026): Spieler am ersten Gerät fährt mit der Solo-Doppelsteuerung, der am zweiten
/// Gerät ist der Meister und schickt Trupps, Fallen und Bosse (<see cref="ZombieMaster"/>). Hat der Rechner nur ein Gerät,
/// übernimmt ein Computer-Meister. Nach der Runde tauschen die Seiten (Start), nach der zweiten steht der Sieger fest:
/// wer als Fahrer länger durchhielt. Nur lokal; online folgt, wenn der Meister im Snapshot steht.
/// </summary>
public partial class Main
{
    // Statisch wie Solo: Modus, Runde und Ergebnis der ersten Runde überstehen den Neustart (Seitentausch).
    private static bool s_zombieMaster;
    private static int s_zmRound = 1;
    private static MasterRound s_zmFirst;

    private ZombieMaster? _zm;
    private MasterBot? _zmBot;
    private PlayerInputPacket _masterPacket;
    private MeshInstance3D? _zmCursor;
    private Label3D? _zmCursorLabel;
    private Label? _zmPanel;
    private string _zmMessage = "";
    private double _zmMessageTime;

    /// <summary>Zombiemeister läuft in diesem Run.</summary>
    internal bool ZombieMasterActive => _zm != null;
    internal ZombieMaster? Master => _zm;
    internal static int ZombieMasterRound => s_zmRound;

    /// <summary>Menü: Zombiemeister wählen (Runde 1, Seiten wie die Geräte).</summary>
    private void StartZombieMaster()
    {
        s_zombieMaster = true;
        s_zmRound = 1;
        s_zmFirst = default;
        s_menuDone = true;
        ReloadRun();
    }

    private void InitZombieMaster(bool forced)
    {
        if (forced) s_zombieMaster = true;
        if (!s_zombieMaster || _mode != SessionMode.Local) return;
        _zm = new ZombieMaster();
        _combat.AmbientSpawnFactor = ZombieMaster.AmbientSpawnFactor;

        _zmCursor = new MeshInstance3D
        {
            Name = "MeisterZeiger",
            Mesh = new TorusMesh { InnerRadius = 1.6f, OuterRadius = 2.1f, Material = Greybox.Mat(new Color(0.65f, 0.2f, 0.95f), unshaded: true) },
        };
        AddChild(_zmCursor);
        _zmCursorLabel = new Label3D
        {
            FontSize = 40, PixelSize = 0.012f, OutlineSize = 10, Modulate = new Color(0.9f, 0.75f, 1f),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Position = new Vector3(0, 2.2f, 0), NoDepthTest = true,
        };
        _zmCursor.AddChild(_zmCursorLabel);
        _zmPanel = new Label { Name = "Meister", Position = new Vector2(14, 150), Size = new Vector2(440, 80), HorizontalAlignment = HorizontalAlignment.Left };
        _zmPanel.AddThemeFontSizeOverride("font_size", 13);
        _zmPanel.AddThemeColorOverride("font_color", new Color(0.88f, 0.72f, 1f));
        _zmPanel.AddThemeColorOverride("font_outline_color", new Color(0.1f, 0.05f, 0.15f));
        _zmPanel.AddThemeConstantOverride("outline_size", 5);
        _hud.AddChild(_zmPanel);
        UpdateZombieMasterSeats();
    }

    /// <summary>Fahrer ist immer solo; ohne zweites Gerät (oder im Test) übernimmt der Computer-Meister.</summary>
    private void UpdateZombieMasterSeats()
    {
        if (_zm == null) return;
        _solo = true;
        _combat.AutoFlavor = true;
        _seats.Set(PeerOne, PeerOne);
        bool oneDevice = _devices[0] == _devices[1];
        _zmBot = oneDevice && _script == null ? _zmBot ?? new MasterBot(NetSession.Seed ^ 0x2EEu) : null;
    }

    /// <summary>Runde 2: Geräte tauschen, damit der Meister der ersten Runde jetzt fährt.</summary>
    private bool ZombieMasterSwapsDevices => s_zombieMaster && s_zmRound == 2;

    /// <summary>Eingabe des Meisters für diesen Tick (vom zweiten Gerät; das Testskript setzt Paket 2).</summary>
    private void ReadMasterPacket(bool scripted)
    {
        if (_zm == null) return;
        _masterPacket = scripted ? _packets[1] : LocalInputReader.Read(_devices[1], false, _rig, GetViewport(), _tick);
        _packets[1] = _packets[0];
    }

    private void TickZombieMaster(float dt, in VehicleSnapshot v)
    {
        if (_zm == null) return;
        _zm.Advance(dt);
        if (_zmBot != null) _zmBot.Tick(_zm, v.Pos, v.Velocity, dt);
        else _zm.Control(_masterPacket, v.Pos, v.Heading, dt);
        foreach (var p in _zm.Pending)
        {
            int n = _combat.ExecuteMasterOrder(p, v);
            string name = Loc.T(ZombieMaster.Catalog[System.Array.FindIndex(ZombieMaster.Catalog, o => o.Order == p.Order)].NameKey);
            if (p.Order == MasterOrder.Boss) { _hud.Flash(Loc.T("ZM_BOSS_SENT"), 3.0); _sfx.Play(SfxId.Missed); }
            else ZmSay(Loc.F("ZM_SENT", name), 1.5);
            if (n > 0 || p.Order is MasterOrder.Oil or MasterOrder.Hose) _sfx.Play(SfxId.TimerTick);
        }
        _zm.Pending.Clear();
        UpdateZombieMasterView(v);
    }

    private void ZmSay(string text, double seconds)
    {
        _zmMessage = text;
        _zmMessageTime = seconds;
    }

    private void UpdateZombieMasterView(in VehicleSnapshot v)
    {
        if (_zm == null || _zmCursor == null || _zmPanel == null || _zmCursorLabel == null) return;
        var c = _zm.Cursor;
        _zmCursor.GlobalPosition = new Vector3(c.X, 0.15f, c.Y);
        bool can = _zm.CanBuy(_zm.Selected, out string? why);
        var offer = _zm.Current;
        _zmCursorLabel.Text = $"{Loc.T(offer.NameKey)}  {offer.Cost}";
        _zmCursorLabel.Modulate = can ? new Color(0.9f, 0.75f, 1f) : new Color(0.6f, 0.55f, 0.65f);
        _zmCursor.Visible = _zmBot == null;
        string cap = offer.Order is MasterOrder.Squad or MasterOrder.Buckets or MasterOrder.Elite
            ? "  ·  " + Loc.F("ZM_CAP", Loc.T(FlavorKey(_zm.Cap))) : "";
        string state = can ? "" : "  ·  " + (why == "ZM_LOCKED" ? Loc.F("ZM_LOCKED", (int)(offer.UnlockAt / 60f), ((int)offer.UnlockAt % 60).ToString("00")) : Loc.T(why!));
        _zmMessageTime -= 1.0 / 60.0;
        string who = Loc.F(_zmBot != null ? "ZM_PANEL_BOT" : "ZM_PANEL", s_zmRound, ZmMasterPlayer);
        _zmPanel.Text = $"{who}\n{Loc.F("ZM_BUDGET", (int)_zm.Budget, ZombieMaster.IncomeAt(_zm.Time).ToString("0.0"))}\n▶ {Loc.T(offer.NameKey)} ({offer.Cost}){cap}{state}"
                        + (_zmMessageTime > 0 ? "\n" + _zmMessage : "");
    }

    /// <summary>Spieler-Nummer des Fahrers bzw. Meisters in dieser Runde (Runde 2: getauscht).</summary>
    private static int ZmDriverPlayer => s_zmRound == 2 ? 2 : 1;
    private static int ZmMasterPlayer => s_zmRound == 2 ? 1 : 2;

    /// <summary>Rundenende: Ergebnis merken, nächste Runde vorbereiten und den Kopf des Endbildschirms bauen.</summary>
    private string ZombieMasterEnd()
    {
        if (_zm == null) return "";
        bool survived = !_combat.Resources.IsWrecked;
        var round = new MasterRound(ZmDriverPlayer, _combat.Report.Seconds, survived, _shift.Score);
        int sec = (int)round.Seconds;
        string time = $"{sec / 60}:{sec % 60:00}";
        string head = survived ? Loc.F("ZM_DRIVER_WINS", round.DriverPlayer, time) : Loc.F("ZM_MASTER_WINS", ZmMasterPlayer, time);
        string spent = Loc.F("ZM_SPENT", (int)_zm.Spent, _zm.Purchases);
        if (s_zmRound == 1 && _zmBot == null)
        {
            s_zmFirst = round;
            s_zmRound = 2;
            return $"{head}\n{spent}\n{Loc.T("ZM_SWAP_NEXT")}";
        }
        if (_zmBot != null) return $"{head}\n{spent}";
        int winner = MasterMatch.Winner(s_zmFirst, round);
        int s1 = (int)s_zmFirst.Seconds;
        string first = $"{s1 / 60}:{s1 % 60:00}";
        s_zmRound = 1;
        string verdict = winner == 0 ? Loc.T("ZM_MATCH_DRAW") : Loc.F("ZM_MATCH_WINNER", winner);
        return $"{head}\n{spent}\n{Loc.F("ZM_MATCH", s_zmFirst.DriverPlayer, first, round.DriverPlayer, time)}\n{verdict}";
    }

    /// <summary>Alle Textschlüssel des Zombiemeisters (für Tests).</summary>
    internal static System.Collections.Generic.IEnumerable<string> ZombieMasterTextKeys()
    {
        foreach (var o in ZombieMaster.Catalog) yield return o.NameKey;
        foreach (var k in new[]
                 {
                     "MENU_ZOMBIEMASTER", "ZM_LOCKED", "ZM_BOSS_LIMIT", "ZM_TOO_EXPENSIVE", "ZM_COOLDOWN", "ZM_SENT", "ZM_BOSS_SENT",
                     "ZM_CAP", "ZM_PANEL", "ZM_PANEL_BOT", "ZM_BUDGET", "ZM_DRIVER_WINS", "ZM_MASTER_WINS", "ZM_SPENT",
                     "ZM_SWAP_NEXT", "ZM_MATCH", "ZM_MATCH_DRAW", "ZM_MATCH_WINNER", "ZM_START",
                 })
            yield return k;
    }
}
