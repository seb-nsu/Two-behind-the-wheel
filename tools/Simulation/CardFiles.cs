using System.Globalization;
using System.Text.RegularExpressions;
using ZweiAmSteuer.Core.Cards;

namespace ZweiAmSteuer.Sim;

/// <summary>Liest die Karten direkt aus <c>game/data/cards/*.tres</c> (ohne Godot).</summary>
public static class CardFiles
{
    public static List<CardDefinition> Load(string folder)
    {
        var list = new List<CardDefinition>();
        foreach (var file in Directory.GetFiles(folder, "*.tres").OrderBy(f => f, StringComparer.Ordinal))
        {
            var kv = File.ReadAllLines(file)
                .Select(l => l.Split(" = ", 2))
                .Where(p => p.Length == 2)
                .ToDictionary(p => p[0].Trim(), p => p[1].Trim());
            list.Add(new CardDefinition
            {
                Id = Unquote(kv["Id"]),
                Kind = (CardKind)int.Parse(kv["Kind"], CultureInfo.InvariantCulture),
                Effects = Strings(kv.GetValueOrDefault("Effects")).Select(CardEffect.Parse).ToArray(),
                Special = (SpecialEffect)int.Parse(kv.GetValueOrDefault("Special", "0"), CultureInfo.InvariantCulture),
                MaxStacks = int.Parse(kv.GetValueOrDefault("MaxStacks", "1"), CultureInfo.InvariantCulture),
                Weight = float.Parse(kv.GetValueOrDefault("Weight", "1"), CultureInfo.InvariantCulture),
                Requires = Strings(kv.GetValueOrDefault("Requires")).ToArray(),
                Family = (CardFamily)int.Parse(kv.GetValueOrDefault("Family", "0"), CultureInfo.InvariantCulture),
                NeedsChime = kv.GetValueOrDefault("NeedsChime") == "true",
            });
        }
        return list;
    }

    private static string Unquote(string s) => s.Trim('"');

    private static IEnumerable<string> Strings(string? packed) =>
        packed == null ? Enumerable.Empty<string>() : Regex.Matches(packed, "\"([^\"]*)\"").Select(m => m.Groups[1].Value);
}
