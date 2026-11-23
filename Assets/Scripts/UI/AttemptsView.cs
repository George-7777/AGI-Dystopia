using TMPro;
using UnityEngine;

// Показывает количество оставшихся попыток.
public sealed class AttemptsView : MonoBehaviour
{
    [SerializeField] private PlayerController player;
    [SerializeField] private TMP_Text attemptsText;

    [Header("Формат")]
    [SerializeField] private string format = "ПОПЫТКИ: {0} / {1}";

    private AttemptsModel _attempts;

    private void Awake()
    {
        if (player == null)
            player = GetComponentInParent<PlayerController>();
        if (player == null)
            player = FindFirstObjectByType<PlayerController>();

        if (attemptsText == null)
        {
            attemptsText = TmpLabelFactory.Create(
                transform,
                "AttemptsText",
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -24f),
                new Vector2(420f, 60f),
                TextAlignmentOptions.Center);
        }
    }

    private void Start()
    {
        TryBind();
    }

    private void OnDestroy()
    {
        if (_attempts != null)
            _attempts.Changed -= OnAttemptsChanged;
    }

    private void TryBind()
    {
        if (player == null || player.Model == null)
            return;

        _attempts = player.Model.Attempts;
        _attempts.Changed -= OnAttemptsChanged;
        _attempts.Changed += OnAttemptsChanged;
        Refresh(_attempts.Current, _attempts.Max);
    }

    private void OnAttemptsChanged(int current)
    {
        Refresh(current, _attempts != null ? _attempts.Max : 0);
    }

    private void Refresh(int current, int max)
    {
        if (attemptsText != null)
            attemptsText.text = string.Format(format, current, max);
    }
}
