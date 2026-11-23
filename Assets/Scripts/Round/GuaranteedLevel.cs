using System;
using UnityEngine;

// Заранее собранный уровень, который подменяет сгенерированный на указанном номере.
[Serializable]
public sealed class GuaranteedLevel
{
    [Min(1)] public int levelNumber = 1;
    public LevelController level;
}
