using System;
using System.Collections.Generic;
using UnityEngine;

public enum LevelTickResult
{
    None,
    TimedOut
}

public enum LevelHoverResult
{
    Ignored,
    Matched,
    Mismatched
}

// Состояние одного уровня: условия, таймер и однократное разрешение наведения.
[Serializable]
public sealed class LevelModel
{
    [SerializeField] private List<Condition> conditions = new();
    [SerializeField] private string customConditionText = string.Empty;
    [SerializeField, Min(0f)] private float duration = 10f;

    private float _timeLeft;

    public IReadOnlyList<Condition> Conditions => conditions;
    public string CustomConditionText => customConditionText;
    public float Duration => duration;
    public float TimeLeft => _timeLeft;
    public bool IsTimerRunning { get; private set; }
    public bool IsResolved { get; private set; }

    public float RemainingFraction =>
        duration <= 0f ? 0f : Mathf.Clamp01(_timeLeft / duration);

    public void Configure(IEnumerable<Condition> levelConditions, float levelDuration)
    {
        conditions = new List<Condition>(levelConditions ?? System.Array.Empty<Condition>());
        duration = Mathf.Max(0f, levelDuration);
        _timeLeft = duration;
        IsTimerRunning = false;
        IsResolved = false;
    }

    public void StartTimer()
    {
        if (IsResolved)
            return;

        _timeLeft = duration;
        IsTimerRunning = true;
    }

    public LevelTickResult Tick(float deltaTime)
    {
        if (!IsTimerRunning || IsResolved || deltaTime <= 0f)
            return LevelTickResult.None;

        _timeLeft -= deltaTime;
        if (_timeLeft > 0f)
            return LevelTickResult.None;

        _timeLeft = 0f;
        IsTimerRunning = false;
        IsResolved = true;
        return LevelTickResult.TimedOut;
    }

    public LevelHoverResult HandleHover(FigureModel figure)
    {
        if (figure == null || IsResolved || !IsTimerRunning)
            return LevelHoverResult.Ignored;

        IsResolved = true;
        IsTimerRunning = false;
        return MatchesAny(figure) ? LevelHoverResult.Matched : LevelHoverResult.Mismatched;
    }

    public bool MatchesAny(FigureModel figure)
    {
        if (figure == null || conditions == null)
            return false;

        for (int i = 0; i < conditions.Count; i++)
        {
            Condition condition = conditions[i];
            if (condition != null && condition.Matches(figure))
                return true;
        }

        return false;
    }
}
