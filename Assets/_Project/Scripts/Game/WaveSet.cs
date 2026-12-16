using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ARTD.Game
{
    [Serializable]
    public class SpawnGroup
    {
        public EnemyDefinition enemy;
        public int count = 5;
        public float interval = 1f;
        [Tooltip("Pause before this group starts")]
        public float delay;
    }

    [Serializable]
    public class Wave
    {
        public List<SpawnGroup> groups = new();
    }

    [Serializable]
    public class EndlessEntry
    {
        public EnemyDefinition enemy;
        [Tooltip("First wave (0-based) where the generator may use this enemy")]
        public int firstWave;
        [Tooltip("Relative chance to be picked for a group")]
        public float weight = 1f;
    }

    [CreateAssetMenu(menuName = "AR TD/Wave Set")]
    public class WaveSet : ScriptableObject
    {
        public int startGold = 120;
        public int startLives = 20;
        [Tooltip("Enemy health multiplier added per wave (0.12 = +12% per wave)")]
        public float healthGrowthPerWave = 0.12f;
        [Tooltip("Extra health growth per wave after the authored waves (endless mode)")]
        public float endlessHealthGrowth = 0.05f;
        public int clearBonusBase = 20;
        public int clearBonusPerWave = 5;
        public List<Wave> waves = new();

        [Header("Endless mode")]
        public List<EndlessEntry> endlessPool = new();
        public EnemyDefinition endlessBoss;
        [Tooltip("A boss joins every N-th generated wave")]
        public int bossEvery = 5;
        public float threatBase = 14f;
        public float threatPerWave = 3.4f;

        public float HealthMultiplier(int waveIndex)
        {
            float m = 1f + healthGrowthPerWave * waveIndex;
            int extra = waveIndex - (waves.Count - 1);
            if (extra > 0)
                m += endlessHealthGrowth * extra * extra * 0.5f + healthGrowthPerWave * extra * 0.5f;
            return m;
        }

        public int ClearBonus(int waveIndex) => clearBonusBase + clearBonusPerWave * Mathf.Min(waveIndex, 14);

        public Wave GetWave(int index, bool endless, int runSeed)
        {
            if (index < waves.Count)
                return waves[index];
            return endless ? Generate(index, runSeed) : null;
        }

        Wave Generate(int index, int runSeed)
        {
            var rnd = new System.Random(runSeed * 7919 + index * 104729);
            var pool = endlessPool.Where(e => e.enemy != null && e.firstWave <= index).ToList();
            var wave = new Wave();
            if (pool.Count == 0)
                return wave;

            float budget = threatBase + threatPerWave * index;
            int groups = index < 15 ? 2 : index < 25 ? 3 : 4;
            float delay = 0f;
            for (int g = 0; g < groups; g++)
            {
                var entry = Pick(pool, rnd);
                float share = budget / groups * (0.75f + (float)rnd.NextDouble() * 0.5f);
                float threat = Mathf.Max(0.5f, entry.enemy.threat);
                int count = Mathf.Clamp(Mathf.RoundToInt(share / threat), 1, 40);
                float interval = Mathf.Clamp(0.32f * threat, 0.35f, 2.2f) * (0.85f + (float)rnd.NextDouble() * 0.3f);
                wave.groups.Add(new SpawnGroup { enemy = entry.enemy, count = count, interval = interval, delay = delay });
                delay = 1.5f;
            }

            int generated = index - waves.Count + 1;
            if (endlessBoss != null && bossEvery > 0 && generated % bossEvery == 0)
                wave.groups.Add(new SpawnGroup { enemy = endlessBoss, count = 1 + generated / (bossEvery * 3), interval = 4f, delay = 3f });
            return wave;
        }

        static EndlessEntry Pick(List<EndlessEntry> pool, System.Random rnd)
        {
            float total = pool.Sum(e => e.weight);
            float r = (float)rnd.NextDouble() * total;
            foreach (var e in pool)
            {
                r -= e.weight;
                if (r <= 0f)
                    return e;
            }
            return pool[^1];
        }
    }
}
