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
/// Kleingarten-Test (<c>--garten-test --biom=garten</c>, 07.12.2026): Arena ist die Kleingartenkolonie, Kampf und Musik
/// kennen das Biom, es gibt Hecken, Zwergen-Statuen, Hydranten und volle Lagerplätze. Eine Statue zerspringt in Splitter,
/// die Gegner treffen, ein Düngersack gibt die Ätzwolke, ein Rasensprenger die Fontäne; der Wagen fährt den Hauptweg.
/// </summary>
internal sealed class GardenScript : RunScript
{
    private Vector3 _start;
    private string _error = "";
    private int _propsAtStart, _hedges, _statues, _shrapnelKills;
    private bool _acidOk, _sprayOk;

    private readonly string? _capture = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--capture="))?["--capture=".Length..];

    public GardenScript(Main main) : base(main) { }

    public override bool Fill(uint t, PlayerInputPacket[] packets)
    {
        var p1 = new PlayerInputPacket { Tick = t };
        var p2 = new PlayerInputPacket { Tick = t };
        if (t == 1) _start = Main.Vehicle.GlobalPosition;
        if (t < 360) p1.Primary = 1f; // geradeaus über den Hauptweg
        packets[0] = p1;
        packets[1] = p2;
        return true;
    }

    private void Fail(string why) => _error = _error.Length == 0 ? why : _error;

    private static BreakableProp? First(PropKind kind) =>
        ArenaBuilder.Props.FirstOrDefault(p => GodotObject.IsInstanceValid(p) && !p.IsBroken && p.Kind == kind);

    public override void Check(uint t)
    {
        var m = Main;
        if (t == 2)
        {
            m.Combat.GodMode = true;
            var arena = m.GetChildren().OfType<ArenaBuilder>().FirstOrDefault();
            if (arena?.Biome != BiomeId.Garden) Fail($"Arena ist {arena?.Biome} statt Kleingarten");
            if (m.Combat.Biome != BiomeId.Garden) Fail("Kampf kennt das Biom nicht");
            if (MusicPlayer.Current?.Biome.Biome != 3) Fail("Musik nicht im Kleingarten-Rahmen");
            _propsAtStart = ArenaBuilder.Props.Count;
            _hedges = ArenaBuilder.Props.Count(p => p.Tier == CollisionTier.Medium && p.Color.IsEqualApprox(new Color(0.2f, 0.45f, 0.2f)));
            _statues = ArenaBuilder.Props.Count(p => p.Kind == PropKind.GnomeStatue);
            if (_propsAtStart < 600 || _propsAtStart > 1600) Fail($"{_propsAtStart} Props (erwartet 600 bis 1600)");
            if (_hedges < 100) Fail($"nur {_hedges} Heckenstücke");
            if (_statues < 60) Fail($"nur {_statues} Zwergen-Statuen");
            if (ArenaBuilder.Props.Count(p => p.Kind == PropKind.Hydrant) != GardenLayout.Hydrants.Count) Fail("Hydranten fehlen");
            if (!ArenaBuilder.Props.Any(p => p.Kind == PropKind.Sprinkler)) Fail("keine Rasensprenger");
            if (!ArenaBuilder.Props.Any(p => p.Kind == PropKind.Fertilizer && p.Throwable)) Fail("keine werfbaren Düngersäcke");
            if (!ArenaBuilder.Props.Any(p => p.Name.ToString().StartsWith("Obstbaum") && p.Tier == CollisionTier.Heavy)) Fail("keine Obstbäume (Anker)");
            if (!ZweiAmSteuer.UI.Loc.Has("ACID_CLOUD") || !ZweiAmSteuer.UI.Loc.Has("BIOME_GARDEN")) Fail("Kleingarten-Texte fehlen (Import?)");
            if (arena!.DepotDefs != GardenLayout.Depots) Fail("Lagerplätze sind nicht die vom Kleingarten");
            if (Enumerable.Range(0, arena.DepotDefs.Length).Any(i => arena.DepotPresent(i) != arena.DepotDefs[i].Count)) Fail("Lagerplatz nicht voll");
        }
        if (t == 30)
        {
            // Statue mit drei Zwergen daneben zerspringen lassen.
            var statue = First(PropKind.GnomeStatue);
            if (statue == null) Fail("keine Statue");
            else
            {
                var at = new System.Numerics.Vector2(statue.GlobalPosition.X, statue.GlobalPosition.Z);
                for (int k = 0; k < 3; k++) m.Combat.Enemies.Spawn(at + new System.Numerics.Vector2(1.5f * (k - 1), 2f));
                m.Combat.Enemies.RebuildGrid();
                int before = m.Combat.Enemies.Count;
                statue.Break(new Vector3(6f, 0, 0));
                _shrapnelKills = before - m.Combat.Enemies.Items.ToArray().Count(e => e.Hp > 0f);
            }
            First(PropKind.Fertilizer)?.Break(Vector3.Zero);
            First(PropKind.Sprinkler)?.Break(Vector3.Zero);
        }
        if (t == 32)
        {
            var hz = m.Combat.Hazards.Items.ToArray();
            _acidOk = hz.Any(h => h.Kind == HazardKind.Acid);
            _sprayOk = hz.Any(h => h.Kind == HazardKind.Spray);
        }
        // Optional mit Grafik: --capture=<Ordner> speichert Bilder.
        if (_capture != null && t is 40 or 150 or 300)
            m.GetViewport().GetTexture().GetImage().SavePng($"{_capture}/garten_{t:000}.png");
        if (_capture != null && t == 250) m.Vehicle.Teleport(new Vector3(-64f, 0.3f, -90f), 0f, 10f); // Gartenweg durch die Alte Kolonie
        if (t < 420) return;

        float moved = (m.Vehicle.GlobalPosition - _start).Length();
        if (m.GnomeStatuesBroken < 1) Fail("Statue hat keine Splitter ausgelöst");
        if (_shrapnelKills < 3) Fail($"Splitter haben nur {_shrapnelKills} Zwerge erledigt");
        if (!_acidOk) Fail("keine Dünger-Wolke");
        if (!_sprayOk) Fail("keine Fontäne");
        if (moved < 40f) Fail($"nur {moved:0} m gefahren");
        string report = $"biom={NetSession.Biome} props={_propsAtStart} hecken={_hedges} statuen={_statues} splitter={_shrapnelKills} duenger={_acidOk} fontaene={_sprayOk} gefahren={moved:0} m gegner={m.Combat.Enemies.Count}";
        if (_error.Length == 0) GD.Print($"GARTEN-TEST OK: {report}");
        else GD.PrintErr($"GARTEN-TEST FEHLER: {_error}. {report}");
        m.GetTree().Quit(_error.Length == 0 ? 0 : 1);
    }
}
