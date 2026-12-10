using System;
using Godot;

namespace ZweiAmSteuer.UI;

/// <summary>
/// Spieltexte aus <c>res://locale/texte.csv</c> (Deutsch, Englisch) und <c>res://locale/entwurf.csv</c>
/// (KI-Übersetzungsentwürfe, Plan 5.10) über Godots TranslationServer. Neue Texte: Zeile in <c>texte.csv</c> ergänzen,
/// Godot importiert sie beim Öffnen. Fehlt ein Text in einer Entwurfssprache, zeigt Godot den englischen
/// (internationalization/locale/fallback). Schriften für alle Sprachen: <c>assets/schriften/</c> (Plan 5.9).
/// </summary>
public static class Loc
{
    /// <summary>Spielsprachen in der Reihenfolge des Umschaltens (GDD 14: sieben Sprachen).</summary>
    public static readonly string[] Locales = { "de", "en", "es", "pt_BR", "ru", "ja", "zh_CN" };

    public static string T(string key) => TranslationServer.Translate(key).ToString();

    public static string F(string key, params object[] args)
    {
        try { return string.Format(T(key), args); }
        catch (FormatException) { return $"{key} {string.Join(" ", args)}"; } // veralteter Import: nicht abstürzen
    }

    /// <summary>Aufzählung in der Spielsprache: Japanisch und Chinesisch trennen mit „、“, die anderen mit Komma.</summary>
    public static string List(System.Collections.Generic.IEnumerable<string> items)
    {
        string locale = TranslationServer.GetLocale();
        return string.Join(locale.StartsWith("ja") || locale.StartsWith("zh") ? "、" : ", ", items);
    }

    /// <summary>Gibt es eine Übersetzung für den Schlüssel?</summary>
    public static bool Has(string key) => T(key) != key;

    public static bool IsGerman => TranslationServer.GetLocale().StartsWith("de");

    /// <summary>Gerade eingestellte Spielsprache (einer der <see cref="Locales"/>).</summary>
    public static string Current => Supported(TranslationServer.GetLocale()) ?? "en";

    /// <summary>Beim Start: Systemsprache, wenn das Spiel sie kann, sonst Englisch. <c>--lang=ja</c> erzwingt.</summary>
    public static void Init(string? forced)
    {
        string? locale = forced != null ? Supported(forced) : null;
        locale ??= Supported(OS.GetLocale()) ?? "en";
        TranslationServer.SetLocale(locale);
    }

    /// <summary>Nächste Sprache (Menü „Sprache“, Taste F8).</summary>
    public static void Toggle()
    {
        int i = Array.IndexOf(Locales, Current);
        TranslationServer.SetLocale(Locales[(i + 1) % Locales.Length]);
    }

    /// <summary>
    /// Ordnet eine System- oder Kommandozeilen-Sprache einer Spielsprache zu: „de_AT“ → de, „pt_PT“ → pt_BR,
    /// „zh_Hans_CN“ und „zh_SG“ → zh_CN. Traditionelles Chinesisch (zh_TW, zh_HK, zh_Hant) gibt es nicht: null.
    /// </summary>
    public static string? Supported(string? locale)
    {
        if (string.IsNullOrEmpty(locale)) return null;
        string l = locale.Replace('-', '_');
        foreach (var s in Locales)
            if (string.Equals(l, s, StringComparison.OrdinalIgnoreCase)) return s;
        string lang = l.Split('_')[0].ToLowerInvariant();
        if (lang == "zh")
        {
            string rest = l.ToUpperInvariant();
            return rest.Contains("HANT") || rest.Contains("_TW") || rest.Contains("_HK") || rest.Contains("_MO") ? null : "zh_CN";
        }
        if (lang == "pt") return "pt_BR";
        foreach (var s in Locales)
            if (s.Split('_')[0] == lang) return s;
        return null;
    }

    /// <summary>Prüft, ob die Übersetzungen geladen sind (Smoke-Test).</summary>
    public static bool Loaded => T("LANGUAGE") != "LANGUAGE";
}
