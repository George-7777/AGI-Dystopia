using System.Collections.Generic;
using UnityEngine;

//TODO: перенести генератор условий в модель или что-то похожее сделать
public class LevelController : MonoBehaviour
{
    public static int conditionsInOrCount = 2; // TODO: сделать общий конфиг (?)
    public static int defaultFiguresCount = 3;

    [SerializeField] private LevelModel _currentLevel;
    [SerializeField] private GameScreen screen;

    [SerializeField] private FigureController _figureTemplate;

    [Header("Debug таймера")]
    [SerializeField] private float debugTimeLeft; // зеркало timeLeft уровня, чтобы видеть таймер в инспекторе

    public LevelModel currentLevel => _currentLevel;

    private void Awake()
    {
        if (screen == null)
            screen = GetComponentInParent<GameScreen>();
    }

    private void Update()
    {
        if (_currentLevel == null)
            return;

        // Тикаем таймер уровня и зеркалим остаток в инспектор (для теста).
        _currentLevel.Tick(Time.deltaTime);
        if (_currentLevel != null)
            debugTimeLeft = _currentLevel.timeLeft;
    }

    public Condition MonoConditionGenerate(bool withForm, bool withColor, int countNotMax, List<Form> allowFormes, List<Color> allowColors)
    {
        Condition condition = new Condition();
        
        if (withForm) { 
            condition.Type = Condition.ConditionType.Form;

            int randind = Random.Range(0, allowFormes.Count);
            condition.form = allowFormes[randind];
            int countNotForm = Random.Range(0, countNotMax);
            condition.countNotForm = countNotForm;
            if (countNotForm % 2 == 1)
                condition.invertForm = true;
        }

        if (withColor)
        {
            condition.Type = Condition.ConditionType.Color;

            int randind = Random.Range(0, allowColors.Count);
            condition.color = allowColors[randind];
            int countNotColor = Random.Range(0, countNotMax);
            condition.countNotColor = countNotColor;
            if (countNotColor % 2 == 1)
                condition.invertColor = true;
        }

        if (withColor && withForm)
            condition.Type = Condition.ConditionType.All;

        return condition;
    }

    public void StartLevelWithGeneration(bool withColors, bool withForms, bool withAnd, bool withOr, int countNotMax, List<Form> allowFormes, List<Color> allowColors, float timeMin, float timeMax)
    {
        _currentLevel = new LevelModel();
        if (withAnd && withOr)
        {
            int rand = Random.Range(0, 2);
            if (rand == 0)
                withAnd = false;
            else
                withOr = false;
        }

        if (withAnd) // здесь нет невозможных ситуаций, если это понадобиться как механика, то нужно переписать логику
        {
            _currentLevel.conditionsList.Add(MonoConditionGenerate(
                    withForm: withForms,
                    withColor: withColors,
                    countNotMax: countNotMax,
                    allowFormes: allowFormes,
                    allowColors: allowColors
                ));
        }

        else if (withOr)
        {
            for (int i = 0; i < 2; i++) {
                bool selectForm = Random.Range(0, 2) == 0;
                _currentLevel.conditionsList.Add(MonoConditionGenerate(
                    withForm: selectForm && withForms,
                    withColor: !selectForm && withColors,
                    countNotMax: countNotMax,
                    allowFormes: allowFormes,
                    allowColors: allowColors
                ));
            }
        } else
        {
            bool formOrColor = Random.Range(0, 2) == 0;
            _currentLevel.conditionsList.Add(MonoConditionGenerate(
                    withForm: formOrColor && withForms,
                    withColor: !formOrColor && withColors,
                    countNotMax: countNotMax,
                    allowFormes: allowFormes,
                    allowColors: allowColors
                ));
        }

        _currentLevel.time = Random.Range(timeMin, timeMax);

        FiguresFromConditionsGenerate(_currentLevel.conditionsList, allowFormes, allowColors);

        StartLevel();
    }

    public void StartLevelWithGeneration(bool withColors, bool withForms, bool withAnd, bool withOr, int countNotMax, float timeMin, float timeMax)
    {
        StartLevelWithGeneration(withColors, withForms, withAnd, withOr, countNotMax, 
            FigureModel.forms, FigureModel.colors, 
            timeMin, timeMax
        );
    }

    public void StartLevel()
    {
        //if (_currentLevel == null) рандомная генерация уровня
        if (_currentLevel == null || _currentLevel.conditionsList.Count == 0)
            return;

        foreach (var obj in _currentLevel.figures)
        {
            obj.SetActive(true);
            obj.GetComponent<FigureController>().figureClicked += OnFigureSelected;
        }

        // Таймер запускается от начала уровня.
        _currentLevel.StartTimer();
    }

    public void FiguresFromConditionsGenerate(List<Condition> conditionsList, List<Form> allowFormes, List<Color> allowColors)
    {
        int correctFiguresCount = Random.Range(1, defaultFiguresCount);
        int incorrectFiguresCount = defaultFiguresCount - correctFiguresCount;

        print("[Level]: " + correctFiguresCount + " figures correct");

        List<Vector2> positions = screen.GetFiguresPositions(defaultFiguresCount);

        foreach (var pos in positions)
        {
            int borderRand = Random.Range(0, correctFiguresCount + incorrectFiguresCount);

            GameObject newFigure = Instantiate(_figureTemplate.gameObject, screen.transform);

            FigureModel newFigureModel = new FigureModel();
            newFigureModel.position = pos;

            int randomInd = Random.Range(0, conditionsList.Count);
            Condition needCondition = conditionsList[randomInd];

            newFigureModel.SetFromCondition(needCondition, borderRand >= correctFiguresCount, allowFormes, allowColors); // TODO: надо пофиксить чутка для неправильных фигур случай с "ИЛИ"
            newFigure.GetComponent<FigureController>().SetModel(newFigureModel);

            _currentLevel.figures.Add(newFigure);

            if (borderRand < correctFiguresCount)
                correctFiguresCount--;
            else
                incorrectFiguresCount--;
        }
    }

    public void ClearLevel()
    {
        if (_currentLevel == null)
            return;

        foreach (var obj in _currentLevel.figures)
        {
            if (obj != null)
                Destroy(obj);
        }
        _currentLevel = null;
    }

    public void OnFigureSelected(FigureModel figureModel)
    {
        if (_currentLevel == null)
            return;

        _currentLevel.OnFigureHovered(figureModel);
    }
}
