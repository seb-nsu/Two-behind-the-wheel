using Godot;

namespace ZweiAmSteuer.UI;

/// <summary>
/// Texte DE/EN (Aufgabe 1.17) aus <c>res://locale/texte.csv</c> über Godots TranslationServer.
/// Neue Texte: Zeile in der CSV ergänzen (Spalten keys, de, en), Godot importiert sie beim Öffnen.
/// </summary>
public static class Loc
{
    public static string T(string key) => TranslationServer.Translate(key).ToString();

    public static string F(string key, params object[] args)
    {
        try { return string.Format(T(key), args); }
        catch (System.FormatException) { return $"{key} {string.Join(" ", args)}"; } // veralteter Import: nicht abstürzen
    }

    /// <summary>Gibt es eine Übersetzung für den Schlüssel?</summary>
    public static bool Has(string key) => T(key) != key;

    public static bool IsGerman => TranslationServer.GetLocale().StartsWith("de");

    /// <summary>Beim Start: Deutsch, wenn das System Deutsch spricht, sonst Englisch. <c>--lang=en</c> erzwingt.</summary>
    public static void Init(string? forced)
    {
        string locale = forced ?? (OS.GetLocaleLanguage() == "de" ? "de" : "en");
        TranslationServer.SetLocale(locale);
    }

    public static void Toggle() => TranslationServer.SetLocale(IsGerman ? "en" : "de");

    /// <summary>Prüft, ob die Übersetzungen geladen sind (Smoke-Test).</summary>
    public static bool Loaded => T("LANGUAGE") != "LANGUAGE";
}
