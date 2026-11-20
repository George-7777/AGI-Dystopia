using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class Condition
{
    public enum ConditionType
    {
        Form, Color, All, Nothing
    }

    public ConditionType Type = ConditionType.Nothing;

    public bool invertForm = false;
    public int countNotForm;
    public Form form;

    public bool invertColor = false;
    public int countNotColor;
    public Color color;

    public bool Matches(FigureModel figure)
    {
        bool formMatch = invertForm ? figure.Form != form : figure.Form == form;
        bool colorMatch = invertColor ? figure.color != color : figure.color == color;

        switch (Type)
        {
            case ConditionType.Form:
                return formMatch;
            case ConditionType.Color:
                return colorMatch;
            case ConditionType.All:
                return formMatch && colorMatch;
            case ConditionType.Nothing:
                return true;
            default:
                return false;
        }
    }
}

[Serializable]
public class LevelModel
{
    public Action<List<Condition>> conditionsChange;
    public Action<FigureModel> figureMatched;
    public Action<FigureModel> fail;
    public Action timeout; // истёк таймер уровня

    public List<GameObject> figures = new();
    public float time = 1.0f;

    public bool isCompleted { get; private set; } // защита от повторных наводок после успешной

    // --- Таймер уровня ---
    public bool isTimerRunning { get; private set; }
    public float timeLeft { get; private set; } // сколько секунд осталось до истечения

    // Таймер запускается от начала уровня.
    public void StartTimer()
    {
        timeLeft = Mathf.Max(0f, time);
        isTimerRunning = timeLeft > 0f;
        Debug.Log("[Level]: Таймер запущен, осталось секунд: " + timeLeft.ToString("0.##"));
    }

    // Таймер останавливается при figureMatched и fail.
    public void StopTimer()
    {
        if (!isTimerRunning)
            return;

        isTimerRunning = false;
        Debug.Log("[Level]: Таймер остановлен, осталось секунд: " + timeLeft.ToString("0.##"));
    }

    // Тик таймера, вызывается из LevelController.Update.
    public void Tick(float deltaTime)
    {
        if (!isTimerRunning)
            return;

        timeLeft -= deltaTime;
        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            isTimerRunning = false;
            Debug.Log("[Level]: Время уровня истекло");
            timeout?.Invoke();
        }
    }

    // Подходит ли фигура хотя бы под одно из условий уровня.
    public bool MatchesAnyCondition(FigureModel figureModel)
    {
        if (figureModel == null || _conditionsList == null)
            return false;

        foreach (Condition condition in _conditionsList)
            if (condition != null && condition.Matches(figureModel))
                return true;

        return false;
    }

    // Наведение курсора на фигуру: проверяем условия и уведомляем о результате.
    public void OnFigureHovered(FigureModel figureModel)
    {
        if (isCompleted || figureModel == null)
            return;

        if (MatchesAnyCondition(figureModel))
        {
            isCompleted = true;
            StopTimer(); // figureMatched — останавливаем таймер
            figureMatched?.Invoke(figureModel);
        }
        else
        {
            // TODO: временный вывод для теста события fail — потом убрать
            Debug.Log("[Level]: Игрок допустил ошибку");
            StopTimer(); // fail — останавливаем таймер
            fail?.Invoke(figureModel);
        }
    }

    [SerializeField] private List<Condition> _conditionsList = new(); // если хоть что-то выполняется, то все хорошо для игрока
    public List<Condition> conditionsList
    {
        get
        {
            return _conditionsList;
        }
        set
        {
            _conditionsList = value;
            conditionsChange?.Invoke(_conditionsList);
        }
    }
}
