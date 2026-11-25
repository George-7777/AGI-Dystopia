using System;
using System.Collections.Generic;

[Serializable]
public sealed class RoundModel
{
    public RoundModel() : this(null)
    {
    }

    public RoundModel(RoundConfig config)
    {
        Config = config ?? new RoundConfig();
    }

    public RoundConfig Config { get; }
    public int LevelCount => Config.LevelCount;
    public int CurrentLevelNumber { get; private set; } = 1;
    public bool IsRoundOver { get; private set; }
    public float Interval => Config.Interval;
    public LevelGenerationSettings Generation => Config.Generation;
    public IReadOnlyList<GuaranteedLevel> GuaranteedLevels => Config.GuaranteedLevels;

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

        if (LevelCount > 0 && CurrentLevelNumber >= LevelCount)
            return false;

        CurrentLevelNumber++;
        return true;
    }

    public void EndRound()
    {
        IsRoundOver = true;
    }
}
