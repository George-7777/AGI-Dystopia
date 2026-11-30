using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class FnafMenuGlitch : MonoBehaviour
{
    [SerializeField] private RawImage glitchImage;
    [SerializeField] private int textureWidth = 160;
    [SerializeField] private int textureHeight = 90;

    [SerializeField] private float minCycleDelay = 2.5f;
    [SerializeField] private float maxCycleDelay = 6.0f;
    [SerializeField] private float minGlitchDuration = 0.12f;
    [SerializeField] private float maxGlitchDuration = 0.35f;

    [SerializeField][Range(0f, 1f)] private float maxAlpha = 0.35f;
    [SerializeField] private Color tintColor = new Color(0.75f, 1f, 0.75f, 1f);

    private Texture2D noiseTexture;
    private Color32[] pixels;
    private RectTransform rectTransform;

    private void Awake()
    {
        if (glitchImage == null)
            glitchImage = GetComponent<RawImage>();

        rectTransform = GetComponent<RectTransform>();

        noiseTexture = new Texture2D(textureWidth, textureHeight, TextureFormat.RGBA32, false);
        noiseTexture.filterMode = FilterMode.Point;
        noiseTexture.wrapMode = TextureWrapMode.Repeat;
        pixels = new Color32[textureWidth * textureHeight];

        if (glitchImage != null)
        {
            glitchImage.texture = noiseTexture;
            glitchImage.enabled = false;
        }
    }

    private void OnEnable()
    {
        StartCoroutine(GlitchCycle());
    }

    private IEnumerator GlitchCycle()
    {
        while (true)
        {
            yield return new WaitForSecondsRealtime(Random.Range(minCycleDelay, maxCycleDelay));

            float duration = Random.Range(minGlitchDuration, maxGlitchDuration);
            float elapsed = 0f;

            if (glitchImage != null)
                glitchImage.enabled = true;

            while (elapsed < duration)
            {
                GeneratePixelNoise();

                if (glitchImage != null)
                {
                    Color c = tintColor;
                    c.a = Random.Range(maxAlpha * 0.4f, maxAlpha);
                    glitchImage.color = c;
                    glitchImage.uvRect = new Rect(Random.Range(-0.5f, 0.5f), Random.Range(-0.5f, 0.5f), 1f, 1f);
                }

                if (rectTransform != null)
                {
                    float offsetX = Random.Range(-15f, 15f);
                    rectTransform.anchoredPosition = new Vector2(offsetX, 0f);
                }

                float frameStep = Random.Range(0.03f, 0.06f);
                elapsed += frameStep;
                yield return new WaitForSecondsRealtime(frameStep);
            }

            if (glitchImage != null)
                glitchImage.enabled = false;

            if (rectTransform != null)
                rectTransform.anchoredPosition = Vector2.zero;
        }
    }

    private void GeneratePixelNoise()
    {
        for (int y = 0; y < textureHeight; y++)
        {
            bool isScanline = Random.value < 0.18f;
            byte lineBrightness = (byte)Random.Range(40, 230);

            for (int x = 0; x < textureWidth; x++)
            {
                byte val = isScanline ? lineBrightness : (byte)Random.Range(0, 255);
                byte alpha = (Random.value < 0.35f || isScanline) ? (byte)255 : (byte)0;
                pixels[y * textureWidth + x] = new Color32(val, val, val, alpha);
            }
        }

        noiseTexture.SetPixels32(pixels);
        noiseTexture.Apply();
    }

    private void OnDestroy()
    {
        if (noiseTexture != null)
            Destroy(noiseTexture);
    }
}

