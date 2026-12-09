using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// Keeps about 6 units from the player, drifting sideways when at that distance, and fires a slow bullet every 2 s.
    /// It forces the player to move instead of letting the swarm come to them.
    /// </summary>
    public class GunnerEnemy : Enemy
    {
        [SerializeField] private float preferredDistance = 6f;

        [Tooltip("Within ± this of the preferred distance it strafes instead of moving in or out, so it doesn't jitter.")]
        [SerializeField] private float distanceTolerance = 0.75f;

        [Tooltip("Sideways drift while at range, as a fraction of move speed.")]
        [SerializeField] private float strafeFraction = 0.4f;

        [Header("Shooting")]
        [SerializeField] private float fireInterval = 2f;

        [Tooltip("Only fires when this close, so off-screen gunners don't snipe.")]
        [SerializeField] private float fireRange = 9f;

        [SerializeField] private float bulletSpeed = 4f;
        [SerializeField] private float bulletDamage = 10f;
        [SerializeField] private float bulletLifetime = 4f;
        [SerializeField] private float muzzleOffset = 0.5f;

        private float fireTimer;
        private float strafeSign;

        protected override void OnSpawned()
        {
            // Random start, so a group spawned together doesn't fire in one volley.
            fireTimer = Random.Range(0.5f, fireInterval);
            strafeSign = Random.value < 0.5f ? -1f : 1f;
        }

        protected override Vector2 GetMoveVelocity()
        {
            Vector2 toTarget = TargetPosition - Position;
            float distance = toTarget.magnitude;
            if (distance < 0.001f)
            {
                return Vector2.zero;
            }

            Vector2 direction = toTarget / distance;
            float speed = Data.moveSpeed;

            if (distance > preferredDistance + distanceTolerance)
            {
                return direction * speed;
            }

            if (distance < preferredDistance - distanceTolerance)
            {
                return -direction * speed;
            }

            Vector2 sideways = new Vector2(-direction.y, direction.x) * strafeSign;
            return sideways * (speed * strafeFraction);
        }

        protected override void Tick(float deltaTime)
        {
            fireTimer -= deltaTime;
            if (fireTimer > 0f)
            {
                return;
            }

            Vector2 toTarget = TargetPosition - Position;
            if (toTarget.sqrMagnitude > fireRange * fireRange)
            {
                return; // stays ready, fires as soon as it's in range
            }

            Vector2 direction = toTarget.normalized;
            EnemyBullet bullet = Context.Bullets.Get();
            bullet.Launch(Context.Bullets, Position + direction * muzzleOffset, direction, bulletSpeed, bulletDamage, bulletLifetime);
            fireTimer = fireInterval;
        }

        // Always faces the player, even while backing off, so it reads as aiming.
        protected override Vector2 FacingDirection => TargetPosition - Position;
    }
}
