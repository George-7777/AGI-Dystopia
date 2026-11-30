using UnityEngine;

// Товар: меняет скорость траты энергии (обычно замедляет), опционально
// заполняет шкалу до максимума и/или добавляет штраф к тряске.
// Общий класс для «Эффективности труда», «Кофе быстрого действия»
// и «Холодного напитка» — поведение задаётся полями конфига.
[CreateAssetMenu(menuName = "Shop/Items/Energy Drain Modifier", fileName = "EnergyDrainModifier")]
public sealed class EnergyDrainModifierItem : Item
{
    [Tooltip("Изменение скорости траты энергии в процентах. Отрицательное — энергия расходуется медленнее.")]
    [SerializeField] private float drainPercent = -30f;

    [Tooltip("Изменение тряски в процентах. 0 — без эффекта.")]
    [SerializeField] private float shakePercent = 0f;

    [Tooltip("Заполнить шкалу энергии до максимума при покупке.")]
    [SerializeField] private bool refillToMax = false;

    [Tooltip("Длительность эффектов в секундах. -1 — бессрочно.")]
    [SerializeField, Min(-1f)] private float duration = -1f;

    public override void Apply()
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player == null || player.Model == null)
            return;

        PlayerModel model = player.Model;
        string source = $"item_{Id}";

        model.Energy.DrainSpeed.Add(
            new StatModifier(source, ModifierKind.PercentAdd, drainPercent / 100f, duration));

        if (!Mathf.Approximately(shakePercent, 0f))
        {
            // Отдельные экземпляры модификатора: RemainingTime у StatModifier
            // общее, один экземпляр нельзя добавлять в два стата.
            model.Shake.Amplitude.Add(
                new StatModifier(source + "_amp", ModifierKind.PercentAdd, shakePercent / 100f, duration));
            model.Shake.Speed.Add(
                new StatModifier(source + "_spd", ModifierKind.PercentAdd, shakePercent / 100f, duration));
        }

        if (refillToMax)
            model.Energy.Refill();

        // DrainSpeed нигде не тикается самой моделью игрока,
        // за истечением следит раннер эффектов.
        if (duration >= 0f)
            ItemEffectRunner.Track(model.Energy.DrainSpeed, duration);
    }
}
