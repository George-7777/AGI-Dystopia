using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// временно меняет пост-процессинг и возвращает исходные значения
public class PostProcessEffect : MonoBehaviour
{
    [SerializeField] private Volume volume;

    private ChromaticAberration _chromatic;
    private LensDistortion _lens;
    private ColorAdjustments _color;
    private float _baseChromatic;
    private float _baseLensDistortion;
    private float _basePostExposure;
    private float _baseHueShift;
    private bool _ready;
    private Coroutine _routine;

    private void OnDisable()
    {
        StopEffect();
    }

    public void Play(VFXPostProcessSettings settings)
    {
        if (settings == null || !settings.Enabled)
            return;

        if (_routine != null)
            StopCoroutine(_routine);

        _routine = StartCoroutine(PlayRoutine(settings));
    }

    private void StopEffect()
    {
        if (_routine != null)
        {
            StopCoroutine(_routine);
            _routine = null;
        }

        Restore();
    }

    private IEnumerator PlayRoutine(VFXPostProcessSettings settings)
    {
        if (!Prepare())
            yield break;

        float elapsed = 0f;

        try
        {
            while (elapsed < settings.Duration)
            {
                float t = elapsed / settings.Duration;
                float falloff = (1f - t);

                _chromatic.intensity.Override(_baseChromatic + settings.ChromaticAberration * falloff);
                _lens.intensity.Override(_baseLensDistortion + settings.LensDistortion * falloff);
                _color.postExposure.Override(_basePostExposure + settings.PostExposure * Strobe(elapsed, settings.StrobeDuration));
                _color.hueShift.Override(_baseHueShift + settings.HueShift * falloff);

                elapsed += Time.deltaTime;
                yield return null;
            }
        }
        finally
        {
            Restore();
            _routine = null;
        }
    }

    private static float Strobe(float elapsed, float strobeDuration)
    {
        if (strobeDuration <= 0f)
            return 0f;

        float period = strobeDuration * 0.5f;
        return elapsed < strobeDuration && elapsed % (period * 2f) < period ? 1f : 0f;
    }

    private bool Prepare()
    {
        if (_ready)
            return true;

        if (volume == null)
            volume = FindFirstObjectByType<Volume>();

        if (volume == null || volume.profile == null)
            return false;

        VolumeProfile profile = volume.profile;

        _chromatic = profile.TryGet(out ChromaticAberration chromatic) ? chromatic : profile.Add<ChromaticAberration>();
        _lens = profile.TryGet(out LensDistortion lens) ? lens : profile.Add<LensDistortion>();
        _color = profile.TryGet(out ColorAdjustments color) ? color : profile.Add<ColorAdjustments>();

        _baseChromatic = _chromatic.intensity.value;
        _baseLensDistortion = _lens.intensity.value;
        _basePostExposure = _color.postExposure.value;
        _baseHueShift = _color.hueShift.value;

        _ready = true;
        return true;
    }

    private void Restore()
    {
        if (!_ready)
            return;

        _chromatic.intensity.Override(_baseChromatic);
        _lens.intensity.Override(_baseLensDistortion);
        _color.postExposure.Override(_basePostExposure);
        _color.hueShift.Override(_baseHueShift);
    }
}
