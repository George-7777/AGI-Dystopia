using System;
using System.Collections.Generic;

public enum ModifierKind { Flat, PercentAdd, PercentMul } // flat - прибавление, percentadd - прибавление в процентах, percentmul - множитель

public sealed class StatModifier
{
    public readonly string Source;      // метка источника стата. Можно использовать для визуализации эффектов
    public readonly ModifierKind Kind;
    public readonly float Value;
    public float RemainingTime;         // < 0 => бесконечно

    public StatModifier(string source, ModifierKind kind, float value, float duration = -1f)
    {
        Source = source;
        Kind = kind;
        Value = value;
        RemainingTime = duration;
    }
}

public sealed class Stat
{
    public float BaseValue;
    private readonly List<StatModifier> _modifiers = new();

    public event Action Changed;

    public float Value
    {
        get
        {
            float flat = 0f, pctAdd = 0f, pctMul = 1f;
            for (int i = 0; i < _modifiers.Count; i++)
            {
                var m = _modifiers[i];
                switch (m.Kind)
                {
                    case ModifierKind.Flat: flat += m.Value; break;
                    case ModifierKind.PercentAdd: pctAdd += m.Value; break;
                    case ModifierKind.PercentMul: pctMul *= m.Value; break;
                }
            }
            return (BaseValue + flat) * (1f + pctAdd) * pctMul;
        }
    }

    public void Add(StatModifier m) { _modifiers.Add(m); Changed?.Invoke(); }

    public void RemoveBySource(string source)
    {
        if (_modifiers.RemoveAll(x => x.Source == source) > 0) Changed?.Invoke();
    }
    public void RemoveAllSource()
    {
        if (_modifiers.Count > 0)
        {
            Changed?.Invoke();
            _modifiers.Clear();
        }
    }

    // тик для слежки за эффектами
    public void Tick(float dt)
    {
        bool changed = false;
        for (int i = _modifiers.Count - 1; i >= 0; i--)
        {
            var m = _modifiers[i];
            if (m.RemainingTime < 0f) continue;
            m.RemainingTime -= dt;
            if (m.RemainingTime <= 0f) { _modifiers.RemoveAt(i); changed = true; }
        }
        if (changed) Changed?.Invoke();
    }
}