using System.Collections.Generic;
using ScrapSwarm.Core;
using ScrapSwarm.Data;
using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// The "how and where" of spawning: owns one pool per enemy prefab plus the enemy bullet pool, and
    /// picks positions on a ring just outside the camera view, clamped to the arena.
    /// The WaveDirector decides "when and what" and calls Spawn.
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private EnemyBullet bulletPrefab;
        [SerializeField] private int bulletPrewarm = 64;
        [SerializeField] private int maxPooledBullets = 512;

        [Tooltip("How far outside the visible area enemies appear, in units.")]
        [SerializeField] private float offscreenMargin = 1.5f;

        // Keyed by prefab: Drone, Dasher and Gunner each have their own prefab and pool.
        private readonly Dictionary<Enemy, PrefabPool<Enemy>> pools = new Dictionary<Enemy, PrefabPool<Enemy>>();
        private EnemyContext context;

        public Transform Player => player;

        private void Awake()
        {
            var bullets = new PrefabPool<EnemyBullet>(bulletPrefab, bulletPrewarm, maxPooledBullets);
            context = new EnemyContext(player, bullets, this);
        }

        /// <summary>
        /// Creates and prewarms the pool for an enemy type at scene load, so its first spawn mid-run doesn't stall.
        /// Calling it again for the same type does nothing.
        /// </summary>
        public void Prepare(EnemyData enemy, int prewarmCount, int maxCount)
        {
            if (!pools.ContainsKey(enemy.prefab))
            {
                pools.Add(enemy.prefab, new PrefabPool<Enemy>(enemy.prefab, prewarmCount, maxCount));
            }
        }

        public Enemy Spawn(EnemyData enemyData, Vector2 position)
        {
            if (!pools.TryGetValue(enemyData.prefab, out PrefabPool<Enemy> pool))
            {
                Debug.LogWarning("[EnemySpawner] No pool prepared for " + enemyData.name + "; creating one now.");
                Prepare(enemyData, 0, 350);
                pool = pools[enemyData.prefab];
            }

            Enemy spawned = pool.Get();
            spawned.Spawn(enemyData, position, pool, context);
            return spawned;
        }

        /// <summary>Just beyond the top edge of the view, above the player, clamped to the arena.</summary>
        public Vector2 AboveView(float margin)
        {
            Vector2 offset = Vector2.up * (viewCamera.orthographicSize + margin);
            return Arena.Clamp((Vector2)player.position + offset, margin);
        }

        public Vector2 RandomSpawnPosition() => RingPosition(Random.value * Mathf.PI * 2f);

        /// <summary>A point on the off-screen ring around the player at the given angle (radians), clamped to the arena.</summary>
        public Vector2 RingPosition(float angle)
        {
            // The view's half-diagonal is the smallest radius guaranteed to be off-screen in every direction.
            float halfHeight = viewCamera.orthographicSize;
            float halfWidth = halfHeight * viewCamera.aspect;
            float radius = Mathf.Sqrt(halfWidth * halfWidth + halfHeight * halfHeight) + offscreenMargin;

            Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;

            // Near an arena edge the clamp can pull a spawn on-screen. Accepted: the alternative is no spawns on that side.
            return Arena.Clamp((Vector2)player.position + offset, 0.5f);
        }
    }
}
