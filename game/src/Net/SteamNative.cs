using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Godot;

namespace ZweiAmSteuer.Net;

/// <summary>
/// Findet die native Steam-Bibliothek (steam_api64.dll bzw. libsteam_api.so). Der Build lädt sie automatisch nach
/// <c>game/native/</c> (siehe ZweiAmSteuer.csproj); im Export liegt sie neben der .exe.
/// </summary>
public static class SteamNative
{
    private static bool s_registered;
    public static string? LoadedFrom { get; private set; }

    public static void Register()
    {
        if (s_registered) return;
        s_registered = true;
        NativeLibrary.SetDllImportResolver(typeof(Steamworks.SteamAPI).Assembly, Resolve);
    }

    private static IntPtr Resolve(string name, Assembly assembly, DllImportSearchPath? path)
    {
        if (!name.Contains("steam_api", StringComparison.OrdinalIgnoreCase)) return IntPtr.Zero;
        foreach (var candidate in Candidates())
        {
            if (File.Exists(candidate) && NativeLibrary.TryLoad(candidate, out var handle))
            {
                LoadedFrom = candidate;
                return handle;
            }
        }
        return IntPtr.Zero;
    }

    private static System.Collections.Generic.IEnumerable<string> Candidates()
    {
        bool windows = OperatingSystem.IsWindows();
        string file = windows ? "steam_api64.dll" : OperatingSystem.IsMacOS() ? "libsteam_api.dylib" : "libsteam_api.so";
        string rid = windows ? "win-x64" : OperatingSystem.IsMacOS() ? "osx" : "linux-x64";
        yield return ProjectSettings.GlobalizePath($"res://native/{rid}/{file}");
        yield return Path.Combine(Path.GetDirectoryName(OS.GetExecutablePath()) ?? ".", file);
        yield return Path.Combine(AppContext.BaseDirectory, file);
    }
}
