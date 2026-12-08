using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace ZweiAmSteuer.Core.Streaming;

/// <summary>
/// Streamer-Modus (GDD 13, Plan 5.8): Was im Bild steht, sehen tausend Zuschauer. Deshalb verschwinden IP-Adressen
/// (mit Port) und die Steam-Namen von Mitspielern aus Statuszeilen und Meldungen.
/// </summary>
public static partial class StreamerPrivacy
{
    [GeneratedRegex(@"\b(?:\d{1,3}\.){3}\d{1,3}(?::\d{1,5})?\b")]
    private static partial Regex Ipv4();

    // IPv6-Kandidat: Hex-Gruppen mit mindestens zwei Doppelpunkten (auch mit ::), optional in eckigen Klammern mit Port.
    // Was davon keine Adresse ist (Uhrzeiten, keine Hex-Ziffer), filtert Redact.
    [GeneratedRegex(@"\[?(?<![0-9A-Za-z])(?:[0-9A-Fa-f]{1,4})?(?::(?:[0-9A-Fa-f]{1,4})?){2,7}(?:%\w+)?\]?(?::\d{1,5})?")]
    private static partial Regex Ipv6();

    /// <summary>
    /// Ersetzt Adressen durch <paramref name="addressMask"/> und jeden der <paramref name="names"/> durch
    /// <paramref name="nameMask"/>. Leere Namen und Namen unter zwei Zeichen bleiben stehen (sonst würde jedes „a“ ersetzt).
    /// </summary>
    public static string Redact(string text, IEnumerable<string>? names, string addressMask = "•••", string nameMask = "•••")
    {
        if (string.IsNullOrEmpty(text)) return text;
        string r = Ipv6().Replace(text, m => LooksLikeIpv6(m.Value) ? addressMask : m.Value);
        r = Ipv4().Replace(r, addressMask);
        if (names == null) return r;
        var sorted = new List<string>();
        foreach (var n in names) if (!string.IsNullOrWhiteSpace(n) && n.Trim().Length >= 2) sorted.Add(n.Trim());
        // Längere Namen zuerst, damit „Anna-Lena“ nicht als „•••-Lena“ endet.
        sorted.Sort((a, b) => b.Length.CompareTo(a.Length));
        foreach (var n in sorted) r = r.Replace(n, nameMask, StringComparison.OrdinalIgnoreCase);
        return r;
    }

    private static bool LooksLikeIpv6(string s) =>
        s.Contains("::") || (s.Split(':').Length >= 4 && !IsClock(s.Trim('[', ']')))
            ? Regex.IsMatch(s, "[0-9A-Fa-f]") && !IsClock(s)
            : false;

    // Uhrzeiten wie 12:34:56 sind keine Adressen.
    private static bool IsClock(string s) => Regex.IsMatch(s, @"^\d{1,2}:\d{2}(:\d{2})?$");
}
