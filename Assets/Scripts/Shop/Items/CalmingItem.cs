using UnityEngine;

// Товар: успокоительное. Понижает тряску рук на заданный процент.
[CreateAssetMenu(menuName = "Shop/Items/Calming", fileName = "Sedative")]
public sealed class CalmingItem : Item
{
    [Tooltip("Понижение тряски в процентах")]
    [SerializeField, Range(0f, 100f)] private float calmPercent = 50f;

    [Tooltip("Длительность в секундах. -1 — бессрочно.")]
    [SerializeField, Min(-1f)] private float duration = -1f;

    public override void Apply()
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player == null || player.Model == null)
            return;

        ShakeModel shake = player.Model.Shake;
        string source = $"item_{Id}";
        float factor = -calmPercent / 100f;

        // Отдельные экземпляры модификатора: RemainingTime у StatModifier
        // общее, один экземпляр нельзя добавлять в два стата.
        // Тряску тикает сама ShakeModel — раннер не нужен.
        shake.Amplitude.Add(new StatModifier(source + "_amp", ModifierKind.PercentAdd, factor, duration));
        shake.Speed.Add(new StatModifier(source + "_spd", ModifierKind.PercentAdd, factor, duration));
    }
}
