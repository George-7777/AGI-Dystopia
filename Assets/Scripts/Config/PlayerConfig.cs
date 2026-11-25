using UnityEngine;

[CreateAssetMenu(fileName = "PlayerConfig", menuName = "Config/Player")]
public class PlayerConfig : ScriptableObject
{
    [Header("Энергия")]
    [Tooltip("Максимальный запас энергии")]
    [SerializeField] private int energyCapacity = 100;
    [Tooltip("Базовая скорость снижения энергии (в секунду)")]
    [SerializeField] private float baseEnergyDownSpeed = 1.0f;
    [Tooltip("Прибавка к скорости снижения энергии за каждую ошибку")]
    [SerializeField] private float failMultiplyStep = 1.0f;

    [Header("Тряска (базовая)")]
    [SerializeField] private float defaultShakeSpeed = 0f;
    [SerializeField] private float defaultShakeAmplitude = 0f;

    [Header("Тряска (удар током)")]
    [SerializeField] private float shockShakeMultiplier = 1.5f;
    [SerializeField] private float shockShakeMinAmplitude = 0.3f;
    [SerializeField] private float shockShakeMinSpeed = 0.5f;

    [Header("Тряска (низкая энергия)")]
    [Tooltip("Доля энергии, ниже которой тряска начинает усиливаться (0.3 = 30%)")]
    public float lowEnergyShakeThreshold = 0.3f;
    [SerializeField] private float lowEnergyShakeMaxMultiplier = 3f;
    [SerializeField] private float lowEnergyShakeMinAmplitude = 0.2f;
    [SerializeField] private float lowEnergyShakeMinSpeed = 0.3f;

    [Header("Тряска (новый раунд)")]
    [SerializeField] private float roundShakeAmplitudeStep = 0.3f;
    [SerializeField] private float roundShakeSpeedStep = 0.5f;

    [Header("Валюта и попытки")]
    [SerializeField] private float defaultScoreMultiply = 1f;
    [Min(0)] [SerializeField] private int minLevelReward = 1;
    [Min(1)] [SerializeField] private int maxLevelReward = 10;
    [Min(1)] [SerializeField] private int maxAttempts = 3;

    public int EnergyCapacity => energyCapacity;

    public float BaseEnergyDownSpeed => baseEnergyDownSpeed;
    public float FailMultiplyStep => failMultiplyStep;
    public float DefaultShakeSpeed => defaultShakeSpeed;
    public float DefaultShakeAmplitude => defaultShakeAmplitude;
    public float ShockShakeMultiplier => shockShakeMultiplier;
    public float ShockShakeMinAmplitude => shockShakeMinAmplitude;
    public float ShockShakeMinSpeed => shockShakeMinSpeed;
    public float LowEnergyShakeMaxMultiplier => lowEnergyShakeMaxMultiplier;
    public float LowEnergyShakeMinAmplitude => lowEnergyShakeMinAmplitude;
    public float LowEnergyShakeMinSpeed => lowEnergyShakeMinSpeed;
    public float RoundShakeAmplitudeStep => roundShakeAmplitudeStep;
    public float RoundShakeSpeedStep => roundShakeSpeedStep;
    public float DefaultScoreMultiply => defaultScoreMultiply;
    public int MinLevelReward => minLevelReward;
    public int MaxLevelReward => maxLevelReward;
    public int MaxAttempts => maxAttempts;
}
