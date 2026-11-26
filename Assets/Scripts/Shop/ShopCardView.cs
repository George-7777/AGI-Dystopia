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
    [SerializeField] private Transform modelRoot;
    [SerializeField] private TMP_Text titleLabel;
    [SerializeField] private TMP_Text descriptionLabel;
    [SerializeField] private TMP_Text priceLabel;

    [Header("Размер в мире")]
    [SerializeField] private Vector2 size = new(22f, 28f);

    [Tooltip("Длина большей стороны иллюстрации в мировых единицах")]
    [SerializeField] private float illustrationSize = 8f;

    [Header("3D-модель")]
    [Tooltip("Скорость вращения модели вокруг вертикальной оси, градусов в секунду")]
    [SerializeField] private float modelRotationSpeed = 60f;

    [Tooltip("Отступ модели от плоскости карточки, чтобы она не пересекалась с фоном")]
    [SerializeField] private float modelDepthPadding = 0.5f;

    private ShopOffer _offer;
    private Action<ShopOffer> _selected;
    private float _activeAt;
    private GameObject _modelInstance;
    private GameObject _modelPrefab;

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

        ApplyModel(style.ModelPrefab);

        if (illustrationRenderer != null)
        {
            bool hasModel = _modelInstance != null;
            illustrationRenderer.sprite = hasModel ? null : style.Illustration;
            illustrationRenderer.enabled = !hasModel && style.Illustration != null;

            if (!hasModel && style.Illustration != null)
                FitIllustration(style.Illustration);
        }

        SetRendererColor(frameRenderer, style.FrameColor);
        SetRendererColor(backgroundRenderer, style.BackgroundColor);
    }

    private void Update()
    {
        if (_modelInstance == null || modelRoot == null || Mathf.Approximately(modelRotationSpeed, 0f))
            return;

        modelRoot.Rotate(0f, modelRotationSpeed * Time.deltaTime, 0f, Space.Self);
    }

    // Заменяет 3D-модель предмета. Если префаб не задан, остаётся обычная иллюстрация.
    private void ApplyModel(GameObject prefab)
    {
        if (_modelPrefab == prefab && _modelInstance != null)
            return;

        if (_modelInstance != null)
            Destroy(_modelInstance);

        _modelInstance = null;
        _modelPrefab = prefab;

        if (prefab == null || modelRoot == null)
            return;

        modelRoot.localRotation = Quaternion.identity;

        _modelInstance = Instantiate(prefab, modelRoot);
        _modelInstance.transform.localPosition = Vector3.zero;
        _modelInstance.transform.localRotation = Quaternion.identity;
        _modelInstance.transform.localScale = Vector3.one;

        // Модель не должна перехватывать курсор у карточки.
        Collider[] colliders = _modelInstance.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
            colliders[i].enabled = false;

        FitModel(_modelInstance);
    }

    // Центрирует модель в modelRoot и вписывает её в квадрат illustrationSize.
    private void FitModel(GameObject model)
    {
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            return;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        Transform root = modelRoot;
        Vector3 rootScale = root.lossyScale;
        Vector3 localSize = new(
            Mathf.Approximately(rootScale.x, 0f) ? bounds.size.x : bounds.size.x / Mathf.Abs(rootScale.x),
            Mathf.Approximately(rootScale.y, 0f) ? bounds.size.y : bounds.size.y / Mathf.Abs(rootScale.y),
            Mathf.Approximately(rootScale.z, 0f) ? bounds.size.z : bounds.size.z / Mathf.Abs(rootScale.z));
        Vector3 localCenter = root.InverseTransformPoint(bounds.center);

        float maxSide = Mathf.Max(localSize.x, localSize.y, localSize.z);
        float scale = maxSide > 0f ? illustrationSize / maxSide : 1f;

        model.transform.localScale = Vector3.one * scale;
        model.transform.localPosition = -localCenter * scale;

        // Сдвигаем модель к камере, чтобы её глубина не уходила за плоскость карточки.
        float halfDepth = Mathf.Max(localSize.x, localSize.z) * scale * 0.5f;
        Vector3 rootPosition = root.localPosition;
        rootPosition.z = -(halfDepth + modelDepthPadding);
        root.localPosition = rootPosition;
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
