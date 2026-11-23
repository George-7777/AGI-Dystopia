using UnityEngine;

[CreateAssetMenu(fileName = "PlayerConfig", menuName = "Config/Player")]
public class PlayerConfig : ScriptableObject
{
    [Header("Энергия")]
    [Tooltip("Максимальный запас энергии")]
    public int energyCapacity = 100;
    [Tooltip("Базовая скорость падения энергии (в секунду)")]
    public float baseEnergyDownSpeed = 1.0f;
    [Tooltip("Насколько ускоряется падение за каждую ошибку")]
    public float failMultiplyStep = 1.0f;

    [Header("Тряска (Базовые статы)")]
    public float defaultShakeSpeed = 0f;
    public float defaultShakeAmplitude = 0f;

    [Header("Тряска (Шок)")]
    public float shockShakeMultiplier = 1.5f;
    public float shockShakeMinAmplitude = 0.3f;
    public float shockShakeMinSpeed = 0.5f;

    [Header("Тряска (Низкая энергия)")]
    [Tooltip("Доля энергии, ниже которой тряска начинает усиливаться (0.3 = 30%)")]
    public float lowEnergyShakeThreshold = 0.3f;
    public float lowEnergyShakeMaxMultiplier = 3f;
    public float lowEnergyShakeMinAmplitude = 0.2f;
    public float lowEnergyShakeMinSpeed = 0.3f;

    [Header("Валюта и Попытки")]
    public float defaultScoreMultiply = 1f;
    public int maxAttempts = 3;
}