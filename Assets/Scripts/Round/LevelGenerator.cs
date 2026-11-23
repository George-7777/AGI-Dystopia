using System.Collections.Generic;
using UnityEngine;

public sealed class GeneratedLevel
{
    public GeneratedLevel(LevelModel model, IReadOnlyList<FigureModel> figures)
    {
        Model = model;
        Figures = figures;
    }

    public LevelModel Model { get; }
    public IReadOnlyList<FigureModel> Figures { get; }
}

// Генерирует данные уровня. Не создаёт GameObjects и не зависит от сцены.
public sealed class LevelGenerator
{
    private const int MaxGenerationAttempts = 50;

    public GeneratedLevel Generate(LevelGenerationSettings settings, IReadOnlyList<Vector2> positions)
    {
        settings ??= new LevelGenerationSettings();

        LevelModel level = CreateLevel(settings);
        List<FigureModel> figures = CreateFigures(level, settings, positions);
        return new GeneratedLevel(level, figures);
    }

    private static LevelModel CreateLevel(LevelGenerationSettings settings)
    {
        LevelModel level = new();

        for (int attempt = 0; attempt < MaxGenerationAttempts; attempt++)
        {
            level.Configure(CreateConditions(settings), settings.GetRandomDuration());
            if (FindFigure(level, settings, shouldMatch: true) != null)
                return level;
        }

        // Крайний случай (например, один допустимый цвет и условие "НЕ этот цвет"):
        // убираем отрицания, чтобы уровень гарантированно был решаемым.
        foreach (Condition condition in level.Conditions)
        {
            condition.formNegations = 0;
            condition.colorNegations = 0;
        }

        level.Configure(level.Conditions, settings.GetRandomDuration());
        return level;
    }

    private static List<Condition> CreateConditions(LevelGenerationSettings settings)
    {
        bool useAnd = settings.withAnd;
        bool useOr = settings.withOr;

        if (useAnd && useOr)
        {
            if (Random.value < 0.5f)
                useAnd = false;
            else
                useOr = false;
        }

        if (useAnd)
            return new List<Condition> { CreateCondition(settings.withForms, settings.withColors, settings) };

        if (useOr)
        {
            int count = Mathf.Max(2, settings.orConditionCount);
            List<Condition> conditions = new(count);
            for (int i = 0; i < count; i++)
            {
                bool formFirst = Random.value < 0.5f;
                conditions.Add(CreateCondition(
                    formFirst && settings.withForms,
                    !formFirst && settings.withColors,
                    settings));
            }

            return conditions;
        }

        bool useForm = Random.value < 0.5f;
        return new List<Condition>
        {
            CreateCondition(useForm && settings.withForms, !useForm && settings.withColors, settings)
        };
    }

    private static Condition CreateCondition(bool withForm, bool withColor, LevelGenerationSettings settings)
    {
        Condition condition = new();

        if (withForm)
        {
            condition.form = Pick(settings.GetAllowedForms());
            condition.formNegations = Random.Range(0, Mathf.Max(0, settings.maxNegations));
        }

        if (withColor)
        {
            condition.color = Pick(settings.GetAllowedColors());
            condition.colorNegations = Random.Range(0, Mathf.Max(0, settings.maxNegations));
        }

        if (withForm && withColor)
            condition.Type = Condition.ConditionType.All;
        else if (withForm)
            condition.Type = Condition.ConditionType.Form;
        else if (withColor)
            condition.Type = Condition.ConditionType.Color;
        else
            condition.Type = Condition.ConditionType.Any;

        return condition;
    }

    private static List<FigureModel> CreateFigures(
        LevelModel level,
        LevelGenerationSettings settings,
        IReadOnlyList<Vector2> positions)
    {
        int figuresCount = Mathf.Max(1, positions?.Count ?? settings.GetFigureCount());
        bool canCreateIncorrect = FindFigure(level, settings, shouldMatch: false) != null;
        int correctCount = canCreateIncorrect && figuresCount > 1
            ? Random.Range(1, figuresCount)
            : figuresCount;
        bool[] correctFlags = BuildCorrectness(figuresCount, correctCount);

        List<FigureModel> figures = new(figuresCount);
        for (int i = 0; i < figuresCount; i++)
        {
            Vector2 position = positions != null && i < positions.Count ? positions[i] : Vector2.zero;
            FigureModel figure = CreateFigure(level, settings, correctFlags[i]);
            figure.position = position;
            figures.Add(figure);
        }

        return figures;
    }

    private static bool[] BuildCorrectness(int figuresCount, int correctCount)
    {
        bool[] flags = new bool[figuresCount];
        for (int i = 0; i < correctCount; i++)
            flags[i] = true;

        for (int i = flags.Length - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (flags[i], flags[j]) = (flags[j], flags[i]);
        }

        return flags;
    }

    private static FigureModel CreateFigure(LevelModel level, LevelGenerationSettings settings, bool shouldMatch)
    {
        for (int attempt = 0; attempt < MaxGenerationAttempts; attempt++)
        {
            Condition condition = Pick(level.Conditions);
            FigureModel figure = shouldMatch
                ? CreateMatchingFigure(condition, settings)
                : CreateNonMatchingFigure(condition, settings);

            if (figure != null && level.MatchesAny(figure) == shouldMatch)
                return figure;
        }

        // Детерминированный поиск: перебираем все допустимые сочетания формы и цвета.
        FigureModel fallback = FindFigure(level, settings, shouldMatch);
        return fallback ?? CreateRandomFigure(settings);
    }

    private static FigureModel CreateMatchingFigure(Condition condition, LevelGenerationSettings settings)
    {
        if (condition == null)
            return null;

        FigureModel figure = CreateRandomFigure(settings);
        IReadOnlyList<Form> forms = settings.GetAllowedForms();
        IReadOnlyList<Color> colors = settings.GetAllowedColors();

        switch (condition.Type)
        {
            case Condition.ConditionType.Form:
                bool formEqual = !Condition.IsNegated(condition.formNegations);
                return TryPickForm(forms, condition.form, formEqual, out figure.form) ? figure : null;

            case Condition.ConditionType.Color:
                bool colorEqual = !Condition.IsNegated(condition.colorNegations);
                return TryPickColor(colors, condition.color, colorEqual, out figure.color) ? figure : null;

            case Condition.ConditionType.All:
                bool allFormEqual = !Condition.IsNegated(condition.formNegations);
                bool allColorEqual = !Condition.IsNegated(condition.colorNegations);
                if (!TryPickForm(forms, condition.form, allFormEqual, out figure.form))
                    return null;
                return TryPickColor(colors, condition.color, allColorEqual, out figure.color) ? figure : null;

            case Condition.ConditionType.Any:
                return figure;

            default:
                return null;
        }
    }

    private static FigureModel CreateNonMatchingFigure(Condition condition, LevelGenerationSettings settings)
    {
        if (condition == null || condition.Type == Condition.ConditionType.Any)
            return null;

        FigureModel figure = CreateRandomFigure(settings);
        IReadOnlyList<Form> forms = settings.GetAllowedForms();
        IReadOnlyList<Color> colors = settings.GetAllowedColors();

        switch (condition.Type)
        {
            case Condition.ConditionType.Form:
            {
                bool formMustEqual = !Condition.IsNegated(condition.formNegations);
                return TryPickForm(forms, condition.form, !formMustEqual, out figure.form) ? figure : null;
            }

            case Condition.ConditionType.Color:
            {
                bool colorMustEqual = !Condition.IsNegated(condition.colorNegations);
                return TryPickColor(colors, condition.color, !colorMustEqual, out figure.color) ? figure : null;
            }

            case Condition.ConditionType.All:
            {
                bool breakForm = Random.value < 0.5f;
                if (breakForm)
                {
                    bool formMustEqual = !Condition.IsNegated(condition.formNegations);
                    return TryPickForm(forms, condition.form, !formMustEqual, out figure.form) ? figure : null;
                }

                bool colorMustEqual = !Condition.IsNegated(condition.colorNegations);
                return TryPickColor(colors, condition.color, !colorMustEqual, out figure.color) ? figure : null;
            }

            default:
                return null;
        }
    }

    private static FigureModel FindFigure(LevelModel level, LevelGenerationSettings settings, bool shouldMatch)
    {
        IReadOnlyList<Form> forms = settings.GetAllowedForms();
        IReadOnlyList<Color> colors = settings.GetAllowedColors();

        for (int i = 0; i < forms.Count; i++)
        {
            for (int j = 0; j < colors.Count; j++)
            {
                FigureModel figure = new() { form = forms[i], color = colors[j] };
                if (level.MatchesAny(figure) == shouldMatch)
                    return figure;
            }
        }

        return null;
    }

    private static FigureModel CreateRandomFigure(LevelGenerationSettings settings)
    {
        return new FigureModel
        {
            form = Pick(settings.GetAllowedForms()),
            color = Pick(settings.GetAllowedColors())
        };
    }

    private static bool TryPickForm(IReadOnlyList<Form> forms, Form target, bool equal, out Form result)
    {
        if (forms == null || forms.Count == 0)
        {
            result = default;
            return false;
        }

        if (equal)
        {
            for (int i = 0; i < forms.Count; i++)
            {
                if (forms[i] == target)
                {
                    result = target;
                    return true;
                }
            }

            result = default;
            return false;
        }

        int start = Random.Range(0, forms.Count);
        for (int offset = 0; offset < forms.Count; offset++)
        {
            Form candidate = forms[(start + offset) % forms.Count];
            if (candidate != target)
            {
                result = candidate;
                return true;
            }
        }

        result = default;
        return false;
    }

    private static bool TryPickColor(IReadOnlyList<Color> colors, Color target, bool equal, out Color result)
    {
        if (colors == null || colors.Count == 0)
        {
            result = default;
            return false;
        }

        if (equal)
        {
            for (int i = 0; i < colors.Count; i++)
            {
                if (FigureCatalog.IsSameColor(colors[i], target))
                {
                    result = target;
                    return true;
                }
            }

            result = default;
            return false;
        }

        int start = Random.Range(0, colors.Count);
        for (int offset = 0; offset < colors.Count; offset++)
        {
            Color candidate = colors[(start + offset) % colors.Count];
            if (!FigureCatalog.IsSameColor(candidate, target))
            {
                result = candidate;
                return true;
            }
        }

        result = default;
        return false;
    }

    private static T Pick<T>(IReadOnlyList<T> items)
    {
        return items[Random.Range(0, items.Count)];
    }
}
