using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Run;
using ZweiAmSteuer.UI;
using ZweiAmSteuer.Core.Run;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Fahrschulwagen (08.12.2026, Plan 6.9): Ergebnisse der Fahrlehrer-Ansagen als Einblendung und Ton. Die Regeln stehen
/// in CombatWorld.DrivingSchool.cs, das Doppelpedal im Tick von <see cref="Main"/>, das Schild über dem Wagen zeichnet
/// der <see cref="Combat.CombatRenderer"/>.
/// </summary>
public partial class Main
{
    private void DrainSigns()
    {
        foreach (var (sign, outcome) in _combat.SignResults)
        {
            string name = Loc.T(HudPresenter.SignKey(sign));
            switch (outcome)
            {
                case SignOutcome.Passed:
                    _hud.Flash(Loc.F("SIGN_PASSED", name, CombatWorld.SignTips), 1.6);
                    _sfx.Play(SfxId.Pop);
                    break;
                case SignOutcome.TeacherBraked:
                    _hud.Flash(Loc.T("SIGN_TEACHER_BRAKED"), 2.2, MessagePriority.Order);
                    _sfx.Play(SfxId.Missed);
                    break;
                case SignOutcome.Failed:
                    _hud.Flash(Loc.F("SIGN_FAILED", name), 1.8, MessagePriority.Order);
                    _sfx.Play(SfxId.Missed);
                    break;
            }
        }
        _combat.SignResults.Clear();
    }
}
