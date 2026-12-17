using UnityEngine;
using UnityEngine.InputSystem;

// 입력을 한곳에 모은 도우미 (새 Input System 사용).
public static class Controls
{
    static Keyboard Kb => Keyboard.current;
    static Mouse Ms => Mouse.current;

    public static Vector2 Move
    {
        get
        {
            if (Kb == null) return Vector2.zero;
            float x = (Kb.dKey.isPressed || Kb.rightArrowKey.isPressed ? 1 : 0) - (Kb.aKey.isPressed || Kb.leftArrowKey.isPressed ? 1 : 0);
            float y = (Kb.wKey.isPressed || Kb.upArrowKey.isPressed ? 1 : 0) - (Kb.sKey.isPressed || Kb.downArrowKey.isPressed ? 1 : 0);
            return new Vector2(x, y);
        }
    }

    public static Vector2 MouseScreen => Ms != null ? Ms.position.ReadValue() : Vector2.zero;
    public static bool Vacuum => Ms != null && Ms.leftButton.isPressed;
    public static bool Shoot => Ms != null && Ms.rightButton.isPressed;
    public static float Scroll => Ms != null ? Ms.scroll.ReadValue().y : 0f;

    public static bool Pressed(Key key) => Kb != null && Kb[key].wasPressedThisFrame;

    // 숫자키 1~9: index 0 = 1번 키
    public static bool DigitPressed(int index) => index >= 0 && index < 9 && Pressed(Key.Digit1 + index);
}
