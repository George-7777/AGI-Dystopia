using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.InputSystem;

public static class NativeCursor
{
#if UNITY_STANDALONE_WIN
    [DllImport("user32.dll")]
    private static extern long GetCursorPos(ref POINT point);

    [DllImport("user32.dll")]
    private static extern long SetCursorPos(int x, int y);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int x; public int y; }
#endif

    public static bool TryWarp(Vector2 unityScreenPosition)
    {
#if UNITY_STANDALONE_WIN
        try
        {
            var targetFromTop = new Vector2Int((int)unityScreenPosition.x, UnityEngine.Screen.height - (int)unityScreenPosition.y);

            POINT winPos = default;
            GetCursorPos(ref winPos);
            var currentWinPos = new Vector2Int(winPos.x, winPos.y);

            Vector2 mousePos = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
            var currentUnityPosFromTop = new Vector2Int((int)mousePos.x, UnityEngine.Screen.height - (int)mousePos.y);

            // компенсация смещения окна (если игра не на весь экран)
            var offset = currentWinPos - currentUnityPosFromTop;

            SetCursorPos(targetFromTop.x + offset.x, targetFromTop.y + offset.y);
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