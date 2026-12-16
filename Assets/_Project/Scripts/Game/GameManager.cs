using System;
using System.Collections;
using ARTD.AR;
using ARTD.Core;
using UnityEngine;

namespace ARTD.Game
{
    public enum GameState
    {
        Placement,
        Prep,
        Wave,
        Victory,
        Defeat,
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] BoardPlacementController m_Placement;
        [SerializeField] WaveSet m_Waves;
        [SerializeField] TowerDefinition[] m_Towers;
        [SerializeField] float m_AutoStartDelay = 20f;

        GameState m_State = GameState.Placement;
        BoardRuntime m_Board;
        Coroutine m_Spawner;
        bool m_Spawning;
        bool m_Paused;
        float m_Speed = 1f;
        float m_PrepTimer = -1f;
        int m_RunSeed;
        bool m_NewRecord;

        public GameState state => m_State;
        public BoardRuntime board => m_Board;
        public TowerDefinition[] towers => m_Towers;
        public WaveSet waves => m_Waves;
        public int gold { get; private set; }
        public int lives { get; private set; }
        public int kills { get; private set; }
        public int waveIndex { get; private set; }
        public int waveCount => m_Waves != null ? m_Waves.waves.Count : 0;
        public bool endless => GameSession.mode == GameMode.Endless;
        public bool newRecord => m_NewRecord;
        public bool paused => m_Paused;
        public float speed => m_Speed;
        public float prepTimer => m_PrepTimer;
        public bool isPlaying => m_State == GameState.Prep || m_State == GameState.Wave;

        public event Action<GameState> StateChanged;
        public event Action<int> WaveStarted;
        public event Action<int> WaveCleared;
        public event Action BaseDamaged;
        public event Action<bool> PauseChanged;

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
        }

        void OnEnable()
        {
            if (m_Placement != null)
                m_Placement.StateChanged += OnPlacementStateChanged;
            Enemy.Killed += OnEnemyKilled;
            Enemy.ReachedBase += OnEnemyReachedBase;
            Enemy.Healed += OnEnemyHealed;
        }

        void OnDisable()
        {
            if (m_Placement != null)
                m_Placement.StateChanged -= OnPlacementStateChanged;
            Enemy.Killed -= OnEnemyKilled;
            Enemy.ReachedBase -= OnEnemyReachedBase;
            Enemy.Healed -= OnEnemyHealed;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            Time.timeScale = 1f;
        }

        void OnPlacementStateChanged(PlacementState placement)
        {
            if (placement == PlacementState.Locked && m_State == GameState.Placement && m_Placement.board != null)
                StartGame(m_Placement.board.GetComponent<BoardRuntime>());
            else if (placement == PlacementState.Scanning && m_State != GameState.Placement)
                ResetToPlacement();

            foreach (var pad in PadsOrEmpty())
                pad.SetFreeMarkerVisible(placement == PlacementState.Locked && isPlaying);
        }

        public void StartGame(BoardRuntime board)
        {
            if (board == null)
                return;
            m_Board = board;
            ClearBoard();
            gold = m_Waves.startGold;
            lives = m_Waves.startLives;
            kills = 0;
            waveIndex = 0;
            m_PrepTimer = -1f;
            m_RunSeed = Environment.TickCount;
            m_NewRecord = false;
            SetPaused(false);
            m_Speed = 1f;
            ApplyTimeScale();
            SetState(GameState.Prep);
            foreach (var pad in PadsOrEmpty())
                pad.SetFreeMarkerVisible(true);
        }

        public void Restart()
        {
            if (m_Board == null)
                return;
            ClearBoard();
            Regenerate(m_Board.gameObject);
            StartGame(m_Board);
        }

        public bool canReroll =>
            (m_State == GameState.Placement && m_Placement != null && m_Placement.board != null) ||
            (m_State == GameState.Prep && waveIndex == 0);

        public void RerollPath()
        {
            if (!canReroll)
                return;
            if (m_State == GameState.Placement)
                Regenerate(m_Placement.board);
            else
                Restart();
            AudioManager.Instance?.PlayUI(AudioManager.Instance.place);
        }

        static void Regenerate(GameObject board)
        {
            var generator = board != null ? board.GetComponent<BoardGenerator>() : null;
            if (generator != null)
                generator.Generate(Environment.TickCount);
        }

        void ResetToPlacement()
        {
            ClearBoard();
            m_Board = null;
            SetPaused(false);
            m_Speed = 1f;
            ApplyTimeScale();
            SetState(GameState.Placement);
        }

        void ClearBoard()
        {
            if (m_Spawner != null)
                StopCoroutine(m_Spawner);
            m_Spawner = null;
            m_Spawning = false;

            foreach (var e in Enemy.Active.ToArray())
                if (e != null) e.Despawn();
            Enemy.Active.Clear();

            if (m_Board == null || m_Board.pads == null)
                return;
            foreach (var pad in m_Board.pads)
            {
                if (pad == null || pad.tower == null) continue;
                Destroy(pad.tower.gameObject);
                pad.SetTower(null);
            }
            if (m_Board.effects != null)
                foreach (Transform child in m_Board.effects)
                    Destroy(child.gameObject);
        }

        void Update()
        {
            if (m_State == GameState.Wave && !m_Spawning && Enemy.Active.Count == 0)
                OnWaveCleared();

            if (m_State == GameState.Prep && m_PrepTimer > 0f && !m_Paused)
            {
                m_PrepTimer -= Time.unscaledDeltaTime;
                if (m_PrepTimer <= 0f)
                    StartNextWave();
            }
        }

        public void StartNextWave()
        {
            if (m_State != GameState.Prep || m_Board == null || (!endless && waveIndex >= waveCount))
                return;
            var wave = CurrentWave();
            if (wave == null)
                return;
            m_PrepTimer = -1f;
            SetState(GameState.Wave);
            m_Spawner = StartCoroutine(SpawnWave(wave, waveIndex));
            AudioManager.Instance?.PlayUI(AudioManager.Instance.waveStart, 0.9f);
            WaveStarted?.Invoke(waveIndex);
        }

        public Wave CurrentWave() => m_Waves != null ? m_Waves.GetWave(waveIndex, endless, m_RunSeed) : null;

        IEnumerator SpawnWave(Wave wave, int index)
        {
            m_Spawning = true;
            const float referenceRoad = 2.5f;
            float roadFactor = Mathf.Clamp(m_Board.pathLength / referenceRoad, 0.72f, 1.2f);
            float hpMul = m_Waves.HealthMultiplier(index) * roadFactor;
            foreach (var group in wave.groups)
            {
                if (group.delay > 0f)
                    yield return new WaitForSeconds(group.delay);
                for (int i = 0; i < group.count; i++)
                {
                    SpawnEnemy(group.enemy, hpMul);
                    yield return new WaitForSeconds(group.interval);
                }
            }
            m_Spawning = false;
            m_Spawner = null;
        }

        void SpawnEnemy(EnemyDefinition def, float hpMul)
        {
            if (def == null || def.prefab == null || m_Board == null)
                return;
            var go = Instantiate(def.prefab, m_Board.units);
            go.transform.localScale = Vector3.one;
            var enemy = go.GetComponent<Enemy>();
            enemy.Init(def, m_Board, hpMul);
            if (def.isBoss)
                AudioManager.Instance?.PlayUI(AudioManager.Instance.bossRoar, 0.9f);
        }

        void OnWaveCleared()
        {
            int bonus = m_Waves.ClearBonus(waveIndex);
            gold += bonus;
            WaveCleared?.Invoke(waveIndex);
            waveIndex++;

            if (GameFx.Instance != null && m_Board != null && m_Board.castle != null)
                GameFx.Instance.Text($"+{bonus}", new Color(1f, 0.82f, 0.25f), m_Board.castle.position + m_Board.transform.up * 0.1f * m_Board.scale, m_Board);
            AudioManager.Instance?.PlayUI(AudioManager.Instance.coin);

            if (!endless && waveIndex >= waveCount)
            {
                SetState(GameState.Victory);
                AudioManager.Instance?.PlayUI(AudioManager.Instance.victory);
            }
            else
            {
                m_PrepTimer = m_AutoStartDelay;
                SetState(GameState.Prep);
            }
        }

        void OnEnemyKilled(Enemy enemy)
        {
            if (!isPlaying)
                return;
            int reward = Reward(enemy.definition);
            gold += reward;
            kills++;
            var fx = GameFx.Instance;
            if (fx != null && m_Board != null)
            {
                fx.Death(enemy.aimPoint, m_Board);
                fx.Text($"+{reward}", new Color(1f, 0.82f, 0.25f), enemy.aimPoint + m_Board.transform.up * 0.02f * m_Board.scale, m_Board);
            }
            var audio = AudioManager.Instance;
            audio?.PlayAt(audio.enemyDie, enemy.transform.position, 0.8f, 0.15f);
        }

        void OnEnemyReachedBase(Enemy enemy)
        {
            if (!isPlaying)
                return;
            lives = Mathf.Max(0, lives - enemy.definition.baseDamage);
            BaseDamaged?.Invoke();
            if (GameFx.Instance != null && m_Board != null && m_Board.castle != null)
                GameFx.Instance.BaseHit(m_Board.castle.position, m_Board);
            AudioManager.Instance?.PlayUI(AudioManager.Instance.baseHit);

            if (lives <= 0)
            {
                if (m_Spawner != null)
                    StopCoroutine(m_Spawner);
                m_Spawning = false;
                if (endless)
                    m_NewRecord = GameSession.ReportEndless(waveIndex);
                SetState(GameState.Defeat);
                AudioManager.Instance?.PlayUI(AudioManager.Instance.defeat);
            }
        }

        void OnEnemyHealed(Enemy healer, int count)
        {
            if (!isPlaying || m_Board == null)
                return;
            GameFx.Instance?.Heal(healer.transform.position, m_Board);
            var audio = AudioManager.Instance;
            if (count > 0)
                audio?.PlayAt(audio.heal, healer.transform.position, 0.6f, 0.1f);
        }

        public bool CanAfford(int cost) => gold >= cost;

        public int Reward(EnemyDefinition def)
        {
            int extra = endless ? waveIndex - waveCount + 1 : 0;
            return extra > 0 ? Mathf.RoundToInt(def.reward * (1f + 0.05f * extra)) : def.reward;
        }

        public Tower Build(BuildPad pad, TowerDefinition def)
        {
            var audio = AudioManager.Instance;
            if (!isPlaying || pad == null || !pad.isFree || def == null)
                return null;
            if (!CanAfford(def.cost))
            {
                audio?.PlayUI(audio.error);
                return null;
            }

            gold -= def.cost;
            var go = Instantiate(def.prefab, pad.towerAnchor);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            var tower = go.GetComponent<Tower>();
            tower.Init(def, pad, m_Board);
            pad.SetTower(tower);

            GameFx.Instance?.Build(pad.transform.position, m_Board);
            audio?.PlayAt(audio.build, pad.transform.position);
            return tower;
        }

        public bool Upgrade(Tower tower)
        {
            var audio = AudioManager.Instance;
            if (!isPlaying || tower == null || !tower.canUpgrade)
                return false;
            if (!CanAfford(tower.upgradeCost))
            {
                audio?.PlayUI(audio.error);
                return false;
            }
            gold -= tower.upgradeCost;
            tower.Upgrade();
            GameFx.Instance?.Build(tower.transform.position, m_Board);
            audio?.PlayAt(audio.upgrade, tower.transform.position);
            return true;
        }

        public void Sell(Tower tower)
        {
            if (!isPlaying || tower == null)
                return;
            int value = tower.sellValue;
            gold += value;
            var pad = tower.pad;
            var pos = tower.transform.position;
            if (pad != null)
                pad.SetTower(null);
            Destroy(tower.gameObject);

            var fx = GameFx.Instance;
            if (fx != null)
            {
                fx.Build(pos, m_Board);
                fx.Text($"+{value}", new Color(1f, 0.82f, 0.25f), pos + m_Board.transform.up * 0.05f * m_Board.scale, m_Board);
            }
            var audio = AudioManager.Instance;
            audio?.PlayAt(audio.sell, pos);
        }

        public void SetPaused(bool value)
        {
            if (m_Paused == value)
                return;
            m_Paused = value;
            ApplyTimeScale();
            PauseChanged?.Invoke(value);
        }

        public void TogglePause() => SetPaused(!m_Paused);

        public void ToggleSpeed()
        {
            m_Speed = m_Speed > 1.5f ? 1f : 2f;
            ApplyTimeScale();
        }

        void ApplyTimeScale() => Time.timeScale = m_Paused ? 0f : m_Speed;

        void SetState(GameState s)
        {
            m_State = s;
            if (s == GameState.Victory || s == GameState.Defeat)
            {
                m_Speed = 1f;
                ApplyTimeScale();
            }
            StateChanged?.Invoke(s);
        }

        BuildPad[] PadsOrEmpty() => m_Board != null && m_Board.pads != null ? m_Board.pads : Array.Empty<BuildPad>();

        public string Hint()
        {
            switch (m_State)
            {
                case GameState.Prep:
                    return waveIndex == 0
                        ? "Коснитесь площадки со Старшим Знаком, чтобы построить башню.\nЗатем нажмите «Волна»"
                        : "Стройте и улучшайте башни — следующая волна близко";
                case GameState.Wave:
                    return endless && waveIndex >= waveCount
                        ? "Прилив безумия нарастает: волны всё сильнее"
                        : "Наведите телефон на врага — ваш взгляд его замедляет";
                default:
                    return string.Empty;
            }
        }
    }
}
