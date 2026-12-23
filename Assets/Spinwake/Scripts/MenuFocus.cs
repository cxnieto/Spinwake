using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class MenuFocus : MonoBehaviour
{
    public GameObject first;

    public void Look(GameObject at)
    {
        first = at;
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(first);
    }

    void Update()
    {
        if (!EventSystem.current || EventSystem.current.currentSelectedGameObject) return;
        if (Gamepad.current is { } g && g.leftStick.ReadValue().sqrMagnitude > 0.2f || Keyboard.current is { } k && (k.upArrowKey.isPressed || k.downArrowKey.isPressed || k.tabKey.isPressed))
            EventSystem.current.SetSelectedGameObject(first);
    }
}
