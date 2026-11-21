using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class GarantedLevel
{
    public int index; // отсчет от 1
    public GameObject level;
}

[Serializable]
public class RoundModel
{
    public Action<int> nextLevel;
    public Action roundCompleted;

    public int countLevel = 10; // всего уровней в раунде, 0 = бесконечно
    public int currentLevel { get; private set; } = 1;
    public List<GarantedLevel> garantedLevels = new();

    [Header("Параметры генерации случайных уровней")]
    public bool withColors = true;
    public bool withForms = true;
    public bool withAnd = true;
    public bool withOr = true;
    public int countNotMax = 1;
    public float timeMin = 10f;
    public float timeMax = 12f;
    public float interval = 0.5f;

    [Header("Тряска (прибавка за новый раунд)")]
    public float shakeAmplitudeStep = 0.3f; // насколько растёт амплитуда тряски при старте раунда
    public float shakeSpeedStep = 0.5f; // насколько растёт скорость тряски (Гц) при старте раунда

    [Header("Доступные фигуры (пусто = все)")]
    public List<Form> allowedForms = new();
    public List<Color> allowedColors = new();

    public bool CanGoNext => countLevel <= 0 || currentLevel < countLevel;

    public int currentRound { get; private set; } = 0; // номер раунда, растёт при каждом старте

    public bool isRoundOver { get; private set; } // раунд завершён (уровни кончились либо timeout/fail)

    public void Reset()
    {
        currentRound++;
        currentLevel = 1;
        isRoundOver = false;
    }

    // Переход к следующему уровню. Возвращает false и вызывает roundCompleted, когда раунд окончен.
    public bool NextLevel()
    {
        if (isRoundOver)
            return false;

        if (!CanGoNext)
        {
            isRoundOver = true;
            roundCompleted?.Invoke();
            return false;
        }

        currentLevel++;
        nextLevel?.Invoke(currentLevel);
        return true;
    }

    // Прерывание раунда целиком (timeout/fail): раунд сразу считается завершённым.
    // Повторные вызовы игнорируются; возвращает true, если завершение произошло этим вызовом.
    public bool EndRound()
    {
        if (isRoundOver)
            return false;

        isRoundOver = true;
        roundCompleted?.Invoke();
        return true;
    }

    public GarantedLevel GetGarantedLevel(int index)
    {
        if (garantedLevels == null)
            return null;

        foreach (GarantedLevel garantedLevel in garantedLevels)
        {
            if (garantedLevel != null && garantedLevel.index == index)
                return garantedLevel;
        }

        return null;
    }

    // Возвращаются копии, так как генератор изменяет переданные списки.
    public List<Form> GetAllowedForms()
    {
        return allowedForms == null || allowedForms.Count == 0
            ? new List<Form>(FigureModel.forms)
            : new List<Form>(allowedForms);
    }

    public List<Color> GetAllowedColors()
    {
        return allowedColors == null || allowedColors.Count == 0
            ? new List<Color>(FigureModel.colors)
            : new List<Color>(allowedColors);
    }
}
