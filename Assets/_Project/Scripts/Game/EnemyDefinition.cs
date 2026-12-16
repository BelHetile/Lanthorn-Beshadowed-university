using UnityEngine;

namespace ARTD.Game
{
    [CreateAssetMenu(menuName = "AR TD/Enemy Definition")]
    public class EnemyDefinition : ScriptableObject
    {
        public string displayName = "Enemy";
        public Sprite icon;
        public GameObject prefab;

        public float health = 60f;
        public float speed = 0.06f;
        public int reward = 6;
        public int baseDamage = 1;
        [TextArea] public string description;

        [Header("Abilities")]
        [Tooltip("Flat damage removed from every hit (at least 25% of a hit always goes through). Poison ignores armor.")]
        public float armor;
        [Tooltip("Heals allies around (fraction of their max health) every interval")]
        [Range(0f, 1f)] public float healPercent;
        public float healRadius = 0.09f;
        public float healInterval = 3f;
        [Tooltip("Threat points used by the endless wave generator")]
        public float threat = 1f;
        public bool isBoss;
    }
}
