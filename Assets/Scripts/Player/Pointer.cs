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

    void Awake()
    {
        screen = GetComponentInParent<Screen>();
    }

    void Update()
    {
        Vector2 mousePosition = Mouse.current.position.ReadValue();
        float onScreenX = (mousePosition.x / UnityEngine.Screen.width) * screen.width;
        float onScreenY = (mousePosition.y / UnityEngine.Screen.height) * screen.height;

        transform.position = screen.leftBottomCorner + new Vector3(onScreenX, onScreenY, transform.position.z);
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

            var currentUnityCursorPositionFromTopOfScreen = new Vector2Int
            (
                (int)UnityEngine.Input.mousePosition.x,
                UnityEngine.Screen.height - (int)Input.mousePosition.y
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
