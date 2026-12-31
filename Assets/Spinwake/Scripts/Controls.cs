using System;
using Wake.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public enum Act { Forward, Left, Back, Right, Jump, Slide, Hook, Walk, Return, Restart }

public static class Controls
{
    static readonly Key[] usual = { Key.W, Key.A, Key.S, Key.D, Key.Space, Key.LeftCtrl, Key.E, Key.LeftShift, Key.R, Key.T };
    static readonly Key[] keys = Load();
    static float rumbleFor;

    static Keyboard K => Keyboard.current;
    static Gamepad G => Gamepad.current;
    static Mouse M => Mouse.current;

    static Key[] Load()
    {
        var all = new Key[usual.Length];
        for (int i = 0; i < all.Length; i++)
        {
            var k = (Key)PlayerPrefs.GetInt("Spinwake.Key." + (Act)i, (int)usual[i]);
            all[i] = Enum.IsDefined(typeof(Key), k) && k != Key.None ? k : usual[i];
        }
        return all;
    }

    // ---- the keys somebody chose --------------------------------------------------------------------

    /// What is written on the key in the keyboard that is plugged in.
    public static string Name(Act a)
    {
        var k = keys[(int)a];
        string s = k switch { Key.Space => L.T("SPACE"), Key.LeftCtrl or Key.RightCtrl => "CTRL", Key.LeftShift or Key.RightShift => "SHIFT", _ => K?[k].displayName };
        return string.IsNullOrEmpty(s) ? k.ToString().ToUpper() : s.ToUpper();
    }

    /// The tips name the usual keys. This says the ones in use instead.
    public static string Told(string tip)
    {
        if (keys[(int)Act.Slide] != Key.LeftCtrl) tip = tip.Replace("Ctrl or C", Name(Act.Slide)).Replace("Ctrl o C", Name(Act.Slide));
        if (keys[(int)Act.Jump] != Key.Space) tip = tip.Replace("Space jumps", Name(Act.Jump) + " jumps").Replace("Espacio salta", Name(Act.Jump) + " salta");
        if (keys[(int)Act.Hook] != Key.E) tip = tip.Replace("hold E ", "hold " + Name(Act.Hook) + " ").Replace("mantén E ", "mantén " + Name(Act.Hook) + " ");
        return tip;
    }

    /// Two actions never share a key: the other one takes the key this one had.
    public static void Set(Act a, Key k)
    {
        int other = Array.IndexOf(keys, k);
        if (other >= 0) Put(other, keys[(int)a]);
        Put((int)a, k);
        PlayerPrefs.Save();
    }

    public static void Usual() { for (int i = 0; i < keys.Length; i++) Put(i, usual[i]); PlayerPrefs.Save(); }

    static void Put(int i, Key k) { keys[i] = k; PlayerPrefs.SetInt("Spinwake.Key." + (Act)i, (int)k); }

    /// The key that went down in this frame, or none. Escape is always the way out.
    public static Key Pressed()
    {
        if (K == null || !K.anyKey.wasPressedThisFrame) return Key.None;
        foreach (var k in K.allKeys) if (k != null && k.wasPressedThisFrame && k.keyCode != Key.Escape) return k.keyCode;
        return Key.None;
    }

    // ---- reading them -------------------------------------------------------------------------------

    static ButtonControl Of(Act a) => K?[keys[(int)a]];
    static bool Down(params ButtonControl[] b) { foreach (var x in b) if (x != null && x.wasPressedThisFrame) return true; return false; }
    static bool Held(params ButtonControl[] b) { foreach (var x in b) if (x != null && x.isPressed) return true; return false; }

    public static bool Jump => Down(Of(Act.Jump), G?.buttonSouth);
    public static bool Again => Down(Of(Act.Restart), G?.selectButton);
    public static bool Back => Down(Of(Act.Return), G?.buttonNorth);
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
        if (K != null) m = new Vector2((Held(Of(Act.Right), K.rightArrowKey) ? 1 : 0) - (Held(Of(Act.Left), K.leftArrowKey) ? 1 : 0), (Held(Of(Act.Forward), K.upArrowKey) ? 1 : 0) - (Held(Of(Act.Back), K.downArrowKey) ? 1 : 0));
        if (G != null) m += G.leftStick.ReadValue();
        m = Vector2.ClampMagnitude(m, 1f);
        bool c = Array.IndexOf(keys, Key.C) < 0;
        return new Keys
        {
            move = new V3(m.x, 0f, m.y).Turn(yaw), yaw = yaw, hold = Held(Of(Act.Jump), G?.buttonSouth), walk = Held(Of(Act.Walk)),
            slide = Held(Of(Act.Slide), c ? K?.cKey : null, G?.buttonEast, G?.leftTrigger), hook = Held(Of(Act.Hook), M?.leftButton, M?.rightButton, G?.rightShoulder, G?.rightTrigger)
        };
    }

    // ---- feeling them -------------------------------------------------------------------------------

    public static void Rumble(float low, float high, float seconds)
    {
        if (G == null || !Save.Rumble) return;
        G.SetMotorSpeeds(low, high);
        rumbleFor = seconds;
    }

    public static void Rest(float dt) { if (rumbleFor > 0f && (rumbleFor -= dt) <= 0f) G?.ResetHaptics(); }
    public static void Still() { rumbleFor = 0f; G?.ResetHaptics(); }
}
