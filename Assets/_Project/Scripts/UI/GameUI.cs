using System.Linq;
using ARTD.AR;
using ARTD.Core;
using ARTD.Game;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ARTD.UI
{
    public class GameUI : MonoBehaviour
    {
        [Header("Logic")]
        [SerializeField] GameManager m_Game;
        [SerializeField] TowerInteraction m_Interaction;
        [SerializeField] GazeController m_Gaze;
        [SerializeField] BoardPlacementController m_Placement;

        [Header("Top bar")]
        [SerializeField] GameObject m_StatsPanel;
        [SerializeField] Text m_LivesText;
        [SerializeField] Text m_GoldText;
        [SerializeField] Text m_WaveText;
        [SerializeField] Text m_ModeText;

        [Header("Wave controls")]
        [SerializeField] GameObject m_WaveButton;
        [SerializeField] Text m_WaveButtonLabel;
        [SerializeField] GameObject m_SpeedButton;
        [SerializeField] Text m_SpeedLabel;
        [SerializeField] GameObject m_PreviewPanel;
        [SerializeField] Text m_PreviewTitle;
        [SerializeField] GameObject[] m_PreviewSlots;
        [SerializeField] Image[] m_PreviewIcons;
        [SerializeField] Text[] m_PreviewCounts;

        [Header("Build menu")]
        [SerializeField] GameObject m_BuildPanel;
        [SerializeField] Button[] m_BuildButtons;
        [SerializeField] Text[] m_BuildNames;
        [SerializeField] Text[] m_BuildCosts;
        [SerializeField] Image[] m_BuildIcons;

        [Header("Tower menu")]
        [SerializeField] GameObject m_TowerPanel;
        [SerializeField] Image m_TowerIcon;
        [SerializeField] Text m_TowerTitle;
        [SerializeField] Text m_TowerStars;
        [SerializeField] Text m_TowerStats;
        [SerializeField] Button m_UpgradeButton;
        [SerializeField] Text m_UpgradeLabel;
        [SerializeField] Text m_SellLabel;

        [Header("Modals")]
        [SerializeField] GameObject m_PausePanel;
        [SerializeField] Text m_MusicLabel;
        [SerializeField] Text m_SfxLabel;
        [SerializeField] GameObject m_ResultPanel;
        [SerializeField] Text m_ResultTitle;
        [SerializeField] Text m_ResultStats;
        [SerializeField] Text m_ResultRecord;

        [Header("Feedback")]
        [SerializeField] CanvasGroup m_WaveBanner;
        [SerializeField] Text m_WaveBannerText;
        [SerializeField] Text m_WaveBannerSub;
        [SerializeField] Image m_Crosshair;
        [SerializeField] Text m_GazeLabel;
        [SerializeField] Image m_DamageFlash;

        float m_BannerTime = 10f;
        float m_FlashAlpha;
        int m_LastGold = -1;
        float m_GoldPunch;
        int m_LastLives = -1;
        float m_LivesPunch;
        float m_ResultAnim;
        int m_PreviewWave = -1;

        public bool isPanelOpen => (m_BuildPanel != null && m_BuildPanel.activeSelf) || (m_TowerPanel != null && m_TowerPanel.activeSelf);
        public bool isModalOpen => (m_PausePanel != null && m_PausePanel.activeSelf) || (m_ResultPanel != null && m_ResultPanel.activeSelf);

        void Awake()
        {
            for (int i = 0; i < m_BuildButtons.Length; i++)
            {
                int index = i;
                m_BuildButtons[i].onClick.AddListener(() => OnBuild(index));
            }
        }

        void OnEnable()
        {
            if (m_Game != null)
            {
                m_Game.StateChanged += OnStateChanged;
                m_Game.WaveStarted += OnWaveStarted;
                m_Game.WaveCleared += OnWaveCleared;
                m_Game.BaseDamaged += OnBaseDamaged;
                m_Game.PauseChanged += OnPauseChanged;
            }
            if (m_Interaction != null)
                m_Interaction.SelectionChanged += RefreshSelection;
        }

        void OnDisable()
        {
            if (m_Game != null)
            {
                m_Game.StateChanged -= OnStateChanged;
                m_Game.WaveStarted -= OnWaveStarted;
                m_Game.WaveCleared -= OnWaveCleared;
                m_Game.BaseDamaged -= OnBaseDamaged;
                m_Game.PauseChanged -= OnPauseChanged;
            }
            if (m_Interaction != null)
                m_Interaction.SelectionChanged -= RefreshSelection;
        }

        void Start()
        {
            var towers = m_Game.towers;
            for (int i = 0; i < m_BuildButtons.Length; i++)
            {
                bool has = i < towers.Length && towers[i] != null;
                m_BuildButtons[i].gameObject.SetActive(has);
                if (!has) continue;
                m_BuildNames[i].text = towers[i].displayName;
                if (m_BuildIcons[i] != null)
                {
                    m_BuildIcons[i].sprite = towers[i].icon;
                    m_BuildIcons[i].enabled = towers[i].icon != null;
                }
            }

            if (m_ModeText != null)
                m_ModeText.text = m_Game.endless ? "Прилив безумия" : "Кампания";
            SetActive(m_PausePanel, false);
            SetActive(m_ResultPanel, false);
            SetActive(m_BuildPanel, false);
            SetActive(m_TowerPanel, false);
            if (m_WaveBanner != null) m_WaveBanner.alpha = 0f;
            if (m_DamageFlash != null) m_DamageFlash.color = new Color(0.7f, 0.02f, 0.05f, 0f);
            RefreshLabels();
            OnStateChanged(m_Game.state);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool playing = m_Game.isPlaying;
            bool locked = m_Placement != null && m_Placement.state == PlacementState.Locked;
            bool started = m_Game.state != GameState.Placement;
            bool prep = m_Game.state == GameState.Prep && locked;

            SetActive(m_StatsPanel, started);
            SetActive(m_WaveButton, prep);
            SetActive(m_SpeedButton, m_Game.state == GameState.Wave);
            SetActive(m_PreviewPanel, prep && !isPanelOpen);
            if (prep && m_PreviewWave != m_Game.waveIndex)
                RefreshPreview();

            if (started)
            {
                m_LivesText.text = m_Game.lives.ToString();
                m_GoldText.text = m_Game.gold < 10000 ? m_Game.gold.ToString() : $"{m_Game.gold / 1000}K";
                int shownWave = m_Game.endless ? m_Game.waveIndex + 1 : Mathf.Min(m_Game.waveIndex + 1, m_Game.waveCount);
                m_WaveText.text = m_Game.endless ? $"{shownWave}" : $"{shownWave}/{m_Game.waveCount}";

                if (m_LastGold >= 0 && m_Game.gold != m_LastGold)
                    m_GoldPunch = 1f;
                m_LastGold = m_Game.gold;
                m_GoldPunch = Mathf.MoveTowards(m_GoldPunch, 0f, dt * 4f);
                m_GoldText.rectTransform.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(m_GoldPunch * Mathf.PI));

                if (m_LastLives >= 0 && m_Game.lives < m_LastLives)
                    m_LivesPunch = 1f;
                m_LastLives = m_Game.lives;
                m_LivesPunch = Mathf.MoveTowards(m_LivesPunch, 0f, dt * 3f);
                m_LivesText.rectTransform.localScale = Vector3.one * (1f + 0.35f * Mathf.Sin(m_LivesPunch * Mathf.PI));
                m_LivesText.color = Color.Lerp(new Color(1f, 0.92f, 0.86f), new Color(1f, 0.25f, 0.2f), m_LivesPunch);
            }

            if (m_WaveButtonLabel != null && m_Game.state == GameState.Prep)
            {
                string label = $"Волна {m_Game.waveIndex + 1}";
                if (m_Game.prepTimer > 0f)
                    label += $"  <color=#d8b26a>{Mathf.CeilToInt(m_Game.prepTimer)}</color>";
                m_WaveButtonLabel.text = label;
            }
            if (m_SpeedLabel != null)
                m_SpeedLabel.text = m_Game.speed > 1.5f ? "×2" : "×1";

            if (playing)
                RefreshSelection();

            bool gazeMode = m_Game.state == GameState.Wave && locked && !m_Game.paused;
            SetActive(m_Crosshair != null ? m_Crosshair.gameObject : null, gazeMode);
            if (gazeMode && m_Crosshair != null)
            {
                bool onTarget = m_Gaze != null && m_Gaze.target != null;
                var c = onTarget ? new Color(0.45f, 1f, 0.85f, 1f) : new Color(1f, 0.92f, 0.8f, 0.5f);
                m_Crosshair.color = Color.Lerp(m_Crosshair.color, c, 1f - Mathf.Exp(-12f * dt));
                float s = onTarget ? 1.25f + 0.08f * Mathf.Sin(Time.unscaledTime * 10f) : 1f;
                m_Crosshair.rectTransform.localScale = Vector3.Lerp(m_Crosshair.rectTransform.localScale, Vector3.one * s, 1f - Mathf.Exp(-12f * dt));
                m_Crosshair.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Time.unscaledTime * (onTarget ? 90f : 20f));
                if (m_GazeLabel != null)
                {
                    m_GazeLabel.text = onTarget ? $"{m_Gaze.target.definition.displayName} — замедлен взглядом" : string.Empty;
                    m_GazeLabel.rectTransform.rotation = Quaternion.identity;
                }
            }

            if (m_WaveBanner != null)
            {
                m_BannerTime += dt;
                float a = m_BannerTime < 0.3f ? m_BannerTime / 0.3f : m_BannerTime < 2f ? 1f : Mathf.Max(0f, 1f - (m_BannerTime - 2f) / 0.5f);
                m_WaveBanner.alpha = a;
                float scale = m_BannerTime < 0.3f ? Mathf.Lerp(1.4f, 1f, Mathf.SmoothStep(0f, 1f, m_BannerTime / 0.3f)) : 1f + (m_BannerTime - 0.3f) * 0.015f;
                m_WaveBanner.transform.localScale = Vector3.one * scale;
            }

            if (m_DamageFlash != null)
            {
                m_FlashAlpha = Mathf.MoveTowards(m_FlashAlpha, 0f, dt * 1.5f);
                var fc = m_DamageFlash.color;
                fc.a = m_FlashAlpha;
                m_DamageFlash.color = fc;
                m_DamageFlash.enabled = m_FlashAlpha > 0.001f;
            }

            if (m_ResultPanel != null && m_ResultPanel.activeSelf && m_ResultAnim < 1f)
            {
                m_ResultAnim = Mathf.Min(1f, m_ResultAnim + dt * 3f);
                const float c1 = 1.70158f, c3 = c1 + 1f;
                float t = m_ResultAnim - 1f;
                float eased = 1f + c3 * t * t * t + c1 * t * t;
                m_ResultPanel.transform.GetChild(m_ResultPanel.transform.childCount - 1).localScale = Vector3.one * Mathf.Lerp(0.7f, 1f, eased);
            }
        }

        void RefreshPreview()
        {
            m_PreviewWave = m_Game.waveIndex;
            var wave = m_Game.CurrentWave();
            if (m_PreviewTitle != null)
                m_PreviewTitle.text = $"Волна {m_Game.waveIndex + 1}:";
            var groups = wave == null
                ? new (EnemyDefinition def, int count)[0]
                : wave.groups.Where(g => g.enemy != null).GroupBy(g => g.enemy).Select(g => (def: g.Key, count: g.Sum(x => x.count))).ToArray();
            for (int i = 0; i < m_PreviewSlots.Length; i++)
            {
                bool on = i < groups.Length;
                SetActive(m_PreviewSlots[i], on);
                if (!on) continue;
                m_PreviewIcons[i].sprite = groups[i].def.icon;
                m_PreviewIcons[i].enabled = groups[i].def.icon != null;
                m_PreviewCounts[i].text = groups[i].def.isBoss ? "БОСС" : $"×{groups[i].count}";
                m_PreviewCounts[i].color = groups[i].def.isBoss ? new Color(1f, 0.35f, 0.3f) : new Color(0.95f, 0.9f, 0.8f);
            }
        }

        void RefreshSelection()
        {
            var pad = m_Interaction != null ? m_Interaction.selectedPad : null;
            var tower = m_Interaction != null ? m_Interaction.selectedTower : null;

            SetActive(m_BuildPanel, pad != null);
            SetActive(m_TowerPanel, tower != null);

            if (pad != null)
            {
                var towers = m_Game.towers;
                for (int i = 0; i < m_BuildButtons.Length && i < towers.Length; i++)
                {
                    bool afford = m_Game.CanAfford(towers[i].cost);
                    m_BuildCosts[i].text = towers[i].cost.ToString();
                    m_BuildCosts[i].color = afford ? new Color(1f, 0.85f, 0.45f) : new Color(1f, 0.4f, 0.35f);
                    m_BuildButtons[i].targetGraphic.color = afford ? Color.white : new Color(0.55f, 0.5f, 0.55f, 1f);
                    if (m_BuildIcons[i] != null)
                        m_BuildIcons[i].color = afford ? Color.white : new Color(0.45f, 0.42f, 0.45f, 1f);
                }
            }

            if (tower != null)
            {
                var def = tower.definition;
                if (m_TowerIcon != null)
                {
                    m_TowerIcon.sprite = def.icon;
                    m_TowerIcon.enabled = def.icon != null;
                }
                m_TowerTitle.text = def.displayName;
                if (m_TowerStars != null)
                {
                    int lit = Mathf.Min(tower.level, def.MaxLevel);
                    m_TowerStars.text = $"<color=#f0c860>{new string('★', lit)}</color><color=#5a4a60>{new string('★', def.MaxLevel - lit)}</color>" +
                                        (tower.awakenings > 0 ? $"  <color=#7dff7a>+{tower.awakenings}</color>" : string.Empty);
                }
                string extra = def.kind switch
                {
                    TowerKind.Cannon => $"\nВзрыв: {def.splashRadius * 100f:0} см",
                    TowerKind.Frost => $"\nЗамедление: {def.SlowAt(tower.level) * 100f:0}%",
                    TowerKind.Storm => $"\nЦепь: {def.ChainAt(tower.level)} целей",
                    TowerKind.Plague => $"\nЯд: {def.PoisonAt(tower.level):0}/с, {def.poisonDuration:0} с",
                    _ => string.Empty,
                };
                m_TowerStats.text =
                    $"Урон: <b>{def.DamageAt(tower.level):0}</b>   Скорость: <b>{def.FireRateAt(tower.level):0.0}</b>/с\n" +
                    $"Радиус: <b>{tower.range * 100f:0}</b> см{extra}";

                if (tower.canUpgrade)
                {
                    m_UpgradeLabel.text = $"{(tower.awakening ? "Пробудить" : "Улучшить")}  <color=#f0c860>{tower.upgradeCost}</color>";
                    m_UpgradeButton.interactable = true;
                    m_UpgradeButton.targetGraphic.color = m_Game.CanAfford(tower.upgradeCost) ? Color.white : new Color(0.55f, 0.5f, 0.55f, 1f);
                }
                else
                {
                    m_UpgradeLabel.text = m_Game.endless ? $"Пробуждение с {m_Game.waveCount + 1} волны" : "Максимум";
                    m_UpgradeButton.interactable = false;
                }
                m_SellLabel.text = $"Продать  <color=#f0c860>+{tower.sellValue}</color>";
            }
        }

        void OnStateChanged(GameState state)
        {
            bool result = state == GameState.Victory || state == GameState.Defeat;
            SetActive(m_ResultPanel, result);
            if (state == GameState.Prep)
                m_PreviewWave = -1;
            if (!result)
                return;

            m_ResultAnim = 0f;
            m_BannerTime = 10f;
            m_Interaction?.ClearSelection();
            bool win = state == GameState.Victory;
            if (m_Game.endless)
            {
                m_ResultTitle.text = "БЕЗУМИЕ ПОГЛОТИЛО\nМАЯК";
                m_ResultStats.text =
                    $"Волн пережито: <b>{m_Game.waveIndex}</b>\n" +
                    $"Врагов уничтожено: <b>{m_Game.kills}</b>";
                if (m_ResultRecord != null)
                    m_ResultRecord.text = m_Game.newRecord
                        ? "★ Новый рекорд! ★"
                        : $"Рекорд: {GameSession.bestEndlessWave} волн";
            }
            else
            {
                m_ResultTitle.text = win ? "ПОБЕДА" : "МАЯК ПАЛ";
                int waves = win ? m_Game.waveCount : m_Game.waveIndex;
                m_ResultStats.text =
                    $"Волн отражено: <b>{waves}</b> из {m_Game.waveCount}\n" +
                    $"Врагов уничтожено: <b>{m_Game.kills}</b>\n" +
                    $"Жизней осталось: <b>{m_Game.lives}</b>";
                if (m_ResultRecord != null)
                    m_ResultRecord.text = win ? "Попробуйте «Прилив безумия» в меню" : string.Empty;
            }
        }

        void OnWaveStarted(int index)
        {
            var wave = m_Game.CurrentWave();
            if (wave == null)
                return;
            bool boss = wave.groups.Any(g => g.enemy != null && g.enemy.isBoss);
            var names = wave.groups.Where(g => g.enemy != null).Select(g => g.enemy.displayName).Distinct();
            ShowBanner($"ВОЛНА {index + 1}",
                boss ? "<color=#7dff7a>Спящий пробудился!</color>  " + string.Join(" · ", names) : string.Join(" · ", names));
        }

        void OnWaveCleared(int index)
        {
            if (m_Game.endless || index + 1 < m_Game.waveCount)
                ShowBanner("ВОЛНА ОТБИТА", $"Награда: <color=#f0c860>+{m_Game.waves.ClearBonus(index)}</color> золота");
        }

        void ShowBanner(string title, string subtitle)
        {
            if (m_WaveBannerText != null)
                m_WaveBannerText.text = title;
            if (m_WaveBannerSub != null)
                m_WaveBannerSub.text = subtitle;
            m_BannerTime = 0f;
        }

        void OnBaseDamaged()
        {
            m_FlashAlpha = 0.5f;
#if UNITY_ANDROID && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

        void OnPauseChanged(bool paused) => SetActive(m_PausePanel, paused);

        void OnBuild(int index)
        {
            var towers = m_Game.towers;
            if (index < towers.Length)
                m_Interaction.BuildSelected(towers[index]);
        }

        public void OnStartWave() => m_Game.StartNextWave();
        public void OnSpeed() => m_Game.ToggleSpeed();
        public void OnUpgrade() => m_Interaction.UpgradeSelected();
        public void OnSell() => m_Interaction.SellSelected();
        public void OnCloseSelection() => m_Interaction.ClearSelection();

        public void OnPause() => m_Game.SetPaused(true);
        public void OnResume() => m_Game.SetPaused(false);

        public void OnRestart()
        {
            m_Game.SetPaused(false);
            SetActive(m_ResultPanel, false);
            m_Game.Restart();
        }

        public void OnMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneNames.MainMenu);
        }

        public void OnToggleMusic()
        {
            AudioManager.musicEnabled = !AudioManager.musicEnabled;
            RefreshLabels();
        }

        public void OnToggleSfx()
        {
            AudioManager.sfxEnabled = !AudioManager.sfxEnabled;
            RefreshLabels();
        }

        void RefreshLabels()
        {
            if (m_MusicLabel != null) m_MusicLabel.text = AudioManager.musicEnabled ? "Музыка: вкл" : "Музыка: выкл";
            if (m_SfxLabel != null) m_SfxLabel.text = AudioManager.sfxEnabled ? "Звуки: вкл" : "Звуки: выкл";
        }

        static void SetActive(GameObject go, bool on)
        {
            if (go != null && go.activeSelf != on)
                go.SetActive(on);
        }
    }
}
