using System;
using System.Collections;
using UnityEngine;

// Единая точка смены состояний игры. RoundController и ShopController
// не знают друг о друге — переходами управляет только этот контроллер.
//
// Успех:  магазин (опц.) -> видео (опц.) -> следующий раунд/цикл -> ... -> GameSuccess
// Проигрыш: IntermissionStep проигрыша -> повтор раунда (или GameOver, если попытки кончились)
public sealed class GameLoopController : MonoBehaviour
{
    [Header("Модель циклов")]
    [SerializeField] private GameLoopModel model = new();

    [Header("Зависимости")]
    [SerializeField] private RoundController roundController;
    [SerializeField] private ShopController shopController;
    [SerializeField] private PlayerController player;

    [Header("Антракты")]
    [SerializeField] private IntermissionStep videoStep;
    [Tooltip("Шаг, который проигрывается после проигранного раунда. Получает номер проигрыша по счёту.")]
    [SerializeField] private IntermissionStep lossStep;

    [Header("Запуск")]
    [SerializeField] private bool startOnStart = true;

    private int _lossNumber;
    private int _lastShopLoop = -1;
    private int _lastShopRound;
    private bool _running;
    private Coroutine _intermission;

    public GameLoopModel Model => model;
    public bool IsRunning => _running;
    public int LossNumber => _lossNumber;
    public int RoundNumber => model != null ? model.CurrentRoundNumber : 0;
    public GameLoopDefinition CurrentLoop => model != null ? model.Current : null;

    // Игра закончилась победой/поражением. Дальше подхватит кат-сцена.
    public event Action GameSuccess;
    public event Action GameOver;

    private void Awake()
    {
        ResolveDependencies();
    }

    private void OnEnable()
    {
        if (roundController != null)
            roundController.RoundEnded += OnRoundEnded;
    }

    private void OnDisable()
    {
        if (roundController != null)
            roundController.RoundEnded -= OnRoundEnded;

        StopIntermission();
        shopController?.Close();
    }

    private void Start()
    {
        if (startOnStart)
            StartLoop();
    }

    public void StartLoop()
    {
        if (_running)
            return;

        model ??= new GameLoopModel();

        if (roundController == null)
        {
            Debug.LogError("[Loop] Не найден RoundController.", this);
            return;
        }

        if (!model.Begin())
        {
            Debug.LogError("[Loop] В GameLoopModel нет ни одного цикла.", this);
            return;
        }

        _running = true;
        _lossNumber = 0;
        _lastShopLoop = -1;
        _lastShopRound = 0;

        StartCurrentRound();
    }

    public void StopLoop()
    {
        if (!_running)
            return;

        _running = false;
        StopIntermission();
        shopController?.Close();
        roundController?.StopRound();
    }

    private void StartCurrentRound()
    {
        if (!_running || model == null)
            return;

        GameLoopDefinition loop = model.Current;
        if (loop == null)
        {
            Finish(true);
            return;
        }

        Debug.Log($"[Loop] Цикл {model.CurrentLoopIndex + 1}/{model.LoopCount} «{loop.name}», " +
                  $"раунд {model.CurrentRoundNumber}/{loop.RoundCount}");

        roundController.StartRound();
    }

    private void OnRoundEnded(RoundEndReason reason)
    {
        if (!_running || reason == RoundEndReason.Stopped)
            return;

        // Предыдущий антракт уже неактуален (например, раунд остановили принудительно).
        StopIntermission();

        _intermission = reason == RoundEndReason.Completed
            ? StartCoroutine(SuccessRoutine())
            : StartCoroutine(LossRoutine(reason));
    }

    private IEnumerator SuccessRoutine()
    {
        // Магазин и видео имеют смысл только перед следующим раундом.
        if (model.HasNextRound())
        {
            yield return PlayShopIfNeeded();
            yield return PlayVideoIfNeeded();
        }

        _intermission = null;

        if (!model.HasNextRound() || !AdvanceAfterSuccess())
        {
            Finish(true);
            yield break;
        }

        StartCurrentRound();
    }

    private IEnumerator LossRoutine(RoundEndReason reason)
    {
        _lossNumber++;
        int attemptsLeft = GetAttemptsLeft();

        Debug.Log($"[Loop] Проигрыш #{_lossNumber} ({reason}). Осталось попыток: {attemptsLeft}");

        // Антракт проигрыша получает номер проигрыша по счёту.
        yield return PlayLossStep(_lossNumber);

        // Гарантируем хотя бы один кадр перед сменой состояния, даже без шага проигрыша.
        yield return null;

        _intermission = null;

        // Попытки закончились — дальше сцену подхватывает GameOver (кат-сцена).
        if (attemptsLeft <= 0)
        {
            Finish(false);
            yield break;
        }

        StartCurrentRound();
    }

    private bool AdvanceAfterSuccess()
    {
        if (model == null)
            return false;

        if (model.AdvanceRound())
            return true;

        return model.AdvanceLoop();
    }

    private IEnumerator PlayLossStep(int lossNumber)
    {
        if (lossStep == null || !lossStep.IsAvailable)
            yield break;

        IntermissionContext context = new(
            IntermissionKind.Loss,
            model.CurrentLoopIndex,
            model.CurrentRoundNumber,
            lossNumber);

        IEnumerator routine = lossStep.Play(context);
        if (routine != null)
            yield return routine;
    }

    private IEnumerator PlayVideoIfNeeded()
    {
        if (!ShouldPlayVideo())
            yield break;

        IntermissionContext context = new(
            IntermissionKind.Video,
            model.CurrentLoopIndex,
            model.CurrentRoundNumber);

        IEnumerator routine = videoStep.Play(context);
        if (routine != null)
            yield return routine;
    }

    private IEnumerator PlayShopIfNeeded()
    {
        if (!ShouldOpenShop())
            yield break;

        _lastShopLoop = model.CurrentLoopIndex;
        _lastShopRound = model.CurrentRoundNumber;

        bool closed = false;
        void OnClosed() => closed = true;

        shopController.Closed += OnClosed;
        shopController.Open();

        while (!closed)
            yield return null;

        shopController.Closed -= OnClosed;
    }

    private bool ShouldPlayVideo()
    {
        GameLoopDefinition loop = model?.Current;
        if (loop == null || videoStep == null || !videoStep.IsAvailable)
            return false;

        GameLoopRoundOverride entry = loop.FindOverride(model.CurrentRoundNumber);
        if (entry != null && entry.suppressVideo)
            return false;

        if (entry != null && entry.forceVideo)
            return true;

        return loop.videoChance > 0f && UnityEngine.Random.value < loop.videoChance;
    }

    private bool ShouldOpenShop()
    {
        GameLoopDefinition loop = model?.Current;
        if (loop == null || !loop.shopEnabled || shopController == null)
            return false;

        GameLoopRoundOverride entry = loop.FindOverride(model.CurrentRoundNumber);
        if (entry != null && entry.suppressShop)
            return false;

        if (entry != null && entry.forceShop)
            return true;

        if (loop.minRoundsBetweenShops > 0 &&
            _lastShopLoop == model.CurrentLoopIndex &&
            _lastShopRound > 0 &&
            model.CurrentRoundNumber - _lastShopRound <= loop.minRoundsBetweenShops)
            return false;

        return UnityEngine.Random.value < loop.shopChance;
    }

    private int GetAttemptsLeft()
    {
        if (player == null)
            player = FindFirstObjectByType<PlayerController>();

        return player != null && player.Model != null ? player.Model.Attempts.Current : 0;
    }

    private void Finish(bool success)
    {
        _running = false;
        shopController?.Close();
        roundController?.StopRound();

        if (success)
        {
            Debug.Log("[Loop] Все циклы пройдены — GameSuccess");
            GameSuccess?.Invoke();
        }
        else
        {
            Debug.Log("[Loop] Попытки закончились — GameOver");
            GameOver?.Invoke();
        }
    }

    private void StopIntermission()
    {
        if (_intermission == null)
            return;

        StopCoroutine(_intermission);
        _intermission = null;
    }

    private void ResolveDependencies()
    {
        if (roundController == null)
            roundController = FindFirstObjectByType<RoundController>();

        if (shopController == null)
            shopController = FindFirstObjectByType<ShopController>();

        if (player == null)
            player = FindFirstObjectByType<PlayerController>();
    }
}
