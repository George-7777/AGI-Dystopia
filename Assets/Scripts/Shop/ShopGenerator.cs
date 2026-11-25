using System.Collections.Generic;
using UnityEngine;

// генератор модели магазина по заданным критериям
public sealed class ShopGenerator
{
    private readonly List<ShopItemVariant> _candidates = new();

    public ShopModel Generate(ShopGenerationSettings settings)
    {
        settings ??= new ShopGenerationSettings();

        CollectCandidates(settings);
        int count = Mathf.Min(settings.GetItemCount(), _candidates.Count);

        List<ShopOffer> offers = new(count);
        for (int i = 0; i < count; i++)
        {
            ShopItemVariant variant = TakeWeighted();
            offers.Add(new ShopOffer(variant.Item, variant.Item.BasePrice));
        }

        return new ShopModel(offers, settings.GetRandomDuration());
    }

    private void CollectCandidates(ShopGenerationSettings settings)
    {
        _candidates.Clear();

        if (settings.itemVariants == null)
            return;

        for (int i = 0; i < settings.itemVariants.Count; i++)
        {
            ShopItemVariant variant = settings.itemVariants[i];
            if (variant?.Item != null && variant.GetWeight() > 0f)
                _candidates.Add(variant);
        }
    }

    private ShopItemVariant TakeWeighted()
    {
        float totalWeight = 0f;
        for (int i = 0; i < _candidates.Count; i++)
            totalWeight += _candidates[i].GetWeight();

        int index = Random.Range(0, _candidates.Count);
        if (totalWeight > 0f)
        {
            float roll = Random.value * totalWeight;
            for (int i = 0; i < _candidates.Count; i++)
            {
                roll -= _candidates[i].GetWeight();
                if (roll > 0f)
                    continue;

                index = i;
                break;
            }
        }

        ShopItemVariant result = _candidates[index];
        _candidates.RemoveAt(index);
        return result;
    }
}
