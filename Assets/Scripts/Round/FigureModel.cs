using System;
using UnityEngine;

public enum Form
{
    Circle,
    Square,
    Pentagon,
    Triangle,
    Rhombus
}

// модель фигуры
[Serializable]
public sealed class FigureModel
{
    public Form form;
    public Vector2 position;
    public Color color;
}
