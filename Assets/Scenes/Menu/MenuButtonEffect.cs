using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

public class MenuButtonEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private float hoverScale = 1.15f;
    [SerializeField] private float animationSpeed = 12f;

    [SerializeField] private TextMeshProUGUI buttonText;
    [SerializeField] private Color normalTextColor = Color.white;
    [SerializeField] private Color hoverTextColor = new Color(0.5f, 0.9f, 1f, 1f);
    [SerializeField][ColorUsage(true, true)] private Color glowColor = new Color(0f, 0.8f, 1f, 1f);
    [SerializeField] private float maxGlowPower = 0.8f;
    [SerializeField] private float glowOuter = 0.4f;

    private Vector3 initialScale;
    private Vector3 targetScale;
    private float targetGlow;
    private float currentGlow;
    private Color targetTextColor;
    private Material textMaterialInstance;

    private void Awake()
    {
        initialScale = transform.localScale;
        targetScale = initialScale;
        targetTextColor = normalTextColor;

        if (buttonText == null)
            buttonText = GetComponentInChildren<TextMeshProUGUI>();

        if (buttonText != null)
        {
            buttonText.color = normalTextColor;
            textMaterialInstance = buttonText.fontMaterial;
            textMaterialInstance.shader = Shader.Find("TextMeshPro/Distance Field");
            textMaterialInstance.EnableKeyword("GLOW_ON");
            textMaterialInstance.SetColor(ShaderUtilities.ID_GlowColor, glowColor);
            textMaterialInstance.SetFloat(ShaderUtilities.ID_GlowOuter, glowOuter);
            textMaterialInstance.SetFloat(ShaderUtilities.ID_GlowOffset, 0f);
            textMaterialInstance.SetFloat(ShaderUtilities.ID_GlowPower, 0f);
        }
    }

    private void Update()
    {
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * animationSpeed);

        if (buttonText != null)
            buttonText.color = Color.Lerp(buttonText.color, targetTextColor, Time.unscaledDeltaTime * animationSpeed);

        if (textMaterialInstance != null)
        {
            currentGlow = Mathf.Lerp(currentGlow, targetGlow, Time.unscaledDeltaTime * animationSpeed);
            textMaterialInstance.SetFloat(ShaderUtilities.ID_GlowPower, currentGlow);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        targetScale = initialScale * hoverScale;
        targetTextColor = hoverTextColor;
        targetGlow = maxGlowPower;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        targetScale = initialScale;
        targetTextColor = normalTextColor;
        targetGlow = 0f;
    }

    private void OnDisable()
    {
        transform.localScale = initialScale;
        targetScale = initialScale;
        targetTextColor = normalTextColor;
        currentGlow = 0f;
        targetGlow = 0f;

        if (buttonText != null)
            buttonText.color = normalTextColor;

        if (textMaterialInstance != null)
            textMaterialInstance.SetFloat(ShaderUtilities.ID_GlowPower, 0f);
    }
}


