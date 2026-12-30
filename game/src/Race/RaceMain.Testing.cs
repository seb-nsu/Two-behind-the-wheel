using System.Collections.Generic;
using System.Linq;
using Godot;
using ZweiAmSteuer.Core.Race;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Race;

/// <summary>
/// Testlauf (<c>--renn-test</c>, dazu <c>--zu-zweit</c>, <c>--zwei-wagen</c>, <c>--grosser-preis</c>) und Bilder
/// (<c>--renn-bilder=ordner</c>, braucht ein Fenster). In beiden fährt der Computer alle Wagen.
/// </summary>
public partial class RaceMain
{
    private bool _test;
    private int _stepsPerFrame = 1;
    private int _testHits, _testItems, _testSpecials, _testShortcuts, _testShots, _testShotHits, _testRaces;
    private string? _shotDir;
    private int _shotFrame;
    private int _shotIndex;
    private int _selectShot;
    private int _overviewFrames;
    private static readonly float[] ShotTimes = { 0.5f, 9f, 24f, 41f, 63f };

    private void ReadTestArgs(string[] args)
    {
        _test = args.Contains("--renn-test");
        _netTest = args.Any(a => a.StartsWith("--renn-netz"));
        _texte = _test && args.Contains("--texte");
        if (args.FirstOrDefault(a => a.StartsWith("--renn-bilder")) is { } b)
        {
            _shotDir = ProjectSettings.GlobalizePath(b.Contains('=') ? b[(b.IndexOf('=') + 1)..] : "user://renn-bilder");
            DirAccess.MakeDirRecursiveAbsolute(_shotDir);
            _test = false;
            _stepsPerFrame = 2;
        }
        if (_test || _netTest || _shotDir != null)
        {
            Loc.Init(args.FirstOrDefault(a => a.StartsWith("--lang="))?.Substring("--lang=".Length) ?? "de");
            s_party = args.Contains("--zu-zweit") ? RaceParty.SharedCar : args.Contains("--zwei-wagen") ? RaceParty.TwoCars : RaceParty.Solo;
            s_cup = args.Contains("--grosser-preis");
        }
        if (_test) _stepsPerFrame = 8;
        // --wagen=0…5 und --strecke=NAME (z. B. Harbour, WeddingAvenue) für Spieltest und Bilder.
        if (args.FirstOrDefault(a => a.StartsWith("--wagen=")) is { } w && int.TryParse(w["--wagen=".Length..], out int id) && id is >= 0 and < Cars)
            s_carA = (RaceVehicleId)id;
        s_carB = Skip(s_carB, s_carA, 1);
        if (args.FirstOrDefault(a => a.StartsWith("--strecke=")) is { } tr && System.Enum.TryParse<RaceTrackId>(tr["--strecke=".Length..], true, out var tid) && RaceTracks.IsPlayable(tid))
            s_track = tid;
    }

    private void CountForTest(RaceEvent e)
    {
        switch (e.Kind)
        {
            case RaceEventKind.ItemUsed: _testItems++; break;
            case RaceEventKind.Hit: _testHits++; break;
            case RaceEventKind.SpecialFired: _testSpecials++; break;
            case RaceEventKind.Shortcut: _testShortcuts++; break;
            case RaceEventKind.ShotFired: _testShots++; break;
            case RaceEventKind.ShotHit: _testShotHits++; break;
        }
    }

    private void TestCheck(RaceSimulation sim)
    {
        if (_screen != Screen.Results) return;
        _testRaces++;
        var errors = new List<string>();
        var missing = TextKeys().Where(k => !Loc.Has(k)).ToList();
        if (missing.Count > 0) errors.Add("Texte fehlen: " + string.Join(", ", missing));
        if (_cars.Count != Cars) errors.Add($"{_cars.Count} Wagen statt {Cars}");
        if (!sim.Racers.All(r => r.Finished)) errors.Add("nicht alle im Ziel");
        if (_testItems == 0) errors.Add("keine Sonderkarte benutzt");
        if (_testHits == 0) errors.Add("keine Treffer");
        if (sim.Track.Shortcuts.Count > 0 && _testShortcuts == 0) errors.Add("niemand hat eine Abkürzung genommen");
        if (_views.Count != (_party == RaceParty.TwoCars ? 2 : 1)) errors.Add($"{_views.Count} Bilder");
        if (_views.Any(v => !sim.Racers[v.Car].IsHuman)) errors.Add("Bild zeigt keinen Spielerwagen");
        if (Shared && (_testShots < 50 || _testShotHits < 5)) errors.Add($"nur {_testShots} Schüsse, {_testShotHits} Treffer");
        if (!Shared && _testShots > 0) errors.Add("Schüsse ohne Schützen");
        if (_cup != null)
        {
            int sum = Enumerable.Range(0, Cars).Sum(_cup.TotalOf);
            if (_cup.Done != _testRaces || sum != _testRaces * GrandPrix.Points.Sum()) errors.Add($"Großer Preis: {_cup.Done} Rennen, {sum} Punkte nach {_testRaces}");
            // Zwei Rennen reichen für den Ablauf; die Punkteregeln prüfen die Kern-Tests.
            if (errors.Count == 0 && _testRaces < 2) { var was = sim.Track.Id; StartRace(); if (_sim!.Track.Id == was) errors.Add("zweites Rennen auf derselben Strecke"); else return; }
        }
        string summary = $"Besetzung {_party}, Wagen {Loc.T(sim.Racers[0].Spec.NameKey)}, Platz {sim.Racers[0].Place}, Zeit {RaceHud.FormatTime(sim.Racers[0].FinishTime)}, " +
                         $"Karten {_testItems}, Treffer {_testHits}, Sonderwaffen {_testSpecials}, Abkürzungen {_testShortcuts}, Schüsse {_testShots}/{_testShotHits}, Rennen {_testRaces}, Strecke {sim.Track.Id}";
        _test = false;
        if (errors.Count == 0 && _texte) { StartTextSweep(summary); return; }
        if (errors.Count == 0) GD.Print("RENN-TEST OK: " + summary);
        else GD.PrintErr("RENN-TEST FEHLER: " + string.Join("; ", errors) + " (" + summary + ")");
        GetTree().Quit(errors.Count == 0 ? 0 : 1);
    }

    // ---------- Bilder ----------

    private void SaveShot(string name) => GetViewport().GetTexture().GetImage().SavePng($"{_shotDir}/{_shotIndex++:00}_{name}.png");

    /// <summary>
    /// Gerechnet wird nur kurz vor einer Aufnahme ein Bild: Ohne Grafikkarte kostet jedes gezeichnete Bild ein
    /// Vielfaches des Rennens, und dazwischen sieht sie niemand.
    /// </summary>
    private void Shots()
    {
        _shotFrame++;
        if (_screen == Screen.Select)
        {
            if (_shotFrame == 15) SaveShot("auswahl");
            if (_shotFrame == 16) { _row = RaceRow.CarA; ChangeRow(1); if (_party == RaceParty.TwoCars) _row = RaceRow.CarB; RefreshSelect(); }
            if (_shotFrame == 30) { SaveShot("auswahl2"); _selectShot = _shotIndex; ChangeRow(-1); StartRace(); }
            return;
        }
        if (_sim == null) return;
        int race = _shotIndex - _selectShot;
        if (race < ShotTimes.Length)
        {
            float due = ShotTimes[race];
            Render(_sim.Time > due - 0.25f || _sim.Phase == RacePhase.Countdown && due < 1f);
            if (_sim.Time >= due && _screen == Screen.Race) SaveShot($"rennen_{_sim.Time:00}s");
            return;
        }
        if (_shortShots) { FinishShots(); return; }
        if (SpotShots()) return;
        Render(true);
        // Zum Schluss die ganze Strecke von schräg oben.
        if (_overviewFrames == 0)
        {
            var t = _sim.Track;
            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            for (int i = 0; i < t.SampleCount; i++)
            {
                var p = t.Sample(i);
                minX = Mathf.Min(minX, p.X); maxX = Mathf.Max(maxX, p.X); minZ = Mathf.Min(minZ, p.Y); maxZ = Mathf.Max(maxZ, p.Y);
            }
            var c = new Vector3((minX + maxX) / 2f, 0f, (minZ + maxZ) / 2f);
            float size = Mathf.Max(maxX - minX, maxZ - minZ);
            var cam = _views[0].Camera;
            cam.Fov = 60f;
            cam.Position = c + new Vector3(0f, size * 0.6f, size * 0.55f);
            cam.LookAt(c, Vector3.Up);
            _env.FogEnabled = false;
            _paused = true;
            foreach (var v in _views) v.Hud.Visible = false;
        }
        if (++_overviewFrames < 8) return;
        SaveShot("uebersicht");
        _overviewFrames = 0;
        FinishShots();
    }

    /// <summary>Mit zwei Wagen nur die Rennbilder und das Ergebnis, die Strecke zeigen schon die anderen Läufe.</summary>
    private bool _shortShots => _views.Count > 1 || Shared;
    private int _resultFrames;

    /// <summary>Letztes Bild: Ergebnis mit Pausentafel davor.</summary>
    private void FinishShots()
    {
        Render(true);
        if (_resultFrames == 0) { _paused = true; _env.FogEnabled = true; SetPause(true); }
        if (++_resultFrames == 6) { SaveShot("pause"); _cup?.Add(_sim!.Order.Select(r => r.Index).ToArray()); _outcome = new RaceOutcome(20, 345, true, true); ShowResults(); }
        if (_resultFrames < 14) return;
        SaveShot("ergebnis");
        GetTree().Quit();
        _shotDir = null;
    }

    private static void Render(bool on)
    {
        if (RenderingServer.RenderLoopEnabled != on) RenderingServer.RenderLoopEnabled = on;
    }

    // Bilder der Bauwerke und Streckendinge (Brücke, Tunnel, Schanze, Klappbrücke …): Wagen davor setzen und durchfahren lassen.
    private List<(string Name, float S, bool WaitBridge)>? _spots;
    private int _spot;
    private float _spotStart = -1f;

    private bool SpotShots()
    {
        var t = _sim!.Track;
        if (_spots == null)
        {
            _spots = new();
            foreach (var st in t.Structures)
                _spots.Add((st.Kind == TrackStructureKind.Bridge ? "bruecke" : "tunnel", st.From * t.Length - 30f, false));
            foreach (var o in _sim.Objects)
            {
                if (_spots.Exists(x => x.Name == o.Kind.ToString().ToLowerInvariant())) continue;
                if (o.Kind is TrackFeatureKind.Ramp or TrackFeatureKind.Bumper or TrackFeatureKind.Geyser or TrackFeatureKind.Sweeper or TrackFeatureKind.Drawbridge)
                    _spots.Add((o.Kind.ToString().ToLowerInvariant(), o.S - (o.Kind == TrackFeatureKind.Drawbridge ? 62f : 26f), o.Kind == TrackFeatureKind.Drawbridge));
            }
        }
        if (_spot >= _spots.Count) return false;
        var (name, s, wait) = _spots[_spot];
        if (_spotStart < 0f)
        {
            if (wait)
            {
                // Klappbrücke: warten, bis sie sich gerade hebt.
                bool rising = false;
                foreach (var o in _sim.Objects) if (o.Kind == TrackFeatureKind.Drawbridge && o.Warning > 0f) rising = true;
                if (!rising) return true;
            }
            _sim.Teleport(0, s, name == "ramp" ? NearestRampLateral(s + 26f) : 0f);
            _sim.Racers[0].Model.Velocity = _sim.Racers[0].Forward * 24f;
            _spotStart = _sim.Time;
            SyncViews(0f, snap: true);
            return true;
        }
        float due = name is "tunnel" ? 2.2f : name is "bruecke" or "drawbridge" ? 2.4f : 1.15f;
        Render(_sim.Time - _spotStart > due - 0.2f);
        if (_sim.Time - _spotStart < due) return true;
        var me = _sim.Racers[0];
        GD.Print($"Bild {name}: S {me.S:0} m, seitlich {me.Lateral:0.0}, Höhe {me.Height:0.0} m, Luft {me.Airborne}, Tempo {me.Model.Speed:0}");
        SaveShot(name);
        _spot++;
        _spotStart = -1f;
        return true;
    }

    private float NearestRampLateral(float s)
    {
        foreach (var o in _sim!.Objects)
            if (o.Kind == TrackFeatureKind.Ramp && Mathf.Abs(_sim.Track.Delta(o.S, s)) < 2f) return o.Lateral;
        return 0f;
    }

    /// <summary>Alle Textschlüssel des Rennmodus (für den Test und <c>TextTests</c>).</summary>
    public static IEnumerable<string> TextKeys()
    {
        foreach (var v in RaceVehicles.All)
        {
            yield return v.NameKey;
            yield return v.PerkKey;
            yield return v.PerkKey + "_TEXT";
            yield return v.SpecialKey;
            yield return v.SpecialKey + "_TEXT";
            yield return "RACE_FEEL_" + v.Key;
        }
        foreach (var it in System.Enum.GetValues<RaceItem>())
            if (it != RaceItem.None) yield return ItemRoulette.NameKey(it);
        foreach (var t in System.Enum.GetValues<RaceTrackId>()) yield return RaceTracks.NameKey(t);
        foreach (var t in RaceTracks.Playable)
        {
            yield return RaceTracks.NameKey(t) + "_TEXT";
            foreach (var sc in RaceTracks.Create(t).Shortcuts) yield return "RACE_SHORTCUT_" + sc.Key;
        }
        foreach (var p in System.Enum.GetNames<RaceParty>())
        {
            yield return "RACE_PARTY_" + p.ToUpperInvariant();
            yield return "RACE_SEATS_" + p.ToUpperInvariant();
        }
        foreach (var h in System.Enum.GetValues<RaceHit>()) yield return "RACE_HIT_" + h.ToString().ToUpperInvariant();
        foreach (var k in new[]
                 {
                     "RACE_GO", "RACE_LAP", "RACE_ITEM_EMPTY", "RACE_SPECIAL_READY", "RACE_HELP_SOLO", "RACE_HELP_DUO", "RACE_HELP_DRIVER", "RACE_HELP_GUNNER",
                     "RACE_SELECT_TITLE", "RACE_HOME_HERE", "RACE_LABEL_PERK", "RACE_LABEL_SPECIAL",
                     "RACE_LABEL_HOME", "RACE_HOME_OPEN", "RACE_SELECT_KEYS",
                     "RACE_TAG_YOU", "RACE_TAG_YOU_TWO", "RACE_RESULT_TITLE", "RACE_RESULT_KEYS_CUP", "RACE_PAUSE_ONLINE", "RACE_TAG_PARTNER", "RACE_RESULT_KEYS", "RACE_PAUSE",
                     "RACE_START_BOOST", "RACE_STALLED", "RACE_TICKET_FOR", "RACE_YOU_HIT", "RACE_BLOCKED", "RACE_FINAL_LAP",
                     "RACE_FINISHED", "RACE_PERK_MOWER_FULL", "MENU_RACE",
                     "RACE_TRICK", "RACE_TRICK_LANDED", "RACE_LAUNCHED", "RACE_BOUNCE", "RACE_SPLASH", "RACE_BRIDGE_OPENING",
                     "RACE_ROW_MODE", "RACE_ROW_PARTY", "RACE_ROW_TRACK", "RACE_ROW_FIRST_TRACK", "RACE_ROW_CAR", "RACE_ROW_CAR_A", "RACE_ROW_CAR_B",
                     "RACE_ROW_START", "RACE_ROW_HOST", "RACE_MODE_SINGLE", "RACE_MODE_CUP", "RACE_NEEDS_DEVICE", "RACE_ONLINE_CANCEL",
                     "RACE_NO_RECORD", "RACE_RECORD_RACE", "RACE_RECORD_LAP", "RACE_CUPS", "RACE_RELOAD", "RACE_WRONG_WAY", "RACE_TRAP_SHOT",
                     "RACE_COL_TIME", "RACE_COL_LAP", "RACE_COL_POINTS", "RACE_COL_TOTAL", "RACE_CUP_RACE", "RACE_CUP_NEXT", "RACE_CUP_WON",
                     "RACE_CUP_PLACE", "RACE_NEW_RECORD", "RACE_NEW_LAP_RECORD", "RACE_TIPS",
                 })
            yield return k;
    }
}
