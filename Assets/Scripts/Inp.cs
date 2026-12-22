using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

// Petite couche d'entrees : fonctionne avec l'ancien Input Manager ET avec le nouvel Input System.
// Les autres scripts appellent seulement Inp.xxx (une seule responsabilite : lire le clavier/souris).
public static class Inp
{
#if ENABLE_LEGACY_INPUT_MANAGER
    public static bool GetKey(KeyCode k) => Input.GetKey(k);
    public static bool GetKeyDown(KeyCode k) => Input.GetKeyDown(k);
    public static bool MouseDown => Input.GetMouseButtonDown(0);
    public static bool MouseHeld => Input.GetMouseButton(0);
    public static bool MouseUp => Input.GetMouseButtonUp(0);
    public static Vector2 MousePos => Input.mousePosition;
#elif ENABLE_INPUT_SYSTEM
    static Key Map(KeyCode k)
    {
        switch (k)
        {
            case KeyCode.W: return Key.W;
            case KeyCode.A: return Key.A;
            case KeyCode.S: return Key.S;
            case KeyCode.D: return Key.D;
            case KeyCode.Q: return Key.Q;
            case KeyCode.E: return Key.E;
            case KeyCode.F: return Key.F;
            case KeyCode.C: return Key.C;
            case KeyCode.Space: return Key.Space;
            case KeyCode.Escape: return Key.Escape;
            case KeyCode.Alpha1: return Key.Digit1;
            case KeyCode.Alpha2: return Key.Digit2;
            case KeyCode.Alpha3: return Key.Digit3;
            default: return Key.None;
        }
    }
    public static bool GetKey(KeyCode k) => Keyboard.current != null && Map(k) != Key.None && Keyboard.current[Map(k)].isPressed;
    public static bool GetKeyDown(KeyCode k) => Keyboard.current != null && Map(k) != Key.None && Keyboard.current[Map(k)].wasPressedThisFrame;
    public static bool MouseDown => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
    public static bool MouseHeld => Mouse.current != null && Mouse.current.leftButton.isPressed;
    public static bool MouseUp => Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame;
    public static Vector2 MousePos => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
    public static bool GetKey(KeyCode k) => false;
    public static bool GetKeyDown(KeyCode k) => false;
    public static bool MouseDown => false;
    public static bool MouseHeld => false;
    public static bool MouseUp => false;
    public static Vector2 MousePos => Vector2.zero;
#endif
}
