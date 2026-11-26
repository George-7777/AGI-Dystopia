using TMPro;
using UnityEngine;

// Показывает текущий запас энергии игрока на Game Canvas.
// Если energyText не назначен в инспекторе, текст создаётся автоматически.
public class StatsView : MonoBehaviour
{
    private const string EnergyFormatKey = "ui.energy";

    [SerializeField] private PlayerController player;
    [SerializeField] private TMP_Text energyText;

    [Header("Цвета")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color lowColor = new Color(1f, 0.25f, 0.2f);
    [SerializeField, Range(0f, 1f)] private float lowThreshold = 0.25f; // ниже этой доли энергия краснеет

    private int _lastEnergy = int.MinValue;
    private int _lastCapacity = int.MinValue;

    private void Awake()
    {
        if (player == null)
            player = GetComponentInParent<PlayerController>();
        if (player == null)
            player = FindFirstObjectByType<PlayerController>();

        if (energyText == null)
            energyText = GetComponent<TMP_Text>();

        if (player != null)
            player.EnergyChanged += Refresh;
    }

    private void Start()
    {
        Refresh();
    }

    private void OnDestroy()
    {
        if (player != null)
            player.EnergyChanged -= Refresh;
    }

    private void Refresh()
    {
        if (energyText == null || player == null || player.Model == null)
            return;

        PlayerModel model = player.Model;
        int energy = Mathf.Max(0, model.Energy.Current);
        int capacity = Mathf.RoundToInt(Mathf.Max(0, model.Energy.Capacity.Value));

        if (energy == _lastEnergy && capacity == _lastCapacity)
            return;

        _lastEnergy = energy;
        _lastCapacity = capacity;

        energyText.text = LocalizationManager.L(EnergyFormatKey, energy, capacity);

        if (capacity > 0)
            energyText.color = energy <= capacity * lowThreshold ? lowColor : normalColor;
    }
}
