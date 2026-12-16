using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace ARTD.Core
{
    public static class InputUtil
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void EnableTouch()
        {
            if (!EnhancedTouchSupport.enabled)
                EnhancedTouchSupport.Enable();
        }

        public static bool TryGetTap(out Vector2 screenPosition)
        {
            var touches = Touch.activeTouches;
            if (touches.Count == 1 && touches[0].phase == TouchPhase.Began)
            {
                screenPosition = touches[0].screenPosition;
                return !PointerUtil.IsOverUI(screenPosition);
            }

            if (touches.Count == 0 && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                screenPosition = Mouse.current.position.ReadValue();
                return !PointerUtil.IsOverUI(screenPosition);
            }

            screenPosition = default;
            return false;
        }
    }
}
