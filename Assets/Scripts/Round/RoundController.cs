using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum RoundEndReason
{
    Completed,
    Mistake,
    TimeExpired,
    EnergyDepleted,
    LevelSpawnFailed,
    Stopped
}

public sealed class RoundController : MonoBehaviour
{
    [SerializeField] private RoundModel model = new();
    [SerializeField] private List<GuaranteedLevel> guaranteedLevels = new();

    [Header("Шаблоны и сцена")]
    [SerializeField] private GameObject levelReference;
    [SerializeField] private Transform levelParent;
    [SerializeField] private bool startOnStart = true;

    [Header("Зависимости")]
    [SerializeField] private Pointer pointer;
    [SerializeField] private PlayerController player;

    private LevelController _currentLevel;
    private LevelFactory _levelFactory;
    private Coroutine _levelStartRoutine;
    private bool _roundActive;

    public LevelController CurrentLevel => _currentLevel;
    public RoundModel Model => model;
    public PlayerController Player => player;

    public event Action<LevelController> LevelStarted;
    public event Action LevelEnded;
    public event Action ShockOccurred;
    public event Action RoundStarted;
    public event Action<RoundEndReason> RoundEnded;

    private void Awake()
    {
        HideLevelTemplates();

        model ??= new RoundModel();
        ResolveDependencies();

        if (player != null)
            player.EnergyOut += OnEnergyOut;
        else
            Debug.LogWarning("[Round] На сцене не найден PlayerController");
    }

    private void OnDestroy()
    {
        if (player != null)
            player.EnergyOut -= OnEnergyOut;

        StopPendingLevelStart();
    }

    private void Start()
    {
        if (startOnStart)
            StartRound();
    }

    public void StartRound()
    {
        if (model == null)
        {
            Debug.LogError("[Round] Не назначена RoundModel");
            return;
        }

        if (_roundActive)
            EndRound(RoundEndReason.Stopped);

        StopPendingLevelStart();
        CloseCurrentLevel();

        _roundActive = true;
        model.Reset();
        _levelFactory = new LevelFactory(levelReference, levelParent, guaranteedLevels, model.Generation);

        Debug.Log("[Round] Раунд запущен");
        RoundStarted?.Invoke();
        OpenLevel(model.CurrentLevelNumber);
    }

    public void StopRound()
    {
        EndRound(RoundEndReason.Stopped);
    }

    private void OpenLevel(int levelNumber)
    {
        LevelController level = _levelFactory?.Spawn(levelNumber);
        if (level == null)
        {
            EndRound(RoundEndReason.LevelSpawnFailed);
            return;
        }

        _currentLevel = level;
        level.FigureMatched += OnFigureMatched;
        level.FigureMismatched += OnFigureMismatched;
        level.TimeExpired += OnTimeExpired;

        Debug.Log($"[Round] Уровень {levelNumber} запущен");
        LevelStarted?.Invoke(level);
    }

    private void OnFigureMatched(FigureModel figure)
    {
        if (!CanReactToLevelResult() || _currentLevel == null)
            return;

        player?.AddLevelReward(_currentLevel.Model.RemainingFraction);

        if (!model.TryAdvanceLevel())
        {
            EndRound(RoundEndReason.Completed);
            return;
        }

        CloseCurrentLevel();
        WarpCursor();
        StartLevelWithDelay(model.CurrentLevelNumber);
    }

    private void OnFigureMismatched(FigureModel figure)
    {
        if (!CanReactToLevelResult())
            return;

        ShockOccurred?.Invoke();
        EndRound(RoundEndReason.Mistake);
    }

    private void OnTimeExpired()
    {
        if (!CanReactToLevelResult())
            return;

        ShockOccurred?.Invoke();
        EndRound(RoundEndReason.TimeExpired);
    }

    private void OnEnergyOut()
    {
        if (!_roundActive || model == null || model.IsRoundOver)
            return;

        EndRound(RoundEndReason.EnergyDepleted);
    }

    private bool CanReactToLevelResult()
    {
        return _roundActive && model != null && !model.IsRoundOver;
    }

    private void EndRound(RoundEndReason reason)
    {
        if (!_roundActive || model == null || model.IsRoundOver)
            return;

        _roundActive = false;
        model.EndRound();

        StopPendingLevelStart();
        CloseCurrentLevel();

        if (player != null)
        {
            player.CommitRoundScore();

            if (reason == RoundEndReason.Mistake || reason == RoundEndReason.TimeExpired)
                player.SpendAttempt();
        }

        Debug.Log($"[Round] Раунд завершён ({reason})");
        RoundEnded?.Invoke(reason);
    }

    private void StartLevelWithDelay(int levelNumber)
    {
        StopPendingLevelStart();

        float delay = model != null ? model.Interval : 0f;
        if (delay <= 0f)
        {
            OpenLevel(levelNumber);
            return;
        }

        _levelStartRoutine = StartCoroutine(OpenLevelAfterDelay(levelNumber, delay));
    }

    private IEnumerator OpenLevelAfterDelay(int levelNumber, float delay)
    {
        yield return new WaitForSeconds(delay);
        _levelStartRoutine = null;

        if (!_roundActive || model == null || model.IsRoundOver)
            yield break;

        OpenLevel(levelNumber);
    }

    private void StopPendingLevelStart()
    {
        if (_levelStartRoutine == null)
            return;

        StopCoroutine(_levelStartRoutine);
        _levelStartRoutine = null;
    }

    private void CloseCurrentLevel()
    {
        if (_currentLevel == null)
            return;

        _currentLevel.FigureMatched -= OnFigureMatched;
        _currentLevel.FigureMismatched -= OnFigureMismatched;
        _currentLevel.TimeExpired -= OnTimeExpired;

        _currentLevel.ClearLevel();
        Destroy(_currentLevel.gameObject);
        _currentLevel = null;

        LevelEnded?.Invoke();
    }

    private void WarpCursor()
    {
        if (pointer == null)
            pointer = FindFirstObjectByType<Pointer>();

        pointer?.WarpToResetPosition();
    }

    private void ResolveDependencies()
    {
        if (pointer == null)
            pointer = FindFirstObjectByType<Pointer>();

        if (player == null)
            player = FindFirstObjectByType<PlayerController>();
    }

    private void HideLevelTemplates()
    {
        if (levelReference != null && levelReference.scene.IsValid())
            levelReference.SetActive(false);

        if (guaranteedLevels == null)
            return;

        for (int i = 0; i < guaranteedLevels.Count; i++)
        {
            GameObject levelObject = guaranteedLevels[i]?.level != null
                ? guaranteedLevels[i].level.gameObject
                : null;

            if (levelObject != null && levelObject.scene.IsValid())
                levelObject.SetActive(false);
        }
    }
}
