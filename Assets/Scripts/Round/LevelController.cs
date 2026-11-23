using System;
using System.Collections.Generic;
using UnityEngine;

// жизненный цикл уровня
public sealed class LevelController : MonoBehaviour
{
    [SerializeField] private LevelModel _level = new();
    [SerializeField] private List<FigureController> _predefinedFigures = new();
    [SerializeField] private GameScreen screen;
    [SerializeField] private FigureController _figureTemplate;

    [Header("Debug")]
    [SerializeField] private float debugTimeLeft;

    private readonly List<FigureController> _spawnedFigures = new();
    private readonly List<FigureController> _subscribedFigures = new();

    public LevelModel Model => _level;
    public GameScreen Screen => screen != null ? screen : screen = GetComponentInParent<GameScreen>();

    public event Action<FigureModel> FigureMatched;
    public event Action<FigureModel> FigureMismatched;
    public event Action TimeExpired;

    private void Awake()
    {
        if (screen == null)
            screen = GetComponentInParent<GameScreen>();
    }

    private void OnDestroy()
    {
        UnsubscribeFigures();
    }

    private void Update()
    {
        if (_level == null)
            return;

        if (_level.Tick(Time.deltaTime) == LevelTickResult.TimedOut)
            TimeExpired?.Invoke();

        debugTimeLeft = _level.TimeLeft;
    }

    public bool StartGeneratedLevel(GeneratedLevel generated)
    {
        if (generated?.Model == null)
        {
            Debug.LogError("[Level] Нет данных для запуска сгенерированного уровня", this);
            return false;
        }

        _level = generated.Model;
        if (!SpawnFigures(generated.Figures))
        {
            ClearLevel();
            return false;
        }

        return StartLevel();
    }

    public bool StartLevel()
    {
        if (_level == null || _level.Conditions.Count == 0)
        {
            Debug.LogError("[Level] Уровень не содержит условий", this);
            return false;
        }

        ActivateFigures(_predefinedFigures);
        SubscribeFigures();
        _level.StartTimer();
        return true;
    }

    public void ClearLevel()
    {
        UnsubscribeFigures();

        for (int i = 0; i < _spawnedFigures.Count; i++)
        {
            if (_spawnedFigures[i] != null)
                Destroy(_spawnedFigures[i].gameObject);
        }

        _spawnedFigures.Clear();
        _level = new LevelModel();
    }

    private bool SpawnFigures(IReadOnlyList<FigureModel> figures)
    {
        if (figures == null)
            return false;

        if (_figureTemplate == null)
        {
            Debug.LogError("[Level] Не назначен шаблон фигуры", this);
            return false;
        }

        Transform parent = Screen != null ? Screen.transform : transform;
        for (int i = 0; i < figures.Count; i++)
        {
            FigureController figure = Instantiate(_figureTemplate, parent);
            figure.gameObject.SetActive(true);
            figure.SetModel(figures[i]);
            _spawnedFigures.Add(figure);
        }

        return true;
    }

    private static void ActivateFigures(IReadOnlyList<FigureController> figures)
    {
        if (figures == null)
            return;

        for (int i = 0; i < figures.Count; i++)
        {
            if (figures[i] != null)
                figures[i].gameObject.SetActive(true);
        }
    }

    private void SubscribeFigures()
    {
        SubscribeFigures(_predefinedFigures);
        SubscribeFigures(_spawnedFigures);
    }

    private void SubscribeFigures(IReadOnlyList<FigureController> figures)
    {
        if (figures == null)
            return;

        for (int i = 0; i < figures.Count; i++)
        {
            FigureController figure = figures[i];
            if (figure == null || _subscribedFigures.Contains(figure))
                continue;

            figure.Touched += OnFigureTouched;
            _subscribedFigures.Add(figure);
        }
    }

    private void UnsubscribeFigures()
    {
        for (int i = 0; i < _subscribedFigures.Count; i++)
        {
            if (_subscribedFigures[i] != null)
                _subscribedFigures[i].Touched -= OnFigureTouched;
        }

        _subscribedFigures.Clear();
    }

    private void OnFigureTouched(FigureModel figure)
    {
        switch (_level.HandleHover(figure))
        {
            case LevelHoverResult.Matched:
                FigureMatched?.Invoke(figure);
                break;

            case LevelHoverResult.Mismatched:
                FigureMismatched?.Invoke(figure);
                break;
        }
    }
}
