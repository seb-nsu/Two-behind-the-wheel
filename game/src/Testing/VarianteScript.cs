using System.Linq;
using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Release;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.Core.World;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Build-Varianten (Plan 4.1, 4.10, 10.12.2026): <c>--varianten-test --variante=demo --biom=vulkan --wagen=muell</c> prüft,
/// dass die Demo trotzdem Strand und Eiswagen fährt, das Menü weitere Modi, Wagen und Biome ausblendet und das Ende
/// Wunschliste und Duo-Karte anbietet (ohne App-ID nur ein Hinweis). Mit <c>--variante=friendspass</c>: Das Menü bietet
/// nur Beitreten an.
/// </summary>
internal sealed class VarianteScript : RunScript
{
    private const uint MenuAt = 10, WreckAt = 30, Limit = 900;
    private bool _menuOk, _clampOk;
    private uint _endTick;
    private ulong _endMs;
    private int _stage;
    private string _menuReport = "";

    public VarianteScript(Main main) : base(main) { }

    public override bool Fill(uint t, PlayerInputPacket[] packets)
    {
        packets[0] = new PlayerInputPacket { Tick = t };
        packets[1] = new PlayerInputPacket { Tick = t };
        return true;
    }

    private string[] Page(MenuPage page)
    {
        Main.OpenMenuForTest(MenuPage.Main, page == MenuPage.Main ? null : page);
        var ids = Main.Menu!.Entries.ToArray();
        Main.CloseMenuForTest();
        return ids;
    }

    public override void Frame()
    {
        if (Engine.GetPhysicsFrames() != MenuAt) return;
        var v = BuildInfo.Variant;
        var main = Page(MenuPage.Main);
        var play = Page(MenuPage.Play);
        var online = Page(MenuPage.Online);
        var workshop = Page(MenuPage.Workshop);
        _menuReport = $"haupt={string.Join(",", main)} schicht={string.Join(",", play)} online={string.Join(",", online)}";
        if (v == BuildVariant.Demo)
        {
            _clampOk = NetSession.Biome == BiomeId.Beach && NetSession.Vehicle == VehicleKind.IceCreamTruck;
            _menuOk = main.SequenceEqual(new[] { MainMenu.Play, MainMenu.Workshop, MainMenu.Settings, MainMenu.Wishlist, MainMenu.Quit })
                      && play.SequenceEqual(new[] { MainMenu.Single, MainMenu.Couch, MainMenu.Online, MainMenu.SoloStyle, MainMenu.Back })
                      && online.Length == 4
                      && !workshop.Any(id => id.StartsWith(MainMenu.FleetPrefix)) && workshop.Contains(MainMenu.DuoImage);
        }
        else if (v == BuildVariant.FriendsPass)
        {
            _clampOk = true; // Inhalte kommen vom Host
            _menuOk = main.SequenceEqual(new[] { MainMenu.Play, MainMenu.Settings, MainMenu.Wishlist, MainMenu.Quit })
                      && play.SequenceEqual(new[] { MainMenu.Online, MainMenu.Back })
                      && online.SequenceEqual(new[] { MainMenu.JoinLan, MainMenu.Back });
        }
        else
        {
            _clampOk = true;
            _menuOk = !main.Contains(MainMenu.Wishlist) && main.Contains(MainMenu.Modes);
        }
    }

    private void Press(Key k) => Main._UnhandledInput(new InputEventKey { PhysicalKeycode = k, Pressed = true });

    public override void Check(uint t)
    {
        var m = Main;
        var v = BuildInfo.Variant;
        if (t == WreckAt) m.Combat.Resources.TakeDamage(m.Combat.Resources.MaxHp * 10f);
        if (_endTick == 0 && m.EndAnnounced)
        {
            _endTick = t;
            _endMs = Time.GetTicksMsec();
            // Sofort nach dem Ende zählt Enter noch nicht (gehaltener Knopf aus dem Spiel).
            Press(Key.Enter);
            _stage = m.LastWishlistUrl == null ? 1 : -1;
        }
        bool wishlist = BuildRules.ShowsWishlist(v);
        if (_stage == 1 && Time.GetTicksMsec() > _endMs + 1700)
        {
            Press(Key.Enter);
            Press(Key.B);
            _stage = 2;
        }
        bool done = _stage == 2 && t > _endTick + 150 || _stage == 1 && !wishlist && t > _endTick + 150;
        if (!done && t < Limit) return;

        string end = m.EndTextForTest();
        bool endOk = _endTick != 0 && (wishlist
            ? end.Contains(Loc.T("WISHLIST_SOON")) && m.LastWishlistUrl == "" && end.Contains(Loc.T("MENU_HQ_DUO_IMAGE_FAILED")) && m.Hud.BannerText == end
            : !end.Contains(Loc.T("DEMO_END")) && m.LastWishlistUrl == null);
        bool ok = _menuOk && _clampOk && endOk && _stage >= 1;
        string report = $"variante={BuildRules.Slug(v)} menue={_menuOk} biom-wagen={_clampOk}({NetSession.Biome}/{NetSession.Vehicle}) ende={endOk} stufe={_stage} wunschliste=\"{m.LastWishlistUrl}\" {_menuReport}";
        if (ok) GD.Print($"VARIANTEN-TEST OK: {t} Ticks. {report}");
        else GD.PrintErr($"VARIANTEN-TEST FEHLER: {report}");
        m.GetTree().Quit(ok ? 0 : 1);
    }
}
