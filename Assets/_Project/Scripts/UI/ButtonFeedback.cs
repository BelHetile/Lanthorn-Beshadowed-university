using UnityEngine;
using UnityEngine.EventSystems;

namespace ARTD.UI
{
    public class ButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IPointerClickHandler
    {
        public void OnPointerClick(PointerEventData eventData) => AudioManager.Click();

        [SerializeField] float m_PressedScale = 0.9f;
        [SerializeField] float m_Stiffness = 300f;
        [SerializeField] float m_Damping = 18f;

        Vector3 m_BaseScale;
        float m_Target = 1f;
        float m_Current = 1f;
        float m_Velocity;

        void Awake() => m_BaseScale = transform.localScale;

        void OnDisable()
        {
            m_Target = m_Current = 1f;
            m_Velocity = 0f;
            transform.localScale = m_BaseScale;
        }

        public void OnPointerDown(PointerEventData eventData) => m_Target = m_PressedScale;
        public void OnPointerUp(PointerEventData eventData) => Release();
        public void OnPointerExit(PointerEventData eventData) => Release();

        void Release()
        {
            if (m_Target == 1f) return;
            m_Target = 1f;
            m_Velocity += 4f;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float force = (m_Target - m_Current) * m_Stiffness - m_Velocity * m_Damping;
            m_Velocity += force * dt;
            m_Current += m_Velocity * dt;
            transform.localScale = m_BaseScale * m_Current;
        }
    }
}
