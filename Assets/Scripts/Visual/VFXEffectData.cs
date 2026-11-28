using System;
using UnityEngine;

// данные одного VFX-эффекта
[Serializable]
public class VFXEffectData
{
    [SerializeField] private string key;

    [Header("Партикл")]
    [Tooltip("Объект на сцене (включается/выключается) или префаб (инстанцируется)")]
    [SerializeField] private GameObject vfx;
    [Tooltip("Через сколько партикл выключается или уничтожается")]
    [SerializeField, Min(0.1f)] private float lifetime = 1.5f;

    [Header("Пост-процессинг")]
    [SerializeField] private VFXPostProcessSettings postProcess = new();

    public string Key => key;
    public GameObject Vfx => vfx;
    public float Lifetime => lifetime;
    public VFXPostProcessSettings PostProcess => postProcess;
}

// настройки временного изменения пост-процессинга для эффекта.
[Serializable]
public class VFXPostProcessSettings
{
    [SerializeField] private bool enabled = true;
    [SerializeField, Min(0.1f)] private float duration = 0.6f;

    [Header("Хроматическая аберрация")]
    [SerializeField, Range(0f, 1f)] private float chromaticAberration = 1f;

    [Header("Искажение линзы")]
    [Tooltip("Минус - экран сжимается, плюс - выпучивается")]
    [SerializeField, Range(-1f, 1f)] private float lensDistortion = -0.4f;

    [Header("Цветокоррекция")]
    [Tooltip("Пик вспышки Post Exposure в стробоскопе")]
    [SerializeField] private float postExposure = 2.5f;
    [Tooltip("Сдвиг оттенка в синий/фиолетовый, градусы")]
    [SerializeField, Range(-180f, 180f)] private float hueShift = 45f;
    [Tooltip("Сколько секунд в начале эффекта длится стробоскоп")]
    [SerializeField, Min(0f)] private float strobeDuration = 0.25f;

    public bool Enabled => enabled;
    public float Duration => duration;
    public float ChromaticAberration => chromaticAberration;
    public float LensDistortion => lensDistortion;
    public float PostExposure => postExposure;
    public float HueShift => hueShift;
    public float StrobeDuration => strobeDuration;
}
