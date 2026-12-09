using System;
using UnityEngine;

namespace ScrapSwarm.Data
{
    /// <summary>
    /// How a run's difficulty ramps: the spawn rate over time, which enemies join the mix and when,
    /// and scripted swarm bursts. Balancing a run is an edit to this asset, not to code.
    /// </summary>
    [CreateAssetMenu(menuName = "Scrap Swarm/Wave Profile", fileName = "WaveProfile")]
    public class WaveProfile : ScriptableObject
    {
        [Tooltip("Enemies per second (Y) over run time in seconds (X). Past the last key it holds the last value.")]
        public AnimationCurve spawnsPerSecond = AnimationCurve.Linear(0f, 0.5f, 300f, 6f);

        [Tooltip("No spawning while this many enemies are alive (performance cap).")]
        public int maxActiveEnemies = 350;

        [Tooltip("Enemies in the regular mix. Each joins at its start time; weights set how often each is picked.")]
        public SpawnEntry[] enemies;

        [Tooltip("One-off events: a ring of enemies around the player at a set time.")]
        public SwarmBurst[] bursts;

        [Header("Boss")]
        [Tooltip("Spawns at bossTime and ends the regular waves. Killing it wins the run.")]
        public EnemyData boss;

        [Tooltip("Run time in seconds when the boss arrives (spec: 5:00).")]
        public float bossTime = 300f;

        [Tooltip("Seconds of warning before the boss arrives. Regular spawning stops when the warning starts.")]
        public float bossWarningTime = 3f;

        /// <summary>Run time when the warning starts.</summary>
        public float BossWarningStart => bossTime - bossWarningTime;

        /// <summary>
        /// Picks an enemy from the entries unlocked at this time, by weight. <paramref name="roll"/> is in [0, 1).
        /// The roll is a parameter (not Random inside) so the pick is testable. Returns null if nothing is unlocked.
        /// </summary>
        public EnemyData PickEnemy(float time, float roll)
        {
            float totalWeight = 0f;
            foreach (SpawnEntry entry in enemies)
            {
                if (time >= entry.startTime)
                {
                    totalWeight += entry.weight;
                }
            }

            if (totalWeight <= 0f)
            {
                return null;
            }

            float pick = roll * totalWeight;
            EnemyData last = null;
            foreach (SpawnEntry entry in enemies)
            {
                if (time < entry.startTime)
                {
                    continue;
                }

                last = entry.enemy;
                pick -= entry.weight;
                if (pick < 0f)
                {
                    return entry.enemy;
                }
            }

            return last; // only reached when roll is 1 or float rounding leaves a sliver
        }
    }

    [Serializable]
    public struct SpawnEntry
    {
        public EnemyData enemy;

        [Tooltip("Run time in seconds when this enemy starts appearing.")]
        public float startTime;

        [Tooltip("Relative chance of being picked once unlocked.")]
        public float weight;

        [Tooltip("Instances created at scene load, so the first spawns don't stall.")]
        public int prewarm;
    }

    [Serializable]
    public struct SwarmBurst
    {
        [Tooltip("Run time in seconds.")]
        public float time;

        public EnemyData enemy;
        public int count;
    }
}
