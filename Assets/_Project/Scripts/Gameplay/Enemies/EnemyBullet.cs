using ScrapSwarm.Core;
using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// A pooled enemy bullet (Gunner now, the boss in M4). Kinematic trigger on the EnemyProjectile layer,
    /// which the Layer Collision Matrix lets touch only the player.
    /// Kept apart from the player's Projectile: it hits a different target and has no knockback, and a shared
    /// class would need a target abstraction just to save a few lines.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class EnemyBullet : MonoBehaviour
    {
        private Rigidbody2D body;
        private PrefabPool<EnemyBullet> pool;
        private float damage;
        private float lifeLeft;
        private bool inFlight;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
        }

        public void Launch(PrefabPool<EnemyBullet> ownerPool, Vector2 position, Vector2 direction,
            float speed, float hitDamage, float lifetime)
        {
            pool = ownerPool;
            damage = hitDamage;
            lifeLeft = lifetime;
            inFlight = true;

            transform.position = position;
            body.position = position;
            body.linearVelocity = direction * speed;
        }

        private void Update()
        {
            if (!inFlight)
            {
                return;
            }

            lifeLeft -= Time.deltaTime;
            if (lifeLeft <= 0f)
            {
                Despawn();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!inFlight || !other.TryGetComponent(out PlayerHealth player))
            {
                return;
            }

            player.TakeDamage(damage); // respects the player's i-frames
            Despawn();
        }

        private void Despawn()
        {
            inFlight = false;
            body.linearVelocity = Vector2.zero;
            pool.Release(this);
        }
    }
}
