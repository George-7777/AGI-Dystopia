using System;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Конфигурация")]
    [SerializeField] private PlayerConfig config;

    [SerializeField] private PlayerModel _model;

    public PlayerModel Model => _model;

    // события для view
    public event Action EnergyOut;
    public event Action EnergyChanged;

    private bool _isEnergyDraining;

    [SerializeField] RoundController _roundController;

    private void Awake()
    {
        if (config == null)
            _model = new PlayerModel();
        else
            _model = new PlayerModel(config);

        _model.Energy.Depleted += OnEnergyDepleted;
        _model.Energy.Changed += OnEnergyChangedInternal;

        _roundController.roundStarted += OnRoundStarted;
        _roundController.roundEnd += StopEnergyDrain;
        _roundController.shockOccurred += HandlePlayerError;
    }

    private void OnDestroy()
    {
        if (_model != null)
        {
            _model.Energy.Depleted -= OnEnergyDepleted;
            _model.Energy.Changed -= OnEnergyChangedInternal;
        }

        _roundController.roundStarted -= OnRoundStarted;
        _roundController.roundEnd -= StopEnergyDrain;
        _roundController.shockOccurred -= HandlePlayerError;
    }

    private void Update()
    {
        if (_isEnergyDraining)
        {
            _model.Tick(Time.deltaTime);
        }
    }

    // --- управление состоянием ----

    public void OnRoundStarted(RoundModel model)
    {
        AddRoundShake(model.shakeAmplitudeStep, model.shakeSpeedStep);
        StartEnergyDrain();
    }

    public void StartEnergyDrain()
    {
        _model.Energy.Refill();
        _isEnergyDraining = true;
    }

    public void StopEnergyDrain() => _isEnergyDraining = false;

    // ---- реакции на действие ---

    public void HandlePlayerError() => _model.ProcessFail();

    public void HandlePlayerShock() => _model.Shake.HandleShock();

    public void AddRoundShake(float amplitude, float speed) => _model.Shake.AddRoundShake(amplitude, speed);

    public void ResetProgress()
    {
        _model.ResetAll();
        _isEnergyDraining = false;
    }

    // --- прокси-события для UI ---

    private void OnEnergyDepleted() => EnergyOut?.Invoke();

    private void OnEnergyChangedInternal(int currentEnergy) => EnergyChanged?.Invoke();
}