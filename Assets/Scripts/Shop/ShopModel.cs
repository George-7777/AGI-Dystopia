using System;
using System.Collections.Generic;
using UnityEngine;

// состояние магазина: ассортимент, таймер и события для UI и механик различных
public sealed class ShopModel
{
    private readonly List<ShopOffer> _offers;

    public ShopModel(IEnumerable<ShopOffer> offers, float duration)
    {
        _offers = new List<ShopOffer>();
        if (offers != null)
        {
            foreach (ShopOffer offer in offers)
            {
                if (offer?.Item != null)
                    _offers.Add(offer);
            }
        }

        Duration = Mathf.Max(0f, duration);
        TimeLeft = Duration;
    }

    public IReadOnlyList<ShopOffer> Offers => _offers;
    public float Duration { get; }
    public float TimeLeft { get; private set; }
    public bool IsOpen { get; private set; }

    public event Action AssortmentChanged;
    public event Action ShopClosed;
    public event Action<Item> ItemPurchased;

    public void Open()
    {
        if (IsOpen)
            return;

        IsOpen = true;
        TimeLeft = Duration;
        AssortmentChanged?.Invoke();
    }

    public void Tick(float deltaTime)
    {
        if (!IsOpen || deltaTime <= 0f)
            return;

        TimeLeft -= deltaTime;
        if (TimeLeft > 0f)
            return;

        TimeLeft = 0f;
        Close();
    }

    public void Close()
    {
        if (!IsOpen)
            return;

        IsOpen = false;
        TimeLeft = 0f;
        ShopClosed?.Invoke();
    }

    // возвращает false, если предмет уже куплен или закрылся магазин
    public bool CanBuy(ShopOffer offer)
    {
        return IsOpen && offer != null && !offer.IsSold && _offers.Contains(offer);
    }

    public bool TryBuy(ShopOffer offer)
    {
        if (!CanBuy(offer))
            return false;

        offer.MarkSold();
        ItemPurchased?.Invoke(offer.Item);
        AssortmentChanged?.Invoke();
        return true;
    }
}
