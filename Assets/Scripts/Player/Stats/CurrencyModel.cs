using System;
using UnityEngine;

public sealed class CurrencyModel
{
    public Stat ScoreMultiplier = new() { BaseValue = 1f };

    public int MinLevelReward { get; }
    public int MaxLevelReward { get; }

    public int RoundScore { get; private set; }
    public int TotalScore { get; private set; }

    public event Action Changed;

    public CurrencyModel() : this(1f, 1, 10) { }

    public CurrencyModel(float scoreMultiplier, int minLevelReward = 1, int maxLevelReward = 10)
    {
        ScoreMultiplier.BaseValue = scoreMultiplier;
        MinLevelReward = Mathf.Max(0, minLevelReward);
        MaxLevelReward = Mathf.Max(MinLevelReward, maxLevelReward);
    }

    // Чем больше времени осталось на уровне, тем выше награда.
    public void AddLevelReward(float remainingTimeFraction)
    {
        float fraction = Mathf.Clamp01(remainingTimeFraction);
        int reward = Mathf.RoundToInt(Mathf.Lerp(MinLevelReward, MaxLevelReward, fraction));

        if (reward > 0)
            AddToRoundScore(reward);
    }

    private void AddToRoundScore(int amount)
    {
        if (amount == 0)
            return;

        RoundScore += amount;
        Changed?.Invoke();
    }

    // Переносит счет раунда в общий счет с учетом множителя.
    public void CommitRound()
    {
        TotalScore += Mathf.RoundToInt(RoundScore * ScoreMultiplier.Value);
        RoundScore = 0;
        Changed?.Invoke();
    }

    // Тратит накопленный общий счет. Счет раунда не затрагивается.
    public bool TrySpend(int amount)
    {
        if (amount < 0)
            return false;

        if (amount == 0)
            return true;

        if (TotalScore < amount)
            return false;

        TotalScore -= amount;
        Changed?.Invoke();
        return true;
    }

    public void Reset()
    {
        RoundScore = 0;
        TotalScore = 0;
        ScoreMultiplier.RemoveAllSource();
        Changed?.Invoke();
    }
}
