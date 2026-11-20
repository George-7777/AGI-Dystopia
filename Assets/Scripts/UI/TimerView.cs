using UnityEngine;
using UnityEngine.UI;

// UI-представление таймера уровня: полоска снизу, во всю ширину.
// Если в инспекторе не назначен slider — компонент сам создаёт World Space Canvas,
// жёстко привязанный к камере, и полоску на нём. Канвас висит перед камерой и
// попадает в её кадр, поэтому потом камеру можно вывести через RenderTexture
// куда угодно — полоска поедет вместе с изображением.
public class TimerView : MonoBehaviour
{
    [SerializeField] private RoundController roundController;
    [SerializeField] private Slider slider; // если не назначен — создаётся автоматически

    [Header("Автосоздаваемый канвас (если slider не назначен)")]
    [SerializeField] private Camera targetCamera; // пусто — берётся Camera.main
    [SerializeField, Min(0.05f)] private float canvasDistance = 1f; // дистанция канваса перед камерой
    [SerializeField] private Vector2 referenceResolution = new(1920f, 1080f); // «пиксели» UI на канвасе

    [Header("Автосоздаваемая полоска")]
    [SerializeField] private float barHeight = 12f;
    [SerializeField] private float barSideMargin = 40f;
    [SerializeField] private float barBottomMargin = 24f;
    [SerializeField] private Color barFillColor = new Color(0.2f, 0.85f, 0.3f);
    [SerializeField] private Color barLowTimeColor = Color.red;

    [Header("Подсветка нехватки времени")]
    [SerializeField, Range(0f, 1f)] private float lowTimeThreshold = 0.25f; // ниже этой доли времени полоска краснеет

    private LevelModel _levelModel;
    private Image _fillImage;
    private bool _autoCreated; // цветом управляем только у полоски, созданной самими

    private Canvas _canvas; // канвас, созданный самими (есть только в авторежиме)
    private RectTransform _canvasRect;

    private void Awake()
    {
        if (roundController == null)
            roundController = GetComponentInParent<RoundController>();
        if (roundController == null)
            roundController = FindFirstObjectByType<RoundController>();
        if (roundController == null)
            Debug.LogWarning("[TimerView]: Не найден RoundController на сцене");

        if (slider == null)
            CreateDefaultBar();

        if (slider != null && slider.fillRect != null)
            _fillImage = slider.fillRect.GetComponent<Image>();
    }

    private void OnEnable()
    {
        if (roundController != null)
        {
            roundController.levelStarted += OnLevelStarted;

            if (roundController.Model != null)
                roundController.Model.roundCompleted += OnRoundCompleted;
        }

        Hide();
    }

    private void OnDisable()
    {
        if (roundController != null)
        {
            roundController.levelStarted -= OnLevelStarted;

            if (roundController.Model != null)
                roundController.Model.roundCompleted -= OnRoundCompleted;
        }
    }

    private void Start()
    {
        if (roundController != null && roundController.currentLevel != null)
            OnLevelStarted(roundController.currentLevel);
    }

    private void OnLevelStarted(LevelController level)
    {
        _levelModel = level != null ? level.currentLevel : null;

        if (_levelModel == null)
        {
            Hide();
            return;
        }

        Show();
        Refresh();
    }

    // Раунд завершён (успех, fail или timeout) — прячем полоску.
    private void OnRoundCompleted()
    {
        _levelModel = null;
        Hide();
    }

    private void Update()
    {
        Refresh();
    }

    private void LateUpdate()
    {
        // Канвас должен всегда совпадать с вьюпортом камеры: FOV и aspect могут меняться.
        if (_autoCreated && _canvas != null && _canvas.renderMode == RenderMode.WorldSpace)
            ApplyWorldCanvasLayout();
    }

    private void Refresh()
    {
        if (slider == null || _levelModel == null)
            return;

        float total = Mathf.Max(0.0001f, _levelModel.time);
        float fraction = Mathf.Clamp01(_levelModel.timeLeft / total);

        // normalizedValue не зависит от настроек minValue/maxValue слайдера.
        slider.normalizedValue = fraction;

        // Подкрашиваем полоску, когда времени почти не осталось.
        if (_autoCreated && _fillImage != null)
            _fillImage.color = fraction <= lowTimeThreshold ? barLowTimeColor : barFillColor;
    }

    private void Show()
    {
        if (slider != null)
            slider.gameObject.SetActive(true);
    }

    private void Hide()
    {
        if (slider != null)
            slider.gameObject.SetActive(false);
    }

    // Создаёт World Space Canvas перед камерой и полоску снизу автоматически,
    // чтобы компонент работал "из коробки".
    private void CreateDefaultBar()
    {
        _autoCreated = true;

        GameObject canvasGo = new GameObject("TimerWorldCanvas");
        // ВАЖНО: канвас нельзя делать ребёнком текущего объекта, если тот лежит
        // внутри другого Canvas (как Timer в сцене): вложенный Canvas теряет свой
        // renderMode и масштаб, и полоска сжимается в центр экрана.
        _canvas = canvasGo.AddComponent<Canvas>();
        _canvasRect = canvasGo.GetComponent<RectTransform>();

        Camera camera = ResolveCamera();
        if (camera != null)
        {
            // World Canvas, привязанный к камере: движется и вращается вместе с ней.
            _canvas.renderMode = RenderMode.WorldSpace;
            canvasGo.transform.SetParent(camera.transform, false);
            _canvas.worldCamera = camera;
            ApplyWorldCanvasLayout();
        }
        else
        {
            // Камеры нет — запасной вариант: корневой Screen Space Overlay канвас.
            // Он тоже корневой, поэтому масштаб и режим не «съедутся».
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = referenceResolution;
            scaler.matchWidthOrHeight = 1f;
        }

        CreateSlider(canvasGo);
    }

    // Подгоняет World Canvas точно под вьюпорт камеры: канвас висит перед камерой
    // на canvasDistance и занимает весь кадр. Масштаб считается от высоты кадра,
    // поэтому barHeight и отступы ведут себя как обычные пиксели экрана.
    private void ApplyWorldCanvasLayout()
    {
        Camera camera = _canvas.worldCamera;
        if (camera == null)
            return;

        float distance = Mathf.Max(canvasDistance, camera.nearClipPlane + 0.01f);
        float frustumHeight = 2f * distance * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float scale = frustumHeight / Mathf.Max(1f, referenceResolution.y);

        _canvasRect.sizeDelta = referenceResolution;
        _canvasRect.localScale = Vector3.one * scale;
        _canvasRect.localPosition = new Vector3(0f, 0f, distance);
        _canvasRect.localRotation = Quaternion.identity;
    }

    private void CreateSlider(GameObject canvasGo)
    {
        // Корневой RectTransform полоски: растянут по ширине, прижат к низу канваса.
        GameObject sliderGo = new GameObject("TimerSlider");
        sliderGo.transform.SetParent(canvasGo.transform, false);

        RectTransform sliderRect = sliderGo.AddComponent<RectTransform>();
        sliderRect.anchorMin = new Vector2(0f, 0f);
        sliderRect.anchorMax = new Vector2(1f, 0f);
        sliderRect.pivot = new Vector2(0.5f, 0f);
        sliderRect.anchoredPosition = new Vector2(0f, barBottomMargin);
        sliderRect.sizeDelta = new Vector2(-2f * barSideMargin, barHeight);

        slider = sliderGo.AddComponent<Slider>();

        // Фон полоски.
        GameObject backgroundGo = new GameObject("Background");
        backgroundGo.transform.SetParent(sliderGo.transform, false);
        Image background = backgroundGo.AddComponent<Image>();
        background.color = new Color(0f, 0f, 0f, 0.4f);
        background.raycastTarget = false;
        StretchFull(backgroundGo.GetComponent<RectTransform>());

        // Область заливки с небольшими отступами от фона.
        GameObject fillAreaGo = new GameObject("Fill Area");
        fillAreaGo.transform.SetParent(sliderGo.transform, false);
        RectTransform fillAreaRect = fillAreaGo.AddComponent<RectTransform>();
        StretchFull(fillAreaRect);
        fillAreaRect.offsetMin = new Vector2(2f, 2f);
        fillAreaRect.offsetMax = new Vector2(-2f, -2f);

        // Заливка: Slider сам управляет её анкорами (Slider.UpdateVisuals),
        // поэтому достаточно sizeDelta = 0.
        GameObject fillGo = new GameObject("Fill");
        fillGo.transform.SetParent(fillAreaGo.transform, false);
        _fillImage = fillGo.AddComponent<Image>();
        _fillImage.color = barFillColor;
        _fillImage.raycastTarget = false;

        RectTransform fillRect = _fillImage.rectTransform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.sizeDelta = Vector2.zero;

        slider.fillRect = fillRect;
        slider.targetGraphic = background;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;
        slider.value = 1f;
    }

    private Camera ResolveCamera()
    {
        if (targetCamera != null)
            return targetCamera;

        if (Camera.main != null)
            return Camera.main;

        return FindFirstObjectByType<Camera>();
    }

    private static void StretchFull(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
