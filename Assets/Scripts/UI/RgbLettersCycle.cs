using System.Collections;
using UnityEngine;
using TMPro;

public class RgbLettersCycle : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private float cycleInterval = 0.5f;
    [SerializeField] private int lettersCount = 3;

    private Color32[] palette = new Color32[]
    {
        new Color32(255, 0, 0, 255),
        new Color32(0, 255, 0, 255),
        new Color32(0, 80, 255, 255)
    };

    private int step;

    private void Awake()
    {
        if (titleText == null)
            titleText = GetComponent<TextMeshProUGUI>();
    }

    private void OnEnable()
    {
        StartCoroutine(CycleColors());
    }

    private IEnumerator CycleColors()
    {
        WaitForSecondsRealtime wait = new WaitForSecondsRealtime(cycleInterval);

        while (true)
        {
            ApplyColors();
            step = (step + 1) % palette.Length;
            yield return wait;
        }
    }

    private void ApplyColors()
    {
        if (titleText == null) return;

        titleText.ForceMeshUpdate();
        TMP_TextInfo textInfo = titleText.textInfo;

        int count = Mathf.Min(lettersCount, textInfo.characterCount);

        for (int i = 0; i < count; i++)
        {
            TMP_CharacterInfo charInfo = textInfo.characterInfo[i];
            if (!charInfo.isVisible) continue;

            int materialIndex = charInfo.materialReferenceIndex;
            int vertexIndex = charInfo.vertexIndex;
            Color32[] vertexColors = textInfo.meshInfo[materialIndex].colors32;

            Color32 c = palette[(i + step) % palette.Length];

            vertexColors[vertexIndex + 0] = c;
            vertexColors[vertexIndex + 1] = c;
            vertexColors[vertexIndex + 2] = c;
            vertexColors[vertexIndex + 3] = c;
        }

        titleText.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
    }
}
