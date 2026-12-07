using Godot;
using ZweiAmSteuer.Core.World;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Hafen (Biom 4, GDD 10.2): Wer neben den Steg fährt, fällt ins Wasser, verliert 15 % der Höchst-HP und wird mit dem
/// Rettungsring an die letzte sichere Stelle gesetzt. Nur Host bzw. lokal; der Gast bekommt Lage und HP per Snapshot.
/// </summary>
public partial class Main
{
    private readonly WaterRescue _rescue = new();

    /// <summary>Stürze ins Hafenbecken in diesem Run (Tests).</summary>
    internal int WaterFalls => _rescue.Falls;

    private void TickWaterRescue(float dt)
    {
        if (NetSession.Biome != BiomeId.Harbour || _mode == SessionMode.Guest) return;
        var p = new System.Numerics.Vector2(_vehicle.GlobalPosition.X, _vehicle.GlobalPosition.Z);
        if (!_rescue.Tick(dt, p, _vehicle.Model.Heading, _vehicle.Airborne, HarbourLayout.InDeepWater, HarbourLayout.SafeGround)) return;
        var to = _rescue.LastSafe;
        _vehicle.Teleport(new Vector3(to.X, 0.3f, to.Y), _rescue.LastHeading, 0f);
        _rig.Snap();
        if (!_combat.GodMode) _combat.Resources.TakeDamage(_combat.Resources.MaxHp * HarbourLayout.FallDamageShare);
        SpawnBlast(new System.Numerics.Vector2(p.X, p.Y), 3f, ZweiAmSteuer.Core.Combat.BlastKind.Shatter);
        _hud.Flash(Loc.T("RESCUE_RING"), 1.5);
        _sfx.Play(Run.SfxId.Missed);
    }
}
