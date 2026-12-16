using ARTD.Game;
using UnityEngine;

namespace ARTD.AR
{
    public class GazeController : MonoBehaviour
    {
        [SerializeField] Camera m_Camera;
        [SerializeField] float m_MaxDistance = 2.5f;
        [Tooltip("Cast radius in board-local meters (scaled by the board size)")]
        [SerializeField] float m_Radius = 0.012f;

        static readonly RaycastHit[] s_Hits = new RaycastHit[64];

        public Enemy target { get; private set; }

        void Update()
        {
            target = null;
            var game = GameManager.Instance;
            if (game == null || game.state != GameState.Wave || game.paused || game.board == null || m_Camera == null)
                return;

            var ray = new Ray(m_Camera.transform.position, m_Camera.transform.forward);
            float radius = m_Radius * game.board.scale;
            int count = Physics.SphereCastNonAlloc(ray, radius, s_Hits, m_MaxDistance, ~0, QueryTriggerInteraction.Collide);

            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var enemy = s_Hits[i].collider.GetComponentInParent<Enemy>();
                if (enemy != null && enemy.isAlive && s_Hits[i].distance < best)
                {
                    best = s_Hits[i].distance;
                    target = enemy;
                }
            }

            if (target != null)
                target.ApplyGaze(0.12f);
        }
    }
}
