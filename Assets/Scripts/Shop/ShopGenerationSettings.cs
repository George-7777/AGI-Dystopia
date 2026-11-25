using System;
using System.Collections.Generic;
using UnityEngine;

// вариант предмета в ассортименте
[Serializable]
public sealed class ShopItemVariant
{
    public Item Item;
    [Min(0f)] public float Weight = 1f; // относительный шанс выпадения

    // подсчет веса предмета с учетом редкости
    public float GetWeight()
    {
        if (Item == null || Weight <= 0f)
            return 0f;

        RaritySO rarity = Item.Rarity;
        float rarityWeight = rarity != null ? Mathf.Max(0f, rarity.DropWeight) : 1f;
        return Weight * rarityWeight;
    }
}

// параметры генерации одного магазина
[Serializable]
public sealed class ShopGenerationSettings
{
    [Header("Время на покупки")]
    [Min(0f)] public float minTime = 10f;
    [Min(0f)] public float maxTime = 20f;

    [Header("Ассортимент")]
    [Min(0)] public int itemCount = 3;
    public List<ShopItemVariant> itemVariants = new();

    public float GetRandomDuration()
    {
        float min = Mathf.Max(0f, Mathf.Min(minTime, maxTime));
        float max = Mathf.Max(min, Mathf.Max(minTime, maxTime));
        return UnityEngine.Random.Range(min, max);
    }

    public int GetItemCount()
    {
        return Mathf.Max(0, itemCount);
    }
}
