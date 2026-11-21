using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

public class ConditionView : MonoBehaviour
{
    [SerializeField] private RoundController roundController;
    [SerializeField] private TMP_Text targetText;

    private static readonly Color[] colorPalette =
    {
        Color.red, Color.blue, Color.green, Color.magenta, Color.yellow
    };

    private static readonly string[] colorKeys =
    {
        "color.red", "color.blue", "color.green", "color.magenta", "color.yellow"
    };

    private LevelModel _levelModel;
    private LocalizationManager _localization;

    private void Awake()
    {
        if (roundController == null)
            roundController = GetComponentInParent<RoundController>();
        if (roundController == null)
            roundController = FindFirstObjectByType<RoundController>();

        if (targetText == null)
            targetText = GetComponentInChildren<TMP_Text>(true);
    }

    private void OnEnable()
    {
        if (roundController != null)
        {
            roundController.levelStarted += OnLevelStarted;
            roundController.levelChanging += OnLevelEnded;
        }

        _localization = LocalizationManager.Instance;
        if (_localization != null)
            _localization.OnLanguageChanged += Refresh;
    }

    private void Start()
    {
        if (roundController != null && roundController.currentLevel != null)
            OnLevelStarted(roundController.currentLevel);
        else
            Refresh();
    }

    private void OnDisable()
    {
        if (roundController != null)
        {
            roundController.levelStarted -= OnLevelStarted;
            roundController.levelChanging -= OnLevelEnded;
        }

        if (_localization != null)
            _localization.OnLanguageChanged -= Refresh;
    }

    private void OnLevelStarted(LevelController level)
    {
        _levelModel = level != null ? level.currentLevel : null;
        Refresh();
    }

    private void OnLevelEnded()
    {
        targetText.text = string.Empty;
    }

    private void Refresh()
    {
        if (targetText == null)
            return;

        targetText.text = _levelModel == null
            ? string.Empty
            : BuildText(_levelModel.conditionsList);
    }

    private string BuildText(List<Condition> conditions)
    {
        if (conditions == null || conditions.Count == 0)
            return string.Empty;

        List<string> parts = new();
        foreach (Condition condition in conditions)
        {
            string part = ConditionText(condition);
            if (!string.IsNullOrEmpty(part))
                parts.Add(part);
        }

        return string.Join(" " + Localize("condition.or") + " ", parts);
    }

    private string ConditionText(Condition condition)
    {
        if (condition == null)
            return string.Empty;

        switch (condition.Type)
        {
            case Condition.ConditionType.Form:
                return WithNot(FormText(condition.form), condition.countNotForm, condition.invertForm);

            case Condition.ConditionType.Color:
                return WithNot(ColorText(condition.color), condition.countNotColor, condition.invertColor);

            case Condition.ConditionType.All:
                string color = WithNot(ColorText(condition.color), condition.countNotColor, condition.invertColor);
                string form = WithNot(FormText(condition.form), condition.countNotForm, condition.invertForm);
                return color + " " + Localize("condition.and") + " " + form;

            default:
                return Localize("condition.any");
        }
    }

    private string FormText(Form form)
    {
        return Localize("form." + form.ToString().ToLowerInvariant());
    }

    private string ColorText(Color color)
    {
        for (int i = 0; i < colorPalette.Length; i++)
        {
            if (IsSameColor(color, colorPalette[i]))
                return "<color=#" + color.ToHexString() + ">" + Localize(colorKeys[i]) + "</color>";
        }

        return Localize("color.unknown");
    }

    // Выводит слово "НЕ" нужное количество раз: генератор задаёт countNot (0, 1, 2, ...),
    // а семантика определяется чётностью (invert). Для условий, созданных без генератора
    // (invert = true, но count = 0), сохраняем старое поведение с одним "НЕ".
    private string WithNot(string text, int countNot, bool invert)
    {
        int count = Mathf.Max(0, countNot);
        if (count == 0 && invert)
            count = 1;

        string not = Localize("condition.not");
        for (int i = 0; i < count; i++)
            text = not + " " + text;

        return text;
    }

    private static bool IsSameColor(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) < 0.05f
            && Mathf.Abs(a.g - b.g) < 0.05f
            && Mathf.Abs(a.b - b.b) < 0.05f;
    }

    private static string Localize(string key)
    {
        return LocalizationManager.L(key);
    }
}
