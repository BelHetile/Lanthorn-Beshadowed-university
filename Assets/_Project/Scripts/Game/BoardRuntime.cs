using UnityEngine;

namespace ARTD.Game
{
    public class BoardRuntime : MonoBehaviour
    {
        [SerializeField] Vector3[] m_Path;
        [SerializeField] Transform m_Units;
        [SerializeField] Transform m_Effects;
        [SerializeField] Transform m_Castle;
        [SerializeField] Transform m_Portal;
        [SerializeField] BuildPad[] m_Pads;

        float[] m_Cumulative;
        float m_Length;
        Collider m_Ground;

        public Transform units => m_Units;
        public Transform effects => m_Effects;
        public Transform castle => m_Castle;
        public Transform portal => m_Portal;
        public BuildPad[] pads => m_Pads;
        public float pathLength => m_Length;
        public Collider ground
        {
            get
            {
                if (m_Ground == null)
                    m_Ground = transform.Find("Content/Base")?.GetComponent<Collider>();
                return m_Ground;
            }
        }

        public float scale => transform.lossyScale.x;

        void Awake() => BuildPath();

        public void SetLayout(Vector3[] path, BuildPad[] pads, Transform castle, Transform portal)
        {
            m_Path = path;
            m_Pads = pads;
            m_Castle = castle;
            m_Portal = portal;
            m_Cumulative = null;
            BuildPath();
        }

        void BuildPath()
        {
            if (m_Path == null || m_Path.Length < 2)
                return;
            m_Cumulative = new float[m_Path.Length];
            for (int i = 1; i < m_Path.Length; i++)
                m_Cumulative[i] = m_Cumulative[i - 1] + Vector3.Distance(m_Path[i - 1], m_Path[i]);
            m_Length = m_Cumulative[^1];
        }

        public Vector3 PointAt(float distance, out Vector3 direction)
        {
            if (m_Cumulative == null)
                BuildPath();

            distance = Mathf.Clamp(distance, 0f, m_Length);
            for (int i = 1; i < m_Path.Length; i++)
            {
                if (distance <= m_Cumulative[i] || i == m_Path.Length - 1)
                {
                    float seg = m_Cumulative[i] - m_Cumulative[i - 1];
                    float t = seg > 1e-5f ? (distance - m_Cumulative[i - 1]) / seg : 1f;
                    direction = (m_Path[i] - m_Path[i - 1]).normalized;
                    return Vector3.Lerp(m_Path[i - 1], m_Path[i], t);
                }
            }

            direction = Vector3.forward;
            return m_Path[^1];
        }

        public Vector3 LocalToWorld(Vector3 local) => m_Units.TransformPoint(local);

        public float DistanceToRoad(Vector3 world, out Vector3 nearestWorld)
        {
            nearestWorld = world;
            if (m_Path == null || m_Path.Length < 2 || m_Units == null)
                return float.MaxValue;
            var p = m_Units.InverseTransformPoint(world);
            var flat = new Vector2(p.x, p.z);
            float best = float.MaxValue;
            Vector3 bestLocal = p;
            for (int i = 1; i < m_Path.Length; i++)
            {
                var a = m_Path[i - 1];
                var b = m_Path[i];
                var ab = new Vector2(b.x - a.x, b.z - a.z);
                float t = ab.sqrMagnitude > 1e-8f ? Mathf.Clamp01(Vector2.Dot(flat - new Vector2(a.x, a.z), ab) / ab.sqrMagnitude) : 0f;
                var q = Vector3.Lerp(a, b, t);
                float d = (new Vector2(q.x, q.z) - flat).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    bestLocal = q;
                }
            }
            nearestWorld = m_Units.TransformPoint(bestLocal);
            var diff = nearestWorld - world;
            diff -= transform.up * Vector3.Dot(diff, transform.up);
            return diff.magnitude;
        }

        void OnDrawGizmos()
        {
            if (m_Path == null || m_Units == null)
                return;
            Gizmos.color = Color.yellow;
            for (int i = 1; i < m_Path.Length; i++)
                Gizmos.DrawLine(m_Units.TransformPoint(m_Path[i - 1]), m_Units.TransformPoint(m_Path[i]));
        }
    }
}
