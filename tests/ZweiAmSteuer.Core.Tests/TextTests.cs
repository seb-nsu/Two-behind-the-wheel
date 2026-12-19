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
        Assert.Equal(41, cards.Length); // Woche 3: 15; Phase 3 (3.9): +7 Standard, +2 Duo, +2 Sonder, +2 Evolutionen; 07.12.2026: +Pannendienst; 19.12.2026: +Überdruck-Ventil, +11 Kartenfamilien und Evolutionen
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

    private static readonly string[] DraftLocales = { "es", "pt_BR", "ru", "ja", "zh_CN" };

    /// <summary>Fingerabdruck des deutschen Textes wie in tools/entwurf.py (erste 8 Hex-Zeichen von SHA-256).</summary>
    private static string Quelle(string de) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(de)))[..8].ToLowerInvariant();

    [Fact]
    public void Uebersetzungsentwuerfe_sind_sauber()
    {
        // Plan 5.10: KI-Entwürfe stehen getrennt in entwurf.csv; fehlende oder veraltete Zeilen sind erlaubt
        // (das Spiel zeigt dann Englisch, tools/entwurf.py status listet sie), kaputte nicht.
        var lines = File.ReadAllLines(Path.Combine(Root(), "game", "locale", "entwurf.csv"));
        Assert.Equal("keys," + string.Join(",", DraftLocales) + ",_quelle,_geprueft", lines[0]);
        var texts = Rows().ToDictionary(r => r[0], r => r);
        var drafts = lines.Skip(1).Where(l => l.Length > 0).Select(ParseCsv).ToArray();
        Assert.Equal(drafts.Length, drafts.Select(d => d[0]).Distinct().Count());
        var ph = new System.Text.RegularExpressions.Regex(@"\{\d+[^}]*\}");
        int current = 0;
        foreach (var d in drafts)
        {
            Assert.Equal(DraftLocales.Length + 3, d.Length);
            Assert.True(texts.ContainsKey(d[0]), $"{d[0]} steht in entwurf.csv, aber nicht in texte.csv");
            string de = texts[d[0]][1];
            Assert.Matches("^[0-9a-f]{8}$", d[DraftLocales.Length + 1]);
            if (d[DraftLocales.Length + 1] == Quelle(de)) current++;
            Assert.All(d[DraftLocales.Length + 2].Split(' ', StringSplitOptions.RemoveEmptyEntries), l => Assert.Contains(l, DraftLocales));
            for (int i = 0; i < DraftLocales.Length; i++)
            {
                string t = d[i + 1];
                if (t.Length == 0) continue;
                Assert.True(ph.Matches(de).Select(m => m.Value).OrderBy(x => x).SequenceEqual(ph.Matches(t).Select(m => m.Value).OrderBy(x => x)),
                    $"{d[0]} ({DraftLocales[i]}): Platzhalter passen nicht zum deutschen Text");
                // Gleiche Grenzen wie für DE/EN (Karte: 6 Zeilen à ~26 Zeichen).
                if (d[0].StartsWith("CARD_") && d[0].EndsWith("_NAME")) Assert.True(t.Length <= 42, $"{d[0]} ({DraftLocales[i]}) zu lang");
                if (d[0].StartsWith("CARD_") && d[0].EndsWith("_TEXT")) Assert.True(t.Length <= 150, $"{d[0]} ({DraftLocales[i]}) zu lang ({t.Length})");
            }
        }
        // Der Fingerabdruck in C# muss zu tools/entwurf.py passen, sonst gälte alles als veraltet.
        Assert.True(current > drafts.Length / 2, $"nur {current} von {drafts.Length} Entwürfen passen zum deutschen Text (Fingerabdruck falsch?)");
    }
}
