using System;
using TMPro;
using UnityEngine;

// Карточка товара. Все визуальные элементы задаются префабом,
// а конкретные данные и цвета приходят из ShopView через Bind/Apply.
public sealed class ShopCardView : MonoBehaviour
{
    // Небольшая задержка защищает от случайной покупки,
    // если курсор оказался на месте карточки в момент открытия магазина.
    private const float ActivationDelay = 0.2f;

    [Header("Ссылки")]
    [SerializeField] private MeshRenderer frameRenderer;
    [SerializeField] private MeshRenderer backgroundRenderer;
    [SerializeField] private SpriteRenderer illustrationRenderer;
    [SerializeField] private TMP_Text titleLabel;
    [SerializeField] private TMP_Text descriptionLabel;
    [SerializeField] private TMP_Text priceLabel;

    [Header("Размер в мире")]
    [SerializeField] private Vector2 size = new(22f, 28f);

    [Tooltip("Длина большей стороны иллюстрации в мировых единицах")]
    [SerializeField] private float illustrationSize = 8f;

    private ShopOffer _offer;
    private Action<ShopOffer> _selected;
    private float _activeAt;

    public Vector2 Size => size;

    public void Bind(ShopOffer offer, Action<ShopOffer> selected, ShopCardStyle style)
    {
        _offer = offer;
        _selected = selected;
        _activeAt = Time.time + ActivationDelay;
        Apply(style);
    }

    public void Apply(ShopCardStyle style)
    {
        if (titleLabel != null)
        {
            titleLabel.text = style.Title ?? string.Empty;
            titleLabel.color = style.TitleColor;
        }

        if (descriptionLabel != null)
        {
            descriptionLabel.text = style.Description ?? string.Empty;
            descriptionLabel.color = style.DescriptionColor;
        }

        if (priceLabel != null)
        {
            priceLabel.text = style.PriceText ?? string.Empty;
            priceLabel.color = style.PriceColor;
        }

        if (illustrationRenderer != null)
        {
            illustrationRenderer.sprite = style.Illustration;
            illustrationRenderer.enabled = style.Illustration != null;

            if (style.Illustration != null)
                FitIllustration(style.Illustration);
        }

        SetRendererColor(frameRenderer, style.FrameColor);
        SetRendererColor(backgroundRenderer, style.BackgroundColor);
    }

    // Вписывает спрайт в квадрат illustrationSize, сохраняя пропорции.
    private void FitIllustration(Sprite sprite)
    {
        Vector2 spriteSize = sprite.bounds.size;
        float longestSide = Mathf.Max(spriteSize.x, spriteSize.y);
        float scale = longestSide > 0f ? illustrationSize / longestSide : 1f;
        illustrationRenderer.transform.localScale = new Vector3(scale, scale, 1f);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_offer == null || _offer.IsSold || Time.time < _activeAt || !other.CompareTag("Cursor"))
            return;

        _selected?.Invoke(_offer);
    }

    // Создаются лениво: Unity запрещает создавать объекты в инициализаторах полей MonoBehaviour.
    private static MaterialPropertyBlock _colorBlock;
    private static int _baseColorId = -1;
    private static int _colorId = -1;

    private static void SetRendererColor(MeshRenderer renderer, Color color)
    {
        if (renderer == null)
            return;

        if (_colorBlock == null)
        {
            _colorBlock = new MaterialPropertyBlock();
            _baseColorId = Shader.PropertyToID("_BaseColor");
            _colorId = Shader.PropertyToID("_Color");
        }

        _colorBlock.Clear();
        _colorBlock.SetColor(_baseColorId, color);
        _colorBlock.SetColor(_colorId, color);
        renderer.SetPropertyBlock(_colorBlock);
    }
}
