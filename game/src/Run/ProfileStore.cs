using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Core.Run;

namespace ZweiAmSteuer.Run;

/// <summary>Firmenzentrale (Plan 5.5): Profil in <c>user://profil.cfg</c> laden und speichern. Steam Cloud folgt mit 5.6.</summary>
public static class ProfileStore
{
    private const string Path = "user://profil.cfg";
    private const string Section = "firmenzentrale";

    public static MetaProfile Load()
    {
        var cfg = new ConfigFile();
        if (cfg.Load(Path) != Error.Ok || !cfg.HasSection(Section)) return new MetaProfile();
        var values = new Dictionary<string, int>();
        foreach (string key in cfg.GetSectionKeys(Section))
            values[key] = cfg.GetValue(Section, key, 0).AsInt32();
        return MetaProfile.FromValues(values);
    }

    public static void Save(MetaProfile p)
    {
        var cfg = new ConfigFile();
        foreach (var (key, value) in p.ToValues()) cfg.SetValue(Section, key, value);
        cfg.Save(Path);
    }
}
