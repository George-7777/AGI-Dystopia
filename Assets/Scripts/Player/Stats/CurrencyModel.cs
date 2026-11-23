using System;
using UnityEngine;

public sealed class CurrencyModel
{
    public Stat ScoreMultiplier = new() { BaseValue = 1f };

    public int RoundBalls { get; private set; }
    public int TotalScore { get; private set; }

    public event Action Changed;

    public CurrencyModel() { }
    public CurrencyModel(float scoreMultiplier) => ScoreMultiplier.BaseValue = scoreMultiplier;

    public void AddRoundBalls(int amount)
    {
        RoundBalls += amount;
        Changed?.Invoke();
    }

    public void LevelSuccess()
    {
        AddRoundBalls(1);
    }

    public void CommitRound()
    {
        TotalScore += Mathf.RoundToInt(RoundBalls * ScoreMultiplier.Value);
        RoundBalls = 0;
        Changed?.Invoke();
    }

    public void Reset()
    {
        RoundBalls = 0;
        TotalScore = 0;
        ScoreMultiplier.RemoveAllSource();
    }
}