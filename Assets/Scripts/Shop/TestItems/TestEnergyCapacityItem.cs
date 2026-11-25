using UnityEngine;

// Тестовый товар: увеличивает максимальный запас энергии.
// Временный ассет для проверки магазина — можно удалить вместе с .asset.
[CreateAssetMenu(menuName = "Shop/Test/Energy Capacity", fileName = "TestEnergyCapacity")]
public sealed class TestEnergyCapacityItem : Item
{
    [SerializeField, Min(1f)] private float bonusCapacity = 25f;

    public override void Apply()
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player == null || player.Model == null)
            return;

        player.Model.Energy.Capacity.Add(
            new StatModifier($"item_{Id}", ModifierKind.Flat, bonusCapacity));

        Debug.Log($"[Shop] Куплено: {DisplayName} (+{bonusCapacity} к запасу энергии)");
    }
}
