using System.Runtime.InteropServices;
using System;
using UnityEngine;
using UnityEngine.InputSystem;

#if UNITY_STANDALONE_WIN
public static class User32
{
    [DllImport("user32.dll")]
    public static extern long GetCursorPos(ref POINT point);

    [DllImport("user32.dll")]
    public static extern long SetCursorPos(int x, int y);

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT
    {
        public int x;
        public int y;
    }
}
#endif

public class Pointer : MonoBehaviour
{
    [SerializeField] private Screen screen;
    [SerializeField] private InputAction pauseAction;

    [Header("Телепорт после смены уровня")]
    [SerializeField] private Vector2 resetPositionNormalized = new(0.5f, 0.1f); // (0..1) от размера экрана: 0.5 = середина по X, 0.1 = у нижнего края

    [Header("Тряска мыши")]
    [SerializeField] private PlayerController player; // источник PlayerModel с CurrentShakeAmplitude / CurrentShakeSpeed

    private const float TwoPi = Mathf.PI * 2f;
    private float _shakePhase; // накопленная фаза колебаний (радианы), чтобы смена частоты не дёргала курсор скачком

    void Awake()
    {
        screen = GetComponentInParent<Screen>();

        if (player == null)
            player = GetComponentInParent<PlayerController>();
        if (player == null)
            player = FindFirstObjectByType<PlayerController>();
    }

    private void Start()
    {
        Cursor.visible = false;
    }

    void Update()
    {
        Vector2 mousePosition = Mouse.current.position.ReadValue();
        float onScreenX = (mousePosition.x / UnityEngine.Screen.width) * screen.width;
        float onScreenY = (mousePosition.y / UnityEngine.Screen.height) * screen.height;

        transform.position = screen.leftBottomCorner + new Vector3(onScreenX, onScreenY, transform.position.z) + ComputeShakeOffset();
    }

    // Смещение от тряски: PlayerModel задаёт амплитуду (мировые единицы) и частоту (Гц).
    private Vector3 ComputeShakeOffset()
    {
        PlayerModel model = player != null ? player.Model : null;
        if (model == null)
            return Vector3.zero;

        float amplitude = model.CurrentShakeAmplitude;
        float speed = model.CurrentShakeSpeed;
        if (amplitude <= 0f || speed <= 0f)
            return Vector3.zero;

        // Фаза копится через deltaTime: при смене частоты траектория остаётся непрерывной.
        _shakePhase += speed * TwoPi * Time.deltaTime;

        // Две немного разные частоты по X и Y дают траекторию Лиссажу вместо идеального круга.
        return new Vector3(
            Mathf.Sin(_shakePhase),
            Mathf.Sin(_shakePhase * 1.7f + 0.9f),
            0f
        ) * amplitude;
    }

    private void OnEnable()
    {
        pauseAction.Enable();
        pauseAction.performed += OnPausePressed;
    }

    private void OnDisable()
    {
        pauseAction.performed -= OnPausePressed;
        pauseAction.Disable();
    }

    private void OnPausePressed(InputAction.CallbackContext context)
    {
        Cursor.visible = true;
    }

    // Телепортирует курсор мыши в заданную точку экрана (нормализованные координаты 0..1).
    public void WarpToResetPosition()
    {
        Vector2 target = new Vector2(
            UnityEngine.Screen.width * resetPositionNormalized.x,
            UnityEngine.Screen.height * resetPositionNormalized.y
        );

        TryWarpCursorPosition(target);
    }

    public static bool TryWarpCursorPosition(Vector2 unityScreenPosition) // TODO: в будущем если на линукс портировать, надо будет по другому придумать, как мышку возвращать
    {
#if UNITY_STANDALONE_WIN
        try
        {
            var newUnityCursorPositionFromTopOfScreen = new Vector2Int((int)unityScreenPosition.x, UnityEngine.Screen.height - (int)unityScreenPosition.y);

            User32.POINT _windowsCursorPosition = default;
            User32.GetCursorPos(ref _windowsCursorPosition);
            var currentWindowsCursorPosition = new Vector2Int(_windowsCursorPosition.x, _windowsCursorPosition.y);

            Vector2 mousePos = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;

            var currentUnityCursorPositionFromTopOfScreen = new Vector2Int
            (
                (int)mousePos.x,
                UnityEngine.Screen.height - (int)mousePos.y
            );

            var unityToWindowsOffset = currentWindowsCursorPosition - currentUnityCursorPositionFromTopOfScreen;

            var newWindowsCursorPositionX = newUnityCursorPositionFromTopOfScreen.x + unityToWindowsOffset.x;
            var newWindowsCursorPositionY = newUnityCursorPositionFromTopOfScreen.y + unityToWindowsOffset.y;
            User32.SetCursorPos(newWindowsCursorPositionX, newWindowsCursorPositionY);

            return true;
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            return false;
        }
#else
    return false;
#endif
    }
}
