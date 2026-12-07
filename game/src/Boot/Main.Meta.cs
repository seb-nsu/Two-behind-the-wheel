using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Run;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Firmenzentrale, erste Stufe (Plan 5.5, GDD 11.4, 07.12.2026): Trinkgeld-Konto über Runden, Werkstatt im Hauptmenü,
/// Duo-Statistik und Trophäen-Vitrine. Online gelten die Werkstatt-Stufen des Hosts; jeder bucht das Trinkgeld der Runde
/// in sein eigenes Profil. Testläufe nutzen ein leeres Profil und speichern nichts.
/// </summary>
public partial class Main
{
    private static MetaProfile? s_profile;
    private bool _profileBooked;
    private string _profileLine = "";

    /// <summary>Profil dieses Rechners; Testskripte bekommen ein leeres, das nicht gespeichert wird.</summary>
    internal MetaProfile Profile => _script != null ? (_testProfile ??= new MetaProfile()) : (s_profile ??= ProfileStore.Load());
    private MetaProfile? _testProfile;

    /// <summary>Werkstatt-Stufen auf die Runde legen (Host und lokal, nach dem Aufbau des Kampfes).</summary>
    private void ApplyProfile()
    {
        Profile.Apply(_combat.Stats);
        _shift.WindowBonus = Profile.CoolingBonus;
        _combat.Resources.SetMaxHp(_combat.Stats[Core.Stats.StatId.MaxHp]);
    }

    /// <summary>Runde einmal ins Profil buchen und die Zeile für den Endbildschirm liefern.</summary>
    private string BookProfile(int points, char rank)
    {
        if (_profileBooked) return _profileLine;
        _profileBooked = true;
        var p = Profile;
        p.BookRun(new RunSummary(_seats.IsSolo, _director.Tips, _director.Delivered, _director.Final == FinalPhase.Delivered,
            _combat.Resources.IsWrecked, points, rank, _shift.Trophies, _combat.Report.Seconds));
        if (_script == null) ProfileStore.Save(p);
        string hint = AnyAffordable(p) ? " " + Loc.T("REPORT_TIPS_SHOP") : "";
        _profileLine = Loc.F("REPORT_TIPS", _director.Tips, p.Tips) + hint;
        return _profileLine;
    }

    private static bool AnyAffordable(MetaProfile p)
    {
        foreach (var u in MetaProfile.All) if (p.CanBuy(u)) return true;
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
}
