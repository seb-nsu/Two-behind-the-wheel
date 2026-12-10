using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Core.Cards;

namespace ZweiAmSteuer.Cards;

/// <summary>
/// Lädt alle Karten aus <c>res://data/cards/</c> (auch im Export, dort heißen die Dateien <c>.tres.remap</c>).
/// Nur einmal je Programmstart: Ein zweites <c>GD.Load</c> beim Neustart einer Runde (Online-Gast im Zombiemeister)
/// lieferte unter Windows eine schon freigegebene Karte und brachte den Finalizer zum Absturz (10.12.2026).
/// </summary>
public static class CardLibrary
{
    public const string Folder = "res://data/cards";

    private static CardDefinition[]? s_cache;

    /// <summary>Alle Karten als neue Liste; die Definitionen selbst sind unveränderliche Records.</summary>
    public static List<CardDefinition> LoadAll() => new(s_cache ??= LoadFromDisk().ToArray());

    private static List<CardDefinition> LoadFromDisk()
    {
        var list = new List<CardDefinition>();
        foreach (string file in DirAccess.GetFilesAt(Folder))
        {
            string name = file.EndsWith(".remap") ? file[..^".remap".Length] : file;
            if (!name.EndsWith(".tres")) continue;
            var res = GD.Load<CardResource>($"{Folder}/{name}");
            if (res == null) { GD.PushWarning($"Karte {name} nicht lesbar"); continue; }
            list.Add(res.ToCore());
        }
        return list;
    }
}
