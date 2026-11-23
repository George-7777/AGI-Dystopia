using UnityEngine;
using UnityEngine.UI;

public class TimerView : MonoBehaviour
{
    [SerializeField] private RoundController roundController;
    [SerializeField] private Slider slider;

    [Header("Подсветка нехватки времени")]
    [SerializeField] private Color barFillColor = new Color(0.2f, 0.85f, 0.3f);
    [SerializeField] private Color barLowTimeColor = Color.red;
    [SerializeField, Range(0f, 1f)] private float lowTimeThreshold = 0.25f; // ниже этой доли времени полоска краснеет

    private LevelModel _levelModel;
    private Image _fillImage;

    private void Awake()
    {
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
            roundController.levelStarted += OnLevelStarted;

            if (roundController.Model != null)
            {
                roundController.levelChanging += OnLevelCompleted;
                roundController.levelStarted += OnLevelStarted;
            }
        }

        Hide();
    }

    private void OnDisable()
    {
        if (roundController != null)
        {
            roundController.levelStarted -= OnLevelStarted;

            if (roundController.Model != null)
            {
                roundController.levelChanging -= OnLevelCompleted;
                roundController.levelStarted -= OnLevelStarted;
            }
        }
    }

    private void Start()
    {
        if (roundController != null && roundController.currentLevel != null)
            OnLevelStarted(roundController.currentLevel);
    }

    private void OnLevelStarted(LevelController level)
    {
        _levelModel = level != null ? level.currentLevel : null;

        if (_levelModel == null)
        {
            Hide();
            return;
        }

        Show();
        Refresh();
    }

    private void OnLevelCompleted()
    {
        _levelModel = null;
        Hide();
    }

    private void Update()
    {
        if (_levelModel != null)
            Refresh();
    }

    private void Refresh()
    {
        if (slider == null || _levelModel == null)
            return;

        float total = Mathf.Max(0.0001f, _levelModel.time);
        float fraction = Mathf.Clamp01(_levelModel.timeLeft / total);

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