using System;
using System.Collections.Generic;
using System.Numerics;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>Eingebaute Sonderwaffe des Fahrzeugs (GDD 6.3, Entscheidung 06.12.2026). Jeder Wagen bekommt eine eigene.</summary>
public enum VehicleSpecialWeapon : byte
{
    None,
    /// <summary>Eiswagen: Eiskugel mit Explosion, Flächenschaden und kurzem Einfrieren.</summary>
    IceBall,
    /// <summary>Müllwagen: Pressladung, ein Müllblock rollt nach vorn durch die Reihe (CombatWorld.Garbage.cs).</summary>
    Press,
    /// <summary>Traktor: Heuballen-Walze, rollt in Zielrichtung und walzt platt (CombatWorld.Tractor.cs).</summary>
    HayBale,
    /// <summary>Limousine: Brautstrauß nach hinten, Gegner balgen sich darum (CombatWorld.Limo.cs).</summary>
    Bouquet,
    /// <summary>Pizza-Roller: Familienpizza, prallt von Gegner zu Gegner (CombatWorld.Pizza.cs).</summary>
    FamilyPizza,
    /// <summary>Feuerwehr: Löschschaum-Flut im Kegel, schiebt weg und lässt ausrutschen (CombatWorld.Fire.cs).</summary>
    Foam,
    /// <summary>Fahrschulwagen: Pylonen-Parcours, eine Reihe Leitkegel hält Gegner auf; gerammte Kegel fliegen weiter (CombatWorld.DrivingSchool.cs).</summary>
    Cones,
}

/// <summary>
/// Eiskugel, die Sonderwaffe des Eiswagens (Entscheidung 06.12.2026). Lädt nicht über Zeit und nicht über Aufsammeln,
/// sondern über Zusammenspiel: Abschüsse, bediente Kunden und vor allem abgeschlossene Lieferstopps.
/// Der Schütze feuert sie mit der Sondertaste auf die Zielstelle, die Ladeanzeige sehen beide.
/// Die Überlebenden im Radius frieren kurz ein, damit der Fahrer sie zum Zersplittern rammen kann.
/// Läuft nur dort, wo gerechnet wird (lokal, Host); der Gast bekommt Ladung und Explosion über Snapshot und Ereignis.
/// </summary>
public sealed partial class CombatWorld
{
    public const float IceBallRadius = 7f;
    public const float IceBallDamage = 90f;
    public const float IceBallKnockback = 16f;
    public const float IceBallFreezeSeconds = 2f;
    public const float IceBallFlightSeconds = 0.6f;
    public const float IceBallRange = 32f;
    /// <summary>
    /// Ladung je Abschuss eines normalen Gegners (250 Abschüsse = voll). Bot-Test 06.12.2026: mit 2 % pro Abschuss
    /// flog die Kugel alle 8–15 s und machte 40 % aller Kills, jetzt etwa einmal pro Minute.
    /// </summary>
    public const float IceBallChargePerKill = 0.004f;
    public const float IceBallChargePerElite = 0.03f;
    public const float IceBallChargePerBoss = 0.25f;
    /// <summary>Ladung je richtig bedientem Kunden (Bestellung durch die Klappe, beim Müllwagen geleerte Tonne). Gilt für jede Sonderwaffe.</summary>
    public const float SpecialChargePerOrder = 0.08f;
    /// <summary>Ladung je abgeschlossenem Lieferstopp: das Hauptziel lädt am meisten. Gilt für jede Sonderwaffe.</summary>
    public const float SpecialChargePerDelivery = 0.5f;

    private readonly List<(Vector2 Target, float Time)> _iceBalls = new(4);

    /// <summary>Welche Sonderwaffe der Wagen eingebaut hat. Der Eiswagen hat die Eiskugel.</summary>
    public VehicleSpecialWeapon VehicleSpecial { get; set; } = VehicleSpecialWeapon.IceBall;

    /// <summary>Ladung der eingebauten Sonderwaffe (Eiskugel, Pressladung), 0..1. Bei 1 schießt die Sondertaste des Schützen.</summary>
    public float SpecialCharge { get; private set; }
    /// <summary>Sonderwaffe des Wagens ist geladen (egal welche).</summary>
    public bool SpecialReady => VehicleSpecial != VehicleSpecialWeapon.None && SpecialCharge >= 1f;
    public bool IceBallReady => VehicleSpecial == VehicleSpecialWeapon.IceBall && SpecialCharge >= 1f;
    public int IceBallShots { get; private set; }
    /// <summary>Zielstelle des letzten Schusses (Testskripte, Bot).</summary>
    public Vector2 LastIceBallTarget { get; private set; }

    /// <summary>Abschuss dieses Ticks: Ziel der Kugel, für die Flug-Optik (Aufrufer leert).</summary>
    public List<Vector2> IceBallLaunches { get; } = new(2);

    /// <summary>Gast: Ladung vom Host.</summary>
    public void SetReplicaSpecial(float charge) => SpecialCharge = charge;

    /// <summary>
    /// Ladung gutschreiben. Der Überladene Kondensator (Ladetempo der Sonderwaffe) wirkt auch hier.
    /// Aufrufer außerhalb des Kampfs: abgeschlossener Lieferstopp (<see cref="SpecialChargePerDelivery"/>).
    /// </summary>
    public void AddSpecialCharge(float amount)
    {
        if (VehicleSpecial == VehicleSpecialWeapon.None || amount <= 0f) return;
        SpecialCharge = MathF.Min(1f, SpecialCharge + amount * Stats[StatId.MortarChargeRate]);
    }

    /// <summary>Sondertaste (Kante): Eiskugel abfeuern, wenn sie geladen ist. True, wenn sie geflogen ist.</summary>
    private bool TryFireIceBall(in VehicleSnapshot v, Vector2 aim)
    {
        if (!IceBallReady) return false;
        Vector2 to = aim - v.Pos;
        if (to.LengthSquared() < 1e-4f) to = v.Forward * 10f;
        if (to.Length() > IceBallRange) to = Vector2.Normalize(to) * IceBallRange;
        var target = v.Pos + to;
        _iceBalls.Add((target, IceBallFlightSeconds));
        IceBallLaunches.Add(target);
        LastIceBallTarget = target;
        SpecialCharge = 0f;
        IceBallShots++;
        return true;
    }

    private void TickIceBalls(float dt)
    {
        for (int k = _iceBalls.Count - 1; k >= 0; k--)
        {
            var (target, t) = _iceBalls[k];
            t -= dt;
            if (t > 0f) { _iceBalls[k] = (target, t); continue; }
            _iceBalls.RemoveAt(k);
            Explode(target, IceBallRadius, IceBallDamage, IceBallKnockback, DamageSource.IceBall);
            Freeze(target, IceBallRadius, IceBallFreezeSeconds);
            Blasts.Add(new BlastEvent(target, IceBallRadius, BlastKind.IceBall));
        }
    }

    /// <summary>Abschüsse laden die Eiskugel, nur ihre eigenen nicht (sonst lädt sie sich selbst nach).</summary>
    private void ChargeIceBallFromKill(in EnemyDeath d)
    {
        if (VehicleSpecial != VehicleSpecialWeapon.IceBall || d.Source == DamageSource.IceBall) return;
        AddSpecialCharge(d.Boss ? IceBallChargePerBoss : d.Elite ? IceBallChargePerElite : IceBallChargePerKill);
    }
}
