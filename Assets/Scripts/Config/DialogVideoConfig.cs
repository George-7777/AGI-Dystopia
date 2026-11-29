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

    public IReadOnlyList<VideoDialogLine> DefaultDialogs =>
        defaultDialogs ??= new List<VideoDialogLine>();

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

    public bool HasContent
    {
        get
        {
            if (DefaultDialogs.Count > 0)
                return true;

            if (loopDialogs == null)
                return false;

            foreach (LoopDialogs entry in loopDialogs)
            {
                if (entry != null && entry.Dialogs.Count > 0)
                    return true;
            }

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
