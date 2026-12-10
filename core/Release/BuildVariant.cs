using System;
using System.Collections.Generic;
using System.Linq;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.Core.Release;

/// <summary>
/// Build-Varianten aus einem Code-Stand (Plan 4.1): Vollversion, kostenlose Demo und Friend's Pass. Welche Variante
/// läuft, entscheidet das Export-Preset über ein Feature-Tag (<c>demo</c> bzw. <c>friendspass</c>); zum Testen geht es
/// auch mit <c>--variante=demo</c>.
/// </summary>
public enum BuildVariant
{
    Full,
    /// <summary>Demo (GDD 14): ein Biom (Strand), ein Fahrzeug (Eiswagen), Kampagne allein, zu zweit und online.</summary>
    Demo,
    /// <summary>
    /// Friend's Pass (GDD 14): tritt nur einer Online-Runde bei, hostet nicht, spielt nicht lokal und hat keinen eigenen
    /// Fortschritt. Die Besitzprüfung des Hosts folgt mit 4.3, sobald Valve geantwortet hat (4.2).
    /// </summary>
    FriendsPass,
}

/// <summary>Was man im Hauptmenü starten kann. Die Varianten schalten Einträge frei oder blenden sie aus.</summary>
public enum PlayMode
{
    Single,
    Couch,
    OnlineHost,
    OnlineJoin,
    Race,
    ZombieMaster,
    Duel,
    /// <summary>Firmenzentrale mit Werkstatt, Fuhrpark und Kartenpool (Meta-Fortschritt).</summary>
    HeadOffice,
}

/// <summary>
/// Regeln je Variante, ohne Godot. Die Demo-Regel aus GDD 14 gilt: Die Demo zeigt nichts, was der Early Access nicht
/// hält. Sie lässt deshalb nur weg und bekommt keine eigenen Werte.
/// </summary>
public static class BuildRules
{
    /// <summary>Feature-Tags in den Export-Presets (<c>custom_features</c>).</summary>
    public const string DemoFeature = "demo";
    public const string FriendsPassFeature = "friendspass";
    public const string ArgPrefix = "--variante=";

    /// <summary>Biom und Wagen der Demo.</summary>
    public const BiomeId DemoBiome = BiomeId.Beach;
    public const VehicleKind DemoVehicle = VehicleKind.IceCreamTruck;

    /// <summary>Name aus Kommandozeile oder Konfiguration; Unbekanntes und leer ist die Vollversion.</summary>
    public static BuildVariant Parse(string? s) => s?.Trim().ToLowerInvariant() switch
    {
        "demo" => BuildVariant.Demo,
        "friendspass" or "friends-pass" or "friend's pass" or "freundespass" or "pass" => BuildVariant.FriendsPass,
        _ => BuildVariant.Full,
    };

    /// <summary>
    /// Variante bestimmen: <c>--variante=…</c> auf der Kommandozeile gewinnt, sonst das Feature-Tag des Exports. Hat ein
    /// Export versehentlich beide Tags, gilt der Friend's Pass (die engere Variante).
    /// </summary>
    public static BuildVariant Detect(IEnumerable<string> args, Func<string, bool> hasFeature)
    {
        string? arg = args.LastOrDefault(a => a.StartsWith(ArgPrefix, StringComparison.Ordinal));
        if (arg != null) return Parse(arg[ArgPrefix.Length..]);
        if (hasFeature(FriendsPassFeature)) return BuildVariant.FriendsPass;
        if (hasFeature(DemoFeature)) return BuildVariant.Demo;
        return BuildVariant.Full;
    }

    public static bool AllowsBiome(BuildVariant v, BiomeId b) => v != BuildVariant.Demo || b == DemoBiome;

    public static bool AllowsVehicle(BuildVariant v, VehicleKind k) => v != BuildVariant.Demo || k == DemoVehicle;

    public static bool AllowsMode(BuildVariant v, PlayMode m) => v switch
    {
        BuildVariant.Demo => m is PlayMode.Single or PlayMode.Couch or PlayMode.OnlineHost or PlayMode.OnlineJoin or PlayMode.HeadOffice,
        BuildVariant.FriendsPass => m == PlayMode.OnlineJoin,
        _ => true,
    };

    /// <summary>Biom für den nächsten Run: was die Variante nicht kennt, wird ihr Biom.</summary>
    public static BiomeId Clamp(BuildVariant v, BiomeId b) => AllowsBiome(v, b) ? b : DemoBiome;

    public static VehicleKind Clamp(BuildVariant v, VehicleKind k) => AllowsVehicle(v, k) ? k : DemoVehicle;

    /// <summary>
    /// Eigenen Fortschritt speichern (Firmenzentrale, Bestenliste)? Die Demo speichert ins selbe Profil wie die
    /// Vollversion, damit Trinkgeld und Lieferstopps beim Kauf erhalten bleiben. Der Friend's Pass speichert nichts.
    /// </summary>
    public static bool SavesProgress(BuildVariant v) => v != BuildVariant.FriendsPass;

    /// <summary>Endbildschirm mit Wunschlisten-Hinweis (Plan 4.10).</summary>
    public static bool ShowsWishlist(BuildVariant v) => v != BuildVariant.Full;

    /// <summary>Kurzname für Logs und Fenstertitel.</summary>
    public static string Slug(BuildVariant v) => v switch
    {
        BuildVariant.Demo => DemoFeature,
        BuildVariant.FriendsPass => FriendsPassFeature,
        _ => "voll",
    };
}
