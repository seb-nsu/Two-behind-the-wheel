using System.Linq;
using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Controls;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Stats;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Fahrskript für den headless Smoke-Test: Gas durch einen Zaun, Drift mit Turbo, Dachsprung mit
/// Bestätigung durch Spieler 2 (Rollentausch), Fahrt in eine Katapult-Zone; dabei laufen Gegner, Waffen und Drops mit.
/// Woche 3: Kartenwahl mit Teamgeist, Sonderkarte mit Doppel-Hupe, Lieferstopp mit Rollentausch, Texte DE/EN.
/// Prüft außerdem Core-Bibliothek und 60-Hz-Takt.
/// </summary>
internal sealed class SmokeScript : RunScript
{
    private const uint End = 760;
    private Vector3 _start;
    private bool _turboOk, _jumpOk, _swapOk, _launchOk, _movedOk;
    private bool _draftOpened, _teamSpiritOk, _grenadeOk, _stopSwapOk, _bossOk, _flameOk, _ordersOk, _beachOk, _varietyOk, _supplyOk, _iceBallOk, _contactGrabbed, _contactGraceOk, _contactOk, _driveLoadOk, _markersOk, _roleCardOk;
    private int _loadedBefore;
    private int _propsBeforeSupply, _depotBefore;
    private int _tipsBefore;
    private int _driverBeforeStop;
    private float _maxDistance;

    private readonly string? _captureDir;

    public override bool AimsAhead => true;
    public override string? DefaultLanguage => "de";

    public SmokeScript(Main main) : base(main)
    {
        // Optional: --capture=<Ordner> speichert Bildschirmfotos (nur mit Grafik, nicht headless).
        string? arg = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--capture="));
        _captureDir = arg?.Substring("--capture=".Length);
    }

    public override bool Fill(uint t, PlayerInputPacket[] packets)
    {
        var p1 = new PlayerInputPacket { Tick = t };
        var p2 = new PlayerInputPacket { Tick = t };
        if (t == 1) _start = Main.Vehicle.GlobalPosition;

        if (t < 180) p1.Primary = 1f;
        else if (t < 290) { p1.Primary = 1f; p1.StickLeft = new System.Numerics.Vector2(0.7f, 0f); p1.Buttons |= InputButtons.Drift; }
        else if (t < 330) p1.Primary = 1f;
        else if (t < 335) { p1.Primary = 1f; p1.Buttons |= InputButtons.Swap; }
        else if (t >= 340 && t < 345) { p1.Primary = 1f; p2.Buttons |= InputButtons.Swap; }
        else if (t < 400) p1.Primary = 1f;
        else if (t == 420) Main.Vehicle.Teleport(new Vector3(0f, 0.1f, -150f), 0f, 18f);
        if (t >= 400) p2.Primary = 1f; // Spieler 2 fährt jetzt
        if (t is >= 120 and < 130) p2.Secondary = 1f; // Schütze packt ein Fass (Soft-Lock) aufs Dach …
        if (t is >= 150 and < 156) p2.Secondary = 1f; // … und wirft es mit dem nächsten Druck
        if (t == 465) { p1.Buttons |= InputButtons.Drift; p2.Buttons |= InputButtons.Drift; } // beide wählen Karte 1
        if (t == 490) p1.Buttons |= InputButtons.Horn;
        if (t == 492) p2.Buttons |= InputButtons.Horn; // Doppel-Hupe zündet die Sonderkarte
        if (t == 565) { p1.Buttons |= InputButtons.Special; p2.Buttons |= InputButtons.Special; } // Schütze feuert die Eiskugel

        packets[0] = p1;
        packets[1] = p2;
        return true;
    }

    public override void Check(uint t)
    {
        var v = Main.Vehicle;
        if (t % 60 == 0)
            GD.Print($"  t={t} pos={v.GlobalPosition.Round()} tempo={v.Model.Speed * 3.6f:0} km/h drift={v.Model.IsDrifting} turbo={v.Model.IsTurbo} sprung={v.RoofJump.State}");
        if (_captureDir != null && t is 150 or 250 or 300 or 360 or 470 or 520 or 560 or 690 or 750)
            Main.GetViewport().GetTexture().GetImage().SavePng($"{_captureDir}/smoke_{t:000}.png");
        if (t is >= 292 and <= 300 && v.Model.IsTurbo) _turboOk = true;
        if (t is >= 341 and <= 345 && v.RoofJump.IsJumping) _jumpOk = true;
        // Gutachten 18.12.2026, Punkt 20: Spielermarken über dem Wagen im Sprung, Symbol wechselt in der Mitte;
        // nach der Landung die Rollenkarte „Spieler 2 fährt / Spieler 1 schießt“ als einzige Meldung in der Mitte.
        if (t is >= 341 and <= 350 && v.RoofJump.IsJumping && v.RoofJump.JumpProgress < 0.4f)
            _markersOk = v.RoleMarkers.Shown && v.RoleMarkers.IconOf(1) == "wheel" && v.RoleMarkers.IconOf(2) == "crosshair";
        if (t is > 350 and < 420 && v.RoofJump.IsJumping && v.RoofJump.JumpProgress > 0.6f)
            _markersOk &= v.RoleMarkers.IconOf(1) == "crosshair" && v.RoleMarkers.IconOf(2) == "wheel";
        if (t is > 350 and < 420 && !_roleCardOk && Main.Hud.RoleCard.Visible)
            _roleCardOk = Main.Hud.RoleCard.Driver == Loc.F("ROLE_CARD_DRIVES", 2) && Main.Hud.RoleCard.Gunner == Loc.F("ROLE_CARD_SHOOTS", 1)
                          && Main.Hud.BannerPriority == ZweiAmSteuer.Core.Run.MessagePriority.Danger && v.RoleMarkers.Shown;
        if (t < 420) _maxDistance = Mathf.Max(_maxDistance, (v.GlobalPosition - _start).Length());
        if (t == 400)
        {
            _swapOk = Main.Seats.DriverPeer == 2;
            _movedOk = _maxDistance > 30f;
        }
        if (t > 420 && v.Launches > 0) _launchOk = true;

        var m = Main;
        if (t == 450) m.Combat.Resources.AddXp(m.Combat.Resources.XpToNext); // Level-up erzwingen
        if (t is > 450 and < 465 && m.Draft.Active) _draftOpened = true;
        if (t == 470) _teamSpiritOk = !m.Draft.Active && m.Draft.LastResolution == DraftResolution.TeamSpirit && m.Pool.Cards.Where((c, i) => m.Pool.TakenCount(i) > 0).Any();
        if (t == 480)
        {
            int grenade = Enumerable.Range(0, m.Pool.Count).First(i => m.Pool[i].Special == SpecialEffect.HolyGrenade);
            m.Special.Load(grenade, SpecialEffect.HolyGrenade);
        }
        if (t == 505)
        {
            // Eissorten und Bestellungen: ein Kunde und ein Trupp farbiger Mützen im Bild.
            var here = new System.Numerics.Vector2(v.GlobalPosition.X, v.GlobalPosition.Z);
            m.Combat.Customers.Spawn(here + new System.Numerics.Vector2(-9f, 6f), ZweiAmSteuer.Core.Combat.IceFlavor.Pistachio);
            for (int k = 0; k < 9; k++)
                m.Combat.Enemies.Spawn(here + new System.Numerics.Vector2(-6f + k * 1.4f, -8f), cap: ZweiAmSteuer.Core.Combat.IceFlavors.FromIndex(k / 3));
        }
        if (t == 520)
        {
            // Strandpromenade (3.8): je ein Schirm, Sonnencreme-Fass und Sandburg zerbrechen.
            _tipsBefore = m.Director.Tips;
            foreach (var kind in new[] { ZweiAmSteuer.World.PropKind.Umbrella, ZweiAmSteuer.World.PropKind.Sunscreen, ZweiAmSteuer.World.PropKind.Sandcastle })
                ZweiAmSteuer.World.ArenaBuilder.Props.First(p => GodotObject.IsInstanceValid(p) && !p.IsBroken && p.Kind == kind).Break(new Vector3(12f, 0f, 0f));
            _beachOk = m.Combat.Projectiles.Items.ToArray().Any(p => p.Kind == ZweiAmSteuer.Core.Combat.ProjectileKind.Umbrella);
        }
        if (t == 530 && _captureDir != null)
        {
            // Nur fürs Bildschirmfoto: an den Strand, Blick zur Promenade, frische Sonnencreme-Spur.
            v.Teleport(new Vector3(-88f, 0.3f, 52f), Mathf.Pi / 2f, 0f);
            m.Combat.SpillSunscreen(new System.Numerics.Vector2(-96f, 50f), new System.Numerics.Vector2(-1f, 0.3f));
        }
        if (t == 522)
            _beachOk &= m.Combat.Hazards.Items.ToArray().Any(h => h.Kind == ZweiAmSteuer.Core.Combat.HazardKind.Sunscreen)
                        && m.Director.Tips >= _tipsBefore + ZweiAmSteuer.Core.Combat.CombatWorld.SandcastleTips;
        if (t == 540)
        {
            // Nachschub: Abwurf neben dem Wagen, ein Teil am Lagerplatz 0 weg und wieder aufgefüllt.
            var arena = m.GetChildren().OfType<ZweiAmSteuer.World.ArenaBuilder>().First();
            _propsBeforeSupply = ZweiAmSteuer.World.ArenaBuilder.Props.Count;
            var here = new System.Numerics.Vector2(v.GlobalPosition.X, v.GlobalPosition.Z);
            m.ForceSupplyDrop(here + new System.Numerics.Vector2(15f, 0f), ZweiAmSteuer.Core.World.DepotKind.Barrels);
            var d0 = ZweiAmSteuer.Core.World.BeachLayout.Depots[0];
            ZweiAmSteuer.World.ArenaBuilder.Props.First(p => GodotObject.IsInstanceValid(p) && !p.IsBroken
                && new Vector2(p.GlobalPosition.X - d0.Pos.X, p.GlobalPosition.Z - d0.Pos.Y).Length() < 2f).Break(Vector3.Zero);
            _depotBefore = arena.DepotPresent(0);
            arena.RefillDepot(0);
        }
        if (t == 600)
        {
            var arena = m.GetChildren().OfType<ZweiAmSteuer.World.ArenaBuilder>().First();
            var added = ZweiAmSteuer.World.ArenaBuilder.Props.Skip(_propsBeforeSupply).ToList();
            _supplyOk = added.Count == 4 && added.All(p => GodotObject.IsInstanceValid(p) && p.Position.Y < 0.05f)
                        && _depotBefore == ZweiAmSteuer.Core.World.BeachLayout.Depots[0].Count - 1
                        && arena.DepotPresent(0) == ZweiAmSteuer.Core.World.BeachLayout.Depots[0].Count && m.Supply.MarkerVisible;
        }
        if (t == 550) m.Combat.AddSpecialCharge(1f); // Eiskugel (Sonderwaffe des Eiswagens) voll laden, der Schütze feuert bei 565
        if (t == 564) _iceBallOk = m.Combat.IceBallReady && m.Hud.SpecialChargeText.Contains("BEREIT");
        if (t == 566)
        {
            // Die Kugel fliegt noch: eine Gruppe an die Zielstelle stellen.
            _iceBallOk &= m.Combat.IceBallShots == 1;
            var target = m.Combat.LastIceBallTarget;
            for (int k = 0; k < 6; k++) m.Combat.Enemies.Spawn(target + new System.Numerics.Vector2(-1.5f + k * 0.6f, 0.5f));
        }
        if (t == 620)
        {
            GD.Print($"eiskugel: schuesse={m.Combat.IceBallShots} kills={m.Combat.Report.KillsBy(ZweiAmSteuer.Core.Combat.DamageSource.IceBall)} anzeige='{m.Hud.SpecialChargeText}'");
            _iceBallOk &= m.Combat.Report.KillsBy(ZweiAmSteuer.Core.Combat.DamageSource.IceBall) > 0 && !m.Hud.SpecialChargeText.Contains("BEREIT");
        }
        if (t == 495) _grenadeOk = m.Special.Running == SpecialEffect.HolyGrenade && m.Combat.InvulnerableTime > 0f;
        if (t == 600)
        {
            var pos = new System.Numerics.Vector2(v.GlobalPosition.X, v.GlobalPosition.Z);
            m.Director.SkipAhead(170f, pos, m.RunRng, m.Combat.ArenaHalfExtent); // Lieferstopp 1 öffnet bei 2:45
        }
        if (t == 605)
        {
            _driverBeforeStop = m.Seats.DriverPeer;
            v.Teleport(new Vector3(m.Director.ZonePos.X, 0.3f, m.Director.ZonePos.Y), 0f, 0f);
        }
        if (t == 606)
        {
            // Sebastian 06.12.2026: Überfahrene Wurfobjekte wandern auf einen freien Platz am Wagen.
            var fwd = -v.GlobalTransform.Basis.Z;
            var barrel = ZweiAmSteuer.World.BreakableProp.Create(ZweiAmSteuer.Core.World.CollisionTier.Light, new Vector3(0.8f, 1.1f, 0.8f), new Color(0.8f, 0.2f, 0.1f), cylinder: true, explosive: true);
            m.AddChild(barrel);
            barrel.GlobalPosition = (v.GlobalPosition + fwd * (v.Model.Speed * 0.15f + 2f)) with { Y = 0f };
            _loadedBefore = m.Hooks.LoadedByDriving;
        }
        if (t == 628) _driveLoadOk = m.Hooks.LoadedByDriving > _loadedBefore;
        if (t == 630)
        {
            // Sebastian 06.12.2026: Angehängtes hängt außen am Wagen und explodiert bei Feindkontakt.
            var barrel = ZweiAmSteuer.World.ArenaBuilder.Props
                .Where(p => GodotObject.IsInstanceValid(p) && !p.IsBroken && p.IsInGroup(ZweiAmSteuer.World.BreakableProp.HookableGroup))
                .OrderBy(p => (p.GlobalPosition - v.GlobalPosition).LengthSquared()).FirstOrDefault();
            _contactGrabbed = barrel != null && m.Hooks.GrabForTest(barrel);
        }
        if (t == 711) m.Hooks.ArmForTest();
        if ((t == 650 || t is >= 712 and <= 720) && _contactGrabbed)
        {
            var b = v.GlobalTransform.Basis;
            for (int k = 0; k < 3; k++)
            {
                var side = v.GlobalPosition + b.X * (k - 1) * 1.8f + b.Z * 2.8f;
                m.Combat.Enemies.Spawn(new System.Numerics.Vector2(side.X, side.Z));
                var left = v.GlobalPosition - b.X * 1.8f + b.Z * (k - 1) * 0.6f;
                m.Combat.Enemies.Spawn(new System.Numerics.Vector2(left.X, left.Z));
                var right = v.GlobalPosition + b.X * 1.8f + b.Z * (k - 1) * 0.6f;
                m.Combat.Enemies.Spawn(new System.Numerics.Vector2(right.X, right.Z));
            }
        }
        if (t == 670) _contactGraceOk = m.Hooks.ContactBlasts == 0; // Schonfrist: noch nicht scharf
        if (t == 740) GD.Print($"kontaktmine: am-wagen={m.Hooks.CarriedCount} gegner={m.Combat.Enemies.Count} gepackt={_contactGrabbed} schonfrist={_contactGraceOk} explosionen={m.Hooks.ContactBlasts}");
        if (t == 740) _contactOk = _contactGrabbed && _contactGraceOk && m.Hooks.ContactBlasts > 0;
        if (t == 700) _stopSwapOk = m.Director.Phase == StopPhase.Open && m.Director.SwappedThisStop && m.Seats.DriverPeer != _driverBeforeStop;
        if (t == 680)
        {
            // Phase 3: Boss vor das Fahrzeug, Flammenwaffel über Karten (Evolution) freischalten.
            m.Combat.SpawnBoss(1, m.VehicleSnapForTest());
            ref var crab = ref m.Combat.Enemies[m.Combat.Enemies.Count - 1];
            crab.Pos = new System.Numerics.Vector2(v.GlobalPosition.X + 11f, v.GlobalPosition.Z + 5f); // im Bild, für den Screenshot
            foreach (string id in new[] { "waffelrad_plus", "waffelrad_plus", "waffelrad_plus", "waffelrad_plus", "turbo_modul", "flammenwaffel" })
                m.Pool.Take(m.Pool.IndexOf(id), m.Combat.Stats);
        }
        if (t == 690)
        {
            // C-08: je ein neuer Gegnertyp in einer Reihe vor dem Fahrzeug, dazu ein Creme-Spritzer auf den Wagen.
            var here = new System.Numerics.Vector2(v.GlobalPosition.X, v.GlobalPosition.Z);
            var types = new[] { ZweiAmSteuer.Core.Combat.EnemyArchetype.Gull, ZweiAmSteuer.Core.Combat.EnemyArchetype.Crab,
                ZweiAmSteuer.Core.Combat.EnemyArchetype.Spitter, ZweiAmSteuer.Core.Combat.EnemyArchetype.Kamikaze,
                ZweiAmSteuer.Core.Combat.EnemyArchetype.Bucket, ZweiAmSteuer.Core.Combat.EnemyArchetype.Lifeguard,
                ZweiAmSteuer.Core.Combat.EnemyArchetype.Mole, ZweiAmSteuer.Core.Combat.EnemyArchetype.Jelly,
                ZweiAmSteuer.Core.Combat.EnemyArchetype.Octopus };
            for (int k = 0; k < types.Length; k++)
                m.Combat.Enemies.Spawn(here + new System.Numerics.Vector2(-12f + k * 4f, -30f), types[k]);
            m.Combat.Projectiles.Fire(new ZweiAmSteuer.Core.Combat.Projectile
            {
                Pos = here, Vel = new System.Numerics.Vector2(0f, 0.1f), Life = 1f, Radius = 0.45f, // direkt am Wagen: trifft im nächsten Tick
                Kind = ZweiAmSteuer.Core.Combat.ProjectileKind.Cream,
            });
        }
        if (t == 700)
        {
            int kinds = m.Combat.Enemies.Items.ToArray().Select(e => e.Type).Where(e => e >= ZweiAmSteuer.Core.Combat.EnemyArchetype.Gull).Distinct().Count();
            _varietyOk = kinds >= 8 && m.Combat.CreamHits > 0 && Loc.Has("ENEMY_MOLE_HINT") && Loc.Has("ENEMY_OCTOPUS_HINT") && m.Renderer.EnemyModelsLoaded == 10;
            GD.Print($"gegnertypen: arten={kinds} creme={m.Combat.CreamHits} text={Loc.Has("ENEMY_OCTOPUS_HINT")} modelle={m.Renderer.EnemyModelsLoaded}");
        }
        if (t == 750)
        {
            _bossOk = m.Combat.BossAlive && m.Renderer.GetChildren().Any(c => c.Name.ToString().StartsWith("Krabbe"));
            _ordersOk = m.Renderer.GetNode<Node3D>("Kunde0").Visible && m.Combat.Enemies.Items.ToArray().Any(e => e.Cap != ZweiAmSteuer.Core.Combat.IceFlavor.None);
            _flameOk = m.Combat.Hazards.Items.ToArray().Any(h => h.Kind == ZweiAmSteuer.Core.Combat.HazardKind.Fire);
        }
        if (t < End) return;

        var stat = new ModifiableStat(10f);
        stat.AddModifier(new StatModifier(StatModifierKind.PercentAdditive, 1f, "smoke"));
        bool coreOk = Mathf.IsEqualApprox(stat.Value, 20f);
        // GDD 15.1: fester 60-Hz-Takt. Godot-Standard, steht daher nicht in project.godot.
        bool tickOk = Engine.PhysicsTicksPerSecond == 60;

        var combat = Main.Combat;
        bool smashOk = v.PropsBroken > 0;
        bool ramOk = combat.TotalRamHits > 0;
        bool hookOk = Main.Hooks.Throws > 0;
        bool killOk = combat.Resources.Kills > 0 && combat.Resources.Xp + combat.Resources.Level > 1;
        bool cardsOk = Main.Pool.Count == 41; // 07.12.2026: +Pannendienst; 19.12.2026: +Überdruck-Ventil, +11 Kartenfamilien und Evolutionen
        string de = Loc.T("LANGUAGE");
        string before = TranslationServer.GetLocale();
        Loc.Toggle();
        string en = Loc.T("LANGUAGE");
        TranslationServer.SetLocale(before); // seit 08.12.2026 sieben Sprachen: Umschalten ist ein Kreis, nicht hin und her
        bool textOk = Loc.Loaded && de != en;
        bool timerOk = Main.Director.Time > 170f && Main.Director.TimeLeft < RunDirector.RunLength;
        string end = Main.EndTextForTest();
        // Endbildschirm nennt Build und Evolutionen (Flammenwaffel ist genommen).
        var lead = Main.Pool.LeadingFamily();
        string buildLine = Loc.F("REPORT_BUILD", lead == ZweiAmSteuer.Core.Cards.CardFamily.None ? "–" : Loc.T($"FAMILY_{(int)lead}"), Main.Pool.EvolutionsTaken());
        cardsOk &= Main.Pool.EvolutionsTaken() >= 1 && Main.EndTextForTest().Contains(buildLine);
        bool reportOk = combat.Report.TotalKills == combat.Resources.Kills && combat.Report.Swaps > 0 && combat.Report.TeamSpirit > 0
                        && end.Contains(combat.Report.TotalKills.ToString()) && !end.Contains('{');
        bool chefOk = Main.Chef.LineSeq > 0 && Main.ChefTextForTest().Length > 0 && !Main.ChefTextForTest().Contains('{');
        // Jeder Ton aus einer Datei, außer dem Leitmotiv und seinen Varianten: die kommen aus dem Code (Punkt 24, 19.12.2026).
        bool sfxOk = Main.Sounds.LoadedFiles == System.Enum.GetValues<ZweiAmSteuer.Run.SfxId>().Count(id => ZweiAmSteuer.Run.Sfx.MotifOf(id) == null);
        bool phase3 = _bossOk && _flameOk && _ordersOk && sfxOk && _beachOk && _varietyOk && _supplyOk && _iceBallOk;
        bool week3 = phase3 && cardsOk && _draftOpened && _teamSpiritOk && _grenadeOk && _stopSwapOk && textOk && timerOk && reportOk && chefOk;
        bool feelOk = Main.Renderer.TotalPops > 0;
        // Richtung A: drei Tagesaufträge, Kette und Punkte, Texte ohne offene Platzhalter, Rang im Endtext.
        bool shiftOk = Main.Shift.Goals[0] != ZweiAmSteuer.Core.Run.DailyGoal.None && Main.Shift.Score > 0
                       && Main.Hud.GoalsText.Length > 0 && !Main.Hud.GoalsText.Contains('{') && !Main.Hud.GoalsText.Contains("GOAL_");
        // Wagen als Unikat (07.12.2026): Anzeige folgt der Wertung; mit allen Trophäen und wenig HP alles sichtbar.
        var dressing = v.Dressing;
        bool dressSyncOk = dressing.Shown == Main.Shift.Trophies && end.Contains(Loc.T("REPORT_TROPHIES").Split(':')[0]);
        var all = ZweiAmSteuer.Core.Run.TruckTrophy.None;
        foreach (var tr in ZweiAmSteuer.Core.Run.ShiftScore.AllTrophies) all |= tr;
        dressing.Show(all, 3, 0.1f, 10f, 1.0 / 60.0);
        bool dressAllOk = dressing.Shown == all && dressing.StarsShown == 3 && dressing.SmokeOn && dressing.DentsOn && dressing.BumperLoose;
        dressing.Show(ZweiAmSteuer.Core.Run.TruckTrophy.None, 0, 1f, 0f, 1.0 / 60.0);
        bool dressCleanOk = !dressing.SmokeOn && !dressing.DentsOn && !dressing.BumperLoose && dressing.StarsShown == 0;
        bool trophyText = !Loc.T("TROPHY_32").StartsWith("TROPHY_");
        bool dressOk = dressSyncOk && dressAllOk && dressCleanOk && trophyText;
        // Firmenzentrale (Plan 5.5): Runde ist einmal gebucht, Endtext nennt das Trinkgeld; Testprofil wird nicht gespeichert.
        Main.EndTextForTest();
        bool metaOk = Main.Profile.Runs == 1 && Main.Profile.Tips == Main.Director.Tips && end.Contains(Loc.T("REPORT_TIPS").Split('+')[0].Trim());
        // Bimmel (Spielgefühl Maßnahme 5): Hupe bei t=490 hat die Melodie angestimmt, HUD-Zeile und Endtext ohne offene Platzhalter,
        // Chefin spricht mit Platzhalter-Stimme.
        bool chimeOk = combat.Report.Chimes >= 1 && Main.Hud.ChimeText.Length > 0 && !Main.Hud.ChimeText.Contains('{')
                       && !Main.Hud.ChimeText.StartsWith("HUD_") && end.Contains(Loc.T("REPORT_CHIME").Split(':')[0]) && Main.Sounds.VoicesPlayed > 0;
        bool ok = chimeOk && metaOk && dressOk && _driveLoadOk && _contactOk && feelOk && shiftOk && coreOk && tickOk && _turboOk && _jumpOk && _swapOk && _markersOk && _roleCardOk && _launchOk && _movedOk && smashOk && ramOk && killOk && hookOk && week3;
        string report = $"core={coreOk} takt60={tickOk} turbo={_turboOk} dachsprung={_jumpOk} tausch={_swapOk} rollenmarken={_markersOk} rollenkarte={_roleCardOk} " +
                        $"katapult={_launchOk} gefahren={_movedOk} zerlegt={v.PropsBroken} gerammt={combat.TotalRamHits} " +
                        $"haken-wurf={hookOk} erledigt={combat.Resources.Kills} level={combat.Resources.Level} hp={combat.Resources.Hp:0} gegner={combat.Enemies.Count} " +
                        $"karten={cardsOk} kartenwahl={_draftOpened} teamgeist={_teamSpiritOk} handgranate={_grenadeOk} lieferstopp-tausch={_stopSwapOk} " +
                        $"texte-de-en={textOk} timer={timerOk} endstatistik={reportOk} chefin={chefOk} boss={_bossOk} flammenwaffel={_flameOk} kunden={_ordersOk} sfx={sfxOk} strand={_beachOk} gegnertypen={_varietyOk} nachschub={_supplyOk} eiskugel={_iceBallOk} platzen={Main.Renderer.TotalPops} kontaktmine={_contactOk} drueberfahren={_driveLoadOk} wertung={Main.Shift.Score} kette={Main.Shift.BestChain} rammanteil={combat.Report.RamShare:P0} wagen-unikat={dressOk}({dressSyncOk},{dressAllOk},{dressCleanOk},{trophyText}) trophaeen={Main.Shift.TrophyCount} firmenzentrale={metaOk} bimmel={chimeOk}({combat.Report.Chimes},{combat.Report.ChimeServes},{Main.Sounds.VoicesPlayed}) funkdateien={Main.Sounds.VoiceFilesPlayed} ki-geraeusche={Main.Sounds.KiFilesLoaded}";
        if (ok) GD.Print($"SMOKE-TEST OK: {t} Physik-Frames. {report}");
        else GD.PrintErr($"SMOKE-TEST FEHLER: {report}");
        Main.GetTree().Quit(ok ? 0 : 1);
    }
}
