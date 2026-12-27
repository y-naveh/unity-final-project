using UnityEngine;
using UnityEngine.InputSystem;

namespace ArenaSurvivor.Core
{
    public static class InputHelper
    {
        public static Vector2 GetMoveInput()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return Vector2.zero;

            Vector2 move = Vector2.zero;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;

            return move.sqrMagnitude > 1f ? move.normalized : move;
        }

        public static bool WasPausePressed()
        {
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        }

        public static bool WasDashPressed()
        {
            bool keyPressed = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
            bool mousePressed = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            return keyPressed || mousePressed;
        }

        public static bool WasIntroSkipPressed()
        {
            Keyboard kb = Keyboard.current;
            bool keyPressed = kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
            bool mousePressed = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            return keyPressed || mousePressed;
        }

        public static bool IsIntroSkipHeld()
        {
            Keyboard kb = Keyboard.current;
            bool keyHeld = kb != null && (kb.spaceKey.isPressed || kb.enterKey.isPressed || kb.numpadEnterKey.isPressed);
            bool mouseHeld = Mouse.current != null && Mouse.current.leftButton.isPressed;
            return keyHeld || mouseHeld;
        }

        public static int GetUpgradeHotkeyIndex()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return -1;

            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) return 0;
            if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) return 1;
            if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) return 2;
            if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) return 3;
            if (kb.digit5Key.wasPressedThisFrame || kb.numpad5Key.wasPressedThisFrame) return 4;
            return -1;
        }
    }
}
