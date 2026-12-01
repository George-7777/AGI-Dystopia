using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Финальная кат-сцена: при GameOver (попытки закончились) или GameSuccess
// (все циклы пройдены) играется обычная серия монологов, но на последней
// строке печать резко замедляется и экран плавно гаснет в чёрный
// (виден только текст монолога), после паузы игра «вылетает» (Application.Quit).
public sealed class OutroCutscene : MonoBehaviour
{
    [Header("Зависимости")]
    [Tooltip("Контроллер игрового цикла: подписывается на GameOver и GameSuccess. Пусто — ищется в сцене.")]
    [SerializeField] private GameLoopController gameLoopController;
    [Tooltip("Шаг с монологом (VideoPlayer). Пусто — ищется в сцене.")]
    [SerializeField] private VideoPlayer monolog;

    [Header("Затемнение")]
    [Tooltip("Чёрный оверлей. Пусто — создаётся автоматически под текстом монолога.")]
    [SerializeField] private Image blackOverlay;
    [Tooltip("Цвет затемнения (обычно чёрный).")]
    [SerializeField] private Color fadeColor = Color.black;
    [Tooltip("Длительность затемнения экрана, сек.")]
    [SerializeField, Min(0.1f)] private float fadeDuration = 2.5f;

    [Header("Тайминги")]
    [Tooltip("Пауза перед финальным монологом, сек.")]
    [SerializeField, Min(0f)] private float preDelay = 0.5f;
    [Tooltip("Сколько секунд держать чёрный экран с текстом перед «вылетом», сек.")]
    [SerializeField, Min(0f)] private float crashDelay = 2f;

    private Image _overlay;
    private bool _overlayCreated;
    private bool _fading;

    // какой финал запущен: GameOver или GameSuccess
    private IntermissionKind _pendingKind;

    private void OnEnable()
    {
        if (gameLoopController == null)
            gameLoopController = FindFirstObjectByType<GameLoopController>();

        if (gameLoopController != null)
        {
            gameLoopController.GameOver += OnGameOver;
            gameLoopController.GameSuccess += OnGameSuccess;
        }
    }

    private void OnDisable()
    {
        if (gameLoopController != null)
        {
            gameLoopController.GameOver -= OnGameOver;
            gameLoopController.GameSuccess -= OnGameSuccess;
        }

        if (monolog != null)
            monolog.outroLastLineStarted -= OnLastLineStarted;

        // временный оверлей больше не нужен
        if (_overlayCreated && _overlay != null)
            Destroy(_overlay.gameObject);

        _overlay = null;
        _overlayCreated = false;
        _fading = false;
    }

    private void OnGameOver()
    {
        _pendingKind = IntermissionKind.Outro;
        StartCoroutine(OutroRoutine());
    }

    private void OnGameSuccess()
    {
        _pendingKind = IntermissionKind.OutroSuccess;
        StartCoroutine(OutroRoutine());
    }

    // сигнaл от монолога: началась последняя строка — гасим экран, не дожидаясь её конца
    private void OnLastLineStarted()
    {
        if (_fading)
            return;

        _fading = true;
        StartCoroutine(FadeRoutine());
    }

    private IEnumerator OutroRoutine()
    {
        _overlay = EnsureOverlay();

        if (monolog == null)
            monolog = FindFirstObjectByType<VideoPlayer>();

        if (monolog != null)
            monolog.outroLastLineStarted += OnLastLineStarted;

        if (preDelay > 0f)
            yield return new WaitForSeconds(preDelay);

        if (monolog != null && monolog.IsAvailable)
        {
            yield return monolog.Play(new IntermissionContext(_pendingKind, 0, 0));
        }
        else
        {
            Debug.LogWarning("[Outro] Финальный монолог не задан (outroDialogs/successDialogs пусты) — экран просто погаснет.", this);
        }

        // если монолога не было или сигнал не пришёл — досыпаем затемнение здесь
        if (!_fading)
        {
            _fading = true;
            yield return FadeRoutine();
        }
        else
        {
            yield return new WaitUntil(() => _overlay == null || _overlay.color.a >= 0.999f);
        }

        // чёрный экран с текстом, затем «вылет»
        if (crashDelay > 0f)
            yield return new WaitForSeconds(crashDelay);

        Debug.Log(_pendingKind == IntermissionKind.OutroSuccess
            ? "[Outro] Все циклы пройдены — вылет."
            : "[Outro] Попытки закончились — вылет.");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // Плавное затемнение: альфа оверлея 0 -> 1 за fadeDuration.
    private IEnumerator FadeRoutine()
    {
        Image overlay = _overlay != null ? _overlay : EnsureOverlay();
        if (overlay == null)
            yield break;

        float startAlpha = overlay.color.a;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            if (overlay == null)
                yield break;

            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(startAlpha, 1f, Mathf.Clamp01(elapsed / fadeDuration));
            Color color = fadeColor;
            overlay.color = new Color(color.r, color.g, color.b, alpha);
            yield return null;
        }

        if (overlay != null)
        {
            Color color = fadeColor;
            overlay.color = new Color(color.r, color.g, color.b, 1f);
        }
    }

    // Оверлей создаётся в том же канвасе, где текст монолога, и ставится
    // прямо под ним: всё остальное UI он перекрывает, текст остаётся видимым.
    private Image EnsureOverlay()
    {
        if (blackOverlay != null)
            return blackOverlay;

        if (_overlay != null)
            return _overlay;

        Canvas canvas = ResolveCanvas();
        if (canvas == null)
        {
            Debug.LogWarning("[Outro] Канвас текста монолога не найден — затемнение пропущено.", this);
            return null;
        }

        GameObject go = new("OutroFade", typeof(RectTransform), typeof(Image));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(canvas.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = go.GetComponent<Image>();
        Color color = fadeColor;
        image.color = new Color(color.r, color.g, color.b, 0f);
        image.raycastTarget = true;

        // на позицию текста: рисуется после всего прочего UI, но перед самим текстом
        TMP_Text text = monolog != null ? monolog.VideoText : null;
        int textIndex = text != null && text.transform.parent == canvas.transform
            ? text.transform.GetSiblingIndex()
            : canvas.transform.childCount;
        rect.SetSiblingIndex(textIndex);

        _overlay = image;
        _overlayCreated = true;
        return image;
    }

    private Canvas ResolveCanvas()
    {
        if (monolog == null)
            monolog = FindFirstObjectByType<VideoPlayer>();

        TMP_Text text = monolog != null ? monolog.VideoText : null;
        if (text != null && text.canvas != null)
            return text.canvas;

        return FindFirstObjectByType<Canvas>();
    }
}
