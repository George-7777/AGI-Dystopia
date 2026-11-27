using System.Collections;
using UnityEngine;

// переходы и эффекты камеры
public class CameraEffect : MonoBehaviour
{
    // сещения выборок Perlin-шума
    private const float SwaySeedHorizontal = 0.37f;
    private const float SwaySeedVertical = 8.11f;
    private const float SwaySeedRoll = 15.7f;
    private const float ShakeSeedHorizontal = 0f;
    private const float ShakeSeedVertical = 0f;
    private const float ShakeSeedRoll = 7.3f;

    [Header("Модель")]
    [SerializeField] private CameraEffectModel model = new();

    [Header("Зависимости")]
    [SerializeField] private PlayerController player;

    [Header("Сильная тряска (шок)")]
    [SerializeField] private float shakeIntensity = 0.35f;
    [SerializeField] private float shakeDuration = 0.45f;
    [Tooltip("Скорость дрожания сильной тряски")]
    [SerializeField] private float shakeFrequency = 22f;
    [Tooltip("Максимальный крен камеры при сильной тряске, градусов")]
    [SerializeField] private float shakeRollAngle = 3f;

    [Header("Покачивание")]
    [Tooltip("Во сколько раз качание по углам сильнее качания по позиции")]
    [SerializeField] private float swayRotationScale = 40f;

    private VFXManager _vfxManager;
    private RoundController _roundController;
    private ShakeModel _shakeModel;

    private Vector3 _basePosition;
    private Quaternion _baseRotation;
    private Coroutine _moveRoutine;

    private Vector3 _shakePositionOffset;
    private Vector3 _shakeEulerOffset;
    private Coroutine _shakeRoutine;
    private bool _shakeActive;

    // текущие значения покачивания; во время сильной тряски не обновляются.
    private float _swayAmplitude;
    private float _swaySpeed;
    private float _swayTime;

    private void Awake()
    {
        ResolveDependencies();

        _basePosition = transform.position;
        _baseRotation = transform.rotation;
    }

    private void OnEnable()
    {
        if (_roundController == null || _vfxManager == null || _shakeModel == null)
            ResolveDependencies();

        if (_roundController != null)
        {
            _roundController.RoundStarted += OnRoundStarted;
            _roundController.RoundEnded += OnRoundEnded;
        }

        if (_vfxManager != null)
            _vfxManager.EffectPlayed += OnEffectPlayed;
    }

    private void OnDisable()
    {
        if (_roundController != null)
        {
            _roundController.RoundStarted -= OnRoundStarted;
            _roundController.RoundEnded -= OnRoundEnded;
        }

        if (_vfxManager != null)
            _vfxManager.EffectPlayed -= OnEffectPlayed;
    }

    private void LateUpdate()
    {
        UpdateSway();

        _swayTime += Time.deltaTime * _swaySpeed;

        Vector3 swayPosition = new Vector3(
            Mathf.PerlinNoise(_swayTime, SwaySeedHorizontal) * 2f - 1f,
            Mathf.PerlinNoise(_swayTime, SwaySeedVertical) * 2f - 1f,
            0f) * _swayAmplitude;

        Vector3 swayEuler = new Vector3(
            0f,
            0f,
            (Mathf.PerlinNoise(_swayTime, SwaySeedRoll) * 2f - 1f) * _swayAmplitude * swayRotationScale);

        transform.position = _basePosition + swayPosition + _shakePositionOffset;
        transform.rotation = _baseRotation * Quaternion.Euler(swayEuler + _shakeEulerOffset);
    }

    public void MoveTo(CameraAnchor anchor)
    {
        if (anchor == null || anchor.Target == null)
            return;

        if (_moveRoutine != null)
            StopCoroutine(_moveRoutine);

        _moveRoutine = StartCoroutine(MoveRoutine(anchor));
    }

    // читает те же значения, что и курсор
    private void UpdateSway()
    {
        if (_shakeModel == null && player != null && player.Model != null)
            _shakeModel = player.Model.Shake;

        if (_shakeActive || _shakeModel == null)
            return;

        // Параметры камеры считает модель: значения ShakeModel с коэффициентами.
        model.GetSwayParameters(_shakeModel, out _swayAmplitude, out _swaySpeed);
    }

    private void OnRoundStarted()
    {
        MoveTo(model.ScreenPosition);
    }

    private void OnRoundEnded(RoundEndReason roundEndReason)
    {
        MoveTo(model.OverviewPosition);
    }

    private void OnEffectPlayed(VFXEffectData effect)
    {
        StartShake(shakeIntensity, shakeDuration);
    }

    private void StartShake(float intensity, float duration)
    {
        if (intensity <= 0f || duration <= 0f)
            return;

        if (_shakeRoutine != null)
            StopCoroutine(_shakeRoutine);

        _shakeRoutine = StartCoroutine(ShakeRoutine(intensity, duration));
    }

    private IEnumerator ShakeRoutine(float intensity, float duration)
    {
        _shakeActive = true;
        float elapsed = 0f;

        try
        {
            while (elapsed < duration)
            {
                float t = elapsed / duration;
                float falloff = (1f - t) * (1f - t);
                float time = Time.time * shakeFrequency;

                _shakePositionOffset = new Vector3(
                    Mathf.PerlinNoise(time, ShakeSeedHorizontal) * 2f - 1f,
                    Mathf.PerlinNoise(ShakeSeedVertical, time) * 2f - 1f,
                    0f) * (intensity * falloff);

                float roll = (Mathf.PerlinNoise(time, ShakeSeedRoll) * 2f - 1f) * shakeRollAngle * falloff;
                _shakeEulerOffset = new Vector3(0f, 0f, roll);

                elapsed += Time.deltaTime;
                yield return null;
            }
        }
        finally
        {
            _shakePositionOffset = Vector3.zero;
            _shakeEulerOffset = Vector3.zero;
            _shakeRoutine = null;
            _shakeActive = false;
        }
    }

    private IEnumerator MoveRoutine(CameraAnchor anchor)
    {
        Vector3 startPosition = _basePosition;
        Quaternion startRotation = _baseRotation;
        float duration = anchor.MoveDuration;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float t = Mathf.Clamp01(elapsed / duration);
            float ease = t * t * (3f - 2f * t);

            _basePosition = Vector3.Lerp(startPosition, anchor.Target.position, ease);
            _baseRotation = Quaternion.Slerp(startRotation, anchor.Target.rotation, ease);

            elapsed += Time.deltaTime;
            yield return null;
        }

        _basePosition = anchor.Target.position;
        _baseRotation = anchor.Target.rotation;
        _moveRoutine = null;
    }

    private void ResolveDependencies()
    {
        if (player == null)
            player = FindFirstObjectByType<PlayerController>();

        if (_roundController == null)
            _roundController = FindFirstObjectByType<RoundController>();

        if (_vfxManager == null)
            _vfxManager = FindFirstObjectByType<VFXManager>();

        if (_shakeModel == null && player != null && player.Model != null)
            _shakeModel = player.Model.Shake;
    }
}
