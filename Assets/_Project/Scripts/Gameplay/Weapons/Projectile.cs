using ScrapSwarm.Core;
using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// A pooled bullet. Kinematic Rigidbody2D with a trigger collider: it moves by velocity, ignores forces,
    /// and still gets trigger callbacks against the Dynamic enemies.
    /// The Layer Collision Matrix lets player bullets touch only enemies, so the trigger can assume an enemy.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Projectile : MonoBehaviour
    {
        // A little extra travel past the targeting range, so a bolt still reaches a target moving away.
        private const float ExtraTravel = 1f;

        private Rigidbody2D body;
        private PrefabPool<Projectile> pool;

        private Vector2 direction;
        private float damage;
        private float knockback;
        private float lifeLeft;
        private bool inFlight;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
        }

        /// <summary>Called right after the projectile is taken from its pool.</summary>
        public void Launch(PrefabPool<Projectile> ownerPool, Vector2 position, Vector2 travelDirection,
            float speed, float hitDamage, float range, float hitKnockback)
        {
            pool = ownerPool;
            direction = travelDirection;
            damage = hitDamage;
            knockback = hitKnockback;
            lifeLeft = (range + ExtraTravel) / speed;
            inFlight = true;

            // The laser sprite points up, hence -90.
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
            body.position = position;
            body.rotation = angle;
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
            // inFlight guards against hitting two enemies in the same physics step.
            if (!inFlight || !other.TryGetComponent(out Enemy enemy))
            {
                return;
            }

            enemy.TakeDamage(damage, direction * knockback);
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
