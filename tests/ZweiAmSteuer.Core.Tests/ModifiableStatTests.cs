using ZweiAmSteuer.Core.Stats;
using Xunit;

namespace ZweiAmSteuer.Core.Tests;

public class ModifiableStatTests
{
    private const float Precision = 0.0001f;

    [Fact]
    public void Without_modifiers_value_equals_base()
    {
        var stat = new ModifiableStat(100f);
        Assert.Equal(100f, stat.Value, Precision);
    }

    [Fact]
    public void Flat_bonuses_are_added_before_percentages()
    {
        var stat = new ModifiableStat(10f);
        stat.AddModifier(new(StatModifierKind.Flat, 5f, "frontschild"));
        stat.AddModifier(new(StatModifierKind.PercentAdditive, 1f, "schwerer-unterboden"));
        Assert.Equal(30f, stat.Value, Precision); // (10 + 5) × 2
    }

    [Fact]
    public void Additive_percentages_are_summed()
    {
        var stat = new ModifiableStat(100f);
        stat.AddModifier(new(StatModifierKind.PercentAdditive, 0.10f, "a"));
        stat.AddModifier(new(StatModifierKind.PercentAdditive, 0.15f, "b"));
        Assert.Equal(125f, stat.Value, Precision);
    }

    [Fact]
    public void Multiplicative_percentages_compound()
    {
        var stat = new ModifiableStat(100f);
        stat.AddModifier(new(StatModifierKind.PercentMultiplicative, 0.5f, "a"));
        stat.AddModifier(new(StatModifierKind.PercentMultiplicative, 0.2f, "b"));
        Assert.Equal(180f, stat.Value, Precision);
    }

    [Fact]
    public void Full_formula_combines_all_kinds()
    {
        // Frittenfett-Einspritzung als Beispiel: +35 % Tempo (additiv) auf einem Fahrzeug mit Turbo-Modul (×1,2).
        var stat = new ModifiableStat(20f);
        stat.AddModifier(new(StatModifierKind.Flat, 2f, "werkstatt"));
        stat.AddModifier(new(StatModifierKind.PercentAdditive, 0.35f, "frittenfett"));
        stat.AddModifier(new(StatModifierKind.PercentMultiplicative, 0.2f, "turbo"));
        Assert.Equal((20f + 2f) * 1.35f * 1.2f, stat.Value, Precision);
    }

    [Fact]
    public void Removing_a_source_removes_all_its_modifiers()
    {
        var stat = new ModifiableStat(100f);
        stat.AddModifier(new(StatModifierKind.Flat, 10f, "karte"));
        stat.AddModifier(new(StatModifierKind.PercentAdditive, 0.5f, "karte"));
        stat.AddModifier(new(StatModifierKind.Flat, 1f, "werkstatt"));

        Assert.Equal(2, stat.RemoveModifiersFromSource("karte"));
        Assert.Equal(101f, stat.Value, Precision);
        Assert.Equal(0, stat.RemoveModifiersFromSource("karte"));
    }

    [Fact]
    public void Value_is_clamped_to_min_and_max()
    {
        var stat = new ModifiableStat(50f, minValue: 0f, maxValue: 100f);
        stat.AddModifier(new(StatModifierKind.PercentMultiplicative, 2f, "x"));
        Assert.Equal(100f, stat.Value, Precision);

        stat.ClearModifiers();
        stat.AddModifier(new(StatModifierKind.Flat, -80f, "y"));
        Assert.Equal(0f, stat.Value, Precision);
    }

    [Fact]
    public void Changing_base_or_modifiers_raises_changed_and_updates_value()
    {
        var stat = new ModifiableStat(10f);
        int changes = 0;
        stat.Changed += _ => changes++;

        Assert.Equal(10f, stat.Value, Precision);
        stat.BaseValue = 20f;
        stat.AddModifier(new(StatModifierKind.Flat, 5f, "a"));
        Assert.Equal(25f, stat.Value, Precision);
        Assert.Equal(2, changes);

        stat.BaseValue = 20f; // gleicher Wert: kein Event
        Assert.Equal(2, changes);
    }
}
