using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "GameLoopConfig", menuName = "Config/Game Loop")]
public sealed class GameLoopConfig : ScriptableObject
{
    [Tooltip("Один игровой цикл: один раунд -> видео (опционально) -> магазин")]
    [SerializeField] private List<GameLoopDefinition> loops = new();

    public IReadOnlyList<GameLoopDefinition> Loops =>
        loops ??= new List<GameLoopDefinition>();
}
