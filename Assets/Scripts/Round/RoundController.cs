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
    [Header("Шаблоны и сцена")]
    [SerializeField] private GameObject levelReference;
    [SerializeField] private Transform levelParent;
    [SerializeField] private bool startOnStart = true;

    [Header("Зависимости")]
    [SerializeField] private Pointer pointer;
    [SerializeField] private PlayerController player;

    [Header("Отсчёт перед раундом")]
    [Tooltip("Сколько секунд идёт отсчёт перед первым уровнем")]
    [SerializeField, Min(0f)] private float countdownDuration = 3f;

    private LevelController _currentLevel;
    private LevelFactory _levelFactory;
    private Coroutine _levelStartRoutine;
    private bool _roundActive;
    private RoundModel _model;

    public LevelController CurrentLevel => _currentLevel;
    public RoundModel Model => _model;
    public PlayerController Player => player;

    public event Action<LevelController> LevelStarted;
    public event Action LevelEnded;
    public event Action ShockOccurred;
    public event Action RoundStarted;

    public event Action RoundCountdownStarted;
    public event Action<RoundEndReason> RoundEnded;

    private void Awake()
    {
        _model = new RoundModel();
        HideLevelTemplates(_model.GuaranteedLevels);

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
        _model ??= new RoundModel();

        if (_roundActive)
            EndRound(RoundEndReason.Stopped);

        StopPendingLevelStart();
        CloseCurrentLevel();

        _roundActive = true;
        _model.Reset();
        _levelFactory = new LevelFactory(
            levelReference,
            levelParent,
            _model.GuaranteedLevels,
            _model.Generation);

        Debug.Log("[Round] Раунд запущен");
        RoundCountdownStarted?.Invoke();

        StartCountdown();
    }

    // Ждёт окончания отсчёта, затем запускает геймплей раунда.
    private void StartCountdown()
    {
        if (countdownDuration <= 0f)
        {
            BeginRoundGameplay();
            return;
        }

        StopPendingLevelStart();
        _levelStartRoutine = StartCoroutine(BeginRoundAfterCountdown(countdownDuration));
    }

    private IEnumerator BeginRoundAfterCountdown(float delay)
    {
        yield return new WaitForSeconds(delay);
        _levelStartRoutine = null;

        if (!_roundActive || _model == null || _model.IsRoundOver)
            yield break;

        BeginRoundGameplay();
    }

    private void BeginRoundGameplay()
    {
        if (!_roundActive || _model == null || _model.IsRoundOver)
            return;

        RoundStarted?.Invoke();

        // перед первым уровнем раунда возвращаем курсор в безопасную позицию,
        // как это делается между уровнями
        WarpCursor();
        OpenLevel(_model.CurrentLevelNumber);
    }

    // Загружает конфиг в новую модель. Во время активного раунда конфиг не меняется,
    // чтобы уже созданные уровни продолжали использовать согласованные настройки.
    public void LoadConfig(RoundConfig config)
    {
        if (_roundActive)
        {
            Debug.LogWarning("[Round] Нельзя сменить конфиг во время активного раунда.", this);
            return;
        }

        _model = new RoundModel(config);
        HideLevelTemplates(_model.GuaranteedLevels);
    }

    public void StartRound(RoundConfig config)
    {
        if (_roundActive)
            EndRound(RoundEndReason.Stopped);

        LoadConfig(config);
        StartRound();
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

        if (!_model.TryAdvanceLevel())
        {
            EndRound(RoundEndReason.Completed);
            return;
        }

        CloseCurrentLevel();
        WarpCursor();
        StartLevelWithDelay(_model.CurrentLevelNumber);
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
        if (!_roundActive || _model == null || _model.IsRoundOver)
            return;

        EndRound(RoundEndReason.EnergyDepleted);
    }

    private bool CanReactToLevelResult()
    {
        return _roundActive && _model != null && !_model.IsRoundOver;
    }

    private void EndRound(RoundEndReason reason)
    {
        if (!_roundActive || _model == null || _model.IsRoundOver)
            return;

        _roundActive = false;
        _model.EndRound();

        StopPendingLevelStart();
        CloseCurrentLevel();

        if (player != null)
        {
            player.CommitRoundScore();

            // Любое неуспешное завершение раунда расходует попытку до того,
            // как GameLoopController проверит условие GameOver.
            if (IsLoss(reason))
                player.SpendAttempt();
        }

        Debug.Log($"[Round] Раунд завершён ({reason})");
        RoundEnded?.Invoke(reason);
    }

    private static bool IsLoss(RoundEndReason reason)
    {
        return reason != RoundEndReason.Completed && reason != RoundEndReason.Stopped;
    }

    private void StartLevelWithDelay(int levelNumber)
    {
        StopPendingLevelStart();

        float delay = _model != null ? _model.Interval : 0f;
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

        if (!_roundActive || _model == null || _model.IsRoundOver)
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

    private void HideLevelTemplates(IReadOnlyList<GuaranteedLevel> guaranteedLevels)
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
