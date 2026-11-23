using UnityEngine;
using UnityEngine.UI;

// Показывает остаток времени текущего уровня.
public sealed class TimerView : MonoBehaviour
{
    [SerializeField] private RoundController roundController;
    [SerializeField] private Slider slider;

    [Header("Подсветка нехватки времени")]
    [SerializeField] private Color barFillColor = new(0.2f, 0.85f, 0.3f);
    [SerializeField] private Color barLowTimeColor = Color.red;
    [SerializeField, Range(0f, 1f)] private float lowTimeThreshold = 0.25f;

    private LevelModel _levelModel;
    private Image _fillImage;

    private void Awake()
    {
        if (roundController == null)
            roundController = GetComponentInParent<RoundController>();
        if (roundController == null)
            roundController = FindFirstObjectByType<RoundController>();

        if (roundController == null)
        {
            Debug.LogError($"[{name}] Не назначен RoundController!", this);
            enabled = false;
            return;
        }

        if (slider == null)
        {
            Debug.LogError($"[{name}] Не назначен Slider!", this);
            enabled = false;
            return;
        }

        if (slider.fillRect != null)
            _fillImage = slider.fillRect.GetComponent<Image>();
    }

    private void OnEnable()
    {
        if (roundController != null)
        {
            roundController.LevelStarted += OnLevelStarted;
            roundController.LevelEnded += OnLevelEnded;
        }

        Hide();
    }

    private void OnDisable()
    {
        if (roundController != null)
        {
            roundController.LevelStarted -= OnLevelStarted;
            roundController.LevelEnded -= OnLevelEnded;
        }
    }

    private void Start()
    {
        if (roundController != null && roundController.CurrentLevel != null)
            OnLevelStarted(roundController.CurrentLevel);
    }

    private void Update()
    {
        if (_levelModel != null && _levelModel.IsTimerRunning)
            Refresh();
    }

    private void OnLevelStarted(LevelController level)
    {
        _levelModel = level != null ? level.Model : null;

        if (_levelModel == null)
        {
            Hide();
            return;
        }

        Show();
        Refresh();
    }

    private void OnLevelEnded()
    {
        _levelModel = null;
        Hide();
    }

    private void Refresh()
    {
        if (slider == null || _levelModel == null)
            return;

        float fraction = _levelModel.RemainingFraction;
        slider.normalizedValue = fraction;

        if (_fillImage != null)
            _fillImage.color = fraction <= lowTimeThreshold ? barLowTimeColor : barFillColor;
    }

    private void Show()
    {
        if (slider != null)
            slider.gameObject.SetActive(true);
    }

    private void Hide()
    {
        if (slider != null)
            slider.gameObject.SetActive(false);
    }
}
