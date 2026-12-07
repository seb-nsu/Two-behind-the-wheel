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
/// Hafen-Test (<c>--hafen-test --biom=hafen</c>, 07.12.2026): Arena ist der Hafen, Kampf und Musik kennen das Biom, es
/// gibt Containerstapel, vier Kräne mit Container am Haken und Fischfässer. Ein Fischfass platzt zum Köder und lockt
/// Möwen auf den Boden; der Wagen fällt einmal ins Hafenbecken und wird mit dem Rettungsring an Land gesetzt.
/// </summary>
internal sealed class HarbourScript : RunScript
{
    private Vector3 _start;
    private string _error = "";
    private int _propsAtStart, _stacks, _baitHazards;
    private int _lured;

    private readonly string? _capture = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--capture="))?["--capture=".Length..];

    public HarbourScript(Main main) : base(main) { }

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

    private static BreakableProp? First(PropKind kind) =>
        ArenaBuilder.Props.FirstOrDefault(p => GodotObject.IsInstanceValid(p) && !p.IsBroken && p.Kind == kind);

    public override void Check(uint t)
    {
        var m = Main;
        if (t == 2)
        {
            m.Combat.GodMode = true;
            var arena = m.GetChildren().OfType<ArenaBuilder>().FirstOrDefault();
            if (arena?.Biome != BiomeId.Harbour) Fail($"Arena ist {arena?.Biome} statt Hafen");
            if (m.Combat.Biome != BiomeId.Harbour) Fail("Kampf kennt das Biom nicht");
            if (MusicPlayer.Current?.Biome.Biome != 4) Fail("Musik nicht im Hafen-Rahmen");
            _propsAtStart = ArenaBuilder.Props.Count;
            // Godot benennt gleichnamige Geschwister um, darum nach Stufe und Farbe zählen.
            _stacks = ArenaBuilder.Props.Count(p => p.Tier == CollisionTier.Heavy && p.Kind == PropKind.Plain && ArenaBuilder.ContainerColors.Contains(p.Color));
            if (_propsAtStart < 250 || _propsAtStart > 1600) Fail($"{_propsAtStart} Props (erwartet 250 bis 1600)");
            if (_stacks != HarbourLayout.Stacks().Count) Fail($"{_stacks} Containerstapel statt {HarbourLayout.Stacks().Count}");
            if (ArenaBuilder.Props.Count(p => p.Tier == CollisionTier.Heavy && p.Color.IsEqualApprox(ArenaBuilder.CraneYellow)) != HarbourLayout.Cranes.Length) Fail("Kräne fehlen");
            if (ArenaBuilder.Props.Count(p => p.Kind == PropKind.Container && p.Throwable) < HarbourLayout.Cranes.Length) Fail("Container am Haken fehlen");
            if (!ArenaBuilder.Props.Any(p => p.Kind == PropKind.FishBarrel && p.Throwable)) Fail("keine werfbaren Fischfässer");
            if (!ArenaBuilder.Props.Any(p => p.Tier == CollisionTier.Heavy && p.Color.IsEqualApprox(Colors.White))) Fail("kein Leuchtturm");
            if (!ZweiAmSteuer.UI.Loc.Has("RESCUE_RING") || !ZweiAmSteuer.UI.Loc.Has("BIOME_HARBOUR")) Fail("Hafen-Texte fehlen (Import?)");
            if (arena!.DepotDefs != HarbourLayout.Depots) Fail("Lagerplätze sind nicht die vom Hafen");
            if (Enumerable.Range(0, arena.DepotDefs.Length).Any(i => arena.DepotPresent(i) != arena.DepotDefs[i].Count)) Fail("Lagerplatz nicht voll");
        }
        if (t == 30)
        {
            // Fischfass mit drei Möwen in der Nähe platzen lassen.
            var barrel = First(PropKind.FishBarrel);
            if (barrel == null) Fail("kein Fischfass");
            else
            {
                var at = new System.Numerics.Vector2(barrel.GlobalPosition.X, barrel.GlobalPosition.Z);
                for (int k = 0; k < 3; k++) m.Combat.Enemies.Spawn(at + new System.Numerics.Vector2(4f * (k - 1), 8f), EnemyArchetype.Gull);
                m.Combat.Enemies.RebuildGrid();
                barrel.Break(Vector3.Zero);
            }
        }
        if (t == 32) _baitHazards = m.Combat.Hazards.Items.ToArray().Count(h => h.Kind == HazardKind.FishBait);
        if (t == 200) m.Vehicle.Teleport(new Vector3(90f, 0.3f, -15f), 0f, 8f); // neben die Stege ins Hafenbecken
        if (t == 300) _lured = m.Combat.Hazards.GullsLured;
        // Optional mit Grafik: --capture=<Ordner> speichert Bilder.
        if (_capture != null && t is 40 or 150 or 300)
            m.GetViewport().GetTexture().GetImage().SavePng($"{_capture}/hafen_{t:000}.png");
        if (t < 420) return;

        var pos = new System.Numerics.Vector2(m.Vehicle.GlobalPosition.X, m.Vehicle.GlobalPosition.Z);
        float moved = (m.Vehicle.GlobalPosition - _start).Length();
        if (_baitHazards < 1) Fail("Fischfass gab keinen Köder");
        if (_lured < 1) Fail("keine Möwe am Köder gelandet");
        if (m.WaterFalls < 1) Fail("Sturz ins Wasser nicht erkannt");
        if (HarbourLayout.InDeepWater(pos)) Fail("Wagen steht noch im Wasser");
        if (moved < 20f) Fail($"nur {moved:0} m vom Start");
        string report = $"biom={NetSession.Biome} props={_propsAtStart} stapel={_stacks} koeder={_baitHazards} moewen={_lured} stuerze={m.WaterFalls} gegner={m.Combat.Enemies.Count}";
        if (_error.Length == 0) GD.Print($"HAFEN-TEST OK: {report}");
        else GD.PrintErr($"HAFEN-TEST FEHLER: {_error}. {report}");
        m.GetTree().Quit(_error.Length == 0 ? 0 : 1);
    }
}
