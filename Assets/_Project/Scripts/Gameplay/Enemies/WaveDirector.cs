using System;
using ScrapSwarm.Core;
using ScrapSwarm.Data;
using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// Runs the clock and decides when and what to spawn, from a WaveProfile: the spawn-rate curve,
    /// the enemy mix unlocked over time, and the swarm bursts. EnemySpawner does the actual spawning.
    /// The clock uses scaled time, so it stops on the level-up screen.
    /// </summary>
    public class WaveDirector : MonoBehaviour
    {
        [SerializeField] private EnemySpawner spawner;
        [SerializeField] private WaveProfile profile;

        [Tooltip("Start the run this many seconds in, to test later waves without waiting. Keep 0 for real runs.")]
        [SerializeField] private float startTime;

        private SwarmBurst[] bursts;
        private int nextBurst;
        private float elapsed;
        private float spawnBudget;
        private int shownSecond = -1;

        /// <summary>Seconds since the run started (paused time excluded). The boss arrives at 300 in M4.</summary>
        public float Elapsed => elapsed;

        private void Awake()
        {
            foreach (SpawnEntry entry in profile.enemies)
            {
                spawner.Prepare(entry.enemy, entry.prewarm, profile.maxActiveEnemies);
            }

            // A copy sorted by time, so the asset's own order doesn't matter (and the asset isn't modified).
            bursts = (SwarmBurst[])profile.bursts.Clone();
            Array.Sort(bursts, (a, b) => a.time.CompareTo(b.time));
            foreach (SwarmBurst burst in bursts)
            {
                spawner.Prepare(burst.enemy, burst.count, profile.maxActiveEnemies);
            }
        }

        private void Start()
        {
            elapsed = startTime;

            // Skip bursts that are already in the past when starting late.
            while (nextBurst < bursts.Length && bursts[nextBurst].time < startTime)
            {
                nextBurst++;
            }

            RaiseTimer();
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f || !spawner.Player.gameObject.activeInHierarchy)
            {
                return; // paused, or the player is dead
            }

            elapsed += deltaTime;
            RaiseTimer();

            while (nextBurst < bursts.Length && elapsed >= bursts[nextBurst].time)
            {
                SpawnBurst(bursts[nextBurst]);
                nextBurst++;
            }

            // Accumulate fractional spawns so any rate works, including several spawns in one frame.
            spawnBudget += profile.spawnsPerSecond.Evaluate(elapsed) * deltaTime;
            while (spawnBudget >= 1f)
            {
                spawnBudget -= 1f;

                if (EnemyRegistry.Count >= profile.maxActiveEnemies)
                {
                    spawnBudget = 0f; // at the cap: skip, don't queue up a burst for later
                    break;
                }

                EnemyData enemy = profile.PickEnemy(elapsed, UnityEngine.Random.value);
                if (enemy != null)
                {
                    spawner.Spawn(enemy, spawner.RandomSpawnPosition());
                }
            }
        }

        private void SpawnBurst(SwarmBurst burst)
        {
            // Evenly spaced around the player, so the swarm closes in from every side at once.
            float step = Mathf.PI * 2f / burst.count;
            for (int i = 0; i < burst.count; i++)
            {
                if (EnemyRegistry.Count >= profile.maxActiveEnemies)
                {
                    return;
                }

                spawner.Spawn(burst.enemy, spawner.RingPosition(i * step));
            }
        }

        private void RaiseTimer()
        {
            int second = (int)elapsed;
            if (second != shownSecond)
            {
                shownSecond = second;
                GameEvents.RaiseRunTimerTick(second);
            }
        }
    }
}
