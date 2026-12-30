using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Core.Race;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Race;

/// <summary>Wer mitfährt: allein, zu zweit in einem oder zwei Wagen, am selben Rechner oder online.</summary>
public enum RaceParty { Solo, SharedCar, TwoCars, OnlineShared, OnlineTwoCars }

/// <summary>Zeilen der Auswahl, von oben nach unten.</summary>
public enum RaceRow { Mode, Party, Track, CarA, CarB, Start }

/// <summary>Was in der Auswahl steht.</summary>
public readonly record struct RaceChoice(bool Cup, RaceParty Party, RaceTrackId Track, RaceVehicleId CarA, RaceVehicleId CarB, RaceRow Row, int Devices)
{
    public bool TwoCars => Party is RaceParty.TwoCars or RaceParty.OnlineTwoCars;
    public bool Online => Party is RaceParty.OnlineShared or RaceParty.OnlineTwoCars;
    /// <summary>Zu zweit an einem Rechner braucht zwei Geräte.</summary>
    public bool NeedsDevice => Party is RaceParty.SharedCar or RaceParty.TwoCars && Devices < 2;
}

/// <summary>
/// Auswahl vor dem Rennen (30.12.2026, vorher ein Textblock): links die Zeilen und die Werte des Wagens, rechts der
/// drehende Wagen und die Strecke mit Karte und Bestzeiten. Bedient wird sie von <see cref="RaceMain"/>.
/// </summary>
public partial class RaceSelect : Control
{
    private const float LeftX = 20f, LeftW = 440f, RightX = 474f, RightW = 466f;

    private readonly List<(ColorRect Mark, Label Name, Label Value)> _rows = new();
    private Label _party = null!, _carTitle = null!, _carText = null!, _trackName = null!, _trackText = null!, _record = null!, _keys = null!, _notice = null!, _cups = null!;
    private Label _nameA = null!, _nameB = null!;
    private RaceCarPreview _carA = null!, _carB = null!;
    private RaceMiniMap _map = null!;
    private RaceTrackId? _mapOf;

    internal const float ValueWidth = 270f, NameWidth = 134f, InfoWidth = LeftW - 24f, InfoHeight = 166f, TrackTextWidth = RightW - 192f, TrackTextHeight = 104f;

    public RaceSelect()
    {
        Size = new Vector2(960, 540);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Ready()
    {
        AddChild(new ColorRect { Size = Size, Color = Color.FromHtml("#251a36"), MouseFilter = MouseFilterEnum.Ignore });
        // Zielflaggen-Streifen oben, damit der Schirm nach Rennen aussieht.
        for (int i = 0; i < 80; i++)
            AddChild(new ColorRect { Position = new Vector2(i * 12, i % 2 * 5), Size = new Vector2(12, 5), Color = HudStyle.Cream, MouseFilter = MouseFilterEnum.Ignore });
        AddChild(PixelIcons.Rect("flag", 2, new Vector2(LeftX, 17)));
        HudStyle.Label(this, new Vector2(LeftX + 32, 14), new Vector2(420, 30), 22, HudStyle.Gold).Name = "Titel";
        _cups = HudStyle.Label(this, new Vector2(RightX, 16), new Vector2(RightW, 26), 13, HudStyle.Gold, HorizontalAlignment.Right);

        HudStyle.Panel(this, new Vector2(LeftX, 50), new Vector2(LeftW, 226), HudStyle.PlateBox());
        for (int i = 0; i < 6; i++)
        {
            float y = 57 + i * 28;
            var mark = new ColorRect { Position = new Vector2(LeftX + 5, y), Size = new Vector2(LeftW - 10, 26), MouseFilter = MouseFilterEnum.Ignore };
            AddChild(mark);
            var name = HudStyle.Label(this, new Vector2(LeftX + 14, y), new Vector2(NameWidth, 26), 14, HudStyle.Dim, outline: 3);
            var value = HudStyle.Label(this, new Vector2(LeftX + LeftW - ValueWidth - 12, y), new Vector2(ValueWidth, 26), 14, HudStyle.Cream, HorizontalAlignment.Center, 3);
            _rows.Add((mark, name, value));
        }
        _party = Wrapped(new Vector2(LeftX + 12, 227), new Vector2(InfoWidth, 46), 11, HudStyle.Mint);

        HudStyle.Panel(this, new Vector2(LeftX, 286), new Vector2(LeftW, 204), HudStyle.PlateBox());
        _carTitle = HudStyle.Label(this, new Vector2(LeftX + 12, 290), new Vector2(InfoWidth, 24), 15, HudStyle.Gold);
        _carText = Wrapped(new Vector2(LeftX + 12, 316), new Vector2(InfoWidth, InfoHeight), 12, HudStyle.Cream);

        HudStyle.Panel(this, new Vector2(RightX, 50), new Vector2(RightW, 226), HudStyle.PlateBox(bg: new Color(0.17f, 0.12f, 0.26f, 0.95f)));
        _carA = Preview();
        _carB = Preview();
        _nameA = HudStyle.Label(this, default, new Vector2(100, 24), 14, HudStyle.Gold, HorizontalAlignment.Center);
        _nameB = HudStyle.Label(this, default, new Vector2(100, 24), 14, HudStyle.P2, HorizontalAlignment.Center);

        HudStyle.Panel(this, new Vector2(RightX, 286), new Vector2(RightW, 204), HudStyle.PlateBox());
        _map = new RaceMiniMap { Position = new Vector2(RightX + 10, 296), Size = new Vector2(164, 184) };
        AddChild(_map);
        _trackName = HudStyle.Label(this, new Vector2(RightX + 184, 290), new Vector2(TrackTextWidth, 24), 15, HudStyle.Gold);
        _trackText = Wrapped(new Vector2(RightX + 184, 316), new Vector2(TrackTextWidth, TrackTextHeight), 11, HudStyle.Cream);
        _record = Wrapped(new Vector2(RightX + 184, 424), new Vector2(TrackTextWidth, 60), 12, HudStyle.Mint);

        _keys = HudStyle.Label(this, new Vector2(LeftX, 500), new Vector2(920, 24), 12, HudStyle.Dim, HorizontalAlignment.Center);
        _notice = HudStyle.Label(this, new Vector2(130, 214), new Vector2(700, 90), 20, HudStyle.Gold, HorizontalAlignment.Center, 6);
        _notice.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _notice.AddThemeStyleboxOverride("normal", HudStyle.PlateBox(HudStyle.Gold, HudStyle.Ink, 3));
        _notice.Visible = false;
    }

    private RaceCarPreview Preview()
    {
        var p = new RaceCarPreview();
        AddChild(p);
        return p;
    }

    private Label Wrapped(Vector2 pos, Vector2 size, int font, Color color)
    {
        var l = HudStyle.Label(this, pos, size, font, color, outline: 3);
        l.VerticalAlignment = VerticalAlignment.Top;
        l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return l;
    }

    /// <summary>Meldung quer über der Auswahl (Warten auf die Gegenseite, fehlendes Gerät); null = weg.</summary>
    public void Notice(string? text)
    {
        _notice.Visible = text != null;
        _notice.Text = text ?? "";
    }

    public void Refresh(RaceChoice c)
    {
        GetNode<Label>("Titel").Text = Loc.T("RACE_SELECT_TITLE");
        _keys.Text = Loc.T("RACE_SELECT_KEYS");
        var records = RaceRecordStore.Records;
        _cups.Text = records.Cups > 0 ? Loc.F("RACE_CUPS", records.Cups) : "";
        foreach (var row in System.Enum.GetValues<RaceRow>())
        {
            var (mark, name, value) = _rows[(int)row];
            bool on = row == c.Row, off = row == RaceRow.CarB && !c.TwoCars;
            mark.Color = on ? new Color(HudStyle.Gold, 0.24f) : Colors.Transparent;
            name.Text = row == RaceRow.Start ? "" : Loc.T(RowKey(row, c));
            name.AddThemeColorOverride("font_color", on ? HudStyle.Cream : HudStyle.Dim);
            value.Text = off ? "–" : on && row != RaceRow.Start ? $"‹  {ValueText(row, c)}  ›" : ValueText(row, c);
            value.AddThemeColorOverride("font_color", off ? HudStyle.Dim : on ? HudStyle.Gold : HudStyle.Cream);
        }
        _party.Text = PartyText(c);
        _party.AddThemeColorOverride("font_color", c.NeedsDevice ? HudStyle.Orange : HudStyle.Mint);

        var shown = c.Row == RaceRow.CarB && c.TwoCars ? c.CarB : c.CarA;
        var spec = RaceVehicles.Get(shown);
        _carTitle.Text = Loc.T(spec.NameKey) + (spec.HomeTrack == c.Track ? "  ★ " + Loc.T("RACE_HOME_HERE") : "");
        _carText.Text = CarText(spec);

        _carB.Visible = _nameB.Visible = c.TwoCars;
        float w = c.TwoCars ? RightW / 2f : RightW;
        Place(_carA, _nameA, RightX, w, c.CarA);
        if (c.TwoCars) Place(_carB, _nameB, RightX + w, w, c.CarB);

        if (_mapOf != c.Track) { _mapOf = c.Track; _map.Show(RaceTracks.Create(c.Track)); }
        _trackName.Text = Loc.T(RaceTracks.NameKey(c.Track));
        _trackText.Text = Loc.T(RaceTracks.NameKey(c.Track) + "_TEXT");
        _record.Text = RecordText(records, c.Track);
    }

    private static void Place(RaceCarPreview view, Label name, float x, float w, RaceVehicleId car)
    {
        view.Position = new Vector2(x + 4, 54);
        view.Size = new Vector2(w - 8, 192);
        view.ShowCar(car);
        name.Position = new Vector2(x, 248);
        name.Size = new Vector2(w, 24);
        name.Text = Loc.T(RaceVehicles.Get(car).NameKey);
    }

    internal static string RowKey(RaceRow row, RaceChoice c) => row switch
    {
        RaceRow.Mode => "RACE_ROW_MODE",
        RaceRow.Party => "RACE_ROW_PARTY",
        RaceRow.Track => c.Cup ? "RACE_ROW_FIRST_TRACK" : "RACE_ROW_TRACK",
        RaceRow.CarA => c.TwoCars ? "RACE_ROW_CAR_A" : "RACE_ROW_CAR",
        _ => "RACE_ROW_CAR_B",
    };

    internal static string ValueText(RaceRow row, RaceChoice c) => row switch
    {
        RaceRow.Mode => Loc.T(c.Cup ? "RACE_MODE_CUP" : "RACE_MODE_SINGLE"),
        RaceRow.Party => Loc.T("RACE_PARTY_" + c.Party.ToString().ToUpperInvariant()),
        RaceRow.Track => Loc.T(RaceTracks.NameKey(c.Track)),
        RaceRow.CarA => Loc.T(RaceVehicles.Get(c.CarA).NameKey),
        RaceRow.CarB => Loc.T(RaceVehicles.Get(c.CarB).NameKey),
        _ => Loc.T(c.Online ? "RACE_ROW_HOST" : "RACE_ROW_START"),
    };

    internal static string PartyText(RaceChoice c) =>
        c.NeedsDevice ? Loc.T("RACE_NEEDS_DEVICE") : Loc.T("RACE_SEATS_" + c.Party.ToString().ToUpperInvariant());

    internal static string CarText(RaceVehicleSpec spec)
    {
        string home = spec.HomeTrack is { } h ? Loc.T(RaceTracks.NameKey(h)) : Loc.T("RACE_HOME_OPEN");
        return Loc.T("RACE_FEEL_" + spec.Key) + "\n"
            + Loc.T("RACE_LABEL_PERK") + Loc.T(spec.PerkKey) + " – " + Loc.T(spec.PerkKey + "_TEXT") + "\n"
            + Loc.T("RACE_LABEL_SPECIAL") + Loc.T(spec.SpecialKey) + " – " + Loc.T(spec.SpecialKey + "_TEXT") + "\n"
            + Loc.T("RACE_LABEL_HOME") + home;
    }

    private static string RecordText(RaceRecords records, RaceTrackId track)
    {
        if (records.BestRace(track) is not { } race) return Loc.T("RACE_NO_RECORD");
        string text = Loc.F("RACE_RECORD_RACE", RaceHud.FormatTime(race.Seconds), Loc.T(RaceVehicles.Get(race.Vehicle).NameKey));
        if (records.BestLap(track) is { } lap)
            text += "\n" + Loc.F("RACE_RECORD_LAP", RaceHud.FormatTime(lap.Seconds), Loc.T(RaceVehicles.Get(lap.Vehicle).NameKey));
        return text;
    }

    /// <summary>Für den Texte-Check: Texte bleiben in ihren Tafeln.</summary>
    public IEnumerable<string> LayoutIssues()
    {
        if (!IsVisibleInTree()) yield break;
        if (_carText.Size.Y > InfoHeight + 1f) yield return $"Wagentext {_carText.Size.Y:0} px hoch statt höchstens {InfoHeight:0}";
        if (_trackText.Size.Y > TrackTextHeight + 1f) yield return $"Streckentext {_trackText.Size.Y:0} px hoch statt höchstens {TrackTextHeight:0}";
        if (_party.Size.Y > 47f) yield return $"Hinweis zur Besetzung {_party.Size.Y:0} px hoch statt höchstens 46";
        foreach (var (_, name, value) in _rows)
        {
            if (name.Size.X > NameWidth + 1f) yield return $"Zeile „{name.Text}“ {name.Size.X:0} px breit statt höchstens {NameWidth:0}";
            if (value.Size.X > ValueWidth + 1f) yield return $"Wert „{value.Text}“ {value.Size.X:0} px breit statt höchstens {ValueWidth:0}";
        }
    }
}
