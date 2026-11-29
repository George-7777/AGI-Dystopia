using UnityEngine;
using TMPro;

public class LocalizedText : MonoBehaviour
{
    [SerializeField] private string localizationKey;
    [SerializeField] private TextMeshProUGUI targetText;

    private void Awake()
    {
        if (targetText == null)
            targetText = GetComponentInChildren<TextMeshProUGUI>();
    }

    private void OnEnable()
    {
        if (LocalizationManager.Instance != null)
        {
            LocalizationManager.Instance.OnLanguageChanged += UpdateText;
            UpdateText();
        }
    }

    private void OnDisable()
    {
        if (LocalizationManager.Instance != null)
            LocalizationManager.Instance.OnLanguageChanged -= UpdateText;
    }

    public void SetKey(string newKey)
    {
        localizationKey = newKey;
        UpdateText();
    }

    public void UpdateText()
    {
        if (targetText == null || string.IsNullOrEmpty(localizationKey)) return;
        targetText.text = LocalizationManager.L(localizationKey);
    }
}
