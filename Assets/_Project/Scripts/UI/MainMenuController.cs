using ARTD.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ARTD.UI
{
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] CanvasGroup m_Root;
        [SerializeField] GameObject m_HelpPanel;
        [SerializeField] GameObject m_BestiaryPanel;
        [SerializeField] Text m_MusicLabel;
        [SerializeField] Text m_SfxLabel;
        [SerializeField] Image m_MusicIcon;
        [SerializeField] Image m_SfxIcon;
        [SerializeField] Text m_RecordLabel;
        [SerializeField] RectTransform m_Sigil;
        [SerializeField] Image m_SigilGlow;
        [SerializeField] RectTransform[] m_Stagger;
        [SerializeField] float m_FadeInDuration = 0.5f;

        float m_Time;
        Vector2[] m_StaggerBase;

        void Start()
        {
            Time.timeScale = 1f;
            if (m_Root != null)
                m_Root.alpha = 0f;
            SetPanel(m_HelpPanel, false);
            SetPanel(m_BestiaryPanel, false);
            if (m_Stagger != null)
            {
                m_StaggerBase = new Vector2[m_Stagger.Length];
                for (int i = 0; i < m_Stagger.Length; i++)
                    if (m_Stagger[i] != null)
                        m_StaggerBase[i] = m_Stagger[i].anchoredPosition;
            }
            RefreshLabels();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            m_Time += dt;

            if (m_Root != null)
                m_Root.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(m_Time / Mathf.Max(0.01f, m_FadeInDuration)));

            if (m_Stagger != null && m_StaggerBase != null)
            {
                for (int i = 0; i < m_Stagger.Length; i++)
                {
                    if (m_Stagger[i] == null) continue;
                    float t = Mathf.Clamp01((m_Time - 0.25f - i * 0.08f) / 0.45f);
                    float e = 1f - Mathf.Pow(1f - t, 3f);
                    m_Stagger[i].anchoredPosition = m_StaggerBase[i] + Vector2.down * (1f - e) * 120f;
                    var g = m_Stagger[i].GetComponent<CanvasGroup>();
                    if (g != null) g.alpha = e;
                }
            }

            if (m_Sigil != null)
            {
                m_Sigil.localRotation = Quaternion.Euler(0f, 0f, m_Time * 6f);
                float pulse = 0.85f + 0.15f * Mathf.Sin(m_Time * 1.7f);
                m_Sigil.localScale = Vector3.one * (0.97f + 0.03f * Mathf.Sin(m_Time * 1.1f));
                var img = m_Sigil.GetComponent<Image>();
                if (img != null)
                    img.color = new Color(1f, 1f, 1f, 0.55f * pulse);
            }
            if (m_SigilGlow != null)
                m_SigilGlow.color = new Color(0.12f, 0.6f, 0.25f, 0.35f + 0.12f * Mathf.Sin(m_Time * 1.7f));

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (m_HelpPanel != null && m_HelpPanel.activeSelf)
                    HideHelp();
                else if (m_BestiaryPanel != null && m_BestiaryPanel.activeSelf)
                    HideBestiary();
                else
                    Quit();
            }
        }

        public void PlayCampaign() => Play(GameMode.Campaign);
        public void PlayEndless() => Play(GameMode.Endless);

        void Play(GameMode mode)
        {
            GameSession.mode = mode;
            SceneManager.LoadScene(SceneNames.Game);
        }

        public void ShowHelp() => SetPanel(m_HelpPanel, true);
        public void HideHelp() => SetPanel(m_HelpPanel, false);
        public void ShowBestiary() => SetPanel(m_BestiaryPanel, true);
        public void HideBestiary() => SetPanel(m_BestiaryPanel, false);

        static void SetPanel(GameObject panel, bool on)
        {
            if (panel != null)
                panel.SetActive(on);
        }

        public void ToggleMusic()
        {
            AudioManager.musicEnabled = !AudioManager.musicEnabled;
            RefreshLabels();
        }

        public void ToggleSfx()
        {
            AudioManager.sfxEnabled = !AudioManager.sfxEnabled;
            RefreshLabels();
        }

        void RefreshLabels()
        {
            if (m_MusicLabel != null)
                m_MusicLabel.text = AudioManager.musicEnabled ? "Музыка" : "Без музыки";
            if (m_SfxLabel != null)
                m_SfxLabel.text = AudioManager.sfxEnabled ? "Звуки" : "Без звуков";
            if (m_MusicIcon != null)
                m_MusicIcon.color = AudioManager.musicEnabled ? Color.white : new Color(1f, 1f, 1f, 0.3f);
            if (m_SfxIcon != null)
                m_SfxIcon.color = AudioManager.sfxEnabled ? Color.white : new Color(1f, 1f, 1f, 0.3f);
            if (m_RecordLabel != null)
            {
                int best = GameSession.bestEndlessWave;
                m_RecordLabel.text = best > 0 ? $"Рекорд: {best} {Waves(best)}" : "Сколько волн вы выдержите?";
            }
        }

        static string Waves(int n)
        {
            int m10 = n % 10, m100 = n % 100;
            if (m10 == 1 && m100 != 11) return "волна";
            if (m10 >= 2 && m10 <= 4 && (m100 < 12 || m100 > 14)) return "волны";
            return "волн";
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
