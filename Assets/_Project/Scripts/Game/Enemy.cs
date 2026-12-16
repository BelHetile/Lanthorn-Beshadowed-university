using System;
using System.Collections.Generic;
using UnityEngine;

namespace ARTD.Game
{
    public class Enemy : MonoBehaviour
    {
        static readonly int s_BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int s_Speed = Animator.StringToHash("Speed");
        static readonly int s_Hit = Animator.StringToHash("Hit");
        static readonly int s_Cast = Animator.StringToHash("Cast");
        static readonly int s_Enter = Animator.StringToHash("Enter");
        static readonly int s_DieLeft = Animator.StringToHash("Die Left");
        static readonly int s_DieRight = Animator.StringToHash("Die Right");

        const int LifeLayer = 1, HitLayer = 2, CastLayer = 3;

        public static readonly List<Enemy> Active = new();
        public static event Action<Enemy> Killed;
        public static event Action<Enemy> ReachedBase;
        public static event Action<Enemy, int> Healed;

        [SerializeField] Transform m_Model;
        [SerializeField] HealthBar m_HealthBar;
        [SerializeField] GameObject m_GazeMarker;
        [SerializeField] Transform m_Aim;
        [SerializeField] float m_DeathDuration = 0.7f;
        [SerializeField] float m_EnterDuration = 0.35f;

        enum Phase { Walking, Dying, Entering }

        EnemyDefinition m_Def;
        BoardRuntime m_Board;
        Renderer[] m_Renderers;
        MaterialPropertyBlock m_Block;
        Collider m_Collider;
        Camera m_Camera;
        Animator m_Animator;
        Transform m_Head;
        Quaternion m_HeadLook = Quaternion.identity;

        float m_Health;
        float m_MaxHealth;
        float m_Distance;
        float m_SlowFactor;
        float m_SlowUntil;
        float m_GazeUntil;
        float m_PoisonDps;
        float m_PoisonUntil;
        float m_HealTimer;
        float m_FlashUntil;
        float m_EndT;
        int m_TintState = -1;
        Phase m_Phase = Phase.Walking;

        public EnemyDefinition definition => m_Def;
        public float progress => m_Distance;
        public bool isAlive => m_Phase == Phase.Walking;
        public float health => m_Health;
        public bool isGazed => Time.time < m_GazeUntil;
        public bool isSlowed => Time.time < m_SlowUntil;
        public bool isPoisoned => Time.time < m_PoisonUntil;

        public Vector3 aimPoint => m_Aim != null ? m_Aim.position : transform.position;

        public const float GazeSlow = 0.5f;

        public void Init(EnemyDefinition def, BoardRuntime board, float healthMultiplier)
        {
            m_Def = def;
            m_Board = board;
            m_MaxHealth = m_Health = def.health * healthMultiplier;
            m_Distance = 0f;
            m_HealTimer = def.healInterval * 0.6f;

            var pos = board.PointAt(0f, out var dir);
            transform.localPosition = pos;
            transform.localRotation = Quaternion.LookRotation(dir, Vector3.up);
            Active.Add(this);
        }

        void Awake()
        {
            m_Renderers = m_Model != null ? m_Model.GetComponentsInChildren<Renderer>() : GetComponentsInChildren<Renderer>();
            m_Block = new MaterialPropertyBlock();
            m_Collider = GetComponent<Collider>();
            m_Camera = Camera.main;
            m_Animator = GetComponent<Animator>();
            m_Head = m_Model != null ? FindDeep(m_Model, "Head") : null;
            if (m_GazeMarker != null)
                m_GazeMarker.SetActive(false);
        }

        void OnDestroy() => Active.Remove(this);

        void Update()
        {
            if (m_Board == null)
                return;

            float dt = Time.deltaTime;
            switch (m_Phase)
            {
                case Phase.Dying:
                    m_EndT += dt;
                    if (m_EndT >= m_DeathDuration)
                        Destroy(gameObject);
                    return;
                case Phase.Entering:
                    m_EndT += dt;
                    transform.localPosition += transform.localRotation * Vector3.forward * (m_Def.speed * dt);
                    if (m_EndT >= m_EnterDuration)
                        Destroy(gameObject);
                    return;
            }

            var game = GameManager.Instance;
            bool walking = game == null || game.state == GameState.Wave || game.state == GameState.Prep;

            float speedMul = 1f;
            if (isSlowed) speedMul = Mathf.Min(speedMul, 1f - m_SlowFactor);
            if (isGazed) speedMul = Mathf.Min(speedMul, 1f - GazeSlow);

            if (walking)
            {
                m_Distance += m_Def.speed * speedMul * dt;
                if (m_Distance >= m_Board.pathLength)
                {
                    EnterCastle();
                    return;
                }

                var pos = m_Board.PointAt(m_Distance, out var dir);
                transform.localPosition = pos;
                var look = Quaternion.LookRotation(dir, Vector3.up);
                transform.localRotation = Quaternion.Slerp(transform.localRotation, look, 1f - Mathf.Exp(-10f * dt));
            }

            if (m_Animator != null)
                m_Animator.SetFloat(s_Speed, walking ? speedMul : 0f);

            if (isPoisoned)
                ApplyDamage(m_PoisonDps * dt, flash: false);
            if (!isAlive)
                return;

            if (m_Def.healPercent > 0f && walking)
                UpdateHealAura(dt);

            UpdateTint();

            if (m_GazeMarker != null && m_GazeMarker.activeSelf != isGazed)
                m_GazeMarker.SetActive(isGazed);
        }

        void LateUpdate()
        {
            if (m_Head == null || m_Board == null)
                return;
            var target = Quaternion.identity;
            if (isAlive && isGazed)
            {
                if (m_Camera == null) m_Camera = Camera.main;
                if (m_Camera != null)
                {
                    var local = transform.InverseTransformDirection(m_Camera.transform.position - m_Head.position);
                    float yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -75f, 75f);
                    float pitch = Mathf.Clamp(-Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -35f, 20f);
                    target = Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.AngleAxis(pitch, Vector3.right);
                }
            }
            m_HeadLook = Quaternion.Slerp(m_HeadLook, target, 1f - Mathf.Exp(-8f * Time.deltaTime));
            var rel = Quaternion.Inverse(transform.rotation) * m_Head.parent.rotation;
            m_Head.localRotation = Quaternion.Inverse(rel) * m_HeadLook * rel * m_Head.localRotation;
        }

        void UpdateTint()
        {
            int state = Time.time < m_FlashUntil ? 1 : isSlowed ? 2 : isPoisoned ? 3 : 0;
            if (state == m_TintState)
                return;
            m_TintState = state;

            foreach (var r in m_Renderers)
            {
                if (r == null) continue;
                if (state == 0)
                {
                    r.SetPropertyBlock(null);
                    continue;
                }
                m_Block.Clear();
                m_Block.SetColor(s_BaseColor, state switch
                {
                    1 => new Color(1f, 0.95f, 0.9f),
                    2 => new Color(0.55f, 0.82f, 1f),
                    _ => new Color(0.6f, 1f, 0.45f),
                });
                r.SetPropertyBlock(m_Block);
            }
        }

        public void TakeDamage(float amount)
        {
            if (!isAlive)
                return;
            if (m_Def.armor > 0f)
                amount = Mathf.Max(amount * 0.25f, amount - m_Def.armor);
            ApplyDamage(amount, flash: true);
        }

        void ApplyDamage(float amount, bool flash)
        {
            if (!isAlive)
                return;
            m_Health -= amount;
            if (flash)
            {
                m_FlashUntil = Time.time + 0.07f;
                if (m_Animator != null)
                    m_Animator.Play(s_Hit, HitLayer, 0f);
            }
            if (m_HealthBar != null)
                m_HealthBar.Set(m_Health / m_MaxHealth);

            if (m_Health <= 0f)
                Die();
        }

        public void ApplyPoison(float dps, float duration)
        {
            if (!isAlive || dps <= 0f)
                return;
            if (!isPoisoned || dps >= m_PoisonDps)
                m_PoisonDps = dps;
            m_PoisonUntil = Mathf.Max(m_PoisonUntil, Time.time + duration);
        }

        public void Heal(float fraction)
        {
            if (!isAlive || m_Health >= m_MaxHealth)
                return;
            m_Health = Mathf.Min(m_MaxHealth, m_Health + m_MaxHealth * fraction);
            if (m_HealthBar != null)
                m_HealthBar.Set(m_Health / m_MaxHealth);
        }

        void UpdateHealAura(float dt)
        {
            m_HealTimer -= dt;
            if (m_HealTimer > 0f)
                return;
            m_HealTimer = m_Def.healInterval;

            float r = m_Def.healRadius * m_Board.scale;
            int healed = 0;
            foreach (var e in Active)
            {
                if (e == null || e == this || !e.isAlive || e.m_Health >= e.m_MaxHealth) continue;
                if ((e.transform.position - transform.position).sqrMagnitude > r * r) continue;
                e.Heal(m_Def.healPercent);
                healed++;
            }
            if (m_Animator != null)
                m_Animator.Play(s_Cast, CastLayer, 0f);
            Healed?.Invoke(this, healed);
        }

        public void ApplySlow(float factor, float duration)
        {
            if (!isAlive || factor <= 0f)
                return;
            if (!isSlowed || factor >= m_SlowFactor)
                m_SlowFactor = factor;
            m_SlowUntil = Mathf.Max(m_SlowUntil, Time.time + duration);
        }

        public void ApplyGaze(float duration) => m_GazeUntil = Time.time + duration;

        void Die()
        {
            m_Phase = Phase.Dying;
            m_EndT = 0f;
            Active.Remove(this);
            HideOverlays();
            if (m_Animator != null)
            {
                m_Animator.SetFloat(s_Speed, 0f);
                m_Animator.Play(UnityEngine.Random.value < 0.5f ? s_DieLeft : s_DieRight, LifeLayer, 0f);
            }
            Killed?.Invoke(this);
        }

        void EnterCastle()
        {
            m_Phase = Phase.Entering;
            m_EndT = 0f;
            Active.Remove(this);
            HideOverlays();
            if (m_Animator != null)
                m_Animator.Play(s_Enter, LifeLayer, 0f);
            ReachedBase?.Invoke(this);
        }

        void HideOverlays()
        {
            if (m_Collider != null) m_Collider.enabled = false;
            if (m_HealthBar != null) m_HealthBar.gameObject.SetActive(false);
            if (m_GazeMarker != null) m_GazeMarker.SetActive(false);
            m_TintState = -1;
            m_FlashUntil = 0f;
            m_SlowUntil = 0f;
            m_PoisonUntil = 0f;
            UpdateTint();
        }

        static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                var r = FindDeep(c, name);
                if (r != null) return r;
            }
            return null;
        }

        public void Despawn()
        {
            m_Phase = Phase.Dying;
            Active.Remove(this);
            Destroy(gameObject);
        }
    }
}
