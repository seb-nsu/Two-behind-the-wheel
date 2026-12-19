using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Run;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Einstieg und Solo entspannt (<c>--einstieg-test --einstieg=1</c>, Gutachten 11.12.2026, Punkte 7 und 8):
/// Solo im Hof der ersten Schicht. Geprüft wird: keine Tagesaufträge, keine Funk-Aufträge, die Bimmel ist da (seit
/// 18.12.2026 schon in der ersten Runde), keine
/// Kompromiss- und Sonderkarten im Angebot; der Hof-Kunde wartet und wird vom Automaten bedient, ohne dass der Spieler
/// zielt oder feuert; danach in der Arena trifft der Automat einen Zwerg vor dem Wagen.
/// </summary>
internal sealed class EinstiegScript : RunScript
{
    private const uint Limit = 20 * 60;
    private string _error = "";
    private bool _checked, _placed, _skipped;
    private uint _servedAt, _skippedAt;
    private int _killsAtSkip;

    public override string? DefaultLanguage => "de";

    public EinstiegScript(Main main) : base(main) { }

    public override void Prepare() => Main.Combat.GodMode = true;

    public override bool Fill(uint t, PlayerInputPacket[] packets)
    {
        var m = Main;
        if (t == 1)
        {
            Main.SoloForced = true;
            m.UpdateSoloForTest();
            m.StartHofForTest();
        }
        var hof = m.Director.Hof;
        if (hof.Active && hof.HasOrder && !hof.Served && !_placed && t > 2)
        {
            // Vor den Kunden stellen (der Test prüft die Bedienung, nicht das Fahren).
            _placed = true;
            var c = Courtyard.CustomerPos;
            m.Vehicle.Teleport(new Vector3(c.X, 0.3f, c.Y + 9f), 0f, 0f);
        }
        if (hof.Served && hof.Active && !_skipped && t > _servedAt + 30)
        {
            _skipped = true;
            _skippedAt = t;
            m.SkipHofForTest();
            _killsAtSkip = m.Combat.Report.TotalKills;
            m.Combat.SpawningEnabled = false;
            m.Combat.Enemies.Spawn(ZweiAmSteuer.Core.World.Biomes.ArenaStart(ZweiAmSteuer.Net.NetSession.Biome) + new System.Numerics.Vector2(0f, -10f)); // vor dem Wagen am Start
        }
        // Der Spieler fährt nicht, zielt nicht und feuert nicht: alles macht der Automat.
        packets[0] = new PlayerInputPacket { Tick = t };
        packets[1] = packets[0];
        return true;
    }

    private void Fail(string why) => _error = _error.Length == 0 ? why : _error;

    public override void Check(uint t)
    {
        var m = Main;
        var hof = m.Director.Hof;
        if (t == 3 && !_checked)
        {
            _checked = true;
            var o = m.Onboarding;
            if (o.Stage != 1) Fail($"Stufe {o.Stage} statt 1");
            if (!m.SoloRelaxed) Fail("Solo entspannt nicht aktiv");
            if (!m.Combat.HasChime) Fail("keine Bimmel in der ersten Schicht");
            if (m.Chef.OrdersEnabled) Fail("Funk-Aufträge in der ersten Schicht");
            if (m.Shift.Goals[0] != DailyGoal.None) Fail("Tagesaufträge in der ersten Schicht");
            for (int i = 0; i < m.Pool.Count; i++)
                if (m.Pool[i].Kind is CardKind.Compromise or CardKind.Special && !m.Pool.IsExcluded(i)) Fail($"Karte {m.Pool[i].Id} nicht gesperrt");
            if (!hof.HasOrder || m.Combat.Customers.Count != 1) Fail("kein Hof-Kunde");
            if (!m.OrderHudTextForTest().Contains("Hof 1/4")) Fail($"Hof-Hinweis falsch: {m.OrderHudTextForTest()}");
        }
        if (_servedAt == 0 && hof.Served)
        {
            _servedAt = t;
            if (m.Combat.Report.OrdersServed != 0) Fail("Hof-Kunde zählt in der Runde");
        }
        if (_skipped && t == _skippedAt + 2 && m.Combat.Customers.Count != 0) Fail("Hof-Kunde nach dem Hof noch da");
        bool killed = _skipped && m.Combat.Report.TotalKills > _killsAtSkip;
        bool timeout = t >= Limit || (_skipped && t > _skippedAt + 300);
        if (!killed && !timeout) return;
        if (!hof.Served) Fail("Hof-Kunde nicht bedient");
        if (!killed) Fail("Automat trifft den Zwerg nicht");
        if (_error.Length == 0) GD.Print($"EINSTIEG-TEST OK: bedient nach {_servedAt} Ticks, Zwerg nach {t - _skippedAt} Ticks");
        else GD.PrintErr($"EINSTIEG-TEST FEHLER: {_error}");
        Main.SoloForced = false;
        Main.GetTree().Quit(_error.Length == 0 ? 0 : 1);
    }
}
