using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LanguageToggleButton : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI labelText;

    private void Awake()
    {
        if (labelText == null)
            labelText = GetComponentInChildren<TextMeshProUGUI>();

        Button btn = GetComponent<Button>();
        if (btn != null)
            btn.onClick.AddListener(ToggleLanguage);
    }

    private void OnEnable()
    {
        if (LocalizationManager.Instance != null)
        {
            LocalizationManager.Instance.OnLanguageChanged += UpdateLabel;
            UpdateLabel();
        }
    }

    private void OnDisable()
    {
        if (LocalizationManager.Instance != null)
            LocalizationManager.Instance.OnLanguageChanged -= UpdateLabel;
    }

    public void ToggleLanguage()
    {
        var langs = LocalizationManager.Instance.AvailableLanguages;
        if (langs == null || langs.Count == 0) return;

        string current = LocalizationManager.Instance.CurrentLanguage;
        int currentIndex = -1;

        for (int i = 0; i < langs.Count; i++)
        {
            if (string.Equals(langs[i], current, System.StringComparison.OrdinalIgnoreCase))
            {
                currentIndex = i;
                break;
            }
        }

        int nextIndex = (currentIndex + 1) % langs.Count;
        LocalizationManager.Instance.SetLanguage(langs[nextIndex]);
    }

    private void UpdateLabel()
    {
        if (labelText != null && !string.IsNullOrEmpty(LocalizationManager.Instance.CurrentLanguage))
            labelText.text = LocalizationManager.Instance.CurrentLanguage.ToUpper();
    }
}

