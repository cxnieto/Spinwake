using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class MenuFocus : MonoBehaviour
{
    public GameObject first;

    void OnEnable()
    {
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(first);
    }

    void Update()
    {
        if (EventSystem.current && !EventSystem.current.currentSelectedGameObject && Gamepad.current != null &&
            Gamepad.current.leftStick.ReadValue().sqrMagnitude > 0.2f)
            EventSystem.current.SetSelectedGameObject(first);
    }
}
