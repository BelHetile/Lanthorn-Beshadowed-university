using ARTD.AR;
using ARTD.Game;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ARTD.UI
{
    public class GameHUD : MonoBehaviour
    {
        [Header("AR")]
        [SerializeField] BoardPlacementController m_Placement;
        [SerializeField] ARVisualsToggle m_Visuals;
        [SerializeField] ARPlaneManager m_PlaneManager;
        [SerializeField] LightEstimationController m_LightEstimation;
        [SerializeField] Camera m_Camera;

        [Header("Game")]
        [SerializeField] GameManager m_Game;
        [SerializeField] GameUI m_GameUI;

        [Header("Texts")]
        [SerializeField] Text m_HintText;
        [SerializeField] CanvasGroup m_HintGroup;
        [SerializeField] Text m_InfoText;
        [SerializeField] Text m_GridButtonLabel;

        [Header("Sea mine")]
        [SerializeField] MineLayer m_Mines;
        [SerializeField] Image m_MineFill;
        [SerializeField] Image m_MineIcon;
        [SerializeField] Text m_MineCount;

        [Header("Contextual buttons")]
        [SerializeField] GameObject m_PlaceButton;
        [SerializeField] GameObject m_ConfirmButton;
        [SerializeField] GameObject m_EditButton;
        [SerializeField] GameObject m_ResetButton;
        [SerializeField] GameObject m_RerollButton;

        string m_TargetHint;
        float m_HintFade = 1f;
        float m_InfoTimer;

        void OnEnable()
        {
            if (m_Visuals != null)
                m_Visuals.VisibilityChanged += OnVisualsChanged;
        }

        void OnDisable()
        {
            if (m_Visuals != null)
                m_Visuals.VisibilityChanged -= OnVisualsChanged;
        }

        void Start() => OnVisualsChanged(m_Visuals == null || m_Visuals.visible);

        void Update()
        {
            UpdateButtons();
            UpdateHint();
            UpdateInfo();
            UpdateMines();

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && m_Game != null)
                m_Game.TogglePause();
        }

        void UpdateButtons()
        {
            var state = m_Placement != null ? m_Placement.state : PlacementState.Scanning;
            bool started = m_Game != null && m_Game.state != GameState.Placement;

            SetActive(m_PlaceButton, state == PlacementState.ReadyToPlace);
            SetActive(m_ConfirmButton, state == PlacementState.Adjusting);
            SetActive(m_EditButton, state == PlacementState.Locked && (!started || m_Game.isPlaying));
            SetActive(m_ResetButton, !started && (state == PlacementState.Adjusting || state == PlacementState.Locked));
            SetActive(m_RerollButton, m_Game != null && m_Game.canReroll &&
                                      (state == PlacementState.Adjusting || (state == PlacementState.Locked && started)));
        }

        void UpdateMines()
        {
            if (m_Mines == null)
                return;
            bool playing = m_Game != null && m_Game.isPlaying;
            int count = m_Mines.mines;
            bool ready = count > 0 || !playing;
            if (m_MineFill != null)
                m_MineFill.fillAmount = playing && count == 0 ? 1f - m_Mines.progress : 0f;
            if (m_MineIcon != null)
            {
                float pulse = playing && count > 0 ? 1f + 0.07f * Mathf.Sin(Time.unscaledTime * 4f) : 1f;
                m_MineIcon.rectTransform.localScale = Vector3.one * pulse;
                m_MineIcon.color = ready ? Color.white : new Color(0.55f, 0.6f, 0.62f, 1f);
            }
            if (m_MineCount != null)
            {
                m_MineCount.text = playing ? $"×{count}" : string.Empty;
                m_MineCount.color = count > 0 ? new Color(0.5f, 1f, 0.92f) : new Color(0.65f, 0.7f, 0.72f);
            }
        }

        void OnVisualsChanged(bool visible)
        {
            if (m_GridButtonLabel != null)
                m_GridButtonLabel.text = visible ? "Сетка: вкл" : "Сетка: выкл";
        }

        void UpdateHint()
        {
            string hint = CurrentHint();

            if (hint != m_TargetHint)
            {
                m_TargetHint = hint;
                m_HintFade = 0f;
            }

            m_HintFade = Mathf.MoveTowards(m_HintFade, 1f, Time.unscaledDeltaTime * 3f);
            if (m_HintText != null && m_HintFade > 0.5f && m_HintText.text != m_TargetHint)
                m_HintText.text = m_TargetHint;

            if (m_HintGroup != null)
            {
                float crossfade = Mathf.Abs(m_HintFade - 0.5f) * 2f;
                bool scanning = m_Placement != null && m_Placement.state == PlacementState.Scanning;
                float pulse = scanning ? 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 3f) : 1f;
                m_HintGroup.alpha = string.IsNullOrEmpty(m_TargetHint) ? 0f : crossfade * pulse;
            }
        }

        string CurrentHint()
        {
            if (m_GameUI != null && (m_GameUI.isPanelOpen || m_GameUI.isModalOpen))
                return string.Empty;

            var session = ARSession.state;
            var placement = m_Placement != null ? m_Placement.state : PlacementState.Scanning;

            switch (session)
            {
                case ARSessionState.None:
                case ARSessionState.CheckingAvailability:
                    return "Проверка поддержки AR…";
                case ARSessionState.Unsupported:
                    return "Это устройство не поддерживает ARCore";
                case ARSessionState.NeedsInstall:
                case ARSessionState.Installing:
                    return "Установка «Сервисов Google Play для AR»…";
                case ARSessionState.Ready:
                case ARSessionState.SessionInitializing:
                    if (placement != PlacementState.Locked)
                        return "Медленно поводите телефоном вокруг, чтобы камера «увидела» пространство";
                    break;
            }

            switch (placement)
            {
                case PlacementState.Scanning:
                    return "Наведите камеру на пол или стол и медленно поводите телефоном";
                case PlacementState.ReadyToPlace:
                    return "Коснитесь экрана, чтобы поставить игровое поле";
                case PlacementState.Adjusting:
                    return "1 палец — двигать поле, 2 пальца — масштаб и поворот.\n«Новый путь» — другая дорога";
            }

            if (m_Game != null && m_Game.state != GameState.Placement)
                return m_Game.Hint();
            return "Поле закреплено якорем — обойдите его, оно останется на месте";
        }

        void UpdateInfo()
        {
            if (m_InfoText == null)
                return;

            m_InfoTimer -= Time.unscaledDeltaTime;
            if (m_InfoTimer > 0f)
                return;
            m_InfoTimer = 0.25f;

            int horizontal = 0, vertical = 0;
            if (m_PlaneManager != null)
            {
                foreach (var plane in m_PlaneManager.trackables)
                {
                    if (plane.alignment == PlaneAlignment.Vertical) vertical++;
                    else if (plane.alignment.IsHorizontal()) horizontal++;
                }
            }

            string tracking = ARSession.notTrackingReason == NotTrackingReason.None
                ? (ARSession.state == ARSessionState.SessionTracking ? "отслеживание" : "ожидание")
                : TrackingReasonText(ARSession.notTrackingReason);

            string light = "—";
            if (m_LightEstimation != null && m_LightEstimation.brightness.HasValue)
                light = $"{m_LightEstimation.brightness.Value:0.00}";

            string distance = "—";
            if (m_Placement != null && m_Placement.board != null && m_Camera != null)
                distance = $"{Vector3.Distance(m_Camera.transform.position, m_Placement.board.transform.position):0.0} м";

            m_InfoText.text =
                $"Трекинг: {tracking}\n" +
                $"Плоскости: {horizontal} гор. / {vertical} верт.\n" +
                $"Свет: {light}   До поля: {distance}";
        }

        static string TrackingReasonText(NotTrackingReason reason)
        {
            switch (reason)
            {
                case NotTrackingReason.Initializing: return "инициализация";
                case NotTrackingReason.Relocalizing: return "восстановление";
                case NotTrackingReason.InsufficientLight: return "мало света";
                case NotTrackingReason.InsufficientFeatures: return "мало деталей";
                case NotTrackingReason.ExcessiveMotion: return "слишком быстро";
                case NotTrackingReason.CameraUnavailable: return "камера недоступна";
                default: return "потерян";
            }
        }

        static void SetActive(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active)
                go.SetActive(active);
        }
    }
}
