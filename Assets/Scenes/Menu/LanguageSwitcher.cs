using UnityEngine;
using TMPro;

public class LanguageButtonLabel : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI labelText;
    private bool isRussian = true;

    private void Awake()
    {
        if (labelText == null)
            labelText = GetComponentInChildren<TextMeshProUGUI>();
    }

    public void ToggleLabel()
    {
        isRussian = !isRussian;
        if (labelText != null)
            labelText.text = isRussian ? "RU" : "EN";
    }

    public void SetLabel(bool russian)
    {
        isRussian = russian;
        if (labelText != null)
            labelText.text = isRussian ? "RU" : "EN";
    }
}

