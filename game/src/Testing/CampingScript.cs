using System.Linq;
using Godot;
using ZweiAmSteuer.Audio;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.World;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Campingplatz-Test (<c>--camping-test --biom=camping</c>, Paket C-38): Arena ist der Campingplatz, Kampf und
/// Musik kennen das Biom, Propangas-Flaschen zünden sich gegenseitig, ein Dixi-Klo hinterlässt eine Stinkwolke,
/// der Wagen fährt über die Hauptstraße und durch den Testparcours, Gegner kommen nach dem Campingplatz-Mix.
/// </summary>
internal sealed class CampingScript : RunScript
{
    private Vector3 _start;
    private string _error = "";
    private int _propsAtStart;
    private bool _stinkOk, _chainOk;

    private readonly string? _capture = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--capture="))?["--capture=".Length..];

    public CampingScript(Main main) : base(main) { }

    public override bool Fill(uint t, PlayerInputPacket[] packets)
    {
        var p1 = new PlayerInputPacket { Tick = t };
        var p2 = new PlayerInputPacket { Tick = t };
        if (t == 1) _start = Main.Vehicle.GlobalPosition;
        if (t < 360) p1.Primary = 1f; // geradeaus über die Hauptstraße
        packets[0] = p1;
        packets[1] = p2;
        return true;
    }

    private void Fail(string why) => _error = _error.Length == 0 ? why : _error;

    public override void Check(uint t)
    {
        var m = Main;
        if (t == 2)
        {
            m.Combat.GodMode = true;
            var arena = m.GetChildren().OfType<ArenaBuilder>().FirstOrDefault();
            if (arena?.Biome != BiomeId.Camping) Fail($"Arena ist {arena?.Biome} statt Campingplatz");
            if (m.Combat.Biome != BiomeId.Camping) Fail("Kampf kennt das Biom nicht");
            if (MusicPlayer.Current?.Biome.Biome != 2) Fail("Musik nicht im Campingplatz-Rahmen");
            _propsAtStart = ArenaBuilder.Props.Count;
            if (_propsAtStart < 300) Fail($"nur {_propsAtStart} Props");
            if (!ArenaBuilder.Props.Any(p => p.Kind == PropKind.Toilet)) Fail("keine Dixi-Klos");
            if (!ZweiAmSteuer.UI.Loc.Has("STINK_CLOUD") || !ZweiAmSteuer.UI.Loc.Has("BIOME_CAMPING")) Fail("Campingplatz-Texte fehlen (Import?)");
            if (!ArenaBuilder.Props.Any(p => p.Tier == CollisionTier.Heavy && p.Name.ToString().Contains("WohnwagenAusgebrannt"))) Fail("keine ausgebrannten Wohnwagen");
            if (arena!.DepotDefs != CampingLayout.Depots) Fail("Lagerplätze sind nicht die vom Campingplatz");
            if (Enumerable.Range(0, arena.DepotDefs.Length).Any(i => arena.DepotPresent(i) != arena.DepotDefs[i].Count)) Fail("Lagerplatz nicht voll");
        }
        if (t == 30)
        {
            // Eine Gasflasche mit Nachbarin zünden.
            var first = ArenaBuilder.Props.FirstOrDefault(p => GodotObject.IsInstanceValid(p) && p.Kind == PropKind.Propane
                && ArenaBuilder.Props.Any(o => o != p && GodotObject.IsInstanceValid(o) && o.Kind == PropKind.Propane && (o.GlobalPosition - p.GlobalPosition).Length() < 3f));
            if (first == null) Fail("keine Gasflaschen-Gruppe");
            else first.Break(Vector3.Zero);
            ArenaBuilder.Props.First(p => GodotObject.IsInstanceValid(p) && p.Kind == PropKind.Toilet).Break(new Vector3(8f, 0, 0));
        }
        // Optional mit Grafik: --capture=<Ordner> speichert Bilder (Gassen von oben, Stinkwolke).
        if (_capture != null && t is 40 or 150 or 300)
            m.GetViewport().GetTexture().GetImage().SavePng($"{_capture}/camping_{t:000}.png");
        if (_capture != null && t == 250) m.Vehicle.Teleport(new Vector3(50f, 0.3f, -70f), 0f, 12f); // in eine Gasse zwischen den Stellplatz-Gruppen
        if (t == 32) _stinkOk = m.Combat.Hazards.Items.ToArray().Any(h => h.Kind == HazardKind.Stink);
        if (t == 70) _chainOk = m.PropaneChained > 0;
        if (t == 200)
        {
            // Gegner nach dem Mix: späte Typen vorziehen, wie sie am Campingplatz kämen.
            var here = new System.Numerics.Vector2(m.Vehicle.GlobalPosition.X, m.Vehicle.GlobalPosition.Z);
            m.Combat.Enemies.Spawn(here + new System.Numerics.Vector2(8f, -10f), EnemyArchetype.Kamikaze);
            m.Combat.Enemies.Spawn(here + new System.Numerics.Vector2(-8f, -10f), EnemyArchetype.Mole);
        }
        if (t < 420) return;

        float moved = (m.Vehicle.GlobalPosition - _start).Length();
        bool movedOk = moved > 40f;
        if (!_stinkOk) Fail("keine Stinkwolke");
        if (!_chainOk) Fail("keine Kettenreaktion");
        if (!movedOk) Fail($"nur {moved:0} m gefahren");
        string report = $"biom={NetSession.Biome} props={_propsAtStart} kette={m.PropaneChained} stinkwolke={_stinkOk} gefahren={moved:0} m zerlegt={m.Vehicle.PropsBroken} gegner={m.Combat.Enemies.Count}";
        if (_error.Length == 0) GD.Print($"CAMPING-TEST OK: {report}");
        else GD.PrintErr($"CAMPING-TEST FEHLER: {_error}. {report}");
        m.GetTree().Quit(_error.Length == 0 ? 0 : 1);
    }
}
