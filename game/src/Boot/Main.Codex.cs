using System;
using System.Collections.Generic;
using System.Linq;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.World;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.Run;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Gegner-Codex, Einsatz-Briefing und Hilfe (Testrunde 07.12.2026). Der Codex steht in der Firmenzentrale und in der
/// Pause; ein Gegner trägt sich beim ersten Auftritt ein. Das Briefing kommt vor jeder Schicht aus dem Menü und zeigt
/// Auftrag und alle Gegner des Bioms, die neuen markiert. Die Daten liefert <see cref="Bestiary"/>, die Texte stehen
/// unter <c>CODEX_*</c>, <c>BRIEF_*</c> und <c>CONTROLS_*</c> in <c>texte.csv</c>.
/// </summary>
public partial class Main
{
    /// <summary>Codex-Eintrag in diesem Run neu freigeschaltet (für Tests).</summary>
    internal int CodexUnlockedThisRun { get; private set; }

    private void OnEnemySeen(EnemyArchetype type)
    {
        if (_zm != null || !Profile.MarkSeen(type)) return;
        CodexUnlockedThisRun++;
        if (_script == null) ProfileStore.Save(Profile);
    }

    internal static string CodexId(EnemyArchetype t) => MainMenu.CodexPrefix + t.ToString().ToLowerInvariant();

    private static EnemyArchetype? CodexType(string id) =>
        id.StartsWith(MainMenu.CodexPrefix) && Enum.TryParse<EnemyArchetype>(id[MainMenu.CodexPrefix.Length..], true, out var t) ? t : null;

    private IEnumerable<string> MenuEntries(MenuPage page) => page switch
    {
        MenuPage.Cards => PoolCardIds().Select(id => MainMenu.CardPrefix + id),
        MenuPage.Codex => Bestiary.CodexOrder.Select(CodexId),
        MenuPage.Leaderboard => LeaderboardEntries(),
        MenuPage.Briefing => new[] { MainMenu.StartShift }.Concat(Bestiary.ForBiome(NetSession.Biome).Select(e => CodexId(e.Type))),
        _ => Array.Empty<string>(),
    };

    private BestiaryEntry? BriefingEntry(EnemyArchetype t)
    {
        foreach (var e in Bestiary.ForBiome(NetSession.Biome)) if (e.Type == t) return e;
        return null;
    }

    private static string Clock(float seconds) => $"{(int)seconds / 60}:{(int)seconds % 60:00}";

    private string EnemyName(EnemyArchetype t) => Loc.T(EnemyArchetypes.Get(t).NameKey);

    /// <summary>Text eines Codex- oder Briefing-Eintrags in der Liste.</summary>
    private string CodexButtonText(EnemyArchetype t)
    {
        bool seen = Profile.HasSeen(t);
        if (_menu?.Page != MenuPage.Briefing) return seen ? EnemyName(t) : Loc.T("CODEX_UNKNOWN");
        string when = BriefingEntry(t) is { } e
            ? e.Boss ? Loc.F("BRIEF_BOSS", Clock(e.From)) : e.From < 0f ? Loc.T("BRIEF_AFTER_MISS") : Loc.F("BRIEF_FROM", Clock(e.From))
            : "";
        return $"{EnemyName(t)} · {when}" + (seen ? "" : $" · {Loc.T("BRIEF_NEW")}");
    }

    /// <summary>Erklärtext rechts: Codex-Eintrag, Briefing-Überblick oder Steuerung.</summary>
    private string? MenuDetail(string id)
    {
        if (id == MainMenu.StartShift)
        {
            var list = Bestiary.ForBiome(NetSession.Biome);
            int fresh = Bestiary.NewCount(NetSession.Biome, Profile.HasSeen);
            return $"{Loc.T("BRIEF_GOALS")}\n\n{Loc.F("BRIEF_ENEMIES", list.Count, fresh)}{ShiftBriefingText()}";
        }
        if (_menu?.Page == MenuPage.Controls) return ControlsText(id == MainMenu.Back ? null : id);
        if (BoardFromMenuId(id) is { } board) return LeaderboardDetail(board);
        if (id == MainMenu.Shift) return ShiftDetail();
        if (id == MainMenu.Replay)
            return Loc.F("MENU_REPLAY_DETAIL", Clips.ClipSettings.Clean(Clips.ReplayRecorder.OutputDir()),
                Loc.T(Clips.ReplayRecorder.FindFfmpeg() != null ? "MENU_REPLAY_MP4" : "MENU_REPLAY_AVI"));
        if (id is MainMenu.ZombieMaster) return Loc.T("ZM_RULES");
        if (id is MainMenu.ZmLocal) return $"{Loc.T("ZM_RULES")}\n\n{Loc.T("ZM_RULES_LOCAL")}";
        if (id is MainMenu.ZmHostSteam or MainMenu.ZmHostLan) return $"{Loc.T("ZM_RULES")}\n\n{Loc.T("ZM_RULES_ONLINE")}";
        if (id == MainMenu.Wishlist) return WishlistDetail();
        if (id == MainMenu.Streamer) return Loc.F("MENU_STREAMER_DETAIL", Clips.StreamOverlay.GlobalDir);
        if (id == MainMenu.Hints) return Loc.T("MENU_HINTS_DETAIL");
        if (id == MainMenu.CardTime) return Loc.T("MENU_CARDTIME_DETAIL");
        if (id == MainMenu.StopSwap) return Loc.T("MENU_STOPSWAP_DETAIL");
        if (id == MainMenu.Flashes) return Loc.T("MENU_FLASHES_DETAIL");
        if (id == MainMenu.Shadows) return Loc.T("MENU_SHADOWS_DETAIL");
        if (CodexType(id) is not { } t) return null;
        bool briefing = _menu?.Page == MenuPage.Briefing;
        string where = Loc.F("CODEX_WHERE", Loc.List(Bestiary.BiomesOf(t).Select(b => Loc.T(Biomes.NameKey(b)))));
        if (!briefing && !Profile.HasSeen(t)) return $"{Loc.T("CODEX_NOT_MET")}\n\n{where}";
        var def = EnemyArchetypes.Get(t);
        float hp = t == EnemyArchetype.CrabBoss ? CombatWorld.Boss1Hp : CombatWorld.IsMidBoss(t) ? CombatWorld.MidBossHp(t) : def.Hp;
        string stats = Loc.F("CODEX_STATS", (int)hp, def.Speed.ToString("0.#"), def.ContactDamage.ToString("0.#"));
        if (EnemyArchetypes.Has(t, EnemyTraits.Flying)) stats += "\n" + Loc.T("CODEX_FLYING");
        string text = Loc.T("CODEX_" + CodexKey(t));
        return briefing ? text : $"{text}\n\n{stats}\n{where}";
    }

    /// <summary>Schlüssel-Teil aus dem Namen des Typs (ENEMY_CRAB_BOSS → CRAB_BOSS).</summary>
    private static string CodexKey(EnemyArchetype t) => EnemyArchetypes.Get(t).NameKey["ENEMY_".Length..];

    /// <summary>Vorschau rechts: im Briefing immer in Farbe, im Codex Unbekannte als Schattenriss.</summary>
    private (EnemyArchetype, bool)? MenuPreview(string id) =>
        CodexType(id) is { } t ? (t, _menu?.Page != MenuPage.Briefing && !Profile.HasSeen(t)) : null;

    private string CodexHeaderText() => Loc.F("MENU_CODEX_HEADER", Profile.CodexCount, Bestiary.CodexOrder.Length);

    private string BriefingTitleText() => Loc.F("BRIEF_TITLE", Loc.T(Biomes.NameKey(NetSession.Biome)));

    private string BriefingHeaderText() => Loc.T("BRIEF_" + Biomes.NameKey(NetSession.Biome)["BIOME_".Length..]);

    private static readonly Dictionary<string, string[]> ControlBlocks = new()
    {
        [MainMenu.ControlsDriver] = new[] { "CONTROLS_DRIVER", "CONTROLS_DRIVE", "CONTROLS_GAS", "CONTROLS_DRIFT", "CONTROLS_HORN" },
        [MainMenu.ControlsGunner] = new[] { "CONTROLS_GUNNER", "CONTROLS_AIM", "CONTROLS_FIRE", "CONTROLS_HOOK", "CONTROLS_SPECIAL", "CONTROLS_FLAVOR" },
        [MainMenu.ControlsBoth] = new[] { "CONTROLS_BOTH", "CONTROLS_SWAP", "CONTROLS_SPECIALCARD", "CONTROLS_PING", "CONTROLS_DRAFT" },
        [MainMenu.ControlsGame] = new[] { "CONTROLS_SYSTEM", "CONTROLS_KEYS", "CONTROLS_REPLAY", "CONTROLS_PHOTO" },
    };

    /// <summary>Steuerung einer Rolle für die Hilfe-Seite (Tasten je Zeile: Gamepad · Tastatur/Maus); ohne Rolle alle.</summary>
    internal static string ControlsText(string? block = null)
    {
        var keys = block != null && ControlBlocks.TryGetValue(block, out var one) ? new[] { one } : ControlBlocks.Values.ToArray();
        return string.Join("\n\n", keys.Select(b => string.Join("\n", b.Select((k, i) => i == 0 ? Loc.T(k) : "• " + Loc.T(k)))));
    }

    /// <summary>Überschrift eines Steuerungs-Eintrags (FAHRER, SCHÜTZE …).</summary>
    private static string? ControlsButtonText(string id) => ControlBlocks.TryGetValue(id, out var b) ? Loc.T(b[0]) : null;
}
