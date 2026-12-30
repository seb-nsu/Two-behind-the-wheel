using System.Collections.Generic;
using System.Linq;
using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Combat;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Abschlussboss-Test (<c>--boss-test</c>, 08.12.2026): Die fünf Abschlussbosse, der Finalboss „Der Kunde“ (10.12.2026)
/// und die vier Zwischenbosse (19.12.2026, je einmal mit dem Greifhaken) erscheinen nacheinander vor dem Wagen.
/// Je Boss: eigenes Modell im Renderer, Lebensbalken mit Namen, mindestens ein Angriff mit Vorwarnung (Zielkreis) oder
/// Ablaufwechsel, danach wird er besiegt und sein Knoten verschwindet. Mit <c>--capture=ordner</c> je ein Bild.
/// </summary>
internal sealed class BossScript : RunScript
{
    private static readonly EnemyArchetype[] Order =
        { EnemyArchetype.GullKing, EnemyArchetype.GrillKing, EnemyArchetype.GnomeKing, EnemyArchetype.Kraken, EnemyArchetype.MagmaMascot,
          EnemyArchetype.Customer, EnemyArchetype.Raccoon, EnemyArchetype.Mower, EnemyArchetype.Fishmonger, EnemyArchetype.Ghost };
    private const uint Start = 30, Each = 480;

    private string _error = "";
    private readonly HashSet<EnemyArchetype> _node = new(), _bar = new(), _warned = new(), _moved = new(), _gone = new(), _marked = new(), _hooked = new();
    private BossMove _firstMove;
    private int _defeatedBefore;
    private readonly string? _capture = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--capture="))?["--capture=".Length..];

    public BossScript(Main main) : base(main) { }

    public override bool Fill(uint t, PlayerInputPacket[] packets)
    {
        packets[0] = new PlayerInputPacket { Tick = t };
        packets[1] = new PlayerInputPacket { Tick = t };
        return true;
    }

    private void Fail(string why) => _error = _error.Length == 0 ? why : _error;

    public override void Check(uint t)
    {
        var m = Main;
        var c = m.Combat;
        if (t == 2)
        {
            c.GodMode = true;
            c.SpawningEnabled = false;
            c.Enemies.Clear();
        }
        if (t < Start) return;
        c.Drops.Clear(); // keine Kartenwahl zwischendurch (sie hält den Kampf an)
        int k = (int)((t - Start) / Each);
        uint local = (t - Start) % Each;
        if (k >= Order.Length) { Finish(); return; }
        var type = Order[k];
        if (local == 0)
        {
            _defeatedBefore = c.BossesDefeated;
            var v = m.VehicleSnapForTest();
            var at = v.Pos + v.Forward * (_capture != null ? 12f : 22f);
            bool mid = CombatWorld.IsMidBoss(type);
            if (!(mid ? c.SpawnMidBoss(type, v, at) : c.SpawnFinalBoss(type, v, at))) Fail($"{type} erscheint nicht");
            _firstMove = Boss(c)?.Move ?? BossMove.None;
            return;
        }
        var boss = Boss(c);
        if (local < Each - 60)
        {
            if (boss is not { } e) { Fail($"{type} fehlt nach {local} Bildern"); return; }
            if (e.Type != type) Fail($"falscher Boss {e.Type} statt {type}");
            if (m.Renderer.GetChildren().Any(n => n.Name.ToString().StartsWith($"Boss_{type}_"))) _node.Add(type);
            if (m.Hud.BossBarText.StartsWith(Loc.T(e.Def.NameKey))) _bar.Add(type);
            // Grafikrunde 30.12.2026: Boss-Tafel bleibt oben, die Meldung unter der Bildmitte.
            var (plate, message) = m.Hud.BossAndMessageRects;
            if (local > 3 && plate.HasArea() && plate.End.Y > 170f) Fail($"Boss-Tafel reicht bis {plate.End.Y:0}");
            if (local > 3 && plate.HasArea() && message.HasArea() && message.Position.Y < 270f) Fail($"Meldung beginnt bei {message.Position.Y:0} und verdeckt den Boss");
            // Schwäche am Boss (11.12.2026): Fadenkreuz, Schild, Kälte oder Bimmel über ihm.
            if (m.Renderer.BossMarkIcon.Length > 0) _marked.Add(type);
            if (c.Hazards.Items.ToArray().Any(h => h.Kind == HazardKind.BossWarning) || c.Strikes.Count > 0) _warned.Add(type);
            if (e.Move != _firstMove) _moved.Add(type);
            // Zwergenkönig: Garde wegräumen, dann muss er ungeschützt dastehen.
            if (type == EnemyArchetype.GnomeKing && local == 200)
            {
                for (int j = 0; j < c.Enemies.Count; j++) if (c.Enemies[j].Type == EnemyArchetype.Bucket) c.Enemies[j].Hp = 0f;
                c.FlushDeaths();
            }
            // Zwischenbosse: einmal den Greifhaken ansetzen (Waschbär lässt fallen, Not-Aus, verheddert, gebannt).
            if (CombatWorld.IsMidBoss(type) && local >= 240 && !_hooked.Contains(type) && c.FlipBoss(c.MainBossIndex())) _hooked.Add(type);
            // Für die Bilder: Boss kurz vor dem Wagen festhalten, damit er im Ausschnitt ist.
            if (_capture != null && local is (> 135 and <= 150) or (> 285 and <= 300))
            {
                var at = m.Vehicle.GlobalPosition;
                c.Enemies[c.MainBossIndex()].Pos = new System.Numerics.Vector2(at.X + 3f, at.Z - (type == EnemyArchetype.GullKing ? 2f : 8f));
            }
            if (_capture != null && local is 150 or 300) m.GetViewport().GetTexture().GetImage().SavePng($"{_capture}/boss_{k + 1}_{type}_{local}.png");
        }
        else if (local == Each - 60 && boss is { })
        {
            int i = c.MainBossIndex();
            c.Enemies[i].DamageScale = 1f;
            c.Enemies.DamageFrom(i, 100000f, DamageSource.Special, null);
            c.FlushDeaths();
            c.Hazards.Clear();
            for (int j = 0; j < c.Enemies.Count; j++) c.Enemies[j].Hp = 0f; // Garde, gerufene Möwen und Fietes Bruder weg
            c.FlushDeaths();
        }
        else if (local == Each - 2)
        {
            if (c.BossesDefeated != _defeatedBefore + 1) Fail($"{type} nicht als besiegt gezählt");
            if (!m.Renderer.GetChildren().Any(n => n.Name.ToString().StartsWith($"Boss_{type}_"))) _gone.Add(type);
        }
    }

    private static Enemy? Boss(CombatWorld c)
    {
        int i = c.MainBossIndex();
        return i < 0 ? null : c.Enemies[i];
    }

    private void Finish()
    {
        foreach (var type in Order)
        {
            if (!_node.Contains(type)) Fail($"{type}: kein Modell-Knoten");
            if (!_bar.Contains(type)) Fail($"{type}: kein Lebensbalken");
            if (!_warned.Contains(type)) Fail($"{type}: kein Angriff mit Vorwarnung");
            if (!_moved.Contains(type)) Fail($"{type}: Ablauf wechselt nie");
            if (!_gone.Contains(type)) Fail($"{type}: Knoten bleibt nach dem Sieg");
            if (CombatWorld.IsMidBoss(type) && !_hooked.Contains(type)) Fail($"{type}: Haken wirkt nicht");
            // Möwenkönig (nur am Boden) und Kunde (nur beim Schlingen, Stolpern, Schmollen) zeigen sie nicht immer.
            if (!_marked.Contains(type) && type is not (EnemyArchetype.GullKing or EnemyArchetype.Customer)) Fail($"{type}: keine Schwäche-Marke");
        }
        if (!Loc.Has("ENEMY_GULL_KING_HINT") || !Loc.Has("BOSS_NOTE_GRAB")) Fail("Boss-Texte fehlen (Import?)");
        string report = $"bosse={Main.Combat.BossesDefeated} warnungen={_warned.Count} treffer={Main.Combat.BossStrikeHits} ausgewichen={Main.Combat.BossStrikesDodged} geklaut={Main.Combat.XpStolen}";
        if (_error.Length == 0) GD.Print($"BOSS-TEST OK: {report}");
        else GD.PrintErr($"BOSS-TEST FEHLER: {_error}. {report}");
        Main.GetTree().Quit(_error.Length == 0 ? 0 : 1);
    }
}
