using UnityEngine;

namespace ARTD.Game
{
    public class BuildPad : MonoBehaviour
    {
        [SerializeField] Transform m_TowerAnchor;
        [SerializeField] GameObject m_Highlight;
        [SerializeField] GameObject m_FreeMarker;

        public Tower tower { get; private set; }
        public bool isFree => tower == null;
        public Transform towerAnchor => m_TowerAnchor != null ? m_TowerAnchor : transform;

        public void SetTower(Tower t)
        {
            tower = t;
            if (m_FreeMarker != null)
                m_FreeMarker.SetActive(t == null);
        }

        public void SetHighlighted(bool on)
        {
            if (m_Highlight != null)
                m_Highlight.SetActive(on);
        }

        public void SetFreeMarkerVisible(bool on)
        {
            if (m_FreeMarker != null)
                m_FreeMarker.SetActive(on && tower == null);
        }
    }
}
