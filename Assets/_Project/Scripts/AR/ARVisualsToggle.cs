using System;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace ARTD.AR
{
    public class ARVisualsToggle : MonoBehaviour
    {
        [SerializeField] ARPlaneManager m_PlaneManager;
        [SerializeField] ARPointCloudManager m_PointCloudManager;
        [SerializeField] bool m_Visible = true;

        public bool visible => m_Visible;
        public event Action<bool> VisibilityChanged;

        void OnEnable()
        {
            if (m_PlaneManager != null)
                m_PlaneManager.trackablesChanged.AddListener(OnPlanesChanged);
            if (m_PointCloudManager != null)
                m_PointCloudManager.trackablesChanged.AddListener(OnPointCloudsChanged);
        }

        void OnDisable()
        {
            if (m_PlaneManager != null)
                m_PlaneManager.trackablesChanged.RemoveListener(OnPlanesChanged);
            if (m_PointCloudManager != null)
                m_PointCloudManager.trackablesChanged.RemoveListener(OnPointCloudsChanged);
        }

        public void Toggle() => SetVisible(!m_Visible);

        static readonly int s_GridVisible = Shader.PropertyToID("_ARTD_GridVisible");

        void Awake() => Shader.SetGlobalFloat(s_GridVisible, m_Visible ? 1f : 0f);

        public void SetVisible(bool value)
        {
            m_Visible = value;
            Shader.SetGlobalFloat(s_GridVisible, value ? 1f : 0f);

            if (m_PlaneManager != null)
                foreach (var plane in m_PlaneManager.trackables)
                    Apply(plane.gameObject);

            if (m_PointCloudManager != null)
                foreach (var cloud in m_PointCloudManager.trackables)
                    Apply(cloud.gameObject);

            VisibilityChanged?.Invoke(m_Visible);
        }

        public void SetPointCloudVisible(bool value)
        {
            if (m_PointCloudManager == null)
                return;
            foreach (var cloud in m_PointCloudManager.trackables)
                cloud.gameObject.SetActive(value);
            m_PointCloudManager.SetTrackablesActive(value);
        }

        void OnPlanesChanged(ARTrackablesChangedEventArgs<ARPlane> args)
        {
            foreach (var plane in args.added)
                Apply(plane.gameObject);
        }

        void OnPointCloudsChanged(ARTrackablesChangedEventArgs<ARPointCloud> args)
        {
            foreach (var cloud in args.added)
                Apply(cloud.gameObject);
        }

        void Apply(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                if (!(r is MeshRenderer) || go.GetComponent<ARPlane>() == null)
                    r.enabled = m_Visible;
        }
    }
}
