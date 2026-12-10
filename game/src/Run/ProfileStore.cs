using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Core.Run;

namespace ZweiAmSteuer.Run;

/// <summary>Firmenzentrale (Plan 5.5): Profil in <c>user://profil.cfg</c> laden und speichern. Steam Cloud folgt mit 5.6.</summary>
public static class ProfileStore
{
    private const string Path = "user://profil.cfg";
    private const string Section = "firmenzentrale";
    private const string KeyUnlocked = "karten_frei";
    private const string KeyBanned = "karten_raus";

    public static MetaProfile Load()
    {
        var cfg = new ConfigFile();
        if (cfg.Load(Path) != Error.Ok || !cfg.HasSection(Section)) return new MetaProfile();
        var values = new Dictionary<string, int>();
        foreach (string key in cfg.GetSectionKeys(Section))
        {
            if (key is KeyUnlocked or KeyBanned) continue;
            values[key] = cfg.GetValue(Section, key, 0).AsInt32();
        }
        var p = MetaProfile.FromValues(values);
        p.ReadCardLists(cfg.GetValue(Section, KeyUnlocked, "").AsString(), cfg.GetValue(Section, KeyBanned, "").AsString());
        return p;
    }

    public static void Save(MetaProfile p)
    {
        // Friend's Pass (Plan 4.1): kein eigener Fortschritt.
        if (!Boot.BuildInfo.SavesProgress) return;
        var cfg = new ConfigFile();
        foreach (var (key, value) in p.ToValues()) cfg.SetValue(Section, key, value);
        var (unlocked, banned) = p.CardLists();
        cfg.SetValue(Section, KeyUnlocked, unlocked);
        cfg.SetValue(Section, KeyBanned, banned);
        cfg.Save(Path);
    }
}
