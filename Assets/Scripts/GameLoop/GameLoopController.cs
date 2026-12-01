using System;
using System.Collections;
using UnityEngine;

// Единая точка смены состояний игры. RoundController и ShopController
// не знают друг о друге - переходами управляет только этот контроллер.
//
// Успех: магазин (опц.) -> видео (опц.) -> следующий цикл с одним раундом.
// Проигрыш: IntermissionStep проигрыша -> повтор того же раунда.
// Последняя попытка и последний успешный раунд сразу завершают игру событием.
public sealed class GameLoopController : MonoBehaviour
{
    [Header("Конфигурация циклов")]
    [SerializeField] private GameLoopConfig config;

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
    [Tooltip("Начальная кат-сцена: «открытие глаз» + стартовый монолог перед первым циклом. Пусто — старт сразу.")]
    [SerializeField] private IntroCutscene introCutscene;

    private int _lossNumber;
    private bool _running;
    private bool _waitingForShop;
    private bool _shopClosed;
    private Coroutine _intermission;
    private GameLoopModel _model;

    public GameLoopModel Model => _model;
    public bool IsRunning => _running;
    public int LossNumber => _lossNumber;
    public int RoundNumber => _model != null ? _model.CurrentRoundNumber : 0;
    public GameLoopDefinition CurrentLoop => _model != null ? _model.Current : null;

    // Игра закончилась победой/поражением. Дальше подхватит кат-сцена.
    public event Action GameSuccess;
    public event Action GameOver;

    private void Awake()
    {
        _model = new GameLoopModel(config);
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

        if (_running)
        {
            StopLoop();
        }
        else
        {
            StopIntermission();
            shopController?.Close();
        }
    }

    private void Start()
    {
        if (!startOnStart)
            return;

        // с начальной кат-сценой игра стартует только после неё
        if (introCutscene != null && introCutscene.gameObject.activeInHierarchy)
            introCutscene.PlayIntro(StartLoop);
        else
            StartLoop();
    }

    public void StartLoop()
    {
        if (_running)
            return;

        _model ??= new GameLoopModel(config);

        if (roundController == null)
        {
            Debug.LogError("[Loop] Не найден RoundController.", this);
            return;
        }

        if (!_model.Begin())
        {
            Debug.LogError("[Loop] В GameLoopConfig нет ни одного цикла или конфиг не назначен.", this);
            return;
        }

        _running = true;
        _lossNumber = 0;

        StartCurrentRound();
    }

    public void StopLoop()
    {
        if (!_running)
            return;

        _running = false;
        _model?.Finish();
        StopIntermission();
        shopController?.Close();
        roundController?.StopRound();
        player?.StopEnergyDrain();
    }

    private void StartCurrentRound()
    {
        if (!_running || _model == null)
            return;

        GameLoopDefinition loop = _model.Current;
        if (loop == null)
        {
            Finish(true);
            return;
        }

        Debug.Log($"[Loop] Цикл {_model.CurrentLoopIndex + 1}/{_model.LoopCount} «{loop.name}», " +
                  $"раунд {_model.CurrentRoundNumber}");

        // В каждом цикле ровно один раунд. При повторе после проигрыша
        // новая модель создаётся из того же конфига текущего цикла.
        roundController.StartRound(_model.CurrentRoundConfig);
    }

    private void OnRoundEnded(RoundEndReason reason)
    {
        if (!_running || reason == RoundEndReason.Stopped)
            return;

        // Предыдущий антракт уже неактуален (например, раунд остановили принудительно).
        StopIntermission();

        if (reason == RoundEndReason.Completed)
        {
            // После последнего успешного раунда не запускаем ни магазин, ни видео.
            if (!_model.HasNextLoop())
            {
                Finish(true);
                return;
            }

            _intermission = StartCoroutine(SuccessRoutine());
            return;
        }

        _lossNumber++;
        int attemptsLeft = GetAttemptsLeft();
        Debug.Log($"[Loop] Проигрыш #{_lossNumber} ({reason}). Осталось попыток: {attemptsLeft}");

        // Последняя попытка завершает игру сразу, без loss-интермиссии и повтора.
        if (attemptsLeft <= 0)
        {
            Finish(false);
            return;
        }

        _intermission = StartCoroutine(LossRoutine(_lossNumber));
    }

    private IEnumerator SuccessRoutine()
    {
        // Подробный порядок успешного цикла: видео, затем магазин.
        yield return PlayVideoIfNeeded();
        yield return PlayShopIfNeeded();

        _intermission = null;

        if (!_running)
            yield break;

        if (!_model.AdvanceLoop())
        {
            Finish(true);
            yield break;
        }

        StartCurrentRound();
    }

    private IEnumerator LossRoutine(int lossNumber)
    {
        // Антракт проигрыша получает номер проигрыша по счёту.
        yield return PlayLossStep(lossNumber);

        // Гарантируем хотя бы один кадр перед сменой состояния, даже без шага проигрыша.
        yield return null;

        _intermission = null;

        if (!_running)
            yield break;

        StartCurrentRound();
    }

    private IEnumerator PlayLossStep(int lossNumber)
    {
        if (lossStep == null || !lossStep.IsAvailable)
            yield break;

        IntermissionContext context = new(
            IntermissionKind.Loss,
            _model.CurrentLoopIndex,
            _model.CurrentRoundNumber,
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
            _model.CurrentLoopIndex,
            _model.CurrentRoundNumber);

        IEnumerator routine = videoStep.Play(context);
        if (routine != null)
            yield return routine;
    }

    private IEnumerator PlayShopIfNeeded()
    {
        if (!ShouldOpenShop())
            yield break;

        StartWaitingForShop();
        shopController.Open(_model.CurrentShopConfig);

        while (_running && !_shopClosed)
            yield return null;

        StopWaitingForShop();
    }

    private bool ShouldPlayVideo()
    {
        GameLoopDefinition loop = _model?.Current;
        if (loop == null || videoStep == null || !videoStep.IsAvailable)
            return false;

        return loop.videoChance > 0f && UnityEngine.Random.value < loop.videoChance;
    }

    private bool ShouldOpenShop()
    {
        GameLoopDefinition loop = _model?.Current;
        if (loop == null || !loop.shopEnabled || shopController == null || !shopController.isActiveAndEnabled)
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
        if (!_running)
            return;

        _running = false;
        // останавливаем текущий антракт (если финал пришёл посреди монолога),
        // иначе «зомби»-антракт спрячет текст финальной кат-сцены
        StopIntermission();
        _model?.Finish();
        StopWaitingForShop();
        shopController?.Close();
        roundController?.StopRound();
        player?.StopEnergyDrain();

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
        StopWaitingForShop();

        if (_intermission == null)
            return;

        StopCoroutine(_intermission);
        _intermission = null;
    }

    private void StartWaitingForShop()
    {
        StopWaitingForShop();
        _shopClosed = false;
        _waitingForShop = true;
        shopController.Closed += OnShopClosed;
    }

    private void StopWaitingForShop()
    {
        if (!_waitingForShop)
            return;

        if (shopController != null)
            shopController.Closed -= OnShopClosed;

        _waitingForShop = false;
    }

    private void OnShopClosed()
    {
        _shopClosed = true;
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
