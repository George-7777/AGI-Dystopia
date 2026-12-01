using System.Collections;
using UnityEngine;

// Тип антракта между игровыми циклами или перед повтором проигранного раунда.
public enum IntermissionKind
{
    Video,
    Loss,
    Intro,
    Outro,
    OutroSuccess
}

// Данные, которые цикл передаёт в антракт.
public readonly struct IntermissionContext
{
    public IntermissionContext(IntermissionKind kind, int loopIndex, int roundNumber, int lossNumber = 0)
    {
        Kind = kind;
        LoopIndex = loopIndex;
        RoundNumber = roundNumber;
        LossNumber = lossNumber;
    }

    public IntermissionKind Kind { get; }

    // Индекс текущего цикла в GameLoopModel.
    public int LoopIndex { get; }

    // Сквозной номер текущего раунда (1-based). Один цикл содержит один раунд.
    public int RoundNumber { get; }

    // Номер проигрыша по счёту (только для Kind == Loss).
    public int LossNumber { get; }
}

// Абстрактный шаг антракта (видео, сцена проигрыша и т.п.).
// Наследник сам решает, когда шаг завершён: корутина Play должна закончиться.
public abstract class IntermissionStep : MonoBehaviour
{
    // Можно ли запускать шаг сейчас (например, видео ещё не загружено).
    public abstract bool IsAvailable { get; }

    public abstract IEnumerator Play(IntermissionContext context);
}
