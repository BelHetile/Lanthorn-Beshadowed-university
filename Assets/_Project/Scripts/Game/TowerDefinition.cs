using UnityEngine;

namespace ARTD.Game
{
    public enum TowerKind
    {
        Archer,
        Cannon,
        Frost,
        Storm,
        Plague,
    }

    [CreateAssetMenu(menuName = "AR TD/Tower Definition")]
    public class TowerDefinition : ScriptableObject
    {
        public string displayName = "Tower";
        [TextArea] public string description;
        public TowerKind kind;
        public Sprite icon;
        public GameObject prefab;
        public GameObject projectilePrefab;
        public AudioClip fireSound;

        [Header("Economy")]
        public int cost = 50;
        public int[] upgradeCosts = { 40, 70 };

        [Header("Combat (level 1)")]
        public float range = 0.17f;
        public float damage = 14f;
        public float fireRate = 1.2f;
        public float projectileSpeed = 1.2f;
        public float splashRadius;
        [Range(0f, 1f)] public float slowFactor;
        public float slowDuration;
        [Tooltip("Storm: enemies hit by one lightning (level 1), +1 per upgrade")]
        public int chainTargets;
        [Tooltip("Storm: max jump distance between enemies (board meters)")]
        public float chainRange = 0.08f;
        [Tooltip("Plague: poison damage per second (level 1)")]
        public float poisonDps;
        public float poisonDuration;

        [Header("Per upgrade")]
        public float damagePerLevel = 0.5f;
        public float rangePerLevel = 0.1f;
        public float fireRatePerLevel = 0.15f;

        [Header("Awakening (endless, past the max level)")]
        [Tooltip("Each awakening costs this much more than the previous step")]
        public float awakenCostGrowth = 1.35f;
        [Tooltip("Damage added per awakening, as a share of level-1 damage")]
        public float damagePerAwakening = 0.5f;

        public int MaxLevel => upgradeCosts.Length + 1;

        int Capped(int level) => Mathf.Min(level, MaxLevel);
        int Awakenings(int level) => Mathf.Max(0, level - MaxLevel);

        public float DamageAt(int level) => damage * (1f + damagePerLevel * (Capped(level) - 1) + damagePerAwakening * Awakenings(level));
        public float RangeAt(int level) => range * (1f + rangePerLevel * (Capped(level) - 1));
        public float FireRateAt(int level) => fireRate * (1f + fireRatePerLevel * (Capped(level) - 1));
        public float SlowAt(int level) => Mathf.Clamp01(slowFactor + 0.1f * (Capped(level) - 1));
        public int ChainAt(int level) => chainTargets + (Capped(level) - 1) + Awakenings(level) / 2;
        public float PoisonAt(int level) => poisonDps * (1f + damagePerLevel * (Capped(level) - 1) + damagePerAwakening * Awakenings(level));

        public int UpgradeCost(int level)
        {
            if (level < MaxLevel)
                return upgradeCosts[level - 1];
            float last = upgradeCosts.Length > 0 ? upgradeCosts[^1] : cost;
            return Mathf.RoundToInt(last * Mathf.Pow(awakenCostGrowth, level - MaxLevel + 1) / 5f) * 5;
        }

        public bool aims => kind == TowerKind.Archer || kind == TowerKind.Cannon || kind == TowerKind.Plague;

        public int InvestedAt(int level)
        {
            int total = cost;
            for (int l = 1; l < level; l++)
                total += UpgradeCost(l);
            return total;
        }
    }
}
