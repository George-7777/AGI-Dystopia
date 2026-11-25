using UnityEngine;

public sealed class ShakeModel
{
    private const string shock_id = "shock";

    public Stat Amplitude = new() { BaseValue = 0f };
    public Stat Speed = new() { BaseValue = 0f };

    // ������ ������. � ���� ���� ��� ������ ������� ��������/���������� ������, ������� ������������� ��� �������� � ����� ����. 
    // ��-����� ������ �������� ������ �� ������� � ������ ����� + �������� � ��������
    // TODO: ����� ��������� ���� ������ ����� ���������
    public float ShockMultiplier = 1.5f;
    public float ShockMinAmplitude = 0.3f;
    public float ShockMinSpeed = 0.5f;
    public float LowEnergyThreshold = 0.3f; // ������� �������, ����� �������� ���� �������� ������
    public float LowEnergyMaxMultiplier = 3f;
    public float LowEnergyMinAmplitude = 0.2f;
    public float LowEnergyMinSpeed = 0.3f;

    private readonly EnergyModel _energy;
    public ShakeModel(EnergyModel energy) => _energy = energy;

    public ShakeModel(PlayerConfig config, EnergyModel energy)
    {
        _energy = energy;

        Amplitude.BaseValue = config.DefaultShakeAmplitude;
        Speed.BaseValue = config.DefaultShakeSpeed;

        ShockMultiplier = config.ShockShakeMultiplier;
        ShockMinAmplitude = config.ShockShakeMinAmplitude;
        ShockMinSpeed = config.ShockShakeMinSpeed;

        LowEnergyThreshold = config.lowEnergyShakeThreshold;
        LowEnergyMaxMultiplier = config.LowEnergyShakeMaxMultiplier;
        LowEnergyMinAmplitude = config.LowEnergyShakeMinAmplitude;
        LowEnergyMinSpeed = config.LowEnergyShakeMinSpeed;
    }

    public float CurrentAmplitude => ApplyLowEnergy(Amplitude.Value, LowEnergyMinAmplitude);
    public float CurrentSpeed => ApplyLowEnergy(Speed.Value, LowEnergyMinSpeed);

    public void Tick(float dt) { Amplitude.Tick(dt); Speed.Tick(dt); }

    public void AddRoundShake(float amp, float spd)
    {
        Amplitude.BaseValue = Mathf.Max(0f, Amplitude.BaseValue + amp);
        Speed.BaseValue = Mathf.Max(0f, Speed.BaseValue + spd);
    }

    public void HandleShock(float duration = -1f)
    {
        float targetAmp = Mathf.Max(Amplitude.Value, ShockMinAmplitude) * ShockMultiplier;
        float targetSpd = Mathf.Max(Speed.Value, ShockMinSpeed) * ShockMultiplier;

        Amplitude.RemoveBySource(shock_id);
        Speed.RemoveBySource(shock_id);

        if (duration < 0f)
        {
            Amplitude.BaseValue = targetAmp;
            Speed.BaseValue = targetSpd;
        }
        else
        {
            Amplitude.Add(new StatModifier(shock_id, ModifierKind.Flat, targetAmp - Amplitude.Value, duration));
            Speed.Add(new StatModifier(shock_id, ModifierKind.Flat, targetSpd - Speed.Value, duration));
        }
    }

    public void Reset()
    {
        Amplitude.BaseValue = 0f;
        Speed.BaseValue = 0f;
        Amplitude.RemoveBySource(shock_id);
        Speed.RemoveBySource(shock_id);
    }

    private float ApplyLowEnergy(float baseValue, float lowEnergyMin)
    {
        float factor = LowEnergyFactor();
        if (factor <= 1f) return baseValue;
        return Mathf.Max(baseValue, lowEnergyMin) * factor;
    }

    private float LowEnergyFactor()
    {
        float cap = _energy.Capacity.Value;
        if (cap <= 0f || LowEnergyThreshold <= 0f) return 1f;
        float fraction = Mathf.Clamp01(_energy.Current / cap);
        if (fraction >= LowEnergyThreshold) return 1f;
        return Mathf.Clamp(LowEnergyThreshold / Mathf.Max(fraction, 0.0001f), 1f, Mathf.Max(1f, LowEnergyMaxMultiplier));
    }
}