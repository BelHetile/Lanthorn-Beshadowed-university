using UnityEngine;

namespace ARTD.AR
{
    public class BoardSelection : MonoBehaviour
    {
        static readonly int s_Drop = Animator.StringToHash("Drop");

        [SerializeField] GameObject m_SelectionRing;

        public void SetSelected(bool selected)
        {
            if (m_SelectionRing != null)
                m_SelectionRing.SetActive(selected);
        }

        public void PlayPlaced()
        {
            if (TryGetComponent<Animator>(out var animator))
                animator.Play(s_Drop, 0, 0f);
        }
    }
}
