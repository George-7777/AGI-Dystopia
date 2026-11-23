using System.Collections.Generic;
using UnityEngine;

// создаёт экземпляры уровней и решает, использовать готовый уровень или генератор.
public sealed class LevelFactory
{
    private readonly GameObject _levelTemplate;
    private readonly Transform _parent;
    private readonly IReadOnlyList<GuaranteedLevel> _guaranteedLevels;
    private readonly LevelGenerationSettings _settings;
    private readonly LevelGenerator _generator = new();

    public LevelFactory(
        GameObject levelTemplate,
        Transform parent,
        IReadOnlyList<GuaranteedLevel> guaranteedLevels,
        LevelGenerationSettings settings)
    {
        _levelTemplate = levelTemplate;
        _parent = parent;
        _guaranteedLevels = guaranteedLevels;
        _settings = settings ?? new LevelGenerationSettings();
    }

    public LevelController Spawn(int levelNumber)
    {
        GuaranteedLevel guaranteed = FindGuaranteedLevel(levelNumber);
        GameObject template = guaranteed?.level != null ? guaranteed.level.gameObject : _levelTemplate;

        if (template == null)
        {
            Debug.LogError("[Round] Не назначен шаблон уровня");
            return null;
        }

        Transform parent = _parent != null ? _parent : template.transform.parent;
        GameObject instance = Object.Instantiate(template, parent);
        instance.name = $"{template.name} (Level {levelNumber})";
        instance.SetActive(true);

        LevelController controller = instance.GetComponent<LevelController>();
        if (controller == null)
        {
            Debug.LogError($"[Round] У шаблона нет LevelController: {template.name}");
            Object.Destroy(instance);
            return null;
        }

        bool started = guaranteed != null
            ? controller.StartLevel()
            : controller.StartGeneratedLevel(GenerateLevel(controller));

        if (!started)
        {
            controller.ClearLevel();
            Object.Destroy(instance);
            return null;
        }

        return controller;
    }

    private GeneratedLevel GenerateLevel(LevelController controller)
    {
        GameScreen screen = controller.Screen;
        if (screen == null)
            return null;

        int figureCount = _settings.GetFigureCount();
        return _generator.Generate(_settings, screen.GetFiguresPositions(figureCount));
    }

    private GuaranteedLevel FindGuaranteedLevel(int levelNumber)
    {
        if (_guaranteedLevels == null)
            return null;

        for (int i = 0; i < _guaranteedLevels.Count; i++)
        {
            GuaranteedLevel guaranteed = _guaranteedLevels[i];
            if (guaranteed?.level != null && guaranteed.levelNumber == levelNumber)
                return guaranteed;
        }

        return null;
    }
}
