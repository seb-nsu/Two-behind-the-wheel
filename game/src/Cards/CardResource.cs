using System.Linq;
using Godot;
using ZweiAmSteuer.Core.Cards;

namespace ZweiAmSteuer.Cards;

/// <summary>
/// Eine Karte als Godot-Resource (GDD 15.3: Karten als <c>.tres</c>), Ordner <c>res://data/cards/</c>.
/// Texte stehen in <c>res://locale/texte.csv</c> unter <c>CARD_&lt;ID&gt;_NAME</c> und <c>CARD_&lt;ID&gt;_TEXT</c>.
/// <para>Effekte als Kurzform <c>Wert:art:zahl</c>, Arten <c>flat</c>/<c>pct</c>/<c>mul</c>, Werte siehe
/// <c>core/Stats/RunStats.cs</c> (StatId). Beispiel: <c>MoveSpeed:pct:0.35</c> = +35 % Tempo.</para>
/// </summary>
[GlobalClass]
public partial class CardResource : Resource
{
    [Export] public string Id { get; set; } = "";
    [Export(PropertyHint.Enum, "Standard,Kompromiss,Duo,Sonderkarte,Evolution")] public int Kind { get; set; }
    [Export] public string[] Effects { get; set; } = System.Array.Empty<string>();
    [Export(PropertyHint.Enum, "Keine,Heilige Handgranate,Zuckerschock-Overdrive,Geister-Abschleppwagen,Finanzamt-Luftschlag,Pannendienst")] public int Special { get; set; }
    [Export(PropertyHint.Range, "1,5,1")] public int MaxStacks { get; set; } = 1;
    [Export(PropertyHint.Range, "0.1,5,0.1")] public float Weight { get; set; } = 1f;
    /// <summary>Voraussetzungen, z. B. <c>waffelrad_plus:4</c> oder <c>sahne_moerser</c>.</summary>
    [Export] public string[] Requires { get; set; } = System.Array.Empty<string>();
    /// <summary>Build-Richtung (Kartenfamilie, GDD 7.4).</summary>
    [Export(PropertyHint.Enum, "Keine,Drift,Frost und Rammen,Greifhaken,Bimmel,Explosionen")] public int Family { get; set; }
    /// <summary>Nur mit Bimmel (Eiswagen ab der zweiten Runde) im Angebot.</summary>
    [Export] public bool NeedsChime { get; set; }

    public CardDefinition ToCore() => new()
    {
        Id = Id,
        Kind = (CardKind)Kind,
        Effects = Effects.Select(CardEffect.Parse).ToArray(),
        Special = (SpecialEffect)Special,
        MaxStacks = MaxStacks,
        Weight = Weight,
        Requires = Requires,
        Family = (CardFamily)Family,
        NeedsChime = NeedsChime,
    };
}
