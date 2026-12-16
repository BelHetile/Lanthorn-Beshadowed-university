using UnityEngine;

namespace ARTD.Game
{
    public class Projectile : MonoBehaviour
    {
        TowerDefinition m_Def;
        TowerKind m_Kind;
        BoardRuntime m_Board;
        Enemy m_Target;
        float m_Damage;
        float m_Speed;
        float m_Slow;

        Vector3 m_Start;
        Vector3 m_End;
        float m_FlightTime;
        float m_Time;
        float m_ArcHeight;

        Vector3 m_LastTargetPos;
        bool m_Done;
        int m_Level;

        bool ballistic => m_Kind == TowerKind.Cannon || m_Kind == TowerKind.Plague;

        public void Launch(Tower tower, Enemy target, BoardRuntime board, float damage)
        {
            m_Def = tower.definition;
            m_Kind = m_Def.kind;
            m_Board = board;
            m_Target = target;
            m_Damage = damage;
            m_Speed = m_Def.projectileSpeed * board.scale;
            m_Slow = m_Def.SlowAt(tower.level);
            m_Level = tower.level;
            m_LastTargetPos = target != null ? target.aimPoint : transform.position;

            if (ballistic)
            {
                m_Start = transform.position;
                float distance = Vector3.Distance(m_Start, m_LastTargetPos);
                m_FlightTime = Mathf.Max(0.25f, distance / m_Speed);
                m_End = PredictTargetPosition(m_FlightTime);
                m_ArcHeight = Mathf.Max(0.03f * board.scale, distance * 0.45f);
            }

            Destroy(gameObject, 5f);
        }

        Vector3 PredictTargetPosition(float seconds)
        {
            if (m_Target == null || !m_Target.isAlive)
                return m_LastTargetPos;
            float ahead = m_Target.definition.speed * seconds * (m_Target.isSlowed || m_Target.isGazed ? 0.5f : 1f);
            var local = m_Board.PointAt(m_Target.progress + ahead, out _);
            var world = m_Board.LocalToWorld(local);
            return world + (m_Target.aimPoint - m_Target.transform.position) * 0.5f;
        }

        void Update()
        {
            if (m_Done || m_Board == null)
                return;

            if (ballistic)
                UpdateBallistic();
            else
                UpdateHoming();
        }

        void UpdateHoming()
        {
            if (m_Target != null && m_Target.isAlive)
                m_LastTargetPos = m_Target.aimPoint;

            var pos = transform.position;
            var to = m_LastTargetPos - pos;
            float step = m_Speed * Time.deltaTime;

            if (to.sqrMagnitude <= step * step || to.sqrMagnitude < 1e-8f)
            {
                transform.position = m_LastTargetPos;
                Hit();
                return;
            }

            transform.position = pos + to.normalized * step;
            transform.rotation = Quaternion.LookRotation(to.normalized, m_Board.transform.up);
            if (m_Kind == TowerKind.Frost)
                transform.Rotate(0f, 0f, Time.deltaTime * 720f, Space.Self);
        }

        void UpdateBallistic()
        {
            m_Time += Time.deltaTime;
            float t = Mathf.Clamp01(m_Time / m_FlightTime);
            var up = m_Board.transform.up;
            var prev = transform.position;
            transform.position = Vector3.Lerp(m_Start, m_End, t) + up * (4f * m_ArcHeight * t * (1f - t));
            var vel = transform.position - prev;
            if (vel.sqrMagnitude > 1e-10f)
                transform.rotation = Quaternion.LookRotation(vel, up);

            if (t >= 1f)
                Explode();
        }

        void Hit()
        {
            m_Done = true;
            var fx = GameFx.Instance;

            if (m_Target != null && m_Target.isAlive)
            {
                m_Target.TakeDamage(m_Damage);
                if (m_Kind == TowerKind.Frost && m_Target != null)
                    m_Target.ApplySlow(m_Slow, m_Def.slowDuration);
            }

            if (m_Kind == TowerKind.Frost && m_Def.splashRadius > 0f)
            {
                float r = m_Def.splashRadius * m_Board.scale;
                foreach (var e in Enemy.Active.ToArray())
                    if (e != null && e != m_Target && (e.transform.position - transform.position).sqrMagnitude <= r * r)
                        e.ApplySlow(m_Slow * 0.6f, m_Def.slowDuration * 0.6f);
            }

            if (fx != null)
                fx.Impact(m_Kind, transform.position, m_Board);
            Destroy(gameObject);
        }

        void Explode()
        {
            m_Done = true;
            float r = m_Def.splashRadius * m_Board.scale;
            foreach (var e in Enemy.Active.ToArray())
            {
                if (e == null || !e.isAlive) continue;
                float d = Vector3.Distance(e.transform.position, transform.position);
                if (d > r) continue;
                if (m_Kind == TowerKind.Plague)
                {
                    e.ApplyPoison(m_Def.PoisonAt(m_Level), m_Def.poisonDuration);
                    e.TakeDamage(m_Damage);
                }
                else
                    e.TakeDamage(m_Damage * Mathf.Lerp(1f, 0.5f, d / Mathf.Max(r, 1e-5f)));
            }

            if (GameFx.Instance != null)
                GameFx.Instance.Impact(m_Kind, transform.position, m_Board);
            Destroy(gameObject);
        }
    }
}
