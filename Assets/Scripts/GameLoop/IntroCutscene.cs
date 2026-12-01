using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Начальная кат-сцена: игрок «открывает глаза» — виньетка Global Volume
// пульсирует как веки (сильное виньетирование = эффект зрачка),
// затем проигрывается стартовый монолог, и только после этого запускается игра.
public sealed class IntroCutscene : MonoBehaviour
{
    [Header("Зависимости")]
    [Tooltip("Global Volume с виньеткой. Пусто — ищется в сцене.")]
    [SerializeField] private Volume globalVolume;
    [Tooltip("Шаг с монологом (VideoPlayer). Пусто или недоступен — монолог пропускается.")]
    [SerializeField] private IntermissionStep videoStep;

    [Header("Открытие глаз")]
    [Tooltip("Пауза с «закрытыми глазами» перед открытием, сек.")]
    [SerializeField, Min(0f)] private float closedHold = 0.6f;
    [Tooltip("Длительность постепенного открытия, сек.")]
    [SerializeField, Min(0.1f)] private float openDuration = 1.5f;
    [Tooltip("Сколько раз моргнуть после открытия.")]
    [SerializeField, Min(0)] private int blinkCount = 3;
    [Tooltip("Длительность одного моргания (закрыть-открыть), сек.")]
    [SerializeField, Min(0.1f)] private float blinkDuration = 0.45f;
    [Tooltip("Интенсивность виньетки «закрытых глаз» (1 — почти полностью темно).")]
    [SerializeField, Range(0f, 1f)] private float closedIntensity = 1f;
    [Tooltip("Smoothness виньетки во время кат-сцены: чем больше, тем уже «зрачок».")]
    [SerializeField, Range(0f, 1f)] private float closedSmoothness = 0.35f;

    // Запускает кат-сцену; по завершении вызывает onDone (обычно StartLoop игрового цикла).
    public void PlayIntro(Action onDone)
    {
        StartCoroutine(IntroRoutine(onDone));
    }

    private IEnumerator IntroRoutine(Action onDone)
    {
        yield return BlinkRoutine();

        if (videoStep != null && videoStep.IsAvailable)
            yield return videoStep.Play(new IntermissionContext(IntermissionKind.Intro, 0, 0));

        onDone?.Invoke();
    }

    // Анимация виньетки: закрытые глаза -> постепенное открытие -> несколько морганий.
    private IEnumerator BlinkRoutine()
    {
        Vignette vignette = ResolveVignette();
        if (vignette == null)
        {
            Debug.LogWarning("[Intro] Vignette не найдена в Global Volume — открытие глаз пропущено.", this);
            yield break;
        }

        // запоминаем базовые значения, чтобы вернуть профиль после кат-сцены
        float baseIntensity = vignette.intensity.value;
        float baseSmoothness = vignette.smoothness.value;

        vignette.intensity.Override(closedIntensity);
        vignette.smoothness.Override(closedSmoothness);

        try
        {
            // пауза с закрытыми глазами
            if (closedHold > 0f)
                yield return new WaitForSeconds(closedHold);

            // постепенное открытие
            float elapsed = 0f;
            while (elapsed < openDuration)
            {
                elapsed += Time.deltaTime;
                vignette.intensity.Override(Mathf.Lerp(closedIntensity, baseIntensity, Mathf.Clamp01(elapsed / openDuration)));
                yield return null;
            }

            // несколько морганий: быстрый пульс до «закрытых» и обратно
            float half = blinkDuration * 0.5f;
            for (int i = 0; i < blinkCount; i++)
            {
                elapsed = 0f;
                while (elapsed < half)
                {
                    elapsed += Time.deltaTime;
                    vignette.intensity.Override(Mathf.Lerp(baseIntensity, closedIntensity, Mathf.Clamp01(elapsed / half)));
                    yield return null;
                }

                elapsed = 0f;
                while (elapsed < half)
                {
                    elapsed += Time.deltaTime;
                    vignette.intensity.Override(Mathf.Lerp(closedIntensity, baseIntensity, Mathf.Clamp01(elapsed / half)));
                    yield return null;
                }
            }
        }
        finally
        {
            // возвращаем виньетку профиля, что бы ни произошло (прерывание и т.п.)
            vignette.intensity.Override(baseIntensity);
            vignette.smoothness.Override(baseSmoothness);
        }
    }

    // Ищет виньетку в профиле Global Volume.
    private Vignette ResolveVignette()
    {
        Volume volume = globalVolume != null ? globalVolume : FindFirstObjectByType<Volume>();
        if (volume == null || volume.profile == null)
            return null;

        volume.profile.TryGet(out Vignette vignette);
        return vignette;
    }
}
