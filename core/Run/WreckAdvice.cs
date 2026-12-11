using System;
using ZweiAmSteuer.Core.Combat;

namespace ZweiAmSteuer.Core.Run;

/// <summary>Woher der Schaden am Wagen kam (für den Endbildschirm nach dem Wrack).</summary>
public enum HarmSource : byte
{
    /// <summary>Gedränge: Gegner laufen in den stehenden oder langsamen Wagen.</summary>
    Crowd,
    /// <summary>Rammen ohne Wucht: Wer den Stoß überlebt, wehrt sich.</summary>
    RamBack,
    /// <summary>Spucker aus der Ferne.</summary>
    Spit,
    /// <summary>Böller-Zwerge und Explosionen.</summary>
    Blast,
    /// <summary>Quallen-Pfütze und Klammer-Krake.</summary>
    Sea,
    /// <summary>Lava im Vulkan-Freizeitpark.</summary>
    Lava,
    /// <summary>Bosse.</summary>
    Boss,
}

/// <summary>Ergebnis der Auswertung: Hauptursache, ihr Anteil am Schaden und eine Karte, die dagegen hilft.</summary>
public readonly record struct WreckVerdict(HarmSource Cause, float Share, string CardId, int StopsMissed);

/// <summary>
/// „Daran ist es gescheitert“ (Gutachten 11.12.2026, Punkt 20: nach dem Wrack ist unklar, warum): Die Hauptursache des
/// Schadens und ein Build-Vorschlag, also eine Karte, die das Duo diesmal nicht (voll) hatte. Rein aus dem
/// <see cref="RunReport"/>, damit Host und Gast dasselbe zeigen.
/// </summary>
public static class WreckAdvice
{
    public static readonly int SourceCount = Enum.GetValues<HarmSource>().Length;

    /// <summary>Karten gegen die Ursache, beste zuerst (Ids aus <c>game/cards</c>).</summary>
    public static string[] CardsAgainst(HarmSource s) => s switch
    {
        HarmSource.Crowd => new[] { "frontschild", "panzerung", "streusel_plus" },
        HarmSource.RamBack => new[] { "schwerer_unterboden", "frontschild", "panzerung" },
        HarmSource.Spit => new[] { "softeis_tempo", "softeis_stufe", "panzerung" },
        HarmSource.Blast => new[] { "panzerung", "softeis_tempo", "sahne_moerser" },
        HarmSource.Sea => new[] { "panzerung", "frontschild" },
        HarmSource.Lava => new[] { "panzerung", "pannendienst" },
        HarmSource.Boss => new[] { "sahne_moerser", "panzerung", "pannendienst" },
        _ => new[] { "panzerung" },
    };

    /// <summary>
    /// Hauptursache und Vorschlag. <paramref name="canTake"/> sagt, ob eine Karte noch zu haben gewesen wäre (nicht genommen
    /// oder nicht voll gestapelt, nicht gesperrt). Ohne passende Karte bleibt <see cref="WreckVerdict.CardId"/> leer.
    /// </summary>
    public static WreckVerdict Analyze(RunReport r, Func<string, bool> canTake)
    {
        var cause = HarmSource.Crowd;
        float best = -1f, total = 0f;
        for (int i = 0; i < SourceCount; i++)
        {
            float d = r.HarmBy((HarmSource)i);
            total += d;
            if (d > best) { best = d; cause = (HarmSource)i; }
        }
        string card = "";
        foreach (var id in CardsAgainst(cause))
        {
            if (!canTake(id)) continue;
            card = id;
            break;
        }
        return new WreckVerdict(cause, total > 0f ? best / total : 0f, card, r.Missed);
    }
}
