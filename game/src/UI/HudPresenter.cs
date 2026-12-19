using System.Linq;
using Godot;
using ZweiAmSteuer.CameraRig;
using ZweiAmSteuer.Cards;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.Run;
using ZweiAmSteuer.Vehicle;

namespace ZweiAmSteuer.UI;

/// <summary>
/// Baut die Texte der Prototyp-Anzeige aus dem Spielzustand (Review-Paket C-06: aus <c>Main</c> gelöst).
/// Die Textzeilen werden nur mit 10 Hz neu gebaut (spart Speicher-Anforderungen pro Tick), Kartenwahl und
/// Lieferzonen-Pfeil laufen jeden Tick.
/// </summary>
public sealed class HudPresenter
{
    private const int TextEveryTicks = 6;

    public required PrototypeHud Hud { get; init; }
    public required VehicleController Vehicle { get; init; }
    public required CombatWorld Combat { get; init; }
    public required RunDirector Director { get; init; }
    public required SpecialSlot Special { get; init; }
    public required CardPool Pool { get; init; }
    public required CardDraft Draft { get; init; }
    public required KoopCameraRig Rig { get; init; }
    public required CardDraftView DraftView { get; init; }
    public required DeliveryZoneView ZoneView { get; init; }
    public required DeliveryZoneView ZoneView2 { get; init; }

    private Camera3D? _camera;
    private int _tick;

    /// <param name="seats">Wer sitzt wo (kennt nur Main: Geräte und Modus).</param>
    /// <param name="net">Netz-Zeile oder leer.</param>
    public void Update(System.Func<Seats> seats, System.Func<string> net, double combatMs, float dt, bool force = false)
    {
        if (force || _tick++ % TextEveryTicks == 0)
        {
            UpdateGauges(seats(), combatMs);
            float left = Director.TimeLeft;
            string time = $"{(int)left / 60}:{(int)left % 60:00}";
            string stage = Director.InOvertime ? Loc.T("OVERTIME_HUD") : Director.FinalSprint ? Loc.T("FINAL_SPRINT") : Loc.F("STAGE", Director.Stage);
            Hud.SetTimer(time, stage, left <= 30f || Director.InOvertime);
            UpdateFlavors();
            Hud.SetSpecial(SpecialText());
            UpdateIceBall();
            Hud.SetNet(net());
        }
        Hud.SetCreamSplat(Combat.CreamSplat / CombatWorld.CreamSplatSeconds);
        UpdateBoss();
        AnnounceNewEnemies();
        DraftView.Show(Draft, Pool);
        _camera ??= Rig.GetNode<Camera3D>("Camera3D");
        ZoneView.Show(Director, _camera, Vehicle.GlobalPosition, dt);
        ZoneView2.Show(Director, _camera, Vehicle.GlobalPosition, dt);
    }

    /// <summary>Lebensbalken des stärksten Bosses mit Phase und Schwäche (läuft auf Host und Gast aus der Gegnerliste).</summary>
    private void UpdateBoss()
    {
        int i = Combat.MainBossIndex();
        if (i < 0) { Hud.SetBoss(false, "", 0f, false, -1f, Colors.White, "", false); return; }
        ref readonly var e = ref Combat.Enemies[i];
        string name = Loc.T(e.Def.NameKey) + (e.Enraged ? "  " + Loc.T("BOSS_PHASE2") : "");
        float gauge = -1f;
        var gc = Colors.White;
        string note = "";
        switch (e.Type)
        {
            case EnemyArchetype.CrabBoss:
                note = e.FlipTimer > 0f ? Loc.T("BOSS_NOTE_FLIPPED") : "";
                break;
            case EnemyArchetype.GullKing:
                note = e.Move == BossMove.Grounded ? Loc.T("BOSS_NOTE_GROUNDED") : e.Move is BossMove.DiveAim or BossMove.Diving ? Loc.T("BOSS_NOTE_DIVE") : "";
                break;
            case EnemyArchetype.GrillKing:
                note = e.Move == BossMove.Gagging ? Loc.T("BOSS_NOTE_GAGGING") : e.Move == BossMove.Overheated ? Loc.T("BOSS_NOTE_OPEN") : Loc.T("BOSS_NOTE_LID");
                break;
            case EnemyArchetype.GnomeKing:
                gauge = e.Gauge;
                gc = new Color(1f, 0.85f, 0.3f);
                note = e.Gauge > 0f ? Loc.T("BOSS_NOTE_GUARD") : Loc.T("BOSS_NOTE_EXPOSED");
                break;
            case EnemyArchetype.Kraken:
                gauge = e.Gauge;
                gc = new Color(0.6f, 0.45f, 1f);
                note = e.Move == BossMove.Grabbing ? Loc.T("BOSS_NOTE_GRAB") : e.Hidden ? Loc.T("BOSS_NOTE_SUBMERGED") : "";
                break;
            case EnemyArchetype.MagmaMascot:
                gauge = e.Gauge;
                gc = new Color(1f, 0.5f, 0.1f);
                note = e.Move == BossMove.Cooled ? Loc.T("BOSS_NOTE_COOLED") : Loc.T("BOSS_NOTE_HOT");
                break;
            case EnemyArchetype.Raccoon:
                gauge = e.Gauge > 0f ? e.Gauge : -1f;
                gc = new Color(1f, 0.75f, 0.2f);
                note = e.Move switch
                {
                    BossMove.Fleeing => Loc.T("BOSS_NOTE_FLEE"),
                    BossMove.Stumbled => Loc.T("BOSS_NOTE_STUMBLED"),
                    BossMove.Feasting => Loc.T("BOSS_NOTE_FEAST"),
                    _ => Loc.T("BOSS_NOTE_PROWL"),
                };
                break;
            case EnemyArchetype.Mower:
                // Balken = Akku.
                gauge = e.Gauge;
                gc = e.Gauge <= CombatWorld.MowerLowBattery ? new Color(1f, 0.3f, 0.2f) : new Color(0.5f, 1f, 0.4f);
                note = e.Move switch
                {
                    BossMove.Homing => Loc.T("BOSS_NOTE_HOMING"),
                    BossMove.Docked => Loc.T("BOSS_NOTE_DOCKED"),
                    BossMove.Drained => Loc.T("BOSS_NOTE_DRAINED"),
                    _ => Loc.T("BOSS_NOTE_SHELL"),
                };
                break;
            case EnemyArchetype.Fishmonger:
                gauge = e.Move == BossMove.Mourning ? e.Gauge : -1f;
                gc = new Color(1f, 0.35f, 0.3f);
                note = e.Move switch
                {
                    BossMove.Tangled => Loc.T("BOSS_NOTE_TANGLED"),
                    BossMove.Mourning => Loc.T("BOSS_NOTE_MOURN"),
                    _ => Loc.T("BOSS_NOTE_FLANK"),
                };
                break;
            case EnemyArchetype.Ghost:
                // Balken = Bann (wie lange schon im Scheinwerfer).
                gauge = e.Gauge;
                gc = new Color(0.75f, 0.95f, 1f);
                note = e.Move == BossMove.Banished ? Loc.T("BOSS_NOTE_BANISHED")
                    : InHeadlights(e.Pos) ? Loc.T("BOSS_NOTE_LIT") : Loc.T("BOSS_NOTE_DARK");
                break;
            case EnemyArchetype.Customer:
                // Balken = wie lange er noch schmollt bzw. schlingt; Notiz nennt Phase und Wunschsorte.
                gauge = e.Move is BossMove.Sulking or BossMove.Gobbling ? e.Gauge : -1f;
                gc = e.Move == BossMove.Gobbling ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.45f, 0.35f);
                note = e.Move switch
                {
                    BossMove.Sulking => Loc.T("BOSS_NOTE_SULK"),
                    BossMove.Gobbling => Loc.T("BOSS_NOTE_GOBBLE"),
                    BossMove.Tripped => Loc.T("BOSS_NOTE_TRIPPED"),
                    BossMove.Arriving => "",
                    _ => e.Cap != IceFlavor.None ? Loc.F("BOSS_NOTE_WISH", Loc.T(FlavorKey(e.Cap))) : Loc.T("BOSS_NOTE_CHASE"),
                };
                break;
        }
        float hp = e.Hp / System.Math.Max(1f, e.MaxHp);
        if (e.Type == EnemyArchetype.Fishmonger)
        {
            // Hein und Fiete teilen sich den Balken: beide zusammen, ein Gefallener zählt null.
            float sum = 0f;
            foreach (ref readonly var f in Combat.Enemies.Items) if (f.Type == EnemyArchetype.Fishmonger) sum += f.Hp;
            hp = sum / System.Math.Max(1f, 2f * e.MaxHp);
        }
        Hud.SetBoss(true, name, hp, e.Enraged, gauge, gc, note, Hud.BandShown.Visible);
    }

    /// <summary>Gespenst im Scheinwerferkegel? Aus dem Wagen-Knoten, gilt also auch beim Gast.</summary>
    private bool InHeadlights(System.Numerics.Vector2 p)
    {
        var t = Vehicle.GlobalTransform;
        var fwd = -t.Basis.Z;
        var f = new System.Numerics.Vector2(fwd.X, fwd.Z);
        if (f.LengthSquared() < 1e-4f) return false;
        return CombatWorld.InHeadlights(new System.Numerics.Vector2(t.Origin.X, t.Origin.Z), System.Numerics.Vector2.Normalize(f), p);
    }

    private readonly bool[] _announced = new bool[EnemyArchetypes.All.Length];

    /// <summary>Ein Gegnertyp ist in diesem Run zum ersten Mal zu sehen (Main trägt ihn in den Codex ein).</summary>
    public System.Action<EnemyArchetype>? EnemySeen { get; set; }
    private readonly System.Collections.Generic.Queue<string> _hints = new();
    private float _hintWait;

    /// <summary>
    /// Erster Auftritt eines Sondergegners: kurzer Hinweis, wer ihn erledigt (wie die Zombie-Karte bei Plants vs. Zombies).
    /// Läuft auf Host und Gast gleich, weil es nur die Gegnerliste liest.
    /// </summary>
    private void AnnounceNewEnemies()
    {
        foreach (ref readonly var e in Combat.Enemies.Items)
        {
            int t = (int)e.Type;
            if (t >= _announced.Length || _announced[t]) continue;
            _announced[t] = true;
            EnemySeen?.Invoke(e.Type);
            string key = $"{EnemyArchetypes.All[t].NameKey}_HINT";
            if (Loc.Has(key)) _hints.Enqueue(Loc.T(key));
        }
        // Mehrere Neue auf einmal: nacheinander zeigen, nicht überschreiben.
        _hintWait -= 1f / 60f;
        if (_hintWait <= 0f && _hints.Count > 0)
        {
            Hud.Flash(_hints.Dequeue(), 3.0, MessagePriority.Tip);
            _hintWait = 3.5f;
        }
    }

/// <summary>Sitzplätze für die Wagen-Tafel: Fahrer und Schütze mit Gerät, oder Solo.</summary>
    public readonly record struct Seats(int Driver, string DriverDevice, int Gunner, string GunnerDevice, bool Solo, bool Relaxed = false);

    private readonly System.Collections.Generic.List<TakenCard> _taken = new();

    /// <summary>Wagen-Tafel oben links und Mini-Karten (10.12.2026, vorher Textzeilen).</summary>
    private void UpdateGauges(Seats seats, double combatMs)
    {
        var m = Vehicle.Model;
        var r = Combat.Resources;
        var jump = Vehicle.RoofJump;
        string drive = m.IsTurbo ? Loc.F("HUD_TURBO", m.TurboTimeLeft.ToString("0.0"))
            : m.IsDrifting ? (m.DriftCharged ? Loc.T("HUD_GAUGE_DRIFT_READY") : Loc.F("HUD_DRIFT", m.DriftTime.ToString("0.0")))
            : "";
        string jumpText = jump.State switch
        {
            RoofJumpState.Ready => Loc.T("JUMP_READY"),
            RoofJumpState.Requested => Loc.F("JUMP_REQUEST", jump.RequestTimeLeft.ToString("0.0")),
            RoofJumpState.Jumping => Loc.T("JUMP_JUMPING"),
            _ => Loc.F("JUMP_COOLDOWN", jump.CooldownLeft.ToString("0")),
        };
        Hud.SetGauges(new GaugeData(
            r.Hp, r.MaxHp, r.Fuel, r.IsLowFuel, r.IsReserve, r.Level, r.Xp, r.XpToNext, r.Kills, Combat.Enemies.Count, m.Speed * 3.6f,
            Loc.F("HUD_JUMP", jumpText), jump.State == RoofJumpState.Ready, drive,
            seats.Driver, seats.DriverDevice, seats.Gunner, seats.GunnerDevice, seats.Solo, seats.Relaxed));

        _taken.Clear();
        for (int i = 0; i < Pool.Count; i++)
            if (Pool[i].Kind != CardKind.Special && Pool.TakenCount(i) > 0)
                _taken.Add(new TakenCard(Pool[i].Id, (int)Pool[i].Kind, Pool.TakenCount(i)));
        Hud.SetCards(_taken);

        // Technik-Zeile nur in Entwickler-Builds (Editor, Debug-Export), im Spiel für Spieler aus.
        Hud.SetTech(OS.IsDebugBuild() && ShowTech
            ? Loc.F("HUD_TECH", Combat.Enemies.Count, Combat.Projectiles.Count, Engine.GetFramesPerSecond().ToString("0"), combatMs.ToString("0.00")) + $" · C {(Rig.UseSteepAngle ? "−70°" : "−52°")}"
            : "");
    }

    /// <summary>Technik-Zeile zeigen (Entwickler-Builds; Testskripte für Bilder schalten sie aus).</summary>
    public static bool ShowTech { get; set; } = true;

    private string SpecialText()
    {
        string special = "";
        if (Special.Running != SpecialEffect.None)
            special = Special.FoodComa ? Loc.T("FOOD_COMA") : $"{Loc.T(SpecialName(Special.Running))} {Special.RunningTimeLeft:0.0} s";
        else if (Special.CardIndex >= 0 && Special.CardIndex < Pool.Count)
            special = (Special.WaitingForPartner || Special.RemoteWaiting) ? Loc.T("SPECIAL_WAIT") : Loc.F("SPECIAL_READY", Loc.T(Pool[Special.CardIndex].NameKey));
        special = Join(special, HeatText());
        special = Join(special, OrdersText());
        if (Combat.MortarMounted)
            special = Join(special, Loc.F("HUD_MORTAR", Combat.MortarCharge >= 1f ? Loc.T("MORTAR_READY") : $"{Combat.MortarCharge * 100f:0} %"));
        return special;
    }

    private bool _iceBallWasReady;

    /// <summary>
    /// Ladebalken der Eiskugel für beide (Fahrer und Schütze), dazu ein Banner, sobald sie voll ist.
    /// Liest nur den Kampfzustand, läuft deshalb auf Host und Gast gleich.
    /// </summary>
    private void UpdateIceBall()
    {
        bool mounted = Combat.VehicleSpecial != VehicleSpecialWeapon.None;
        bool ready = mounted && Combat.SpecialReady;
        // Eiswagen: Eiskugel, Müllwagen: Pressladung (07.12.2026). Gleiche Anzeige, eigene Texte.
        // Traktor: Heuballen-Walze, Limousine: Brautstrauß.
        string id = Combat.VehicleSpecial switch
        {
            VehicleSpecialWeapon.Press => "PRESS",
            VehicleSpecialWeapon.HayBale => "HAYBALE",
            VehicleSpecialWeapon.Bouquet => "BOUQUET",
            VehicleSpecialWeapon.FamilyPizza => "FAMILYPIZZA",
            VehicleSpecialWeapon.Foam => "FOAM",
            VehicleSpecialWeapon.Cones => "CONES",
            _ => "ICEBALL",
        };
        string text = !mounted ? "" : ready ? Loc.T(id + "_READY") : Loc.F("HUD_" + id, $"{Combat.SpecialCharge * 100f:0} %");
        Hud.SetSpecialCharge(mounted, Combat.SpecialCharge, text, id switch
        {
            "PRESS" => "weight",
            "HAYBALE" => "wheel",
            "BOUQUET" => "heart",
            "FAMILYPIZZA" => "flame",
            "FOAM" => "snow",
            "CONES" => "crosshair",
            _ => "snow",
        });
        if (ready && !_iceBallWasReady) Hud.Flash(Loc.T(id + "_READY_FLASH"), 2.0);
        _iceBallWasReady = ready;
        UpdateBand();
    }

    /// <summary>
    /// Förderband des Müllwagens: seit 11.12.2026 nicht mehr als Leiste im HUD, sondern am Wagen (offene Tonne leuchtet,
    /// Teile schweben darüber, <see cref="ZweiAmSteuer.Vehicle.HatchMarker"/>). Hier bleibt nur der Fehlwurf-Zähler.
    /// </summary>
    private void UpdateBand() => Hud.SetBand(false, System.ReadOnlySpan<Color>.Empty, default, 0f, "");

    private static string Join(string a, string b) => b.Length == 0 ? a : a.Length == 0 ? b : a + "\n" + b;

    /// <summary>Hitzebalken des Softeis-Werfers, mit grünem Bereich fürs aktive Nachladen.</summary>
    private string HeatText()
    {
        var c = Combat;
        if (c.HotStreak > 0f) return Loc.T("HEAT_STREAK");
        if (!c.Overheated) return c.Heat < 0.05f ? "" : Loc.F("HUD_HEAT", HeatBar(c.Heat));
        if (c.Jammed) return Loc.F("HEAT_OVER", HeatBar(c.Heat)) + " " + Loc.T("HEAT_JAMMED");
        bool window = c.Heat <= CombatWorld.ReloadWindowHigh && c.Heat >= CombatWorld.ReloadWindowLow;
        return Loc.F("HEAT_OVER", HeatBar(c.Heat)) + (window ? " " + Loc.T("HEAT_NOW") : "");
    }

    /// <summary>
    /// Anzeige des Schützen-Werkzeugs und der nächsten offenen Bestellung. Eiswagen, Müllwagen und Limousine zeigen seit
    /// 11.12.2026 keinen Text mehr (Lesbarkeit): Sorte und Gabe als drei Kugeln (<see cref="UpdateFlavors"/>), die offene
    /// Tonne leuchtet am Müllwagen, die Bestellung steht als Form über dem Kunden und der Klappe.
    /// </summary>
    private string OrdersText()
    {
        var c = Combat;
        if (c.IsDrivingSchool) return SignText(c);
        if (!c.IsTractor && !c.IsPizza && !c.IsFireEngine) return "";
        string text = c.IsTractor
            ? (c.BalePressing ? Loc.T("HUD_BALE_PRESSING")
                : c.MowerClogged ? Loc.T("HUD_BASKET_CLOGGED") : Loc.F("HUD_BASKET", $"{c.Basket * 100f:0} %"))
            : c.IsPizza ? OvenText(c)
            : Loc.F("HUD_PRESSURE", HeatBar(c.WaterPressure), $"{c.WaterPressure * 100f:0} %", Loc.T(c.Nozzle switch
            {
                WaterNozzle.Focused => "HUD_NOZZLE_FOCUSED",
                WaterNozzle.Surge => "HUD_NOZZLE_SURGE",
                _ => "HUD_NOZZLE_WIDE",
            }));
        var (wants, best) = NearestOrder();
        if (wants != IceFlavor.None)
            text += "\n" + (c.IsTractor ? Loc.F("HUD_GARDENER", best.ToString("0"))
                : c.IsPizza ? Loc.F("HUD_PIZZA_ORDER", best.ToString("0"))
                : Loc.F("HUD_FIRE", best.ToString("0")));
        return text;
    }

    /// <summary>Wunsch und Entfernung des nächsten wartenden Kunden.</summary>
    private (IceFlavor Wants, float Distance) NearestOrder()
    {
        var pos = new System.Numerics.Vector2(Vehicle.GlobalPosition.X, Vehicle.GlobalPosition.Z);
        float best = float.MaxValue;
        IceFlavor wants = IceFlavor.None;
        foreach (var k in Combat.Customers.Items)
        {
            if (k.State != CustomerState.Waiting) continue;
            float d = System.Numerics.Vector2.Distance(k.Pos, pos);
            if (d < best) { best = d; wants = k.Wants; }
        }
        return (wants, best);
    }

    /// <summary>Drei Kugeln für Sorte (Eiswagen) bzw. Gabe (Limousine); der Müllwagen zeigt die Tonne am Wagen.</summary>
    private void UpdateFlavors()
    {
        var c = Combat;
        bool on = !(c.IsGarbageTruck || c.IsTractor || c.IsPizza || c.IsFireEngine || c.IsDrivingSchool);
        Hud.SetFlavors(on, c.Flavor, on ? NearestOrder().Wants : IceFlavor.None);
    }

    /// <summary>Tonnen des Müllwagens in den Farben der Mützen: Gelb, Grün (Glas), Blau (Papier).</summary>
    public static string BinKey(IceFlavor f) => f switch
    {
        IceFlavor.Strawberry => "BIN_YELLOW",
        IceFlavor.Pistachio => "BIN_GREEN",
        IceFlavor.Blueberry => "BIN_BLUE",
        _ => "FLAVOR_NONE",
    };

    /// <summary>Pizza-Ofen des Rollers: fertige Pizzen, ob die nächste noch heiß ist, und wie weit die nächste gebacken ist.</summary>
    private static string OvenText(CombatWorld c)
    {
        if (c.OvenCount == 0) return Loc.F("HUD_OVEN_EMPTY", $"{c.OvenBake * 100f:0} %");
        string pizzas = new string('●', c.OvenCount) + new string('○', CombatWorld.OvenCapacity - c.OvenCount);
        return Loc.F(c.OvenHeat >= CombatWorld.PizzaHotThreshold ? "HUD_OVEN_HOT" : "HUD_OVEN_COLD", pizzas);
    }

    /// <summary>Fahrschulwagen: Prüfungsbogen (wartende Ansage) bzw. das hochgehaltene Schild, dazu der Punktestand.</summary>
    private static string SignText(CombatWorld c)
    {
        string score = Loc.F("HUD_EXAM", c.SignsPassed, c.SignsFailed);
        string sign = Loc.T(SignKey(c.Sign));
        return c.SignPhase switch
        {
            SignPhase.Pending => Loc.F("HUD_SIGN_PENDING", sign, c.SignTimeLeft.ToString("0")) + "\n" + score,
            SignPhase.Shown => Loc.F("HUD_SIGN_SHOWN", sign, c.SignTimeLeft.ToString("0.0")) + "\n" + score,
            _ => score,
        };
    }

    public static string SignKey(DrivingSign s) => s switch
    {
        DrivingSign.Left => "SIGN_LEFT",
        DrivingSign.Right => "SIGN_RIGHT",
        DrivingSign.Stop => "SIGN_STOP",
        DrivingSign.Fork => "SIGN_FORK",
        _ => "FLAVOR_NONE",
    };

    /// <summary>Gaben der Limousine: Rosen, Reis, Konfetti.</summary>
    public static string GiftKey(IceFlavor f) => f switch
    {
        IceFlavor.Strawberry => "GIFT_ROSES",
        IceFlavor.Pistachio => "GIFT_RICE",
        IceFlavor.Blueberry => "GIFT_CONFETTI",
        _ => "FLAVOR_NONE",
    };

    public static string FlavorKey(IceFlavor f) => f switch
    {
        IceFlavor.Strawberry => "FLAVOR_STRAWBERRY",
        IceFlavor.Pistachio => "FLAVOR_PISTACHIO",
        IceFlavor.Blueberry => "FLAVOR_BLUEBERRY",
        _ => "FLAVOR_NONE",
    };

    private static string HeatBar(float heat)
    {
        const int cells = 10;
        int full = (int)System.MathF.Round(heat * cells);
        var sb = new System.Text.StringBuilder("[");
        for (int i = 0; i < cells; i++)
        {
            bool green = i >= (int)(CombatWorld.ReloadWindowLow * cells) && i < (int)System.MathF.Ceiling(CombatWorld.ReloadWindowHigh * cells);
            sb.Append(i < full ? (green ? '▓' : '█') : (green ? '▒' : '·'));
        }
        return sb.Append(']').ToString();
    }

    public string SpecialName(SpecialEffect e)
    {
        for (int i = 0; i < Pool.Count; i++) if (Pool[i].Special == e) return Pool[i].NameKey;
        return e.ToString();
    }
}
