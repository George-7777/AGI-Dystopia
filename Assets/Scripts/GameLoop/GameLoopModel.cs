using System;
using System.Collections.Generic;
using UnityEngine;

public enum TypeChangeLoop
{
    NextRound,
    GameSuccess,
    SpecialSection
}

// обычный игровой цикл: один раунд и опциональные шаги после его успеха
[Serializable]
public sealed class GameLoopDefinition
{
    [Header("Название")]
    public string name = "Цикл";

    [Header("Раунд")]
    [Tooltip("Из этого конфига создаётся модель единственного раунда цикла.")]
    public RoundConfig roundConfig = new();

    [Header("Магазин после успеха")]
    public bool shopEnabled = true;
    [Range(0f, 1f)] public float shopChance = 0.5f;
    [Tooltip("Из этого конфига случайно генерируется модель магазина.")]
    public ShopGenerationSettings shopConfig = new();

    [Header("Видео после магазина")]
    [Range(0f, 1f)] public float videoChance;

    [Header("Переход после цикла")]
    public TypeChangeLoop typeChangeLoop = TypeChangeLoop.NextRound;
    public int customNextLoopIndex = -1;
    // TODO: после 2 этапа НТО РКИ можно сделать кастомный редактор сюжетных ответвлений

    public RoundConfig RoundConfig => roundConfig ??= new RoundConfig();
    public ShopGenerationSettings ShopConfig => shopConfig ??= new ShopGenerationSettings();
}

// модель прохождения списка циклов
[Serializable]
public sealed class GameLoopModel
{

    private static readonly IReadOnlyList<GameLoopDefinition> EmptyLoops =
        Array.Empty<GameLoopDefinition>();

    private readonly GameLoopConfig _config;

    private int _loopIndex = -1;
    private int _roundNumber;
    private bool _finished;

    public GameLoopModel() : this(null)
    {
    }

    public GameLoopModel(GameLoopConfig config)
    {
        _config = config;
    }

    public GameLoopConfig Config => _config;
    public IReadOnlyList<GameLoopDefinition> Loops => _config != null ? _config.Loops : EmptyLoops;
    public GameLoopDefinition Current =>
        _loopIndex >= 0 && _loopIndex < Loops.Count ? Loops[_loopIndex] : null;

    public int CurrentLoopIndex => _loopIndex;
    public int CurrentRoundNumber => _roundNumber;
    public int LoopCount => Loops.Count;
    public bool IsRunning => !_finished && Current != null;
    public bool IsFinished => _finished;
    public RoundConfig CurrentRoundConfig => Current?.RoundConfig;
    public ShopGenerationSettings CurrentShopConfig => Current?.ShopConfig;

    public void Reset()
    {
        _loopIndex = -1;
        _roundNumber = 0;
        _finished = false;
    }

    public void Finish()
    {
        _finished = true;
    }

    // Начинает прохождение с первого цикла.
    public bool Begin()
    {
        Reset();
        return BeginLoop(0);
    }

    // Принудительно начинает указанный цикл. Один цикл всегда содержит один раунд.
    public bool BeginLoop(int index)
    {
        if (index < 0 || index >= Loops.Count)
        {
            _finished = true;
            return false;
        }

        _loopIndex = index;
        _roundNumber = 1;
        _finished = false;
        return true;
    }

    // Есть ли следующий цикл, а значит и следующий раунд.
    // Не меняет состояние модели.
    public bool HasNextLoop()
    {
        GameLoopDefinition loop = Current;
        if (loop == null)
            return false;

        int target = ResolveNextLoopIndex(loop);
        return target >= 0 && target < Loops.Count;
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
        if (target < 0 || target >= Loops.Count)
        {
            _loopIndex = -1;
            _roundNumber = 0;
            _finished = true;
            return false;
        }

        _loopIndex = target;
        _roundNumber++;
        return true;
    }

    // индекс цикла, в который ведёт текущий цикл. -1 => конец игры
    private int ResolveNextLoopIndex(GameLoopDefinition loop)
    {
        return loop.typeChangeLoop switch
        {
            TypeChangeLoop.NextRound => _loopIndex + 1,
            TypeChangeLoop.GameSuccess => -1,
            TypeChangeLoop.SpecialSection => loop.customNextLoopIndex,
            _ => -1
        };
    }
}
