using ScrapSwarm.Core;
using ScrapSwarm.Data;
using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// A pooled enemy that chases a target. Its stats come from an EnemyData asset given in Spawn,
    /// so one prefab layout can serve several enemy types.
    /// Physics: a Dynamic Rigidbody2D with gravity off. Its velocity is set every physics step, but being
    /// Dynamic it still collides with (and pushes against) the player. Enemy–enemy collisions are turned
    /// off in the Layer Collision Matrix, so a crowd costs no contact solving.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Enemy : MonoBehaviour
    {
        private const float HitPunchDuration = 0.08f;
        private const float HitPunchScale = 1.25f;

        // Beyond this distance each enemy aims at its own point near the target; closer in it aims straight at it.
        private const float DirectChaseDistance = 2f;

        [SerializeField] private SpriteRenderer spriteRenderer;

        [Tooltip("How fast knockback wears off, in units/s².")]
        [SerializeField] private float knockbackRecovery = 20f;

        [Tooltip("Radius of the random offset added to the chase target, so a crowd doesn't form a single-file line.")]
        [SerializeField] private float targetSpread = 1.2f;

        private readonly Health health = new Health(1f);

        private Rigidbody2D body;
        private Transform visual;
        private Vector3 visualBaseScale;

        private EnemyData data;
        private Transform target;
        private PrefabPool<Enemy> pool;

        private Vector2 targetOffset;
        private Vector2 knockbackVelocity;
        private float hitPunchTimer;

        public EnemyData Data => data;
        public Vector2 Position => body.position;

        /// <summary>Slot in EnemyRegistry, or -1 when not registered. Lets the registry remove this enemy in O(1).</summary>
        public int RegistryIndex { get; set; } = -1;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            visual = spriteRenderer.transform;
            visualBaseScale = visual.localScale;
        }

        private void OnEnable() => EnemyRegistry.Register(this);

        private void OnDisable() => EnemyRegistry.Unregister(this);

        /// <summary>Called right after the enemy is taken from its pool. Resets every per-life value.</summary>
        public void Spawn(EnemyData enemyData, Vector2 position, Transform chaseTarget, PrefabPool<Enemy> ownerPool)
        {
            data = enemyData;
            target = chaseTarget;
            pool = ownerPool;

            health.Reset(data.maxHp);
            transform.position = position;
            body.position = position;
            body.linearVelocity = Vector2.zero;

            knockbackVelocity = Vector2.zero;
            hitPunchTimer = 0f;
            visual.localScale = visualBaseScale;
            targetOffset = Random.insideUnitCircle * targetSpread;
        }

        private void FixedUpdate()
        {
            if (data == null || target == null)
            {
                return;
            }

            Vector2 toTarget = (Vector2)target.position - body.position;
            if (toTarget.sqrMagnitude > DirectChaseDistance * DirectChaseDistance)
            {
                toTarget += targetOffset;
            }

            Vector2 chaseVelocity = toTarget.normalized * data.moveSpeed;

            // Knockback is kept separate and fades out, so a hit shoves the enemy back without cancelling its chase for long.
            knockbackVelocity = Vector2.MoveTowards(knockbackVelocity, Vector2.zero, knockbackRecovery * Time.fixedDeltaTime);
            body.linearVelocity = chaseVelocity + knockbackVelocity;
        }

        private void Update()
        {
            if (hitPunchTimer > 0f)
            {
                hitPunchTimer -= Time.deltaTime;
                if (hitPunchTimer <= 0f)
                {
                    visual.localScale = visualBaseScale;
                }
            }

            FaceMovementDirection();
        }

        private void FaceMovementDirection()
        {
            Vector2 velocity = body.linearVelocity;
            if (velocity.sqrMagnitude < 0.01f)
            {
                return;
            }

            // The Kenney enemy sprites point down, hence +90 rather than -90.
            float angle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg + 90f;
            visual.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        public void TakeDamage(float amount, Vector2 knockback)
        {
            if (health.IsDead)
            {
                return;
            }

            knockbackVelocity += knockback;

            // A quick scale punch reads as a hit. The white flash shader comes with the polish pass (M6).
            hitPunchTimer = HitPunchDuration;
            visual.localScale = visualBaseScale * HitPunchScale;

            if (health.TakeDamage(amount))
            {
                Die();
            }
        }

        private void Die()
        {
            GameEvents.RaiseEnemyKilled(data, body.position);
            pool.Release(this); // deactivating also unregisters it (OnDisable)
        }
    }
}
