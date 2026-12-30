using System;
using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.World;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.Run;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Firmenzentrale, erste Stufe (Plan 5.5, GDD 11.4, 07.12.2026): Trinkgeld-Konto über Runden, Werkstatt im Hauptmenü,
/// Duo-Statistik und Trophäen-Vitrine. Online gelten die Werkstatt-Stufen des Hosts; jeder bucht das Trinkgeld der Runde
/// in sein eigenes Profil. Testläufe nutzen ein leeres Profil und speichern nichts.
/// Zweite Stufe (07.12.2026): Kartenpool (freischalten, Sperrliste), Biome per Lieferstopps, Duo-Statistik je Spieler und
/// als Bild (<see cref="DuoCard"/>). Online gilt der Kartenpool des Hosts, denn nur er zieht Karten.
/// </summary>
public partial class Main
{
    private static MetaProfile? s_profile;
    private bool _profileBooked;
    private string _profileLine = "";

    /// <summary>Profil dieses Rechners; Testskripte bekommen ein leeres, das nicht gespeichert wird.</summary>
    internal MetaProfile Profile => _script != null ? (_testProfile ??= new MetaProfile()) : (s_profile ??= ProfileStore.Load());
    private MetaProfile? _testProfile;

    /// <summary>Trinkgeld aus dem Rennmodus aufs Konto buchen; gibt den neuen Kontostand zurück.</summary>
    internal static int BookRaceTips(int tips)
    {
        var p = s_profile ??= ProfileStore.Load();
        p.EarnTips(tips);
        ProfileStore.Save(p);
        return p.Tips;
    }

    /// <summary>Werkstatt-Stufen auf die Runde legen (Host und lokal, nach dem Aufbau des Kampfes).</summary>
    private void ApplyProfile()
    {
        Profile.Apply(_combat.Stats);
        // Testläufe ziehen aus dem vollen Pool, damit ihre Abläufe nicht vom Freischalt-Stand abhängen.
        _pool.Exclude(_script != null ? Array.Empty<string>() : Profile.ExcludedCards());
        _shift.WindowBonus = Profile.CoolingBonus;
        _combat.Resources.SetMaxHp(_combat.Stats[Core.Stats.StatId.MaxHp]);
    }

    /// <summary>Runde einmal ins Profil buchen und die Zeile für den Endbildschirm liefern.</summary>
    private string BookProfile(int points, char rank)
    {
        if (_profileBooked) return _profileLine;
        _profileBooked = true;
        var p = Profile;
        bool wrecked = _combat.Resources.IsWrecked;
        int tips = TipsWithShiftBonus(); // Schichtzulage (Plan 7.3)
        p.BookRun(new RunSummary(_seats.IsSolo, tips, _director.Delivered, _director.Final == FinalPhase.Delivered,
            wrecked, points, rank, _shift.Trophies, _combat.Report.Seconds,
            _duoDrive[0], _duoDrive[1], wrecked ? _seats.DriverPeer : 0, _duoSwaps, ShiftRules.Level));
        if (_script == null) ProfileStore.Save(p);
        string hint = AnyAffordable(p) ? " " + Loc.T("REPORT_TIPS_SHOP") : "";
        _profileLine = Loc.F("REPORT_TIPS", tips, p.Tips) + ShiftReportText(p) + hint;
        return _profileLine;
    }

    private static bool AnyAffordable(MetaProfile p)
    {
        foreach (var u in MetaProfile.All) if (p.CanBuy(u)) return true;
        foreach (var k in p.LockedVehicles()) if (p.Tips >= MetaProfile.VehicleCost(k)) return true;
        return false;
    }

    private static string UpgradeKey(WorkshopUpgrade u) => u.ToString().ToUpperInvariant();

    /// <summary>Text eines Werkstatt-Eintrags: Name, Stufe, Wirkung, Preis der nächsten Stufe.</summary>
    private string WorkshopText(WorkshopUpgrade u)
    {
        var p = Profile;
        int level = p.Level(u);
        string effect = Loc.F($"WS_{UpgradeKey(u)}_EFFECT", UpgradeEffect(u, level));
        string next = p.NextCost(u) is { } cost
            ? Loc.F(p.Tips >= cost ? "WS_NEXT" : "WS_NEXT_TOO_EXPENSIVE", cost)
            : Loc.T("WS_MAX");
        return Loc.F("WS_ENTRY", Loc.T($"WS_{UpgradeKey(u)}"), level, MetaProfile.MaxLevel, effect, next);
    }

    private static string UpgradeEffect(WorkshopUpgrade u, int level) => u switch
    {
        WorkshopUpgrade.Bumper => ((int)(level * MetaProfile.HpPerLevel)).ToString(),
        WorkshopUpgrade.Engine => ((int)(level * MetaProfile.FuelSavingPerLevel * 100f + 0.5f)).ToString(),
        WorkshopUpgrade.Cooler => (level * MetaProfile.CoolingPerLevel).ToString("0"),
        _ => ((int)(level * MetaProfile.MagnetPerLevel * 100f + 0.5f)).ToString(),
    };

    private string WorkshopHeaderText()
    {
        var p = Profile;
        return Loc.F("WS_HEADER", p.Tips, p.RunsDuo, p.RunsSolo, p.Stops, p.FinalDeliveries, p.TrophiesEverCount, ShiftScore.AllTrophies.Length);
    }

    /// <summary>Werkstatt-Eintrag im Menü gewählt: kaufen, speichern, Ton.</summary>
    private void BuyUpgrade(string id)
    {
        foreach (var u in MetaProfile.All)
        {
            if (id != MainMenu.WorkshopPrefix + u.ToString().ToLowerInvariant()) continue;
            if (Profile.TryBuy(u))
            {
                if (_script == null) ProfileStore.Save(Profile);
                _sfx.Play(SfxId.LevelUp);
            }
            else _sfx.Play(SfxId.Missed);
            return;
        }
    }

    private static WorkshopUpgrade? UpgradeFromId(string id)
    {
        foreach (var u in MetaProfile.All)
            if (id == MainMenu.WorkshopPrefix + u.ToString().ToLowerInvariant()) return u;
        return null;
    }

    // ---------- Duo-Statistik der Runde ----------

    private readonly float[] _duoDrive = new float[2];
    private int _duoSwaps;
    private int _duoLastDriver;

    /// <summary>Wer wie lange fährt und wie oft getauscht wird; nur in der Runde zu zweit, nicht im Hof (Host, lokal, Gast).</summary>
    private void TrackDuo(float dt)
    {
        if (_seats.IsSolo || _director.Hof.Active || _combat.Resources.IsWrecked || _director.Finished) return;
        int driver = _seats.DriverPeer;
        if (driver is < 1 or > 2) return;
        if (_duoLastDriver != 0 && driver != _duoLastDriver) _duoSwaps++;
        _duoLastDriver = driver;
        _duoDrive[driver - 1] += dt;
    }

    // ---------- Kartenpool ----------

    /// <summary>Karten der Kartenpool-Seite: alles außer Evolutionen (die kommen von selbst), gesperrte zuerst.</summary>
    private List<string> PoolCardIds()
    {
        var locked = new List<string>();
        var rest = new List<string>();
        foreach (var c in _pool.Cards)
        {
            if (c.Kind == CardKind.Evolution) continue;
            (MetaProfile.IsLockedAtStart(c.Id) ? locked : rest).Add(c.Id);
        }
        locked.AddRange(rest);
        return locked;
    }

    private string CardsHeaderText() =>
        Loc.F("CARDS_HEADER", Profile.Tips, Profile.BannedCount, MetaProfile.MaxBanned);

    private string PoolCardText(string id)
    {
        int i = _pool.IndexOf(id);
        string name = i >= 0 ? Loc.T(_pool[i].NameKey) : id;
        string kind = i >= 0 ? Loc.T($"KIND_{(int)_pool[i].Kind}") : "";
        string state = Profile.CardState(id) switch
        {
            PoolCardState.Locked => Loc.F(Profile.Tips >= MetaProfile.CardUnlockCost ? "CARDS_LOCKED" : "CARDS_LOCKED_TOO_EXPENSIVE", MetaProfile.CardUnlockCost),
            PoolCardState.Banned => Loc.T("CARDS_BANNED"),
            _ => Loc.T("CARDS_IN_POOL"),
        };
        return Loc.F("CARDS_ENTRY", name, kind, state);
    }

    /// <summary>Kartenpool-Eintrag gewählt: gesperrte Karte kaufen, sonst auf die Sperrliste oder zurück in den Pool.</summary>
    private void ChoosePoolCard(string id)
    {
        bool ok = Profile.CardState(id) == PoolCardState.Locked ? Profile.TryUnlockCard(id) : Profile.ToggleBan(id);
        if (ok && _script == null) ProfileStore.Save(Profile);
        _sfx.Play(ok ? SfxId.CardLock : SfxId.Missed);
    }

    // ---------- Fuhrpark (08.12.2026) ----------

    /// <summary>Wagen-Eintrag der Schicht-Seite: gewählter Wagen, dahinter die gesperrten mit Preis.</summary>
    private string VehicleMenuText()
    {
        string text = Loc.F("MENU_VEHICLE", Loc.T(ZweiAmSteuer.Core.Vehicle.Vehicles.NameKey(NetSession.Vehicle)));
        foreach (var k in Profile.LockedVehicles())
            text += " · " + Loc.F("MENU_VEHICLE_LOCKED", Loc.T(ZweiAmSteuer.Core.Vehicle.Vehicles.NameKey(k)), MetaProfile.VehicleCost(k));
        return text;
    }

    private static ZweiAmSteuer.Core.Vehicle.VehicleKind? FleetVehicle(string slug)
    {
        foreach (var k in ZweiAmSteuer.Core.Vehicle.Vehicles.Playable)
            if (ZweiAmSteuer.Core.Vehicle.Vehicles.Slug(k) == slug) return k;
        return null;
    }

    /// <summary>Fuhrpark-Eintrag der Firmenzentrale: Name und Preis oder „im Fuhrpark“.</summary>
    private string FleetText(string slug)
    {
        if (FleetVehicle(slug) is not { } k) return slug;
        string name = Loc.T(ZweiAmSteuer.Core.Vehicle.Vehicles.NameKey(k));
        if (Profile.IsVehicleUnlocked(k)) return Loc.F("FLEET_OWNED", name);
        int cost = MetaProfile.VehicleCost(k);
        return Loc.F(Profile.Tips >= cost ? "FLEET_LOCKED" : "FLEET_LOCKED_TOO_EXPENSIVE", name, cost);
    }

    /// <summary>Fuhrpark-Eintrag gewählt: Wagen kaufen, speichern, Ton.</summary>
    private void BuyVehicle(string slug)
    {
        if (FleetVehicle(slug) is { } k && Profile.TryUnlockVehicle(k))
        {
            if (_script == null) ProfileStore.Save(Profile);
            _sfx.Play(SfxId.LevelUp);
            LastBoughtVehicle = k;
        }
        else _sfx.Play(SfxId.Missed);
    }

    /// <summary>Zuletzt im Fuhrpark gekaufter Wagen (Tests).</summary>
    internal ZweiAmSteuer.Core.Vehicle.VehicleKind? LastBoughtVehicle { get; private set; }

    // ---------- Biome ----------

    private string BiomeMenuText()
    {
        string text = Loc.F("MENU_BIOME", Loc.T(Biomes.NameKey(NetSession.Biome)));
        // Nur das nächste gesperrte Biom nennen: alle zusammen passten in keiner Sprache auf den Knopf (Texte-Test, 08.12.2026).
        foreach (var b in Biomes.Playable)
            if (!Profile.IsBiomeUnlocked(b))
                return text + " · " + Loc.F("MENU_BIOME_LOCKED", Loc.T(Biomes.NameKey(b)), MetaProfile.StopsToUnlock(b), Profile.StopsMissing(b));
        return text;
    }

    // ---------- Duo-Bild ----------

    private string? _duoImageText;

    /// <summary>Duo-Statistik als PNG nach <c>user://bilder/</c> speichern und den Ordner zeigen (ohne Fenster nicht möglich).</summary>
    private async void SaveDuoImage()
    {
        _duoImageText = Loc.T("MENU_HQ_DUO_IMAGE_BUSY");
        _menu?.Refresh();
        string? path = await DuoCard.Save(this, DuoCardLines(), Loc.T("DUO_TITLE"));
        if (!IsInsideTree()) return;
        _duoImageText = path != null ? Loc.F("MENU_HQ_DUO_IMAGE_SAVED", ProjectSettings.GlobalizePath(path)) : Loc.T("MENU_HQ_DUO_IMAGE_FAILED");
        LastDuoImage = path;
        if (path != null && _script == null) OS.ShellShowInFileManager(ProjectSettings.GlobalizePath(path));
        _menu?.Refresh();
    }

    /// <summary>Pfad des zuletzt gespeicherten Duo-Bilds (für Tests), null wenn keins.</summary>
    internal string? LastDuoImage { get; private set; }

    /// <summary>Zeilen des Duo-Bilds, in der eingestellten Sprache.</summary>
    internal string[] DuoCardLines()
    {
        var p = Profile;
        int share = p.DriveSharePercent();
        int duoMinutes = (int)((p.DriveSeconds(0) + p.DriveSeconds(1)) / 60f);
        var trophies = new List<string>();
        foreach (var t in ShiftScore.AllTrophies)
            if ((p.TrophiesEver & t) != 0) trophies.Add(TrophyName(t));
        return new[]
        {
            Loc.F("DUO_RUNS", p.RunsDuo, duoMinutes, p.BestDuo),
            Loc.F("DUO_DELIVERIES", p.Stops, p.FinalDeliveries),
            Loc.F("DUO_DRIVE", share, 100 - share, DuoCard.Bar(share)),
            // Gemeinsame Zahl statt Wracks je Fahrer (KI-Gutachten 18.12.2026, Punkt 19: keine Schuld beim Fahrer).
            Loc.F("DUO_WRECKS", p.DriverWrecks(0) + p.DriverWrecks(1), p.Swaps),
            Loc.F("DUO_TROPHIES", p.TrophiesEverCount, ShiftScore.AllTrophies.Length,
                trophies.Count > 0 ? Loc.List(trophies) : Loc.T("DUO_TROPHIES_NONE")),
        };
    }
}
