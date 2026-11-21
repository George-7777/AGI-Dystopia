using TMPro;
using UnityEngine;

// Показывает текущий запас энергии игрока на Game Canvas.
// Если energyText не назначен в инспекторе, текст создаётся автоматически.
public class StatsView : MonoBehaviour
{
    [SerializeField] private PlayerController player;
    [SerializeField] private TMP_Text energyText;

    [Header("Формат")]
    [SerializeField] private string energyFormat = "ЭНЕРГИЯ: {0} / {1}";
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color lowColor = new Color(1f, 0.25f, 0.2f);
    [SerializeField, Range(0f, 1f)] private float lowThreshold = 0.25f; // ниже этой доли энергия краснеет

    [Header("Автосоздание текста (если energyText не назначен)")]
    [SerializeField] private Vector2 textAnchoredPosition = new(32f, -24f);
    [SerializeField] private Vector2 textSize = new(600f, 80f);
    [SerializeField] private float fontSize = 36f;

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
        if (energyText == null)
            energyText = CreateDefaultText();
    }

    // LateUpdate, чтобы читать энергию уже после её тика в PlayerController.Update.
    private void LateUpdate()
    {
        Refresh();
    }

    private void Refresh()
    {
        if (energyText == null || player == null || player.Model == null)
            return;

        PlayerModel model = player.Model;
        int energy = Mathf.Max(0, model.currentEnegry);
        int capacity = Mathf.Max(0, model.energyCapacity);

        if (energy == _lastEnergy && capacity == _lastCapacity)
            return;

        _lastEnergy = energy;
        _lastCapacity = capacity;

        energyText.text = string.Format(energyFormat, energy, capacity);

        if (capacity > 0)
            energyText.color = energy <= capacity * lowThreshold ? lowColor : normalColor;
    }

    private TMP_Text CreateDefaultText()
    {
        GameObject textObject = new GameObject("EnergyText", typeof(RectTransform));
        textObject.transform.SetParent(transform, false);

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.font = ResolveFont();
        text.fontSize = fontSize;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.raycastTarget = false;
        text.text = string.Empty;

        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = textAnchoredPosition;
        rect.sizeDelta = textSize;

        return text;
    }

    private static TMP_FontAsset ResolveFont()
    {
        if (TMP_Settings.defaultFontAsset != null)
            return TMP_Settings.defaultFontAsset;

        return Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
    }
}
