using UnityEngine;

namespace ARTD.Game
{
    [RequireComponent(typeof(TextMesh))]
    public class FloatingText : MonoBehaviour
    {
        [SerializeField] float m_Lifetime = 1.1f;
        [SerializeField] float m_Rise = 0.05f;

        TextMesh m_Text;
        Color m_Color;
        float m_Age;
        Vector3 m_Start;
        Camera m_Camera;

        public void Show(string text, Color color)
        {
            m_Text = GetComponent<TextMesh>();
            m_Text.text = text;
            m_Color = color;
            m_Text.color = color;
            m_Start = transform.localPosition;
            m_Camera = Camera.main;
        }

        void LateUpdate()
        {
            m_Age += Time.deltaTime;
            float t = m_Age / m_Lifetime;
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }

            float ease = 1f - (1f - t) * (1f - t);
            transform.localPosition = m_Start + Vector3.up * (m_Rise * ease);
            float pop = t < 0.15f ? Mathf.Lerp(0.6f, 1.15f, t / 0.15f) : Mathf.Lerp(1.15f, 1f, (t - 0.15f) / 0.85f);
            transform.localScale = Vector3.one * pop;

            var c = m_Color;
            c.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
            if (m_Text != null)
                m_Text.color = c;

            if (m_Camera != null)
                transform.rotation = Quaternion.LookRotation(transform.position - m_Camera.transform.position, m_Camera.transform.up);
        }
    }
}
