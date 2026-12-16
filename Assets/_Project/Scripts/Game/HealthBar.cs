using UnityEngine;

namespace ARTD.Game
{
    public class HealthBar : MonoBehaviour
    {
        static readonly int s_Color = Shader.PropertyToID("_Color");

        [SerializeField] Transform m_Fill;
        [SerializeField] Renderer m_FillRenderer;
        [SerializeField] Color m_Full = new(0.35f, 0.9f, 0.35f, 1f);
        [SerializeField] Color m_Empty = new(0.95f, 0.25f, 0.2f, 1f);

        MaterialPropertyBlock m_Block;
        Camera m_Camera;
        float m_Shown = 1f;
        float m_Target = 1f;

        void Awake()
        {
            m_Block = new MaterialPropertyBlock();
            m_Camera = Camera.main;
            Apply(1f);
            gameObject.SetActive(false);
        }

        public void Set(float ratio)
        {
            m_Target = Mathf.Clamp01(ratio);
            if (m_Target < 0.999f && !gameObject.activeSelf)
                gameObject.SetActive(true);
        }

        void LateUpdate()
        {
            if (m_Camera == null)
                m_Camera = Camera.main;

            m_Shown = Mathf.MoveTowards(m_Shown, m_Target, Time.deltaTime * 2f);
            Apply(m_Shown);

            if (m_Camera != null)
                transform.rotation = Quaternion.LookRotation(transform.position - m_Camera.transform.position, m_Camera.transform.up);
        }

        void Apply(float ratio)
        {
            if (m_Fill == null)
                return;
            m_Fill.localScale = new Vector3(Mathf.Max(0.0001f, ratio), 1f, 1f);
            m_Fill.localPosition = new Vector3((ratio - 1f) * 0.5f, 0f, -0.01f);

            if (m_FillRenderer != null)
            {
                m_FillRenderer.GetPropertyBlock(m_Block);
                m_Block.SetColor(s_Color, Color.Lerp(m_Empty, m_Full, ratio));
                m_FillRenderer.SetPropertyBlock(m_Block);
            }
        }
    }
}
