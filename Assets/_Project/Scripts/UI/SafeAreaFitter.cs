using UnityEngine;

namespace ARTD.UI
{
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        Rect m_Applied;
        Vector2Int m_ScreenSize;

        void OnEnable() => Apply();

        void Update()
        {
            if (Screen.safeArea != m_Applied || m_ScreenSize.x != Screen.width || m_ScreenSize.y != Screen.height)
                Apply();
        }

        void Apply()
        {
            var rt = (RectTransform)transform;
            var safe = Screen.safeArea;
            m_Applied = safe;
            m_ScreenSize = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0)
                return;

            rt.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            rt.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
