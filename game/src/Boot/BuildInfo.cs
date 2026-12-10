using Godot;
using ZweiAmSteuer.Core.Release;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Welche Build-Variante läuft (Plan 4.1): Feature-Tag aus dem Export-Preset (<c>demo</c>, <c>friendspass</c>) oder
/// <c>--variante=…</c> auf der Kommandozeile. Die Regeln selbst stehen ohne Godot in <see cref="BuildRules"/>.
/// </summary>
public static class BuildInfo
{
    private static BuildVariant? s_variant;

    public static BuildVariant Variant => s_variant ??= BuildRules.Detect(OS.GetCmdlineUserArgs(), f => OS.HasFeature(f));

    public static bool IsFull => Variant == BuildVariant.Full;

    public static bool Allows(PlayMode m) => BuildRules.AllowsMode(Variant, m);

    public static bool SavesProgress => BuildRules.SavesProgress(Variant);
}
