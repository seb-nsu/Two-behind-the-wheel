using System;
using System.IO;
using System.Linq;
using Xunit;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>DE/EN-Texte (Aufgabe 1.17): jede Karte hat Name und Text in beiden Sprachen, Namen passen auf die Karte.</summary>
public class TextTests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "game", "locale", "texte.csv"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Repo-Wurzel nicht gefunden");
    }

    private static string[][] Rows()
    {
        var lines = File.ReadAllLines(Path.Combine(Root(), "game", "locale", "texte.csv"));
        return lines.Skip(1).Where(l => l.Length > 0).Select(ParseCsv).ToArray();
    }

    private static string[] ParseCsv(string line)
    {
        var fields = new System.Collections.Generic.List<string>();
        var cur = new System.Text.StringBuilder();
        bool quoted = false;
        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < line.Length && line[i + 1] == '"') { cur.Append('"'); i++; }
                else if (c == '"') quoted = false;
                else cur.Append(c);
            }
            else if (c == '"') quoted = true;
            else if (c == ',') { fields.Add(cur.ToString()); cur.Clear(); }
            else cur.Append(c);
        }
        fields.Add(cur.ToString());
        return fields.ToArray();
    }

    [Fact]
    public void Jede_Zeile_hat_Deutsch_und_Englisch()
    {
        var rows = Rows();
        Assert.All(rows, r =>
        {
            Assert.Equal(3, r.Length);
            Assert.False(string.IsNullOrWhiteSpace(r[1]), $"{r[0]}: Deutsch fehlt");
            Assert.False(string.IsNullOrWhiteSpace(r[2]), $"{r[0]}: Englisch fehlt");
            // Platzhalter müssen in beiden Sprachen gleich sein.
            var ph = new System.Text.RegularExpressions.Regex(@"\{\d+[^}]*\}");
            Assert.Equal(ph.Matches(r[1]).Select(m => m.Value).OrderBy(x => x), ph.Matches(r[2]).Select(m => m.Value).OrderBy(x => x));
        });
        Assert.Equal(rows.Length, rows.Select(r => r[0]).Distinct().Count());
    }

    [Fact]
    public void Jede_Karte_hat_Texte_die_auf_die_Karte_passen()
    {
        var keys = Rows().ToDictionary(r => r[0], r => r);
        var cards = Directory.GetFiles(Path.Combine(Root(), "game", "data", "cards"), "*.tres");
        Assert.Equal(29, cards.Length); // Woche 3: 15; Phase 3 (3.9): +7 Standard, +2 Duo, +2 Sonder, +2 Evolutionen; 07.12.2026: +Pannendienst
        foreach (var file in cards)
        {
            string id = Path.GetFileNameWithoutExtension(file).ToUpperInvariant();
            Assert.True(keys.ContainsKey($"CARD_{id}_NAME"), $"Name für {id} fehlt");
            Assert.True(keys.ContainsKey($"CARD_{id}_TEXT"), $"Text für {id} fehlt");
            // Überlauf-Prüfung (GDD 15.5): Text muss in die Karte passen (6 Zeilen à ~26 Zeichen).
            foreach (int lang in new[] { 1, 2 })
            {
                Assert.True(keys[$"CARD_{id}_NAME"][lang].Length <= 42, $"Name {id} zu lang");
                Assert.True(keys[$"CARD_{id}_TEXT"][lang].Length <= 150, $"Text {id} zu lang ({keys[$"CARD_{id}_TEXT"][lang].Length})");
            }
            // Effekte müssen lesbar sein.
            foreach (var line in File.ReadAllLines(file).Where(l => l.StartsWith("Effects")))
            {
                foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(line, "\"([^\"]+)\""))
                    Cards.CardEffect.Parse(m.Groups[1].Value);
            }
        }
    }

    [Fact]
    public void Rennmodus_hat_Texte_fuer_alle_Wagen_Karten_Strecken_und_Treffer()
    {
        var keys = Rows().Select(r => r[0]).ToHashSet();
        var needed = new System.Collections.Generic.List<string>();
        foreach (var v in ZweiAmSteuer.Core.Race.RaceVehicles.All)
            needed.AddRange(new[] { v.NameKey, v.PerkKey, v.PerkKey + "_TEXT", v.SpecialKey, v.SpecialKey + "_TEXT", "RACE_FEEL_" + v.Key });
        foreach (var it in Enum.GetValues<ZweiAmSteuer.Core.Race.RaceItem>())
            if (it != ZweiAmSteuer.Core.Race.RaceItem.None) needed.Add(ZweiAmSteuer.Core.Race.ItemRoulette.NameKey(it));
        foreach (var t in Enum.GetValues<ZweiAmSteuer.Core.Race.RaceTrackId>()) needed.Add(ZweiAmSteuer.Core.Race.RaceTracks.NameKey(t));
        foreach (var h in Enum.GetValues<ZweiAmSteuer.Core.Race.RaceHit>()) needed.Add("RACE_HIT_" + h.ToString().ToUpperInvariant());
        var missing = needed.Where(k => !keys.Contains(k)).ToList();
        Assert.True(missing.Count == 0, "Fehlende Texte: " + string.Join(", ", missing));
    }
}
