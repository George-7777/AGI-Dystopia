using System;
using System.Collections.Generic;
using UnityEngine;

// конфиг шагов видео: последовательности изречений в монологе между раундами
[CreateAssetMenu(fileName = "DialogVideoConfig", menuName = "Config/Dialog Video")]
public sealed class DialogVideoConfig : ScriptableObject
{
    [Tooltip("Монолог по умолчанию")]
    [SerializeField] private List<VideoDialogLine> defaultDialogs = new();

    [Tooltip("Монолог конкретного цикла: loopIndex 0 - первый цикл и т.д.")]
    [SerializeField] private List<LoopDialogs> loopDialogs = new();

    [Tooltip("Монологи при поражении: lossNumber - номер проигрыша (1-based).")]
    [SerializeField] private List<LossDialogs> lossDialogs = new();

    [Tooltip("Стартовый монолог начальной кат-сцены (проигрывается один раз при запуске).")]
    [SerializeField] private List<VideoDialogLine> introDialogs = new();

    [Tooltip("Финальный монолог кат-сцены, когда попытки закончились.")]
    [SerializeField] private List<VideoDialogLine> outroDialogs = new();

    [Tooltip("Финальный монолог кат-сцены победы (все циклы пройдены).")]
    [SerializeField] private List<VideoDialogLine> successDialogs = new();

    public IReadOnlyList<VideoDialogLine> DefaultDialogs =>
        defaultDialogs ??= new List<VideoDialogLine>();

    // стартовый монолог кат-сцены; пустой список, если не заполнен
    public IReadOnlyList<VideoDialogLine> IntroDialogs =>
        introDialogs ??= new List<VideoDialogLine>();

    // финальный монолог кат-сцены; пустой список, если не заполнен
    public IReadOnlyList<VideoDialogLine> OutroDialogs =>
        outroDialogs ??= new List<VideoDialogLine>();

    // финальный монолог кат-сцены победы; пустой список, если не заполнен
    public IReadOnlyList<VideoDialogLine> SuccessDialogs =>
        successDialogs ??= new List<VideoDialogLine>();

    // последовательность диалогов для цикла; пустой список, если конфиг не заполнен
    public IReadOnlyList<VideoDialogLine> ResolveSequence(int loopIndex)
    {
        if (loopDialogs != null)
        {
            foreach (LoopDialogs entry in loopDialogs)
            {
                if (entry != null && entry.LoopIndex == loopIndex && entry.Dialogs.Count > 0)
                    return entry.Dialogs;
            }
        }

        return DefaultDialogs;
    }

    // монолог при N-м поражении: точное совпадение, иначе ближайший меньший номер,
    // иначе монолог по умолчанию
    public IReadOnlyList<VideoDialogLine> ResolveLossSequence(int lossNumber)
    {
        LossDialogs best = null;

        if (lossDialogs != null)
        {
            foreach (LossDialogs entry in lossDialogs)
            {
                if (entry == null || entry.Dialogs.Count == 0)
                    continue;

                if (entry.LossNumber == lossNumber)
                    return entry.Dialogs;

                if (entry.LossNumber < lossNumber && (best == null || entry.LossNumber > best.LossNumber))
                    best = entry;
            }
        }

        if (best != null)
            return best.Dialogs;

        return DefaultDialogs;
    }

    public bool HasContent
    {
        get
        {
            if (DefaultDialogs.Count > 0)
                return true;

            if (loopDialogs != null)
            {
                foreach (LoopDialogs entry in loopDialogs)
                {
                    if (entry != null && entry.Dialogs.Count > 0)
                        return true;
                }
            }

            if (lossDialogs != null)
            {
                foreach (LossDialogs entry in lossDialogs)
                {
                    if (entry != null && entry.Dialogs.Count > 0)
                        return true;
                }
            }

            if (introDialogs != null && introDialogs.Count > 0)
                return true;

            if (outroDialogs != null && outroDialogs.Count > 0)
                return true;

            if (successDialogs != null && successDialogs.Count > 0)
                return true;

            return false;
        }
    }
}

[Serializable]
public sealed class LoopDialogs
{
    [Tooltip("Индекс цикла (0 - первый цикл)")]
    [SerializeField] private int loopIndex;

    [SerializeField] private List<VideoDialogLine> dialogs = new();

    public int LoopIndex => loopIndex;

    public IReadOnlyList<VideoDialogLine> Dialogs =>
        dialogs ??= new List<VideoDialogLine>();
}

[Serializable]
public sealed class LossDialogs
{
    [Tooltip("Номер поражения (1-based): 1 - первое поражение, 2 - второе и т.д.")]
    [SerializeField, Min(1)] private int lossNumber = 1;

    [SerializeField] private List<VideoDialogLine> dialogs = new();

    public int LossNumber => lossNumber;

    public IReadOnlyList<VideoDialogLine> Dialogs =>
        dialogs ??= new List<VideoDialogLine>();
}

[Serializable]
public sealed class VideoDialogLine
{
    [Tooltip("Ключ строки в таблице локализации (Resources/Localization/Localization).")]
    [SerializeField] private string localizationKey;

    [Tooltip("Текст, если ключ локализации не задан или не найден.")]
    [SerializeField, TextArea(2, 6)] private string fallbackText;

    [Tooltip("Сколько секунд держать строку после печати. 0 — задержка из VideoPlayer.")]
    [SerializeField, Min(0f)] private float holdDuration;

    [Tooltip("Интонация строки: тон голоса диктора (писк на букву).")]
    [SerializeField] private LetterVoice voice = LetterVoice.Neutral;

    public string ResolveText()
    {
        if (!string.IsNullOrWhiteSpace(localizationKey) && LocalizationManager.HasKey(localizationKey))
            return LocalizationManager.L(localizationKey);

        return fallbackText;
    }

    public float HoldDuration => holdDuration;

    public LetterVoice Voice => voice;
}
