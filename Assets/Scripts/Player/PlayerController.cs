using System;
using UnityEngine;

public sealed class PlayerController : MonoBehaviour
{
    [Header("Конфигурация")]
    [SerializeField] private PlayerConfig config;

    [SerializeField] private RoundController roundController;

    private PlayerModel _model;

    public PlayerModel Model => _model;

    public event Action EnergyOut;
    public event Action EnergyChanged;

    private bool _isEnergyDraining;
    private float _roundShakeAmplitudeStep;
    private float _roundShakeSpeedStep;

    private void Awake()
    {
        _model = config == null ? new PlayerModel() : new PlayerModel(config);
        _roundShakeAmplitudeStep = config != null ? config.RoundShakeAmplitudeStep : 0f;
        _roundShakeSpeedStep = config != null ? config.RoundShakeSpeedStep : 0f;

        _model.Energy.Depleted += OnEnergyDepleted;
        _model.Energy.Changed += OnEnergyChangedInternal;

        if (roundController != null)
        {
            roundController.RoundStarted += OnRoundStarted;
            roundController.RoundEnded += OnRoundEnded;
            roundController.ShockOccurred += HandlePlayerError;
        }
        else
        {
            Debug.LogWarning("[Player] Не назначен RoundController", this);
        }
    }

    private void OnDestroy()
    {
        if (_model != null)
        {
            _model.Energy.Depleted -= OnEnergyDepleted;
            _model.Energy.Changed -= OnEnergyChangedInternal;
        }

        if (roundController != null)
        {
            roundController.RoundStarted -= OnRoundStarted;
            roundController.RoundEnded -= OnRoundEnded;
            roundController.ShockOccurred -= HandlePlayerError;
        }
    }

    private void Update()
    {
        if (_isEnergyDraining)
            _model.Tick(Time.deltaTime);
    }

    private void OnRoundStarted()
    {
        _model.Shake.AddRoundShake(_roundShakeAmplitudeStep, _roundShakeSpeedStep);
        StartEnergyDrain();
    }

    private void OnRoundEnded(RoundEndReason reason)
    {
        StopEnergyDrain();
    }

    public void StartEnergyDrain()
    {
        _model.Energy.Refill();
        _isEnergyDraining = true;
    }

    public void StopEnergyDrain()
    {
        _isEnergyDraining = false;
    }

    public void HandlePlayerError()
    {
        _model.ProcessFail();
    }

    public void AddLevelReward(float remainingTimeFraction)
    {
        _model.AddLevelReward(remainingTimeFraction);
    }

    public void CommitRoundScore()
    {
        _model.CommitRoundScore();
    }

    public void SpendAttempt()
    {
        _model.SpendAttempt();
    }

    public void ResetProgress()
    {
        _model.ResetAll();
        _isEnergyDraining = false;
    }

    private void OnEnergyDepleted()
    {
        EnergyOut?.Invoke();
    }

    private void OnEnergyChangedInternal(int currentEnergy)
    {
        EnergyChanged?.Invoke();
    }
}
