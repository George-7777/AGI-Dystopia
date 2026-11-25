using System;
using UnityEngine;

public sealed class EnergyModel
{
    private const string fail_id = "fail";

    public Stat Capacity = new() { BaseValue = 100f };
    public Stat DrainSpeed = new() { BaseValue = 1f };  // энергия/сек
    public Stat FailStep = new() { BaseValue = 1f };  // прибавка за ошибку

    public int Current { get; private set; }
    public int FailCount { get; private set; }

    public event Action<int> Changed;
    public event Action Depleted;

    private float _accumulator;

    public bool IsEmpty => Current <= 0;
    public float EffectiveDrain => Mathf.Max(0f, DrainSpeed.Value + FailStep.Value * FailCount);

    public EnergyModel() => Current = Mathf.Max(0, Mathf.RoundToInt(Capacity.Value));

    public EnergyModel(PlayerConfig config)
    {
        Capacity.BaseValue = config.EnergyCapacity;
        DrainSpeed.BaseValue = config.BaseEnergyDownSpeed;
        FailStep.BaseValue = config.FailMultiplyStep;

        Current = config.EnergyCapacity;
    }

    public void Tick(float dt)
    {
        if (IsEmpty || dt <= 0f) return;

        _accumulator += EffectiveDrain * dt;
        int lost = Mathf.FloorToInt(_accumulator);
        if (lost <= 0) return;

        _accumulator -= lost;
        Current = Mathf.Max(0, Current - lost);
        Changed?.Invoke(Current);
        if (Current == 0) Depleted?.Invoke();
    }

    public void Refill() { Current = Mathf.Max(0, Mathf.RoundToInt(Capacity.Value)); _accumulator = 0f; Changed?.Invoke(Current); }
    public void ResetFails() => FailCount = 0;

    public void Reset()
    {
        Refill();
        ResetFails();
        DrainSpeed.RemoveBySource(fail_id);
    }

    public void HandleFail()
    {
        Refill();
        FailCount++;
    }
}