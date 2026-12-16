using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ARTD.AR
{
    public class PlacementReticle : MonoBehaviour
    {
        [SerializeField] ARRaycastManager m_RaycastManager;
        [SerializeField] ARPlaneManager m_PlaneManager;
        [SerializeField] Transform m_Visual;
        [SerializeField] float m_FollowSpeed = 18f;
        [Tooltip("How far (m) beyond a floor plane's detected area the reticle may still land")]
        [SerializeField] float m_EdgeTolerance = 0.35f;
        [Tooltip("How long (s) a lost hit keeps the last pose")]
        [SerializeField] float m_GraceTime = 0.35f;

        const TrackableType k_Types = TrackableType.PlaneWithinPolygon | TrackableType.PlaneWithinInfinity;

        static readonly List<ARRaycastHit> s_Hits = new();

        bool m_Active = true;
        bool m_HasPose;
        Pose m_Pose;
        ARPlane m_Plane;
        float m_LastHitTime = float.NegativeInfinity;

        public bool hasValidPose => m_Active && m_HasPose;
        public Pose pose => m_Pose;
        public ARPlane plane => m_Plane;

        public void SetActive(bool active)
        {
            m_Active = active;
            if (!active && m_Visual != null)
                m_Visual.gameObject.SetActive(false);
        }

        void Update()
        {
            if (!m_Active)
                return;

            var center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            bool hit = TryRaycastFloor(center, out var hitPose, out var hitPlane);

            if (hit)
            {
                m_LastHitTime = Time.unscaledTime;
                bool wasHidden = !m_HasPose;
                m_Plane = hitPlane;
                m_Pose = hitPose;
                m_HasPose = true;

                if (m_Visual != null)
                {
                    if (wasHidden)
                        m_Visual.SetPositionAndRotation(hitPose.position, hitPose.rotation);
                    else
                    {
                        float t = 1f - Mathf.Exp(-m_FollowSpeed * Time.deltaTime);
                        m_Visual.SetPositionAndRotation(
                            Vector3.Lerp(m_Visual.position, hitPose.position, t),
                            Quaternion.Slerp(m_Visual.rotation, hitPose.rotation, t));
                    }
                }
            }
            else if (Time.unscaledTime - m_LastHitTime > m_GraceTime || m_Plane == null || !IsFloor(m_Plane))
            {
                m_HasPose = false;
                m_Plane = null;
            }

            if (m_Visual != null && m_Visual.gameObject.activeSelf != m_HasPose)
                m_Visual.gameObject.SetActive(m_HasPose);
        }

        public bool TryRaycastFloor(Vector2 screenPosition, out Pose hitPose, out ARPlane hitPlane)
        {
            hitPose = default;
            hitPlane = null;
            if (m_RaycastManager == null || m_PlaneManager == null || !m_RaycastManager.Raycast(screenPosition, s_Hits, k_Types))
                return false;

            foreach (var h in s_Hits)
            {
                if ((h.hitType & TrackableType.PlaneWithinPolygon) == 0)
                    continue;
                var p = m_PlaneManager.GetPlane(h.trackableId);
                if (p != null && IsFloor(p))
                {
                    hitPose = h.pose;
                    hitPlane = p;
                    return true;
                }
            }

            float best = float.MaxValue;
            foreach (var h in s_Hits)
            {
                var p = m_PlaneManager.GetPlane(h.trackableId);
                if (p == null || !IsFloor(p))
                    continue;
                var local = p.transform.InverseTransformPoint(h.pose.position);
                float outside = PlaneLayout.DistanceOutside(new Vector2(local.x, local.z), p.centerInPlaneSpace, p.extents);
                if (outside <= m_EdgeTolerance && outside < best)
                {
                    best = outside;
                    hitPose = h.pose;
                    hitPlane = p;
                }
            }
            return hitPlane != null;
        }

        public static bool IsFloor(ARPlane p) =>
            p != null && p.alignment == PlaneAlignment.HorizontalUp && p.subsumedBy == null && p.trackingState == TrackingState.Tracking;
    }
}
