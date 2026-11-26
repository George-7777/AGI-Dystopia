using System;
using System.Collections.Generic;
using UnityEngine;

// Настройки одного раунда. Сам конфиг не содержит изменяемого состояния прохождения:
// оно создаётся в RoundModel при запуске раунда.
[Serializable]
public sealed class RoundConfig
{
    [Header("Уровни")]
    [SerializeField, Min(0)] private int levelCount = 10; // 0 = бесконечный раунд
    [SerializeField] private LevelGenerationSettings generation = new();
    [SerializeField, Min(0f)] private float interval = 0.5f;

    [Header("Готовые уровни")]
    [Tooltip("Уровень с указанным номером будет взят из списка. Если его нет, уровень сгенерируется случайно.")]
    [SerializeField] private List<GuaranteedLevel> guaranteedLevels = new();

    public int LevelCount => Mathf.Max(0, levelCount);
    public float Interval => Mathf.Max(0f, interval);
    public LevelGenerationSettings Generation => generation ??= new LevelGenerationSettings();
    public IReadOnlyList<GuaranteedLevel> GuaranteedLevels =>
        guaranteedLevels ??= new List<GuaranteedLevel>();
}
