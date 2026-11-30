using UnityEngine;

// Товар: договор. Убирает одну попытку, взамен платит игроку валюту.
[CreateAssetMenu(menuName = "Shop/Items/Contract", fileName = "Contract")]
public sealed class ContractItem : Item
{
    [Tooltip("Сколько попыток забирает договор")]
    [SerializeField, Min(1)] private int attemptsCost = 1;

    [Tooltip("Сколько валюты договор выплачивает игроку")]
    [SerializeField, Min(0)] private int payout = 30;

    public override void Apply()
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player == null || player.Model == null)
            return;

        PlayerModel model = player.Model;

        if (model.Attempts.Current < attemptsCost)
        {
            Debug.Log($"[Shop] {DisplayName}: попыток недостаточно, договор не сработал");
            return;
        }

        for (int i = 0; i < attemptsCost; i++)
            model.SpendAttempt();

        PayCurrency(model, payout);
    }

    // Прямой прибавки валюты в CurrencyModel нет (TrySpend только тратит),
    // поэтому выплата начисляется через публичный AddLevelReward: каждая
    // выдача даёт от MinLevelReward до MaxLevelReward. Побочный эффект —
    // выплата попадает в счёт раунда и умножается множителем при CommitRound.
    private static void PayCurrency(PlayerModel model, int amount)
    {
        if (amount <= 0)
            return;

        CurrencyModel currency = model.Currency;
        int max = currency.MaxLevelReward;
        int min = currency.MinLevelReward;

        while (amount >= max)
        {
            model.AddLevelReward(1f);
            amount -= max;
        }

        if (amount == 0)
            return;

        if (amount < min)
        {
            model.AddLevelReward(1f);
            return;
        }

        float fraction = (amount - min) / Mathf.Max(1, max - min);
        model.AddLevelReward(fraction);
    }
}
