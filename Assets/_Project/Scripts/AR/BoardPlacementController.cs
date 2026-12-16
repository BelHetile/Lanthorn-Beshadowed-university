using System;
using ARTD.Core;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace ARTD.AR
{
    public enum PlacementState
    {
        Scanning,
        ReadyToPlace,
        Adjusting,
        Locked,
    }

    public class BoardPlacementController : MonoBehaviour
    {
        [SerializeField] ARAnchorManager m_AnchorManager;
        [SerializeField] PlacementReticle m_Reticle;
        [SerializeField] BoardGestures m_Gestures;
        [SerializeField] ARVisualsToggle m_Visuals;
        [SerializeField] Camera m_Camera;
        [SerializeField] GameObject m_BoardPrefab;
        [Tooltip("Board scale right after placement (1 = 0.75 m authored size)")]
        [SerializeField] float m_InitialScale = 1.4f;

        PlacementState m_State = PlacementState.Scanning;
        ARAnchor m_Anchor;
        GameObject m_Board;
        BoardSelection m_Selection;

        public PlacementState state => m_State;
        public GameObject board => m_Board;

        public event Action<PlacementState> StateChanged;

        void OnEnable()
        {
            if (m_Gestures != null)
                m_Gestures.MoveFinished += OnBoardMoved;
        }

        void OnDisable()
        {
            if (m_Gestures != null)
                m_Gestures.MoveFinished -= OnBoardMoved;
        }

        void Start()
        {
            if (m_Gestures != null)
                m_Gestures.SetTarget(null);
            SetState(PlacementState.Scanning, force: true);
        }

        void Update()
        {
            if (m_State == PlacementState.Scanning || m_State == PlacementState.ReadyToPlace)
            {
                SetState(m_Reticle != null && m_Reticle.hasValidPose ? PlacementState.ReadyToPlace : PlacementState.Scanning);

                if (m_State == PlacementState.ReadyToPlace && InputUtil.TryGetTap(out _))
                    PlaceAtReticle();
            }

            if ((m_State == PlacementState.Adjusting || m_State == PlacementState.Locked) && m_Board == null)
                SetState(PlacementState.Scanning);
        }

        public void PlaceAtReticle()
        {
            if (m_BoardPrefab == null || m_Reticle == null || !m_Reticle.hasValidPose)
                return;

            var pose = m_Reticle.pose;
            pose.rotation = FacingCamera(pose.position);

            m_Anchor = CreateAnchor(m_Reticle.plane, pose);
            m_Board = Instantiate(m_BoardPrefab, m_Anchor.transform, false);
            m_Board.name = m_BoardPrefab.name;
            m_Board.transform.localScale = Vector3.one * m_InitialScale;
            m_Selection = m_Board.GetComponentInChildren<BoardSelection>(true);
            if (m_Selection != null)
                m_Selection.PlayPlaced();

            AudioManager.Instance?.PlayUI(AudioManager.Instance.place);
            SetState(PlacementState.Adjusting);
        }

        public void ConfirmPlacement()
        {
            if (m_State == PlacementState.Adjusting)
                SetState(PlacementState.Locked);
        }

        public void EditPlacement()
        {
            if (m_State == PlacementState.Locked)
                SetState(PlacementState.Adjusting);
        }

        public void ResetPlacement()
        {
            if (m_Board != null)
                Destroy(m_Board);
            RemoveAnchor(m_Anchor);
            m_Board = null;
            m_Anchor = null;
            m_Selection = null;
            SetState(PlacementState.Scanning);
        }

        void OnBoardMoved(Pose pose, ARPlane plane)
        {
            if (m_Board == null)
                return;

            var newAnchor = CreateAnchor(plane, new Pose(pose.position, m_Anchor != null ? m_Anchor.transform.rotation : pose.rotation));
            var localRotation = m_Board.transform.localRotation;
            var localScale = m_Board.transform.localScale;

            m_Board.transform.SetParent(newAnchor.transform, false);
            m_Board.transform.localPosition = Vector3.zero;
            m_Board.transform.localRotation = localRotation;
            m_Board.transform.localScale = localScale;

            RemoveAnchor(m_Anchor);
            m_Anchor = newAnchor;
        }

        ARAnchor CreateAnchor(ARPlane plane, Pose pose)
        {
            ARAnchor result = null;

            if (plane != null && m_AnchorManager != null && m_AnchorManager.enabled && m_AnchorManager.subsystem != null)
            {
                try
                {
                    result = m_AnchorManager.AttachAnchor(plane, pose);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[Placement] AttachAnchor failed: {e.Message}");
                }
            }

            if (result == null)
            {
                var go = new GameObject("Board Anchor");
                go.transform.SetPositionAndRotation(pose.position, pose.rotation);
                result = go.AddComponent<ARAnchor>();
            }

            result.gameObject.name = "Board Anchor";
            return result;
        }

        void RemoveAnchor(ARAnchor anchor)
        {
            if (anchor == null)
                return;

            bool removed = false;
            if (m_AnchorManager != null && m_AnchorManager.enabled)
            {
                try { removed = m_AnchorManager.TryRemoveAnchor(anchor); }
                catch (Exception) { removed = false; }
            }

            if (!removed && anchor != null)
                Destroy(anchor.gameObject);
        }

        Quaternion FacingCamera(Vector3 position)
        {
            if (m_Camera == null)
                return Quaternion.identity;

            var toCamera = m_Camera.transform.position - position;
            toCamera.y = 0f;
            if (toCamera.sqrMagnitude < 1e-4f)
                return Quaternion.identity;
            return Quaternion.LookRotation(-toCamera.normalized, Vector3.up);
        }

        void SetState(PlacementState newState, bool force = false)
        {
            if (!force && newState == m_State)
                return;

            m_State = newState;

            bool scanning = newState == PlacementState.Scanning || newState == PlacementState.ReadyToPlace;
            if (m_Reticle != null)
                m_Reticle.SetActive(scanning);
            if (m_Visuals != null)
                m_Visuals.SetPointCloudVisible(scanning);

            if (m_Gestures != null)
                m_Gestures.SetTarget(newState == PlacementState.Adjusting && m_Board != null ? m_Board.transform : null);

            if (m_Selection != null)
                m_Selection.SetSelected(newState == PlacementState.Adjusting);

            StateChanged?.Invoke(m_State);
        }
    }
}
