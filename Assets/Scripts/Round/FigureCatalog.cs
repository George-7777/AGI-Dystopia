using System.Collections.Generic;
using UnityEngine;

// Единый источник доступных форм, цветов и ключей локализации для них.
public static class FigureCatalog
{
    private const float maxDistanceColor = 0.05f;
    public static readonly IReadOnlyList<Form> Forms = new List<Form>
    {
        Form.Circle,
        Form.Square,
        Form.Pentagon,
        Form.Triangle,
        Form.Rhombus
    };

    public static readonly IReadOnlyList<Color> Colors = new List<Color>
    {
        Color.red,
        Color.blue,
        Color.green,
        Color.magenta,
        Color.yellow
    };

    private static readonly string[] ColorKeys =
    {
        "color.red",
        "color.blue",
        "color.green",
        "color.magenta",
        "color.yellow"
    };

    public static bool TryGetColorKey(Color color, out string key)
    {
        for (int i = 0; i < Colors.Count; i++)
        {
            if (IsSameColor(color, Colors[i]))
            {
                key = ColorKeys[i];
                return true;
            }
        }

        key = "color.unknown";
        return false;
    }

    public static bool IsSameColor(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) < maxDistanceColor
            && Mathf.Abs(a.g - b.g) < maxDistanceColor
            && Mathf.Abs(a.b - b.b) < maxDistanceColor;
    }
}
