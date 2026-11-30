using System;
using UnityEngine;

// генерация, таймер, покупки и эффекты предметов - жизненный цикл магазина
public sealed class ShopController : MonoBehaviour
{
    [Header("Зависимости")]
    [SerializeField] private ShopView view;
    [SerializeField] private PlayerController player;
    [SerializeField] private Pointer pointer;

    private readonly ShopGenerator _generator = new();
    private ShopModel _model;
    private ShopGenerationSettings _config = new();

    public ShopModel Model => _model;
    public bool IsOpen => _model != null && _model.IsOpen;

    // сообщает циклу о своем закрытии
    public event Action Closed;

    // магазин открылся для игрока: музыка магазина и прочие эффекты
    public event Action Opened;

    // выдал предмет при покупке: звук из конфига предмета и прочие эффекты
    public event Action<Item> ItemPurchased;

    private void Awake()
    {
        ResolveDependencies();
    }

    private void OnEnable()
    {
        if (view != null)
        {
            view.OfferSelected -= OnOfferSelected;
            view.OfferSelected += OnOfferSelected;
        }
    }

    private void OnDisable()
    {
        if (view != null)
            view.OfferSelected -= OnOfferSelected;
    }

    private void OnDestroy()
    {
        UnbindModel();
        view?.Hide();
    }

    private void Update()
    {
        if (_model != null && _model.IsOpen)
            _model.Tick(Time.deltaTime);
    }

    public void Open()
    {
        if (IsOpen)
            return;

        UnbindModel();

        _model = _generator.Generate(_config);
        _model.ItemPurchased += OnItemPurchased;
        _model.ShopClosed += OnModelClosed;

        if (view == null)
            Debug.LogWarning("[Shop] Не найден ShopView. Карточки товаров не будут отображены.", this);

        if (player == null || player.Model == null)
            Debug.LogWarning("[Shop] Не найден PlayerController. Покупки будут недоступны.", this);

        if (_model.Offers.Count == 0)
            Debug.LogWarning("[Shop] Ассортимент пуст. Проверьте itemVariants в GameLoopConfig.", this);

        view?.Show(_model);
        _model.Open();
        Opened?.Invoke();

        WarpCursor();
    }

    // Следующий вызов Open создаст новую модель магазина из этого конфига.
    public void LoadConfig(ShopGenerationSettings config)
    {
        if (IsOpen)
        {
            Debug.LogWarning("[Shop] Нельзя сменить конфиг открытого магазина.", this);
            return;
        }

        _config = config ?? new ShopGenerationSettings();
    }

    public void Open(ShopGenerationSettings config)
    {
        if (IsOpen)
            return;

        LoadConfig(config);
        Open();
    }

    public void Close()
    {
        _model?.Close();
    }

    public bool TryBuy(ShopOffer offer)
    {
        if (_model == null || !_model.CanBuy(offer))
            return false;

        if (player == null || player.Model == null)
            return false;

        if (!player.Model.Currency.TrySpend(offer.Price))
            return false;

        return _model.TryBuy(offer);
    }

    private void OnItemPurchased(Item item)
    {
        ItemPurchased?.Invoke(item);
        item?.Apply();
    }

    private void OnModelClosed()
    {
        view?.Hide();
        WarpCursor();
        Closed?.Invoke();
    }

    private void OnOfferSelected(ShopOffer offer)
    {
        TryBuy(offer);
    }

    private void UnbindModel()
    {
        if (_model == null)
            return;

        _model.ItemPurchased -= OnItemPurchased;
        _model.ShopClosed -= OnModelClosed;
        _model = null;
    }

    private void WarpCursor()
    {
        if (pointer == null)
            return;

        pointer.WarpToResetPosition();
    }

    private void ResolveDependencies()
    {
        if (view == null)
            view = FindFirstObjectByType<ShopView>();

        if (player == null)
            player = FindFirstObjectByType<PlayerController>();

        if (pointer == null)
            pointer = FindFirstObjectByType<Pointer>();
    }
}
