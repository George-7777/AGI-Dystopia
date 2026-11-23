using TMPro;
using UnityEngine;

// Показывает счет текущего раунда и общий счет за всю игру.
public sealed class CurrencyView : MonoBehaviour
{
    [SerializeField] private PlayerController player;
    [SerializeField] private TMP_Text roundScoreText;
    [SerializeField] private TMP_Text totalScoreText;

    [Header("Формат")]
    [SerializeField] private string roundScoreFormat = "РАУНД: {0}";
    [SerializeField] private string totalScoreFormat = "ВСЕГО: {0}";

    private CurrencyModel _currency;

    private void Awake()
    {
        if (player == null)
            player = GetComponentInParent<PlayerController>();
        if (player == null)
            player = FindFirstObjectByType<PlayerController>();

        if (roundScoreText == null)
            roundScoreText = CreateLabel(
                "RoundScoreText",
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(24f, -24f),
                TextAlignmentOptions.Left);

        if (totalScoreText == null)
            totalScoreText = CreateLabel(
                "TotalScoreText",
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-24f, -24f),
                TextAlignmentOptions.Right);
    }

    private void Start()
    {
        TryBind();
        Refresh();
    }

    private void OnDestroy()
    {
        if (_currency != null)
            _currency.Changed -= Refresh;
    }

    private void TryBind()
    {
        if (player == null || player.Model == null)
            return;

        _currency = player.Model.Currency;
        _currency.Changed -= Refresh;
        _currency.Changed += Refresh;
    }

    private void Refresh()
    {
        if (_currency == null)
            return;

        if (roundScoreText != null)
            roundScoreText.text = string.Format(roundScoreFormat, _currency.RoundScore);

        if (totalScoreText != null)
            totalScoreText.text = string.Format(totalScoreFormat, _currency.TotalScore);
    }

    private TMP_Text CreateLabel(
        string name,
        Vector2 anchor,
        Vector2 pivot,
        Vector2 position,
        TextAlignmentOptions alignment)
    {
        return TmpLabelFactory.Create(
            transform,
            name,
            anchor,
            pivot,
            position,
            new Vector2(420f, 60f),
            alignment);
    }
}
