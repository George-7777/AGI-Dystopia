using UnityEngine;
using UnityEngine.InputSystem;

// TODO: полноценный импут менеджер в будущем можно сделать
public class PauseHandler : MonoBehaviour
{
    [SerializeField] private InputAction pauseAction;
    [SerializeField] private Pointer cursor;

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
        cursor.CursorMode(!Cursor.visible);
    }
}