using System;
using UnityEngine;

namespace ARTD.Game
{
    [RequireComponent(typeof(Rigidbody))]
    public class SeaMine : MonoBehaviour
    {
        [Tooltip("An enemy this close (board meters) sets the mine off")]
        [SerializeField] float m_TriggerRadius = 0.045f;
        [Tooltip("Blast radius in board meters (a cell is 0.075)")]
        [SerializeField] float m_BlastRadius = 0.1f;
        [Tooltip("Damage at wave 1, grows with the wave health multiplier")]
        [SerializeField] float m_Damage = 150f;
        [SerializeField] float m_ArmDelay = 0.6f;
        [SerializeField] float m_SettleTime = 1.2f;
        [Tooltip("A mine this close to the road (board meters) rolls onto it; farther away it sinks and the charge comes back")]
        [SerializeField] float m_RoadReach = 0.115f;
        [SerializeField] float m_SlideTime = 0.4f;
        [SerializeField] Renderer m_Beacon;

        enum State { Falling, Armed, Spent }

        static readonly int s_Emission = Shader.PropertyToID("_EmissionColor");

        State m_State = State.Falling;
        BoardRuntime m_Board;
        Rigidbody m_Body;
        float m_Time;
        float m_ArmAt;
        Vector3 m_RestLocal;
        Vector3 m_SlideFrom;
        bool m_Live;
        float m_TouchedAt = -1f;
        MaterialPropertyBlock m_Block;

        public event Action<SeaMine> Refund;
        public bool armed => m_State == State.Armed && m_Time >= m_ArmAt;
        public bool isAlive => !m_Removed;

        bool m_Removed;

        public void Remove()
        {
            if (m_Removed)
                return;
            m_Removed = true;
            Refund = null;
            GameFx.Instance?.Splash(transform.position, m_Board);
            Destroy(gameObject);
        }

        public void Launch(Vector3 velocity, bool live)
        {
            m_Live = live;
            m_Body = GetComponent<Rigidbody>();
            m_Body.linearVelocity = velocity;
            m_Body.angularVelocity = UnityEngine.Random.insideUnitSphere * 4f;
        }

        void OnCollisionEnter(Collision collision)
        {
            if (m_State != State.Falling)
            {
                if (collision.relativeVelocity.magnitude > 0.5f)
                    AudioManager.Instance?.PlayAt(AudioManager.Instance.hit, transform.position, 0.35f, 0.2f);
                return;
            }

            var board = collision.collider.GetComponentInParent<BoardRuntime>();
            if (board == null)
            {
                Spend();
                return;
            }

            if (collision.collider == board.ground || collision.collider.GetComponent<BuildPad>() != null)
            {
                Arm(board, collision.GetContact(0).point);
                return;
            }

            if (m_TouchedAt < 0f)
                m_TouchedAt = m_Time;
            if (collision.relativeVelocity.magnitude > 0.5f)
                AudioManager.Instance?.PlayAt(AudioManager.Instance.hit, transform.position, 0.35f, 0.2f);
        }

        void Spend()
        {
            m_State = State.Spent;
            m_Time = 0f;
            AudioManager.Instance?.PlayAt(AudioManager.Instance.mineDrop, transform.position, 0.6f, 0.1f);
        }

        void Arm(BoardRuntime board, Vector3 point)
        {
            float toRoad = board.DistanceToRoad(point, out var road);
            if (toRoad > m_RoadReach * board.scale)
            {
                Spend();
                return;
            }
            m_Board = board;
            m_State = State.Armed;
            m_Time = 0f;
            m_ArmAt = m_ArmDelay;
            m_Body.isKinematic = true;
            foreach (var col in GetComponentsInChildren<Collider>())
                col.isTrigger = true;
            transform.SetParent(board.effects, true);
            transform.rotation = board.transform.rotation;
            transform.position = point;
            m_SlideFrom = transform.localPosition;
            m_RestLocal = board.effects.InverseTransformPoint(road);
            AudioManager.Instance?.PlayAt(AudioManager.Instance.mineDrop, point, 0.9f, 0.05f);
            GameFx.Instance?.Splash(point, board);
        }

        void Update()
        {
            m_Time += Time.deltaTime;
            switch (m_State)
            {
                case State.Falling:
                    if ((m_TouchedAt >= 0f && m_Time - m_TouchedAt > m_SettleTime) || m_Time > 5f)
                        Spend();
                    break;

                case State.Armed:
                    float slide = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(m_Time / Mathf.Max(0.01f, m_SlideTime)));
                    transform.localPosition = Vector3.Lerp(m_SlideFrom, m_RestLocal, slide) + Vector3.up * (Mathf.Sin(m_Time * 2.4f) * 0.0015f);
                    transform.localRotation = Quaternion.Euler(Mathf.Sin(m_Time * 1.7f) * 4f, m_Time * 12f, Mathf.Cos(m_Time * 1.3f) * 4f);
                    Blink(armed ? 3.5f : 8f);
                    var game = GameManager.Instance;
                    if (armed && m_Live && game != null && game.isPlaying)
                        CheckTrigger(game);
                    else if (!m_Live && m_Time > 2.5f)
                        Sink();
                    break;

                case State.Spent:
                    if (m_Time > 2.5f)
                        Sink();
                    break;
            }
            if (transform.position.y < -20f)
                Sink();
        }

        void Blink(float rate)
        {
            if (m_Beacon == null)
                return;
            m_Block ??= new MaterialPropertyBlock();
            bool on = Mathf.Repeat(m_Time * rate, 1f) < 0.35f;
            m_Block.SetColor(s_Emission, on ? new Color(4f, 0.4f, 0.25f) : Color.black);
            m_Beacon.SetPropertyBlock(m_Block);
        }

        void CheckTrigger(GameManager game)
        {
            float r = m_TriggerRadius * m_Board.scale;
            foreach (var e in Enemy.Active)
            {
                if (e == null || !e.isAlive) continue;
                var d = e.transform.position - transform.position;
                d -= m_Board.transform.up * Vector3.Dot(d, m_Board.transform.up);
                if (d.sqrMagnitude <= r * r)
                {
                    Explode(game);
                    return;
                }
            }
        }

        void Explode(GameManager game)
        {
            float mul = game.waves != null ? game.waves.HealthMultiplier(game.waveIndex) : 1f;
            float r = m_BlastRadius * m_Board.scale;
            int hits = 0;
            foreach (var e in Enemy.Active.ToArray())
            {
                if (e == null || !e.isAlive) continue;
                float d = Vector3.Distance(e.transform.position, transform.position);
                if (d > r) continue;
                e.TakeDamage(m_Damage * mul * Mathf.Lerp(1f, 0.55f, d / r));
                hits++;
            }
            var fx = GameFx.Instance;
            if (fx != null)
            {
                fx.MineBlast(transform.position, m_Board);
                if (hits > 1)
                    fx.Text($"×{hits}", new Color(0.45f, 1f, 0.9f), transform.position + m_Board.transform.up * 0.05f * m_Board.scale, m_Board);
            }
            AudioManager.Instance?.PlayAt(AudioManager.Instance.mineBlast, transform.position, 1f, 0.05f);
            Destroy(gameObject);
        }

        void Sink()
        {
            if (m_State != State.Armed || !m_Live)
                Refund?.Invoke(this);
            Refund = null;
            Destroy(gameObject);
        }
    }
}
