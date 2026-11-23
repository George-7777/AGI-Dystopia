using UnityEngine;

[CreateAssetMenu(fileName = "PlayerConfig", menuName = "Config/Player")]
public class PlayerConfig : ScriptableObject
{
    [Header("Энергия")]
    [Tooltip("Максимальный запас энергии")]
    public int energyCapacity = 100;
    [Tooltip("Базовая скорость снижения энергии (в секунду)")]
    public float baseEnergyDownSpeed = 1.0f;
    [Tooltip("Прибавка к скорости снижения энергии за каждую ошибку")]
    public float failMultiplyStep = 1.0f;

    [Header("Тряска (базовая)")]
    public float defaultShakeSpeed = 0f;
    public float defaultShakeAmplitude = 0f;

    [Header("Тряска (удар током)")]
    public float shockShakeMultiplier = 1.5f;
    public float shockShakeMinAmplitude = 0.3f;
    public float shockShakeMinSpeed = 0.5f;

    [Header("Тряска (низкая энергия)")]
    [Tooltip("Доля энергии, ниже которой тряска начинает усиливаться (0.3 = 30%)")]
    public float lowEnergyShakeThreshold = 0.3f;
    public float lowEnergyShakeMaxMultiplier = 3f;
    public float lowEnergyShakeMinAmplitude = 0.2f;
    public float lowEnergyShakeMinSpeed = 0.3f;

    [Header("Тряска (новый раунд)")]
    public float roundShakeAmplitudeStep = 0.3f;
    public float roundShakeSpeedStep = 0.5f;

    [Header("Валюта и попытки")]
    public float defaultScoreMultiply = 1f;
    [Min(0)] public int minLevelReward = 1;
    [Min(1)] public int maxLevelReward = 10;
    [Min(1)] public int maxAttempts = 3;
}
