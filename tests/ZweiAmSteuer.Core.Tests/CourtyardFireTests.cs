using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Combat;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Im Hof muss der Schütze schießen können (Rückmeldung Sebastian 04.12.2026: „konnte nicht mehr schießen“).</summary>
public class CourtyardFireTests
{
    [Fact]
    public void Im_Hof_feuert_der_Softeis_Werfer_ohne_dass_die_Runde_laeuft()
    {
        var c = new CombatWorld();
        var v = new VehicleSnapshot(new Vector2(0f, 420f), 0f, Vector2.Zero, 2.2f, false, false, false, 1f);
        var aim = new Vector2(10f, 420f); // rechts: Ausgabe-Klappe, im Schussfeld des Eiswagens
        for (int i = 0; i < 30; i++) c.PracticeTick(v, aim, fire: true, 1f / 60f);

        Assert.True(c.Projectiles.Count > 0);
        Assert.Equal(0f, c.Heat);           // ohne Überdruck-Ventil keine Überhitzung (Gutachten 18.12.2026, Punkt 10)
        Assert.Equal(0f, c.Time);           // Uhr steht
        Assert.Equal(0, c.Enemies.Count);   // keine Gegner
        Assert.Equal(1f, c.Resources.Fuel); // kein Sprit verbraucht
    }
}
