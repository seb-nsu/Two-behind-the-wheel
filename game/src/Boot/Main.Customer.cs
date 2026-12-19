using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.Run;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Finalboss „Der Kunde“ (Plan 7.2, 10.12.2026): Im Vulkan-Freizeitpark ist die Schlussbestellung der Kunde selbst.
/// Am Ziel erscheint er, satt beendet er die Runde mit der Schlusswertung. Regeln in <see cref="CombatWorld"/>
/// (CombatWorld.Customer.cs) und <see cref="RunDirector"/>. Nur wo gerechnet wird; Ansagen über <see cref="WatchFinal"/>.
/// </summary>
public partial class Main
{
    /// <summary>Abstand, in dem er hinter dem Ziel aufschlägt (nicht auf dem Wagen).</summary>
    private const float CustomerSpawnBehind = 16f;

    private void HookCustomerBoss()
    {
        // Erst wenn der Kunde ruft, steht fest, ob es der Finalboss ist (Zombiemeister wird nach den Ereignissen eingerichtet).
        _director.FinalOpened += () =>
            _director.CustomerBoss = _zm == null && _combat.FinalBosses && CombatWorld.HasCustomerBoss(NetSession.Biome);
        _director.CustomerArrived += () =>
        {
            var v = VehicleSnap(0f);
            var away = _director.FinalPos - v.Pos;
            if (away.LengthSquared() < 0.01f) away = v.Forward;
            var at = _director.FinalPos + System.Numerics.Vector2.Normalize(away) * CustomerSpawnBehind;
            // Feld voll oder Spawn gescheitert: Dann gilt die Bestellung als ausgeliefert, statt die Runde festzuhalten.
            if (!_combat.SpawnCustomer(v, at)) _director.SatisfyCustomer();
        };
        _combat.CustomerSatisfied += () => _director.SatisfyCustomer();
    }

    /// <summary>Ansage, wenn der Kunde da ist (Host, lokal und Gast).</summary>
    private void AnnounceCustomer()
    {
        _hud.Flash(Loc.T("CUSTOMER_ARRIVED"), 4.0, MessagePriority.Order);
        _hud.Radio(Loc.F("CHEF_PREFIX", Loc.T("CHEF_CUSTOMER_ARRIVED")), ChefRadio.LineShowTime);
        _sfx.Play(SfxId.Missed);
        _rig.AddTrauma(0.6f);
    }
}
