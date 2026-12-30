using System.Linq;
using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Stats;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Schichten-Test (<c>--schicht-test --schicht=5</c>, Plan 7.3, 10.12.2026): Die Feiertagsschicht legt alle fünf Regeln
/// auf den Run (mehr Gegner, Nacht mit Scheinwerfern, zähere Gegner, ungeduldige Kunden, mehr Schaden und halbe
/// Reparatur), Menü und Briefing nennen sie, die Schichtzulage stimmt. Danach zurück zur Frühschicht: alles wie sonst.
/// Zum Schluss das Freischalten über das Profil und die Auswahl im Kreis. Mit <c>--capture=ordner</c> (nur mit Fenster)
/// Bilder der Nacht.
/// </summary>
internal sealed class SchichtScript : RunScript
{
    private string _error = "";
    private float _hpDouble;
    private string _eventLine = "";

    private readonly string? _capture = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--capture="))?["--capture=".Length..];

    public override string? DefaultLanguage => "de";

    public SchichtScript(Main main) : base(main) { }

    public override bool Fill(uint t, PlayerInputPacket[] packets)
    {
        var p1 = new PlayerInputPacket { Tick = t };
        if (t < 200) { p1.Primary = 0.7f; p1.StickLeft = new System.Numerics.Vector2(t % 120 < 60 ? 0.3f : -0.2f, 0f); }
        packets[0] = p1;
        packets[1] = new PlayerInputPacket { Tick = t };
        return true;
    }

    private void Fail(string why) => _error = _error.Length == 0 ? why : _error;

    public override void Check(uint t)
    {
        var m = Main;
        var c = m.Combat;
        if (t == 2)
        {
            c.GodMode = true;
            if (NetSession.Shift != ShiftLevel.Holiday) Fail($"Schicht ist {NetSession.Shift} (--schicht=5 vergessen?)");
            if (m.ShiftRules.Level != ShiftLevel.Holiday) Fail("Run kennt die Schicht nicht");
            if (!Mathf.IsEqualApprox(c.Enemies.HpScale, ShiftRules.DoubleEnemyHpFactor)) Fail($"Gegner-HP-Faktor {c.Enemies.HpScale}");
            if (!Mathf.IsEqualApprox(c.Customers.PatienceScale, ShiftRules.WeekendPatienceFactor)) Fail($"Geduld-Faktor {c.Customers.PatienceScale}");
            if (c.Stats[StatId.CollisionDamageTaken] < ShiftRules.HolidayDamageFactor - 0.01f) Fail($"Schaden-Faktor {c.Stats[StatId.CollisionDamageTaken]}");
            if (c.Stats[StatId.EnemySpawnRate] < ShiftRules.LateEnemyFactor - 0.01f) Fail($"Gegner-Faktor {c.Stats[StatId.EnemySpawnRate]}");
            if (m.GetNodeOrNull("Nachtschicht") == null) Fail("keine Nacht-Ebene");
            if (m.Vehicle.GetNodeOrNull("Nachtlampen") == null) Fail("keine Scheinwerfer am Wagen");
            if (m.Hud.GetNodeOrNull<MiniMap>("Minikarte") is not { EnemyRange: > 0f }) Fail("Minikarte zeigt nachts alle Gegner");
            if (m.GetNodeOrNull<DirectionalLight3D>("Sun") is { } sun && sun.LightEnergy > 0.5f) Fail($"Sonne noch hell ({sun.LightEnergy})");
            for (int k = 0; k <= 5; k++)
                if (!Loc.Has("SHIFT_" + k) || !Loc.Has("SHIFT_RULE_" + k)) Fail($"Texte zu Schicht {k} fehlen (Import?)");
            string menu = m.ShiftMenuTextForTest();
            if (!menu.Contains("Feiertagsschicht") || !menu.Contains("75")) Fail($"Menüeintrag '{menu}'");
            string detail = m.ShiftDetailForTest();
            foreach (var l in new ShiftRules(ShiftLevel.Holiday).ActiveRules())
                if (!detail.Contains(Main.ShiftName(l))) Fail($"Erklärtext nennt {l} nicht");
            if (!m.ShiftBriefingForTest().Contains("Werkstatt zu")) Fail("Briefing nennt die Regeln nicht");
            // Schichtereignisse (Gutachten 18.12.2026, Punkt 27): drei in der Feiertagsschicht, Briefing und Menü nennen sie.
            if (c.EventPlan.Count != 3) Fail($"{c.EventPlan.Count} Schichtereignisse statt 3");
            string brief = m.ShiftBriefingForTest();
            if (!brief.Contains("Heute auf dem Plan")) Fail("Briefing nennt die Schichtereignisse nicht");
            foreach (var pe in c.EventPlan.Items)
                if (!brief.Contains(Main.EventName(pe.Event))) Fail($"Briefing nennt {pe.Event} nicht");
            if (!detail.Contains("Schichtereignisse je Runde: 3")) Fail("Erklärtext nennt die Zahl der Ereignisse nicht");
            for (int k = 1; k <= 4; k++)
                if (!Loc.Has("EVENT_" + k) || !Loc.Has("EVENT_START_" + k) || !Loc.Has("EVENT_DESC_" + k)) Fail($"Texte zu Ereignis {k} fehlen (Import?)");
            // Baustelle sofort auslösen und einen VIP danebenstellen (beides muss sich anzeigen lassen).
            c.EventPlan = ShiftEventPlan.Of(new PlannedShiftEvent(ShiftEvent.Roadworks, c.Time));
            m.Director.Tips = 100;
            if (m.TipsWithShiftBonusForTest() != 175) Fail($"Schichtzulage: {m.TipsWithShiftBonusForTest()} statt 175");
            m.Director.Tips = 0;
            c.Enemies.Spawn(new System.Numerics.Vector2(30f, 30f), EnemyArchetype.Gnome);
            _hpDouble = c.Enemies.Items[c.Enemies.Count - 1].MaxHp;
        }
        if (t == 30)
        {
            if (c.ActiveEvent != ShiftEvent.Roadworks) Fail($"Baustelle läuft nicht ({c.ActiveEvent})");
            int works = c.Hazards.Items.ToArray().Count(h => h.Kind == HazardKind.Roadworks);
            if (works != CombatWorld.RoadworksSegments) Fail($"{works} Baken statt {CombatWorld.RoadworksSegments}");
            string line = m.EventHudLineForTest();
            if (!line.Contains("Baustelle")) Fail($"HUD-Zeile '{line}'");
            _eventLine = line;
            var car = new System.Numerics.Vector2(m.Vehicle.GlobalPosition.X, m.Vehicle.GlobalPosition.Z);
            c.Customers.Spawn(car + new System.Numerics.Vector2(8f, -14f), IceFlavor.Pistachio, CombatWorld.VipPatience, false, CombatWorld.VipCourses);
        }
        if (t == 40)
        {
            // Grafikrunde 30.12.2026: Lichtinseln leuchten, Beute im Dunkeln bleibt über der Dunkelheit sichtbar.
            var night = m.GetNodeOrNull<ZweiAmSteuer.World.NightShade>("Nachtschicht");
            if (ZweiAmSteuer.World.ArenaBuilder.LightSpots.Count < 10) Fail($"nur {ZweiAmSteuer.World.ArenaBuilder.LightSpots.Count} Leuchtstellen in der Arena");
            if (night is not { LitSpots: > 0 }) Fail($"keine Lichtinsel am Start (Wagen bei {m.Vehicle.GlobalPosition}, {ZweiAmSteuer.World.ArenaBuilder.LightSpots.Count} Stellen)");
            if (night?.Aim == null || night.Drops == null) Fail("Fadenkreuz oder Beute fehlt über der Dunkelheit");
        }
        if (t == 40 && !c.Customers.Items.ToArray().Any(k => k.Vip)) Fail("VIP-Kunde fehlt");
        if (_capture != null && t is 90 or 180)
            m.GetViewport().GetTexture().GetImage().SavePng($"{_capture}/nachtschicht_{t:000}.png");
        if (t == 200)
        {
            // Zurück zur Frühschicht: Regeln raus, Tageslicht zurück.
            NetSession.Shift = ShiftLevel.Early;
            m.ApplyShiftLevelForTest();
        }
        if (t == 204)
        {
            if (m.GetNodeOrNull("Nachtschicht") != null) Fail("Nacht-Ebene bleibt in der Frühschicht");
            if (!Mathf.IsEqualApprox(c.Enemies.HpScale, 1f) || !Mathf.IsEqualApprox(c.Customers.PatienceScale, 1f)) Fail("Faktoren bleiben in der Frühschicht");
            if (m.GetNodeOrNull<DirectionalLight3D>("Sun") is { } sun && sun.LightEnergy < 0.6f) Fail($"Sonne bleibt dunkel ({sun.LightEnergy})");
            c.Enemies.Spawn(new System.Numerics.Vector2(-30f, 30f), EnemyArchetype.Gnome);
            float hp = c.Enemies.Items[c.Enemies.Count - 1].MaxHp;
            if (!Mathf.IsEqualApprox(_hpDouble, hp * ShiftRules.DoubleEnemyHpFactor)) Fail($"Gnom-HP {_hpDouble} gegen {hp}");

            // Freischalten: Testprofil ist leer, nur die Frühschicht ist offen; Auswahl bleibt dort.
            var p = m.ProfileForTest;
            m.ChooseNextShiftForTest();
            if (NetSession.Shift != ShiftLevel.Early) Fail("gesperrte Schicht wählbar");
            p.BookRun(new RunSummary(true, 10, 3, true, false, 9000, 'B', default, 860f));
            if (!p.ShiftUnlockedByLastRun || p.MaxShiftUnlocked != ShiftLevel.Late) Fail("Schlusslieferung öffnet die Spätschicht nicht");
            m.ChooseNextShiftForTest();
            if (NetSession.Shift != ShiftLevel.Late || p.ChosenShift != ShiftLevel.Late) Fail($"Auswahl ging nicht auf die Spätschicht ({NetSession.Shift})");
            if (m.GetNodeOrNull("Nachtschicht") != null) Fail("Spätschicht ist schon dunkel");
            m.ChooseNextShiftForTest();
            if (NetSession.Shift != ShiftLevel.Early) Fail("Auswahl springt nicht im Kreis zurück");
        }
        if (t < 210) return;
        string report = $"hp-faktor={ShiftRules.DoubleEnemyHpFactor} gnom={_hpDouble:0} zulage=+{new ShiftRules(ShiftLevel.Holiday).TipBonusPercent} % ereignis='{_eventLine}'";
        if (_error.Length == 0) GD.Print($"SCHICHT-TEST OK: {report}");
        else GD.PrintErr($"SCHICHT-TEST FEHLER: {_error}. {report}");
        m.GetTree().Quit(_error.Length == 0 ? 0 : 1);
    }
}
