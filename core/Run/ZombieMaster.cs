using System;
using System.Collections.Generic;
using System.Numerics;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Net;

namespace ZweiAmSteuer.Core.Run;

/// <summary>Was der Zombiemeister kaufen kann (GDD 12.1).</summary>
public enum MasterOrder : byte
{
    /// <summary>Sechs Gartenzwerge mit der gewählten Mützenfarbe.</summary>
    Squad,
    /// <summary>Vier Eimer-Zwerge (Rammen schlägt den Helm ab).</summary>
    Buckets,
    /// <summary>Drei Mutanten-Möwen.</summary>
    Gulls,
    /// <summary>Drei Böller-Zwerge.</summary>
    Kamikaze,
    /// <summary>Zwei Strandkrabben, vorn gepanzert.</summary>
    Crabs,
    /// <summary>Zwei zähe Elite-Zwerge.</summary>
    Elite,
    /// <summary>Ordnungsamt-Inspektor.</summary>
    Inspector,
    /// <summary>Ölfleck: der Wagen rutscht.</summary>
    Oil,
    /// <summary>Gartenschlauch-Sperre: Wasserwand quer zur Fahrt, bremst den Wagen.</summary>
    Hose,
    /// <summary>Erster Kauf: Zwischenboss des Bioms, zweiter: Abschlussboss; höchstens zwei je Runde.</summary>
    Boss,
    /// <summary>Anpeitschen: alle Gegner (außer Bossen) laufen einige Sekunden schneller.</summary>
    Frenzy,
}

/// <summary>Ein Eintrag im Katalog des Zombiemeisters: Preis und ab welcher Rundenzeit er freigeschaltet ist.</summary>
public readonly record struct MasterOffer(MasterOrder Order, int Cost, float UnlockAt)
{
    /// <summary>Textschlüssel für den Namen (z. B. „ZM_ORDER_SQUAD“).</summary>
    public string NameKey => "ZM_ORDER_" + Order.ToString().ToUpperInvariant();
}

/// <summary>Ein Kauf des Zombiemeisters, den das Spiel an der Stelle ausführt.</summary>
public readonly record struct MasterPurchase(MasterOrder Order, Vector2 Pos, IceFlavor Cap, Vector2 Across);

/// <summary>
/// Zombiemeister (GDD 12.1, gebaut 07.12.2026): Ein Spieler fährt mit der Solo-Doppelsteuerung, der andere lässt die
/// Wellen los. Der Meister hat ein Budget, das mit der Zeit schneller wächst, und kauft damit Trupps, Fallen und am Ende
/// den Boss. Er setzt sie mit einem Zeiger in die Arena, nie direkt auf den Wagen (Mindestabstand) und nicht beliebig weit
/// weg (Höchstabstand). Der normale Gegnerstrom läuft gedrosselt weiter, damit der Fahrer Erfahrung sammelt.
/// <para>Bedienung (ein eigenes Gerät): Maus zeigt bzw. linker Stick schiebt den Zeiger, linke Taste/RT kauft,
/// E/Mausrad/Steuerkreuz rechts blättert vor, Tab/B zurück, Q/Y wechselt die Mützenfarbe der Trupps.</para>
/// Enginefrei und deterministisch, damit Tests und die Bot-Simulation ihn ohne Godot fahren.
/// </summary>
public sealed class ZombieMaster
{
    public const float StartBudget = 40f;
    /// <summary>Budget je Sekunde zu Beginn; wächst linear mit der Rundenzeit um <see cref="BudgetGrowth"/> je Sekunde.</summary>
    public const float BudgetPerSecond = 1.5f;
    public const float BudgetGrowth = 0.004f;
    /// <summary>Mehr als das kann er nicht ansparen: Wer nur spart, verschenkt Budget.</summary>
    public const float MaxBudget = 260f;
    /// <summary>Kein Kauf näher am Wagen (nichts entsteht direkt auf dem Fahrer).</summary>
    public const float MinDistance = 12f;
    /// <summary>Weiter weg geht nicht (der Trupp soll den Wagen auch erreichen).</summary>
    public const float MaxDistance = 34f;
    /// <summary>Pause zwischen zwei Käufen.</summary>
    public const float BuyCooldown = 0.5f;
    /// <summary>So schnell schiebt der Stick den Zeiger (m/s).</summary>
    public const float CursorSpeed = 38f;
    /// <summary>Anteil des normalen Gegnerstroms, der im Zombiemeister-Modus noch von selbst kommt.</summary>
    public const float AmbientSpawnFactor = 0.35f;
    public const int MaxBosses = 2;
    /// <summary>Der zweite Boss ist erst ab dieser Rundenzeit zu haben.</summary>
    public const float SecondBossAt = 12f * 60f;

    /// <summary>Schadenfreude: So viel Budget bringt jeder Lebenspunkt, den der Wagen verliert.</summary>
    public const float RewardPerHp = 0.5f;
    /// <summary>Pause nach dem Anpeitschen, bevor es wieder geht.</summary>
    public const float FrenzyCooldown = 25f;

    public static readonly MasterOffer[] Catalog =
    {
        new(MasterOrder.Squad, 18, 0f),
        new(MasterOrder.Buckets, 26, 60f),
        new(MasterOrder.Gulls, 30, 90f),
        new(MasterOrder.Oil, 16, 0f),
        new(MasterOrder.Hose, 24, 120f),
        new(MasterOrder.Kamikaze, 34, 150f),
        new(MasterOrder.Crabs, 38, 150f),
        new(MasterOrder.Frenzy, 32, 120f),
        new(MasterOrder.Elite, 40, 180f),
        new(MasterOrder.Inspector, 60, 240f),
        new(MasterOrder.Boss, 220, 6f * 60f),
    };

    private float _cooldown;
    private float _frenzyCooldown;
    private float _damageSeen;
    private Vector2 _cursorOffset = new(0f, -30f);
    private InputButtons _prevButtons;
    private bool _prevFire;

    public float Budget { get; private set; } = StartBudget;
    public float Time { get; private set; }
    /// <summary>Gewählter Katalog-Eintrag.</summary>
    public int Selected { get; private set; }
    public MasterOffer Current => Catalog[Selected];
    /// <summary>Mützenfarbe für Zwergen-Trupps.</summary>
    public IceFlavor Cap { get; private set; } = IceFlavor.Strawberry;
    /// <summary>Zeiger in der Welt (X, Z), schon auf den erlaubten Ring geklemmt.</summary>
    public Vector2 Cursor { get; private set; }
    public int BossesBought { get; private set; }
    public int Purchases { get; private set; }
    public float Spent { get; private set; }
    /// <summary>Budget, das am Höchststand verfallen ist.</summary>
    public float Wasted { get; private set; }
    /// <summary>Käufe dieses Ticks, das Spiel führt sie aus und leert die Liste.</summary>
    public List<MasterPurchase> Pending { get; } = new();

    /// <summary>Budget-Zuwachs je Sekunde zur Rundenzeit <paramref name="time"/>.</summary>
    public static float IncomeAt(float time) => BudgetPerSecond + BudgetGrowth * time;

    /// <summary>Freigeschaltet und bezahlbar (Boss: höchstens zwei, der zweite erst ab Minute 12)?</summary>
    public bool CanBuy(int index) => CanBuy(index, out _);

    public bool CanBuy(int index, out string? reasonKey)
    {
        var o = Catalog[index];
        reasonKey = null;
        if (Time < o.UnlockAt) { reasonKey = "ZM_LOCKED"; return false; }
        if (o.Order == MasterOrder.Boss && (BossesBought >= MaxBosses || (BossesBought == 1 && Time < SecondBossAt)))
        {
            reasonKey = "ZM_BOSS_LIMIT";
            return false;
        }
        if (Budget < o.Cost) { reasonKey = "ZM_TOO_EXPENSIVE"; return false; }
        if (o.Order == MasterOrder.Frenzy && _frenzyCooldown > 0f) { reasonKey = "ZM_COOLDOWN"; return false; }
        if (_cooldown > 0f) { reasonKey = "ZM_COOLDOWN"; return false; }
        return true;
    }

    public void Cycle(int dir)
    {
        int n = Catalog.Length;
        Selected = ((Selected + dir) % n + n) % n;
    }

    public void Select(MasterOrder order)
    {
        for (int i = 0; i < Catalog.Length; i++) if (Catalog[i].Order == order) Selected = i;
    }

    public void NextCap() => Cap = IceFlavors.Next(Cap);

    /// <summary>Uhr und Budget weiterdrehen. Steht der Run (Hof, Kartenwahl), ruft das Spiel es nicht auf.</summary>
    public void Advance(float dt)
    {
        if (dt <= 0f) return;
        Time += dt;
        if (_cooldown > 0f) _cooldown = Math.Max(0f, _cooldown - dt);
        if (_frenzyCooldown > 0f) _frenzyCooldown = Math.Max(0f, _frenzyCooldown - dt);
        Earn(IncomeAt(Time) * dt);
    }

    /// <summary>
    /// Schadenfreude (30.12.2026): Schaden am Wagen füllt das Budget, damit Angreifen mehr bringt als Abwarten.
    /// Bekommt den gesamten bisher eingesteckten Schaden der Runde und zahlt nur den Zuwachs aus.
    /// </summary>
    public float RewardDamage(float totalDamage)
    {
        float earned = Math.Max(0f, totalDamage - _damageSeen) * RewardPerHp;
        _damageSeen = Math.Max(_damageSeen, totalDamage);
        Earn(earned);
        return earned;
    }

    private void Earn(float amount)
    {
        Budget += amount;
        if (Budget <= MaxBudget) return;
        Wasted += Budget - MaxBudget;
        Budget = MaxBudget;
    }

    /// <summary>
    /// Bildausschnitt um den Wagen (X, Z in Metern, null = unbegrenzt): Teilen sich beide einen Bildschirm, bleibt der
    /// Zeiger im sichtbaren Bereich. Beide Ecken müssen den Mindestabstand zulassen.
    /// </summary>
    public (Vector2 Min, Vector2 Max)? View { get; set; }

    /// <summary>
    /// Eine Eingabe des Meisters auswerten: Zeiger bewegen, blättern, Mützenfarbe wechseln, kaufen. Maus + Tastatur
    /// zeigt direkt auf den Boden (<see cref="PlayerInputPacket.AimWorldXZ"/>), das Gamepad schiebt den Zeiger mit dem
    /// linken Stick relativ zum Wagen. Gibt true zurück, wenn gekauft wurde.
    /// </summary>
    public bool Control(in PlayerInputPacket p, Vector2 vehiclePos, float vehicleHeading, float dt)
    {
        var pressed = p.Buttons & ~_prevButtons;
        _prevButtons = p.Buttons;
        bool fire = p.Primary >= ControlInterpreter.TriggerThreshold;
        bool firePressed = fire && !_prevFire;
        _prevFire = fire;

        if ((pressed & InputButtons.Flavor) != 0) Cycle(1);
        if ((pressed & InputButtons.Swap) != 0) Cycle(-1);
        if ((pressed & InputButtons.Special) != 0) NextCap();

        if (p.Has(InputButtons.KeyboardMouse)) _cursorOffset = p.AimWorldXZ - vehiclePos;
        else _cursorOffset += new Vector2(p.StickLeft.X, p.StickLeft.Y) * CursorSpeed * dt;
        _cursorOffset = ClampOffset(_cursorOffset);
        if (View is { } view) _cursorOffset = ClampOffset(Vector2.Clamp(_cursorOffset, view.Min, view.Max));
        Cursor = vehiclePos + _cursorOffset;

        return firePressed && TryBuy(Cursor, vehiclePos);
    }

    /// <summary>Aktuellen Eintrag an <paramref name="target"/> kaufen (auf den erlaubten Ring geklemmt).</summary>
    public bool TryBuy(Vector2 target, Vector2 vehiclePos)
    {
        if (!CanBuy(Selected)) return false;
        var o = Current;
        var offset = ClampOffset(target - vehiclePos);
        var pos = vehiclePos + offset;
        // Quer zur Linie Wagen → Zeiger: so liegt die Gartenschlauch-Sperre wie eine Wand im Weg.
        var dir = offset.LengthSquared() > 1e-4f ? Vector2.Normalize(offset) : Vector2.UnitY;
        var across = new Vector2(-dir.Y, dir.X);
        Budget -= o.Cost;
        Spent += o.Cost;
        Purchases++;
        _cooldown = BuyCooldown;
        if (o.Order == MasterOrder.Boss) BossesBought++;
        if (o.Order == MasterOrder.Frenzy) _frenzyCooldown = FrenzyCooldown;
        Pending.Add(new MasterPurchase(o.Order, pos, Cap, across));
        return true;
    }

    /// <summary>
    /// Anzeige-Zustand für den Gast (online, Protokoll 27): Budget, Uhr, Auswahl, Mütze, Zeiger, Käufe, Sperrzeit.
    /// Der Gast rechnet nicht selbst, er zeigt Zeiger und Tafel mit diesen Werten an.
    /// </summary>
    public void WriteView(ByteWriter w)
    {
        w.Float(Budget);
        w.Float(Time);
        w.Byte((byte)Selected);
        w.Byte((byte)Cap);
        w.Pos(Cursor);
        w.Byte((byte)BossesBought);
        w.UShort((ushort)Math.Min(Purchases, ushort.MaxValue));
        w.Float(Spent);
        w.Half(_cooldown);
        w.Half(_frenzyCooldown);
    }

    public void ReadView(ref ByteReader r)
    {
        Budget = r.Float();
        Time = r.Float();
        Selected = Math.Clamp((int)r.Byte(), 0, Catalog.Length - 1);
        Cap = (IceFlavor)r.Byte();
        Cursor = r.Pos();
        BossesBought = r.Byte();
        Purchases = r.UShort();
        Spent = r.Float();
        _cooldown = r.Half();
        _frenzyCooldown = r.Half();
    }

    /// <summary>Abstand zum Wagen auf [Min, Max] begrenzen; genau auf dem Wagen gilt „vor dem Wagen“.</summary>
    public static Vector2 ClampOffset(Vector2 offset)
    {
        float len = offset.Length();
        if (len < 1e-3f) return new Vector2(0f, -MinDistance);
        if (len < MinDistance) return offset / len * MinDistance;
        if (len > MaxDistance) return offset / len * MaxDistance;
        return offset;
    }
}

/// <summary>
/// Computer-Meister für Tests, Bot-Simulation und „Zombiemeister allein“ (wenn nur ein Gerät da ist): kauft, sobald
/// etwas Gutes bezahlbar ist, und setzt es vor den Wagen in die Fahrtrichtung. Spart ab Minute 6 auf den Boss.
/// </summary>
public sealed class MasterBot
{
    private readonly DeterministicRandom _rng;
    private float _think;

    public MasterBot(uint seed) => _rng = new DeterministicRandom(seed);

    public void Tick(ZombieMaster m, Vector2 vehiclePos, Vector2 vehicleVelocity, float dt)
    {
        _think -= dt;
        if (_think > 0f) return;
        _think = _rng.Range(0.6f, 1.4f);

        int pick = ChooseOffer(m);
        if (pick < 0) return;
        while (m.Selected != pick) m.Cycle(1);
        if (_rng.NextFloat() < 0.3f) m.NextCap();

        // Vor den Wagen: dorthin, wo er in zwei Sekunden ist, etwas seitlich versetzt.
        var ahead = vehicleVelocity.LengthSquared() > 1f ? Vector2.Normalize(vehicleVelocity) : new Vector2(0f, -1f);
        var side = new Vector2(-ahead.Y, ahead.X) * _rng.Range(-12f, 12f);
        float dist = m.Current.Order is MasterOrder.Oil or MasterOrder.Hose ? 20f : _rng.Range(24f, 40f);
        m.TryBuy(vehiclePos + ahead * dist + side, vehiclePos);
    }

    private int ChooseOffer(ZombieMaster m)
    {
        // Boss zuerst, wenn er geht; ab Minute 6 sonst sparen, bis er bezahlbar ist.
        int boss = Array.FindIndex(ZombieMaster.Catalog, o => o.Order == MasterOrder.Boss);
        if (m.CanBuy(boss)) return boss;
        bool saving = m.Time >= ZombieMaster.Catalog[boss].UnlockAt && m.BossesBought == 0;
        if (saving && m.Budget < ZombieMaster.Catalog[boss].Cost) return -1;
        // Sonst das teuerste freigeschaltete Angebot, das gerade geht, mit etwas Zufall.
        int best = -1;
        for (int i = 0; i < ZombieMaster.Catalog.Length; i++)
        {
            if (i == boss || !m.CanBuy(i)) continue;
            if (best < 0 || ZombieMaster.Catalog[i].Cost > ZombieMaster.Catalog[best].Cost || _rng.NextFloat() < 0.25f) best = i;
        }
        return best;
    }
}

/// <summary>Ergebnis einer Zombiemeister-Runde aus Sicht des Fahrers.</summary>
public readonly record struct MasterRound(int DriverPlayer, float Seconds, bool Survived, int Score)
{
    /// <summary>Ergebnis der ersten Runde für den Gast (Endbildschirm der zweiten Runde).</summary>
    public void Write(ByteWriter w)
    {
        w.Byte((byte)DriverPlayer);
        w.Float(Seconds);
        w.Bool(Survived);
        w.Int(Score);
    }

    public static MasterRound Read(ref ByteReader r) => new(r.Byte(), r.Float(), r.Bool(), r.Int());
}

/// <summary>
/// Wertung über beide Runden (GDD 12.1): Nach der ersten Runde werden die Seiten getauscht. Es gewinnt, wer als Fahrer
/// länger durchhielt; halten beide durch (oder gleich lang), entscheidet der Punktestand der Schicht.
/// </summary>
public static class MasterMatch
{
    /// <summary>Spieler-Nummer des Siegers (1 oder 2), 0 bei Gleichstand.</summary>
    public static int Winner(in MasterRound first, in MasterRound second)
    {
        float a = first.Survived ? float.MaxValue : first.Seconds;
        float b = second.Survived ? float.MaxValue : second.Seconds;
        if (MathF.Abs(a - b) >= 1f) return a > b ? first.DriverPlayer : second.DriverPlayer;
        if (first.Score != second.Score) return first.Score > second.Score ? first.DriverPlayer : second.DriverPlayer;
        return 0;
    }
}
