using System;
using UnityEngine;

public class RoundController : MonoBehaviour
{
    [SerializeField] private RoundModel model = new();
    [SerializeField] private GameObject levelReference;
    [SerializeField] private Transform levelParent;
    [SerializeField] private bool startOnStart = true;
    [SerializeField] private Pointer pointer; // курсор для телепорта после смены уровня

    private LevelController _currentLevel;

    public LevelController currentLevel => _currentLevel;
    public RoundModel Model => model;

    public event Action<LevelController> levelStarted;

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
            model.nextLevel += StartLevel;
    }

    private void OnDestroy()
    {
        if (model != null)
            model.nextLevel -= StartLevel;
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

        model.Reset();
        StartLevel(model.currentLevel);
    }

    // Вызов переводит раунд на следующий уровень.
    public void NextLevel()
    {
        if (model == null)
            return;

        model.NextLevel();
    }

    public void StartLevel(int index)
    {
        ClearLevel();
        WarpCursor();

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

    // fail (наведение не на ту фигуру) или timeout (истёк таймер) — завершаем раунд целиком.
    private void OnLevelFail(FigureModel figureModel)
    {
        EndRound("fail");
    }

    private void OnLevelTimeout()
    {
        EndRound("timeout");
    }

    private void EndRound(string reason)
    {
        Debug.Log("[Round]: Раунд завершён (" + reason + ")");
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
