using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Отображает магазин на плоскости Screen: карточки создаются из префаба
// и раскладываются относительно реальных размеров экрана GameScreen.
public sealed class ShopView : MonoBehaviour
{
    // Если ссылка на префаб не задана в инспекторе, берём его из Resources.
    private const string CardPrefabResourcePath = "Prefab/ShopCard";

    private const string TitleKey = "shop.title";
    private const string TimerKey = "shop.timer";
    private const string PriceKey = "shop.price";
    private const string SoldKey = "shop.sold";

    [Header("Сцена")]
    [SerializeField] private GameScreen screen;

    [Header("Префаб карточки")]
    [SerializeField] private ShopCardView cardPrefab;

    [Header("Раскладка")]
    [SerializeField] private float cardSpacing = 4f;
    [SerializeField] private float horizontalMargin = 8f;
    [SerializeField] private float verticalMargin = 8f;
    [Tooltip("Положение центра карточек по высоте экрана (0 — низ, 1 — верх)")]
    [SerializeField, Range(0f, 1f)] private float cardsVerticalCenter = 0.55f;
    [SerializeField] private float distanceFromScreen = 1f;

    [Header("Заголовок и таймер")]
    [SerializeField] private float titleTopOffset = 10f;
    [SerializeField] private float timerTopOffset = 16f;
    [Tooltip("Высота букв заголовка в мировых единицах")]
    [SerializeField] private float titleFontSize = 5f;
    [Tooltip("Высота букв таймера в мировых единицах")]
    [SerializeField] private float timerFontSize = 3f;

    // TMP для 3D-текста (isOrthographic = false) умножает кегль на 0.1,
    // поэтому размеры задаются в мировых единицах и переводятся в кегль TMP.
    private const float WorldFontScale = 10f;

    [Header("Оформление")]
    [SerializeField] private Color backgroundColor = new(0.06f, 0.07f, 0.1f, 0.95f);
    [SerializeField] private Color soldBackgroundColor = new(0.16f, 0.16f, 0.16f, 0.95f);
    [SerializeField] private Color fallbackFrameColor = new(0.5f, 0.5f, 0.5f);
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Color fadedTextColor = new(0.6f, 0.6f, 0.6f);
    [SerializeField] private Color priceColor = new(1f, 0.85f, 0.2f);

    private readonly List<ShopCardView> _cards = new();
    private ShopModel _model;
    private TextMeshPro _titleLabel;
    private TextMeshPro _timerLabel;
    private LocalizationManager _localization;

    public event Action<ShopOffer> OfferSelected;

    private void Awake()
    {
        if (screen == null)
            screen = FindFirstObjectByType<GameScreen>();

        if (cardPrefab == null)
            cardPrefab = LoadCardPrefab();
    }

    private void OnDestroy()
    {
        Hide();
    }

    public void Show(ShopModel model)
    {
        Hide();

        _model = model;
        if (_model == null)
            return;

        _model.AssortmentChanged += Refresh;
        _model.ShopClosed += OnShopClosed;

        _localization = LocalizationManager.Instance;
        if (_localization != null)
            _localization.OnLanguageChanged += Refresh;

        if (cardPrefab == null)
        {
            Debug.LogError("[Shop] Не найден префаб карточки товара (Prefab/ShopCard).", this);
            return;
        }

        CreateHeader();
        CreateCards();
        Refresh();
    }

    public void Hide()
    {
        if (_localization != null)
        {
            _localization.OnLanguageChanged -= Refresh;
            _localization = null;
        }

        if (_model != null)
        {
            _model.AssortmentChanged -= Refresh;
            _model.ShopClosed -= OnShopClosed;
            _model = null;
        }

        ClearCards();

        DestroyLabel(ref _titleLabel);
        DestroyLabel(ref _timerLabel);
    }

    private void Update()
    {
        if (_model == null || !_model.IsOpen || _timerLabel == null)
            return;

        _timerLabel.text = LocalizationManager.L(TimerKey, _model.TimeLeft);
    }

    private void CreateHeader()
    {
        float width = ScreenWidth;
        float height = ScreenHeight;

        _titleLabel = CreateWorldLabel(
            "ShopTitle",
            ToWorld(0f, height - titleTopOffset),
            new Vector2(width - horizontalMargin * 2f, 8f),
            titleFontSize,
            textColor,
            LocalizationManager.L(TitleKey));

        _timerLabel = CreateWorldLabel(
            "ShopTimer",
            ToWorld(0f, height - timerTopOffset),
            new Vector2(width - horizontalMargin * 2f, 6f),
            timerFontSize,
            textColor,
            LocalizationManager.L(TimerKey, _model.TimeLeft));
    }

    private void CreateCards()
    {
        IReadOnlyList<ShopOffer> offers = _model.Offers;
        if (offers.Count == 0)
            return;

        Layout layout = CalculateLayout(offers.Count, ResolveCardSize());

        for (int i = 0; i < offers.Count; i++)
        {
            float x = layout.StartX + i * layout.Step;
            ShopCardView card = Instantiate(cardPrefab, ToWorld(x, layout.CenterY), Quaternion.identity);
            card.name = $"ShopCard_{i}";
            card.transform.localScale = Vector3.one * layout.Scale;
            card.Bind(offers[i], OnOfferSelected, BuildStyle(offers[i]));
            _cards.Add(card);
        }
    }

    private void Refresh()
    {
        if (_model == null)
            return;

        IReadOnlyList<ShopOffer> offers = _model.Offers;

        for (int i = 0; i < _cards.Count && i < offers.Count; i++)
            _cards[i].Apply(BuildStyle(offers[i]));

        if (_timerLabel != null)
            _timerLabel.text = LocalizationManager.L(TimerKey, _model.TimeLeft);

        if (_titleLabel != null)
            _titleLabel.text = LocalizationManager.L(TitleKey);
    }

    private ShopCardStyle BuildStyle(ShopOffer offer)
    {
        Item item = offer.Item;
        bool sold = offer.IsSold;

        return new ShopCardStyle
        {
            Title = LocalizeItemText(item.DisplayName, item.name),
            Description = LocalizeItemText(item.Description, string.Empty),
            Illustration = item.Illustration,
            ModelPrefab = item.ModelPrefab,
            PriceText = sold ? LocalizationManager.L(SoldKey) : LocalizationManager.L(PriceKey, offer.Price),
            FrameColor = item.Rarity != null ? item.Rarity.FrameColor : fallbackFrameColor,
            BackgroundColor = sold ? soldBackgroundColor : backgroundColor,
            TitleColor = sold ? fadedTextColor : textColor,
            DescriptionColor = sold ? fadedTextColor : textColor,
            PriceColor = sold ? fadedTextColor : priceColor
        };
    }

    // Строка предмета может быть как готовым текстом, так и ключом таблицы локализации.
    private static string LocalizeItemText(string value, string fallback)
    {
        if (string.IsNullOrEmpty(value))
            return fallback;

        return LocalizationManager.HasKey(value) ? LocalizationManager.L(value) : value;
    }

    private Layout CalculateLayout(int count, Vector2 cardSize)
    {
        float width = ScreenWidth;
        float height = ScreenHeight;

        float totalWidth = count * cardSize.x + Mathf.Max(0, count - 1) * cardSpacing;
        float availableWidth = Mathf.Max(1f, width - horizontalMargin * 2f);
        float availableHeight = Mathf.Max(1f, height - verticalMargin * 2f);

        float scale = 1f;
        if (totalWidth > 0f)
            scale = Mathf.Min(scale, availableWidth / totalWidth);

        if (cardSize.y > 0f)
            scale = Mathf.Min(scale, availableHeight / cardSize.y);

        scale = Mathf.Clamp(scale, 0.05f, 1f);

        float step = (cardSize.x + cardSpacing) * scale;
        float scaledCardWidth = cardSize.x * scale;
        float startX = -totalWidth * scale * 0.5f + scaledCardWidth * 0.5f;

        return new Layout(startX, height * cardsVerticalCenter, step, scale);
    }

    private Vector2 ResolveCardSize()
    {
        Vector2 size = cardPrefab != null ? cardPrefab.Size : Vector2.zero;
        if (size.x <= 0f || size.y <= 0f)
            size = new Vector2(22f, 28f);

        return size;
    }

    private float ScreenWidth => screen != null ? screen.width : 90f;

    private float ScreenHeight => screen != null ? screen.height : 90f;

    private Vector3 ToWorld(float x, float y)
    {
        if (screen == null)
            return new Vector3(x, y, 0f);

        Vector3 origin = screen.leftBottomCorner;
        float planeZ = screen.transform.position.z;

        // x/y отсчитываются от левого нижнего угла экрана, а не от центра.
        return new Vector3(
            origin.x + screen.width * 0.5f + x,
            origin.y + y,
            planeZ - distanceFromScreen - 0.1f);
    }

    private TextMeshPro CreateWorldLabel(
        string name,
        Vector3 worldPosition,
        Vector2 size,
        float fontSize,
        Color color,
        string text)
    {
        GameObject labelObject = new(name, typeof(RectTransform));
        TextMeshPro label = labelObject.AddComponent<TextMeshPro>();
        label.font = ResolveFont();
        label.fontSize = fontSize * WorldFontScale;
        label.alignment = TextAlignmentOptions.Center;
        label.color = color;
        label.rectTransform.sizeDelta = size;
        label.text = text ?? string.Empty;
        label.transform.position = worldPosition;
        return label;
    }

    private void OnOfferSelected(ShopOffer offer)
    {
        OfferSelected?.Invoke(offer);
    }

    private void OnShopClosed()
    {
        Hide();
    }

    private void ClearCards()
    {
        for (int i = 0; i < _cards.Count; i++)
        {
            if (_cards[i] == null)
                continue;

            // Отключаем сразу, чтобы коллайдеры не сработали до конца кадра.
            _cards[i].gameObject.SetActive(false);
            Destroy(_cards[i].gameObject);
        }

        _cards.Clear();
    }

    private static void DestroyLabel(ref TextMeshPro label)
    {
        if (label != null)
            Destroy(label.gameObject);

        label = null;
    }

    private static ShopCardView LoadCardPrefab()
    {
        GameObject asset = Resources.Load<GameObject>(CardPrefabResourcePath);
        return asset != null ? asset.GetComponent<ShopCardView>() : null;
    }

    private static TMP_FontAsset ResolveFont()
    {
        if (TMP_Settings.defaultFontAsset != null)
            return TMP_Settings.defaultFontAsset;

        return Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
    }

    private readonly struct Layout
    {
        public Layout(float startX, float centerY, float step, float scale)
        {
            StartX = startX;
            CenterY = centerY;
            Step = step;
            Scale = scale;
        }

        public float StartX { get; }
        public float CenterY { get; }
        public float Step { get; }
        public float Scale { get; }
    }
}
