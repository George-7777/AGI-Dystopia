using TMPro;
using UnityEngine;

// Тестовый эффект удара током: при ошибке игрока или истечении времени
// показывает фразу на Game Canvas.
// Если shockText не назначен в инспекторе, текст создаётся автоматически.
// этот остается как дебаг, потом всё равно удалится при добавлении нормальных эффектов
public class ShockerEffect : MonoBehaviour
{
    private const string ShockMessageKey = "ui.shock";

    [SerializeField] private RoundController roundController;
    [SerializeField] private TMP_Text shockText;

    [Header("Текст")]
    [SerializeField] private float visibleDuration = 1f; // сколько текст полностью виден
    [SerializeField] private float fadeDuration = 0.35f; // сколько длится затухание

    [Header("Автосоздание текста (если shockText не назначен)")]
    [SerializeField] private Vector2 textSize = new(1200f, 180f);
    [SerializeField] private float fontSize = 72f;
    [SerializeField] private Color textColor = new Color(1f, 0.2f, 0.15f);

    private float _timer;
    private bool _showing;

    private void Awake()
    {
        if (roundController == null)
            roundController = GetComponentInParent<RoundController>();
        if (roundController == null)
            roundController = FindFirstObjectByType<RoundController>();

        if (shockText == null)
            shockText = GetComponent<TMP_Text>();
        if (shockText == null)
            shockText = CreateDefaultText();

        // Текст всегда активен, но прозрачен — так эффект работает, даже если
        // компонент повешен на тот же объект, что и сам текст.
        if (shockText != null)
        {
            shockText.gameObject.SetActive(true);
            shockText.text = string.Empty;
            SetAlpha(0f);
        }
    }

    private void OnEnable()
    {
        if (roundController != null)
            roundController.ShockOccurred += OnShockOccurred;
    }

    private void OnDisable()
    {
        if (roundController != null)
            roundController.ShockOccurred -= OnShockOccurred;
    }

    private void OnShockOccurred()
    {
        Show();
    }

    // Показывает фразу заново, даже если предыдущая ещё не успела погаснуть.
    public void Show()
    {
        if (shockText == null)
            return;

        _showing = true;
        _timer = visibleDuration;

        shockText.text = LocalizationManager.L(ShockMessageKey);
        shockText.transform.SetAsLastSibling();
        SetAlpha(1f);
    }

    private void Update()
    {
        if (!_showing)
            return;

        _timer -= Time.deltaTime;
        if (_timer <= 0f)
        {
            _showing = false;
            SetAlpha(0f);
            return;
        }

        if (_timer < fadeDuration)
            SetAlpha(Mathf.Clamp01(_timer / Mathf.Max(0.0001f, fadeDuration)));
    }

    private void SetAlpha(float alpha)
    {
        if (shockText == null)
            return;

        Color color = shockText.color;
        color.a = alpha;
        shockText.color = color;
    }

    private TMP_Text CreateDefaultText() // метод для дебага. На этапе создания UI и эффектов будет нормальный индекатор
    {
        GameObject textObject = new GameObject("ShockText", typeof(RectTransform));
        textObject.transform.SetParent(transform, false);

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.font = ResolveFont();
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.color = textColor;
        text.text = string.Empty;

        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = textSize;

        return text;
    }

    private static TMP_FontAsset ResolveFont()
    {
        if (TMP_Settings.defaultFontAsset != null)
            return TMP_Settings.defaultFontAsset;

        return Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
    }
}
