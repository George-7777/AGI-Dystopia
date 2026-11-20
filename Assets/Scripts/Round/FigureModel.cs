using System;
using System.Collections.Generic;
using UnityEngine;

public enum Form
{
    Circle, Square, Pentagon, Triangle, Rhombus
}

[Serializable]
public class FigureModel
{
    public static List<Color> colors = new() { Color.red, Color.blue, Color.green, Color.magenta, Color.yellow };
    public static List<Form> forms = new() { Form.Circle, Form.Square, Form.Pentagon, Form.Triangle, Form.Rhombus };

    public Form Form;
    public Vector2 position;
    public Color color;

    public void SetRandomColor(List<Color> allowColors)
    {
        color = allowColors[UnityEngine.Random.Range(0, allowColors.Count)];
    }
    public void SetRandomForm(List<Form> allowForms)
    {
        Debug.Log("[FigureModel]: длина списка форм " + allowForms.Count);
        Form = allowForms[UnityEngine.Random.Range(0, allowForms.Count)];
    }

    public void SetFromCondition(Condition condition, bool reverse, List<Form> allowFormess, List<Color> allowColorss)
    {
        List<Color> allowColors = new(allowColorss);
        List<Form> allowFormes = new(allowFormess);

        if (condition.Type == Condition.ConditionType.Form)
        {
            bool inverse = condition.invertForm != reverse;
            if (inverse)
            {
                allowFormes.Remove(condition.form);
                SetRandomForm(allowFormes);
            }
            else
            {
                Form = condition.form;
            }
            SetRandomColor(allowColors);

            return;
        }
        
        if (condition.Type == Condition.ConditionType.Color)
        {
            bool inverse = condition.invertColor != reverse;
            if (inverse)
            {
                allowColors.Remove(condition.color);
                SetRandomColor(allowColors);
            }
            else
            {
                color = condition.color;
            }

            SetRandomForm(allowFormes);

            return;
        }

        if (condition.Type == Condition.ConditionType.All)
        {
            // TODO: НЕ (А и Б) не тождественно НЕ А, но тождественно НЕ А ИЛИ НЕ Б. Может быть, стоит исправить это к сдаче блока "Программирование"

            if (reverse)
            {
                Condition newCondition = condition;
                newCondition.Type = Condition.ConditionType.Form;
                SetFromCondition(condition, true);

                return;
            }

            if (condition.invertForm)
            {
                allowFormes.Remove(condition.form);
                SetRandomForm(allowFormes);
            }
            else
            {
                Form = condition.form;
            }

            if (condition.invertColor)
            {
                allowColors.Remove(condition.color);
                SetRandomColor(allowColors);
            }
            else
            {
                color = condition.color;
            }
        }
    }

    public void SetFromCondition(Condition condition, bool reverse)
    {
        SetFromCondition(condition, reverse, forms, colors);
    }
}
