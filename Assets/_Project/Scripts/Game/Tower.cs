using System.Collections.Generic;
using UnityEngine;

namespace ARTD.Game
{
    public class Tower : MonoBehaviour
    {
        static readonly int s_Build = Animator.StringToHash("Build");
        static readonly int s_Fire = Animator.StringToHash("Fire");
        static readonly int s_OrbitSpeed = Animator.StringToHash("Orbit Speed");

        [SerializeField] Transform m_Head;
        [SerializeField] Transform m_Muzzle;
        [SerializeField] GameObject m_RangeRing;
        [SerializeField] GameObject[] m_LevelDecorations;
        [SerializeField] float m_TurnSpeed = 10f;

        Animator m_Animator;
        int m_FireLayer;

        TowerDefinition m_Def;
        BuildPad m_Pad;
        BoardRuntime m_Board;
        int m_Level = 1;
        float m_Cooldown;
        Enemy m_Target;

        public TowerDefinition definition => m_Def;
        public BuildPad pad => m_Pad;
        public int level => m_Level;
        public bool canUpgrade => m_Level < m_Def.MaxLevel || awakeningOpen;
        public static bool awakeningOpen => GameManager.Instance != null && GameManager.Instance.endless && GameManager.Instance.waveIndex >= GameManager.Instance.waveCount;
        public bool awakening => m_Level >= m_Def.MaxLevel;
        public int awakenings => Mathf.Max(0, m_Level - m_Def.MaxLevel);
        public int upgradeCost => canUpgrade ? m_Def.UpgradeCost(m_Level) : 0;
        public int sellValue => Mathf.RoundToInt(m_Def.InvestedAt(m_Level) * 0.7f);
        public float range => m_Def.RangeAt(m_Level);

        public void Init(TowerDefinition def, BuildPad pad, BoardRuntime board)
        {
            m_Def = def;
            m_Pad = pad;
            m_Board = board;
            m_Level = 1;
            m_Cooldown = 0.3f;
            ApplyLevelVisuals();
            ShowRange(false);
            PlayBuild();
        }

        void Awake()
        {
            m_Animator = GetComponent<Animator>();
            if (m_Animator != null)
                m_FireLayer = m_Animator.GetLayerIndex("Fire");
        }

        void PlayBuild()
        {
            if (m_Animator != null)
                m_Animator.Play(s_Build, 0, 0f);
        }

        public void Upgrade()
        {
            if (!canUpgrade)
                return;
            m_Level++;
            ApplyLevelVisuals();
            PlayBuild();
        }

        void ApplyLevelVisuals()
        {
            if (m_LevelDecorations != null)
                for (int i = 0; i < m_LevelDecorations.Length; i++)
                    if (m_LevelDecorations[i] != null)
                        m_LevelDecorations[i].SetActive(i < m_Level - 1);
            if (m_Def != null)
                transform.localScale = Vector3.one * (1f + 0.08f * (Mathf.Min(m_Level, m_Def.MaxLevel) - 1) + 0.015f * awakenings);
            UpdateRangeRingSize();
        }

        public void ShowRange(bool on)
        {
            if (m_RangeRing != null)
            {
                m_RangeRing.SetActive(on);
                UpdateRangeRingSize();
            }
        }

        void UpdateRangeRingSize()
        {
            if (m_RangeRing == null || m_Def == null)
                return;
            float diameter = range * 2f / 0.92f;
            float parentScale = transform.localScale.x;
            m_RangeRing.transform.localScale = Vector3.one * (diameter / Mathf.Max(0.0001f, parentScale));
        }

        void Update()
        {
            if (m_Def == null || m_Board == null)
                return;

            var game = GameManager.Instance;
            bool active = game == null || game.state == GameState.Wave || game.state == GameState.Prep;

            AcquireTarget();
            AimHead();

            m_Cooldown -= Time.deltaTime;
            if (active && m_Target != null && m_Cooldown <= 0f && IsAimed())
            {
                Fire();
                m_Cooldown = 1f / m_Def.FireRateAt(m_Level);
            }

            if (m_Animator != null)
                m_Animator.SetFloat(s_OrbitSpeed, m_Target != null ? 4f : 1f);
        }

        void AcquireTarget()
        {
            float rangeWorld = range * m_Board.scale;
            float rangeSqr = rangeWorld * rangeWorld;

            if (m_Target != null && (!m_Target.isAlive || (m_Target.transform.position - transform.position).sqrMagnitude > rangeSqr))
                m_Target = null;

            Enemy best = null;
            float bestProgress = -1f;
            foreach (var e in Enemy.Active)
            {
                if (e == null || !e.isAlive) continue;
                var d = e.transform.position - transform.position;
                if (d.sqrMagnitude > rangeSqr) continue;
                if (e.progress > bestProgress)
                {
                    bestProgress = e.progress;
                    best = e;
                }
            }
            m_Target = best;
        }

        void AimHead()
        {
            if (m_Head == null || !m_Def.aims)
                return;

            var up = m_Board.transform.up;
            Vector3 dir = m_Target != null
                ? Vector3.ProjectOnPlane(m_Target.aimPoint - m_Head.position, up)
                : Quaternion.AngleAxis(Time.time * 15f, up) * m_Board.transform.forward;
            if (dir.sqrMagnitude < 1e-8f)
                return;

            var goal = Quaternion.LookRotation(dir.normalized, up);
            m_Head.rotation = Quaternion.Slerp(m_Head.rotation, goal, 1f - Mathf.Exp(-m_TurnSpeed * Time.deltaTime));
        }

        bool IsAimed()
        {
            if (!m_Def.aims || m_Head == null || m_Target == null)
                return true;
            var up = m_Board.transform.up;
            var dir = Vector3.ProjectOnPlane(m_Target.aimPoint - m_Head.position, up);
            var fwd = Vector3.ProjectOnPlane(m_Head.forward, up);
            return Vector3.Angle(dir, fwd) < 25f;
        }

        void Fire()
        {
            var origin = m_Muzzle != null ? m_Muzzle.position : transform.position + m_Board.transform.up * 0.05f * m_Board.scale;
            if (m_Def.kind == TowerKind.Storm)
                ChainLightning(origin);
            else if (m_Def.projectilePrefab != null)
            {
                var go = Instantiate(m_Def.projectilePrefab, origin, Quaternion.identity, m_Board.effects);
                if (go.TryGetComponent<Projectile>(out var p))
                    p.Launch(this, m_Target, m_Board, m_Def.DamageAt(m_Level));
            }

            if (m_Animator != null && m_FireLayer >= 0)
                m_Animator.Play(s_Fire, m_FireLayer, 0f);
            if (GameFx.Instance != null)
                GameFx.Instance.MuzzleFlash(m_Def.kind, origin, m_Board);
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayAt(m_Def.fireSound, origin, 0.8f, 0.08f);
        }

        static readonly List<Enemy> s_Chain = new();
        static readonly List<Vector3> s_Points = new();

        void ChainLightning(Vector3 origin)
        {
            s_Chain.Clear();
            s_Points.Clear();
            s_Points.Add(origin);
            s_Chain.Add(m_Target);
            s_Points.Add(m_Target.aimPoint);

            int count = m_Def.ChainAt(m_Level);
            float jump = m_Def.chainRange * m_Board.scale;
            var current = m_Target;
            while (s_Chain.Count < count)
            {
                Enemy next = null;
                float best = jump * jump;
                foreach (var e in Enemy.Active)
                {
                    if (e == null || !e.isAlive || s_Chain.Contains(e)) continue;
                    float d = (e.transform.position - current.transform.position).sqrMagnitude;
                    if (d < best) { best = d; next = e; }
                }
                if (next == null) break;
                s_Chain.Add(next);
                s_Points.Add(next.aimPoint);
                current = next;
            }

            float damage = m_Def.DamageAt(m_Level);
            var fx = GameFx.Instance;
            if (fx != null)
                fx.Lightning(s_Points, m_Board);
            for (int i = 0; i < s_Chain.Count; i++)
            {
                var e = s_Chain[i];
                if (fx != null)
                    fx.Impact(TowerKind.Storm, e.aimPoint, m_Board);
                e.TakeDamage(damage * Mathf.Pow(0.8f, i));
            }
        }
    }
}
