using ScrapSwarm.Core;
using ScrapSwarm.Data;
using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// A pooled enemy. The base class is the Drone: it chases the player. Dasher and Gunner override the
    /// hooks below (OnSpawned, GetMoveVelocity, Tick, FacingDirection, OnDamaged, OnDied) and keep the shared parts here:
    /// health, knockback, hit feedback (white flash, scale punch, damage number), pooling and registry membership.
    /// Physics: a Dynamic Rigidbody2D with gravity off. Its velocity is set every physics step, but being
    /// Dynamic it still collides with (and pushes against) the player. Enemy–enemy collisions are turned
    /// off in the Layer Collision Matrix, so a crowd costs no contact solving.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Enemy : MonoBehaviour
    {
        // Spec 4.7: the white flash lasts 0.08 s; the scale punch uses the same timer.
        private const float HitFlashDuration = 0.08f;

        // Beyond this distance each enemy aims at its own point near the target; closer in it aims straight at it.
        private const float DirectChaseDistance = 2f;

        [SerializeField] protected SpriteRenderer spriteRenderer;

        [Tooltip("Swapped in for a moment when hit: a white silhouette (shader ScrapSwarm/Sprite Flash).")]
        [SerializeField] private Material hitFlashMaterial;

        [Tooltip("How fast knockback wears off, in units/s².")]
        [SerializeField] private float knockbackRecovery = 20f;

        [Tooltip("Radius of the random offset added to the chase target, so a crowd doesn't form a single-file line.")]
        [SerializeField] private float targetSpread = 1.2f;

        [Tooltip("How much the sprite grows for a moment when hit. Big enemies use less, or the punch looks like a jump.")]
        [SerializeField] private float hitPunchScale = 1.25f;

        [Tooltip("Multiplier on knockback received. 1 = full; the boss uses a small value so hits barely move it.")]
        [SerializeField] private float knockbackTaken = 1f;

        private readonly Health health = new Health(1f);

        private Rigidbody2D body;
        private Transform visual;
        private Vector3 visualBaseScale;
        private Material normalMaterial;

        private EnemyData data;
        private EnemyContext context;
        private PrefabPool<Enemy> pool;

        private Vector2 targetOffset;
        private Vector2 knockbackVelocity;
        private float hitPunchTimer;

        public EnemyData Data => data;
        public Vector2 Position => body.position;

        /// <summary>Slot in EnemyRegistry, or -1 when not registered. Lets the registry remove this enemy in O(1).</summary>
        public int RegistryIndex { get; set; } = -1;

        protected EnemyContext Context => context;
        protected Vector2 TargetPosition => context.Target.position;
        protected float CurrentHp => health.Current;
        protected float MaxHp => health.Max;

        protected virtual void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            visual = spriteRenderer.transform;
            visualBaseScale = visual.localScale;
            normalMaterial = spriteRenderer.sharedMaterial;
        }

        private void OnEnable() => EnemyRegistry.Register(this);

        private void OnDisable() => EnemyRegistry.Unregister(this);

        /// <summary>Called right after the enemy is taken from its pool. Resets every per-life value.</summary>
        public void Spawn(EnemyData enemyData, Vector2 position, PrefabPool<Enemy> ownerPool, EnemyContext enemyContext)
        {
            data = enemyData;
            pool = ownerPool;
            context = enemyContext;

            health.Reset(data.maxHp);
            transform.position = position;
            body.position = position;
            body.linearVelocity = Vector2.zero;

            knockbackVelocity = Vector2.zero;
            EndHitFlash(); // a pooled enemy may have died mid-flash
            spriteRenderer.color = Color.white;
            targetOffset = Random.insideUnitCircle * targetSpread;

            OnSpawned();
        }

        /// <summary>Reset subclass state here; a pooled enemy keeps whatever it had in its last life.</summary>
        protected virtual void OnSpawned()
        {
        }

        private void FixedUpdate()
        {
            if (data == null)
            {
                return;
            }

            // Knockback is kept separate and fades out, so a hit shoves the enemy back without cancelling its own movement for long.
            knockbackVelocity = Vector2.MoveTowards(knockbackVelocity, Vector2.zero, knockbackRecovery * Time.fixedDeltaTime);
            body.linearVelocity = GetMoveVelocity() + knockbackVelocity;
        }

        /// <summary>The velocity the enemy wants this physics step, before knockback. The Drone just chases.</summary>
        protected virtual Vector2 GetMoveVelocity() => ChaseVelocity(data.moveSpeed);

        /// <summary>Towards the target, aiming at a personal offset point while far away so a crowd spreads out.</summary>
        protected Vector2 ChaseVelocity(float speed)
        {
            Vector2 toTarget = TargetPosition - body.position;
            if (toTarget.sqrMagnitude > DirectChaseDistance * DirectChaseDistance)
            {
                toTarget += targetOffset;
            }

            return toTarget.normalized * speed;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            if (data == null || deltaTime <= 0f)
            {
                return; // not spawned yet, or paused
            }

            if (hitPunchTimer > 0f)
            {
                hitPunchTimer -= deltaTime;
                if (hitPunchTimer <= 0f)
                {
                    EndHitFlash();
                }
            }

            Tick(deltaTime);
            Face(FacingDirection);
        }

        /// <summary>Per-frame behaviour (timers, attacks). Not called while paused.</summary>
        protected virtual void Tick(float deltaTime)
        {
        }

        /// <summary>Where the sprite points. By default the way it's moving.</summary>
        protected virtual Vector2 FacingDirection => body.linearVelocity;

        private void Face(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.01f)
            {
                return;
            }

            // The Kenney enemy sprites point down, hence +90 rather than -90.
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + 90f;
            visual.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        public void TakeDamage(float amount, Vector2 knockback)
        {
            if (health.IsDead)
            {
                return;
            }

            knockbackVelocity += knockback * knockbackTaken;

            // A white flash and a quick scale punch read as a hit, even in a crowd.
            // The flash swaps the material rather than setting a per-renderer property: a shared material keeps
            // sprites batching together (all flashing enemies share one material, all others another).
            hitPunchTimer = HitFlashDuration;
            visual.localScale = visualBaseScale * hitPunchScale;
            if (hitFlashMaterial != null)
            {
                spriteRenderer.sharedMaterial = hitFlashMaterial;
            }

            GameEvents.RaiseEnemyHit(body.position, amount);

            if (health.TakeDamage(amount))
            {
                Die();
            }
            else
            {
                OnDamaged();
            }
        }

        private void EndHitFlash()
        {
            hitPunchTimer = 0f;
            visual.localScale = visualBaseScale;
            spriteRenderer.sharedMaterial = normalMaterial;
        }

        /// <summary>Called after a hit that didn't kill. The boss uses it for its health bar and phases.</summary>
        protected virtual void OnDamaged()
        {
        }

        /// <summary>Called once on death, before the enemy goes back to its pool.</summary>
        protected virtual void OnDied()
        {
        }

        private void Die()
        {
            GameEvents.RaiseEnemyKilled(data, body.position);
            OnDied();
            data = null; // stops behaviour until the next Spawn
            pool.Release(this); // deactivating also unregisters it (OnDisable)
        }
    }

    /// <summary>
    /// What every enemy needs from the scene, handed over at spawn instead of being looked up:
    /// who to chase, the shared pool for enemy bullets, and the spawner (the boss summons drones through it).
    /// </summary>
    public sealed class EnemyContext
    {
        public Transform Target { get; }
        public PrefabPool<EnemyBullet> Bullets { get; }
        public EnemySpawner Spawner { get; }

        public EnemyContext(Transform target, PrefabPool<EnemyBullet> bullets, EnemySpawner spawner)
        {
            Target = target;
            Bullets = bullets;
            Spawner = spawner;
        }
    }
}
