using System.Collections.Generic;
using UnityEngine;

namespace ARTD.Game
{
    [RequireComponent(typeof(LineRenderer))]
    public class LightningBolt : MonoBehaviour
    {
        [SerializeField] float m_Duration = 0.22f;
        [SerializeField] float m_Jitter = 0.006f;
        [SerializeField] int m_SegmentsPerJump = 7;
        [SerializeField] float m_Width = 0.0028f;

        LineRenderer m_Line;
        readonly List<Vector3> m_Anchors = new();
        Vector3[] m_Buffer;
        float m_Time;
        float m_NextFlicker;
        float m_Scale = 1f;
        Color m_Start, m_End;

        void Awake()
        {
            m_Line = GetComponent<LineRenderer>();
            m_Line.useWorldSpace = true;
            m_Start = m_Line.startColor;
            m_End = m_Line.endColor;
        }

        public void Show(IReadOnlyList<Vector3> points, float boardScale)
        {
            m_Anchors.Clear();
            m_Anchors.AddRange(points);
            m_Scale = boardScale;
            m_Buffer = new Vector3[(points.Count - 1) * m_SegmentsPerJump + 1];
            m_Line.positionCount = m_Buffer.Length;
            m_Line.widthMultiplier = m_Width * boardScale;
            Rebuild();
        }

        void Rebuild()
        {
            int k = 0;
            float jitter = m_Jitter * m_Scale;
            for (int i = 0; i < m_Anchors.Count - 1; i++)
            {
                var a = m_Anchors[i];
                var b = m_Anchors[i + 1];
                for (int j = 0; j < m_SegmentsPerJump; j++)
                {
                    float t = (float)j / m_SegmentsPerJump;
                    var p = Vector3.Lerp(a, b, t);
                    if (j > 0)
                        p += Random.insideUnitSphere * jitter * Mathf.Sin(t * Mathf.PI);
                    m_Buffer[k++] = p;
                }
            }
            m_Buffer[k] = m_Anchors[^1];
            m_Line.SetPositions(m_Buffer);
        }

        void Update()
        {
            m_Time += Time.deltaTime;
            if (m_Time >= m_NextFlicker && m_Buffer != null)
            {
                m_NextFlicker = m_Time + 0.045f;
                Rebuild();
            }
            float a = 1f - Mathf.Clamp01(m_Time / m_Duration);
            m_Line.startColor = new Color(m_Start.r, m_Start.g, m_Start.b, m_Start.a * a);
            m_Line.endColor = new Color(m_End.r, m_End.g, m_End.b, m_End.a * a);
            if (m_Time >= m_Duration)
                Destroy(gameObject);
        }
    }
}
