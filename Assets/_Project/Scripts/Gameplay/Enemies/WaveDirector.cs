using System;
using ScrapSwarm.Core;
using ScrapSwarm.Data;
using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// Runs the clock and decides when and what to spawn, from a WaveProfile: the spawn-rate curve,
    /// the enemy mix unlocked over time, and the swarm bursts. EnemySpawner does the actual spawning.
    /// The clock uses scaled time, so it stops on the level-up and pause screens.
    /// The GameFlow reads the clock to start the boss warning, then calls StopWaves and SpawnBoss.
    /// </summary>
    public class WaveDirector : MonoBehaviour
    {
        [SerializeField] private EnemySpawner spawner;
        [SerializeField] private WaveProfile profile;

        [Tooltip("Start the run this many seconds in, to test later waves without waiting. Keep 0 for real runs.")]
        [SerializeField] private float startTime;

        [Tooltip("How far beyond the top of the view the boss appears, in units.")]
        [SerializeField] private float bossSpawnMargin = 2.5f;

        private SwarmBurst[] bursts;
        private int nextBurst;
        private float elapsed;
        private float spawnBudget;
        private int shownSecond = -1;
        private bool wavesStopped;

        // The stress test spawns at most this many per frame, so turning it on doesn't freeze the game for a frame.
        private const int StressSpawnsPerFrame = 25;

        /// <summary>
        /// Development builds only: keeps at least this many enemies alive, for the Profiler pass
        /// (spec 8: 60 fps with 300+ enemies). 0 turns it off. Capped by the profile's maxActiveEnemies.
        /// </summary>
        public int StressTestEnemies { get; set; }

        /// <summary>Seconds since the run started (paused time excluded).</summary>
        public float Elapsed => elapsed;

        public WaveProfile Profile => profile;

        /// <summary>True once the clock reaches the start of the boss warning.</summary>
        public bool BossWarningDue => profile.boss != null && elapsed >= profile.BossWarningStart;

        /// <summary>True once the clock reaches the boss's arrival time.</summary>
        public bool BossDue => profile.boss != null && elapsed >= profile.bossTime;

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

            if (profile.boss != null)
            {
                spawner.Prepare(profile.boss, 1, 1); // made at load, so the boss's arrival doesn't hitch
            }
        }

        private void Start()
        {
            JumpTo(startTime);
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

            if (StressTestEnemies > 0)
            {
                TopUpStressTest();
            }

            if (wavesStopped)
            {
                return; // the clock keeps running for "time survived"; only spawning stops
            }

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

        /// <summary>
        /// Moves the clock forward to <paramref name="seconds"/> (never back). Bursts that are now in the past
        /// are skipped rather than all spawned at once. Used for startTime and the Editor's F1 debug key.
        /// </summary>
        public void JumpTo(float seconds)
        {
            elapsed = Mathf.Max(elapsed, seconds);

            while (nextBurst < bursts.Length && bursts[nextBurst].time < elapsed)
            {
                nextBurst++;
            }

            RaiseTimer();
        }

        /// <summary>Ends regular spawning and bursts for the rest of the run (the boss fight has its own adds).</summary>
        public void StopWaves() => wavesStopped = true;

        /// <summary>Spawns the profile's boss just above the view, so it enters from the top of the screen.</summary>
        public Enemy SpawnBoss()
        {
            return spawner.Spawn(profile.boss, spawner.AboveView(bossSpawnMargin));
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

        private void TopUpStressTest()
        {
            // Drones: the first enemy in the profile, and the one the swarm is mostly made of in a real run.
            EnemyData drone = profile.enemies[0].enemy;
            int target = Mathf.Min(StressTestEnemies, profile.maxActiveEnemies);
            for (int i = 0; i < StressSpawnsPerFrame && EnemyRegistry.Count < target; i++)
            {
                spawner.Spawn(drone, spawner.RandomSpawnPosition());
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
