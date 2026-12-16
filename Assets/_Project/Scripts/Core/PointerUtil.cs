using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ARTD.Core
{
    public static class PointerUtil
    {
        static readonly List<RaycastResult> s_Results = new();

        public static bool IsOverUI(Vector2 screenPosition)
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null)
                return false;

            var data = new PointerEventData(eventSystem) { position = screenPosition };
            s_Results.Clear();
            eventSystem.RaycastAll(data, s_Results);
            return s_Results.Count > 0;
        }
    }
}
