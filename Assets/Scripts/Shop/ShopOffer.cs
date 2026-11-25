using UnityEngine;

// предложение магазина: предмет, цена и признак покупки.
public sealed class ShopOffer
{
    public ShopOffer(Item item, int price)
    {
        Item = item;
        Price = Mathf.Max(0, price);
    }

    public Item Item { get; }
    public int Price { get; }
    public bool IsSold { get; private set; }

    internal void MarkSold()
    {
        IsSold = true;
    }
}
