using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Показывает текстовое условие текущего уровня.
public sealed class ConditionView : MonoBehaviour
{
    [SerializeField] private RoundController roundController;
    [SerializeField] private TMP_Text targetText;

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
            roundController.LevelStarted += OnLevelStarted;
            roundController.LevelEnded += OnLevelEnded;
        }

        _localization = LocalizationManager.Instance;
        if (_localization != null)
            _localization.OnLanguageChanged += Refresh;
    }

    private void Start()
    {
        if (roundController != null && roundController.CurrentLevel != null)
            OnLevelStarted(roundController.CurrentLevel);
        else
            OnLevelEnded();
    }

    private void OnDisable()
    {
        if (roundController != null)
        {
            roundController.LevelStarted -= OnLevelStarted;
            roundController.LevelEnded -= OnLevelEnded;
        }

        if (_localization != null)
            _localization.OnLanguageChanged -= Refresh;
    }

    private void OnLevelStarted(LevelController level)
    {
        _levelModel = level != null ? level.Model : null;
        Refresh();
    }

    private void OnLevelEnded()
    {
        _levelModel = null;
        Clear();
    }

    private void Refresh()
    {
        if (targetText == null)
            return;

        if (_levelModel == null)
        {
            Clear();
            return;
        }
        if (_levelModel.CustomConditionText != string.Empty)
        {
            targetText.text = LocalizeCustom(_levelModel.CustomConditionText);
            return;
        }

        targetText.text = BuildText(_levelModel.Conditions);
    }

    private void Clear()
    {
        if (targetText != null)
            targetText.text = string.Empty;
    }

    private string BuildText(IReadOnlyList<Condition> conditions)
    {
        if (conditions == null || conditions.Count == 0)
            return string.Empty;

        List<string> parts = new(conditions.Count);
        for (int i = 0; i < conditions.Count; i++)
        {
            string part = ConditionText(conditions[i]);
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
                return WithNot(FormText(condition.form), condition.formNegations);

            case Condition.ConditionType.Color:
                return WithNot(ColorText(condition.color), condition.colorNegations);

            case Condition.ConditionType.All:
                string color = WithNot(ColorText(condition.color), condition.colorNegations);
                string form = WithNot(FormText(condition.form), condition.formNegations);
                return color + " " + Localize("condition.and") + " " + form;

            default:
                return Localize("condition.any");
        }
    }

    private static string FormText(Form form)
    {
        return Localize("form." + form.ToString().ToLowerInvariant());
    }

    private static string ColorText(Color color)
    {
        FigureCatalog.TryGetColorKey(color, out string key);
        return "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + Localize(key) + "</color>";
    }

    private static string WithNot(string text, int negationsCount)
    {
        string not = Localize("condition.not");
        for (int i = 0; i < negationsCount; i++)
            text = not + " " + text;

        return text;
    }

    private static string Localize(string key)
    {
        return LocalizationManager.L(key);
    }

    // Текст из префаба уровня может быть как готовой строкой, так и ключом таблицы.
    private static string LocalizeCustom(string text)
    {
        return LocalizationManager.HasKey(text) ? LocalizationManager.L(text) : text;
    }
}
