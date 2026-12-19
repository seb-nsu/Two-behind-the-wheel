using System;
using System.Collections.Generic;
using System.Linq;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Cards;

/// <summary>
/// Alle Karten einer Runde und was davon schon genommen ist. Karten sind nach <see cref="CardDefinition.Id"/>
/// sortiert; der Index ist auf Host und Gast gleich und geht so übers Netz.
/// </summary>
public sealed class CardPool
{
    /// <summary>GDD 7.3: Chaotische Sonderkarten erscheinen mit ca. 10 % Chance.</summary>
    public const float SpecialChance = 0.10f;
    public const int OfferSize = 3;
    /// <summary>
    /// Kartenfamilien (Gutachten 18.12.2026, Punkt 16): Jede schon genommene Karte einer Familie macht die übrigen
    /// Karten dieser Familie um so viel wahrscheinlicher, höchstens <see cref="FamilyBoostMax"/>-mal. So entsteht
    /// eine Build-Richtung, ohne dass das Angebot erzwungen wird.
    /// </summary>
    public const float FamilyBoost = 0.35f;
    public const int FamilyBoostMax = 3;

    private readonly CardDefinition[] _cards;
    private readonly int[] _taken;
    private readonly bool[] _excluded;

    public CardPool(IEnumerable<CardDefinition> cards)
    {
        _cards = cards.OrderBy(c => c.Id, StringComparer.Ordinal).ToArray();
        if (_cards.Length > 250) throw new ArgumentException("Höchstens 250 Karten (Index passt in ein Byte).");
        var dup = _cards.GroupBy(c => c.Id).FirstOrDefault(g => g.Count() > 1);
        if (dup != null) throw new ArgumentException($"Karte '{dup.Key}' doppelt.");
        _taken = new int[_cards.Length];
        _excluded = new bool[_cards.Length];
    }

    /// <summary>
    /// Karten aus dem Angebot nehmen (Firmenzentrale: noch nicht freigeschaltet oder auf der Sperrliste). Die Karten bleiben
    /// im Pool, damit die Indizes auf Host und Gast gleich sind; nur der Host zieht. Unbekannte Ids werden übergangen.
    /// </summary>
    public void Exclude(IEnumerable<string> ids)
    {
        Array.Clear(_excluded);
        foreach (string id in ids)
        {
            int i = IndexOf(id);
            if (i >= 0) _excluded[i] = true;
        }
    }

    public bool IsExcluded(int index) => _excluded[index];

    public int Count => _cards.Length;
    public CardDefinition this[int index] => _cards[index];
    public IReadOnlyList<CardDefinition> Cards => _cards;

    public int IndexOf(string id) => Array.FindIndex(_cards, c => c.Id == id);
    public int TakenCount(int index) => _taken[index];

    public bool IsAvailable(int index) => !_excluded[index] &&
        (_cards[index].Kind == CardKind.Special || _taken[index] < _cards[index].MaxStacks) && RequirementsMet(index);

    /// <summary>
    /// Offene Evolution, zu der diese Karte beiträgt (Waffe oder Passiv-Modul aus ihrem Rezept), sonst -1. Für den Hinweis
    /// auf der Karte (KI-Gutachten 11.12.2026: Spieler sollen sehen, wohin ein Build führt).
    /// </summary>
    public int EvolutionFor(int index)
    {
        if (index < 0 || index >= _cards.Length || _cards[index].Kind == CardKind.Evolution) return -1;
        string id = _cards[index].Id;
        for (int i = 0; i < _cards.Length; i++)
        {
            if (_cards[i].Kind != CardKind.Evolution || _taken[i] > 0) continue;
            foreach (string req in _cards[i].Requires)
            {
                int colon = req.IndexOf(':');
                if ((colon < 0 ? req : req[..colon]) == id) return i;
            }
        }
        return -1;
    }

    /// <summary>
    /// Rezept einer Evolution: Karte und nötige Anzahl je Voraussetzung, für den Hinweis auf der Karte
    /// (KI-Gutachten 18.12.2026, Punkt 4: Bedingung steht nur noch im Hinweis, nicht im Kartentext).
    /// </summary>
    public IReadOnlyList<(int Card, int Count)> Recipe(int evolution)
    {
        var list = new List<(int, int)>();
        if (evolution < 0 || evolution >= _cards.Length) return list;
        foreach (string req in _cards[evolution].Requires)
        {
            int colon = req.IndexOf(':');
            int i = IndexOf(colon < 0 ? req : req[..colon]);
            int need = colon < 0 ? 1 : int.Parse(req[(colon + 1)..], System.Globalization.CultureInfo.InvariantCulture);
            if (i >= 0) list.Add((i, need));
        }
        return list;
    }

    /// <summary>Alle Voraussetzungen erfüllt (z. B. Evolution: Waffe Stufe 5 + Passiv-Modul).</summary>
    public bool RequirementsMet(int index)
    {
        foreach (string req in _cards[index].Requires)
        {
            int colon = req.IndexOf(':');
            string id = colon < 0 ? req : req[..colon];
            int need = colon < 0 ? 1 : int.Parse(req[(colon + 1)..], System.Globalization.CultureInfo.InvariantCulture);
            int i = IndexOf(id);
            if (i < 0 || _taken[i] < need) return false;
        }
        return true;
    }

    /// <summary>
    /// Zieht bis zu drei verschiedene Karten. Mit <see cref="SpecialChance"/> ersetzt eine Sonderkarte die dritte.
    /// Kompromiss- und Duo-Karten sind seltener als Standard-Module, damit nicht jede Wahl ein Risiko ist.
    /// </summary>
    public int[] DrawOffer(DeterministicRandom rng)
    {
        var offer = new List<int>(OfferSize);
        // Evolution zuerst: steht eine bereit, ist sie garantiert im Angebot (GDD 7.1).
        int evolution = Enumerable.Range(0, _cards.Length).FirstOrDefault(i => _cards[i].Kind == CardKind.Evolution && IsAvailable(i), -1);
        if (evolution >= 0) offer.Add(evolution);
        var candidates = Enumerable.Range(0, _cards.Length)
            .Where(i => _cards[i].Kind is not CardKind.Special and not CardKind.Evolution && IsAvailable(i))
            .ToList();
        while (offer.Count < OfferSize && candidates.Count > 0)
        {
            int pick = WeightedPick(candidates, rng);
            offer.Add(candidates[pick]);
            candidates.RemoveAt(pick);
        }

        var specials = Enumerable.Range(0, _cards.Length).Where(i => _cards[i].Kind == CardKind.Special && !_excluded[i]).ToList();
        if (specials.Count > 0 && rng.NextFloat() < SpecialChance)
        {
            int special = specials[WeightedPick(specials, rng)];
            if (offer.Count < OfferSize) offer.Add(special);
            else if (evolution < 0 || offer.Count > 1) offer[^1] = special;
        }
        return offer.ToArray();
    }

    /// <summary>
    /// Riesen-Maskottchen-Piñata (Vulkan-Freizeitpark, GDD 10.2): eine zufällige Chaotische Sonderkarte, die nicht
    /// gesperrt ist. -1, wenn es keine gibt.
    /// </summary>
    public int RandomSpecial(DeterministicRandom rng)
    {
        var specials = Enumerable.Range(0, _cards.Length).Where(i => _cards[i].Kind == CardKind.Special && !_excluded[i]).ToList();
        return specials.Count == 0 ? -1 : specials[WeightedPick(specials, rng)];
    }

    /// <summary>
    /// Evolutions-Kiste (GDD 7.1): bis zu drei Abkürzungen zu einer noch offenen Evolution, also die Waffe oder das
    /// Passiv-Modul, das noch fehlt. Leer, wenn alle Evolutionen schon da sind.
    /// </summary>
    public int[] EvolutionCrateOffer()
    {
        var offer = new List<int>(OfferSize);
        for (int i = 0; i < _cards.Length && offer.Count < OfferSize; i++)
        {
            if (_cards[i].Kind != CardKind.Evolution || _taken[i] > 0) continue;
            foreach (string req in _cards[i].Requires)
            {
                int colon = req.IndexOf(':');
                string id = colon < 0 ? req : req[..colon];
                int need = colon < 0 ? 1 : int.Parse(req[(colon + 1)..], System.Globalization.CultureInfo.InvariantCulture);
                int k = IndexOf(id);
                if (k < 0 || _excluded[k] || _taken[k] >= need || offer.Contains(k) || !RequirementsMet(k)) continue;
                offer.Add(k);
                if (offer.Count == OfferSize) break;
            }
        }
        return offer.ToArray();
    }

    /// <summary>Kiste: Karte bis zur vollen Stufe nehmen (Waffe sofort auf Stufe 5).</summary>
    public void TakeToMax(int index, RunStats stats)
    {
        while (_taken[index] < _cards[index].MaxStacks) Take(index, stats);
    }

    /// <summary>Wie viele verschiedene Karten dieser Familie schon genommen sind (Evolutionen zählen mit).</summary>
    public int FamilyCount(CardFamily family)
    {
        if (family == CardFamily.None) return 0;
        int n = 0;
        for (int i = 0; i < _cards.Length; i++)
            if (_cards[i].Family == family && _cards[i].Kind != CardKind.Special && _taken[i] > 0) n++;
        return n;
    }

    /// <summary>Alle Karten einer Familie (ohne Sonderkarten), für die Anzeige „2 von 5“.</summary>
    public int FamilySize(CardFamily family)
    {
        if (family == CardFamily.None) return 0;
        int n = 0;
        foreach (var c in _cards) if (c.Family == family && c.Kind != CardKind.Special) n++;
        return n;
    }

    /// <summary>Familie mit den meisten genommenen Karten (Endbildschirm: „euer Build“); None bei weniger als zwei.</summary>
    public CardFamily LeadingFamily()
    {
        var best = CardFamily.None;
        int bestCount = 1;
        foreach (var f in Enum.GetValues<CardFamily>())
        {
            int n = FamilyCount(f);
            if (n > bestCount) { best = f; bestCount = n; }
        }
        return best;
    }

    /// <summary>Genommene Evolutionen.</summary>
    public int EvolutionsTaken()
    {
        int n = 0;
        for (int i = 0; i < _cards.Length; i++) if (_cards[i].Kind == CardKind.Evolution && _taken[i] > 0) n++;
        return n;
    }

    private float EffectiveWeight(int i)
    {
        var c = _cards[i];
        float w = c.Weight * (c.Kind == CardKind.Standard ? 1f : 0.6f);
        if (c.Family != CardFamily.None) w *= 1f + FamilyBoost * Math.Min(FamilyBoostMax, FamilyCount(c.Family));
        return w;
    }

    private int WeightedPick(List<int> candidates, DeterministicRandom rng)
    {
        float total = 0f;
        foreach (int i in candidates) total += EffectiveWeight(i);
        float roll = rng.NextFloat() * total;
        for (int k = 0; k < candidates.Count; k++)
        {
            roll -= EffectiveWeight(candidates[k]);
            if (roll < 0f) return k;
        }
        return candidates.Count - 1;
    }

    /// <summary>Nimmt eine Karte: Werte-Karten wirken sofort auf <paramref name="stats"/>. Sonderkarten zählen nur mit.</summary>
    public void Take(int index, RunStats stats)
    {
        var card = _cards[index];
        _taken[index]++;
        if (card.Kind == CardKind.Special) return;
        string source = $"card:{card.Id}#{_taken[index]}";
        foreach (var e in card.Effects)
            stats.Add(e.Stat, new StatModifier(e.Kind, e.Value, source));
    }

    /// <summary>Für den Gast: genommene Karten vom Host übernehmen (nur Anzeige, Werte rechnet der Host).</summary>
    public void SetTakenCount(int index, int count) => _taken[index] = count;
}
