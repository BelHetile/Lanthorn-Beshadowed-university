using System.Collections.Generic;
using UnityEngine;

namespace ARTD.Game
{
    public class GameFx : MonoBehaviour
    {
        public static GameFx Instance { get; private set; }

        [SerializeField] GameObject m_ArrowHit;
        [SerializeField] GameObject m_Explosion;
        [SerializeField] GameObject m_FrostHit;
        [SerializeField] GameObject m_Death;
        [SerializeField] GameObject m_Build;
        [SerializeField] GameObject m_Muzzle;
        [SerializeField] GameObject m_BaseHit;
        [SerializeField] GameObject m_StormHit;
        [SerializeField] GameObject m_PlagueHit;
        [SerializeField] GameObject m_Heal;
        [SerializeField] LightningBolt m_Lightning;
        [SerializeField] GameObject m_Splash;
        [SerializeField] FloatingText m_FloatingText;

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        public void Impact(TowerKind kind, Vector3 position, BoardRuntime board)
        {
            var audio = AudioManager.Instance;
            switch (kind)
            {
                case TowerKind.Archer:
                    Spawn(m_ArrowHit, position, board);
                    audio?.PlayAt(audio.hit, position, 0.6f, 0.15f);
                    break;
                case TowerKind.Cannon:
                    Spawn(m_Explosion, position, board);
                    audio?.PlayAt(audio.explosion, position, 0.9f, 0.1f);
                    break;
                case TowerKind.Frost:
                    Spawn(m_FrostHit, position, board);
                    audio?.PlayAt(audio.frostHit, position, 0.5f, 0.15f);
                    break;
                case TowerKind.Storm:
                    Spawn(m_StormHit, position, board);
                    break;
                case TowerKind.Plague:
                    Spawn(m_PlagueHit, position, board);
                    audio?.PlayAt(audio.plagueHit, position, 0.7f, 0.12f);
                    break;
            }
        }

        public void MuzzleFlash(TowerKind kind, Vector3 position, BoardRuntime board)
        {
            if (kind == TowerKind.Cannon)
                Spawn(m_Muzzle, position, board);
        }

        public void Death(Vector3 position, BoardRuntime board) => Spawn(m_Death, position, board);
        public void Heal(Vector3 position, BoardRuntime board) => Spawn(m_Heal, position, board);

        public void MineBlast(Vector3 position, BoardRuntime board)
        {
            if (board == null)
                return;
            if (m_Explosion != null)
            {
                var go = Instantiate(m_Explosion, position, board.transform.rotation, board.effects);
                go.transform.localScale = Vector3.one * 2.2f;
            }
            if (m_Splash != null)
            {
                var sp = Instantiate(m_Splash, position, board.transform.rotation, board.effects);
                sp.transform.localScale = Vector3.one * 2.6f;
            }
        }

        public void Splash(Vector3 position, BoardRuntime board) => Spawn(m_Splash, position, board);

        public void Lightning(IReadOnlyList<Vector3> points, BoardRuntime board)
        {
            if (m_Lightning == null || board == null || points.Count < 2)
                return;
            var bolt = Instantiate(m_Lightning, points[0], Quaternion.identity, board.effects);
            bolt.Show(points, board.scale);
        }
        public void Build(Vector3 position, BoardRuntime board) => Spawn(m_Build, position, board);
        public void BaseHit(Vector3 position, BoardRuntime board) => Spawn(m_BaseHit, position, board);

        public void Text(string text, Color color, Vector3 position, BoardRuntime board)
        {
            if (m_FloatingText == null || board == null)
                return;
            var ft = Instantiate(m_FloatingText, position, Quaternion.identity, board.effects);
            ft.Show(text, color);
        }

        static void Spawn(GameObject prefab, Vector3 position, BoardRuntime board)
        {
            if (prefab == null || board == null)
                return;
            var go = Instantiate(prefab, position, board.transform.rotation, board.effects);
            go.transform.localScale = Vector3.one;
        }
    }
}
