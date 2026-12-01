using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

// интонация голоса диктора: определяет тон писка на букве (см. SFXManager)
public enum LetterVoice
{
    Neutral,     // обычный тон
    Question,    // вопросительная интонация
    Exclamation  // восклицание
}

// шаг антракта видео: проигрывает монологи из DialogVideoConfig
public sealed class VideoPlayer : IntermissionStep
{
    [Header("Конфигурация")]
    [SerializeField] private DialogVideoConfig config;

    [Header("Текст")]
    [Tooltip("Текст внизу экрана. Если не назначен - создаётся на Game Canvas автоматически.")]
    [SerializeField] private TMP_Text videoText;

    [Header("Тайминги")]
    [Tooltip("Задержка перед монологом")]
    [SerializeField, Min(0f)] private float startDelay = 3f;

    [Tooltip("Задержка между буквами, сек.")]
    [SerializeField, Min(0f)] private float charDelay = 0.04f;

    [Tooltip("Пауза после полной строки, если у строки holdDuration = 0, сек.")]
    [SerializeField, Min(0f)] private float defaultLineHold = 1.2f;

    [Header("Маска-собеседник")]
    [Tooltip("Говорящая маска с Animator (состояния Hidden/Appear/Talk). Пусто — ищется объект mask_new в сцене.")]
    [SerializeField] private Animator mask;

    // срабатывает на каждой букве строки: передаёт интонацию для тона писка
    public Action<LetterVoice> letterSpeak;

    private readonly StringBuilder _builder = new();
    private TMP_Text _createdText;

    public override bool IsAvailable => config != null && config.HasContent;

    public override IEnumerator Play(IntermissionContext context)
    {
        if (config == null)
        {
            Debug.LogWarning("[Video] Не назначен DialogVideoConfig.", this);
            yield break;
        }

        // При поражении играем монолог по номеру поражения, при старте - стартовый
        // монолог кат-сцены, иначе - монолог цикла.
        IReadOnlyList<VideoDialogLine> dialogs = context.Kind == IntermissionKind.Loss
            ? config.ResolveLossSequence(context.LossNumber)
            : context.Kind == IntermissionKind.Intro
                ? config.IntroDialogs
                : config.ResolveSequence(context.LoopIndex);

        if (dialogs.Count == 0)
            yield break;

        TMP_Text text = EnsureText();
        if (text == null)
            yield break;

        // маска выезжает во время стартовой задержки, до первой строки
        ShowMask();

        text.gameObject.SetActive(true);
        text.text = string.Empty;

        // Задержка перед монологом: аналогично отсчёту перед раундом.
        // Прерывание шага (StopIntermission) останавливает корутину, поэтому
        // задержка не «протекает» в уже остановленный антракт.
        if (startDelay > 0f)
            yield return new WaitForSeconds(startDelay);

        for (int i = 0; i < dialogs.Count; i++)
        {
            if (dialogs[i] == null)
                continue;

            string line = dialogs[i].ResolveText();
            if (string.IsNullOrEmpty(line))
                continue;

            yield return TypeLine(text, line, dialogs[i].Voice);

            float hold = dialogs[i].HoldDuration > 0f ? dialogs[i].HoldDuration : defaultLineHold;
            if (hold > 0f)
                yield return new WaitForSeconds(hold);
        }

        HideText(text);
        HideMask();
    }

    private void OnDisable()
    {
        TMP_Text text = videoText != null ? videoText : _createdText;
        HideText(text);
        HideMask();
    }

    // Показывает маску: активирует объект, сбрасывает в Hidden и запускает выезд.
    // «Скрытое» состояние маски — за панелью экрана по Z, поэтому деактивировать объект
    // после выезда не нужно: прерванный антракт не оставит маску висеть видимой.
    private void ShowMask()
    {
        Animator animator = ResolveMask();
        if (animator == null)
            return;

        animator.gameObject.SetActive(true);
        animator.Play("Hidden", 0, 0f);
        animator.SetTrigger("Show");
    }

    // Прячет маску: симметричный обратный выезд за панель.
    private void HideMask()
    {
        Animator animator = mask;
        if (animator == null)
            return;

        animator.ResetTrigger("Show");
        animator.SetTrigger("Hide");
    }

    // Ищет маску один раз: среди неактивных Animator'ов сцены по имени mask_new.
    private Animator ResolveMask()
    {
        if (mask == null)
        {
            foreach (Animator animator in FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (animator != null && animator.gameObject.name == "mask_new")
                {
                    mask = animator;
                    break;
                }
            }

            if (mask == null)
                Debug.LogWarning("[Video] Маска mask_new с Animator не найдена — монолог без собеседника.", this);
        }

        return mask;
    }

    private IEnumerator TypeLine(TMP_Text text, string line, LetterVoice voice)
    {
        _builder.Clear();
        text.text = string.Empty;

        for (int i = 0; i < line.Length; i++)
        {
            _builder.Append(line[i]);
            text.text = _builder.ToString();

            if (line[i] != ' ')
                letterSpeak?.Invoke(voice);

            if (charDelay > 0f)
                yield return new WaitForSeconds(charDelay);
        }
    }

    private TMP_Text EnsureText()
    {
        if (videoText != null)
            return videoText;

        Debug.LogError("[Video] Текст диалога не найден.", this);
        return null;
    }

    private void HideText(TMP_Text text)
    {
        if (text == null)
            return;

        text.text = string.Empty;
        text.gameObject.SetActive(false);
    }
}
