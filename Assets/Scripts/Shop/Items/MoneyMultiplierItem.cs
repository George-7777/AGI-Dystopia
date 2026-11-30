using UnityEngine;

// Товар: повышает множитель валюты, опционально с штрафом к тряске.
// Общий класс для «Быстроденег» и «Оченьбыстроденег».
[CreateAssetMenu(menuName = "Shop/Items/Money Multiplier", fileName = "QuickMoney")]
public sealed class MoneyMultiplierItem : Item
{
    [Tooltip("Прибавка к множителю валюты в процентах")]
    [SerializeField] private float multiplierPercent = 25f;

    [Tooltip("Штраф к тряске в процентах. 0 — без штрафа.")]
    [SerializeField] private float shakePercent = 0f;

    [Tooltip("Длительность в секундах. -1 — бессрочно.")]
    [SerializeField, Min(-1f)] private float duration = -1f;

    public override void Apply()
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player == null || player.Model == null)
            return;

        PlayerModel model = player.Model;
        string source = $"item_{Id}";

        model.Currency.ScoreMultiplier.Add(
            new StatModifier(source, ModifierKind.PercentAdd, multiplierPercent / 100f, duration));

        if (!Mathf.Approximately(shakePercent, 0f))
        {
            // Отдельные экземпляры модификатора: RemainingTime у StatModifier
            // общее, один экземпляр нельзя добавлять в два стата.
            model.Shake.Amplitude.Add(
                new StatModifier(source + "_amp", ModifierKind.PercentAdd, shakePercent / 100f, duration));
            model.Shake.Speed.Add(
                new StatModifier(source + "_spd", ModifierKind.PercentAdd, shakePercent / 100f, duration));
        }

        // ScoreMultiplier нигде не тикается самой моделью игрока,
        // за истечением следит раннер эффектов.
        if (duration >= 0f)
            ItemEffectRunner.Track(model.Currency.ScoreMultiplier, duration);

        Debug.Log($"[Shop] Куплено: {DisplayName} (+{multiplierPercent:P0} к множителю валюты)");
    }
}
