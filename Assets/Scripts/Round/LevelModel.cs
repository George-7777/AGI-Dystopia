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
}

[Serializable]
public class LevelModel
{
    public Action<List<Condition>> conditionsChange;

    public List<GameObject> figures = new(); // фигуры с компонентами FigureController и заданными уникальными моделями
    public float time = 1.0f;

    private List<Condition> _conditionsList = new(); // если хоть что-то выполняется, то все хорошо для игрока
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
