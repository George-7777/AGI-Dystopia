using System;
using UnityEngine;

public sealed class AttemptsModel
{
    public int Current { get; private set; }
    public int Max { get; private set; }

    public event Action<int> Changed;
    public event Action Exhausted;

    public AttemptsModel(int max) { Max = Mathf.Max(1, max); Current = Max; }

    public bool TrySpend()
    {
        if (Current <= 0) return false;
        Current--;
        Changed?.Invoke(Current);
        if (Current == 0) Exhausted?.Invoke();
        return true;
    }

    public void Reset(int max)
    {
        Max = Mathf.Max(1, max);
        Current = Max;
        Changed?.Invoke(Current);
    }
}