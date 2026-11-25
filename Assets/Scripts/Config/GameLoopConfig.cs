using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "GameLoopConfig", menuName = "Config/Game Loop")]
public sealed class GameLoopConfig : ScriptableObject
{
    [Tooltip("Каждый элемент — один игровой цикл: один раунд, затем опциональные магазин и видео.")]
    [SerializeField] private List<GameLoopDefinition> loops = new();

    public IReadOnlyList<GameLoopDefinition> Loops =>
        loops ??= new List<GameLoopDefinition>();
}
