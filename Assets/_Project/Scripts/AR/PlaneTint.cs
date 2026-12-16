using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ARTD.AR
{
    [RequireComponent(typeof(ARPlane))]
    public class PlaneTint : MonoBehaviour
    {
        static readonly int s_BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int s_LineColor = Shader.PropertyToID("_LineColor");
        static readonly int s_Visibility = Shader.PropertyToID("_Visibility");
        static readonly int s_StencilRef = Shader.PropertyToID("_StencilRef");

        [SerializeField] Color m_FloorColor = new(0.2f, 0.85f, 1f, 1f);
        [SerializeField] Color m_WallColor = new(1f, 0.6f, 0.2f, 1f);
        [SerializeField] Color m_OtherColor = new(0.8f, 0.8f, 0.8f, 1f);
        [SerializeField] float m_FillAlpha = 0.08f;
        [SerializeField] float m_LineAlpha = 0.6f;
        [SerializeField] float m_FadeInTime = 0.6f;
        [SerializeField] float m_FadeOutTime = 0.25f;

        const float k_LayoutInterval = 0.2f;

        static readonly List<PlaneTint> s_All = new();
        static readonly List<PlaneLayout.Plane> s_Planes = new();
        static PlaneLayout.Result[] s_Results = new PlaneLayout.Result[16];
        static float s_NextLayout;

        ARPlane m_Plane;
        MeshRenderer m_Renderer;
        LineRenderer m_Line;
        MaterialPropertyBlock m_Block;
        Material m_Material;
        Vector2[] m_Boundary = new Vector2[0];
        bool m_Wanted;
        int m_Cluster = -1;
        float m_Fade;

        void Awake()
        {
            m_Plane = GetComponent<ARPlane>();
            m_Renderer = GetComponent<MeshRenderer>();
            m_Line = GetComponent<LineRenderer>();
            m_Block = new MaterialPropertyBlock();
            if (m_Renderer != null && m_Renderer.sharedMaterial != null)
                m_Renderer.sharedMaterial = m_Material = new Material(m_Renderer.sharedMaterial);
        }

        void OnEnable()
        {
            s_All.Add(this);
            s_NextLayout = 0f;
        }

        void OnDisable()
        {
            s_All.Remove(this);
            s_NextLayout = 0f;
        }

        void OnDestroy()
        {
            if (m_Material != null)
                Destroy(m_Material);
        }

        void Update()
        {
            if (Time.unscaledTime >= s_NextLayout)
            {
                s_NextLayout = Time.unscaledTime + k_LayoutInterval;
                Layout();
            }

            float target = m_Wanted ? 1f : 0f;
            float time = m_Wanted ? m_FadeInTime : m_FadeOutTime;
            m_Fade = Mathf.MoveTowards(m_Fade, target, Time.deltaTime / Mathf.Max(0.01f, time));
            float visibility = Mathf.SmoothStep(0f, 1f, m_Fade);

            var color = ColorFor(m_Plane.alignment);
            if (m_Renderer != null)
            {
                m_Renderer.enabled = visibility > 0.001f;
                m_Renderer.GetPropertyBlock(m_Block);
                m_Block.SetColor(s_BaseColor, WithAlpha(color, m_FillAlpha));
                m_Block.SetColor(s_LineColor, WithAlpha(color, m_LineAlpha));
                m_Block.SetFloat(s_Visibility, visibility);
                m_Renderer.SetPropertyBlock(m_Block);
            }

            if (m_Line != null)
                m_Line.startColor = m_Line.endColor = WithAlpha(color, 0.9f * visibility);
        }

        static void Layout()
        {
            s_Planes.Clear();
            foreach (var t in s_All)
                s_Planes.Add(t.Describe());
            if (s_Results.Length < s_Planes.Count)
                s_Results = new PlaneLayout.Result[Mathf.NextPowerOfTwo(s_Planes.Count)];
            PlaneLayout.Solve(s_Planes, s_Results);
            for (int i = 0; i < s_All.Count; i++)
                s_All[i].Apply(s_Results[i]);
        }

        PlaneLayout.Plane Describe()
        {
            var boundary = m_Plane.boundary;
            if (m_Boundary.Length != boundary.Length)
                m_Boundary = new Vector2[boundary.Length];
            if (boundary.IsCreated)
                boundary.CopyTo(m_Boundary);
            var size = m_Plane.size;
            return new PlaneLayout.Plane
            {
                pose = new Pose(transform.position, transform.rotation),
                normal = m_Plane.normal,
                center = m_Plane.center,
                area = size.x * size.y,
                boundary = m_Boundary,
                tracking = m_Plane.trackingState != TrackingState.None,
                subsumed = m_Plane.subsumedBy != null,
            };
        }

        void Apply(PlaneLayout.Result result)
        {
            m_Wanted = result.visible;
            if (result.cluster > 0 && result.cluster != m_Cluster)
            {
                m_Cluster = result.cluster;
                if (m_Material != null)
                    m_Material.SetFloat(s_StencilRef, m_Cluster);
            }
        }

        Color ColorFor(PlaneAlignment alignment)
        {
            if (alignment == PlaneAlignment.HorizontalUp)
                return m_FloorColor;
            if (alignment == PlaneAlignment.Vertical)
                return m_WallColor;
            return m_OtherColor;
        }

        static Color WithAlpha(Color c, float a) => new(c.r, c.g, c.b, a);
    }
}
