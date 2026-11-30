using System.Collections;
using UnityEngine;

public class MonitorFlicker : MonoBehaviour
{
    [SerializeField] private Renderer screenRenderer;
    [SerializeField][ColorUsage(true, true)] private Color baseEmissionColor = new Color(0.2f, 0.7f, 1f, 1f);
    [SerializeField] private float cycleInterval = 3f;
    [SerializeField] private float flickerDuration = 0.25f;

    private Material screenMaterial;
    private static readonly int EmissionColorID = Shader.PropertyToID("_EmissionColor");

    private void Awake()
    {
        if (screenRenderer == null)
            screenRenderer = GetComponent<Renderer>();

        if (screenRenderer != null)
        {
            screenMaterial = screenRenderer.material;
            screenMaterial.EnableKeyword("_EMISSION");
            screenMaterial.SetColor(EmissionColorID, baseEmissionColor);
        }
    }

    private void OnEnable()
    {
        StartCoroutine(FlickerLoop());
    }

    private IEnumerator FlickerLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(cycleInterval);

            float elapsed = 0f;
            while (elapsed < flickerDuration)
            {
                float intensity = Random.Range(0.05f, 1.4f);
                if (screenMaterial != null)
                    screenMaterial.SetColor(EmissionColorID, baseEmissionColor * intensity);

                float step = Random.Range(0.03f, 0.08f);
                elapsed += step;
                yield return new WaitForSeconds(step);
            }

            if (screenMaterial != null)
                screenMaterial.SetColor(EmissionColorID, baseEmissionColor);
        }
    }
}

