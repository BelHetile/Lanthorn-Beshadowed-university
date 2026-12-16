using System.Collections.Generic;
using UnityEngine;

namespace ARTD.Game
{
    public class MineLayer : MonoBehaviour
    {
        [SerializeField] Camera m_Camera;
        [SerializeField] SeaMine m_MinePrefab;
        [SerializeField] int m_KillsPerMine = 10;
        [SerializeField] int m_MaxMines = 3;
        [SerializeField] float m_DropHeight = 0.28f;
        [SerializeField] float m_FallbackDistance = 0.6f;

        int m_Mines;
        int m_Kills;
        readonly List<SeaMine> m_Field = new();

        public int mines => m_Mines;
        public int total => m_Mines + Prune();
        public float progress => total >= m_MaxMines ? 1f : (float)m_Kills / Mathf.Max(1, m_KillsPerMine);

        static bool fighting => GameManager.Instance != null && GameManager.Instance.isPlaying;

        void OnEnable()
        {
            Enemy.Killed += OnKilled;
            if (GameManager.Instance != null)
                GameManager.Instance.StateChanged += OnGameState;
        }

        void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.StateChanged -= OnGameState;
                GameManager.Instance.StateChanged += OnGameState;
            }
        }

        void OnDisable()
        {
            Enemy.Killed -= OnKilled;
            if (GameManager.Instance != null)
                GameManager.Instance.StateChanged -= OnGameState;
        }

        void OnGameState(GameState state)
        {
            var game = GameManager.Instance;
            if (state == GameState.Prep && game.waveIndex == 0 && game.kills == 0)
            {
                m_Mines = 0;
                m_Kills = 0;
                ClearField();
            }
        }

        void OnKilled(Enemy enemy)
        {
            if (!fighting || total >= m_MaxMines)
                return;
            m_Kills++;
            if (m_Kills < m_KillsPerMine)
                return;
            m_Kills = 0;
            m_Mines++;
            AudioManager.Instance?.PlayUI(AudioManager.Instance.upgrade, 0.6f);
        }

        int Prune()
        {
            m_Field.RemoveAll(m => m == null || !m.isAlive);
            return m_Field.Count;
        }

        void Enforce()
        {
            Prune();
            while (m_Mines + m_Field.Count > m_MaxMines)
            {
                if (m_Field.Count > 0)
                {
                    var oldest = m_Field[0];
                    m_Field.RemoveAt(0);
                    oldest.Remove();
                }
                else
                    m_Mines--;
            }
        }

        public void ClearField()
        {
            Prune();
            foreach (var m in m_Field)
                m.Remove();
            m_Field.Clear();
        }

        public void Place()
        {
            if (m_Camera == null || m_MinePrefab == null)
                return;
            bool live = fighting;
            if (live && m_Mines <= 0)
            {
                AudioManager.Instance?.PlayUI(AudioManager.Instance.error, 0.5f);
                return;
            }

            var cam = m_Camera.transform;
            var target = cam.position + cam.forward * m_FallbackDistance;
            if (Physics.Raycast(cam.position, cam.forward, out var hit, 5f, ~0, QueryTriggerInteraction.Ignore))
                target = hit.point;

            var start = target + Vector3.up * m_DropHeight;
            var mine = Instantiate(m_MinePrefab, start, UnityEngine.Random.rotation);
            mine.Launch(Vector3.down * 0.3f, live);
            if (live)
            {
                m_Mines--;
                mine.Refund += r =>
                {
                    m_Field.Remove(r);
                    m_Mines++;
                    Enforce();
                };
            }
            m_Field.Add(mine);
            Enforce();
            AudioManager.Instance?.PlayUI(AudioManager.Instance.click, 0.7f);
        }
    }
}
