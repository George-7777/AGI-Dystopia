using System;
using System.Collections.Generic;
using UnityEngine;

// Гарантированное или запрещённое событие для конкретного раунда внутри цикла.
// Всё, что не задано здесь, генерируется по шансам из GameLoopDefinition.
[Serializable]
public sealed class GameLoopRoundOverride
{
    [Min(1)] public int roundNumber = 1;

    [Header("Видео")]
    public bool forceVideo;
    public bool suppressVideo;

    [Header("Магазин")]
    public bool forceShop;
    public bool suppressShop;
}

// Один цикл игры: сколько раундов, что происходит между ними и куда переходить дальше.
[Serializable]
public sealed class GameLoopDefinition
{
    [Header("Название")]
    public string name = "Цикл";

    [Header("Раунды")]
    [Min(1)] public int roundCount = 1;

    [Header("Магазин между раундами")]
    public bool shopEnabled = true;
    [Range(0f, 1f)] public float shopChance = 0.5f;
    [Min(0)] public int minRoundsBetweenShops = 1;

    [Header("Видео между раундами")]
    [Range(0f, 1f)] public float videoChance;

    [Header("Переход после цикла")]
    [Tooltip("-1 — следующий цикл по списку, -2 — завершить игру (GameSuccess). " +
             "Любой другой индекс — сюжетное ответвление на конкретный цикл.")]
    public int nextLoopIndex = GameLoopModel.NextLoop;

    [Header("Переопределения по раундам")]
    public List<GameLoopRoundOverride> roundOverrides = new();

    public int RoundCount => Mathf.Max(1, roundCount);

    public GameLoopRoundOverride FindOverride(int roundNumber)
    {
        if (roundOverrides == null)
            return null;

        for (int i = 0; i < roundOverrides.Count; i++)
        {
            GameLoopRoundOverride entry = roundOverrides[i];
            if (entry != null && entry.roundNumber == roundNumber)
                return entry;
        }

        return null;
    }
}

// Модель прохождения списка циклов. Не знает о сцене — только данные и переходы.
[Serializable]
public sealed class GameLoopModel
{
    public const int NextLoop = -1;
    public const int EndGame = -2;

    [SerializeField] private List<GameLoopDefinition> loops = new();

    private int _loopIndex = -1;
    private int _roundNumber;
    private bool _finished;

    public IReadOnlyList<GameLoopDefinition> Loops => loops;
    public GameLoopDefinition Current =>
        _loopIndex >= 0 && loops != null && _loopIndex < loops.Count ? loops[_loopIndex] : null;

    public int CurrentLoopIndex => _loopIndex;
    public int CurrentRoundNumber => _roundNumber;
    public int LoopCount => loops?.Count ?? 0;
    public bool IsRunning => !_finished && Current != null;
    public bool IsFinished => _finished;

    public void Reset()
    {
        _loopIndex = -1;
        _roundNumber = 0;
        _finished = false;
    }

    // Начинает прохождение с первого цикла.
    public bool Begin()
    {
        Reset();
        return BeginLoop(0);
    }

    // Принудительно начинает указанный цикл с первого раунда.
    public bool BeginLoop(int index)
    {
        if (loops == null || index < 0 || index >= loops.Count)
        {
            _finished = true;
            return false;
        }

        _loopIndex = index;
        _roundNumber = 1;
        _finished = false;
        return true;
    }

    // Переход к следующему раунду внутри текущего цикла.
    // false — раунды цикла закончились.
    public bool AdvanceRound()
    {
        GameLoopDefinition loop = Current;
        if (loop == null || _roundNumber >= loop.RoundCount)
            return false;

        _roundNumber++;
        return true;
    }

    // Есть ли ещё хотя бы один раунд (в текущем цикле или в следующем).
    // Не меняет состояние модели.
    public bool HasNextRound()
    {
        GameLoopDefinition loop = Current;
        if (loop == null)
            return false;

        if (_roundNumber < loop.RoundCount)
            return true;

        int target = ResolveNextLoopIndex(loop);
        return loops != null && target >= 0 && target < loops.Count;
    }

    // Переход к следующему циклу по правилу nextLoopIndex.
    // false — циклов больше нет, игра завершена.
    public bool AdvanceLoop()
    {
        GameLoopDefinition loop = Current;
        if (loop == null)
        {
            _finished = true;
            return false;
        }

        int target = ResolveNextLoopIndex(loop);
        if (loops == null || target < 0 || target >= loops.Count)
        {
            _loopIndex = -1;
            _roundNumber = 0;
            _finished = true;
            return false;
        }

        _loopIndex = target;
        _roundNumber = 1;
        return true;
    }

    // Индекс цикла, в который ведёт текущий цикл. -1 — игру пора завершать.
    private int ResolveNextLoopIndex(GameLoopDefinition loop)
    {
        return loop.nextLoopIndex switch
        {
            NextLoop => _loopIndex + 1,
            EndGame => -1,
            _ => loop.nextLoopIndex
        };
    }
}
