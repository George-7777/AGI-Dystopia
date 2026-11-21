using System;
using UnityEngine;

// Отдельная сущность игрока: живёт независимо от раундов и уровней.
// Хранит PlayerModel, тикает энергию и сообщает, когда она закончилась.
public class PlayerController : MonoBehaviour
{
    [SerializeField] private PlayerModel model = new();

    [Header("Debug энергии")]
    [SerializeField] private int debugEnergy; // зеркало currentEnegry для инспектора
    [SerializeField] private float debugEnergyDownSpeed; // текущая скорость снижения с учётом ошибок

    private bool _energyDraining;

    public PlayerModel Model => model;
    public bool isEnergyDraining => _energyDraining;

    public event Action energyOut;

    private void Awake()
    {
        if (model == null)
            model = new PlayerModel();

        model.energyOut += OnEnergyOut;
    }

    private void OnDestroy()
    {
        if (model != null)
            model.energyOut -= OnEnergyOut;
    }

    private void Update()
    {
        if (model == null)
            return;

        if (_energyDraining)
            model.TickEnergy(Time.deltaTime);

        debugEnergy = model.currentEnegry;
        debugEnergyDownSpeed = model.CurrentEnergyDownSpeed;
    }

    // Начало раунда: полная энергия и запуск её снижения.
    // Штраф за прошлые ошибки сохраняется — см. PlayerModel.RefillEnergy.
    public void BeginRound()
    {
        if (model == null)
            return;

        model.RefillEnergy();
        _energyDraining = true;
    }

    // Конец раунда: энергия больше не тратится (экран результатов, меню и т.п.).
    public void EndRound()
    {
        _energyDraining = false;
    }

    // Ошибка игрока: энергия возвращается к максимуму, скорость снижения растёт.
    public void HandleFail()
    {
        model?.HandleFail();
    }

    // Полный сброс прогресса игрока (новая игра).
    public void ResetProgress()
    {
        model?.ResetEnergy();
    }

    private void OnEnergyOut()
    {
        energyOut?.Invoke();
    }
}
