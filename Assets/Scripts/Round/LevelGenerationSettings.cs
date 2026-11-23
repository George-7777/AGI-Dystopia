using System;
using System.Collections.Generic;
using UnityEngine;

// Настройки генерации уровней внутри раунда.
[Serializable]
public sealed class LevelGenerationSettings
{
    [Header("Условия")]
    public bool withForms = true;
    public bool withColors = true;
    public bool withAnd = true;
    public bool withOr = true;
    [Min(0)] public int maxNegations = 1;
    [Min(2)] public int orConditionCount = 2;

    [Header("Время уровня")]
    [Min(0f)] public float timeMin = 10f;
    [Min(0f)] public float timeMax = 12f;

    [Header("Фигуры")]
    [Min(2)] public int figureCount = 3;

    [Header("Доступные фигуры (пусто = все)")]
    public List<Form> allowedForms = new();
    public List<Color> allowedColors = new();

    public IReadOnlyList<Form> GetAllowedForms()
    {
        return allowedForms == null || allowedForms.Count == 0 ? FigureCatalog.Forms : allowedForms;
    }

    public IReadOnlyList<Color> GetAllowedColors()
    {
        return allowedColors == null || allowedColors.Count == 0 ? FigureCatalog.Colors : allowedColors;
    }

    public int GetFigureCount()
    {
        return Mathf.Max(1, figureCount);
    }

    public float GetRandomDuration()
    {
        float min = Mathf.Max(0f, Mathf.Min(timeMin, timeMax));
        float max = Mathf.Max(min, Mathf.Max(timeMin, timeMax));
        return UnityEngine.Random.Range(min, max);
    }
}
