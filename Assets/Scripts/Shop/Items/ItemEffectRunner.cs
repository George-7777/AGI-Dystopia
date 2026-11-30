using System.Collections.Generic;
using UnityEngine;

// Тикает статы, у которых нет собственного обновления (DrainSpeed,
// ScoreMultiplier), чтобы временные модификаторы предметов истекали.
// Также возвращает исходный множитель удара током по окончании перчаток.
// Существует в единственном экземпляре, создаётся лениво при первой покупке.
public sealed class ItemEffectRunner : MonoBehaviour
{
    private const string RunnerName = "ItemEffectRunner";

    private static ItemEffectRunner _instance;

    private struct TrackedStat
    {
        public Stat Stat;
        public float EndTime; // время, после которого тикать стат больше не нужно
    }

    private struct ShockEffect
    {
        public ShakeModel Shake;
        public float Factor;
        public float EndTime;
    }

    private readonly List<TrackedStat> _stats = new();
    private readonly List<ShockEffect> _shockEffects = new();

    // Регистрирует стат на тик. duration в секундах, -1 — тикать вечно.
    public static void Track(Stat stat, float duration)
    {
        if (stat == null)
            return;

        GetOrCreate()._stats.Add(new TrackedStat
        {
            Stat = stat,
            EndTime = duration < 0f ? float.MaxValue : Time.time + duration,
        });
    }

    // Временно изменяет множитель тряски от удара током,
    // по окончании возвращает исходное значение.
    public static void ApplyShockFactor(ShakeModel shake, float factor, float duration)
    {
        if (shake == null || Mathf.Approximately(factor, 1f))
            return;

        GetOrCreate()._shockEffects.Add(new ShockEffect
        {
            Shake = shake,
            Factor = factor,
            EndTime = duration < 0f ? float.MaxValue : Time.time + duration,
        });

        shake.ShockMultiplier *= factor;
    }

    private static ItemEffectRunner GetOrCreate()
    {
        if (_instance != null)
            return _instance;

        _instance = new GameObject(RunnerName).AddComponent<ItemEffectRunner>();
        return _instance;
    }

    private void Update()
    {
        float time = Time.time;

        for (int i = _stats.Count - 1; i >= 0; i--)
            _stats[i].Stat.Tick(Time.deltaTime);

        for (int i = _shockEffects.Count - 1; i >= 0; i--)
        {
            if (time < _shockEffects[i].EndTime)
                continue;

            _shockEffects[i].Shake.ShockMultiplier /= _shockEffects[i].Factor;
            _shockEffects.RemoveAt(i);
        }

        for (int i = _stats.Count - 1; i >= 0; i--)
        {
            if (time < _stats[i].EndTime)
                continue;

            _stats.RemoveAt(i);
        }

        if (_stats.Count == 0 && _shockEffects.Count == 0)
            Destroy(gameObject);
    }

    private void OnDestroy()
    {
        // Восстанавливаем множитель, если эффект ещё активен
        // (например, при выгрузке сцены).
        for (int i = 0; i < _shockEffects.Count; i++)
            _shockEffects[i].Shake.ShockMultiplier /= _shockEffects[i].Factor;

        _shockEffects.Clear();
        _stats.Clear();

        if (_instance == this)
            _instance = null;
    }
}
