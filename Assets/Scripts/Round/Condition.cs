using System;
using UnityEngine;

// Условие уровня. Количество отрицаний задаёт семантику:
// чётное число — "равно", нечётное — "не равно".
[Serializable]
public sealed class Condition
{
    public enum ConditionType
    {
        Form,
        Color,
        All,
        Any
    }

    public ConditionType Type = ConditionType.Any;

    public Form form;
    [Min(0)] public int formNegations;

    public Color color;
    [Min(0)] public int colorNegations;

    public bool Matches(FigureModel figure)
    {
        if (figure == null)
            return false;

        switch (Type)
        {
            case ConditionType.Form:
                return MatchesForm(figure.form);
            case ConditionType.Color:
                return MatchesColor(figure.color);
            case ConditionType.All:
                return MatchesForm(figure.form) && MatchesColor(figure.color);
            case ConditionType.Any:
                return true;
            default:
                return false;
        }
    }

    public bool MatchesForm(Form candidate)
    {
        return IsNegated(formNegations) ? candidate != form : candidate == form;
    }

    public bool MatchesColor(Color candidate)
    {
        return IsNegated(colorNegations) ? !FigureCatalog.IsSameColor(candidate, color) : FigureCatalog.IsSameColor(candidate, color);
    }

    public static bool IsNegated(int negations)
    {
        return (negations & 1) == 1;
    }
}
