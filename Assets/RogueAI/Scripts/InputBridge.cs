using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
#endif

namespace RogueAI
{
    /// <summary>Reads touch, mouse and keyboard with whichever input system the project uses.</summary>
    public static class InputBridge
    {
        public static bool PointerDown(out Vector2 screenPos)
        {
#if ENABLE_INPUT_SYSTEM
            var p = Pointer.current;
            if (p != null && p.press.isPressed)
            {
                screenPos = p.position.ReadValue();
                return true;
            }
            screenPos = default;
            return false;
#else
            if (Input.touchCount > 0)
            {
                screenPos = Input.GetTouch(0).position;
                return true;
            }
            if (Input.GetMouseButton(0))
            {
                screenPos = Input.mousePosition;
                return true;
            }
            screenPos = default;
            return false;
#endif
        }

        /// <summary>Android's Back button or gesture, which arrives as the Escape key. In the editor, Escape.</summary>
        public static bool BackPressed()
        {
#if ENABLE_INPUT_SYSTEM
#if UNITY_ANDROID && !UNITY_EDITOR
            return backFrame == Time.frameCount;
#else
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#endif
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }

#if ENABLE_INPUT_SYSTEM && UNITY_ANDROID && !UNITY_EDITOR
        // Android's "keyboard" only comes into being with its first key, and the usual
        // pressed-this-frame check misses that one. So Back is read from the events themselves.
        static int backFrame = -1;
        static bool backDown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void WatchBack()
        {
            InputSystem.onEvent += (inputEvent, device) =>
            {
                var keys = device as Keyboard;
                if (keys == null || (!inputEvent.IsA<StateEvent>() && !inputEvent.IsA<DeltaStateEvent>())) return;
                float value;
                if (!keys.escapeKey.ReadValueFromEvent(inputEvent, out value)) return;
                bool down = value >= 0.5f;
                if (down && !backDown) backFrame = Time.frameCount;
                backDown = down;
            };
        }
#endif

        /// <summary>WASD / arrow keys, for testing in the editor.</summary>
        public static Vector2 KeyboardAxis()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k == null) return Vector2.zero;
            float x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f)
                    - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f);
            float y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f)
                    - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f);
            return new Vector2(x, y);
#else
            return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
        }
    }
}
