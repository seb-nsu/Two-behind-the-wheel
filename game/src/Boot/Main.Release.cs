using System.Linq;
using Godot;
using ZweiAmSteuer.CameraRig;
using ZweiAmSteuer.Controls;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Release;
using ZweiAmSteuer.Core.World;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.UI;
using ZweiAmSteuer.Core.Run;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Steam-Vorarbeit ohne Konto (10.12.2026): Fotomodus mit Kamerafahrten (Plan 3.23), Build-Varianten im Menü (4.1) und
/// das Demo-Ende mit Wunschliste und Duo-Karte (4.10).
/// </summary>
public partial class Main
{
    private PhotoMode _photo = null!;
    private ulong _endShownMs;
    /// <summary>Tasten auf dem Endbildschirm erst nach dieser Zeit, damit ein gehaltener Knopf aus dem Spiel nichts auslöst.</summary>
    private const ulong EndKeysDelayMs = 1500;

    /// <summary>Fotomodus (für Tests).</summary>
    internal PhotoMode Photo => _photo;

    /// <summary>Wunschliste zuletzt geöffnet: die Adresse, oder "" ohne App-ID (für Tests). Null: noch nicht gedrückt.</summary>
    internal string? LastWishlistUrl { get; private set; }

    /// <summary>Fotomodus an und das Spiel eingefroren: Die Simulation steht.</summary>
    private bool PhotoFrozen => _photo is { Active: true, Live: false };

    private void InitRelease()
    {
        _photo = new PhotoMode { Name = "Fotomodus" };
        AddChild(_photo);
        _photo.Toggled += on =>
        {
            _hud.Visible = !on && !InMenu;
            _aimMarker.Visible = !on;
            _draftView.Suppressed = on;
            if (on) _draftView.Visible = false;
        };
    }

    private void MarkEnd() => _endShownMs = Time.GetTicksMsec();

    /// <summary>P (Fotomodus) und die Tasten des Demo-Endes. True: Ereignis verbraucht.</summary>
    private bool HandleReleaseInput(InputEvent e)
    {
        if (InputActions.Pressed(e, InputActions.PhotoMode))
        {
            TogglePhoto();
            return true;
        }
        if (!_endAnnounced || !BuildRules.ShowsWishlist(BuildInfo.Variant) || Time.GetTicksMsec() < _endShownMs + EndKeysDelayMs) return false;
        if (InputActions.Pressed(e, InputActions.Wishlist))
        {
            OpenWishlist();
            return true;
        }
        if (InputActions.Pressed(e, InputActions.ShareCard))
        {
            SaveEndDuoCard();
            return true;
        }
        return false;
    }

    /// <summary>Fotomodus an/aus. Nur lokal: Online gibt es keine Pause, und das Bild des Partners stünde nicht.</summary>
    internal void TogglePhoto()
    {
        if (_photo.Active) { _photo.Exit(); return; }
        if (_mode != SessionMode.Local)
        {
            _hud.Flash(Loc.T("PHOTO_LOCAL_ONLY"), 2.5, MessagePriority.System);
            return;
        }
        _photo.Enter(GetNode<Camera3D>("CameraRig/Camera3D"), _vehicle);
    }

    // ---------- Build-Varianten (Plan 4.1) ----------

    /// <summary>Menüeinträge je Variante: Die Demo blendet weitere Modi, Wagen und Biome aus, der Friend's Pass alles außer Beitreten.</summary>
    private bool MenuEntryVisible(string id)
    {
        var v = BuildInfo.Variant;
        if (v == BuildVariant.Full) return id != MainMenu.Wishlist;
        return id switch
        {
            MainMenu.Single => BuildInfo.Allows(PlayMode.Single),
            MainMenu.Couch => BuildInfo.Allows(PlayMode.Couch),
            MainMenu.Online => BuildInfo.Allows(PlayMode.OnlineHost) || BuildInfo.Allows(PlayMode.OnlineJoin),
            MainMenu.HostSteam or MainMenu.HostLan or MainMenu.ZmHostSteam or MainMenu.ZmHostLan => BuildInfo.Allows(PlayMode.OnlineHost),
            MainMenu.JoinLan => BuildInfo.Allows(PlayMode.OnlineJoin),
            MainMenu.Race => BuildInfo.Allows(PlayMode.Race),
            MainMenu.ZombieMaster => BuildInfo.Allows(PlayMode.ZombieMaster),
            MainMenu.Duel => BuildInfo.Allows(PlayMode.Duel),
            MainMenu.Modes => BuildInfo.Allows(PlayMode.Race) || BuildInfo.Allows(PlayMode.ZombieMaster) || BuildInfo.Allows(PlayMode.Duel),
            MainMenu.Workshop => BuildInfo.Allows(PlayMode.HeadOffice),
            MainMenu.Vehicle => Core.Vehicle.Vehicles.Playable.Count(k => BuildRules.AllowsVehicle(v, k)) > 1 && BuildInfo.Allows(PlayMode.Single),
            MainMenu.Biome => Biomes.Playable.Count(b => BuildRules.AllowsBiome(v, b)) > 1 && BuildInfo.Allows(PlayMode.Single),
            // Schichten (Plan 7.3) gibt es nur in der Vollversion; die Demo fährt immer Frühschicht, im Friend's Pass gilt die des Gastgebers.
            MainMenu.Shift => false,
            // Solo-Steuerung (11.12.2026) nur, wo man allein spielen kann.
            MainMenu.SoloStyle => BuildInfo.Allows(PlayMode.Single),
            MainMenu.Wishlist => BuildRules.ShowsWishlist(v),
            _ when id.StartsWith(MainMenu.FleetPrefix) => FleetVehicle(id[MainMenu.FleetPrefix.Length..]) is { } k && BuildRules.AllowsVehicle(v, k),
            _ => true,
        };
    }

    private string WishlistDetail() => BuildInfo.Variant == BuildVariant.FriendsPass
        ? Loc.T("MENU_WISHLIST_DETAIL_PASS")
        : Loc.T("MENU_WISHLIST_DETAIL");

    /// <summary>
    /// Store-Seite der Vollversion öffnen: im Steam-Overlay, wenn Steam läuft, sonst im Browser. Ohne App-ID (bis zum
    /// Partnerkonto) nur ein Hinweis.
    /// </summary>
    private void OpenWishlist()
    {
        uint app = StoreLinks.FullGameAppId;
        string? url = StoreLinks.StoreUrl(app);
        LastWishlistUrl = url ?? "";
        if (url == null)
        {
            // Nach Rundenende nimmt das HUD keine Banner mehr an: Der Hinweis ersetzt dort die Wunschlisten-Zeile.
            if (_endAnnounced)
            {
                _endWishText = Loc.T("WISHLIST_SOON");
                _hud.ShowEnd(EndText());
            }
            else _hud.Flash(Loc.T("WISHLIST_SOON"), 3.0, MessagePriority.System);
            return;
        }
        if (_script != null) return; // Tests öffnen nichts.
        if (SteamTransport.Available)
            Steamworks.SteamFriends.ActivateGameOverlayToStore(new Steamworks.AppId_t(app), Steamworks.EOverlayToStoreFlag.k_EOverlayToStoreFlag_None);
        else OS.ShellOpen(url);
    }

    /// <summary>Text unter dem Endbericht in Demo und Friend's Pass: Wunschliste und Duo-Karte (Plan 4.10).</summary>
    private string DemoEndText()
    {
        if (!BuildRules.ShowsWishlist(BuildInfo.Variant)) return "";
        string share = _endCardText ?? Loc.T("DEMO_END_KEYS");
        return "\n\n" + (_endWishText ?? Loc.T("DEMO_END")) + "\n" + share;
    }

    private string? _endCardText;
    private string? _endWishText;

    /// <summary>Duo-Karte am Demo-Ende speichern; der Endtext zeigt danach den Pfad.</summary>
    private async void SaveEndDuoCard()
    {
        string? path = await DuoCard.Save(this, DuoCardLines(), Loc.T("DUO_TITLE"));
        if (!IsInsideTree()) return;
        LastDuoImage = path;
        _endCardText = path != null ? Loc.F("MENU_HQ_DUO_IMAGE_SAVED", ProjectSettings.GlobalizePath(path)) : Loc.T("MENU_HQ_DUO_IMAGE_FAILED");
        _hud.ShowEnd(EndText());
        if (path != null && _script == null) OS.ShellShowInFileManager(ProjectSettings.GlobalizePath(path));
    }
}
