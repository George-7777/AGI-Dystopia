using UnityEngine;

// Товар: перчатки. Компенсирует часть удара тока,
// из-за чего тряска после удара понижается.
[CreateAssetMenu(menuName = "Shop/Items/Gloves", fileName = "Gloves")]
public sealed class GlovesItem : Item
{
    [Tooltip("На сколько снижается множитель тряски от удара током. 0.5 — удар раскачивает вдвое слабее.")]
    [SerializeField, Range(0f, 1f)] private float shockFactor = 0.5f;

    [Tooltip("Длительность в секундах. -1 — бессрочно.")]
    [SerializeField, Min(-1f)] private float duration = -1f;

    public override void Apply()
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player == null || player.Model == null)
            return;

        ShakeModel shake = player.Model.Shake;
        ItemEffectRunner.ApplyShockFactor(shake, 1f - shockFactor, duration);

        Debug.Log($"[Shop] Куплено: {DisplayName} (удар током слабее на {shockFactor:P0})");
    }
}
