namespace ZweiAmSteuer.Core.Release;

/// <summary>
/// Verweise auf die Steam-Seite der Vollversion (Wunschliste am Demo-Ende, Plan 4.10). Die App-ID gibt es erst mit dem
/// Partnerkonto (S-01/4.4). Bis dahin ist sie 0, und das Spiel zeigt den Hinweis ohne Link.
/// </summary>
public static class StoreLinks
{
    /// <summary>App-ID der Vollversion auf Steam. Nach dem Anlegen der App hier eintragen.</summary>
    public const uint FullGameAppId = 0;

    /// <summary>Web-Adresse der Store-Seite, null ohne App-ID.</summary>
    public static string? StoreUrl(uint appId) => appId == 0 ? null : $"https://store.steampowered.com/app/{appId}/";

    /// <summary>Adresse für den Steam-Client (öffnet die Seite im Client statt im Browser), null ohne App-ID.</summary>
    public static string? SteamClientUrl(uint appId) => appId == 0 ? null : $"steam://store/{appId}";
}
