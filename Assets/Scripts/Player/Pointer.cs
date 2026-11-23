using System.Runtime.InteropServices;
using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class Pointer : MonoBehaviour
{
    [Header("Зависимости")]
    [SerializeField] private GameScreen screen;
    [SerializeField] private PlayerController player;

    [Header("Настройки")]
    [SerializeField] private Vector2 resetPositionNormalized = new(0.5f, 0.1f);

    private const float TwoPi = Mathf.PI * 2f;
    private float _shakePhase;

    private ShakeModel _shakeModel;

    private void Awake()
    {
        if (screen == null) screen = GetComponentInParent<GameScreen>();
        if (player != null) _shakeModel = player.Model.Shake;

        screen.screenOn += OnScreenOn;
        screen.screenOff += OnScreenOff;
    }

    private void OnDestroy()
    {
        screen.screenOn -= OnScreenOn;
        screen.screenOff -= OnScreenOff;
    }

    private void Start()
    {
        Cursor.visible = false;
    }

    private void Update()
    {
        if (Mouse.current == null || screen == null) return;

        Vector2 mousePosition = Mouse.current.position.ReadValue();
        float onScreenX = (mousePosition.x / Screen.width) * screen.width;
        float onScreenY = (mousePosition.y / Screen.height) * screen.height;

        Vector3 shakeOffset = ComputeShakeOffset();

        transform.position = screen.leftBottomCorner + new Vector3(onScreenX, onScreenY, transform.position.z) + shakeOffset;
    }

    // крутая штука, чтобы трястись. (траектория Лиссажу)
    private Vector3 ComputeShakeOffset()
    {
        if (_shakeModel == null) return Vector3.zero;

        float amplitude = _shakeModel.CurrentAmplitude;
        float speed = _shakeModel.CurrentSpeed;

        if (amplitude <= 0f || speed <= 0f) return Vector3.zero;

        _shakePhase += speed * TwoPi * Time.deltaTime;

        print("[Debug]: " + _shakeModel.CurrentAmplitude);
        print("[Debug]: " + _shakeModel.CurrentSpeed);

        return new Vector3(
            Mathf.Sin(_shakePhase),
            Mathf.Sin(_shakePhase * 1.7f + 0.9f),
            0f
        ) * amplitude;
    }

    public void WarpToResetPosition()
    {
        Vector2 target = new Vector2(
            Screen.width * resetPositionNormalized.x,
            Screen.height * resetPositionNormalized.y
        );
        NativeCursor.TryWarp(target);
    }

    public void OnScreenOn() => OnScreenTurn(true);
    public void OnScreenOff() => OnScreenTurn(false);
    public void OnScreenTurn(bool on) { 
        gameObject.SetActive(on);
        CursorMode(!on);
    }
    public void CursorMode(bool on) => Cursor.visible = on;
}
