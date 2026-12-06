using System.Collections.Generic;
using System.Linq;
using Godot;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Run;

/// <summary>Lokale Bestenliste, getrennt nach Solo und Duo (GDD 12: eigene Bestenliste für Solo). Fünf Plätze je Modus.</summary>
public static class Highscores
{
    private const string Path = "user://bestenliste.cfg";
    private const int Places = 5;

    /// <summary>Trägt den Lauf ein und gibt die Zeile für den Endbildschirm zurück.</summary>
    public static string Record(bool solo, int points, char rank, bool save)
    {
        string section = solo ? "solo" : "duo";
        var cfg = new ConfigFile();
        cfg.Load(Path); // fehlt die Datei, bleibt die Liste leer
        var list = ((int[])cfg.GetValue(section, "punkte", System.Array.Empty<int>())).ToList();
        bool record = list.Count == 0 || points > list.Max();
        list.Add(points);
        list = list.OrderByDescending(p => p).Take(Places).ToList();
        if (save)
        {
            cfg.SetValue(section, "punkte", list.ToArray());
            cfg.Save(Path);
        }
        string mode = Loc.T(solo ? "MODE_SOLO" : "MODE_DUO");
        string line = Loc.F("REPORT_BEST", mode, string.Join(" · ", list.Select(p => p.ToString("N0"))));
        return record && points > 0 ? Loc.T("REPORT_NEW_BEST") + " " + line : line;
    }
}
