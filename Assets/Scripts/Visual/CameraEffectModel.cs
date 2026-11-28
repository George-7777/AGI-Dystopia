using System;
using UnityEngine;

// модель настроек CameraEffect: данные позиций камеры и подсчёт параметров покачивания
[Serializable]
public class CameraAnchor
{
    [SerializeField] private Transform target;
    [Tooltip("Длительность плавного перехода к позиции, секунд")]
    [SerializeField, Min(0.01f)] private float moveDuration = 1.2f;

    public Transform Target => target;
    public float MoveDuration => moveDuration;
}

[Serializable]
public class CameraEffectModel
{
    [Header("Позиция у экрана (событие начала раунда)")]
    [SerializeField] private CameraAnchor screenPosition = new();

    [Header("Обзорная позиция (событие конца раунда)")]
    [SerializeField] private CameraAnchor overviewPosition = new();

    [Header("Покачивание: коэффициенты от тряски курсора")]
    [Tooltip("Амплитуда камеры = амплитуда курсора * коэффициент")]
    [SerializeField, Min(0f)] private float swayAmplitudeMultiplier = 0.5f;
    [Tooltip("Скорость камеры = скорость курсора * коэффициент")]
    [SerializeField, Min(0f)] private float swaySpeedMultiplier = 1f;

    public CameraAnchor ScreenPosition => screenPosition;
    public CameraAnchor OverviewPosition => overviewPosition;

    public void GetSwayParameters(ShakeModel shake, out float amplitude, out float speed)
    {
        if (shake == null)
        {
            amplitude = 0f;
            speed = 0f;
            return;
        }

        amplitude = shake.CurrentAmplitude * swayAmplitudeMultiplier;
        speed = shake.CurrentSpeed * swaySpeedMultiplier;
    }
}
