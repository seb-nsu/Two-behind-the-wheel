using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Core.Race;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Race;

/// <summary>Was am Ende eines Rennens herauskam (nur für die Anzeige).</summary>
/// <param name="Tips">Trinkgeld aus diesem Rennen, 0 = keins gebucht.</param>
public readonly record struct RaceOutcome(int Tips, int Account, bool RaceRecord, bool LapRecord);

/// <summary>Ergebnis: Tabelle in Zielreihenfolge mit Zeit und bester Runde, im Großen Preis dazu Punkte und Gesamtstand.</summary>
public partial class RaceResults : Control
{
    private const float X = 90f, W = 780f, RowTop = 122f, RowHeight = 34f;
    internal const float NameWidth = 250f;

    private Label _title = null!, _sub = null!, _notes = null!, _keys = null!, _headTime = null!, _headLap = null!, _headPoints = null!, _headTotal = null!;
    private readonly List<(ColorRect Row, Label Place, ColorRect Swatch, Label Name, Label Time, Label Lap, Label Points, Label Total)> _rows = new();
    private TextureRect _trophy = null!;

    public RaceResults()
    {
        Size = new Vector2(960, 540);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Ready()
    {
        AddChild(new ColorRect { Size = Size, Color = new Color(0.1f, 0.07f, 0.15f, 0.62f), MouseFilter = MouseFilterEnum.Ignore });
        HudStyle.Panel(this, new Vector2(X, 24), new Vector2(W, 440), HudStyle.PlateBox(bg: new Color(0.11f, 0.08f, 0.17f, 0.93f)));
        _trophy = PixelIcons.Rect("trophy", 4, new Vector2(X + 16, 34));
        AddChild(_trophy);
        _title = HudStyle.Label(this, new Vector2(X + 76, 30), new Vector2(W - 92, 38), 26, HudStyle.Gold, outline: 6);
        _sub = HudStyle.Label(this, new Vector2(X + 76, 66), new Vector2(W - 92, 22), 13, HudStyle.Mint);
        _headTime = Head(X + 340, 100);
        _headLap = Head(X + 450, 110);
        _headPoints = Head(X + 570, 80);
        _headTotal = Head(X + 655, 110);
        for (int i = 0; i < 6; i++)
        {
            float y = RowTop + i * RowHeight;
            var row = Block(new Vector2(X + 8, y), new Vector2(W - 16, RowHeight - 3), Colors.Transparent);
            var place = HudStyle.Label(this, new Vector2(X + 14, y), new Vector2(34, RowHeight - 3), 20, HudStyle.Cream, HorizontalAlignment.Right);
            var swatch = Block(new Vector2(X + 58, y + 9), new Vector2(13, 13), Colors.White);
            var name = HudStyle.Label(this, new Vector2(X + 82, y), new Vector2(NameWidth, RowHeight - 3), 15, HudStyle.Cream);
            _rows.Add((row, place, swatch, name, Cell(X + 340, y, 100), Cell(X + 450, y, 110), Cell(X + 570, y, 80), Cell(X + 655, y, 110)));
        }
        _notes = HudStyle.Label(this, new Vector2(X + 20, 334), new Vector2(W - 40, 122), 15, HudStyle.Mint, HorizontalAlignment.Center);
        _notes.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _keys = HudStyle.Label(this, new Vector2(20, 476), new Vector2(920, 40), 13, HudStyle.Cream, HorizontalAlignment.Center);
        _keys.AutowrapMode = TextServer.AutowrapMode.WordSmart;
    }

    private Label Head(float x, float w) => HudStyle.Label(this, new Vector2(x, 98), new Vector2(w, 20), 11, HudStyle.Dim, HorizontalAlignment.Center, 3);
    private Label Cell(float x, float y, float w) => HudStyle.Label(this, new Vector2(x, y), new Vector2(w, RowHeight - 3), 15, HudStyle.Cream, HorizontalAlignment.Center);

    private ColorRect Block(Vector2 pos, Vector2 size, Color c)
    {
        var r = new ColorRect { Position = pos, Size = size, Color = c, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(r);
        return r;
    }

    /// <param name="mine">Wagen, für die der Titel gilt (der eigene; bei zwei Wagen am selben Rechner beide).</param>
    /// <param name="tags">Zusatz hinter dem Namen je Wagen („Du“, „Spieler 1“), leer = keiner.</param>
    public void Show(RaceSimulation sim, IReadOnlyList<int> mine, IReadOnlyList<string> tags, GrandPrix? cup, RaceOutcome outcome, bool waitForHost)
    {
        int best = mine[0];
        foreach (int i in mine) if (sim.Racers[i].Place < sim.Racers[best].Place) best = i;
        bool finale = cup is { Finished: true };
        int place = finale ? cup!.PlaceOf(best) : sim.Racers[best].Place;
        if (finale) foreach (int i in mine) place = Mathf.Min(place, cup!.PlaceOf(i));
        _title.Text = finale ? Loc.F(place == 1 ? "RACE_CUP_WON" : "RACE_CUP_PLACE", place) : Loc.F("RACE_RESULT_TITLE", place);
        _trophy.Modulate = place switch { 1 => Colors.White, 2 => new Color(0.75f, 0.8f, 0.95f), 3 => new Color(0.9f, 0.6f, 0.45f), _ => new Color(0.35f, 0.32f, 0.42f) };
        _sub.Text = Loc.T(RaceTracks.NameKey(sim.Track.Id)) + (cup == null ? "" : " · " + Loc.F("RACE_CUP_RACE", cup.Done, cup.Tracks.Count));

        _headTime.Text = Loc.T("RACE_COL_TIME");
        _headLap.Text = Loc.T("RACE_COL_LAP");
        _headPoints.Text = cup == null ? "" : Loc.T("RACE_COL_POINTS");
        _headTotal.Text = cup == null ? "" : Loc.T("RACE_COL_TOTAL");
        // Nach dem letzten Lauf zählt der Gesamtstand, sonst die Zielreihenfolge.
        var order = new List<int>();
        if (finale) order.AddRange(cup!.Standings());
        else foreach (var r in sim.Order) order.Add(r.Index);
        for (int i = 0; i < _rows.Count; i++)
        {
            var (row, pl, swatch, name, time, lap, points, total) = _rows[i];
            var r = sim.Racers[order[i]];
            row.Color = r.IsHuman ? new Color(r.Index == 0 ? HudStyle.Gold : HudStyle.P2, 0.22f) : new Color(1f, 1f, 1f, i % 2 == 0 ? 0.04f : 0f);
            pl.Text = $"{i + 1}.";
            swatch.Color = RaceCarView.ColorOf(r.Spec.Id);
            name.Text = Loc.T(r.Spec.NameKey) + (tags[r.Index].Length > 0 ? $" ({tags[r.Index]})" : "");
            time.Text = r.Finished ? RaceHud.FormatTime(r.FinishTime) : "–"; // noch unterwegs
            lap.Text = r.BestLap > 0f ? RaceHud.FormatTime(r.BestLap) : "–";
            points.Text = cup == null ? "" : "+" + cup.LastOf(r.Index);
            total.Text = cup == null ? "" : cup.TotalOf(r.Index).ToString();
        }

        var notes = new List<string>();
        if (outcome.RaceRecord) notes.Add(Loc.T("RACE_NEW_RECORD"));
        if (outcome.LapRecord) notes.Add(Loc.T("RACE_NEW_LAP_RECORD"));
        if (outcome.Tips > 0) notes.Add(Loc.F("RACE_TIPS", outcome.Tips, outcome.Account));
        if (cup is { Finished: false }) notes.Add(Loc.F("RACE_CUP_NEXT", Loc.T(RaceTracks.NameKey(cup.Current))));
        _notes.Text = string.Join("\n", notes);
        _keys.Text = waitForHost ? Loc.T("RACE_RESULT_KEYS_ONLINE") : Loc.T(cup is { Finished: false } ? "RACE_RESULT_KEYS_CUP" : "RACE_RESULT_KEYS");
    }

    /// <summary>Für den Texte-Check: Texte bleiben in ihren Spalten.</summary>
    public IEnumerable<string> LayoutIssues()
    {
        if (!IsVisibleInTree()) yield break;
        foreach (var r in _rows)
            if (r.Name.Size.X > NameWidth + 1f) yield return $"Name „{r.Name.Text}“ {r.Name.Size.X:0} px breit statt höchstens {NameWidth:0}";
        foreach (var (l, w) in new[] { (_headTime, 100f), (_headLap, 110f), (_headPoints, 80f), (_headTotal, 110f) })
            if (l.Size.X > w + 1f) yield return $"Spalte „{l.Text}“ {l.Size.X:0} px breit statt höchstens {w:0}";
        if (_notes.Size.Y > 123f) yield return $"Hinweise {_notes.Size.Y:0} px hoch statt höchstens 122";
    }
}
