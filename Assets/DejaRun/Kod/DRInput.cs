using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// DÉJÀ RUN - Klavye / fare okuma.
// Proje yeni Input System'i kullanıyor; eski Input Manager'a geçilirse de çalışır.
public enum DRTus { Q, Bir, Iki, Uc, Esc, E }

public static class DRInput
{
    public static Vector2 Hareket()
    {
        Vector2 v = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k != null)
        {
            if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y += 1;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y -= 1;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x += 1;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x -= 1;
        }
        var g = Gamepad.current;
        if (g != null && v == Vector2.zero) v = g.leftStick.ReadValue();
#else
        v.x = Input.GetAxisRaw("Horizontal");
        v.y = Input.GetAxisRaw("Vertical");
#endif
        return Vector2.ClampMagnitude(v, 1f);
    }

    public static bool Basildi(DRTus t)
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return false;
        switch (t)
        {
            case DRTus.Q: return k.qKey.wasPressedThisFrame;
            case DRTus.Bir: return k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame;
            case DRTus.Iki: return k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame;
            case DRTus.Uc: return k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame;
            case DRTus.Esc: return k.escapeKey.wasPressedThisFrame;
            case DRTus.E: return k.eKey.wasPressedThisFrame;
        }
        return false;
#else
        switch (t)
        {
            case DRTus.Q: return Input.GetKeyDown(KeyCode.Q);
            case DRTus.Bir: return Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1);
            case DRTus.Iki: return Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2);
            case DRTus.Uc: return Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3);
            case DRTus.Esc: return Input.GetKeyDown(KeyCode.Escape);
            case DRTus.E: return Input.GetKeyDown(KeyCode.E);
        }
        return false;
#endif
    }

    public static bool SolTik()
    {
#if ENABLE_INPUT_SYSTEM
        var m = Mouse.current;
        return m != null && m.leftButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }

    public static bool SolBasili()
    {
#if ENABLE_INPUT_SYSTEM
        var m = Mouse.current;
        return m != null && m.leftButton.isPressed;
#else
        return Input.GetMouseButton(0);
#endif
    }

    public static bool SolBirakildi()
    {
#if ENABLE_INPUT_SYSTEM
        var m = Mouse.current;
        return m != null && m.leftButton.wasReleasedThisFrame;
#else
        return Input.GetMouseButtonUp(0);
#endif
    }

    public static bool SagTik()
    {
#if ENABLE_INPUT_SYSTEM
        var m = Mouse.current;
        return m != null && m.rightButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(1);
#endif
    }

    // Fare bu karede ne kadar oynadı (piksel)
    public static Vector2 FareHareketi()
    {
#if ENABLE_INPUT_SYSTEM
        var m = Mouse.current;
        return m != null ? m.delta.ReadValue() : Vector2.zero;
#else
        return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 10f;
#endif
    }

    public static Vector2 FarePozisyonu()
    {
#if ENABLE_INPUT_SYSTEM
        var m = Mouse.current;
        return m != null ? m.position.ReadValue() : Vector2.zero;
#else
        return Input.mousePosition;
#endif
    }
}
