using ZweiAmSteuer.Audio;
using ZweiAmSteuer.Core.Audio;
using ZweiAmSteuer.Core.Run;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Musik (Aufgabe 3.14): Der Run meldet dem bleibenden Musik-Spieler in <see cref="Game"/> jedes Bild seinen Zustand.
/// Gleich auf Host, lokal und Gast, weil alle Werte aus dem gemeinsamen Zustand kommen.
/// </summary>
public partial class Main
{
    private void HookMusic()
    {
        if (Game.Current?.Music is not { } music) return;
        var biome = MusicCatalog.ForBiome((int)ZweiAmSteuer.Net.NetSession.Biome);
        // Zombiemeister (MUSIKLISTE 5.4): Schurken-Musik des Meisters über dem Biom.
        music.Biome = _zm != null ? MusicCatalog.ZombieMaster(biome) : biome;
        music.Source = MusicNow;
    }

    private void UnhookMusic()
    {
        if (Game.Current?.Music is { } music && music.Source == MusicNow) music.Source = null;
    }

    private MusicState MusicNow() => new(
        InMenu: InMenu && !InPauseMenu,
        InHof: _director.Hof.Active,
        Stage: _director.Stage,
        FinalSprint: _director.FinalSprint,
        InsideDeliveryZone: (_director.Phase == StopPhase.Open && _director.InsideZone) || (_director.Final == FinalPhase.Open && _director.InsideFinal),
        BossAlive: _combat.BossAlive,
        Finished: _director.Finished,
        Wrecked: _combat.Resources.IsWrecked,
        DraftActive: _draft.Active,
        Paused: _paused);

    /// <summary>Zielmarker pumpt im Takt der Musik.</summary>
    private static float BeatScale() => 1f + 0.12f * MusicPlayer.Pulse;
}
