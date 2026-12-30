using System.Collections.Generic;
using Godot;

namespace ZweiAmSteuer.UI;

/// <summary>
/// Pixel-Symbole für HUD und Karten (10.12.2026), 12 × 12 Pixel aus Zeichen, in den Farben des Voxel-Paletten-Looks.
/// Sie entstehen im Code (keine Bilddateien, kein Import) und werden mit „Nearest“ ganzzahlig vergrößert.
/// Vorschau aller Symbole: <c>python3 tools/ui/pixel_icons.py</c>.
/// </summary>
public static class PixelIcons
{
    public const int Size = 12;

    /// <summary>Farben: k Umriss, w Weiß, e Creme, y Gelb, o Orange, r Rot, R Dunkelrot, p Rosa, P Dunkelrosa,
    /// g Grün, G Dunkelgrün, m Minze, c Hellblau, b Blau, B Dunkelblau, v Lila, n Braun, N Dunkelbraun, s Grau, S Dunkelgrau.</summary>
    public static readonly Dictionary<char, Color> Palette = new()
    {
        ['k'] = Color.FromHtml("#1e1428"), ['w'] = Color.FromHtml("#fff8ec"), ['e'] = Color.FromHtml("#ffe2b0"),
        ['y'] = Color.FromHtml("#ffd23f"), ['o'] = Color.FromHtml("#ff8a2a"), ['r'] = Color.FromHtml("#e8443a"),
        ['R'] = Color.FromHtml("#9e2235"), ['p'] = Color.FromHtml("#ff8fb5"), ['P'] = Color.FromHtml("#c95a8a"),
        ['g'] = Color.FromHtml("#6ad46a"), ['G'] = Color.FromHtml("#2f8a4a"), ['m'] = Color.FromHtml("#8ff0d0"),
        ['c'] = Color.FromHtml("#7fd8ff"), ['b'] = Color.FromHtml("#3a7bd5"), ['B'] = Color.FromHtml("#23407a"),
        ['v'] = Color.FromHtml("#a86bf0"), ['n'] = Color.FromHtml("#c07a3e"), ['N'] = Color.FromHtml("#6b3e1e"),
        ['s'] = Color.FromHtml("#c8c8d4"), ['S'] = Color.FromHtml("#6e6e84"),
    };

    // ICONS-BEGIN (tools/ui/pixel_icons.py liest diesen Block)
    private static readonly Dictionary<string, string[]> Art = new()
    {
        ["espresso"] = new[]
        {
            "....w..w....",
            "...w..w.....",
            "....w..w....",
            ".kkkkkkkk...",
            "kwNNNNNNwkk.",
            "kwwNNNNwwksk",
            "kwwwwwwwsksk",
            "kwwwwwwwskk.",
            ".kwwwwwsk...",
            "..kkkkkk....",
            "kssssssssk..",
            ".kkkkkkkk...",
        },
        ["gull"] = new[]
        {
            "............",
            ".kkk....kkk.",
            "kwwwk..kwwwk",
            "kswwwkkwwwsk",
            ".kkswwwwskk.",
            "..kkwwwwkoo.",
            "...kwwkwkook",
            "...kwwwwkkk.",
            "...kswwsk...",
            "....kwwk....",
            "....kook....",
            "............",
        },
        ["gnome"] = new[]
        {
            ".....kk.....",
            "....krrk....",
            "....krrk....",
            "...krrrrk...",
            "..krrrrrRk..",
            ".kkkkkkkkkk.",
            "..keekeek...",
            "..kewwwek...",
            "..kwwwwwk...",
            ".kbwwwwbbk..",
            ".kbbwwbbbk..",
            ".kkkkkkkkk..",
        },
        ["flag"] = new[]
        {
            "kk..........",
            "kSkkkkkkkk..",
            "kSkkwwkkwwk.",
            "kSkkwwkkwwk.",
            "kSwwkkwwkkk.",
            "kSwwkkwwkkk.",
            "kSkkwwkkwwk.",
            "kSkkwwkkwwk.",
            "kSkkkkkkkkk.",
            "kSk.........",
            "kSk.........",
            "kkk.........",
        },
        ["heart"] = new[]
        {
            "............",
            ".kkk....kkk.",
            "krrrk..krrrk",
            "krwrrkkrrrrk",
            "krwrrrrrrrrk",
            "krrrrrrrrrrk",
            ".krrrrrrrRk.",
            "..krrrrrRk..",
            "...krrrRk...",
            "....krRk....",
            ".....kk.....",
            "............",
        },
        ["fuel"] = new[]
        {
            "......kkk...",
            ".....kSSk...",
            ".kkkkkkkkk..",
            "koooooooook.",
            "kowooooooyk.",
            "koowooooyok.",
            "kooowooyook.",
            "koooowyoook.",
            "koooyowoook.",
            "kooyooowook.",
            "koooooooook.",
            ".kkkkkkkkk..",
        },
        ["star"] = new[]
        {
            ".....kk.....",
            "....kyyk....",
            "....kyyk....",
            "kkkkkyykkkkk",
            "kyyyywyyyyyk",
            ".kyyyyyyyyk.",
            "..kyyyyyyk..",
            "..kyyyyyyk..",
            ".kyyykkyyyk.",
            ".kyyk..kyyk.",
            "kyyk....kyyk",
            "kkk......kkk",
        },
        ["skull"] = new[]
        {
            "............",
            "...kkkkkk...",
            "..kwwwwwwk..",
            ".kwwwwwwwwk.",
            ".kwkkwwkkwk.",
            ".kwkkwwkkwk.",
            ".kwwwkkwwwk.",
            "..kwwwwwwk..",
            "..kwkwwkwk..",
            "...kkkkkk...",
            "............",
            "............",
        },
        ["zombie"] = new[]
        {
            "............",
            "...kkkkkk...",
            "..kggggggk..",
            ".kggGgggggk.",
            ".kgwkggwkgk.",
            ".kggggggggk.",
            ".kgGkkkkGgk.",
            ".kggkwwkggk.",
            "..kggggggk..",
            "...kGggGk...",
            "....kkkk....",
            "............",
        },
        ["clock"] = new[]
        {
            "...kkkkkk...",
            "..kwwwwwwk..",
            ".kwwwkwwwwk.",
            "kwwwwkwwwwwk",
            "kwwwwkwwwwwk",
            "kwwwwkwwwwwk",
            "kwwwwkkkkwwk",
            "kwwwwwwwwwwk",
            ".kwwwwwwwwk.",
            "..kwwwwwwk..",
            "...kkkkkk...",
            "............",
        },
        ["speed"] = new[]
        {
            "............",
            "............",
            "...kkkkkk...",
            "..kwwwwwwk..",
            ".kgwwwwwwrk.",
            "kggwwwwwkrrk",
            "kwwwwwwkwwwk",
            "kwwwwwkwwwwk",
            "kwwwwkkwwwwk",
            "kkkkkkkkkkkk",
            "............",
            "............",
        },
        ["jump"] = new[]
        {
            ".....kk.....",
            "....kcck....",
            "...kcccck...",
            "..kcccccck..",
            ".kkkkcckkkk.",
            "....kcck....",
            "....kcck....",
            "....kkkk....",
            "............",
            ".kkkkkkkkkk.",
            ".kssssssssk.",
            ".kkkkkkkkkk.",
        },
        ["bell"] = new[]
        {
            ".....kk.....",
            "....kyyk....",
            "...kyyyyk...",
            "..kywyyyyk..",
            "..kywyyyyk..",
            "..kyyyyyyk..",
            ".kyyyyyyyyk.",
            "kyyyyyyyyyyk",
            "kkkkkkkkkkkk",
            ".....kk.....",
            "....kook....",
            ".....kk.....",
        },
        ["radio"] = new[]
        {
            "...k........",
            "...k........",
            "...k........",
            "..kkkkkkkk..",
            "..kSSSSSSk..",
            "..kSccccSk..",
            "..kSccccSk..",
            "..kSSSSSSk..",
            "..kSSkkSSk..",
            "..kSrSSySk..",
            "..kSSSSSSk..",
            "..kkkkkkkk..",
        },
        ["trophy"] = new[]
        {
            "............",
            ".kkkkkkkkkk.",
            "kkyyyyyyyykk",
            "kykywyyyykyk",
            "kykywyyyykyk",
            ".kkyyyyyykk.",
            "...kyyyyk...",
            "....kyyk....",
            "....kyyk....",
            "...kkkkkk...",
            "...knnnnk...",
            "...kkkkkk...",
        },
        ["coin"] = new[]
        {
            "............",
            "...kkkkkk...",
            "..kyyyyyyk..",
            ".kyooooooyk.",
            "kyowyyyyyoyk",
            "kyowyyyyyoyk",
            "kyoyyyyyyoyk",
            "kyoyyyyyyoyk",
            ".kyooooooyk.",
            "..kyyyyyyk..",
            "...kkkkkk...",
            "............",
        },
        ["wheel"] = new[]
        {
            "...kkkkkk...",
            ".kkSSSSSSkk.",
            ".kSkkkkkkSk.",
            "kSk......kSk",
            "kSk......kSk",
            "kSkkkkkkkkSk",
            "kSSSSkkSSSSk",
            "kSkkkSSkkkSk",
            "kSk.kSSk.kSk",
            ".kSkkSSkkSk.",
            ".kkSSSSSSkk.",
            "...kkkkkk...",
        },
        ["crosshair"] = new[]
        {
            ".....kk.....",
            "...kkrrkk...",
            "..krk..krk..",
            ".kr......rk.",
            ".k........k.",
            "krr..kk..rrk",
            "krr..kk..rrk",
            ".k........k.",
            ".kr......rk.",
            "..krk..krk..",
            "...kkrrkk...",
            ".....kk.....",
        },
        ["snow"] = new[]
        {
            ".....kk.....",
            "..k..cc..k..",
            "..kc.cc.ck..",
            "...kcwwck...",
            "kc..cwwc..ck",
            "kccwwwwwwcck",
            "kccwwwwwwcck",
            "kc..cwwc..ck",
            "...kcwwck...",
            "..kc.cc.ck..",
            "..k..cc..k..",
            ".....kk.....",
        },
        ["flame"] = new[]
        {
            "....k.......",
            "...kok......",
            "...kook..k..",
            "..koook.kok.",
            "..kooyokook.",
            ".koyyyooook.",
            ".koyyyyoook.",
            "kooyywyyook.",
            "koyywwwyyok.",
            "koyywwwyyok.",
            ".koyyyyyok..",
            "..kkkkkkk...",
        },
        ["bolt"] = new[]
        {
            "......kkkk..",
            ".....kyyk...",
            "....kyyk....",
            "...kyyk.....",
            "..kyyykkkk..",
            ".kyyyyyyyk..",
            ".kkkkyyyk...",
            "....kyyk....",
            "...kyyk.....",
            "..kyyk......",
            ".kyk........",
            ".kk.........",
        },
        ["cone"] = new[]
        {
            "....kkk.....",
            "...kwwpk....",
            "..kwppppk...",
            ".kwwppppPk..",
            "..kpppPPk...",
            ".kwppppPPk..",
            ".kkkkkkkkk..",
            ".knenenenk..",
            "..kenenek...",
            "..knenenk...",
            "...kenek....",
            "....kkk.....",
        },
        ["sprinkles"] = new[]
        {
            "............",
            ".pp.....yy..",
            "....cc......",
            "........gg..",
            "..yy........",
            ".....pp.....",
            "cc.......vv.",
            "....gg......",
            ".vv....cc...",
            ".....yy.....",
            "..pp......gg",
            "............",
        },
        ["waffle"] = new[]
        {
            "...kkkkkk...",
            ".kkSSSSSSkk.",
            ".kSSkkkkSSk.",
            "kSSkenenkSSk",
            "kSkenenenkSk",
            "kSknenenekSk",
            "kSkenenenkSk",
            "kSknenenekSk",
            "kSSkenenkSSk",
            ".kSSkkkkSSk.",
            ".kkSSSSSSkk.",
            "...kkkkkk...",
        },
        ["magnet"] = new[]
        {
            "............",
            ".kkkk..kkkk.",
            ".kssk..kssk.",
            ".kssk..kssk.",
            ".krrk..krrk.",
            ".krrk..krrk.",
            ".krrkkkkrrk.",
            ".krrrrrrrrk.",
            ".kRrrrrrrRk.",
            "..kRRrrRRk..",
            "...kkkkkk...",
            "............",
        },
        ["shield"] = new[]
        {
            ".kkkkkkkkkk.",
            ".kwssssssSk.",
            ".kwskssksSk.",
            ".kwssssssSk.",
            ".kwssssssSk.",
            ".kwssssssSk.",
            ".kssssssSSk.",
            "..kssssSSk..",
            "..ksssssSk..",
            "...kssSSk...",
            "....kSSk....",
            ".....kk.....",
        },
        ["weight"] = new[]
        {
            "....kkkk....",
            "...kk..kk...",
            "...k....k...",
            "..kkkkkkkk..",
            ".kSSSSSSSSk.",
            ".kSwSSSSSSk.",
            "kSSSSSSSSSSk",
            "kSSSSSSSSSSk",
            "kSSSSSSSSSSk",
            "kSSSSSSSSSSk",
            "kkkkkkkkkkkk",
            "............",
        },
        ["holy"] = new[]
        {
            ".....kk.....",
            "....kyyk....",
            "...kkyykk...",
            "...kyyyyk...",
            "....kyyk....",
            "..kkkkkkkk..",
            ".kyyyyyyyyk.",
            "kyywyyyyyyyk",
            "kywyyyyyyyok",
            "kyyyyyyyyook",
            ".kyyyyyyook.",
            "..kkkkkkkk..",
        },
        ["candy"] = new[]
        {
            "............",
            "............",
            "............",
            "kk..kkkk..kk",
            "kpkkpwppkkpk",
            "kppkppppkppk",
            "kppkpPppkppk",
            "kpkkpppPkkpk",
            "kk..kkkk..kk",
            "............",
            "............",
            "............",
        },
        ["mortar"] = new[]
        {
            "....kkk.....",
            "...kwwwk....",
            "..kwwwwwkk..",
            ".kwwwwwwwwk.",
            ".kwwwweewwk.",
            "..kkkkkkkk..",
            "...kSSSSk...",
            "..kSSSSSSk..",
            "..kSsSSSSk..",
            ".kSSSSSSSSk.",
            ".kSSSSSSSSk.",
            ".kkkkkkkkkk.",
        },
        ["speaker"] = new[]
        {
            "............",
            "......kk....",
            ".....kSk.k..",
            "kkkkkSSk..k.",
            "kSSSSSSk.k.k",
            "kSwSSSSk.k.k",
            "kSSSSSSk.k.k",
            "kkkkkSSk..k.",
            ".....kSk.k..",
            "......kk....",
            "............",
            "............",
        },
        ["ram"] = new[]
        {
            "............",
            "..........y.",
            "........y...",
            "kkkkkkkk....",
            "knnnnnnnkk..",
            "knNnnnnnnSk.",
            "knnnnNnnnSSk",
            "knnnnnnnnSk.",
            "kkkkkkkkkk..",
            "........y...",
            "..........y.",
            "............",
        },
        ["hook"] = new[]
        {
            "......kkk...",
            "......kSk...",
            "......kSk...",
            "......kSk...",
            "......kSk...",
            "......kSk...",
            "..k...kSk...",
            ".kSk..kSk...",
            ".kSk..kSk...",
            ".kSSkkSSk...",
            "..kSSSSk....",
            "...kkkk.....",
        },
        ["ghost"] = new[]
        {
            "...kkkkkk...",
            "..kwwwwwwk..",
            ".kwwwwwwwwk.",
            ".kwkkwwkkwk.",
            ".kwkkwwkkwk.",
            ".kwwwwwwwck.",
            ".kwwwkkwwck.",
            ".kwwwwwwwck.",
            ".kwwwwwwcck.",
            ".kwwwwwwcck.",
            ".kwwkwwkwck.",
            ".kk.kk.kk.k.",
        },
        ["letter"] = new[]
        {
            "............",
            "............",
            "kkkkkkkkkkkk",
            "kkeeeeeeeekk",
            "kekeeeeeekek",
            "keekeeeekeek",
            "keeekkkkeeek",
            "keeeeeeeeeek",
            "keeeeeerreek",
            "keeeeeerreek",
            "kkkkkkkkkkkk",
            "............",
        },
        ["wrench"] = new[]
        {
            "...kk..kk...",
            "...ks..sk...",
            "...kskksk...",
            "...kssssk...",
            "....kssk....",
            "....kssk....",
            "....kssk....",
            "....kssk....",
            "....kssk....",
            "....kssk....",
            "....kSSk....",
            "....kkkk....",
        },
        // Formen der Sorten (Lesbarkeit 11.12.2026): weiß gefüllt, das Spiel färbt sie mit der Sortenfarbe ein.
        // Erdbeere Dreieck, Pistazie Quadrat, Blaubeere Kreis; so unterscheidbar auch ohne Farbe.
        ["shape_tri"] = new[]
        {
            ".....kk.....",
            ".....kk.....",
            "....kwwk....",
            "....kwwk....",
            "...kwwwwk...",
            "...kwwwwk...",
            "..kwwwwwsk..",
            "..kwwwwwsk..",
            ".kwwwwwwssk.",
            ".kwwwwwsssk.",
            "kkkkkkkkkkkk",
            "kkkkkkkkkkkk",
        },
        ["shape_square"] = new[]
        {
            "............",
            ".kkkkkkkkkk.",
            ".kwwwwwwwwk.",
            ".kwwwwwwwsk.",
            ".kwwwwwwwsk.",
            ".kwwwwwwwsk.",
            ".kwwwwwwwsk.",
            ".kwwwwwwwsk.",
            ".kwwwwwwwsk.",
            ".kssssssssk.",
            ".kkkkkkkkkk.",
            "............",
        },
        ["shape_circle"] = new[]
        {
            "............",
            "....kkkk....",
            "..kkwwwwkk..",
            ".kwwwwwwwwk.",
            ".kwwwwwwwwk.",
            "kwwwwwwwwwsk",
            "kwwwwwwwwwsk",
            ".kwwwwwwwsk.",
            ".kwwwwwwssk.",
            "..kkssssskk.",
            "....kkkk....",
            "............",
        },
        // Pings (11.12.2026): „Hier lang“ (Pfeil), „Achtung“ (Ausrufezeichen), „Tanken“ nutzt „fuel“.
        ["ping_here"] = new[]
        {
            ".....kk.....",
            "....kwwk....",
            "...kwwwwk...",
            "..kwwwwwwk..",
            ".kwwwwwwwwk.",
            "kkkkwwwwkkkk",
            "...kwwwwk...",
            "...kwwwwk...",
            "...kwwwwk...",
            "...kwwwsk...",
            "...kssssk...",
            "...kkkkkk...",
        },
        ["ping_danger"] = new[]
        {
            ".....kk.....",
            "....kyyk....",
            "....kyyk....",
            "...kyrryk...",
            "...kyrryk...",
            "..kyyrryyk..",
            "..kyyrryyk..",
            ".kyyyyyyyyk.",
            ".kyyyrryyyk.",
            "kyyyyrryyyyk",
            "kyyyyyyyyyyk",
            "kkkkkkkkkkkk",
        },
    };
    // ICONS-END

    /// <summary>Symbol je Karte (Id aus <c>res://data/cards/</c>). Unbekannte Karten bekommen den Stern.</summary>
    private static readonly Dictionary<string, string> CardArt = new()
    {
        ["softeis_stufe"] = "cone", ["softeis_tempo"] = "cone", ["waffelrad_plus"] = "waffle", ["streusel_plus"] = "sprinkles",
        ["magnet"] = "magnet", ["panzerung"] = "shield", ["drift_scharfschuetze"] = "crosshair", ["frittenfett"] = "flame",
        ["offenes_verdeck"] = "crosshair", ["kondensator"] = "bolt", ["zweiter_tank"] = "fuel", ["schwerer_unterboden"] = "weight",
        ["lockvogel_bimmel"] = "bell", ["handgranate"] = "holy", ["zuckerschock"] = "candy", ["turbo_modul"] = "flame",
        ["kuehlbox"] = "snow", ["sahne_moerser"] = "mortar", ["moerser_stufe"] = "mortar", ["lautsprecher"] = "speaker",
        ["lautsprecher_stufe"] = "speaker", ["frontschild"] = "shield", ["rammbock_nachlader"] = "ram",
        ["greifhaken_katapult"] = "hook", ["geister_abschlepper"] = "ghost", ["finanzamt_luftschlag"] = "letter",
        ["flammenwaffel"] = "flame", ["hirnfrost_kanone"] = "snow", ["pannendienst"] = "wrench", ["ueberdruck_ventil"] = "bolt",
        ["driftreifen"] = "wheel", ["regenbogen_spur"] = "sprinkles", ["eisbrecher"] = "snow", ["schrottsammler"] = "hook",
        ["abrissbirne"] = "hook", ["glockenspiel"] = "bell", ["bimmel_bass"] = "speaker", ["stammkundschaft"] = "bell",
        ["knallzucker"] = "candy", ["sahne_streubombe"] = "mortar", ["kettenreaktion"] = "bolt",
    };

    private static readonly Dictionary<string, ImageTexture> Cache = new();

    public static bool Has(string name) => Art.ContainsKey(name);

    public static string ForCard(string cardId) => CardArt.TryGetValue(cardId, out var n) ? n : "star";

    /// <summary>Textur in Originalgröße (12 × 12); TextureRect mit <see cref="Rect"/> vergrößert ohne Glätten.</summary>
    public static ImageTexture Get(string name)
    {
        if (Cache.TryGetValue(name, out var tex)) return tex;
        var rows = Art.TryGetValue(name, out var r) ? r : Art["star"];
        var img = Image.CreateEmpty(Size, Size, false, Image.Format.Rgba8);
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                char ch = x < rows[y].Length ? rows[y][x] : '.';
                img.SetPixel(x, y, Palette.TryGetValue(ch, out var c) ? c : Colors.Transparent);
            }
        tex = ImageTexture.CreateFromImage(img);
        Cache[name] = tex;
        return tex;
    }

    private static readonly Dictionary<(string, int), ImageTexture> ScaledCache = new();

    /// <summary>Symbol als vergrößerte Textur (ohne Glätten), etwa für Knopf-Symbole im Menü.</summary>
    public static ImageTexture Scaled(string name, int scale)
    {
        if (ScaledCache.TryGetValue((name, scale), out var tex)) return tex;
        var img = Get(name).GetImage();
        img.Resize(Size * scale, Size * scale, Image.Interpolation.Nearest);
        tex = ImageTexture.CreateFromImage(img);
        ScaledCache[(name, scale)] = tex;
        return tex;
    }

    /// <summary>Symbol als Steuerelement, <paramref name="scale"/>-fach (ganzzahlig, damit die Pixel scharf bleiben).</summary>
    public static TextureRect Rect(string name, int scale, Vector2 position)
    {
        return new TextureRect
        {
            Texture = Get(name),
            Position = position,
            Size = new Vector2(Size * scale, Size * scale),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
    }

    /// <summary>Für Tests: alle Symbole haben 12 Zeilen à 12 Zeichen und nur bekannte Farben.</summary>
    public static IEnumerable<string> Problems()
    {
        foreach (var (name, rows) in Art)
        {
            if (rows.Length != Size) yield return $"{name}: {rows.Length} Zeilen";
            for (int y = 0; y < rows.Length; y++)
            {
                if (rows[y].Length != Size) yield return $"{name}: Zeile {y} hat {rows[y].Length} Zeichen";
                foreach (char ch in rows[y])
                    if (ch != '.' && !Palette.ContainsKey(ch)) yield return $"{name}: unbekannte Farbe „{ch}“";
            }
        }
        foreach (var (card, art) in CardArt)
            if (!Art.ContainsKey(art)) yield return $"Karte {card}: Symbol {art} fehlt";
    }
}
