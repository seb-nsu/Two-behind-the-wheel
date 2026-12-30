using System.Linq;
using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Zombiemeister-Test (<c>--zombiemeister-test</c>, 07.12.2026): Run startet im Zombiemeister ohne Hof, der Fahrer ist
/// solo, der normale Gegnerstrom gedrosselt, kein automatischer Boss. Der Meister (Paket 2, Maus) zielt, blättert, kauft
/// einen Trupp und einen Ölfleck, die Gegner erscheinen am Zeiger, das HUD zeigt Budget und Angebot. Danach wird der
/// Wagen zum Wrack: Der Endbildschirm nennt den Meister als Sieger, und die nächste Runde tauscht die Seiten.
/// </summary>
internal sealed class ZombieMasterScript : RunScript
{
    private string _error = "";
    private int _enemiesBefore;
    private float _budget;
    private System.Numerics.Vector2 _target;

    public override string? DefaultLanguage => "de";

    private readonly string? _capture = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--capture="))?["--capture=".Length..];

    public ZombieMasterScript(Main main) : base(main) { }

    private void Fail(string why) => _error = _error.Length == 0 ? why : _error;

    public override bool Fill(uint t, PlayerInputPacket[] packets)
    {
        var drive = new PlayerInputPacket { Tick = t, Primary = 1f, StickLeft = new System.Numerics.Vector2(0.3f, 0f) };
        var car = Main.Vehicle.GlobalPosition;
        _target = new System.Numerics.Vector2(car.X + 20f, car.Z);
        var master = new PlayerInputPacket { Tick = t, AimWorldXZ = _target, Buttons = InputButtons.KeyboardMouse };
        if (t == 100) master.Primary = 1f;                       // Zwergentrupp kaufen
        if (t == 130) master.Buttons |= InputButtons.Flavor;     // weiter: Eimer-Zwerge
        if (t == 140) master.Buttons |= InputButtons.Swap;       // zurück: Zwergentrupp
        if (t == 150) master.Buttons |= InputButtons.Swap;       // zurück: Boss (Katalog-Ende)
        if (t is 160 or 170) master.Buttons |= InputButtons.Swap; // Inspektor, Elite
        packets[0] = drive;
        packets[1] = master;
        return true;
    }

    public override void Check(uint t)
    {
        var m = Main;
        var c = m.Combat;
        var zm = m.Master;
        if (t == 2)
        {
            if (zm == null) { Fail("Zombiemeister nicht aktiv"); Finish(); return; }
            if (!m.Solo) Fail("Fahrer nicht solo");
            if (m.Director.Hof.Active) Fail("Hof läuft");
            if (c.AmbientSpawnFactor != ZombieMaster.AmbientSpawnFactor) Fail("Gegnerstrom nicht gedrosselt");
            c.Stats.Add(ZweiAmSteuer.Core.Stats.StatId.XpGain, new ZweiAmSteuer.Core.Stats.StatModifier(ZweiAmSteuer.Core.Stats.StatModifierKind.Flat, -1f, "test"));
            var missing = Main.ZombieMasterTextKeys().Where(k => !Loc.Has(k)).ToList();
            if (missing.Count > 0) Fail("Texte fehlen (Import?): " + string.Join(", ", missing));
        }
        if (zm == null) return;
        if (t == 99) _enemiesBefore = c.Enemies.Count;
        if (t == 102)
        {
            int squad = c.Enemies.Count - _enemiesBefore;
            if (zm.Purchases != 1) Fail($"{zm.Purchases} Käufe statt 1");
            if (squad < 6) Fail($"nur {squad} neue Gegner nach dem Kauf");
            int near = 0;
            foreach (ref readonly var e in c.Enemies.Items)
                if (System.Numerics.Vector2.Distance(e.Pos, _target) < 4f) near++;
            if (near < 6) Fail($"nur {near} Zwerge am Zeiger");
        }
        if (t == 180)
        {
            if (zm.Current.Order != MasterOrder.Elite) Fail($"Blättern landet bei {zm.Current.Order} statt Elite");
            zm.Select(MasterOrder.Oil);
        }
        if (t == 200 && !zm.TryBuy(_target, new System.Numerics.Vector2(m.Vehicle.GlobalPosition.X, m.Vehicle.GlobalPosition.Z))) Fail("Ölfleck nicht kaufbar");
        if (t == 203)
        {
            bool slick = false;
            foreach (ref readonly var h in c.Hazards.Items) if (h.Kind == HazardKind.Slick) slick = true;
            if (!slick) Fail("kein Ölfleck");
            if (c.BossesSpawned != 0) Fail("Boss ohne Kauf");
            // Zeiger bleibt am gemeinsamen Bildschirm im Bild (30.12.2026).
            var cam = m.GetViewport().GetCamera3D();
            var screen = cam.UnprojectPosition(new Vector3(zm.Cursor.X, 0f, zm.Cursor.Y));
            var size = m.GetViewport().GetVisibleRect().Size;
            if (screen.X < 0 || screen.Y < 0 || screen.X > size.X || screen.Y > size.Y) Fail($"Zeiger außerhalb des Bilds ({screen} von {size})");
        }
        if (t == 205)
        {
            // Der Boss im Katalog heißt wie der Boss, der im Biom wirklich kommt.
            zm.Select(MasterOrder.Boss);
        }
        if (t == 207)
        {
            string boss = Loc.T(EnemyArchetypes.Get(CombatWorld.MidBossFor(ZweiAmSteuer.Net.NetSession.Biome)).NameKey);
            if (m.MasterPanelForTest is not { } panel || !panel.PickText.StartsWith(boss)) Fail($"Katalog nennt '{m.MasterPanelForTest?.PickText}' statt '{boss}'");
            // Anpeitschen macht die Gegner schneller, Schaden am Wagen füllt das Budget.
            c.ExecuteMasterOrder(new MasterPurchase(MasterOrder.Frenzy, _target, default, default), default);
            _budget = zm.Budget;
            c.Report.DamageTaken += 20f;
        }
        if (t == 209)
        {
            if (c.Enemies.SpeedBoost <= 1f) Fail("Anpeitschen wirkt nicht");
            if (zm.Budget < _budget + 20f * ZombieMaster.RewardPerHp - 0.1f) Fail("Schaden am Wagen bringt kein Budget");
            if (_capture != null) m.ZmCameraForTest = ZweiAmSteuer.CameraRig.MasterCamera.Overview;
        }
        if (_capture != null && t is 90 or 115 or 204 or 238 or 258)
            m.GetViewport().GetTexture().GetImage().SavePng($"{_capture}/zombiemeister_{t:000}.png");
        if (t == 240) c.Resources.TakeDamage(10000f);
        if (t < 260) return;
        if (!m.EndAnnounced) Fail("kein Rundenende nach dem Wrack");
        string end = m.Hud.BannerText;
        if (!end.Contains(Loc.F("ZM_MASTER_WINS", 2, "").Split(' ')[0])) Fail($"Endtext ohne Meister-Sieg: '{end.Split('\n')[0]}'");
        if (Main.ZombieMasterRound != 2) Fail($"nächste Runde ist {Main.ZombieMasterRound} statt 2");
        if (m.MasterPanelForTest is { Visible: true }) Fail("Meister-Tafel liegt über dem Endbildschirm");
        if (end.Split('\n').Length > 5) Fail($"Endtext hat {end.Split('\n').Length} Zeilen");
        Finish();
    }

    private void Finish()
    {
        var zm = Main.Master;
        string report = $"käufe={zm?.Purchases} ausgegeben={zm?.Spent:0} budget={zm?.Budget:0} gegner={Main.Combat.Enemies.Count} meister-gegner={Main.Combat.MasterSpawned}";
        if (_error.Length == 0) GD.Print($"ZOMBIEMEISTER-TEST OK: {report}");
        else GD.PrintErr($"ZOMBIEMEISTER-TEST FEHLER: {_error}. {report}");
        Main.GetTree().Quit(_error.Length == 0 ? 0 : 1);
    }
}
