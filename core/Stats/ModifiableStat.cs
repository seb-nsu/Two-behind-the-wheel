using System;
using System.Collections.Generic;

namespace ZweiAmSteuer.Core.Stats;

/// <summary>
/// Einheitlicher Wert mit Modifikatoren (Unified Stat System, GDD 15.3).
/// Formel: (Basis + Summe Flat) × (1 + Summe PercentAdditive) × Produkt(1 + PercentMultiplicative).
/// Das Ergebnis wird zwischengespeichert und nur nach Änderungen neu berechnet.
/// </summary>
public sealed class ModifiableStat
{
    private readonly List<StatModifier> _modifiers = new();
    private float _baseValue;
    private float _cachedValue;
    private bool _dirty = true;

    public ModifiableStat(float baseValue, float? minValue = null, float? maxValue = null)
    {
        _baseValue = baseValue;
        MinValue = minValue;
        MaxValue = maxValue;
    }

    public float? MinValue { get; }
    public float? MaxValue { get; }

    /// <summary>Wird ausgelöst, wenn sich der berechnete Wert ändern kann.</summary>
    public event Action<ModifiableStat>? Changed;

    public float BaseValue
    {
        get => _baseValue;
        set
        {
            if (_baseValue.Equals(value)) return;
            _baseValue = value;
            MarkDirty();
        }
    }

    public IReadOnlyList<StatModifier> Modifiers => _modifiers;

    public float Value
    {
        get
        {
            if (_dirty)
            {
                _cachedValue = Calculate();
                _dirty = false;
            }
            return _cachedValue;
        }
    }

    public void AddModifier(StatModifier modifier)
    {
        _modifiers.Add(modifier);
        MarkDirty();
    }

    /// <summary>Entfernt alle Modifikatoren einer Herkunft. Gibt die Anzahl entfernter Einträge zurück.</summary>
    public int RemoveModifiersFromSource(string source)
    {
        int removed = _modifiers.RemoveAll(m => m.Source == source);
        if (removed > 0) MarkDirty();
        return removed;
    }

    public void ClearModifiers()
    {
        if (_modifiers.Count == 0) return;
        _modifiers.Clear();
        MarkDirty();
    }

    private float Calculate()
    {
        float flat = 0f;
        float percentAdditive = 0f;
        float multiplier = 1f;

        foreach (var m in _modifiers)
        {
            switch (m.Kind)
            {
                case StatModifierKind.Flat:
                    flat += m.Value;
                    break;
                case StatModifierKind.PercentAdditive:
                    percentAdditive += m.Value;
                    break;
                case StatModifierKind.PercentMultiplicative:
                    multiplier *= 1f + m.Value;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(m.Kind), m.Kind, null);
            }
        }

        float result = (_baseValue + flat) * (1f + percentAdditive) * multiplier;
        if (MinValue is { } min && result < min) result = min;
        if (MaxValue is { } max && result > max) result = max;
        return result;
    }

    private void MarkDirty()
    {
        _dirty = true;
        Changed?.Invoke(this);
    }
}
