using Wake.Core;
using UnityEngine;
using UnityEngine.InputSystem;

public static class Controls
{
    static Keyboard K => Keyboard.current;
    static Gamepad G => Gamepad.current;
    static Mouse M => Mouse.current;

    static bool Down(params UnityEngine.InputSystem.Controls.ButtonControl[] b) { foreach (var x in b) if (x != null && x.wasPressedThisFrame) return true; return false; }
    static bool Held(params UnityEngine.InputSystem.Controls.ButtonControl[] b) { foreach (var x in b) if (x != null && x.isPressed) return true; return false; }

    public static bool Jump => Down(K?.spaceKey, G?.buttonSouth);
    public static bool Again => Down(K?.tKey, G?.selectButton);
    public static bool Back => Down(K?.rKey, G?.buttonNorth);
    public static bool Pause => Down(K?.escapeKey, G?.startButton);
    public static bool Leave => Down(K?.escapeKey, G?.buttonEast);

    public static Vector2 Look(float dt)
    {
        var v = M != null ? M.delta.ReadValue() * Save.Look : Vector2.zero;
        if (G != null) v += G.rightStick.ReadValue() * (1800f * Save.Look * dt);
        return Save.Invert ? new Vector2(v.x, -v.y) : v;
    }

    public static Keys Read(float yaw)
    {
        var m = Vector2.zero;
        if (K != null) m = new Vector2((K.dKey.isPressed || K.rightArrowKey.isPressed ? 1 : 0) - (K.aKey.isPressed || K.leftArrowKey.isPressed ? 1 : 0), (K.wKey.isPressed || K.upArrowKey.isPressed ? 1 : 0) - (K.sKey.isPressed || K.downArrowKey.isPressed ? 1 : 0));
        if (G != null) m += G.leftStick.ReadValue();
        m = Vector2.ClampMagnitude(m, 1f);
        return new Keys
        {
            move = new V3(m.x, 0f, m.y).Turn(yaw), yaw = yaw, hold = Held(K?.spaceKey, G?.buttonSouth), walk = Held(K?.leftShiftKey),
            slide = Held(K?.leftCtrlKey, K?.cKey, G?.buttonEast, G?.leftTrigger), hook = Held(K?.eKey, M?.leftButton, M?.rightButton, G?.rightShoulder, G?.rightTrigger)
        };
    }
}
