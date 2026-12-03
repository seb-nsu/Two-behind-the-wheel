using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Core.Cards;

namespace ZweiAmSteuer.Cards;

/// <summary>Lädt alle Karten aus <c>res://data/cards/</c> (auch im Export, dort heißen die Dateien <c>.tres.remap</c>).</summary>
public static class CardLibrary
{
    public const string Folder = "res://data/cards";

    public static List<CardDefinition> LoadAll()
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
