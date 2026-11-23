using System;
using UnityEngine;

[Serializable]
public sealed class RoundModel
{
    [Header("Уровни")]
    [SerializeField, Min(0)] private int levelCount = 10; // 0 = бесконечный раунд
    [SerializeField] private LevelGenerationSettings generation = new();
    [SerializeField, Min(0f)] private float interval = 0.5f; // пауза между уровнями

    public int LevelCount => levelCount;
    public int CurrentLevelNumber { get; private set; } = 1;
    public bool IsRoundOver { get; private set; }
    public float Interval => Mathf.Max(0f, interval);

    public LevelGenerationSettings Generation => generation ??= new LevelGenerationSettings();

    public void Reset()
    {
        CurrentLevelNumber = 1;
        IsRoundOver = false;
    }

    // Возвращает false, когда следующий уровень не предусмотрен.
    public bool TryAdvanceLevel()
    {
        if (IsRoundOver)
            return false;

        if (levelCount > 0 && CurrentLevelNumber >= levelCount)
            return false;

        CurrentLevelNumber++;
        return true;
    }

    public void EndRound()
    {
        IsRoundOver = true;
    }
}
