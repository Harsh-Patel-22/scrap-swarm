using ScrapSwarm.Core;
using ScrapSwarm.Data;
using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// Owns the enemy pool and decides where enemies appear: on a ring just outside the camera view, clamped to the arena.
    /// In M1 it spawns one enemy type at a fixed rate. In M3 the WaveDirector takes over the "when and what"
    /// and calls Spawn; this class keeps the "how and where".
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private EnemyData enemy;

        [Tooltip("Fixed spawn rate for M1. Replaced by the WaveDirector's curve in M3.")]
        [SerializeField] private float spawnsPerSecond = 1.5f;

        [Tooltip("Spawning is skipped while this many enemies are alive (performance cap).")]
        [SerializeField] private int maxActiveEnemies = 350;

        [SerializeField] private int prewarmCount = 100;

        [Tooltip("How far outside the visible area enemies appear, in units.")]
        [SerializeField] private float offscreenMargin = 1.5f;

        private PrefabPool<Enemy> pool;
        private float spawnBudget;

        private void Awake()
        {
            pool = new PrefabPool<Enemy>(enemy.prefab, prewarmCount, maxActiveEnemies);
        }

        private void Update()
        {
            if (!player.gameObject.activeInHierarchy)
            {
                return; // player is dead
            }

            // Accumulate fractional spawns so any rate works, including more than one spawn per frame.
            spawnBudget += spawnsPerSecond * Time.deltaTime;
            while (spawnBudget >= 1f)
            {
                spawnBudget -= 1f;

                if (EnemyRegistry.Count >= maxActiveEnemies)
                {
                    spawnBudget = 0f; // at the cap: skip, don't queue up a burst for later
                    break;
                }

                Spawn(enemy, GetSpawnPosition());
            }
        }

        public Enemy Spawn(EnemyData enemyData, Vector2 position)
        {
            Enemy spawned = pool.Get();
            spawned.Spawn(enemyData, position, player, pool);
            return spawned;
        }

        private Vector2 GetSpawnPosition()
        {
            // The view's half-diagonal is the smallest radius guaranteed to be off-screen in every direction.
            float halfHeight = viewCamera.orthographicSize;
            float halfWidth = halfHeight * viewCamera.aspect;
            float radius = Mathf.Sqrt(halfWidth * halfWidth + halfHeight * halfHeight) + offscreenMargin;

            float angle = Random.value * Mathf.PI * 2f;
            Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;

            // Near an arena edge the clamp can pull a spawn on-screen. Accepted: the alternative is no spawns on that side.
            return Arena.Clamp((Vector2)player.position + offset, 0.5f);
        }
    }
}
