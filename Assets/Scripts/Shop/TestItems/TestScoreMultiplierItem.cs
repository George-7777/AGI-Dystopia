using UnityEngine;

// Тестовый товар: увеличивает множитель очков.
// Временный ассет для проверки магазина — можно удалить вместе с .asset.
[CreateAssetMenu(menuName = "Shop/Test/Score Multiplier", fileName = "TestScoreMultiplier")]
public sealed class TestScoreMultiplierItem : Item
{
    [SerializeField, Min(0f)] private float bonusMultiplier = 0.1f;

    public override void Apply()
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player == null || player.Model == null)
            return;

        player.Model.Currency.ScoreMultiplier.Add(
            new StatModifier($"item_{Id}", ModifierKind.PercentAdd, bonusMultiplier));

        Debug.Log($"[Shop] Куплено: {DisplayName} (+{bonusMultiplier:P0} к множителю очков)");
    }
}
