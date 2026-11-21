using System;
using UnityEngine;

[Serializable]
public class PlayerModel
{
    [Header("Энергия")]
    public int energyCapacity = 100;
    public int currentEnegry = 100; // Сохраняем старое имя поля для совместимости с инспектором.
    public float energyDownMultiply = 1.0f; // Базовая скорость: сколько энергии теряется за секунду.
    public float failMultiplyStep = 1.0f; // Насколько увеличивается скорость снижения после ошибки.

    [Header("Мышка")]
    public float shakeSpeed = 0f; // текущая скорость тряски (Гц), растёт от раундов и ударов
    public float shakeAmplitude = 0f; // текущая амплитуда тряски (мировые единицы)
    public float shockShakeMultiplier = 1.5f; // во сколько раз усиливается тряска после удара током
    public float shockShakeMinAmplitude = 0.3f; // минимум после удара: в первом раунде базовой тряски ещё нет
    public float shockShakeMinSpeed = 0.5f;
    public float lowEnergyShakeThreshold = 0.3f; // доля энергии, ниже которой тряска начинает усиливаться
    public float lowEnergyShakeMaxMultiplier = 3f; // максимальное усиление от низкой энергии
    public float lowEnergyShakeMinAmplitude = 0.2f; // минимум амплитуды, от которого низкая энергия поднимает тряску
    public float lowEnergyShakeMinSpeed = 0.3f; // минимум скорости, от которого низкая энергия поднимает тряску

    [Header("Валюта")]
    public int currentRoundBalls = 0;
    public int totalScore = 0;
    public float scoreMultiply = 1f;

    [Header("Попытки")]
    public int currentAttemptsCount = 3;
    public int maxAttempts = 3;

    public Action energyOut;

    // Накопленная «дробная» энергия: currentEnegry целочисленный, и без этого
    // остаток от energyDownMultiply * deltaTime терялся бы каждый кадр.
    private float _energyDrainAccumulator;
    private int _failCount;

    public bool IsEnergyEmpty => currentEnegry <= 0;

    public int failCount => _failCount;

    // Сколько энергии теряется за секунду с учётом всех ошибок.
    public float CurrentEnergyDownSpeed => Mathf.Max(0f, energyDownMultiply + failMultiplyStep * _failCount);

    // Текущая амплитуда тряски с учётом низкой энергии.
    public float CurrentShakeAmplitude => ComputeCurrentShake(shakeAmplitude, lowEnergyShakeMinAmplitude);

    // Текущая скорость тряски (Гц) с учётом низкой энергии.
    public float CurrentShakeSpeed => ComputeCurrentShake(shakeSpeed, lowEnergyShakeMinSpeed);

    // Множитель от низкой энергии: 1 при нормальной энергии, растёт ниже порога.
    public float CurrentLowEnergyShakeFactor => LowEnergyShakeFactor();

    // Ниже порога энергии тряска растёт обратно пропорционально остатку энергии.
    // Если базовой тряски ещё нет (первый раунд), действует минимум —
    // иначе умножение нуля ничего бы не дало (тот же приём, что в HandleShock).
    private float ComputeCurrentShake(float baseValue, float lowEnergyMinimum)
    {
        float factor = LowEnergyShakeFactor();
        float value = factor > 1f
            ? Mathf.Max(baseValue, Mathf.Max(0f, lowEnergyMinimum))
            : baseValue;
        return Mathf.Max(0f, value) * factor;
    }

    // Полное восстановление энергии без сброса штрафа за ошибки (начало нового раунда).
    public void RefillEnergy()
    {
        energyCapacity = Mathf.Max(0, energyCapacity);
        currentEnegry = energyCapacity;
        _energyDrainAccumulator = 0f;
    }

    // Полное восстановление энергии и сброс штрафа за ошибки (новая игра).
    public void ResetEnergy()
    {
        RefillEnergy();
        energyDownMultiply = Mathf.Max(0f, energyDownMultiply);
        failMultiplyStep = Mathf.Max(0f, failMultiplyStep);
        _failCount = 0;
    }

    // Постепенное снижение энергии. Вызывается из контроллера с Time.deltaTime.
    public void TickEnergy(float deltaTime)
    {
        if (IsEnergyEmpty || deltaTime <= 0f)
            return;

        _energyDrainAccumulator += CurrentEnergyDownSpeed * deltaTime;

        int lostEnergy = Mathf.FloorToInt(_energyDrainAccumulator);
        if (lostEnergy <= 0)
            return;

        _energyDrainAccumulator -= lostEnergy;
        currentEnegry = Mathf.Max(0, currentEnegry - lostEnergy);

        if (currentEnegry == 0)
            energyOut?.Invoke();
    }

    // Ошибка (наведение не на ту фигуру): энергия возвращается к максимуму,
    // но дальше тратится быстрее — штраф растёт с каждой ошибкой.
    public void HandleFail()
    {
        currentEnegry = Mathf.Max(0, energyCapacity);
        _failCount++;
        _energyDrainAccumulator = 0f;
    }

    // Прибавка к тряске при старте нового раунда.
    public void AddShake(float amplitude, float speed)
    {
        shakeAmplitude = Mathf.Max(0f, shakeAmplitude + amplitude);
        shakeSpeed = Mathf.Max(0f, shakeSpeed + speed);
    }

    // Удар током: тряска растёт кратно. Если базовой тряски ещё нет (первый раунд),
    // удар задаёт минимальную — иначе умножение нуля ничего бы не дало.
    public void HandleShock()
    {
        float multiplier = Mathf.Max(1f, shockShakeMultiplier);
        shakeAmplitude = Mathf.Max(shakeAmplitude, shockShakeMinAmplitude) * multiplier;
        shakeSpeed = Mathf.Max(shakeSpeed, shockShakeMinSpeed) * multiplier;
    }

    // Сброс тряски (новая игра).
    public void ResetShake()
    {
        shakeAmplitude = 0f;
        shakeSpeed = 0f;
    }

    // Ниже порога энергии тряска растёт обратно пропорционально остатку энергии.
    private float LowEnergyShakeFactor()
    {
        if (energyCapacity <= 0 || lowEnergyShakeThreshold <= 0f)
            return 1f;

        float fraction = Mathf.Clamp01((float)currentEnegry / energyCapacity);
        if (fraction >= lowEnergyShakeThreshold)
            return 1f;

        float inverse = lowEnergyShakeThreshold / Mathf.Max(fraction, 0.0001f);
        return Mathf.Clamp(inverse, 1f, Mathf.Max(1f, lowEnergyShakeMaxMultiplier));
    }
}
