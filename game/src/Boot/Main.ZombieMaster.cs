using Godot;
using ZweiAmSteuer.CameraRig;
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
/// wer als Fahrer länger durchhielt. Online (Protokoll 27, 10.12.2026): Runde 1 fährt der Host, der Gast ist Meister;
/// Runde 2 umgekehrt. Der Host rechnet alles, der Gast bekommt Zeiger, Budget und Runde im Snapshot.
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
    private MasterPanel? _zmPanel;
    private string _zmMessage = "";
    /// <summary>Runde dieses Runs (bleibt stehen, auch wenn das Rundenende <see cref="s_zmRound"/> schon weiterzählt).</summary>
    private int _zmRunRound = 1;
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
        NetSession.GameMode = NetGameMode.ZombieMaster;
        ReloadRun();
    }

    /// <summary>
    /// Menü: Zombiemeister online hosten. Der Raum geht sofort auf, bis zum Mitspieler läuft eine Runde gegen den
    /// Computer-Meister (oder das zweite Gerät); kommt er dazu, lädt die Szene als Host neu.
    /// </summary>
    private void HostZombieMaster(bool steam)
    {
        NetSession.PendingText = steam ? HostSteamMessage() : HostLanMessage();
        StartZombieMaster();
    }

    private void InitZombieMaster(bool forced)
    {
        if (forced) { s_zombieMaster = true; NetSession.GameMode = NetGameMode.ZombieMaster; }
        // Gast: Modus kommt aus dem Welcome des Hosts, nicht aus der eigenen Menüwahl.
        if (_mode == SessionMode.Guest) s_zombieMaster = NetSession.GameMode == NetGameMode.ZombieMaster;
        if (!s_zombieMaster) return;
        if (_mode == SessionMode.Host) NetSession.GameMode = NetGameMode.ZombieMaster;
        _zm = new ZombieMaster();
        _zmRunRound = s_zmRound;
        NetSession.ModeArg = (byte)s_zmRound;
        _combat.AmbientSpawnFactor = ZombieMaster.AmbientSpawnFactor;

        _zmCursor = new MeshInstance3D
        {
            Name = "MeisterZeiger",
            Mesh = new TorusMesh { InnerRadius = 1.6f, OuterRadius = 2.1f, Material = Greybox.Mat(new Color(0.65f, 0.2f, 0.95f), unshaded: true) },
        };
        AddChild(_zmCursor);
        _zmCursorLabel = new Label3D
        {
            FontSize = 40, PixelSize = 0.028f, OutlineSize = 14, Modulate = new Color(0.9f, 0.75f, 1f),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Position = new Vector3(0, 3f, 0), NoDepthTest = true,
        };
        _zmCursor.AddChild(_zmCursorLabel);
        _zmPanel = new MasterPanel();
        _hud.AddChild(_zmPanel);
        _hud.HelpShown = false; // Dort liegt der Katalog des Meisters.
        UpdateZombieMasterSeats();
        ApplyMasterView();
        _rig.Snap();
    }

    /// <summary>Für Bilder: Kamera festlegen, ohne eine Online-Runde aufzubauen.</summary>
    internal MasterCamera? ZmCameraForTest;
    internal MasterPanel? MasterPanelForTest => _zmPanel;

    /// <summary>Hat dieser Rechner den Meister ganz für sich (online), oder teilen sich beide den Bildschirm?</summary>
    private bool ZmLocalIsMaster => _mode == SessionMode.Host ? !ZmHostDrives : _mode == SessionMode.Guest && ZmHostDrives;

    /// <summary>
    /// Kamera und Anzeige nach Rolle: Online sieht der Meister von oben und der Fahrer wie immer, ohne Zeiger und
    /// Budget des Meisters. Am selben Bildschirm gibt es einen weiteren Blick, der Zeiger bleibt im Bild.
    /// </summary>
    private void ApplyMasterView()
    {
        if (_zm == null || _zmPanel == null || _zmCursor == null) return;
        bool shared = _mode == SessionMode.Local && _zmBot == null;
        _rig.Master = ZmCameraForTest is { } cam ? cam : shared ? MasterCamera.Shared : ZmLocalIsMaster ? MasterCamera.Overview : MasterCamera.Off;
        _zm.View = shared
            ? (new System.Numerics.Vector2(KoopCameraRig.SharedViewMin.X, KoopCameraRig.SharedViewMin.Y), new System.Numerics.Vector2(KoopCameraRig.SharedViewMax.X, KoopCameraRig.SharedViewMax.Y))
            : null;
        bool master = shared || ZmLocalIsMaster;
        _zmPanel.DriverView = !master;
        _zmCursor.Visible = master;
    }

    /// <summary>Fahrer ist immer solo; ohne zweites Gerät (oder im Test) übernimmt der Computer-Meister.</summary>
    private void UpdateZombieMasterSeats()
    {
        if (_zm == null) return;
        _solo = true;
        _combat.AutoFlavor = true;
        if (_mode != SessionMode.Local)
        {
            // Online: Runde 1 fährt der Host (Peer 1), Runde 2 der Gast (Peer 2); kein Computer-Meister.
            int driver = ZmHostDrives ? PeerOne : PeerTwo;
            _seats.Set(driver, driver);
            _zmBot = null;
            return;
        }
        _seats.Set(PeerOne, PeerOne);
        bool oneDevice = _devices[0] == _devices[1];
        _zmBot = oneDevice && _script == null ? _zmBot ?? new MasterBot(NetSession.Seed ^ 0x2EEu) : null;
    }

    /// <summary>Runde 2: Geräte tauschen, damit der Meister der ersten Runde jetzt fährt.</summary>
    private bool ZombieMasterSwapsDevices => s_zombieMaster && s_zmRound == 2;

    /// <summary>Eingabe des Meisters für diesen Tick (vom zweiten Gerät; das Testskript setzt Paket 2).</summary>
    private void ReadMasterPacket(bool scripted)
    {
        if (_zm == null || _mode != SessionMode.Local) return;
        _masterPacket = scripted ? _packets[1] : LocalInputReader.Read(_devices[1], false, _rig, GetViewport(), _tick);
        _packets[1] = _packets[0];
    }

    /// <summary>Online: fährt in dieser Runde der Host?</summary>
    private bool ZmHostDrives => _zmRunRound != 2;

    /// <summary>
    /// Host: Eingabe des Gasts abholen (genau einmal je Tick) und verteilen. Fährt der Host, steuert der Gast den
    /// Meister; fährt der Gast, ist er Fahrer und Schütze zugleich und der Host lenkt mit seinem Gerät den Meister.
    /// </summary>
    private void HostPackets(bool scripted)
    {
        var remote = _remote.Next();
        if (_zm == null) { _packets[1] = remote; return; }
        if (ZmHostDrives)
        {
            _masterPacket = remote;
            _packets[1] = _packets[0];
            return;
        }
        _masterPacket = scripted ? _packets[0] : LocalInputReader.Read(_devices[0], false, _rig, GetViewport(), _tick);
        _packets[0] = remote;
        _packets[1] = remote;
    }

    /// <summary>Snapshot-Anhang für den Gast: 1 = Zombiemeister, dann Runde, Meister-Anzeige, Ergebnis der ersten Runde.</summary>
    private void WriteMasterBlock(ByteWriter w)
    {
        if (_zm == null) { w.Byte(0); return; }
        w.Byte(1);
        w.Byte((byte)_zmRunRound);
        _zm.WriteView(w);
        s_zmFirst.Write(w);
    }

    private void ReadMasterBlock(ref ByteReader r)
    {
        if (r.Byte() != 1) return;
        int round = r.Byte();
        var target = _zm ?? new ZombieMaster(); // Modus passt nicht (alter Stand): lesen und verwerfen.
        target.ReadView(ref r);
        var first = MasterRound.Read(ref r);
        if (_zm == null) return;
        _zmRunRound = round;
        s_zmRound = round;
        s_zmFirst = first;
    }

    private void TickZombieMaster(float dt, in VehicleSnapshot v)
    {
        if (_zm == null) return;
        _zm.Advance(dt);
        if (_zmBot != null) _zmBot.Tick(_zm, v.Pos, v.Velocity, dt);
        else _zm.Control(_masterPacket, v.Pos, v.Heading, dt);
        if (_zm.RewardDamage(_combat.Report.DamageTaken) >= 1f) ZmSay(Loc.T("ZM_REWARD"), 1.0);
        foreach (var p in _zm.Pending)
        {
            int n = _combat.ExecuteMasterOrder(p, v);
            string name = p.Order == MasterOrder.Boss ? ZmBossName(_zm.BossesBought - 1) : ZmOrderName(p.Order);
            if (p.Order == MasterOrder.Boss) { _hud.Flash(Loc.F("ZM_BOSS_SENT", name), 3.0, MessagePriority.Danger); _sfx.Play(SfxId.Missed); }
            else if (p.Order == MasterOrder.Frenzy) { ZmSay(Loc.T("ZM_FRENZY"), CombatWorld.FrenzySeconds); _sfx.Play(SfxId.Missed); }
            else ZmSay(Loc.F("ZM_SENT", name), 1.5);
            if (n > 0 || p.Order is MasterOrder.Oil or MasterOrder.Hose) _sfx.Play(SfxId.TimerTick);
        }
        _zm.Pending.Clear();
        UpdateZombieMasterView(v);
    }

    /// <summary>Name im Katalog; der Boss heißt so, wie er im Biom wirklich kommt.</summary>
    private string ZmOrderName(MasterOrder order) => order == MasterOrder.Boss
        ? ZmBossName(_zm?.BossesBought ?? 0)
        : Loc.T(ZombieMaster.Catalog[System.Array.FindIndex(ZombieMaster.Catalog, o => o.Order == order)].NameKey);

    private static string ZmBossName(int bought) =>
        Loc.T(EnemyArchetypes.Get(CombatWorld.MasterBossFor(NetSession.Biome, bought)).NameKey);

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
        string pick = ZmOrderName(offer.Order);
        _rig.MasterCursor = _zmCursor.GlobalPosition;
        ApplyMasterView();
        _zmCursorLabel.Text = $"{pick}  {offer.Cost}";
        _zmCursorLabel.Modulate = can ? new Color(0.9f, 0.75f, 1f) : new Color(0.86f, 0.82f, 0.88f);
        string cap = offer.Order is MasterOrder.Squad or MasterOrder.Buckets or MasterOrder.Elite
            ? "  ·  " + Loc.F("ZM_CAP", Loc.T(FlavorKey(_zm.Cap))) : "";
        string state = can ? "" : "  ·  " + (why == "ZM_LOCKED" ? Loc.F("ZM_LOCKED", (int)(offer.UnlockAt / 60f), ((int)offer.UnlockAt % 60).ToString("00")) : Loc.T(why!));
        _zmMessageTime -= 1.0 / 60.0;
        string who = Loc.F(_zmBot != null ? "ZM_PANEL_BOT" : "ZM_PANEL", s_zmRound, ZmMasterPlayer);
        _zmPanel.HintVisible = _zm.Time < 45f;
        _zmPanel.Show(_zm, who, $"{pick} ({offer.Cost}){cap}{state}", can, _zmMessageTime > 0 ? _zmMessage : "");
    }

    /// <summary>Spieler-Nummer des Fahrers bzw. Meisters in dieser Runde (Runde 2: getauscht).</summary>
    private static int ZmDriverPlayer => s_zmRound == 2 ? 2 : 1;
    private static int ZmMasterPlayer => s_zmRound == 2 ? 1 : 2;

    /// <summary>Rundenende: Ergebnis merken, nächste Runde vorbereiten und den Kopf des Endbildschirms bauen.</summary>
    private string ZombieMasterEnd()
    {
        if (_zm == null) return "";
        if (_zmPanel != null) _zmPanel.Visible = false;
        if (_zmCursor != null) _zmCursor.Visible = false;
        var rep = _combat.Report;
        return string.Format(ZombieMasterVerdict(), "\n" + Loc.F("ZM_REPORT", rep.TotalKills, _combat.Resources.Level, (int)rep.DamageTaken));
    }

    private string ZombieMasterVerdict()
    {
        if (_zm == null) return "";
        bool survived = !_combat.Resources.IsWrecked;
        var round = new MasterRound(ZmDriverPlayer, _combat.Report.Seconds, survived, _shift.Score);
        int sec = (int)round.Seconds;
        string time = $"{sec / 60}:{sec % 60:00}";
        string head = survived ? Loc.F("ZM_DRIVER_WINS", round.DriverPlayer, time) : Loc.F("ZM_MASTER_WINS", ZmMasterPlayer, time);
        string spent = Loc.F("ZM_SPENT", (int)_zm.Spent, _zm.Purchases) + "{0}"; // {0}: Bilanz des Fahrers
        if (_zmRunRound == 1 && _zmBot == null)
        {
            s_zmFirst = round;
            s_zmRound = 2;
            NetSession.ModeArg = 2;
            return $"{head}\n{spent}\n{Loc.T("ZM_SWAP_NEXT")}";
        }
        if (_zmBot != null) return $"{head}\n{spent}";
        int winner = MasterMatch.Winner(s_zmFirst, round);
        int s1 = (int)s_zmFirst.Seconds;
        string first = $"{s1 / 60}:{s1 % 60:00}";
        s_zmRound = 1;
        NetSession.ModeArg = 1;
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
                     "ZM_SWAP_NEXT", "ZM_KEYS", "ZM_REWARD", "ZM_FRENZY", "ZM_REPORT", "ZM_MATCH", "ZM_MATCH_DRAW", "ZM_MATCH_WINNER", "ZM_RULES", "ZM_RULES_LOCAL", "ZM_RULES_ONLINE",
                 })
            yield return k;
    }
}
