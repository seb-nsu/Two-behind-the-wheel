using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Run;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Abschlussbosse je Biom (08.12.2026): kurze Ansagen, wenn der Boss seine Phase oder seinen Ablauf wechselt
/// (gelandet, Deckel auf, Garde weg, gepackt, erkaltet). Liest nur die Gegnerliste und läuft deshalb auch beim Gast.
/// </summary>
public partial class Main
{
    private ushort _wBossId;
    private BossMove _wBossMove;
    private bool _wBossEnraged;
    private EnemyArchetype _wBossType;

    private void WatchFinalBoss()
    {
        int i = _combat.MainBossIndex();
        if (i < 0 || _combat.Enemies[i].CrabBoss) { _wBossId = 0; return; }
        var e = _combat.Enemies[i];
        // Hein und Fiete sind zwei Gegner: Wechselt der Lebensbalken nur zum Bruder, läuft die Ansage weiter.
        bool brother = e.Type == EnemyArchetype.Fishmonger && _wBossType == EnemyArchetype.Fishmonger && _wBossId != 0;
        if (e.Id != _wBossId && brother) _wBossId = e.Id;
        if (e.Id != _wBossId)
        {
            _wBossId = e.Id;
            _wBossType = e.Type;
            _wBossMove = e.Move;
            _wBossEnraged = e.Enraged;
            return;
        }
        if (e.Enraged && !_wBossEnraged)
        {
            _hud.Flash(Loc.T($"{e.Def.NameKey}_ENRAGED"), 3.0);
            _sfx.Play(SfxId.Missed);
        }
        _wBossEnraged = e.Enraged;
        if (e.Move == _wBossMove) return;
        string? key = (_wBossMove, e.Move) switch
        {
            (BossMove.Diving, BossMove.Circling) => "BOSS_GULL_STOLE",
            (_, BossMove.Grounded) => "BOSS_GULL_GROUNDED",
            (_, BossMove.Overheated) => "BOSS_GRILL_OPEN",
            (_, BossMove.Gagging) => "BOSS_GRILL_GAGGING",
            (_, BossMove.Exposed) => "BOSS_KING_EXPOSED",
            (_, BossMove.Summoning) => "BOSS_KING_SUMMON",
            (_, BossMove.Grabbing) => "BOSS_KRAKEN_GRAB",
            (BossMove.Grabbing, BossMove.Up) => "BOSS_KRAKEN_FREE",
            (_, BossMove.Cooled) => "BOSS_MASCOT_COOLED",
            (BossMove.Cooled, BossMove.Hot) => "BOSS_MASCOT_HOT",
            (BossMove.Arriving, BossMove.Chasing) => "BOSS_CUSTOMER_CHASE",
            (_, BossMove.Sulking) => "BOSS_CUSTOMER_SULK",
            (_, BossMove.Gobbling) => "BOSS_CUSTOMER_GOBBLE",
            (_, BossMove.Tripped) => "BOSS_CUSTOMER_TRIPPED",
            (BossMove.Dashing, BossMove.Fleeing) => "BOSS_RACCOON_STOLE",
            (BossMove.Fleeing, BossMove.Stumbled) => "BOSS_RACCOON_DROP",
            (BossMove.Dashing, BossMove.Stumbled) => "BOSS_RACCOON_STUMBLED",
            (_, BossMove.Feasting) => "BOSS_RACCOON_FEAST",
            (_, BossMove.Homing) => "BOSS_MOWER_HOMING",
            (_, BossMove.Drained) => "BOSS_MOWER_DRAINED",
            (_, BossMove.Docked) => "BOSS_MOWER_DOCKED",
            (_, BossMove.Tangled) => "BOSS_FISH_TANGLED",
            (_, BossMove.Mourning) => "BOSS_FISH_MOURN",
            (BossMove.Mourning, BossMove.Flanking) => "BOSS_FISH_REVIVED",
            (_, BossMove.Banished) => "BOSS_GHOST_BANISHED",
            (_, BossMove.BooAim) => "BOSS_GHOST_BOO",
            _ => null,
        };
        _wBossMove = e.Move;
        if (key == null) return;
        _hud.Flash(Loc.T(key), 2.2);
        _sfx.Play(key is "BOSS_GULL_STOLE" or "BOSS_KRAKEN_GRAB" or "BOSS_CUSTOMER_SULK" or "BOSS_RACCOON_STOLE" or "BOSS_RACCOON_FEAST"
            or "BOSS_FISH_REVIVED" ? SfxId.Missed : key == "BOSS_GULL_GROUNDED" ? SfxId.GullScreech : SfxId.Pop);
    }
}
