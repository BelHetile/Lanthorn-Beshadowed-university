using System;
using ARTD.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace ARTD.AR
{
    public class BoardGestures : MonoBehaviour
    {
        [SerializeField] PlacementReticle m_Raycaster;
        [SerializeField] float m_MinScale = 0.4f;
        [SerializeField] float m_MaxScale = 4f;
        [SerializeField] float m_MoveSmoothing = 20f;

        public event Action<Pose, ARPlane> MoveFinished;

        Transform m_Target;

        bool m_Dragging;
        Vector3 m_DragOffset;
        Vector3 m_DragGoal;
        ARPlane m_DragPlane;

        bool m_TwoFinger;
        float m_StartDistance;
        float m_StartAngle;
        Vector3 m_StartScale;
        Quaternion m_StartRotation;

        public void SetTarget(Transform target)
        {
            if (m_Dragging)
                EndDrag();
            m_TwoFinger = false;
            m_Target = target;
            enabled = target != null;
        }

        void Update()
        {
            if (m_Target == null)
                return;

            var touches = Touch.activeTouches;
            if (touches.Count >= 2)
                HandleTwoFingers(touches[0], touches[1]);
            else if (touches.Count == 1)
                HandleOneFinger(touches[0]);
            else
            {
                if (m_TwoFinger) m_TwoFinger = false;
                if (m_Dragging) EndDrag();
                HandleMouse();
            }

            if (m_Dragging)
            {
                float t = 1f - Mathf.Exp(-m_MoveSmoothing * Time.deltaTime);
                m_Target.position = Vector3.Lerp(m_Target.position, m_DragGoal, t);
            }
        }

        void HandleOneFinger(Touch touch)
        {
            if (m_TwoFinger)
            {
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    m_TwoFinger = false;
                return;
            }

            switch (touch.phase)
            {
                case TouchPhase.Began:
                    if (!PointerUtil.IsOverUI(touch.screenPosition))
                        BeginDrag(touch.screenPosition);
                    break;
                case TouchPhase.Moved:
                case TouchPhase.Stationary:
                    if (m_Dragging)
                        UpdateDrag(touch.screenPosition);
                    break;
                case TouchPhase.Ended:
                case TouchPhase.Canceled:
                    if (m_Dragging)
                        EndDrag();
                    break;
            }
        }

        void HandleTwoFingers(Touch a, Touch b)
        {
            if (m_Dragging)
                EndDrag();

            var pa = a.screenPosition;
            var pb = b.screenPosition;
            float distance = Vector2.Distance(pa, pb);
            float angle = Mathf.Atan2(pb.y - pa.y, pb.x - pa.x) * Mathf.Rad2Deg;

            if (!m_TwoFinger)
            {
                if (PointerUtil.IsOverUI(pa) || PointerUtil.IsOverUI(pb))
                    return;
                m_TwoFinger = true;
                m_StartDistance = Mathf.Max(distance, 1f);
                m_StartAngle = angle;
                m_StartScale = m_Target.localScale;
                m_StartRotation = m_Target.localRotation;
                return;
            }

            ApplyScale(m_StartScale.x * distance / m_StartDistance);
            float delta = Mathf.DeltaAngle(m_StartAngle, angle);
            m_Target.localRotation = m_StartRotation * Quaternion.AngleAxis(-delta, Vector3.up);
        }

        void HandleMouse()
        {
            var mouse = Mouse.current;
            if (mouse == null)
                return;

            var pos = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame && !PointerUtil.IsOverUI(pos))
                BeginDrag(pos);
            else if (mouse.leftButton.isPressed && m_Dragging)
                UpdateDrag(pos);
            else if (mouse.leftButton.wasReleasedThisFrame && m_Dragging)
                EndDrag();

            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
                ApplyScale(m_Target.localScale.x * (1f + Mathf.Sign(scroll) * 0.08f));

            if (mouse.rightButton.isPressed)
                m_Target.localRotation *= Quaternion.AngleAxis(mouse.delta.ReadValue().x * 0.4f, Vector3.up);
        }

        void BeginDrag(Vector2 screenPos)
        {
            if (m_Raycaster == null || !m_Raycaster.TryRaycastFloor(screenPos, out var hit, out var plane))
                return;

            m_Dragging = true;
            m_DragPlane = plane;
            m_DragOffset = m_Target.position - hit.position;
            m_DragOffset.y = 0f;
            m_DragGoal = m_Target.position;
        }

        void UpdateDrag(Vector2 screenPos)
        {
            if (m_Raycaster.TryRaycastFloor(screenPos, out var hit, out var plane))
            {
                m_DragGoal = hit.position + m_DragOffset;
                m_DragPlane = plane;
            }
        }

        void EndDrag()
        {
            m_Dragging = false;
            if (m_Target == null)
                return;
            m_Target.position = m_DragGoal;
            MoveFinished?.Invoke(new Pose(m_Target.position, m_Target.rotation), m_DragPlane);
        }

        void ApplyScale(float uniform)
        {
            uniform = Mathf.Clamp(uniform, m_MinScale, m_MaxScale);
            m_Target.localScale = Vector3.one * uniform;
        }
    }
}
