using System;
using System.Numerics;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>Was der automatische Schütze in diesem Tick tut: Zielpunkt, Feuer, Sonderwaffe, Schützen-Taste.</summary>
public readonly record struct AutoGunnerDecision(Vector2 Aim, bool Fire, bool Special, bool Flavor);

/// <summary>
/// Automatischer Schütze: früher nur der kluge Bot der Simulation (<c>tools/Simulation</c>), seit 11.12.2026 auch der
/// Schütze von „Solo entspannt“ (Gutachten Punkt 8: der Spieler fährt nur, der Wagen zielt, feuert und bedient selbst).
/// Zielt auf die nächste Bedrohung, bevorzugt Böller, Möwen, Spucker, Elite und Boss; ein wartender Kunde in Wurfweite
/// geht vor. Lädt beim Überhitzen aktiv im grünen Bereich nach. Die Sonderwaffe zündet, wenn sich der Einsatz lohnt.
/// Die Schützen-Taste (Sorte, Korb, Pizza, Pumpe, Schild) bedient er wie ein Mensch; im Spiel übernimmt das solo
/// die Automatik von <see cref="CombatWorld.AutoFlavor"/>, deshalb kann man sie dort weglassen.
/// </summary>
public sealed class AutoGunner
{
    /// <summary>Reichweite, in der der Schütze Gegner und Kunden ins Ziel nimmt.</summary>
    public const float GunRange = 21f;

    private CombatWorld _w = null!;
    private Vector2 _pos, _fwd, _vel;
    private float _heading;
    private ushort _aimTargetId;
    private float _baleHold;
    private Vector2 _baleAim;

    /// <summary>Im letzten Aufruf ein neues Ziel genommen (die Simulation zählt das als Schützen-Aktion).</summary>
    public bool TargetChanged { get; private set; }
    /// <summary>Im letzten Aufruf auf einen wartenden Kunden gezielt.</summary>
    public bool CustomerAimed { get; private set; }
    /// <summary>Id des Gegners im Ziel, 0 = keiner.</summary>
    public ushort TargetId => _aimTargetId;

    /// <summary>
    /// Höchste Drehgeschwindigkeit des Zielpunkts um den Wagen (Bogenmaß je Sekunde) für <see cref="Smooth"/>.
    /// „Solo entspannt“ nimmt 300 °/s wie die Annahme für einen Menschen am rechten Stick (docs/SOLO-PRUEFUNG.md),
    /// damit der Automat nicht übermenschlich zielt.
    /// </summary>
    public float TurnRate { get; set; } = 300f * MathF.PI / 180f;
    /// <summary>So lange dauert es, bis ein neues Ziel übernommen wird (Reaktionszeit) für <see cref="Smooth"/>.</summary>
    public float RetargetDelay { get; set; } = 0.35f;

    private float _smoothAngle, _retarget;
    private Vector2 _smoothTarget;
    private bool _smoothStarted;

    /// <summary>
    /// Zielpunkt menschlich nachführen: ein neues Ziel erst nach <see cref="RetargetDelay"/>, dann mit höchstens
    /// <see cref="TurnRate"/> hindrehen. Gleiches Modell wie die Solo-Annahmen der Simulation.
    /// </summary>
    public Vector2 Smooth(Vector2 aim, Vector2 pos, float dt)
    {
        if (!_smoothStarted)
        {
            _smoothStarted = true;
            _smoothTarget = aim;
            Vector2 first = aim - pos;
            _smoothAngle = MathF.Atan2(first.Y, first.X);
        }
        _retarget -= dt;
        if (Vector2.Distance(aim, _smoothTarget) > 4f)
        {
            if (_retarget <= 0f) { _smoothTarget = aim; _retarget = RetargetDelay; }
        }
        else _smoothTarget = aim;
        Vector2 rel = _smoothTarget - pos;
        float want = MathF.Atan2(rel.Y, rel.X);
        float diff = FiringArc.Wrap(want - _smoothAngle);
        float step = TurnRate * dt;
        _smoothAngle = FiringArc.Wrap(_smoothAngle + Math.Clamp(diff, -step, step));
        float len = MathF.Max(rel.Length(), 4f);
        return pos + new Vector2(MathF.Cos(_smoothAngle), MathF.Sin(_smoothAngle)) * len;
    }

    /// <param name="useFlavors">false: ignoriert Sorten, Kunden und Schützen-Aufgaben (Simulation „schuetze-ohne-sorten“).</param>
    /// <param name="lastFire">Hat im letzten Tick gefeuert (aktives Nachladen braucht ein neues Abdrücken).</param>
    /// <param name="lastFlavorBtn">Hat im letzten Tick die Schützen-Taste gehalten.</param>
    public AutoGunnerDecision Decide(CombatWorld w, in VehicleSnapshot v, bool useFlavors, bool lastFire, bool lastFlavorBtn, float dt)
    {
        _w = w;
        _pos = v.Pos;
        _fwd = v.Forward;
        _vel = v.Velocity;
        _heading = v.Heading;
        TargetChanged = false;
        var enemies = _w.Enemies;
        int target = -1;
        float best = float.MaxValue;
        for (int i = 0; i < enemies.Count; i++)
        {
            var e = enemies[i];
            float d = Vector2.Distance(e.Pos, _pos) - e.Radius;
            if (d > GunRange * _w.ShotRangeFactor) continue;
            if (e.Hidden || EnemyField.HitsArmor(e, _pos)) continue; // auf Panzer oder Erde schießen lohnt nicht
            if (!InArc(e.Pos)) continue; // Müllwagen: nur was vorn liegt
            // Gegner, die nur der Schütze gut erledigt, zuerst (C-08): Böller-Zwerg, Möwe, Spucker.
            float priority = e.Type switch
            {
                EnemyArchetype.Kamikaze => 8f,
                EnemyArchetype.Gull => 5f,
                EnemyArchetype.Spitter => 5f,
                _ => 0f,
            };
            // Gepanzerter Abschlussboss (Zwergenkönig mit Leibgarde): erst die Garde, nicht den Boss.
            bool shielded = e.Boss && e.DamageScale < 0.3f && e.Type != EnemyArchetype.MagmaMascot;
            float score = d - (e.Elite ? 6f : 0f) - (e.Boss && !shielded ? 10f : 0f) + (shielded ? 15f : 0f) - priority;
            // Am alten Ziel bleiben, solange es nicht deutlich schlechter ist (wie ein Mensch).
            if (e.Id == _aimTargetId) score -= 3f;
            if (score < best) { best = score; target = i; }
        }
        bool fire = target >= 0;
        // Hitze: im grünen Bereich abdrücken (aktives Nachladen), sonst überhitzt loslassen.
        if (_w.Overheated) fire = _w.InReloadWindow && !lastFire;
        // Ohne nahe Bedrohung kurz absetzen, damit die Maschine abkühlt.
        else if (_w.Heat > 0.8f && best > 10f) fire = false;
        Vector2 aim = _pos + _fwd * 10f;
        if (target >= 0)
        {
            var e = enemies[target];
            float flight = Vector2.Distance(e.Pos, _pos) / CombatWorld.SoftServeSpeed;
            aim = e.Pos - _vel * 0.5f * flight; // Wurf erbt halbes Fahrzeugtempo
            if (e.Id != _aimTargetId) TargetChanged = true;
            _aimTargetId = e.Id;
        }
        else _aimTargetId = 0;

        // Sorten: wartender Kunde in Wurfweite geht vor, sonst die Mütze des Ziels.
        IceFlavor want = target >= 0 ? enemies[target].Cap : IceFlavor.None;
        CustomerAimed = false;
        if (useFlavors)
        {
            foreach (var c in _w.Customers.Items)
            {
                if (_w.IsTractor || _w.IsPizza) break; // Kleingärtner bekommen Mulch aus dem Korb, Besteller eine Pizza, nicht Softeis
                if (c.State != CustomerState.Waiting || Vector2.Distance(c.Pos, _pos) > GunRange - 1f || !InArc(c.Pos)) continue;
                want = c.Wants;
                CustomerAimed = true;
                float flight = Vector2.Distance(c.Pos, _pos) / CombatWorld.SoftServeSpeed;
                aim = c.Pos - _vel * 0.5f * flight;
                fire = !_w.Overheated && (_w.IsFireEngine || _w.Flavor == c.Wants); // Feuerwehr: Strahl auf die Laube
                break;
            }
        }
        // Müllwagen: Mützen zählen nicht, die Klappe folgt dem vordersten Teil auf dem Band (Kunden gehen vor).
        if (_w.IsGarbageTruck && useFlavors && !CustomerAimed) want = _w.BandCount > 0 ? _w.Band[0] : IceFlavor.None;
        // Limousine: ohne Gast Reis (lässt ausrutschen).
        if (_w.IsLimo && useFlavors && !CustomerAimed) want = CombatWorld.RiceGift;
        if (_w.IsPizza || _w.IsFireEngine) want = IceFlavor.None; // keine Sorten
        bool flavor = !_w.IsTractor && useFlavors && want != IceFlavor.None && want != _w.Flavor && !lastFlavorBtn;
        // Traktor: Korb leeren, wenn ein Kleingärtner in Wurfweite wartet oder der Korb fast voll ist (in den Pulk).
        if (_w.IsTractor && useFlavors && !lastFlavorBtn && _w.Basket >= CombatWorld.BasketMinEmpty)
        {
            foreach (var c in _w.Customers.Items)
            {
                if (c.State != CustomerState.Waiting || Vector2.Distance(c.Pos, _pos) > CombatWorld.ClippingRange) continue;
                aim = c.Pos;
                flavor = true;
                break;
            }
            if (!flavor && _w.Basket >= 0.8f)
            {
                Vector2 cluster = DensestPoint(CombatWorld.ClippingRange, CombatWorld.ClippingRadiusFull * 0.7f, out int n);
                if (n >= 4 || _w.MowerClogged)
                {
                    aim = n > 0 ? cluster : aim;
                    flavor = true;
                    // Großer Pulk: Taste halten, der Korb wird zum Heuballen gepresst.
                    if (n >= CombatWorld.AutoBaleCrowd) { _baleHold = CombatWorld.BaleHoldSeconds + 0.05f; _baleAim = aim; }
                }
            }
        }
        // Traktor: Taste halten, bis der Ballen gepresst ist; dann loslassen (rollt auf den Zielpunkt).
        if (_w.IsTractor && _baleHold > 0f && lastFlavorBtn)
        {
            _baleHold -= dt;
            flavor = _baleHold > 0f;
            aim = _baleAim;
        }

        // Pizza-Roller: Pizza zum Besteller rechts; ist der Ofen voll und die älteste kalt, fliegt sie in den Pulk.
        if (_w.IsPizza && useFlavors && !lastFlavorBtn && _w.OvenCount > 0)
        {
            foreach (var c in _w.Customers.Items)
            {
                float dc = Vector2.Distance(c.Pos, _pos);
                if (c.State != CustomerState.Waiting || dc > CombatWorld.PizzaRange - 2f || !InArc(c.Pos)) continue;
                aim = c.Pos - _vel * 0.5f * (dc / CombatWorld.PizzaSpeed);
                flavor = true;
                break;
            }
            if (!flavor && _w.OvenCount >= CombatWorld.OvenCapacity && _w.OvenHeat < CombatWorld.PizzaHotThreshold && target >= 0)
                flavor = true;
        }
        // Feuerwehr: Düse passend zur Lage (Laube: gebündelt, Pulk: Stoß oder breit), die Taste schaltet weiter.
        if (_w.IsFireEngine && useFlavors && !lastFlavorBtn)
        {
            bool elite = target >= 0 && (enemies[target].Elite || enemies[target].Boss);
            if (_w.SuggestNozzle(_pos, _heading, elite) != _w.Nozzle) flavor = true;
        }
        // Fahrschulwagen: Schild hoch, sobald der Prüfungsbogen eine Ansage nennt (solo macht das die Automatik).
        if (_w.IsDrivingSchool) flavor = useFlavors && _w.SignPhase == SignPhase.Pending && !lastFlavorBtn;

        bool mortar = false;
        if (_w.FamilyPizzaReady)
        {
            Vector2 cluster = DensestPoint(CombatWorld.FamilyPizzaRange * 0.7f, CombatWorld.FamilyPizzaBounceRange * 0.6f, out int count);
            if (count >= 4 && InArc(cluster))
            {
                mortar = true;
                aim = cluster;
            }
        }
        else if (_w.FoamReady)
        {
            if (CountInLane(CombatWorld.FoamRange, 5f) >= 6) mortar = true;
        }
        else if (_w.ConesReady)
        {
            // Pylonen quer vor den dichtesten Pulk in Fahrtrichtung, der Fahrer fährt sie dann hinein.
            Vector2 cluster = DensestPoint(CombatWorld.ConeRange, 5f, out int count);
            if (count >= 5 && InArc(cluster))
            {
                mortar = true;
                aim = cluster;
            }
        }
        else if (_w.HayBaleReady)
        {
            Vector2 cluster = DensestPoint(CombatWorld.HayBaleRange * 0.7f, 4f, out int count);
            if (count >= 8)
            {
                mortar = true;
                aim = cluster;
            }
        }
        else if (_w.BouquetReady)
        {
            Vector2 cluster = DensestPoint(CombatWorld.BouquetRange, CombatWorld.BouquetRadius * 0.7f, out int count);
            if (count >= 8 && InArc(cluster))
            {
                mortar = true;
                aim = cluster;
            }
        }
        else if (_w.PressReady)
        {
            // Pressladung, sobald genug in der Gasse vor dem Wagen stehen.
            if (CountInLane(CombatWorld.PressRange, CombatWorld.PressHalfWidth + 0.5f) >= 8) mortar = true;
        }
        else if (_w.IceBallReady && Sulking() is { } sulk && Vector2.Distance(sulk, _pos) < CombatWorld.IceBallRange)
        {
            // Der Kunde schmollt: Eiskugel in den Mund, dann schlingt er.
            mortar = true;
            aim = sulk;
        }
        else if (_w.IceBallReady && HotMascot() is { } mascot)
        {
            // Vulki glüht: die Eiskugel kühlt ihn sofort ganz ab (Hinweis im Kodex).
            mortar = true;
            aim = mascot;
        }
        else if (_w.IceBallReady)
        {
            Vector2 cluster = DensestPoint(CombatWorld.IceBallRange, CombatWorld.IceBallRadius, out int count);
            if (count >= 10)
            {
                mortar = true;
                aim = cluster;
            }
        }
        else if (_w.MortarMounted && _w.MortarCharge >= 1f)
        {
            Vector2 cluster = DensestPoint(CombatWorld.MortarRange, CombatWorld.MortarRadius, out int count);
            if (count >= 8)
            {
                mortar = true;
                aim = cluster;
            }
        }
        return new AutoGunnerDecision(aim, fire, mortar, flavor);
    }

    private bool InArc(Vector2 p)
    {
        Vector2 d = p - _pos;
        if (d.LengthSquared() < 0.01f) return true;
        return _w.Arc.Allows(FiringArc.Wrap(MathF.Atan2(-d.X, -d.Y) - _heading));
    }

    private int CountInLane(float length, float halfWidth)
    {
        Vector2 fwd = _fwd, side = new(-fwd.Y, fwd.X);
        int n = 0;
        foreach (var e in _w.Enemies.Items)
        {
            Vector2 d = e.Pos - _pos;
            float f = Vector2.Dot(d, fwd);
            if (f > 2f && f < length && MathF.Abs(Vector2.Dot(d, side)) < halfWidth) n++;
        }
        return n;
    }

    private int CountEnemies(Vector2 c, float r)
    {
        int n = 0;
        foreach (var e in _w.Enemies.Items) if (Vector2.DistanceSquared(e.Pos, c) < r * r) n++;
        return n;
    }

    private Vector2 DensestPoint(float range, float radius, out int count)
    {
        count = 0;
        Vector2 best = _pos;
        var items = _w.Enemies.Items;
        for (int i = 0; i < items.Length; i += 2)
        {
            if (Vector2.DistanceSquared(items[i].Pos, _pos) > range * range) continue;
            int n = CountEnemies(items[i].Pos, radius);
            if (n > count) { count = n; best = items[i].Pos; }
        }
        return best;
    }

    private Vector2? Sulking()
    {
        foreach (var e in _w.Enemies.Items)
            if (e.Type == EnemyArchetype.Customer && e.Move == BossMove.Sulking) return e.Pos;
        return null;
    }

    private Vector2? HotMascot()
    {
        foreach (var e in _w.Enemies.Items)
            if (e.Type == EnemyArchetype.MagmaMascot && e.Move != BossMove.Cooled && e.Gauge > 0.5f
                && Vector2.Distance(e.Pos, _pos) < CombatWorld.IceBallRange) return e.Pos;
        return null;
    }
}
