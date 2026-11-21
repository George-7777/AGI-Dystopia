using System;
using System.Collections;
using UnityEngine;

public class RoundController : MonoBehaviour
{
    [SerializeField] private RoundModel model = new();
    [SerializeField] private GameObject levelReference;
    [SerializeField] private Transform levelParent;
    [SerializeField] private bool startOnStart = true;
    [SerializeField] private Pointer pointer; // курсор для телепорта после смены уровня
    [SerializeField] private PlayerController player; // отдельная сущность игрока, живёт вне раунда

    private LevelController _currentLevel;
    private bool _energyOutHandled;
    private Coroutine _levelStartRoutine; // отложенный запуск следующего уровня (перерыв interval)

    public LevelController currentLevel => _currentLevel;
    public RoundModel Model => model;
    public PlayerController Player => player;

    public event Action<LevelController> levelStarted;
    public event Action levelChanging;
    public event Action levelFailed; // игрок навёл курсор не на ту фигуру
    public event Action shockOccurred; // удар током (ошибка или истечение времени)

    private void Awake()
    {
        // Шаблоны уровней из сцены не должны быть активны/видны.
        if (levelReference != null && levelReference.scene.IsValid())
            levelReference.SetActive(false);

        if (model != null && model.garantedLevels != null)
        {
            foreach (GarantedLevel garantedLevel in model.garantedLevels)
            {
                if (garantedLevel != null && garantedLevel.level != null && garantedLevel.level.scene.IsValid())
                    garantedLevel.level.SetActive(false);
            }
        }

        if (model != null)
            model.nextLevel += StartLevelWithDelay;

        if (player == null)
            player = FindFirstObjectByType<PlayerController>();
        if (player == null)
            Debug.LogWarning("[Round] На сцене не найден PlayerController");
        else
            player.energyOut += OnEnergyOut;
    }

    private void OnDestroy()
    {
        if (model != null)
            model.nextLevel -= StartLevelWithDelay;
        if (player != null)
            player.energyOut -= OnEnergyOut;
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

        // Первый уровень раунда стартует сразу, без перерыва.
        StopPendingLevelStart();

        model.Reset();

        // Игрок — отдельная сущность: раунд только сообщает ему о начале.
        _energyOutHandled = false;
        if (player != null)
        {
            player.BeginRound();
            player.AddShake(model.shakeAmplitudeStep, model.shakeSpeedStep);
        }

        StartLevel(model.currentLevel);
    }

    // Вызов переводит раунд на следующий уровень.
    public void NextLevel()
    {
        if (model == null)
            return;

        model.NextLevel(); // запуск уровня уже подписан на перерыв interval
    }

    // Запускает уровень после перерыва interval — небольшой паузы перед появлением новых фигур.
    private void StartLevelWithDelay(int index)
    {
        levelChanging?.Invoke();
        float delay = model != null ? Mathf.Max(0f, model.interval) : 0f;

        StopPendingLevelStart();

        if (delay <= 0f)
        {
            StartLevel(index);
            return;
        }

        _levelStartRoutine = StartCoroutine(StartLevelDelayed(index, delay));
    }

    private IEnumerator StartLevelDelayed(int index, float delay)
    {
        ClearLevel();
        WarpCursor();
        yield return new WaitForSeconds(delay);
        _levelStartRoutine = null;

        // Раунд мог быть прерван, пока шёл перерыв.
        if (model == null || model.isRoundOver)
            yield break;

        StartLevel(index);
    }

    private void StopPendingLevelStart()
    {
        if (_levelStartRoutine != null)
        {
            StopCoroutine(_levelStartRoutine);
            _levelStartRoutine = null;
        }
    }

    public void StartLevel(int index)
    {
        LevelController newLevel = SpawnGarantedLevel(index);
        if (newLevel == null)
            newLevel = SpawnGeneratedLevel(index);

        if (newLevel == null)
        {
            Debug.LogError("[Round] Не удалось запустить уровень " + index);
            levelStarted?.Invoke(null);
            return;
        }

        _currentLevel = newLevel;

        if (newLevel.currentLevel != null)
        {
            newLevel.currentLevel.figureMatched += OnFigureMatched;
            newLevel.currentLevel.fail += OnLevelFail;
            newLevel.currentLevel.timeout += OnLevelTimeout;
        }

        Debug.Log("[Round] Уровень " + index + " запущен");
        levelStarted?.Invoke(_currentLevel);
    }

    // После смены уровня возвращаем курсор мыши вниз экрана, чтобы он случайно не навёлся на новую фигуру.
    private void WarpCursor()
    {
        if (pointer == null)
            pointer = FindFirstObjectByType<Pointer>();

        if (pointer != null)
            pointer.WarpToResetPosition();
    }

    // Игрок навёлся на подходящую фигуру — переходим к следующему уровню раунда.
    private void OnFigureMatched(FigureModel figureModel)
    {
        NextLevel();
    }

    // fail (наведение не на ту фигуру) — раунд завершается.
    // Перед этим энергия возвращается к максимуму, а скорость её снижения
    // увеличивается для следующего раунда (см. PlayerController.HandleFail).
    private void OnLevelFail(FigureModel figureModel)
    {
        if (model == null || model.isRoundOver)
            return;

        player?.HandleFail();
        levelFailed?.Invoke();
        shockOccurred?.Invoke();
        EndRound("fail");
    }

    private void OnLevelTimeout()
    {
        if (model == null || model.isRoundOver)
            return;

        // Истечение времени считается ударом током, но не ошибкой наведения:
        // энергия не восстанавливается и штраф за ошибку не увеличивается.
        player?.HandleShock();
        shockOccurred?.Invoke();
        EndRound("timeout");
    }

    // Энергия на нуле — раунд завершается.
    private void OnEnergyOut()
    {
        if (_energyOutHandled)
            return;

        _energyOutHandled = true;
        EndRound("energyOut");
    }

    private void EndRound(string reason)
    {
        if (model != null && model.isRoundOver)
            return;

        Debug.Log("[Round]: Раунд завершён (" + reason + ")");
        if (player != null)
            player.EndRound();
        StopPendingLevelStart();
        ClearLevel();
        if (model != null)
            model.EndRound();
    }

    private LevelController SpawnGarantedLevel(int index)
    {
        GarantedLevel garantedLevel = model.GetGarantedLevel(index);
        if (garantedLevel == null || garantedLevel.level == null)
            return null;

        LevelController controller = SpawnLevel(garantedLevel.level, index);
        if (controller != null)
            controller.StartLevel(); // гарантированные уровни уже настроены в инспекторе

        return controller;
    }

    private LevelController SpawnGeneratedLevel(int index)
    {
        if (levelReference == null)
        {
            Debug.LogError("[Round] Не назначен levelReference");
            return null;
        }

        LevelController controller = SpawnLevel(levelReference, index);
        if (controller == null)
            return null;

        controller.StartLevelWithGeneration(
            model.withColors,
            model.withForms,
            model.withAnd,
            model.withOr,
            model.countNotMax,
            model.GetAllowedForms(),
            model.GetAllowedColors(),
            model.timeMin,
            model.timeMax
        );

        return controller;
    }

    private LevelController SpawnLevel(GameObject reference, int index)
    {
        Transform parent = levelParent;
        if (parent == null)
            parent = reference.transform.parent;
        if (parent == null)
            parent = transform;

        GameObject levelObject = Instantiate(reference, parent);
        levelObject.name = reference.name + " (Level " + index + ")";
        levelObject.SetActive(true);

        LevelController controller = levelObject.GetComponent<LevelController>();
        if (controller == null)
        {
            Debug.LogError("[Round] У levelReference нет LevelController: " + reference.name);
            Destroy(levelObject);
        }

        return controller;
    }

    private void ClearLevel()
    {
        if (_currentLevel == null)
            return;

        // Отписываемся от событий уровня, чтобы старая модель не напоминала о себе.
        if (_currentLevel.currentLevel != null)
        {
            _currentLevel.currentLevel.figureMatched -= OnFigureMatched;
            _currentLevel.currentLevel.fail -= OnLevelFail;
            _currentLevel.currentLevel.timeout -= OnLevelTimeout;
        }

        _currentLevel.ClearLevel();
        Destroy(_currentLevel.gameObject);
        _currentLevel = null;
    }
}
