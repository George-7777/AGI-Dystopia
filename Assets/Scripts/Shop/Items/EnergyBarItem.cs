using UnityEngine;

// Товар: энергетический батончик. Мгновенно повышает текущий запас энергии.
[CreateAssetMenu(menuName = "Shop/Items/Energy Bar", fileName = "EnergyBar")]
public sealed class EnergyBarItem : Item
{
    [Tooltip("Сколько энергии прибавляется сразу")]
    [SerializeField, Min(1f)] private float energyBonus = 25f;

    public override void Apply()
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player == null || player.Model == null)
            return;

        EnergyModel energy = player.Model.Energy;

        // Прямой прибавки к текущей энергии в модели нет, поэтому временно
        // сдвигаем Capacity так, чтобы Refill выставил ровно целевое значение.
        int capacity = Mathf.RoundToInt(energy.Capacity.Value);
        int target = Mathf.Min(energy.Current + Mathf.RoundToInt(energyBonus), capacity);
        float capacityDelta = target - capacity;

        const string source = "item_energy_bar";
        if (!Mathf.Approximately(capacityDelta, 0f))
            energy.Capacity.Add(new StatModifier(source, ModifierKind.Flat, capacityDelta));

        energy.Refill();
        energy.Capacity.RemoveBySource(source);
    }
}
