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
    public float shakeSpeed = 0.1f;
    public float shakeAmplitude = 0.2f;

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
}
